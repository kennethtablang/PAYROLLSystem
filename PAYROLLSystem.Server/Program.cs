using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PAYROLLSystem.Server.Common;
using PAYROLLSystem.Server.Data;
using PAYROLLSystem.Server.Data.Seed;
using PAYROLLSystem.Server.Domain.Identity;
using PAYROLLSystem.Server.Features.Attendance;
using PAYROLLSystem.Server.Features.Attendance.Import;
using PAYROLLSystem.Server.Features.Auth;
using PAYROLLSystem.Server.Features.Health;
using Serilog;

namespace PAYROLLSystem.Server
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Host.UseSerilog((context, services, configuration) => configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services));

            var connectionString = builder.Configuration.GetConnectionString("PayrollDb")
                ?? throw new InvalidOperationException(
                    "Connection string 'PayrollDb' was not found in configuration.");

            builder.Services.AddDbContext<PayrollDbContext>(options =>
                options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUser, CurrentUser>();

            AddIdentity(builder);
            AddJwtAuthentication(builder);
            AddRateLimiting(builder);

            builder.Services.AddScoped<AuthService>();
            builder.Services.AddScoped<AttendanceService>();
            builder.Services.AddScoped<DtrImportService>();

            builder.Services.AddValidatorsFromAssemblyContaining<Program>();

            builder.Services
                .AddControllers(options => options.Filters.Add<ValidationFilter>())

                // Enums travel as their names, so an employment status or payslip line
                // category is readable in the API and survives a renumbering.
                .AddJsonOptions(options =>
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            builder.Services.AddProblemDetails();

            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            // "ready" checks reach out to dependencies; the bare liveness probe does not.
            builder.Services.AddHealthChecks()
                .AddDbContextCheck<PayrollDbContext>("database", tags: ["ready"]);

            var app = builder.Build();

            // Migrate and seed before serving traffic. Demo employees are development-only.
            DbInitializer.InitializeAsync(
                    app.Services,
                    app.Configuration,
                    app.Environment.IsDevelopment(),
                    includeDemoData: app.Environment.IsDevelopment())
                .GetAwaiter()
                .GetResult();

            app.UseSerilogRequestLogging();
            app.UseExceptionHandler();
            app.UseStatusCodePages();

            app.UseDefaultFiles();
            app.MapStaticAssets();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            // Liveness: is the process up and serving?
            app.MapHealthChecks("/api/health", new HealthCheckOptions
            {
                Predicate = _ => false,
                ResponseWriter = HealthResponseWriter.Write
            });

            // Readiness: is the database reachable too?
            app.MapHealthChecks("/api/health/ready", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready"),
                ResponseWriter = HealthResponseWriter.Write
            });

            app.MapFallbackToFile("/index.html");

            app.Run();
        }

        private static void AddIdentity(WebApplicationBuilder builder)
        {
            builder.Services
                .AddIdentityCore<AppUser>(options =>
                {
                    options.Password.RequiredLength = 10;
                    options.Password.RequireDigit = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireNonAlphanumeric = true;

                    // Five failed attempts, then a 15-minute lockout.
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.Lockout.AllowedForNewUsers = true;

                    options.User.RequireUniqueEmail = false;
                })
                .AddRoles<AppRole>()
                .AddEntityFrameworkStores<PayrollDbContext>()
                .AddDefaultTokenProviders();
        }

        private static void AddJwtAuthentication(WebApplicationBuilder builder)
        {
            builder.Services
                .AddOptions<JwtOptions>()
                .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.AddSingleton<ITokenService, TokenService>();

            var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
                ?? throw new InvalidOperationException(
                    "The 'Jwt' configuration section is missing. Set Jwt:SigningKey before starting.");

            if (jwt.SigningKey.Length < 32)
            {
                throw new InvalidOperationException(
                    "Jwt:SigningKey must be at least 32 characters. Supply it through an " +
                    "environment variable (Jwt__SigningKey) or user-secrets — not in a " +
                    "configuration file that ships with the code.");
            }

            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwt.Issuer,
                        ValidAudience = jwt.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwt.SigningKey)),

                        // No grace period on expiry — a 15-minute token should mean 15 minutes.
                        ClockSkew = TimeSpan.Zero
                    };
                });

            builder.Services.AddAuthorization();
        }

        private static void AddRateLimiting(WebApplicationBuilder builder)
        {
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Throttles credential stuffing per source address, on top of the
                // per-account lockout Identity applies.
                options.AddPolicy("auth", context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(1)
                        }));
            });
        }
    }
}
