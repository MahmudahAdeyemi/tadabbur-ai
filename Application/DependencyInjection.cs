using Application.Memorisation;
using Application.Quran;
using Application.Reading;
using Application.Reflections;
using Application.Study;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {

        services.AddScoped<IVerseStudyService, VerseStudyService>();
        services.AddScoped<IQuranResourceService, QuranResourceService>();
        services.AddScoped<IReadingPlanService, ReadingPlanService>();
        services.AddScoped<IReflectionService, ReflectionService>();
        services.AddScoped<IStudyAssistantService, StudyAssistantService>();
        services.AddScoped<ITopicStudyService, TopicStudyService>();
        services.AddScoped<IMemorisationService, MemorisationService>();
        return services;
    }
}
