// Copyright (c) 2026 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using System;
using System.Net;

using Xunit;

using AccelByte.Sdk.Core;

using AccelByte.PluginArch.EventHandler.Demo.Server.Services;

namespace AccelByte.PluginArch.EventHandler.Demo.Server.Tests
{
    /// <summary>Entitlement.GrantEntitlement, run through the real SDK operation.</summary>
    public class EntitlementTests
    {
        private static void Grant(FakeAccelByteServiceProvider ab)
            => Entitlement.GrantEntitlement(ab.Sdk, ab.Sdk.Namespace, "user-1", ab.ItemIdToGrant);

        [Fact]
        public void A_granted_item_returns_normally_after_one_fulfillment_call()
        {
            var ab = new FakeAccelByteServiceProvider(HttpStatusCode.OK, Fulfillment.Granted);

            Grant(ab);

            var path = Assert.Single(ab.Http.Paths);
            Assert.EndsWith("/fulfillment", path);
        }

        [Theory]
        [InlineData(HttpStatusCode.OK, Fulfillment.NothingGranted)]
        [InlineData(HttpStatusCode.OK, Fulfillment.NoSummaries)]
        [InlineData(HttpStatusCode.NoContent, "")]
        public void A_result_with_no_entitlement_returns_normally_as_on_master(HttpStatusCode code, string body)
        {
            var ab = new FakeAccelByteServiceProvider(code, body);

            Grant(ab);

            Assert.Single(ab.Http.Paths);
        }

        [Fact]
        public void A_failed_platform_call_is_thrown_not_swallowed()
        {
            var ab = new FakeAccelByteServiceProvider(HttpStatusCode.InternalServerError, Fulfillment.ServerError);

            Assert.Throws<HttpResponseException>(() => Grant(ab));
        }
    }
}
