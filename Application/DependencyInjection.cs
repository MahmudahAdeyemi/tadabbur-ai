using Application.Quran;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IVerseStudyService, VerseStudyService>();
        services.AddScoped<IQuranResourceService, QuranResourceService>();
        return services;
    }
}