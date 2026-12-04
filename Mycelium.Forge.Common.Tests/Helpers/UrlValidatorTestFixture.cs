// ------------------------------------------------------------------------------------------------
// <copyright file="UrlValidatorTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common.Tests.Helpers
{
    using Mycelium.Forge.Common.Helpers;

    [TestFixture]
    public class UrlValidatorTestFixture
    {
        [Test]
        public void VerifyIsValidHttpUrl()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(UrlValidator.IsValidHttpUrl("http://example.com"), Is.True);
                Assert.That(UrlValidator.IsValidHttpUrl("https://example.com/path?query=1"), Is.True);
                Assert.That(UrlValidator.IsValidHttpUrl(string.Empty), Is.False);
                Assert.That(UrlValidator.IsValidHttpUrl("   "), Is.False);
                Assert.That(UrlValidator.IsValidHttpUrl("not-a-url"), Is.False);
                Assert.That(UrlValidator.IsValidHttpUrl("/relative/path"), Is.False);
                Assert.That(UrlValidator.IsValidHttpUrl("http:///path"), Is.False);
                Assert.That(UrlValidator.IsValidHttpUrl("https:///path"), Is.False);
                Assert.That(UrlValidator.IsValidHttpUrl("ftp://example.com"), Is.False);
                Assert.That(UrlValidator.IsValidHttpUrl("javascript:alert(1)"), Is.False);
                Assert.That(UrlValidator.IsValidHttpUrl(null), Is.False);
            }
        }
    }
}
