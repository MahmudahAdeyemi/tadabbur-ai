using Application.Bookmarks;
using Application.Common;
using Application.Memorisation;
using Application.Quran;
using Application.Reading;
using Application.Reflections;
using Application.Revision;
using Application.Study;
using Infrastructure.Common;
using Infrastructure.Gemini;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Infrastructure.QuranFoundation;
using Infrastructure.Recitation;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();
        services.AddSingleton<IClock, SystemClock>();

        AddQuranFoundation(services, configuration);
        AddGemini(services, configuration);

        services.Configure<RecitationOptions>(configuration.GetSection(RecitationOptions.SectionName));
        services.AddSingleton<IRecitationAudio, RecitationAudio>();
        AddPersistence(services, configuration);
        AddIdentity(services);
        return services;
    }

    private static void AddQuranFoundation(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<QuranFoundationOptions>(configuration.GetSection(QuranFoundationOptions.SectionName));

        // Auth server client (used only by the token provider)
        services.AddHttpClient(QuranFoundationTokenProvider.AuthClientName, (sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<QuranFoundationOptions>>().Value;
            client.BaseAddress = new Uri(opts.AuthBaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddSingleton<QuranFoundationTokenProvider>();
        services.AddTransient<QuranFoundationAuthHandler>();

        // Content API client: every request goes through the auth handler
        services.AddHttpClient<IQuranContentProvider, QuranFoundationContentProvider>((sp, client) =>
            {
                var opts = sp.GetRequiredService<IOptions<QuranFoundationOptions>>().Value;
                client.BaseAddress = new Uri(opts.ApiBaseUrl.TrimEnd('/') + "/content/api/v4/");
                client.Timeout = TimeSpan.FromSeconds(20);
            })
            .AddHttpMessageHandler<QuranFoundationAuthHandler>();
    }

    private static void AddGemini(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GeminiOptions>(configuration.GetSection(GeminiOptions.SectionName));

        services.AddHttpClient<IAiTextGenerator, GeminiTextGenerator>((sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<GeminiOptions>>().Value;
            client.BaseAddress = new Uri(opts.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
        });
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        var raw = configuration.GetConnectionString(ConnectionStrings.DatabaseName);
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new InvalidOperationException(
                "The database connection string is missing. Set it with: " +
                "dotnet user-secrets set \"ConnectionStrings:Database\" \"<your Neon connection string>\" --project api");
        }

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(ConnectionStrings.Normalise(raw)));

        services.AddScoped<IReadingPlanRepository, ReadingPlanRepository>();
        services.AddScoped<IReflectionRepository, ReflectionRepository>();
        services.AddScoped<IMemorisationRepository, MemorisationRepository>();
        services.AddScoped<IRevisionRepository, RevisionRepository>();
        services.AddScoped<IBookmarkRepository, BookmarkRepository>();
    }

    private static void AddIdentity(IServiceCollection services)
    {
        // Token-protection keys live in the database, so a server restart doesn't log everyone out.
        services.AddDataProtection()
            .SetApplicationName("tadabbur-ai")
            .PersistKeysToDbContext<AppDbContext>();

        // Email + password accounts with bearer tokens (used by the React app).
        services
            .AddIdentityApiEndpoints<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
    }
}
