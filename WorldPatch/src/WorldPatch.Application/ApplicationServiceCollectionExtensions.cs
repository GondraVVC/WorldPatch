using Microsoft.Extensions.DependencyInjection;
using WorldPatch.Application.Categories;
using WorldPatch.Application.Issues;
using WorldPatch.Application.Users;

namespace WorldPatch.Application;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddWorldPatchApplication(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IIssueService, IssueService>();
        services.AddScoped<IIssueModerationService, IssueModerationService>();
        services.AddScoped<IIssueImageService, IssueImageService>();
        services.AddScoped<IIssueVoteService, IssueVoteService>();
        services.AddScoped<IIssueCommentService, IssueCommentService>();
        services.AddScoped<IIssueFollowerService, IssueFollowerService>();
        services.AddScoped<IIssueFlagService, IssueFlagService>();
        services.AddScoped<IUserSignInService, UserSignInService>();
        return services;
    }
}
