// Copyright (c) 2023-2025 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using System;
using Microsoft.Extensions.Configuration;

using AccelByte.Sdk.Core.Logging;
using AccelByte.Sdk.Core.Repository;

namespace AccelByte.PluginArch.EventHandler.Demo.Server
{
    public class AppSettingConfigRepository : IConfigRepository
    {
        public string BaseUrl { get; set; } = String.Empty;

        public string ClientId { get; set; } = String.Empty;

        public string ClientSecret { get; set; } = String.Empty;

        public string AppName { get; set; } = String.Empty;

        public string TraceIdVersion { get; set; } = String.Empty;

        public string Namespace { get; set; } = String.Empty;

        public bool EnableTraceId { get; set; } = false;

        public bool EnableUserAgentInfo { get; set; } = false;

        public string ResourceName { get; set; } = "";

        public string ServiceName { get; set; } = "";

        public IHttpLogger? Logger { get; set; } = null;

        /// <summary>
        /// The app's name outside tracing: the Prometheus <c>application</c> label, and
        /// <see cref="ServiceName"/> (which the AccelByte SDK does not read). Unchanged from before
        /// the observability standard, so existing dashboards and alerts still match the label.
        /// Only the trace <c>service.name</c> (<c>Telemetry.ServiceName</c>) is
        /// <c>OTEL_SERVICE_NAME</c> as given.
        /// </summary>
        /// <remarks>
        /// Empty counts as unset, as in <c>Telemetry.ResolveServiceName</c>: .env.template ships
        /// <c>OTEL_SERVICE_NAME=</c>, which must not give <c>extend-app-eh-</c>.
        /// </remarks>
        public static string AppServiceName(string? otelServiceName) =>
            string.IsNullOrWhiteSpace(otelServiceName)
                ? "extend-app-event-handler"
                : $"extend-app-eh-{otelServiceName.Trim().ToLower()}";

        public string ItemIdToGrant { get; set; } = String.Empty;

        public void ReadEnvironmentVariables()
        {
            string? abBaseUrl = Environment.GetEnvironmentVariable("AB_BASE_URL");
            if ((abBaseUrl != null) && (abBaseUrl.Trim() != String.Empty))
                BaseUrl = abBaseUrl.Trim();

            string? abClientId = Environment.GetEnvironmentVariable("AB_CLIENT_ID");
            if ((abClientId != null) && (abClientId.Trim() != String.Empty))
                ClientId = abClientId.Trim();

            string? abClientSecret = Environment.GetEnvironmentVariable("AB_CLIENT_SECRET");
            if ((abClientSecret != null) && (abClientSecret.Trim() != String.Empty))
                ClientSecret = abClientSecret.Trim();

            string? abNamespace = Environment.GetEnvironmentVariable("AB_NAMESPACE");
            if ((abNamespace != null) && (abNamespace.Trim() != String.Empty))
                Namespace = abNamespace.Trim();

            ServiceName = AppServiceName(Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME"));

            string? appResourceName = Environment.GetEnvironmentVariable("APP_RESOURCE_NAME");
            if (appResourceName == null)
                appResourceName = "EVENTHANDLEREXTENDAPP";
            ResourceName = appResourceName;

            string? itemIdToGrant = Environment.GetEnvironmentVariable("ITEM_ID_TO_GRANT");
            if ((itemIdToGrant != null) && (itemIdToGrant.Trim() != String.Empty))
                ItemIdToGrant = itemIdToGrant.Trim();
        }
    }
}
