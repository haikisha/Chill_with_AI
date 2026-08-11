using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using BepInEx.Logging;

namespace ChillAI.Plugin.Runtime;

internal sealed class BridgeClient : IDisposable
{
    private const string BridgeUrl = "http://127.0.0.1:17860/";
    private const int StartupAttempts = 12;
    private const int StartupDelayMilliseconds = 500;
    private const int HealthTimeoutMilliseconds = 1000;
    private const int RelaunchDelaySeconds = 5;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ManualLogSource _logger;
    private readonly HttpClient _httpClient;
    private readonly string _bridgeExecutablePath;
    private Process _ownedProcess;
    private DateTime _nextLaunchAttemptUtc;
    private bool _disposed;

    public BridgeClient(ManualLogSource logger)
    {
        _logger = logger;
        _httpClient = new HttpClient(new HttpClientHandler
        {
            UseProxy = false
        })
        {
            BaseAddress = new Uri(BridgeUrl),
            Timeout = TimeSpan.FromSeconds(30)
        };

        var pluginDirectory = Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? string.Empty;
        _bridgeExecutablePath = Path.Combine(pluginDirectory, "Bridge", "ChillAI.Bridge.exe");
    }

    public async Task<string> EnsureAvailableAsync()
    {
        var version = await GetHealthyVersionAsync().ConfigureAwait(false);
        if (version != null)
        {
            return ValidateVersion(version);
        }

        var launchError = TryLaunchBridge();
        if (launchError != null)
        {
            return launchError;
        }

        for (var attempt = 0; attempt < StartupAttempts; attempt++)
        {
            await Task.Delay(StartupDelayMilliseconds).ConfigureAwait(false);
            version = await GetHealthyVersionAsync().ConfigureAwait(false);
            if (version != null)
            {
                return ValidateVersion(version);
            }

            if (_ownedProcess != null && _ownedProcess.HasExited)
            {
                return $"Bridge exited with code {_ownedProcess.ExitCode}.";
            }
        }

        return "Bridge startup timed out.";
    }

    public async Task<BridgeChatResult> SendMessageAsync(string message)
    {
        try
        {
            var json = JsonSerializer.Serialize(new ChatRequest(message), JsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync("chat", content).ConfigureAwait(false);
            var responseJson = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var error = DeserializeError(responseJson) ?? $"Bridge returned HTTP {(int)response.StatusCode}.";
                return BridgeChatResult.Failed(error);
            }

            var chatResponse = JsonSerializer.Deserialize<ChatResponse>(responseJson, JsonOptions);
            if (chatResponse == null || string.IsNullOrWhiteSpace(chatResponse.Message))
            {
                return BridgeChatResult.Failed("Bridge returned an empty response.");
            }

            return BridgeChatResult.Succeeded(chatResponse.Message);
        }
        catch (TaskCanceledException)
        {
            return BridgeChatResult.Failed("Bridge request timed out.", true);
        }
        catch (Exception exception)
        {
            _logger?.LogWarning($"Bridge request failed: {exception.Message}");
            return BridgeChatResult.Failed("Bridge is unavailable.", true);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _httpClient.Dispose();

        try
        {
            if (_ownedProcess != null && !_ownedProcess.HasExited)
            {
                _ownedProcess.Kill();
            }
        }
        catch (Exception exception)
        {
            _logger?.LogWarning($"Bridge shutdown failed: {exception.Message}");
        }
        finally
        {
            _ownedProcess?.Dispose();
            _ownedProcess = null;
        }
    }

    private async Task<string> GetHealthyVersionAsync()
    {
        try
        {
            using var timeout = new CancellationTokenSource(HealthTimeoutMilliseconds);
            using var response = await _httpClient.GetAsync("health", timeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var health = JsonSerializer.Deserialize<HealthResponse>(json, JsonOptions);
            return string.Equals(health?.Status, "ok", StringComparison.OrdinalIgnoreCase)
                ? health.Version
                : null;
        }
        catch
        {
            return null;
        }
    }

    private string TryLaunchBridge()
    {
        if (_ownedProcess != null)
        {
            try
            {
                if (!_ownedProcess.HasExited)
                {
                    return null;
                }

                _logger?.LogWarning($"Bridge exited with code {_ownedProcess.ExitCode}; restarting");
            }
            finally
            {
                _ownedProcess.Dispose();
                _ownedProcess = null;
            }
        }

        if (!File.Exists(_bridgeExecutablePath))
        {
            return "Bridge executable was not found.";
        }

        var now = DateTime.UtcNow;
        if (now < _nextLaunchAttemptUtc)
        {
            return "Bridge restart is waiting for the retry interval.";
        }

        _nextLaunchAttemptUtc = now.AddSeconds(RelaunchDelaySeconds);

        try
        {
            _ownedProcess = Process.Start(new ProcessStartInfo
            {
                FileName = _bridgeExecutablePath,
                WorkingDirectory = Path.GetDirectoryName(_bridgeExecutablePath) ?? string.Empty,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });

            if (_ownedProcess == null)
            {
                return "Bridge could not be started.";
            }

            _logger?.LogInfo("Bridge process started");
            return null;
        }
        catch (Exception exception)
        {
            _logger?.LogWarning($"Bridge launch failed: {exception.Message}");
            return "Bridge could not be started.";
        }
    }

    private static string ValidateVersion(string version)
    {
        return string.Equals(version, Plugin.PluginVersion, StringComparison.Ordinal)
            ? null
            : $"Bridge version {version} is incompatible with plugin {Plugin.PluginVersion}.";
    }

    private static string DeserializeError(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ErrorResponse>(json, JsonOptions)?.Error;
        }
        catch
        {
            return null;
        }
    }

    private sealed class ChatRequest
    {
        public ChatRequest(string message)
        {
            Message = message;
        }

        public string Message { get; }
    }

    private sealed class HealthResponse
    {
        public string Status { get; set; }

        public string Version { get; set; }
    }

    private sealed class ChatResponse
    {
        public string Message { get; set; }
    }

    private sealed class ErrorResponse
    {
        public string Error { get; set; }
    }
}

internal sealed class BridgeChatResult
{
    private BridgeChatResult(bool success, string message, string error, bool connectionLost)
    {
        Success = success;
        Message = message;
        Error = error;
        ConnectionLost = connectionLost;
    }

    public bool Success { get; }

    public string Message { get; }

    public string Error { get; }

    public bool ConnectionLost { get; }

    public static BridgeChatResult Succeeded(string message)
    {
        return new BridgeChatResult(true, message, null, false);
    }

    public static BridgeChatResult Failed(string error, bool connectionLost = false)
    {
        return new BridgeChatResult(false, null, error, connectionLost);
    }
}
