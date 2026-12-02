using Shared;
using Shared.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<DemoStore>();
builder.Services.AddSharedSwagger("Api1");

var app = builder.Build();

app.UseSharedSwagger();
app.UseSharedSwaggerUi(
    builder.Configuration.GetSection("Swagger:Apis").Get<SwaggerApiDefinition[]>()
    ?? throw new InvalidOperationException("Swagger:Apis must contain the APIs shown in Swagger UI."));

app.MapGet("/", () => Results.Ok(new { api = "Api1", endpoints = new[] { "items", "orders (read-only)" } }));
app.MapItemEndpoints();
app.MapOrderReadEndpoints();

app.Run();
