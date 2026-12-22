// Copyright (c) 2026 AccelByte Inc. All Rights Reserved.
// This is licensed software from AccelByte Inc, for limitations
// and restrictions contact your company contract manager.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Grpc.Core;

using AccelByte.Sdk.Api.Iam.Model;
using AccelByte.Sdk.Core;
using AccelByte.Sdk.Core.Client;
using AccelByte.Sdk.Core.Logging;
using AccelByte.Sdk.Core.Repository;
using AccelByte.Sdk.Core.Util;

namespace AccelByte.PluginArch.EventHandler.Demo.Server.Tests
{
    /// <summary>
    /// An SDK HTTP client that answers every request with one canned response, so the real SDK
    /// operation (and its response parsing) runs without a network.
    /// </summary>
    public sealed class FakeHttpClient : IHttpClient
    {
        private readonly HttpStatusCode _code;
        private readonly string _body;

        public List<string> Paths { get; } = new();

        public FakeHttpClient(HttpStatusCode code, string body)
        {
            _code = code;
            _body = body;
        }

        public HttpResponse SendRequest(Operation operation, string baseUrl)
        {
            Paths.Add(operation.Path);
            return new HttpResponse(_code, "application/json", new MemoryStream(Encoding.UTF8.GetBytes(_body)));
        }

        public Task<HttpResponse> SendRequestAsync(Operation operation, string baseUrl)
            => Task.FromResult(SendRequest(operation, baseUrl));

        public IHttpClient SetLogger(IHttpLogger logger) => this;

        public bool UploadBinaryData(string url, byte[] dataToUpload, string contentType) => throw new NotSupportedException();

        public Task<bool> UploadBinaryDataAsync(string url, byte[] dataToUpload, string contentType) => throw new NotSupportedException();

        public byte[] DownloadBinaryData(string url) => throw new NotSupportedException();

        public Task<byte[]> DownloadBinaryDataAsync(string url) => throw new NotSupportedException();
    }

    /// <summary>A service provider whose SDK talks to a <see cref="FakeHttpClient"/>.</summary>
    public sealed class FakeAccelByteServiceProvider : IAccelByteServiceProvider
    {
        public const string Namespace = "test-namespace";
        public const string ItemId = "item-to-grant";

        public AccelByteSDK Sdk { get; }

        public AppSettingConfigRepository Config { get; }

        public string ItemIdToGrant => ItemId;

        public FakeHttpClient Http { get; }

        public FakeAccelByteServiceProvider(HttpStatusCode code, string body)
        {
            Http = new FakeHttpClient(code, body);
            Config = new AppSettingConfigRepository
            {
                BaseUrl = "http://platform.test",
                Namespace = Namespace,
                ItemIdToGrant = ItemId,
            };
            Sdk = AccelByteSDK.Builder
                .SetConfigRepository(Config)
                .SetHttpClient(Http)
                .SetTokenRepository(ClientToken())
                .UseDefaultCredentialRepository()
                .Build();
        }

        // The SDK will not send a request without a stored token; the fake client ignores its value.
        private static ITokenRepository ClientToken()
        {
            var tokens = new DefaultTokenRepository();
            tokens.StoreToken(LoginType.Client, new OauthmodelTokenResponseV3 { AccessToken = "test-token", ExpiresIn = 3600 });
            return tokens;
        }
    }

    /// <summary>Canned fulfillment responses.</summary>
    public static class Fulfillment
    {
        public const string Granted = "{\"entitlementSummaries\":[{\"id\":\"entitlement-1\",\"itemId\":\"item-to-grant\"}]}";
        public const string NothingGranted = "{\"entitlementSummaries\":[]}";
        public const string NoSummaries = "{}";
        public const string ServerError = "{\"errorCode\":20000,\"errorMessage\":\"internal server error\"}";
    }

    /// <summary>The smallest ServerCallContext an interceptor can run with.</summary>
    public sealed class FakeServerCallContext : ServerCallContext
    {
        private readonly string _method;

        public FakeServerCallContext(string method) => _method = method;

        protected override string MethodCore => _method;
        protected override string HostCore => "localhost";
        protected override string PeerCore => "ipv4:127.0.0.1:50000";
        protected override DateTime DeadlineCore => DateTime.MaxValue;
        protected override Metadata RequestHeadersCore { get; } = new Metadata();
        protected override CancellationToken CancellationTokenCore => CancellationToken.None;
        protected override Metadata ResponseTrailersCore { get; } = new Metadata();
        protected override Status StatusCore { get; set; }
        protected override WriteOptions? WriteOptionsCore { get; set; }
        protected override AuthContext AuthContextCore => new AuthContext(null, new Dictionary<string, List<AuthProperty>>());

        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options)
            => throw new NotSupportedException();

        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
    }
}
