// Copyright (c) 2026 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using System.Threading.Tasks;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using Grpc.Core;
using Xunit;

namespace AccelByte.PluginArch.EventHandler.Demo.Server.Tests
{
    /// <summary>DebugLoggerServerInterceptor.UnaryServerHandler.</summary>
    public class DebugLoggerInterceptorTests
    {
        private const string Method = "/accelbyte.iam.account.v1.UserAuthenticationUserLoggedInService/OnMessage";

        private static DebugLoggerServerInterceptor NewInterceptor(ListLogger<DebugLoggerServerInterceptor> log)
            => new DebugLoggerServerInterceptor(log, new ConfigurationBuilder().Build());

        [Fact]
        public async Task A_call_is_passed_through_with_a_debug_line_before_and_after()
        {
            var log = new ListLogger<DebugLoggerServerInterceptor>();
            var context = new FakeServerCallContext(Method);

            var result = await NewInterceptor(log).UnaryServerHandler<string, string>(
                "request", context, (request, _) => Task.FromResult(request + "-handled"));

            Assert.Equal("request-handled", result);
            Assert.Equal(2, log.Entries.Count);
            Assert.All(log.Entries, e => Assert.Equal(LogLevel.Debug, e.Level));
            Assert.All(log.Entries, e => Assert.Contains(Method, e.Message));
        }

        [Fact]
        public async Task A_failed_call_is_passed_through_unchanged_and_not_logged_again()
        {
            var log = new ListLogger<DebugLoggerServerInterceptor>();
            var context = new FakeServerCallContext(Method);

            var thrown = await Assert.ThrowsAsync<RpcException>(() => NewInterceptor(log).UnaryServerHandler<string, string>(
                "request", context, (_, _) => throw new RpcException(new Status(StatusCode.Internal, "failed to grant entitlement"))));

            Assert.Equal(StatusCode.Internal, thrown.StatusCode);
            Assert.Equal("failed to grant entitlement", thrown.Status.Detail);
            // The handler already reported the error; the interceptor adds only its "started" line.
            var entry = Assert.Single(log.Entries);
            Assert.Equal(LogLevel.Debug, entry.Level);
        }
    }
}
