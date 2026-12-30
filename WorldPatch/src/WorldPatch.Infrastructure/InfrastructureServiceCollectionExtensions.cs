using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorldPatch.Application.Categories;
using WorldPatch.Application.Users;
using WorldPatch.Infrastructure.Categories;
using WorldPatch.Infrastructure.Data;
using WorldPatch.Infrastructure.Users;

namespace WorldPatch.Infrastructure;

/// <summary>
/// Composition root helper that registers Infrastructure services.
/// Called from the Host project at startup.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddWorldPatchInfrastructure(
 this IServiceCollection services,
 IConfiguration configuration)
    {
 services.Configure<SqlServerOptions>(
     configuration.GetSection(SqlServerOptions.SectionName));

 services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
 services.AddScoped<ICategoryRepository, CategoryRepository>();
 services.AddScoped<IUserRepository, UserRepository>();

 return services;
    }
}
