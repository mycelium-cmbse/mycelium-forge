// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakUserSyncClientTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Services.Keycloak
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    using Duende.AccessTokenManagement;

    using ErrorOr;

    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;

    using Moq;
    using Moq.Protected;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Outbox;
    using Mycelium.Forge.Services.Keycloak;

    [TestFixture]
    public class KeycloakUserSyncClientTestFixture
    {
        private const string SendAsync = "SendAsync";

        private Mock<HttpMessageHandler> httpMessageHandlerMock;
        private Mock<ILogger<KeycloakUserSyncClient>> loggerMock;
        private IOptions<KeycloakSyncOptions> options;
        private HttpClient httpClient;
        private KeycloakUserSyncClient client;

        [SetUp]
        public void SetUp()
        {
            this.httpMessageHandlerMock = new Mock<HttpMessageHandler>();
            this.loggerMock = new Mock<ILogger<KeycloakUserSyncClient>>();

            this.options = Options.Create(new KeycloakSyncOptions
            {
                BaseUrl = "http://localhost:8080/",
                Realm = "forge",
                ClientId = "forge-sync",
                ClientSecret = "secret"
            });

            this.httpClient = new HttpClient(this.httpMessageHandlerMock.Object);
            this.client = new KeycloakUserSyncClient(this.httpClient, this.options, this.loggerMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            this.httpClient.Dispose();
        }

        [Test]
        public async Task VerifyDuendeTokenManagementPipeline()
        {
            var userId = Guid.NewGuid();

            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Keycloak:BaseUrl", "http://keycloak:8080/auth/" },
                { "Keycloak:Realm", "forge" },
                { "Keycloak:ClientId", "forge-sync" },
                { "Keycloak:ClientSecret", "secret" }
            }).Build();

            // Case 1: Full DI pipeline trims whitespace-padded options, supports BaseUrl without trailing slash, caches client_credentials token across multiple UpdateUserAsync calls, and does not register IKeycloakSeedClient
            var paddedNoSlashConfiguration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Keycloak:BaseUrl", "  http://keycloak:8080/auth  " },
                { "Keycloak:Realm", "  forge  " },
                { "Keycloak:ClientId", "  forge-sync  " },
                { "Keycloak:ClientSecret", "  secret  " }
            }).Build();

            var tokenRequestCount = 0;
            string? capturedTokenUri = null;
            string? capturedTokenAuthorizationScheme = null;
            string? capturedTokenAuthorizationParameter = null;
            string? capturedTokenFormBody = null;
            List<(HttpMethod Method, string? Uri, string? Authorization)> adminRequests = [];

            var backChannelHandlerMock = new Mock<HttpMessageHandler>();

            backChannelHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).Returns(async (HttpRequestMessage req, CancellationToken ct) =>
            {
                Interlocked.Increment(ref tokenRequestCount);
                capturedTokenUri = req.RequestUri?.ToString();
                capturedTokenAuthorizationScheme = req.Headers.Authorization?.Scheme;
                capturedTokenAuthorizationParameter = req.Headers.Authorization?.Parameter;
                capturedTokenFormBody = req.Content != null ? await req.Content.ReadAsStringAsync(ct) : null;

                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent("{\"access_token\":\"duende-cached-token\",\"expires_in\":3600,\"token_type\":\"Bearer\"}", Encoding.UTF8, "application/json")
                };
            });

            var apiHandlerMock = new Mock<HttpMessageHandler>();

            apiHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ReturnsAsync((HttpRequestMessage req, CancellationToken _) =>
            {
                adminRequests.Add((req.Method, req.RequestUri?.ToString(), req.Headers.Authorization?.ToString()));

                if (req.Method == HttpMethod.Get)
                {
                    return new HttpResponseMessage
                    {
                        StatusCode = HttpStatusCode.OK,
                        Content = new StringContent($"{{\"id\":\"{userId}\",\"username\":\"alex-rivera\",\"createdTimestamp\":1700000000000,\"email\":\"alex@forge.local\"}}", Encoding.UTF8, "application/json")
                    };
                }

                return new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent };
            });

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddKeycloakUserSync(paddedNoSlashConfiguration);
            services.AddHttpClient(KeycloakUserSyncClient.SyncTokenBackChannelHttpClientName).ConfigurePrimaryHttpMessageHandler(() => backChannelHandlerMock.Object);
            services.AddHttpClient(nameof(IKeycloakUserSyncClient)).ConfigurePrimaryHttpMessageHandler(() => apiHandlerMock.Object);

            await using (var serviceProvider = services.BuildServiceProvider())
            {
                var seedClient = serviceProvider.GetService<IKeycloakSeedClient>();
                var syncClient = serviceProvider.GetRequiredService<IKeycloakUserSyncClient>();

                var firstResult = await syncClient.UpdateUserAsync(userId, "Alex", "Rivera", CancellationToken.None);
                var secondResult = await syncClient.UpdateUserAsync(userId, "Alex", "Updated", CancellationToken.None);

                var expectedAdminUri = $"http://keycloak:8080/auth/admin/realms/forge/users/{userId}";
                var expectedBasicCredentials = Convert.ToBase64String("forge-sync:secret"u8.ToArray());

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(seedClient, Is.Null);
                    Assert.That(firstResult.IsError, Is.False);
                    Assert.That(secondResult.IsError, Is.False);
                    Assert.That(tokenRequestCount, Is.EqualTo(1));
                    Assert.That(capturedTokenUri, Is.EqualTo("http://keycloak:8080/auth/realms/forge/protocol/openid-connect/token"));
                    Assert.That(capturedTokenFormBody, Does.Contain("grant_type=client_credentials"));
                    Assert.That(capturedTokenAuthorizationScheme, Is.EqualTo("Basic"));
                    Assert.That(capturedTokenAuthorizationParameter, Is.EqualTo(expectedBasicCredentials));
                    Assert.That(adminRequests, Has.Count.EqualTo(4));
                    Assert.That(adminRequests[0], Is.EqualTo((HttpMethod.Get, expectedAdminUri, "Bearer duende-cached-token")));
                    Assert.That(adminRequests[1], Is.EqualTo((HttpMethod.Put, expectedAdminUri, "Bearer duende-cached-token")));
                    Assert.That(adminRequests[2], Is.EqualTo((HttpMethod.Get, expectedAdminUri, "Bearer duende-cached-token")));
                    Assert.That(adminRequests[3], Is.EqualTo((HttpMethod.Put, expectedAdminUri, "Bearer duende-cached-token")));
                }
            }

            // Case 2: Token endpoint failures (500 and 401) leave request unauthenticated -> 401 Unauthorized -> transient outbox error
            HttpStatusCode[] failingTokenStatuses = [HttpStatusCode.InternalServerError, HttpStatusCode.Unauthorized];

            foreach (var failingTokenStatus in failingTokenStatuses)
            {
                var failingBackChannelHandlerMock = new Mock<HttpMessageHandler>();
                failingBackChannelHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = failingTokenStatus });

                var unauthenticatedApiHandlerMock = new Mock<HttpMessageHandler>();

                unauthenticatedApiHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ReturnsAsync((HttpRequestMessage req, CancellationToken _) => new HttpResponseMessage
                {
                    StatusCode = req.Headers.Authorization == null ? HttpStatusCode.Unauthorized : HttpStatusCode.OK
                });

                var failingServices = new ServiceCollection();
                failingServices.AddLogging();
                failingServices.AddKeycloakUserSync(configuration);
                failingServices.AddHttpClient(KeycloakUserSyncClient.SyncTokenBackChannelHttpClientName).ConfigurePrimaryHttpMessageHandler(() => failingBackChannelHandlerMock.Object);
                failingServices.AddHttpClient(nameof(IKeycloakUserSyncClient)).ConfigurePrimaryHttpMessageHandler(() => unauthenticatedApiHandlerMock.Object);

                await using var failingProvider = failingServices.BuildServiceProvider();
                var failingSyncClient = failingProvider.GetRequiredService<IKeycloakUserSyncClient>();

                var failureResult = await failingSyncClient.UpdateUserAsync(userId, "Alex", "Rivera", CancellationToken.None);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(failureResult.IsError, Is.True);
                    Assert.That(failureResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                    Assert.That(OutboxErrorClassifier.IsPermanentError(failureResult.Errors), Is.False);
                }
            }

            // Case 3: Short expires_in causes Duende to re-fetch a fresh token once cached token enters CacheLifetimeBuffer
            var expiringTokenCount = 0;
            List<string?> expiringAuthHeaders = [];
            var expiringBackChannelHandlerMock = new Mock<HttpMessageHandler>();

            expiringBackChannelHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() =>
            {
                var callNumber = Interlocked.Increment(ref expiringTokenCount);
                var tokenValue = callNumber == 1 ? "duende-short-lived-token" : "duende-refreshed-token";
                var expiresIn = callNumber == 1 ? 2 : 3600;

                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent($"{{\"access_token\":\"{tokenValue}\",\"expires_in\":{expiresIn},\"token_type\":\"Bearer\"}}", Encoding.UTF8, "application/json")
                };
            });

            var expiringApiHandlerMock = new Mock<HttpMessageHandler>();

            expiringApiHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ReturnsAsync((HttpRequestMessage req, CancellationToken _) =>
            {
                expiringAuthHeaders.Add(req.Headers.Authorization?.ToString());

                return req.Method == HttpMethod.Get
                    ? new HttpResponseMessage { StatusCode = HttpStatusCode.OK, Content = new StringContent($"{{\"id\":\"{userId}\",\"username\":\"alex-rivera\"}}", Encoding.UTF8, "application/json") }
                    : new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent };
            });

            var expiringServices = new ServiceCollection();
            var fakeTimeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
            expiringServices.AddLogging();
            expiringServices.AddSingleton<TimeProvider>(fakeTimeProvider);
            expiringServices.AddKeycloakUserSync(configuration);
            expiringServices.Configure<ClientCredentialsTokenManagementOptions>(x => x.CacheLifetimeBuffer = 1);
            expiringServices.AddHttpClient(KeycloakUserSyncClient.SyncTokenBackChannelHttpClientName).ConfigurePrimaryHttpMessageHandler(() => expiringBackChannelHandlerMock.Object);
            expiringServices.AddHttpClient(nameof(IKeycloakUserSyncClient)).ConfigurePrimaryHttpMessageHandler(() => expiringApiHandlerMock.Object);

            await using (var expiringProvider = expiringServices.BuildServiceProvider())
            {
                var expiringSyncClient = expiringProvider.GetRequiredService<IKeycloakUserSyncClient>();

                var initialResult = await expiringSyncClient.UpdateUserAsync(userId, "Alex", "First", CancellationToken.None);
                var cachedResult = await expiringSyncClient.UpdateUserAsync(userId, "Alex", "Second", CancellationToken.None);
                var countBeforeExpiry = expiringTokenCount;

                fakeTimeProvider.Advance(TimeSpan.FromMilliseconds(1200));

                var refreshedResult = await expiringSyncClient.UpdateUserAsync(userId, "Alex", "Third", CancellationToken.None);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(initialResult.IsError, Is.False);
                    Assert.That(cachedResult.IsError, Is.False);
                    Assert.That(refreshedResult.IsError, Is.False);
                    Assert.That(countBeforeExpiry, Is.EqualTo(1));
                    Assert.That(expiringTokenCount, Is.EqualTo(2));
                    Assert.That(expiringAuthHeaders, Has.Count.EqualTo(6));
                    Assert.That(expiringAuthHeaders[0], Is.EqualTo("Bearer duende-short-lived-token"));
                    Assert.That(expiringAuthHeaders[3], Is.EqualTo("Bearer duende-short-lived-token"));
                    Assert.That(expiringAuthHeaders[4], Is.EqualTo("Bearer duende-refreshed-token"));
                    Assert.That(expiringAuthHeaders[5], Is.EqualTo("Bearer duende-refreshed-token"));
                }
            }

            // Case 4: 401 Unauthorized from Keycloak triggers Duende token renewal and automatic retry on both GET and PUT
            var retryTokenCount = 0;
            List<string?> retryAuthHeaders = [];
            var retryBackChannelHandlerMock = new Mock<HttpMessageHandler>();

            retryBackChannelHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() =>
            {
                var callNumber = Interlocked.Increment(ref retryTokenCount);
                var tokenValue = callNumber == 1 ? "duende-revoked-token" : "duende-renewed-token";

                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent($"{{\"access_token\":\"{tokenValue}\",\"expires_in\":3600,\"token_type\":\"Bearer\"}}", Encoding.UTF8, "application/json")
                };
            });

            var retryApiHandlerMock = new Mock<HttpMessageHandler>();

            retryApiHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ReturnsAsync((HttpRequestMessage req, CancellationToken _) =>
            {
                var authorization = req.Headers.Authorization?.ToString();
                retryAuthHeaders.Add(authorization);

                if (authorization == "Bearer duende-revoked-token")
                {
                    return new HttpResponseMessage { StatusCode = HttpStatusCode.Unauthorized, RequestMessage = req };
                }

                return req.Method == HttpMethod.Get
                    ? new HttpResponseMessage { StatusCode = HttpStatusCode.OK, Content = new StringContent($"{{\"id\":\"{userId}\",\"username\":\"alex-rivera\"}}", Encoding.UTF8, "application/json") }
                    : new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent };
            });

            var retryServices = new ServiceCollection();
            retryServices.AddLogging();
            retryServices.AddKeycloakUserSync(configuration);
            retryServices.AddHttpClient(KeycloakUserSyncClient.SyncTokenBackChannelHttpClientName).ConfigurePrimaryHttpMessageHandler(() => retryBackChannelHandlerMock.Object);
            retryServices.AddHttpClient(nameof(IKeycloakUserSyncClient)).ConfigurePrimaryHttpMessageHandler(() => retryApiHandlerMock.Object);

            await using (var retryProvider = retryServices.BuildServiceProvider())
            {
                var retrySyncClient = retryProvider.GetRequiredService<IKeycloakUserSyncClient>();
                var retryResult = await retrySyncClient.UpdateUserAsync(userId, "Alex", "Retried", CancellationToken.None);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(retryResult.IsError, Is.False);
                    Assert.That(retryTokenCount, Is.EqualTo(2));
                    Assert.That(retryAuthHeaders, Is.EqualTo(["Bearer duende-revoked-token", "Bearer duende-renewed-token", "Bearer duende-renewed-token"]));
                }
            }

            // Case 4b: 401 Unauthorized on PUT triggers token renewal and retries PUT with the JSON payload preserved
            var putRetryTokenCount = 0;
            List<string?> putRetryAuthHeaders = [];
            List<string?> putRetryBodies = [];
            var putRetryBackChannelHandlerMock = new Mock<HttpMessageHandler>();

            putRetryBackChannelHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() =>
            {
                var callNumber = Interlocked.Increment(ref putRetryTokenCount);
                var tokenValue = callNumber == 1 ? "duende-put-revoked-token" : "duende-put-renewed-token";

                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent($"{{\"access_token\":\"{tokenValue}\",\"expires_in\":3600,\"token_type\":\"Bearer\"}}", Encoding.UTF8, "application/json")
                };
            });

            var putRetryApiHandlerMock = new Mock<HttpMessageHandler>();

            putRetryApiHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).Returns(async (HttpRequestMessage req, CancellationToken ct) =>
            {
                var authorization = req.Headers.Authorization?.ToString();
                putRetryAuthHeaders.Add(authorization);

                if (req.Method == HttpMethod.Get)
                {
                    return new HttpResponseMessage
                    {
                        StatusCode = HttpStatusCode.OK,
                        Content = new StringContent($"{{\"id\":\"{userId}\",\"username\":\"alex-rivera\",\"createdTimestamp\":1700000000000}}", Encoding.UTF8, "application/json")
                    };
                }

                putRetryBodies.Add(req.Content != null ? await req.Content.ReadAsStringAsync(ct) : null);

                if (authorization == "Bearer duende-put-revoked-token")
                {
                    return new HttpResponseMessage { StatusCode = HttpStatusCode.Unauthorized, RequestMessage = req };
                }

                return new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent };
            });

            var putRetryServices = new ServiceCollection();
            putRetryServices.AddLogging();
            putRetryServices.AddKeycloakUserSync(configuration);
            putRetryServices.AddHttpClient(KeycloakUserSyncClient.SyncTokenBackChannelHttpClientName).ConfigurePrimaryHttpMessageHandler(() => putRetryBackChannelHandlerMock.Object);
            putRetryServices.AddHttpClient(nameof(IKeycloakUserSyncClient)).ConfigurePrimaryHttpMessageHandler(() => putRetryApiHandlerMock.Object);

            await using (var putRetryProvider = putRetryServices.BuildServiceProvider())
            {
                var putRetrySyncClient = putRetryProvider.GetRequiredService<IKeycloakUserSyncClient>();
                var putRetryResult = await putRetrySyncClient.UpdateUserAsync(userId, "Alex", "RetriedPut", CancellationToken.None);

                using var retriedPutDocument = JsonDocument.Parse(putRetryBodies[^1]!);
                var retriedPutRoot = retriedPutDocument.RootElement;

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(putRetryResult.IsError, Is.False);
                    Assert.That(putRetryTokenCount, Is.EqualTo(2));
                    Assert.That(putRetryAuthHeaders, Is.EqualTo(["Bearer duende-put-revoked-token", "Bearer duende-put-revoked-token", "Bearer duende-put-renewed-token"]));
                    Assert.That(putRetryBodies, Has.Count.EqualTo(2));
                    Assert.That(retriedPutRoot.GetProperty("firstName").GetString(), Is.EqualTo("Alex"));
                    Assert.That(retriedPutRoot.GetProperty("lastName").GetString(), Is.EqualTo("RetriedPut"));
                    Assert.That(retriedPutRoot.GetProperty("username").GetString(), Is.EqualTo("alex-rivera"));
                    Assert.That(retriedPutRoot.GetProperty("createdTimestamp").GetInt64(), Is.EqualTo(1700000000000L));
                }
            }
        }

        [Test]
        public async Task VerifyUpdateUserAsync()
        {
            var userId = Guid.NewGuid();

            // Case 1: GET + JsonObject merge + PUT preserves createdTimestamp, username, and email while updating firstName and lastName
            string? capturedPutUri = null;
            string? capturedPutBody = null;

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent($"{{\"id\":\"{userId}\",\"username\":\"alex-rivera\",\"createdTimestamp\":1700000000000,\"enabled\":true,\"email\":\"old@example.com\",\"firstName\":\"Old\",\"lastName\":\"Name\"}}", Encoding.UTF8, "application/json")
            });

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put && req.RequestUri != null && req.RequestUri.ToString().Contains($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).Returns(async (HttpRequestMessage req, CancellationToken ct) =>
            {
                capturedPutUri = req.RequestUri?.ToString();
                capturedPutBody = req.Content != null ? await req.Content.ReadAsStringAsync(ct) : null;
                return new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent };
            });

            var successResult = await this.client.UpdateUserAsync(userId, "Alex", "Rivera", CancellationToken.None);

            using var jsonDocument = JsonDocument.Parse(capturedPutBody!);
            var root = jsonDocument.RootElement;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(successResult.IsError, Is.False);
                Assert.That(capturedPutUri, Is.EqualTo($"http://localhost:8080/admin/realms/forge/users/{userId}"));
                Assert.That(root.GetProperty("email").GetString(), Is.EqualTo("old@example.com"));
                Assert.That(root.GetProperty("firstName").GetString(), Is.EqualTo("Alex"));
                Assert.That(root.GetProperty("lastName").GetString(), Is.EqualTo("Rivera"));
                Assert.That(root.GetProperty("username").GetString(), Is.EqualTo("alex-rivera"));
                Assert.That(root.GetProperty("createdTimestamp").GetInt64(), Is.EqualTo(1700000000000L));
            }

            // Case 3: GET non-success (404) returns NotFound without calling PUT
            this.httpMessageHandlerMock.Invocations.Clear();
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NotFound });

            var getNotFoundResult = await this.client.UpdateUserAsync(userId, "Alex", "Rivera", CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(getNotFoundResult.IsError, Is.True);
                Assert.That(getNotFoundResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(getNotFoundResult.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
                this.httpMessageHandlerMock.Protected().Verify(SendAsync, Times.Never(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put), ItExpr.IsAny<CancellationToken>());
            }

            // Case 3b: GET returning null JSON payload returns Failure error without calling PUT
            this.httpMessageHandlerMock.Invocations.Clear();

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("null", Encoding.UTF8, "application/json")
            });

            var nullBodyResult = await this.client.UpdateUserAsync(userId, "Alex", "Rivera", CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nullBodyResult.IsError, Is.True);
                Assert.That(nullBodyResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(nullBodyResult.FirstError.Type, Is.EqualTo(ErrorType.Failure));
                this.httpMessageHandlerMock.Protected().Verify(SendAsync, Times.Never(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put), ItExpr.IsAny<CancellationToken>());
            }

            // Case 4: PUT non-success maps 400->Validation, 401->Unauthorized, 403->Forbidden, 409->Conflict, 500->Failure
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent($"{{\"id\":\"{userId}\",\"username\":\"alex-rivera\",\"createdTimestamp\":1700000000000}}", Encoding.UTF8, "application/json")
            });

            (HttpStatusCode StatusCode, ErrorType ExpectedErrorType)[] putFailureMappings =
            [
                (HttpStatusCode.BadRequest, ErrorType.Validation),
                (HttpStatusCode.Unauthorized, ErrorType.Unauthorized),
                (HttpStatusCode.Forbidden, ErrorType.Forbidden),
                (HttpStatusCode.Conflict, ErrorType.Conflict),
                (HttpStatusCode.InternalServerError, ErrorType.Failure)
            ];

            foreach (var (statusCode, expectedErrorType) in putFailureMappings)
            {
                this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = statusCode });

                var putErrorResult = await this.client.UpdateUserAsync(userId, "Alex", "Rivera", CancellationToken.None);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(putErrorResult.IsError, Is.True);
                    Assert.That(putErrorResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                    Assert.That(putErrorResult.FirstError.Type, Is.EqualTo(expectedErrorType));
                }
            }

            // Case 5: HttpRequestException returns Failure with SyncFailedErrorCode
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put), ItExpr.IsAny<CancellationToken>()).ThrowsAsync(new HttpRequestException("Connection refused"));

            var exceptionResult = await this.client.UpdateUserAsync(userId, "Alex", "Rivera", CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(exceptionResult.IsError, Is.True);
                Assert.That(exceptionResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(exceptionResult.FirstError.Type, Is.EqualTo(ErrorType.Failure));
                Assert.That(exceptionResult.FirstError.Description, Does.Contain("Connection refused"));
            }

            // Case 6: Caller cancellation propagates OperationCanceledException without swallowing
            using var cancellationTokenSource = new CancellationTokenSource();
            await cancellationTokenSource.CancelAsync();
            var canceledToken = cancellationTokenSource.Token;

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ThrowsAsync(new OperationCanceledException(canceledToken));

            Assert.That(async () => await this.client.UpdateUserAsync(userId, "Alex", "Rivera", canceledToken), Throws.InstanceOf<OperationCanceledException>());

            // Case 7: Relative path base URLs (with and without trailing slash) preserve /auth/
            string[] relativeBaseUrls = ["http://keycloak:8080/auth", "http://keycloak:8080/auth/"];

            foreach (var baseUrl in relativeBaseUrls)
            {
                var relativeHandlerMock = new Mock<HttpMessageHandler>();
                var expectedUserUri = $"http://keycloak:8080/auth/admin/realms/forge/users/{userId}";

                relativeHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString() == expectedUserUri), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent($"{{\"id\":\"{userId}\",\"username\":\"alex-rivera\"}}", Encoding.UTF8, "application/json")
                });

                relativeHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put && req.RequestUri != null && req.RequestUri.ToString() == expectedUserUri), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent });

                var relativeOptions = Options.Create(new KeycloakSyncOptions
                {
                    BaseUrl = baseUrl,
                    Realm = "forge",
                    ClientId = "forge-sync",
                    ClientSecret = "secret"
                });

                using var relativeHttpClient = new HttpClient(relativeHandlerMock.Object);
                var relativeClient = new KeycloakUserSyncClient(relativeHttpClient, relativeOptions, this.loggerMock.Object);
                var relativeResult = await relativeClient.UpdateUserAsync(userId, "Alex", "Rivera", CancellationToken.None);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(relativeResult.IsError, Is.False);
                    relativeHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString() == expectedUserUri), ItExpr.IsAny<CancellationToken>());
                    relativeHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put && req.RequestUri != null && req.RequestUri.ToString() == expectedUserUri), ItExpr.IsAny<CancellationToken>());
                }
            }

            // Case 8: Whitespace-padded and special-character Realm is trimmed and URI-escaped in GET and PUT URIs
            var escapedRealmHandlerMock = new Mock<HttpMessageHandler>();
            var expectedEscapedRealmUri = $"http://localhost:8080/admin/realms/my%20realm%2F1/users/{userId}";

            escapedRealmHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedEscapedRealmUri), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent($"{{\"id\":\"{userId}\",\"username\":\"alex-rivera\"}}", Encoding.UTF8, "application/json")
            });

            escapedRealmHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedEscapedRealmUri), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent });

            var escapedRealmOptions = Options.Create(new KeycloakSyncOptions
            {
                BaseUrl = "http://localhost:8080/",
                Realm = "  my realm/1  ",
                ClientId = "forge-sync",
                ClientSecret = "secret"
            });

            using var escapedRealmHttpClient = new HttpClient(escapedRealmHandlerMock.Object);
            var escapedRealmClient = new KeycloakUserSyncClient(escapedRealmHttpClient, escapedRealmOptions, this.loggerMock.Object);
            var escapedRealmResult = await escapedRealmClient.UpdateUserAsync(userId, "Alex", "Rivera", CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(escapedRealmResult.IsError, Is.False);
                escapedRealmHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedEscapedRealmUri), ItExpr.IsAny<CancellationToken>());
                escapedRealmHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedEscapedRealmUri), ItExpr.IsAny<CancellationToken>());
            }
        }

        private sealed class ManualTimeProvider(DateTimeOffset initialUtcNow) : TimeProvider
        {
            private DateTimeOffset utcNow = initialUtcNow;

            public override DateTimeOffset GetUtcNow()
            {
                return this.utcNow;
            }

            public void Advance(TimeSpan delta)
            {
                this.utcNow = this.utcNow.Add(delta);
            }
        }
    }
}
