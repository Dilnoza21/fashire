using System.Text.Json.Serialization;
using Fashire.Host.Api.BackgroundJobs;
using Fashire.Host.Api.Hubs;
using Fashire.Host.Api.Infrastructure;
using Fashire.Host.Api.Persistence;
using Fashire.Host.Api.Seed;
using Fashire.Modules.AiAssistant;
using Fashire.Modules.Billing;
using Fashire.Modules.Chat;
using Fashire.Modules.Contracts;
using Fashire.Modules.Identity;
using Fashire.Modules.Identity.Services;
using Fashire.Modules.Jobs;
using Fashire.Modules.Portfolio;
using Fashire.Shared.Auth;
using Fashire.Shared.Storage;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Minio;
using Fashire.Modules.Contracts.Jobs;
using Fashire.Modules.Portfolio.Jobs;
using Fashire.Modules.Billing.Gateways;
using Fashire.Shared.Jobs;
using Fashire.Shared.Realtime;
using Microsoft.AspNetCore.HttpOverrides;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var postgres = config.GetConnectionString("Postgres")!;

// ---------- Persistence ----------
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(postgres, npg => npg.EnableRetryOnFailure(3)));
builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<AppDbContext>());
// ---------- Redis: OTP codes + refresh tokens (IDistributedCache), SignalR backplane, presence ----------
var redisConnection = config.GetConnectionString("Redis")!;
var redisOptions = ConfigurationOptions.Parse(redisConnection);
redisOptions.AbortOnConnectFail = false;
var redis = await ConnectionMultiplexer.ConnectAsync(redisOptions);
builder.Services.AddSingleton<IConnectionMultiplexer>(redis);
builder.Services.AddStackExchangeRedisCache(o =>
{
    o.InstanceName = "fashire:";
    o.ConnectionMultiplexerFactory = () => Task.FromResult<IConnectionMultiplexer>(redis);
});
builder.Services.AddSingleton<PresenceTracker>();

// ---------- Storage (MinIO / S3) ----------
builder.Services.Configure<MinioOptions>(config.GetSection(MinioOptions.Section));
var minio = config.GetSection(MinioOptions.Section).Get<MinioOptions>() ?? new MinioOptions();
builder.Services.AddMinio(c => c.WithEndpoint(minio.Endpoint).WithCredentials(minio.AccessKey, minio.SecretKey).WithSSL(minio.UseSsl).Build());
builder.Services.AddSingleton<MinioFileStorage>();
builder.Services.AddSingleton<IFileStorage>(sp => sp.GetRequiredService<MinioFileStorage>());

// ---------- Modules ----------
builder.Services
    .AddIdentityModule(config)
    .AddAiAssistantModule(config)
    .AddBillingModule(config)
    .AddPortfolioModule()
    .AddJobsModule()
    .AddContractsModule()
    .AddChatModule();
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(AppDbContext.ModuleAssemblies));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<FashionShowcaseSeeder>();
builder.Services.AddScoped<DatabaseSeeder>();
builder.Services.AddScoped<SeedPhotos>();
builder.Services.AddScoped<MaintenanceJobs>();
builder.Services.AddScoped<PortfolioAiTaggingJob>();
builder.Services.AddScoped<ContractPreviewJob>();
builder.Services.AddSingleton<ChatNotifier>();
builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();

// ---------- Auth (JWT, also for SignalR via ?access_token=) ----------
var jwt = config.GetSection(JwtOptions.Section).Get<JwtOptions>()!;
if (jwt.Secret.Length < 32) throw new InvalidOperationException("Jwt:Secret must be at least 32 characters");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Audience,
        IssuerSigningKey = jwt.SigningKey,
        NameClaimType = System.Security.Claims.ClaimTypes.Name,
        RoleClaimType = System.Security.Claims.ClaimTypes.Role,
        ClockSkew = TimeSpan.FromMinutes(1),
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            var token = ctx.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments("/hubs")) ctx.Token = token;
            return Task.CompletedTask;
        },
    };
});
builder.Services.AddAuthorization();

