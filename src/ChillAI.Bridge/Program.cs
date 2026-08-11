using ChillAI.Bridge.Contracts;

const string BridgeVersion = "0.3.0";

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["Bridge:ListenUrl"] ?? "http://127.0.0.1:17860");

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new HealthResponse("ok", BridgeVersion)));

app.MapPost("/chat", (ChatRequest request) =>
{
    var message = request.Message?.Trim();
    if (string.IsNullOrEmpty(message))
    {
        return Results.BadRequest(new ErrorResponse("Message is required."));
    }

    if (message.Length > 4000)
    {
        return Results.BadRequest(new ErrorResponse("Message exceeds 4000 characters."));
    }

    return Results.Ok(new ChatResponse(
        "Bridge received the message. AI provider support will be added next."));
});

app.Run();

public partial class Program;
