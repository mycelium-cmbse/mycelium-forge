// ------------------------------------------------------------------------------------------------
// <copyright file="HttpClientExtensionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Extensions
{
    using System;
    using System.Net.Http;

    using Mycelium.Forge.Extensions;

    [TestFixture]
    public class HttpClientExtensionsTestFixture
    {
        [Test]
        public void VerifyConfigureBaseAddress()
        {
            using var httpClient = new HttpClient();
            httpClient.ConfigureBaseAddress("http://localhost:8080/auth");

            using var blankUrlClient = new HttpClient();
            blankUrlClient.ConfigureBaseAddress("   ");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(httpClient.BaseAddress, Is.EqualTo(new Uri("http://localhost:8080/auth/")));
                Assert.That(blankUrlClient.BaseAddress, Is.Null);
                Assert.That(() => HttpClientExtensions.ConfigureBaseAddress(null!, "http://localhost:8080"), Throws.InstanceOf<ArgumentNullException>());
            }
        }
    }
}
