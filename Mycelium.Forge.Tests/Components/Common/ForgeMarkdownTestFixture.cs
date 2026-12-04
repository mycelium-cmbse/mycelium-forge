// ------------------------------------------------------------------------------------------------
// <copyright file="ForgeMarkdownTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Common
{
    using System.Threading.Tasks;

    using Bunit;

    using Mycelium.Forge.Components.Common;

    [TestFixture]
    public class ForgeMarkdownTestFixture
    {
        private BunitContext context;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyForgeMarkdownRendering()
        {
            var nullContent = this.context.Render<ForgeMarkdown>(parameters => parameters.Add(x => x.Content, null!));
            var emptyContent = this.context.Render<ForgeMarkdown>(parameters => parameters.Add(x => x.Content, string.Empty));
            var whitespaceContent = this.context.Render<ForgeMarkdown>(parameters => parameters.Add(x => x.Content, "   \r\n\t  "));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nullContent.Markup.Trim(), Is.Empty);
                Assert.That(emptyContent.Markup.Trim(), Is.Empty);
                Assert.That(whitespaceContent.Markup.Trim(), Is.Empty);
            }

            var populated = this.context.Render<ForgeMarkdown>(parameters => parameters.Add(x => x.Content, "# Heading\n\nSome **bold** text.\n\n<script>alert('xss')</script>"));
            var container = populated.Find("div.forge-markdown");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(container, Is.Not.Null);
                Assert.That(container.GetAttribute("class"), Does.Contain("forge-markdown"));
                Assert.That(container.InnerHtml, Does.Contain("<h1"));
                Assert.That(container.InnerHtml, Does.Contain("Heading</h1>"));
                Assert.That(container.InnerHtml, Does.Contain("<strong>bold</strong>"));
                Assert.That(container.InnerHtml, Does.Not.Contain("<script>"));
            }

            var customClass = this.context.Render<ForgeMarkdown>(parameters =>
            {
                parameters.Add(x => x.Content, "Paragraph");
                parameters.Add(x => x.Class, "select-text custom-markdown");
            });

            var customContainer = customClass.Find("div.forge-markdown");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(customContainer, Is.Not.Null);
                Assert.That(customContainer.GetAttribute("class"), Does.Contain("forge-markdown"));
                Assert.That(customContainer.GetAttribute("class"), Does.Contain("select-text custom-markdown"));
            }
        }
    }
}
