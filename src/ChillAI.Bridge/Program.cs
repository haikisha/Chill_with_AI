using ChillAI.Bridge.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["Bridge:ListenUrl"] ?? "http://127.0.0.1:17860");

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new HealthResponse("ok", "0.1.0")));

app.Run();

public partial class Program;
