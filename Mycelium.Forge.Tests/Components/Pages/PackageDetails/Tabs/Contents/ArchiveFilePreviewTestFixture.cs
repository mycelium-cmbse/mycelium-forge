// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveFilePreviewTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.PackageDetails.Tabs.Contents
{
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Mycelium.Forge.Components.Common;
    using Mycelium.Forge.Components.Pages.PackageDetails.Tabs.Contents;
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Models.PackageDetails;

    [TestFixture]
    public class ArchiveFilePreviewTestFixture
    {
        private BunitContext context;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();
            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyArchiveFilePreviewModes()
        {
            // Case 1: Loading state displays loading indicator
            var loadingView = this.context.Render<ArchiveFilePreview>(parameters => parameters.Add(x => x.IsLoading, true));
            Assert.That(loadingView.Markup, Does.Contain("Loading file preview..."));

            // Case 2: Empty state displays selection prompt
            var emptyView = this.context.Render<ArchiveFilePreview>();
            Assert.That(emptyView.Markup, Does.Contain("Select a file from the archive tree to preview its contents."));

            // Case 3: Text preview renders file name and Raw link
            var textView = this.context.Render<ArchiveFilePreview>(parameters => parameters
                .Add(x => x.RawUrl, "/api/v1/packages/starion/pkg/1.0.0/raw?path=main.sysml")
                .Add(x => x.Preview, new ArchiveFilePreviewModel
                {
                    FileName = "main.sysml",
                    FullPath = "main.sysml",
                    SizeInBytes = 128,
                    PreviewKind = ArchiveFilePreviewKind.Text,
                    Lines = ["package Demo {}"]
                }));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(textView.Markup, Does.Contain("main.sysml"));
                Assert.That(textView.Markup, Does.Contain("Raw"));
            }

            // Case 4: Markdown preview renders ForgeMarkdown component with sanitized HTML
            const string markdownInput = "# Hello\n\nSome **bold** text.\n\n<script>alert('xss')</script>";
            
            var markdownView = this.context.Render<ArchiveFilePreview>(parameters => parameters
                .Add(x => x.Preview, new ArchiveFilePreviewModel
                {
                    FileName = "README.md",
                    FullPath = "README.md",
                    SizeInBytes = 64,
                    PreviewKind = ArchiveFilePreviewKind.Markdown,
                    MarkdownContent = markdownInput
                }));

            var markdownComponents = markdownView.FindComponents<ForgeMarkdown>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(markdownComponents, Has.Count.EqualTo(1));
                Assert.That(markdownComponents[0].Instance.Content, Is.EqualTo(markdownInput));
                Assert.That(markdownView.Markup, Does.Contain("Hello"));
                Assert.That(markdownView.Markup, Does.Contain("<strong>bold</strong>"));
                Assert.That(markdownView.Markup, Does.Not.Contain("<script"));
            }

            // Case 5: Image preview sets img src to RawUrl
            var imageRawView = this.context.Render<ArchiveFilePreview>(parameters => parameters
                .Add(x => x.RawUrl, "/api/v1/packages/starion/pkg/1.0.0/raw?path=logo.png")
                .Add(x => x.Preview, new ArchiveFilePreviewModel
                {
                    FileName = "logo.png",
                    FullPath = "logo.png",
                    SizeInBytes = 512,
                    PreviewKind = ArchiveFilePreviewKind.Image
                }));

            Assert.That(imageRawView.Find("img").GetAttribute("src"), Is.EqualTo("/api/v1/packages/starion/pkg/1.0.0/raw?path=logo.png"));

            // Case 6: Unsupported preview renders fallback message and Open Raw button
            var unsupportedView = this.context.Render<ArchiveFilePreview>(parameters => parameters
                .Add(x => x.RawUrl, "/api/v1/packages/starion/pkg/1.0.0/raw?path=data.bin")
                .Add(x => x.Preview, new ArchiveFilePreviewModel
                {
                    FileName = "data.bin",
                    FullPath = "data.bin",
                    SizeInBytes = 1024,
                    PreviewKind = ArchiveFilePreviewKind.Unsupported,
                    UnsupportedReason = string.Empty
                }));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unsupportedView.Markup, Does.Contain("This file type cannot be previewed inline."));
                Assert.That(unsupportedView.Markup, Does.Contain("Open Raw"));
            }
        }
    }
}
