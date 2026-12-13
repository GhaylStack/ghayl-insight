using GhaylInsight.Api;
using GhaylInsight.Framework.Eventing;
using GhaylInsight.Framework.Web;
using GhaylInsight.Framework.Web.Modules;
using GhaylInsight.Modules.Auditing;
using GhaylInsight.Modules.Identity;
using GhaylInsight.Modules.Identity.Contracts.v1.Tokens.TokenGeneration;
using GhaylInsight.Modules.Identity.Features.v1.Tokens.TokenGeneration;
using GhaylInsight.Modules.Multitenancy;
using GhaylInsight.Modules.Multitenancy.Contracts.v1.GetTenantStatus;
using GhaylInsight.Modules.Webhooks;
using GhaylInsight.Modules.Billing;
using GhaylInsight.Modules.Catalog;
using GhaylInsight.Modules.Organizations;
using GhaylInsight.Modules.Workflows;
using GhaylInsight.Modules.Reporting;
using GhaylInsight.Modules.Tickets;
using GhaylInsight.Modules.Multitenancy.Features.v1.GetTenantStatus;
using System.Reflection;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
DevelopmentSettings.AddLocalOverride(builder);

// Serialize enums as string names (reads still accept names or integers). [Flags] enums (AuditTag, BodyCapture)
// opt back to numeric via their own NumericEnumConverter since comma-joined flag strings break bitwise consumers. Frontends mirror this as string unions.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

if (builder.Environment.IsProduction())
{
    static void Require(IConfiguration config, string key)
    {
        if (string.IsNullOrWhiteSpace(config[key]))
        {
            throw new InvalidOperationException($"Missing required configuration '{key}' in Production.");
        }
    }

    var config = builder.Configuration;
    Require(config, "DatabaseOptions:ConnectionString");
    Require(config, "CachingOptions:Redis");
    Require(config, "JwtOptions:SigningKey");

    // Password-reset / confirmation links are built from this; without it those flows can only 500.
    // Absolute http(s) only: on Unix, Uri.TryCreate also accepts "/path" as a file:// URI.
    if (!Uri.TryCreate(config["FrontendOptions:DefaultOrigin"], UriKind.Absolute, out Uri? defaultOrigin)
        || (defaultOrigin.Scheme != Uri.UriSchemeHttp && defaultOrigin.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException(
            "Missing required configuration 'FrontendOptions:DefaultOrigin' in Production: set it to your dashboard URL, e.g. \"https://app.example.com\".");
    }
}

builder.Services.AddMediator(o =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.Assemblies = [
        typeof(GenerateTokenCommand),
        typeof(GenerateTokenCommandHandler),
        typeof(GetTenantStatusQuery),
        typeof(GetTenantStatusQueryHandler),
        typeof(GhaylInsight.Modules.Auditing.Contracts.AuditEnvelope),
        typeof(GhaylInsight.Modules.Auditing.Persistence.AuditDbContext),
        typeof(GhaylInsight.Modules.Webhooks.Contracts.v1.CreateWebhookSubscription.CreateWebhookSubscriptionCommand),
        typeof(GhaylInsight.Modules.Webhooks.WebhooksModule),
        typeof(GhaylInsight.Modules.Billing.Contracts.BillingContractsMarker),
        typeof(GhaylInsight.Modules.Billing.BillingModule),
        typeof(GhaylInsight.Modules.Insight.Contracts.InsightContractsMarker),
        typeof(GhaylInsight.Modules.Catalog.Contracts.CatalogContractsMarker),
        typeof(GhaylInsight.Modules.Organizations.Contracts.OrganizationsContractsMarker),
        typeof(GhaylInsight.Modules.Workflows.Contracts.WorkflowsContractsMarker),
        typeof(GhaylInsight.Modules.Reporting.Contracts.ReportingContractsMarker),
        typeof(GhaylInsight.Modules.Insight.InsightModule),
        typeof(GhaylInsight.Modules.Catalog.CatalogModule),
        typeof(GhaylInsight.Modules.Organizations.OrganizationsModule),
        typeof(GhaylInsight.Modules.Workflows.WorkflowsModule),
        typeof(GhaylInsight.Modules.Reporting.ReportingModule),
        typeof(GhaylInsight.Modules.Tickets.Contracts.TicketsContractsMarker),
        typeof(GhaylInsight.Modules.Tickets.TicketsModule),
        typeof(GhaylInsight.Modules.Files.Contracts.v1.Commands.RequestUploadUrlCommand),
        typeof(GhaylInsight.Modules.Files.FilesModule),
        typeof(GhaylInsight.Modules.Chat.Contracts.v1.Commands.CreateChannelCommand),
        typeof(GhaylInsight.Modules.Chat.ChatModule),
        typeof(GhaylInsight.Modules.Notifications.Contracts.v1.Commands.MarkNotificationReadCommand),
        typeof(GhaylInsight.Modules.Notifications.NotificationsModule)];
});

var moduleAssemblies = new Assembly[]
{
    typeof(IdentityModule).Assembly,
    typeof(MultitenancyModule).Assembly,
    typeof(AuditingModule).Assembly,
    typeof(GhaylInsight.Modules.Files.FilesModule).Assembly,
    typeof(WebhooksModule).Assembly,
    typeof(BillingModule).Assembly,
    typeof(GhaylInsight.Modules.Insight.InsightModule).Assembly,
    typeof(CatalogModule).Assembly,
    typeof(OrganizationsModule).Assembly,
    typeof(WorkflowsModule).Assembly,
    typeof(ReportingModule).Assembly,
    typeof(TicketsModule).Assembly,
    typeof(GhaylInsight.Modules.Chat.ChatModule).Assembly,
    typeof(GhaylInsight.Modules.Notifications.NotificationsModule).Assembly,
};

builder.AddHeroPlatform(o =>
{
    o.EnableCaching = true;
    o.EnableMailing = true;
    o.EnableJobs = true;
    o.EnableQuotas = true;
    o.EnableSse = true;
    o.EnableRealtime = true;
});

// The transactional outbox is framework infrastructure with exactly one owner
// (EventingDbContext), so the host registers it once for every module (issue #1349).
builder.Services.AddEventingCore(builder.Configuration);

builder.AddModules(moduleAssemblies);

// Self-heal deployments carrying retired per-module `{module}-outbox-dispatcher` Hangfire recurring jobs
// (the outbox is now dispatched by OutboxDispatcherHostedService). No-op once the storage is clean.
builder.Services.AddHostedService<GhaylInsight.Api.OrphanedOutboxRecurringJobCleanupService>();

// Demo data is provisioned by the DbMigrator's `seed-demo` verb, not the API — the API never mutates data on startup.
// See src/Host/GhaylInsight.DbMigrator/README.md.

var app = builder.Build();

app.UseHeroMultiTenantDatabases();
app.UseHeroPlatform(p =>
{
    p.MapModules = true;
    p.ServeStaticFiles = true;
    p.UseQuotas = true;
    p.MapSseEndpoints = true;
    p.MapRealtime = true;
});

app.MapGet("/", () => Results.Ok(new { message = "hello world!" }))
   .WithTags("GhaylInsight")
   .AllowAnonymous();
await app.RunAsync();
