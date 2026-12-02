using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Shared;

public sealed record SwaggerApiDefinition(string Name, string Url);

public static class SwaggerSetup
{
    public static IServiceCollection AddSharedSwagger(this IServiceCollection services, string title)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
            options.SwaggerDoc("v1", new OpenApiInfo { Title = title, Version = "v1" }));

        return services;
    }

    public static WebApplication UseSharedSwagger(this WebApplication app)
    {
        app.UseSwagger();
        return app;
    }

    public static WebApplication UseSharedSwaggerUi(
        this WebApplication app,
        IEnumerable<SwaggerApiDefinition> apis)
    {
        app.UseSwaggerUI(options =>
        {
            foreach (var api in apis)
            {
                options.SwaggerEndpoint(api.Url, api.Name);
            }
        });

        return app;
    }
}
