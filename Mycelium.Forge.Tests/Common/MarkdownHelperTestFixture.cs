// ------------------------------------------------------------------------------------------------
// <copyright file="MarkdownHelperTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Common
{
    using Mycelium.Forge.Common;

    [TestFixture]
    public class MarkdownHelperTestFixture
    {
        [Test]
        public void VerifyToSanitizedHtml()
        {
            var nullResult = MarkdownHelper.ToSanitizedHtml(null!);
            var emptyResult = MarkdownHelper.ToSanitizedHtml(string.Empty);
            var whitespaceResult = MarkdownHelper.ToSanitizedHtml("   \t\r\n  ");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nullResult.Value, Is.Empty);
                Assert.That(emptyResult.Value, Is.Empty);
                Assert.That(whitespaceResult.Value, Is.Empty);
            }

            const string validMarkdown = "# Title\n\n- Item A\n- Item B\n\nUse `dotnet test` and visit [Docs](https://example.com).";
            var validHtml = MarkdownHelper.ToSanitizedHtml(validMarkdown).Value;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(validHtml, Does.Contain("<h1>Title</h1>"));
                Assert.That(validHtml, Does.Not.Contain("id=\""));
                Assert.That(validHtml, Does.Contain("<ul>"));
                Assert.That(validHtml, Does.Contain("<li>Item A</li>"));
                Assert.That(validHtml, Does.Contain("<li>Item B</li>"));
                Assert.That(validHtml, Does.Contain("<code>dotnet test</code>"));
                Assert.That(validHtml, Does.Contain("<a href=\"https://example.com\">Docs</a>"));
            }

            const string dangerousMarkdown = "# Safe\n\n<script>alert('xss')</script>\n\n<div class=\"evil\" style=\"color:red\" id=\"bad\" data-test=\"1\">raw</div>\n\n[Click](javascript:alert(1))\n\n[Mail](mailto:user@example.com)\n\n[Data](data:text/html,hi)\n\n<img src=\"https://example.com/a.png\" onerror=\"alert(1)\" />";
            var sanitizedHtml = MarkdownHelper.ToSanitizedHtml(dangerousMarkdown).Value;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sanitizedHtml, Does.Contain("<h1>Safe</h1>"));
                Assert.That(sanitizedHtml, Does.Not.Contain("<script"));
                Assert.That(sanitizedHtml, Does.Not.Contain("<div"));
                Assert.That(sanitizedHtml, Does.Not.Contain("<img"));
                Assert.That(sanitizedHtml, Does.Contain("&lt;script&gt;"));
                Assert.That(sanitizedHtml, Does.Contain("&lt;div "));
                Assert.That(sanitizedHtml, Does.Contain("&lt;img "));
                Assert.That(sanitizedHtml, Does.Not.Contain("javascript:"));
                Assert.That(sanitizedHtml, Does.Not.Contain("mailto:"));
                Assert.That(sanitizedHtml, Does.Not.Contain("data:text/html"));
                Assert.That(sanitizedHtml, Does.Not.Contain("href="));
            }
        }
    }
}
