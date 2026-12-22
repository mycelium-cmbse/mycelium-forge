// ------------------------------------------------------------------------------------------------
// <copyright file="TextDialogTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Common
{
    using System.Linq;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Moq;

    using Mycelium.Forge.Components.Common;
    using Mycelium.Forge.Tests.TestHelpers;

    [TestFixture]
    public class TextDialogTestFixture
    {
        private BunitContext context;
        private Mock<IDialogReference> dialogReferenceMock;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();
            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

            this.dialogReferenceMock = new Mock<IDialogReference>();
            this.dialogReferenceMock.Setup(x => x.CloseAsync(It.IsAny<DialogResult>())).Returns(Task.CompletedTask);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyRendering()
        {
            // Case 1: Null text renders nothing
            var nullDialog = this.context.Render<TextDialog>(parameters => parameters.AddCascadingValue(this.dialogReferenceMock.Object));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nullDialog.Instance.HasText, Is.False);
                Assert.That(nullDialog.Markup.Trim(), Has.Length.LessThan(5));
            }

            // Case 2: Whitespace text renders nothing
            var whitespaceDialog = this.context.Render<TextDialog>(parameters => parameters.AddCascadingValue(this.dialogReferenceMock.Object).Add(x => x.Text, "   \t\r\n  "));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(whitespaceDialog.Instance.HasText, Is.False);
                Assert.That(whitespaceDialog.Markup.Trim(), Has.Length.LessThan(5));
            }

            // Case 3: Plain text renders content and close button without additional classes
            var plainDialog = this.context.Render<TextDialog>(parameters => parameters.AddCascadingValue(this.dialogReferenceMock.Object).Add(x => x.Text, "Release notes content"));
            var plainTextContainer = plainDialog.Find("#text-dialog-content");
            var closeButton = plainDialog.FindComponents<BbButton>().FirstOrDefault(x => x.Instance.HasId("text-dialog-close-button"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(plainDialog.Instance.HasText, Is.True);
                Assert.That(plainTextContainer.TextContent, Is.EqualTo("Release notes content"));
                Assert.That(plainTextContainer.ClassList, Does.Not.Contain("font-mono"));
                Assert.That(closeButton, Is.Not.Null);
            }

            // Case 4: AdditionalClasses applies custom CSS classes to text container
            var monoDialog = this.context.Render<TextDialog>(parameters => parameters.AddCascadingValue(this.dialogReferenceMock.Object).Add(x => x.Text, "License text content").Add(x => x.AdditionalClasses, "font-mono"));
            var monoTextContainer = monoDialog.Find("#text-dialog-content");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(monoTextContainer.TextContent, Is.EqualTo("License text content"));
                Assert.That(monoTextContainer.ClassList, Does.Contain("font-mono"));
            }
        }

        [Test]
        public async Task VerifyOnCloseClicked()
        {
            // Case 1: Clicking close with DialogReference closes the dialog
            var populatedDialog = this.context.Render<TextDialog>(parameters => parameters.AddCascadingValue(this.dialogReferenceMock.Object).Add(x => x.Text, "Some text"));
            var closeButton = populatedDialog.FindComponents<BbButton>().FirstOrDefault(x => x.Instance.HasId("text-dialog-close-button"));
            Assert.That(closeButton, Is.Not.Null);

            await populatedDialog.InvokeAsync(() => closeButton!.Find("button").ClickAsync());
            this.dialogReferenceMock.Verify(x => x.CloseAsync(It.IsAny<DialogResult>()), Times.Once);

            // Case 2: Clicking close without DialogReference does not invoke CloseAsync
            var detachedDialog = this.context.Render<TextDialog>(parameters => parameters.Add(x => x.Text, "Some text"));
            var detachedCloseButton = detachedDialog.FindComponents<BbButton>().FirstOrDefault(x => x.Instance.HasId("text-dialog-close-button"));
            Assert.That(detachedCloseButton, Is.Not.Null);

            await detachedDialog.InvokeAsync(() => detachedCloseButton!.Find("button").ClickAsync());
            this.dialogReferenceMock.Verify(x => x.CloseAsync(It.IsAny<DialogResult>()), Times.Once);
        }
    }
}
