// Copyright (c) 2026 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Grpc.Core;
using Xunit;

using AccelByte.IAM.Account;
using AccelByte.Sdk.Core;
using Google.Protobuf.WellKnownTypes;

using AccelByte.PluginArch.EventHandler.Demo.Server.Observability;
using AccelByte.PluginArch.EventHandler.Demo.Server.Services;

namespace AccelByte.PluginArch.EventHandler.Demo.Server.Tests
{
    /// <summary>
    /// Both login event handlers, driven end to end through the real GrantEntitlement and the SDK
    /// fulfillment operation, with only the HTTP response faked.
    /// </summary>
    public class EventHandlerTests
    {
        private static UserLoggedIn LoginEvent() => new UserLoggedIn
        {
            Id = "event-1",
            Name = "userLoggedIn",
            Namespace = FakeAccelByteServiceProvider.Namespace,
            UserId = "user-1",
        };

        private static UserThirdPartyLoggedIn ThirdPartyLoginEvent() => new UserThirdPartyLoggedIn
        {
            Id = "event-2",
            Name = "userThirdPartyLoggedIn",
            Namespace = FakeAccelByteServiceProvider.Namespace,
            UserId = "user-1",
        };

        [Fact]
        public async Task Login_handler_lets_a_failed_grant_reach_the_caller_unchanged_and_it_is_reported_once()
        {
            using var spans = new SpanCollector();
            var log = new ListLogger<UserLoggedInService>();
            var interceptorLog = new ListLogger<ExceptionHandlingInterceptor>();
            var service = new UserLoggedInService(log,
                new FakeAccelByteServiceProvider(HttpStatusCode.InternalServerError, Fulfillment.ServerError));

            await AssertReportedOnce(interceptorLog, spans, "LoginHandler.OnMessage", LoginEvent().Name,
                () => service.OnMessage(LoginEvent(), null!));
            Assert.DoesNotContain(log.Entries, e => e.Level >= LogLevel.Warning);
        }

        [Fact]
        public async Task Third_party_login_handler_lets_a_failed_grant_reach_the_caller_unchanged_and_it_is_reported_once()
        {
            using var spans = new SpanCollector();
            var log = new ListLogger<UserThirdPartyLoggedInService>();
            var interceptorLog = new ListLogger<ExceptionHandlingInterceptor>();
            var service = new UserThirdPartyLoggedInService(log,
                new FakeAccelByteServiceProvider(HttpStatusCode.InternalServerError, Fulfillment.ServerError));

            await AssertReportedOnce(interceptorLog, spans, "ThirdPartyLoginHandler.OnMessage", ThirdPartyLoginEvent().Name,
                () => service.OnMessage(ThirdPartyLoginEvent(), null!));
            Assert.DoesNotContain(log.Entries, e => e.Level >= LogLevel.Warning);
        }

        [Fact]
        public async Task Login_handler_returns_normally_when_nothing_was_granted_as_on_master()
        {
            var log = new ListLogger<UserLoggedInService>();
            var service = new UserLoggedInService(log,
                new FakeAccelByteServiceProvider(HttpStatusCode.OK, Fulfillment.NothingGranted));

            await service.OnMessage(LoginEvent(), null!);

            Assert.DoesNotContain(log.Entries, e => e.Level >= LogLevel.Warning);
        }

        [Fact]
        public async Task Login_handler_grants_the_configured_item_without_an_error()
        {
            using var spans = new SpanCollector();
            var log = new ListLogger<UserLoggedInService>();
            var ab = new FakeAccelByteServiceProvider(HttpStatusCode.OK, Fulfillment.Granted);
            var service = new UserLoggedInService(log, ab);

            await service.OnMessage(LoginEvent(), null!);

            Assert.Single(ab.Http.Paths);
            Assert.DoesNotContain(log.Entries, e => e.Level >= LogLevel.Warning);
            var span = Assert.Single(spans.Stopped, s => s.DisplayName == "LoginHandler.OnMessage");
            Assert.Equal(ActivityStatusCode.Unset, span.Status);
        }

        [Fact]
        public async Task Third_party_login_handler_grants_the_configured_item_without_an_error()
        {
            using var spans = new SpanCollector();
            var log = new ListLogger<UserThirdPartyLoggedInService>();
            var ab = new FakeAccelByteServiceProvider(HttpStatusCode.OK, Fulfillment.Granted);
            var service = new UserThirdPartyLoggedInService(log, ab);

            await service.OnMessage(ThirdPartyLoginEvent(), null!);

            Assert.Single(ab.Http.Paths);
            Assert.DoesNotContain(log.Entries, e => e.Level >= LogLevel.Warning);
            var span = Assert.Single(spans.Stopped, s => s.DisplayName == "ThirdPartyLoginHandler.OnMessage");
            Assert.Equal(ActivityStatusCode.Unset, span.Status);
        }

        /// <summary>
        /// Runs the handler the way the app does, behind ExceptionHandlingInterceptor: the SDK's
        /// exception reaches the caller unchanged (as on master), the SERVER span gets one error
        /// status and one exception event, and exactly one ERROR line is written.
        ///
        /// <para>The handler span, the one tagged with the event's identity, is marked failed too:
        /// a trace query for failed spans of an event name must find it.</para>
        /// </summary>
        private static async Task AssertReportedOnce(
            ListLogger<ExceptionHandlingInterceptor> interceptorLog, SpanCollector spans,
            string handlerSpanName, string eventName, Func<Task<Empty>> handler)
        {
            var interceptor = new ExceptionHandlingInterceptor(interceptorLog);
            using (Obs.StartSpan("Test.Server", ActivityKind.Server))
            {
                await Assert.ThrowsAsync<HttpResponseException>(() =>
                    interceptor.UnaryServerHandler<string, Empty>("request", null!, (_, _) => handler()));
            }

            var error = Assert.Single(interceptorLog.Entries, e => e.Level == LogLevel.Error);
            Assert.IsType<HttpResponseException>(error.Exception);

            var server = Assert.Single(spans.Stopped, s => s.DisplayName == "Test.Server");
            Assert.Equal(ActivityStatusCode.Error, server.Status);
            Assert.Single(server.Events, e => e.Name == "exception");

            var handlerSpan = Assert.Single(spans.Stopped, s => s.DisplayName == handlerSpanName);
            Assert.Equal(ActivityStatusCode.Error, handlerSpan.Status);
            Assert.Single(handlerSpan.Events, e => e.Name == "exception");
            Assert.Equal(nameof(HttpResponseException), handlerSpan.GetTagItem(Telemetry.ErrorType));
            Assert.Equal(eventName, handlerSpan.GetTagItem(Telemetry.ExtendEventName));
            Assert.Equal("user-1", handlerSpan.GetTagItem(Telemetry.AgsUserId));
        }
    }
}
