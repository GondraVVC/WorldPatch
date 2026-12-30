using Microsoft.Extensions.DependencyInjection;
using WorldPatch.Application.Categories;
using WorldPatch.Application.Users;

namespace WorldPatch.Application;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddWorldPatchApplication(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IUserSignInService, UserSignInService>();
        return services;
    }
}
