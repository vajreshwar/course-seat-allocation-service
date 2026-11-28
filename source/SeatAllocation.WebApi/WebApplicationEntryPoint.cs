using CourseWaitlist.Api.Configuration;
using CourseWaitlist.Api.Correlation;
using CourseWaitlist.Api.Endpoints;
using CourseWaitlist.Api.ExceptionHandling;
using CourseWaitlist.Api.Health;
using CourseWaitlist.Api.Protection;
using CourseWaitlist.Application;

var builder = WebApplication.CreateBuilder(args);

// One JSON object per line, with scopes so the correlation ID is printed (05 NFR-1).
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

// Malformed bodies must reach the global handler (malformed_request), not a bare framework 400 (04 §2, NFR-6).
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.AddOfferingConfiguration(builder.Configuration);
builder.Services.AddConcurrencyConfiguration(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddProtection(builder.Configuration);
builder.WebHost.ConfigureBodyLimit(builder.Configuration);
builder.Services.AddErrorHandling();
builder.Services.AddOpenApi();
builder.Services.AddOfferingHealth();

var app = builder.Build();

// Order matters (04 §6): correlation first, so every later log line and response carries it.
app.UseMiddleware<CorrelationMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages(ErrorHandlingComposition.WriteStatusProblemAsync);
app.UseMiddleware<RequestBodyLimitMiddleware>();
app.UseRouting();              // explicit, so the limiter and timeout can read the endpoint's policies
app.UseRateLimiter();
app.UseRequestTimeouts();

if (app.Environment.IsDevelopment())
{
    // Local testing only: the OpenAPI document and Swagger UI (04 §1). Not served in any other environment.
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "v1"));
}

app.MapEnrollmentEndpoints();
app.MapHealthEndpoints();
app.Run();

/// <summary>Entry point marker so the test host can reference the program (WebApplicationFactory).</summary>
public partial class Program { }