// ---------- API, SignalR, CORS, Swagger ----------
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR()
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    // Redis backplane: messages reach users connected to any API instance.
    .AddStackExchangeRedis(o =>
    {
        o.Configuration.ChannelPrefix = RedisChannel.Literal("fashire-signalr");
        o.ConnectionFactory = _ => Task.FromResult<IConnectionMultiplexer>(redis);
    });
// Behind a reverse proxy (nginx on the same host) the real client IP is needed for the Payme/Click IP allow-lists.
builder.Services.Configure<ForwardedHeadersOptions>(o => o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = 60 * 1024 * 1024);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 60 * 1024 * 1024);

var allowedOrigins = config.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    // Next.js on :3000 plus any local / LAN / Android-emulator origin (Flutter web & dev tools), with credentials for SignalR.
    .SetIsOriginAllowed(origin =>
        allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase) ||
        (Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
         (uri.IsLoopback || uri.Host == "10.0.2.2" || uri.Host.StartsWith("192.168.") || uri.Host.StartsWith("10."))))
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Fashire API",
        Version = "v1",
        Description = "Moda dizaynerlari uchun kafolatli (escrow) frilans platformasi — MVP backend. " +
                      "Demo: POST /api/auth/demo-login {\"role\":\"Client\"} yoki OTP 12345.",
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "JWT from /api/auth/verify-otp or /api/auth/demo-login",
    });
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] });
    var xml = Path.Combine(AppContext.BaseDirectory, "Fashire.Host.Api.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);
});

// ---------- Hangfire (PostgreSQL storage) ----------
var hangfireEnabled = config.GetValue("Hangfire:Enabled", true);
if (hangfireEnabled)
{
    builder.Services.AddHangfire(h => h
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(o => o.UseNpgsqlConnection(postgres)));
    builder.Services.AddHangfireServer(o => o.WorkerCount = 4);
    builder.Services.AddSingleton<IJobScheduler, HangfireJobScheduler>();
}
else
{
    builder.Services.AddSingleton<IJobScheduler, InlineJobScheduler>();
}

var app = builder.Build();

// ---------- Startup: migrate, buckets, seed ----------
await InitializeAsync(app);

app.UseForwardedHeaders();
app.UseSwagger();
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/swagger/v1/swagger.json", "Fashire API v1");
    o.DocumentTitle = "Fashire API";
});
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ok" }) : Results.Problem("database unavailable"))
    .ExcludeFromDescription();

if (hangfireEnabled)
{
    app.MapHangfireDashboard("/hangfire"); // local requests only (default filter)
    var jobs = app.Services.GetRequiredService<IRecurringJobManager>();
    jobs.AddOrUpdate<MaintenanceJobs>("escrow-auto-release", j => j.AutoReleaseContractsAsync(), Cron.Hourly());
    jobs.AddOrUpdate<MaintenanceJobs>("expire-paid-features", j => j.ExpirePaidFeaturesAsync(), Cron.Hourly());
}

app.Run();

static async Task InitializeAsync(WebApplication app)
{
    var log = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    for (var attempt = 1; ; attempt++)
    {
        try { await db.Database.MigrateAsync(); break; }
        catch (Exception ex) when (attempt < 10)
        {
            log.LogWarning("Database not ready ({Message}), retry {Attempt}/10…", ex.Message, attempt);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }

    try { await scope.ServiceProvider.GetRequiredService<MinioFileStorage>().EnsureBucketsAsync(CancellationToken.None); }
    catch (Exception ex) { log.LogError(ex, "MinIO bucket initialization failed – file uploads will not work until MinIO is reachable"); }

    await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync(CancellationToken.None);

    try { await app.Services.GetRequiredService<PresenceTracker>().ResetAsync(); }
    catch (Exception ex) { log.LogWarning(ex, "Redis unavailable – presence not reset"); }

    var payments = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<PaymentOptions>>().Value;
    if (payments.Payme.IsConfigured && payments.Payme.AllowedIps.Length == 0 || payments.Click.IsConfigured && payments.Click.AllowedIps.Length == 0)
        log.LogWarning("Payment callbacks accept any source IP: set Payments:Payme:AllowedIps / Payments:Click:AllowedIps in production");
}

public partial class Program;
