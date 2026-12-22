// Copyright (c) 2023-2025 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using System;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Grpc.Core;
using AccelByte.IAM.Account;
using Google.Protobuf.WellKnownTypes;

using AccelByte.PluginArch.EventHandler.Demo.Server.Observability;

namespace AccelByte.PluginArch.EventHandler.Demo.Server.Services
{
    public class UserThirdPartyLoggedInService : UserAuthenticationUserThirdPartyLoggedInService.UserAuthenticationUserThirdPartyLoggedInServiceBase
    {
        private readonly IAccelByteServiceProvider _ABProvider;
        private readonly ILogger<UserThirdPartyLoggedInService> _Logger;

        public UserThirdPartyLoggedInService(
            ILogger<UserThirdPartyLoggedInService> logger,
            IAccelByteServiceProvider abProvider)
        {
            _ABProvider = abProvider;
            _Logger = logger;
        }

        public override Task<Empty> OnMessage(UserThirdPartyLoggedIn request, ServerCallContext context)
        {
            // The same span name as the other language ports of this app.
            using var activity = Obs.StartSpan("ThirdPartyLoginHandler.OnMessage");
            using var eventScope = Obs.TagEvent(_Logger,
                request.Id, request.Name, request.Namespace, request.UserId, request.TraceId);

            try
            {
                // The event's identity is on this line through the scope; the payload is not logged.
                _Logger.LogInformation("received an event");

                Entitlement.GrantEntitlement(
                    _ABProvider.Sdk,
                    _ABProvider.Sdk.Namespace,
                    request.UserId,
                    _ABProvider.ItemIdToGrant
                );

                return Task.FromResult(new Empty());
            }
            catch (Exception x) when (x is not RpcException)
            {
                // This span carries the event's identity and is stopped before the exception
                // reaches ExceptionHandlingInterceptor, so it is marked failed here. The exception
                // is rethrown unchanged: the caller gets the same result, and the interceptor still
                // writes the one ERROR line and marks the SERVER span.
                Obs.MarkFailed(activity, x, "failed to handle event");
                throw;
            }
        }
    }
}
