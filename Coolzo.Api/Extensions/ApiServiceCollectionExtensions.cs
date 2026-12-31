using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using System.Text.Json;

namespace Coolzo.Api.Extensions;

public static class ApiServiceCollectionExtensions
{
        public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        // Ensure API JSON uses camelCase property names to match frontend TypeScript models
        services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
            });
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            // two response types share a name, so schema ids carry the namespace
            options.CustomSchemaIds(SchemaId);
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Coolzo API",
                Version = "v1"
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Provide the bearer token."
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }

    private static string SchemaId(Type type)
    {
        var name = type.IsGenericType
            ? type.Name.Split('`')[0] + "Of" + string.Join("And", type.GetGenericArguments().Select(SchemaId))
            : type.Name;

        return type.IsGenericType ? name : $"{type.Namespace}.{name}";
    }
}
