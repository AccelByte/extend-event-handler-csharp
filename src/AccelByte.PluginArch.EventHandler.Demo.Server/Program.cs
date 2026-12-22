// Copyright (c) 2023-2025 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using System;
using System.Collections.Generic;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using Prometheus;
using AccelByte.PluginArch.EventHandler.Demo.Server.Observability;
using AccelByte.PluginArch.EventHandler.Demo.Server.Services;

namespace AccelByte.PluginArch.EventHandler.Demo.Server
{
    public class Program
    {
        public static int Main(string[] args)
        {
            // Not Telemetry.ServiceName: the metrics label keeps the value it had before the
            // observability standard, so existing dashboards still match it.
            string appServiceName = AppSettingConfigRepository.AppServiceName(
                Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME"));

            Metrics.DefaultRegistry.SetStaticLabels(new Dictionary<string, string>()
            {
                { "application", appServiceName }
            });

            var builder = WebApplication.CreateBuilder(args);
            builder.Configuration.AddEnvironmentVariables("ABSERVER_");
            builder.WebHost.ConfigureKestrel(opt =>
            {
                opt.AllowAlternateSchemes = true;
            });

            // JSON logs with trace_id and span_id. LOG_LEVEL applies to the app's own logs.
            builder.Logging.AddExtendLogging(
                Environment.GetEnvironmentVariable("LOG_FORMAT"),
                Environment.GetEnvironmentVariable("LOG_LEVEL"));

            builder.Services
                .AddSingleton<IAccelByteServiceProvider, DefaultAccelByteServiceProvider>();

            // Tracing stays disabled until OTEL_EXPORTER_OTLP_ENDPOINT is set; the app starts
            // normally either way.
            builder.Services.AddExtendObservability(
                version: EnvOrDefault("APP_VERSION", "dev"),
                appType: Telemetry.AppTypeEventHandler,
                agsNamespace: EnvOrDefault("AB_NAMESPACE", "accelbyte"));

            // Additional configuration is required to successfully run gRPC on macOS.
            // For instructions on how to configure Kestrel and gRPC clients on macOS, visit https://go.microsoft.com/fwlink/?linkid=2099682

            builder.Services.AddGrpcHealthChecks()
                .AddCheck("Health", () => HealthCheckResult.Healthy());

            builder.Services.AddGrpc((opts) =>
            {
                opts.Interceptors.Add<ExceptionHandlingInterceptor>();
                opts.Interceptors.Add<DebugLoggerServerInterceptor>();
            });
            builder.Services.AddGrpcReflection();

            var app = builder.Build();
            var logger = app.Services.GetRequiredService<ILogger<Program>>();

            var abProvider = app.Services.GetService<IAccelByteServiceProvider>();
            if (abProvider == null)
            {
                logger.LogError("IAccelByteServiceProvider is not registered in the service container.");
                Environment.Exit(1);
            }

            var itemIdToGrant = abProvider.Config?.ItemIdToGrant;
            if (string.IsNullOrEmpty(itemIdToGrant))
            {
                logger.LogError("ITEM_ID_TO_GRANT environment variable is required.");
                Environment.Exit(1);
            }

            app.UseGrpcMetrics();
            app.MapGrpcService<UserLoggedInService>();
            app.MapGrpcService<UserThirdPartyLoggedInService>();
            app.MapGrpcReflectionService();
            app.MapGrpcHealthChecksService();
            app.MapMetrics();
            app.Run();

            return 0;
        }

        private static string EnvOrDefault(string name, string fallback)
        {
            string? value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }
    }
}