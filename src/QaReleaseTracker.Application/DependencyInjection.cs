using Microsoft.Extensions.DependencyInjection;
using QaReleaseTracker.Application.Services;

namespace QaReleaseTracker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<ProjectService>();
        services.AddScoped<ReleaseService>();
        services.AddScoped<TestRunService>();
        services.AddScoped<DefectService>();
        services.AddScoped<ReleaseEvaluationService>();
        services.AddScoped<ReadinessService>();
        return services;
    }
}
