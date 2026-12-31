using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorldPatch.Application.Categories;
using WorldPatch.Application.Images;
using WorldPatch.Application.Issues;
using WorldPatch.Application.Users;
using WorldPatch.Infrastructure.Categories;
using WorldPatch.Infrastructure.Data;
using WorldPatch.Infrastructure.Images;
using WorldPatch.Infrastructure.Issues;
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
        services.Configure<ImageStorageOptions>(
     configuration.GetSection(ImageStorageOptions.SectionName));

 services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
 services.AddScoped<ICategoryRepository, CategoryRepository>();
 services.AddScoped<IUserRepository, UserRepository>();
 services.AddScoped<IIssueRepository, IssueRepository>();
        services.AddScoped<IIssueModerationRepository, IssueModerationRepository>();
        services.AddScoped<IIssueImageRepository, IssueImageRepository>();
        services.AddScoped<IIssueVoteRepository, IssueVoteRepository>();
        services.AddScoped<IIssueCommentRepository, IssueCommentRepository>();
        services.AddScoped<IIssueFollowerRepository, IssueFollowerRepository>();
        services.AddScoped<IIssueFlagRepository, IssueFlagRepository>();
        services.AddSingleton<IImageStorage, LocalDiskImageStorage>();

 return services;
    }
}
