// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakSeedClientTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Services.Keycloak
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;

    using Moq;
    using Moq.Protected;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Services.Keycloak;

    [TestFixture]
    public class KeycloakSeedClientTestFixture
    {
        private const string SendAsync = "SendAsync";

        private Mock<HttpMessageHandler> httpMessageHandlerMock;
        private Mock<ILogger<KeycloakSeedClient>> loggerMock;
        private IOptions<KeycloakSeedOptions> options;
        private HttpClient httpClient;
        private KeycloakSeedClient client;

        [SetUp]
        public void SetUp()
        {
            this.httpMessageHandlerMock = new Mock<HttpMessageHandler>();
            this.loggerMock = new Mock<ILogger<KeycloakSeedClient>>();

            this.options = Options.Create(new KeycloakSeedOptions
            {
                BaseUrl = "http://localhost:8080/",
                Realm = "forge",
                AdminUsername = "admin",
                AdminPassword = "adminpassword"
            });

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString().Contains("protocol/openid-connect/token")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{\"access_token\": \"mock_token\", \"expires_in\": 300}", Encoding.UTF8, "application/json")
            });

            this.httpClient = new HttpClient(this.httpMessageHandlerMock.Object);
            this.client = new KeycloakSeedClient(this.httpClient, this.options, this.loggerMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            this.httpClient.Dispose();
        }

        [Test]
        public async Task VerifyAssignRealmRolesAsync()
        {
            var userId = Guid.NewGuid();

            // Case 0: Empty roleNames returns success without sending any HTTP requests
            this.httpMessageHandlerMock.Invocations.Clear();
            var emptyRolesResult = await this.client.AssignRealmRolesAsync(userId, [], CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyRolesResult.IsError, Is.False);
                this.httpMessageHandlerMock.Protected().Verify(SendAsync, Times.Never(), ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
            }

            // Case 1: Happy path fetches realm roles and posts role mappings
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains("/roles/")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{\"id\": \"role-id\", \"name\": \"Account\"}", Encoding.UTF8, "application/json")
            });

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Post && req.RequestUri != null && req.RequestUri.ToString().Contains($"/users/{userId}/role-mappings/realm")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent });

            var successResult = await this.client.AssignRealmRolesAsync(userId, ["Account"], CancellationToken.None);
            Assert.That(successResult.IsError, Is.False);

            // Case 2: Missing role 404 returns NotFound error with SyncFailedErrorCode
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains("/roles/")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NotFound });

            var missingRoleResult = await this.client.AssignRealmRolesAsync(userId, ["MissingRole"], CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missingRoleResult.IsError, Is.True);
                Assert.That(missingRoleResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(missingRoleResult.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
            }

            // Case 3: POST 400 returns Validation error with SyncFailedErrorCode
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains("/roles/")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{\"id\": \"role-id\", \"name\": \"Account\"}", Encoding.UTF8, "application/json")
            });

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Post && req.RequestUri != null && req.RequestUri.ToString().Contains($"/users/{userId}/role-mappings/realm")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.BadRequest });

            var postErrorResult = await this.client.AssignRealmRolesAsync(userId, ["Account"], CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(postErrorResult.IsError, Is.True);
                Assert.That(postErrorResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(postErrorResult.FirstError.Type, Is.EqualTo(ErrorType.Validation));
            }

            // Case 4: Token endpoint 401 and 400 failures return Unauthorized
            HttpStatusCode[] failingTokenStatuses = [HttpStatusCode.Unauthorized, HttpStatusCode.BadRequest];

            foreach (var statusCode in failingTokenStatuses)
            {
                var failingTokenHandlerMock = new Mock<HttpMessageHandler>();
                failingTokenHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString().Contains("protocol/openid-connect/token")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = statusCode });

                using var failingTokenHttpClient = new HttpClient(failingTokenHandlerMock.Object);
                var failingTokenClient = new KeycloakSeedClient(failingTokenHttpClient, this.options, this.loggerMock.Object);
                var tokenErrorResult = await failingTokenClient.AssignRealmRolesAsync(userId, ["Account"], CancellationToken.None);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(tokenErrorResult.IsError, Is.True);
                    Assert.That(tokenErrorResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                    Assert.That(tokenErrorResult.FirstError.Type, Is.EqualTo(ErrorType.Unauthorized));
                }
            }

            // Case 5: Token endpoint JSON missing access_token or with non-string/whitespace access_token returns Failure
            string[] invalidTokenPayloads = ["{}", "{\"access_token\": 123}", "{\"access_token\": \"   \"}"];

            foreach (var invalidTokenPayload in invalidTokenPayloads)
            {
                var invalidTokenHandlerMock = new Mock<HttpMessageHandler>();

                invalidTokenHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString().Contains("protocol/openid-connect/token")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(invalidTokenPayload, Encoding.UTF8, "application/json")
                });

                using var invalidTokenHttpClient = new HttpClient(invalidTokenHandlerMock.Object);
                var invalidTokenClient = new KeycloakSeedClient(invalidTokenHttpClient, this.options, this.loggerMock.Object);
                var invalidTokenResult = await invalidTokenClient.AssignRealmRolesAsync(userId, ["Account"], CancellationToken.None);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(invalidTokenResult.IsError, Is.True);
                    Assert.That(invalidTokenResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                    Assert.That(invalidTokenResult.FirstError.Type, Is.EqualTo(ErrorType.Failure));
                }
            }

            // Case 6: Whitespace-padded/special-character Realm and roleName with slash/space are trimmed and URI-escaped
            var escapedHandlerMock = new Mock<HttpMessageHandler>();
            const string expectedRoleUri = "http://localhost:8080/admin/realms/my%20realm%2F1/roles/role%2Fwith%20space";
            var expectedAssignUri = $"http://localhost:8080/admin/realms/my%20realm%2F1/users/{userId}/role-mappings/realm";

            escapedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString().Contains("protocol/openid-connect/token")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{\"access_token\": \"mock_token\", \"expires_in\": 300}", Encoding.UTF8, "application/json")
            });

            escapedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedRoleUri), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{\"id\": \"role-id\", \"name\": \"role/with space\"}", Encoding.UTF8, "application/json")
            });

            escapedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Post && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedAssignUri), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent });

            var escapedOptions = Options.Create(new KeycloakSeedOptions
            {
                BaseUrl = "http://localhost:8080/",
                Realm = "  my realm/1  ",
                AdminUsername = "admin",
                AdminPassword = "adminpassword"
            });

            using var escapedHttpClient = new HttpClient(escapedHandlerMock.Object);
            var escapedClient = new KeycloakSeedClient(escapedHttpClient, escapedOptions, this.loggerMock.Object);
            var escapedRoleResult = await escapedClient.AssignRealmRolesAsync(userId, ["role/with space"], CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(escapedRoleResult.IsError, Is.False);
                escapedHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedRoleUri), ItExpr.IsAny<CancellationToken>());
                escapedHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Post && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedAssignUri), ItExpr.IsAny<CancellationToken>());
            }
        }

        [Test]
        public async Task VerifyDeleteAllUsersAsync()
        {
            // Case 1: Empty user list succeeds without DELETE calls
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=0&max=100")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            });

            var emptyResult = await this.client.DeleteAllUsersAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyResult.IsError, Is.False);
                this.httpMessageHandlerMock.Protected().Verify(SendAsync, Times.Never(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete), ItExpr.IsAny<CancellationToken>());
            }

            // Case 2: Single page skips blank id and non-empty serviceAccountClientId users, deleting only regular users
            this.httpMessageHandlerMock.Invocations.Clear();

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=0&max=100")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("[{\"id\": \"user-1\"}, {\"id\": \" \"}, {}, {\"id\": \"sa-user\", \"serviceAccountClientId\": \"forge-sync\"}]", Encoding.UTF8, "application/json")
            });

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users/user-1")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent });

            var singlePageResult = await this.client.DeleteAllUsersAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(singlePageResult.IsError, Is.False);
                this.httpMessageHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users/user-1")), ItExpr.IsAny<CancellationToken>());
                this.httpMessageHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete), ItExpr.IsAny<CancellationToken>());
            }

            // Case 3: Multi-page pagination (>100 users) requests a fresh token per page, bounds delete concurrency, advances offset by skipped service-account count, and terminates when <100 returned
            var paginatedHandlerMock = new Mock<HttpMessageHandler>();
            ConcurrentBag<string> deletedUserIds = [];
            ConcurrentDictionary<string, string?> deleteAuthHeaders = new();
            var tokenRequestCount = 0;
            string? pageOneAuthHeader = null;
            string? pageTwoAuthHeader = null;
            var inFlightDeletes = 0;
            var maxInFlightDeletes = 0;

            paginatedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString().Contains("protocol/openid-connect/token")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() =>
            {
                var pageNumber = Interlocked.Increment(ref tokenRequestCount);

                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent($"{{\"access_token\": \"mock_token_page_{pageNumber}\", \"expires_in\": 300}}", Encoding.UTF8, "application/json")
                };
            });

            List<object> pageOneUsers =
            [
                new { id = "sa-forge-sync", serviceAccountClientId = "forge-sync" },
                .. Enumerable.Range(1, 99).Select(index => (object)new { id = $"user-{index:D3}" })
            ];

            List<object> pageTwoUsers =
            [
                new { id = "user-100" },
                new { id = "user-101" }
            ];

            var pageOneJson = JsonSerializer.Serialize(pageOneUsers);
            var pageTwoJson = JsonSerializer.Serialize(pageTwoUsers);

            paginatedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=0&max=100")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync((HttpRequestMessage req, CancellationToken _) =>
            {
                pageOneAuthHeader = req.Headers.Authorization?.ToString();

                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(pageOneJson, Encoding.UTF8, "application/json")
                };
            });

            paginatedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=1&max=100")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync((HttpRequestMessage req, CancellationToken _) =>
            {
                pageTwoAuthHeader = req.Headers.Authorization?.ToString();

                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(pageTwoJson, Encoding.UTF8, "application/json")
                };
            });

            paginatedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete && req.RequestUri != null && req.RequestUri.ToString().Contains("/users/")), ItExpr.IsAny<CancellationToken>()).Returns(async (HttpRequestMessage req, CancellationToken ct) =>
            {
                var currentInFlight = Interlocked.Increment(ref inFlightDeletes);
                int observedMax;

                do
                {
                    observedMax = Volatile.Read(ref maxInFlightDeletes);

                    if (currentInFlight <= observedMax)
                    {
                        break;
                    }
                } while (Interlocked.CompareExchange(ref maxInFlightDeletes, currentInFlight, observedMax) != observedMax);

                try
                {
                    await Task.Delay(5, ct);
                    var uri = req.RequestUri!.ToString();
                    var userIdSegment = uri[(uri.LastIndexOf('/') + 1)..];
                    deletedUserIds.Add(userIdSegment);
                    deleteAuthHeaders[userIdSegment] = req.Headers.Authorization?.ToString();
                    return new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent };
                }
                finally
                {
                    Interlocked.Decrement(ref inFlightDeletes);
                }
            });

            using var paginatedHttpClient = new HttpClient(paginatedHandlerMock.Object);
            var paginatedClient = new KeycloakSeedClient(paginatedHttpClient, this.options, this.loggerMock.Object);
            var paginatedResult = await paginatedClient.DeleteAllUsersAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(paginatedResult.IsError, Is.False);
                Assert.That(tokenRequestCount, Is.EqualTo(2));
                Assert.That(pageOneAuthHeader, Is.EqualTo("Bearer mock_token_page_1"));
                Assert.That(pageTwoAuthHeader, Is.EqualTo("Bearer mock_token_page_2"));
                Assert.That(maxInFlightDeletes, Is.GreaterThan(0).And.LessThanOrEqualTo(KeycloakSeedClient.MaxDeleteConcurrency));
                Assert.That(deletedUserIds, Has.Count.EqualTo(101));
                Assert.That(deletedUserIds, Does.Not.Contain("sa-forge-sync"));
                Assert.That(deletedUserIds, Does.Contain("user-001"));
                Assert.That(deletedUserIds, Does.Contain("user-099"));
                Assert.That(deletedUserIds, Does.Contain("user-100"));
                Assert.That(deletedUserIds, Does.Contain("user-101"));
                Assert.That(deleteAuthHeaders["user-001"], Is.EqualTo("Bearer mock_token_page_1"));
                Assert.That(deleteAuthHeaders["user-100"], Is.EqualTo("Bearer mock_token_page_2"));
                Assert.That(deleteAuthHeaders["user-101"], Is.EqualTo("Bearer mock_token_page_2"));
                paginatedHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=0&max=100")), ItExpr.IsAny<CancellationToken>());
                paginatedHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=1&max=100")), ItExpr.IsAny<CancellationToken>());
                paginatedHandlerMock.Protected().Verify(SendAsync, Times.Exactly(2), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains("/users?")), ItExpr.IsAny<CancellationToken>());
            }

            // Case 3b: Full 100-user page where every user is skipped advances offset to first=100 and deletes page 2 users
            var allSkippedHandlerMock = new Mock<HttpMessageHandler>();
            ConcurrentBag<string> allSkippedDeletedIds = [];

            allSkippedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString().Contains("protocol/openid-connect/token")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{\"access_token\": \"mock_token\", \"expires_in\": 300}", Encoding.UTF8, "application/json")
            });

            var skippedPageOneJson = JsonSerializer.Serialize(Enumerable.Range(1, 100).Select(index => new { id = $"sa-user-{index:D3}", serviceAccountClientId = $"service-account-{index:D3}" }));
            var skippedPageTwoJson = JsonSerializer.Serialize(new[] { new { id = "page2-user-1" }, new { id = "page2-user-2" } });

            allSkippedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=0&max=100")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(skippedPageOneJson, Encoding.UTF8, "application/json")
            });

            allSkippedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=100&max=100")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(skippedPageTwoJson, Encoding.UTF8, "application/json")
            });

            allSkippedHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete && req.RequestUri != null && req.RequestUri.ToString().Contains("/users/")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync((HttpRequestMessage req, CancellationToken _) =>
            {
                var uri = req.RequestUri!.ToString();
                allSkippedDeletedIds.Add(uri[(uri.LastIndexOf('/') + 1)..]);
                return new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent };
            });

            using var allSkippedHttpClient = new HttpClient(allSkippedHandlerMock.Object);
            var allSkippedClient = new KeycloakSeedClient(allSkippedHttpClient, this.options, this.loggerMock.Object);
            var allSkippedResult = await allSkippedClient.DeleteAllUsersAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(allSkippedResult.IsError, Is.False);
                Assert.That(allSkippedDeletedIds, Has.Count.EqualTo(2));
                Assert.That(allSkippedDeletedIds, Does.Contain("page2-user-1"));
                Assert.That(allSkippedDeletedIds, Does.Contain("page2-user-2"));
                allSkippedHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=0&max=100")), ItExpr.IsAny<CancellationToken>());
                allSkippedHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=100&max=100")), ItExpr.IsAny<CancellationToken>());
                allSkippedHandlerMock.Protected().Verify(SendAsync, Times.Exactly(2), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains("/users?")), ItExpr.IsAny<CancellationToken>());
            }

            // Case 4: GET error or DELETE error returns Failure with SyncFailedErrorCode
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=0&max=100")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.InternalServerError });

            var getErrorResult = await this.client.DeleteAllUsersAsync(CancellationToken.None);

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=0&max=100")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("[{\"id\": \"user-fail\"}]", Encoding.UTF8, "application/json")
            });

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users/user-fail")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.InternalServerError });

            var deleteErrorResult = await this.client.DeleteAllUsersAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(getErrorResult.IsError, Is.True);
                Assert.That(getErrorResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(getErrorResult.FirstError.Type, Is.EqualTo(ErrorType.Failure));
                Assert.That(deleteErrorResult.IsError, Is.True);
                Assert.That(deleteErrorResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(deleteErrorResult.FirstError.Type, Is.EqualTo(ErrorType.Failure));
            }

            // Case 5: User identifier containing special characters is URI-escaped in DELETE request
            this.httpMessageHandlerMock.Invocations.Clear();
            var expectedEscapedDeleteUri = "http://localhost:8080/admin/realms/forge/users/user%2Fwith%20space";

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/users?first=0&max=100")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("[{\"id\": \"user/with space\"}]", Encoding.UTF8, "application/json")
            });

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedEscapedDeleteUri), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent });

            var escapedUserIdDeleteResult = await this.client.DeleteAllUsersAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(escapedUserIdDeleteResult.IsError, Is.False);
                this.httpMessageHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Delete && req.RequestUri != null && req.RequestUri.AbsoluteUri == expectedEscapedDeleteUri), ItExpr.IsAny<CancellationToken>());
            }
        }

        [Test]
        public async Task VerifyPartialImportUsersAsync()
        {
            // Case 1: Sends POST partialImport with OVERWRITE when overwriteExisting is true
            string? capturedBody = null;

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Post && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/partialImport")), ItExpr.IsAny<CancellationToken>()).Returns(async (HttpRequestMessage req, CancellationToken ct) =>
            {
                capturedBody = req.Content != null ? await req.Content.ReadAsStringAsync(ct) : null;
                return new HttpResponseMessage { StatusCode = HttpStatusCode.OK };
            });

            var overwriteResult = await this.client.PartialImportUsersAsync([new { username = "alex" }], true, CancellationToken.None);

            using var overwriteDocument = JsonDocument.Parse(capturedBody!);
            var overwriteRoot = overwriteDocument.RootElement;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(overwriteResult.IsError, Is.False);
                Assert.That(overwriteRoot.GetProperty("ifResourceExists").GetString(), Is.EqualTo("OVERWRITE"));
                Assert.That(overwriteRoot.GetProperty("users").GetArrayLength(), Is.EqualTo(1));
            }

            // Case 2: Sends POST partialImport with SKIP when overwriteExisting is false
            capturedBody = null;
            var skipResult = await this.client.PartialImportUsersAsync([new { username = "alex" }], false, CancellationToken.None);

            using var skipDocument = JsonDocument.Parse(capturedBody!);
            var skipRoot = skipDocument.RootElement;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(skipResult.IsError, Is.False);
                Assert.That(skipRoot.GetProperty("ifResourceExists").GetString(), Is.EqualTo("SKIP"));
                Assert.That(skipRoot.GetProperty("users").GetArrayLength(), Is.EqualTo(1));
            }

            // Case 3: 400 BadRequest returns Validation error with SyncFailedErrorCode
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Post && req.RequestUri != null && req.RequestUri.ToString().EndsWith("/partialImport")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.BadRequest });

            var badRequestResult = await this.client.PartialImportUsersAsync([new { username = "alex" }], true, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(badRequestResult.IsError, Is.True);
                Assert.That(badRequestResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(badRequestResult.FirstError.Type, Is.EqualTo(ErrorType.Validation));
            }
        }

        [Test]
        public async Task VerifyUserExistsAsync()
        {
            var userId = Guid.NewGuid();

            // Case 1: 200 OK returns true
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.OK });

            var existsResult = await this.client.UserExistsAsync(userId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(existsResult.IsError, Is.False);
                Assert.That(existsResult.Value, Is.True);
            }

            // Case 1b: Non-200 2xx (204 NoContent) returns true
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NoContent });

            var noContentExistsResult = await this.client.UserExistsAsync(userId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(noContentExistsResult.IsError, Is.False);
                Assert.That(noContentExistsResult.Value, Is.True);
            }

            // Case 2: 404 NotFound returns false
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.NotFound });

            var notFoundResult = await this.client.UserExistsAsync(userId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(notFoundResult.IsError, Is.False);
                Assert.That(notFoundResult.Value, Is.False);
            }

            // Case 3: 500 InternalServerError returns Failure error with SyncFailedErrorCode
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.InternalServerError });

            var serverErrorResult = await this.client.UserExistsAsync(userId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(serverErrorResult.IsError, Is.True);
                Assert.That(serverErrorResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(serverErrorResult.FirstError.Type, Is.EqualTo(ErrorType.Failure));
            }

            // Case 4: HttpRequestException returns Failure error with SyncFailedErrorCode
            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().EndsWith($"/users/{userId}")), ItExpr.IsAny<CancellationToken>()).ThrowsAsync(new HttpRequestException("Connection refused"));

            var exceptionResult = await this.client.UserExistsAsync(userId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(exceptionResult.IsError, Is.True);
                Assert.That(exceptionResult.FirstError.Code, Is.EqualTo(KeycloakClientBase.SyncFailedErrorCode));
                Assert.That(exceptionResult.FirstError.Type, Is.EqualTo(ErrorType.Failure));
            }

            // Case 5: Relative /auth and /auth/ base URLs preserve /auth/ on both token and admin endpoints
            string[] relativeBaseUrls = ["http://keycloak:8080/auth", "http://keycloak:8080/auth/"];

            foreach (var baseUrl in relativeBaseUrls)
            {
                var relativeHandlerMock = new Mock<HttpMessageHandler>();

                relativeHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString() == "http://keycloak:8080/auth/realms/master/protocol/openid-connect/token"), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent("{\"access_token\": \"mock_token\", \"expires_in\": 300}", Encoding.UTF8, "application/json")
                });

                relativeHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString() == $"http://keycloak:8080/auth/admin/realms/forge/users/{userId}"), ItExpr.IsAny<CancellationToken>()).ReturnsAsync(() => new HttpResponseMessage { StatusCode = HttpStatusCode.OK });

                var relativePathOptions = Options.Create(new KeycloakSeedOptions
                {
                    BaseUrl = baseUrl,
                    Realm = "forge",
                    AdminUsername = "admin",
                    AdminPassword = "adminpassword"
                });

                using var relativePathHttpClient = new HttpClient(relativeHandlerMock.Object);
                var relativePathClient = new KeycloakSeedClient(relativePathHttpClient, relativePathOptions, this.loggerMock.Object);
                var relativeResult = await relativePathClient.UserExistsAsync(userId, CancellationToken.None);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(relativeResult.IsError, Is.False);
                    Assert.That(relativeResult.Value, Is.True);
                    relativeHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString() == "http://keycloak:8080/auth/realms/master/protocol/openid-connect/token"), ItExpr.IsAny<CancellationToken>());
                    relativeHandlerMock.Protected().Verify(SendAsync, Times.Once(), ItExpr.Is<HttpRequestMessage>(req => req.RequestUri != null && req.RequestUri.ToString() == $"http://keycloak:8080/auth/admin/realms/forge/users/{userId}"), ItExpr.IsAny<CancellationToken>());
                }
            }

            // Case 7: Caller cancellation propagates OperationCanceledException without swallowing
            using var cancellationTokenSource = new CancellationTokenSource();
            await cancellationTokenSource.CancelAsync();
            var canceledToken = cancellationTokenSource.Token;

            this.httpMessageHandlerMock.Protected().Setup<Task<HttpResponseMessage>>(SendAsync, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>()).ThrowsAsync(new OperationCanceledException(canceledToken));

            Assert.That(async () => await this.client.UserExistsAsync(userId, canceledToken), Throws.InstanceOf<OperationCanceledException>());
        }
    }
}
