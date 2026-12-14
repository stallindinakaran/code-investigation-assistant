using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using CodeInvestigationAssistant.Application.Features.Investigations;
using CodeInvestigationAssistant.Application.Features.Reports;
using CodeInvestigationAssistant.Application.Features.Sessions;
using CodeInvestigationAssistant.Application.Features.Standards;
using CodeInvestigationAssistant.Application.Features.Uploads;
using CodeInvestigationAssistant.Components;
using CodeInvestigationAssistant.Infrastructure.Model;
using CodeInvestigationAssistant.Infrastructure.Sessions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);
    builder.Configuration.AddEnvironmentVariables().AddCommandLine(args);
}
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = InvestigationLimits.SubmittedBytes + 256 * 1024);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "__Host-InvestigationOwner";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.SlidingExpiration = false;
    options.ExpireTimeSpan = TimeSpan.FromDays(1);
});
builder.Services.AddAuthorization();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISessionStore, InMemorySessionStore>();
builder.Services.AddSingleton<IAcceptUploadBatchHandler, AcceptUploadBatchHandler>();
builder.Services.AddSingleton<SnapshotToolDispatcher>();
builder.Services.AddSingleton<RunEvidenceValidator>();
builder.Services.AddSingleton<IInvestigationRunner, InvestigationRunner>();
builder.Services.AddSingleton<IExportReportHandler, ExportReportHandler>();
using (var catalog = typeof(Program).Assembly.GetManifestResourceStream("Investigation.Standards.json")!)
    builder.Services.AddSingleton(new StandardsCatalog(catalog));
builder.Services.AddHostedService<SessionSweeper>();
builder.Services.AddSingleton<IInvestigationModel>(_ =>
{
    if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Investigation:Scripted"))
        return new ScriptedModelClient();

    var endpoint = builder.Configuration["AzureOpenAI:Endpoint"];
    var deployment = builder.Configuration["AzureOpenAI:Deployment"];
    if (Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        string.IsNullOrEmpty(uri.UserInfo) && uri.AbsolutePath == "/" && string.IsNullOrEmpty(uri.Query) &&
        !string.IsNullOrWhiteSpace(deployment))
    {
        var apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey) && !uri.Host.EndsWith(".openai.azure.com", StringComparison.OrdinalIgnoreCase))
            return new UnconfiguredModelClient("API-key authentication requires the Azure OpenAI resource base endpoint.");

        return new AzureOpenAiModelClient(uri, deployment, apiKey);
    }

    return new UnconfiguredModelClient();
});

var app = builder.Build();
app.UseExceptionHandler("/Error", createScopeForErrors: true);
app.Use(async (context, next) =>
{
    var host = context.Request.Host.Host.Trim('[', ']');
    var remote = context.Connection.RemoteIpAddress;
    if (!context.Request.IsHttps || (remote is not null && !IPAddress.IsLoopback(remote)) ||
        !(host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
          IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address)))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    if (HttpMethods.IsGet(context.Request.Method) && context.Request.Path == "/" && context.User.Identity?.IsAuthenticated != true)
    {
        var owner = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, owner)], CookieAuthenticationDefaults.AuthenticationScheme);
        await context.SignInAsync(new ClaimsPrincipal(identity));
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Redirect(context.Request.Path + context.Request.QueryString);
        return;
    }
    await next();
});
app.UseAntiforgery();
app.MapStaticAssets();
app.MapPost("/investigations/{sessionId:guid}/upload", BrowserEndpoints.UploadAsync);
app.MapGet("/investigations/{sessionId:guid}/{snapshotId:guid}/report", BrowserEndpoints.Export);
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
