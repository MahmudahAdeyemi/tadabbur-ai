using Application.Quran;
using Infrastructure.QuranFoundation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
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

        return services;
    }
}