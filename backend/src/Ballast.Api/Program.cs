using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.ResponseCompression;
using Serilog;
using Ballast.CrossCutting.Middleware;
using Ballast.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLogging();
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddHttpContextAccessor();
builder.Services.Configure<FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 52_428_800;
});
builder.Services.AddControllers(p => p.ConfigureFilters())
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.ConfigureBallastApiServicesLayer(builder.Configuration, builder.Environment);
builder.Host.UseSerilog();

BallastProgramSetup.AddRateLimiterPolicies(builder);
BallastProgramSetup.AddCorsPolicy(builder);
BallastProgramSetup.AddJwtAndAuthorization(builder);

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<GzipCompressionProviderOptions>(options => { options.Level = CompressionLevel.Fastest; });

var app = builder.Build();

app.UseMiddleware<TraceIdLoggingMiddleware>();
app.UseMiddleware<RequestResponseLoggingMiddleware>();
app.UseSerilogRequestLogging();
app.UseCors("DefaultCors");
app.UseResponseCompression();
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<ErrorHandlerMiddleware>();
app.MapControllers();

await BallastProgramSetup.RunSeedOnStartupAsync(app);

await app.RunAsync();

// ASP0027: the explicit partial Program class is required to expose the entry point to
// WebApplicationFactory<Program> in the E2E test project; the analyzer's suggestion to drop
// it does not apply here. Intentional, scoped to this declaration.
#pragma warning disable ASP0027
public partial class Program
{
    protected Program() { }
}
#pragma warning restore ASP0027
