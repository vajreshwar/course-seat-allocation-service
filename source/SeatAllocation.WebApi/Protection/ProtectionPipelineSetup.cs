using CourseWaitlist.Api.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace CourseWaitlist.Api.Protection;

/// <summary>
/// Registers the request-protection module: rate limits, the request timeout and the options behind them (04 §7).
/// The pipeline itself is wired in Program.cs, because its order matters.
/// </summary>
internal static class ProtectionComposition
{
    /// <summary>Bucket name for write endpoints (POST, DELETE).</summary>
    public const string WritesPolicy = "writes";

    /// <summary>Bucket name for read endpoints (GET).</summary>
    public const string ReadsPolicy = "reads";

    /// <summary>Policy name for the per-request timeout.</summary>
    public const string TimeoutPolicy = "api";

    /// <summary>Binds and validates the "Api" section and registers the limiter and the timeout.</summary>
    public static IServiceCollection AddProtection(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<ProtectionOptions>()
            .Bind(configuration.GetSection(ProtectionOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<ProtectionOptions>, ProtectionOptionsValidator>();

        // Read once at composition time: the timeout and the limiter need the values before the host starts.
        var settings = configuration.GetSection(ProtectionOptions.SectionName).Get<ProtectionOptions>() ?? new ProtectionOptions();

        // The clock is injected, so tests can move time; the system clock is the default.
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(provider => new ClientRateLimiter(BuildBuckets(settings.RateLimit, provider.GetRequiredService<TimeProvider>())));
        services.AddSingleton<RateLimitRejectionHandler>();

        services.AddRequestTimeouts(options =>
        {
            options.AddPolicy(TimeoutPolicy, TimeSpan.FromSeconds(settings.RequestTimeoutSeconds));
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = new ServiceResolvingRateLimiter();
            options.OnRejected = (context, token) =>
                context.HttpContext.RequestServices.GetRequiredService<RateLimitRejectionHandler>().HandleAsync(context, token);
        });

        return services;
    }

    /// <summary>
    /// Makes the server enforce the same body limit for chunked bodies, which have no declared length (L-11).
    /// </summary>
    public static IWebHostBuilder ConfigureBodyLimit(this IWebHostBuilder webHost, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(webHost);
        ArgumentNullException.ThrowIfNull(configuration);

        var settings = configuration.GetSection(ProtectionOptions.SectionName).Get<ProtectionOptions>() ?? new ProtectionOptions();
        return webHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = settings.MaxRequestBodyBytes);
    }

    /// <summary>
    /// Builds one token-bucket store per bucket. The burst is <c>PermitsPerWindow</c> (or <c>ReadPermitsPerWindow</c>),
    /// refilled over one <c>WindowSeconds</c> period (04 §7).
    /// </summary>
    private static Dictionary<string, ClientTokenBucketStore> BuildBuckets(RateLimitOptions rateLimit, TimeProvider time)
    {
        var refillPeriod = TimeSpan.FromSeconds(rateLimit.WindowSeconds);
        return new Dictionary<string, ClientTokenBucketStore>(StringComparer.Ordinal)
        {
            [WritesPolicy] = new(rateLimit.PermitsPerWindow, refillPeriod, rateLimit.MaxTrackedClients, time),
            [ReadsPolicy] = new(rateLimit.ReadPermitsPerWindow, refillPeriod, rateLimit.MaxTrackedClients, time),
        };
    }
}
