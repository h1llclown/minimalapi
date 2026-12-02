using Shared;
using Shared.Controllers;
using Shared.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<DemoStore>();
builder.Services.AddSharedSwagger("Api2");
builder.Services
    .AddControllers()
    .AddApplicationPart(typeof(ProductsController).Assembly);
builder.Services.AddCors(options =>
    options.AddPolicy("SwaggerPortal", policy =>
        policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
            .AllowAnyHeader()
            .AllowAnyMethod()));

var app = builder.Build();

app.UseCors("SwaggerPortal");
app.UseSharedSwagger();
app.MapControllers();

app.MapGet("/", () => Results.Ok(new { api = "Api2", endpoints = new[] { "products", "orders" } }));
app.MapOrderManagementEndpoints();

app.Run();
