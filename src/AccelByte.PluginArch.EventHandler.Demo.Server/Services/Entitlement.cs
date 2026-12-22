// Copyright (c) 2023-2025 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using AccelByte.Sdk.Api.Platform.Model;
using AccelByte.Sdk.Api;
using AccelByte.Sdk.Core;

namespace AccelByte.PluginArch.EventHandler.Demo.Server.Services
{
    public static class Entitlement
    {
        /// <summary>
        /// Grants one unit of <paramref name="itemId"/> to the user. The SDK's HTTP call runs
        /// inside the caller's span, so it shows up in the event's trace as a child span.
        ///
        /// <para>Failures are thrown, not logged: ExceptionHandlingInterceptor reports them once.</para>
        /// </summary>
        public static void GrantEntitlement(
            AccelByteSDK sdk,
            string @namespace,
            string userId,
            string itemId)
        {
            var fulfillmentRequest = new FulfillmentRequest()
            {
                ItemId = itemId,
                Quantity = 1,
                Source = FulfillmentRequestSource.REWARD
            };
            
            sdk.Platform.Fulfillment.FulfillItemOp
                .Execute(fulfillmentRequest, @namespace, userId);
        }
    }
}
