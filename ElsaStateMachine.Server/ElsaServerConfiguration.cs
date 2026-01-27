using Elsa.Common;
using Elsa.EntityFrameworkCore.Extensions;
using Elsa.EntityFrameworkCore.Modules.Identity;
using Elsa.EntityFrameworkCore.Modules.Management;
using Elsa.EntityFrameworkCore.Modules.Runtime;
using Elsa.Extensions;
using Elsa.Features.Services;
using ElsaStateMachine.Core.Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace ElsaStateMachine.Server;

/// <summary>
/// Elsa Server 配置擴充方法。
/// 將 Elsa 配置邏輯封裝在 C# 專案中，解決 VB.NET lambda 語法不相容問題。
/// </summary>
public static class ElsaServerConfiguration
{
    /// <summary>
    /// 新增 Elsa Server 服務到 DI 容器。
    /// </summary>
    /// <param name="services">服務集合</param>
    /// <param name="connectionString">資料庫連線字串</param>
    /// <param name="configure">額外的 Elsa 配置（如註冊 Workflows）</param>
    /// <returns>服務集合</returns>
    public static IServiceCollection AddElsaServer(
        this IServiceCollection services,
        string connectionString,
        Action<IModule>? configure = null)
    {
        services.AddElsa(elsa =>
        {
            // Workflow Management with SQLite
            elsa.UseWorkflowManagement(management =>
            {
                management.UseEntityFrameworkCore(ef =>
                {
                    ef.UseSqlite(connectionString);
                    ef.RunMigrations = true;
                });
            });

            // Workflow Runtime with SQLite
            elsa.UseWorkflowRuntime(runtime =>
            {
                runtime.UseEntityFrameworkCore(ef =>
                {
                    ef.UseSqlite(connectionString);
                    ef.RunMigrations = true;
                });
            });

            // Identity with SQLite
            elsa.UseIdentity(identity =>
            {
                identity.UseEntityFrameworkCore(ef =>
                {
                    ef.UseSqlite(connectionString);
                    ef.RunMigrations = true;
                });
                identity.TokenOptions = options =>
                {
                    options.SigningKey = "very-secure-signing-key-for-dev-only-12345";
                    options.AccessTokenLifetime = TimeSpan.FromDays(1);
                };
            });

            // Enable Default Authentication (JWT, Cookie, etc.)
            elsa.UseDefaultAuthentication(auth => { });

            // Enable Workflows API (FastEndpoints)
            elsa.UseWorkflowsApi();

            // 執行額外的配置（如註冊 Workflows）
            configure?.Invoke(elsa);
        });

        // 註冊核心領域服務 (Repository, Domain Service)
        services.AddCoreDomainServices();

        // 暫時註解：待確認正確介面後啟用
        // services.AddScoped<Elsa.Identity.Contracts.IIdentityTokenService, CustomIdentityTokenService>();

        // 註冊 Startup Task 自動建立預設用戶
        services.AddStartupTask<CreateDefaultUserTask>();

        // OpenTelemetry Configuration
        // Note: For now we use Console Exporter for verification. Ideally configurable.
        services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource("Elsa.Workflows.Runtime")
                    .AddSource("Elsa.Workflows.Management")
                    .AddSource(Core.Telemetry.TelemetryConstants.ServiceName) // Domain Services
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddOtlpExporter(options => 
                    {
                        options.Endpoint = new Uri("http://localhost:4317");
                    });
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(Core.Telemetry.TelemetryConstants.ServiceName) // Domain Services Meters
                    .AddAspNetCoreInstrumentation()
                    .AddOtlpExporter(options => 
                    {
                        options.Endpoint = new Uri("http://localhost:4317");
                    });
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddPrometheusExporter(); // Scrape endpoint: /metrics
            });

        return services;
    }
    /// <summary>
    /// 配置 FastEndpoints 並包含 Elsa 必要的 Assembly。
    /// </summary>
    /// <param name="services">服務集合</param>
    /// <param name="additionalAssemblies">額外需要掃描的 Assembly（如 Program）</param>
    /// <returns>服務集合</returns>
    public static IServiceCollection AddElsaFastEndpoints(
        this IServiceCollection services,
        params System.Reflection.Assembly[] additionalAssemblies)
    {
        // 自動掃描所有已加載的 Elsa 相關 Assembly
        var elsaAssemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(x => x.GetName().Name?.StartsWith("Elsa") == true)
            .ToArray();

        // 如果掃描不到（可能尚未加載），手動加入核心 Assembly 以觸發加載
        if (elsaAssemblies.Length < 5)
        {
            var coreAssemblies = new[]
            {
                typeof(Elsa.Workflows.Api.Features.WorkflowsApiFeature).Assembly,
                typeof(Elsa.Workflows.Management.Features.WorkflowManagementFeature).Assembly,
                typeof(Elsa.Workflows.Runtime.Features.WorkflowRuntimeFeature).Assembly,
                typeof(Elsa.Identity.Entities.User).Assembly
            };
            elsaAssemblies = elsaAssemblies.Concat(coreAssemblies).Distinct().ToArray();
        }

        var allAssemblies = elsaAssemblies.Concat(additionalAssemblies).Distinct().ToArray();

        // 配置 FastEndpoints
        services.AddFastEndpoints(options =>
        {
            options.Assemblies = allAssemblies;
        });

        return services;
    }

    /// <summary>
    /// 啟用 Elsa Workflows API (Pipeline 配置)。
    /// </summary>
    /// <param name="app">Web Application</param>
    /// <returns>Web Application</returns>
    public static WebApplication UseElsaFastEndpointsApi(this WebApplication app)
    {
        app.UseWorkflowsApi();
        return app;
    }

    /// <summary>
    /// 啟用 OpenTelemetry Prometheus Scraping Endpoint.
    /// 路徑: /metrics
    /// </summary>
    public static WebApplication UseElsaOpenTelemetry(this WebApplication app)
    {
        app.UseOpenTelemetryPrometheusScrapingEndpoint();
        return app;
    }
}
