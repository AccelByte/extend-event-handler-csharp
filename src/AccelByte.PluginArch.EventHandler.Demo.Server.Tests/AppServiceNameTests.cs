// Copyright (c) 2026 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using System;

using Xunit;

namespace AccelByte.PluginArch.EventHandler.Demo.Server.Tests
{
    /// <summary>
    /// The Prometheus "application" label (and the SDK config's ServiceName) keep the value they
    /// had before the observability standard.
    /// </summary>
    public class AppServiceNameTests
    {
        [Theory]
        [InlineData(null, "extend-app-event-handler")]
        [InlineData("", "extend-app-event-handler")]
        [InlineData("   ", "extend-app-event-handler")]
        [InlineData("My-App ", "extend-app-eh-my-app")]
        public void The_metrics_label_and_SDK_service_name_keep_their_old_value(string? otelServiceName, string expected)
        {
            Assert.Equal(expected, AppSettingConfigRepository.AppServiceName(otelServiceName));

            var saved = Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME");
            Environment.SetEnvironmentVariable("OTEL_SERVICE_NAME", otelServiceName);
            try
            {
                var config = new AppSettingConfigRepository();
                config.ReadEnvironmentVariables();
                Assert.Equal(expected, config.ServiceName);
            }
            finally
            {
                Environment.SetEnvironmentVariable("OTEL_SERVICE_NAME", saved);
            }
        }
    }
}
