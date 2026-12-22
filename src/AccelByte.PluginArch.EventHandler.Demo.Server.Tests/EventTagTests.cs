// Copyright (c) 2026 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.Extensions.Logging;

using Xunit;

using AccelByte.PluginArch.EventHandler.Demo.Server.Observability;

namespace AccelByte.PluginArch.EventHandler.Demo.Server.Tests
{
    /// <summary>
    /// Obs.TagEvent: the event's identity goes on the span and into the log scope, and empty
    /// values are left out.
    /// </summary>
    public class EventTagTests
    {
        [Fact]
        public void TagEvent_sets_the_event_identity_on_the_span_and_the_log_scope()
        {
            using var spans = new SpanCollector();
            var log = new ScopeLogger();

            using (Obs.StartSpan("Test.TagEvent"))
            using (Obs.TagEvent(log, "event-1", "userLoggedIn", "my-namespace", "user-1", "ags-trace-1"))
            {
            }

            var span = Assert.Single(spans.Stopped);
            Assert.Equal("event-1", span.GetTagItem(Telemetry.MessagingMessageId));
            Assert.Equal("userLoggedIn", span.GetTagItem(Telemetry.ExtendEventName));
            Assert.Equal("my-namespace", span.GetTagItem(Telemetry.AgsNamespace));
            Assert.Equal("user-1", span.GetTagItem(Telemetry.AgsUserId));
            Assert.Equal("ags-trace-1", span.GetTagItem(Telemetry.AgsTraceId));

            var scope = Assert.Single(log.Scopes);
            Assert.Equal("event-1", scope[Telemetry.MessagingMessageId]);
            Assert.Equal("user-1", scope[Telemetry.AgsUserId]);
        }

        [Fact]
        public void TagEvent_leaves_out_empty_values()
        {
            using var spans = new SpanCollector();
            var log = new ScopeLogger();

            using (Obs.StartSpan("Test.TagEvent"))
            using (Obs.TagEvent(log, "event-1", "userLoggedIn", "my-namespace", "user-1", ""))
            {
            }

            var span = Assert.Single(spans.Stopped);
            Assert.Null(span.GetTagItem(Telemetry.AgsTraceId));
            Assert.DoesNotContain(Telemetry.AgsTraceId, Assert.Single(log.Scopes).Keys);
        }

        private sealed class ScopeLogger : ILogger
        {
            public List<IReadOnlyDictionary<string, object?>> Scopes { get; } = new();

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            {
                if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
                {
                    Scopes.Add(pairs.ToDictionary(p => p.Key, p => p.Value));
                }
                return null;
            }

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
            }
        }
    }
}
