// ------------------------------------------------------------------------------------------------
// <copyright file="TagDialogTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.Administration.Dialogs
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using ErrorOr;

    using Microsoft.AspNetCore.Components;
    using Microsoft.AspNetCore.Components.Web;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Pages.Administration.Dialogs;
    using Mycelium.Forge.Models.DialogResults;

    [TestFixture]
    public class TagDialogTestFixture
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
            this.dialogReferenceMock.Setup(x => x.CancelAsync()).Returns(Task.CompletedTask);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public async Task VerifyCreateMode()
        {
            TagDialogResult? capturedResult = null;
            var cancelled = false;
            var submitResults = new Queue<ErrorOr<Success>>([Error.Failure(description: "Tag 'sysml-v2' already exists."), Result.Success]);

            var tagDialog = this.context.Render<TagDialog>(parameters =>
            {
                parameters.AddCascadingValue(this.dialogReferenceMock.Object);

                parameters.Add(x => x.OnSubmit, result =>
                {
                    capturedResult = result;
                    return Task.FromResult(submitResults.Dequeue());
                });

                parameters.Add(x => x.OnCancel, new EventCallbackFactory().Create(this, () => { cancelled = true; }));
            });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tagDialog.Instance.IsCreateMode, Is.True);
                Assert.That(tagDialog.Instance.SubmitButtonText, Is.EqualTo("Add tag"));
                Assert.That(tagDialog.FindComponents<BbCheckbox>(), Has.Count.EqualTo(1));
            }

            // Case 1: Invalid empty tag name fails validation and does not invoke OnSubmit
            await tagDialog.Find("#tag-dialog-submit-button").ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tagDialog.Instance.ValidationManager.HasError(nameof(TagDialog.RawTagName)), Is.True);
                Assert.That(capturedResult, Is.Null);
            }

            // Case 2: OnSubmit error shows inline validation error without closing
            var nameInput = tagDialog.FindComponents<BbInput>().FirstOrDefault(x => string.Equals(x.Instance.Id, "tag-dialog-name-input", StringComparison.Ordinal));
            var curatedCheckbox = tagDialog.FindComponent<BbCheckbox>();
            Assert.That(nameInput, Is.Not.Null);

            await tagDialog.InvokeAsync(() => nameInput!.Instance.ValueChanged.InvokeAsync("  SysML_v2  "));
            await tagDialog.InvokeAsync(() => curatedCheckbox.Instance.CheckedChanged.InvokeAsync(true));
            await tagDialog.Find("#tag-dialog-submit-button").ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tagDialog.Instance.ValidationManager.HasError(nameof(TagDialog.RawTagName)), Is.True);
                Assert.That(capturedResult, Is.Not.Null);
                Assert.That(capturedResult!.Name, Is.EqualTo("sysml-v2"));
                Assert.That(capturedResult.Curate, Is.True);
                this.dialogReferenceMock.Verify(x => x.CloseAsync(It.IsAny<DialogResult>()), Times.Never);
            }

            // Case 3: OnSubmit success closes the dialog
            await tagDialog.Find("#tag-dialog-submit-button").ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tagDialog.Instance.ValidationManager.HasError(nameof(TagDialog.RawTagName)), Is.False);
                this.dialogReferenceMock.Verify(x => x.CloseAsync(It.IsAny<DialogResult>()), Times.Once);
            }

            // Case 4: Cancel button invokes OnCancel and cancels dialog reference
            await tagDialog.Find("#tag-dialog-cancel-button").ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(cancelled, Is.True);
                this.dialogReferenceMock.Verify(x => x.CancelAsync(), Times.Once);
            }
        }

        [Test]
        public async Task VerifyRenameMode()
        {
            var existingTag = new Tag { Id = Guid.NewGuid(), Name = "sysml-v2" };
            TagDialogResult? capturedResult = null;
            var submitResults = new Queue<ErrorOr<Success>>([Error.Failure(description: "Tag 'mbse-core' already exists."), Result.Success]);

            var tagDialog = this.context.Render<TagDialog>(parameters =>
            {
                parameters.AddCascadingValue(this.dialogReferenceMock.Object);
                parameters.Add(x => x.Tag, existingTag);

                parameters.Add(x => x.OnSubmit, result =>
                {
                    capturedResult = result;
                    return Task.FromResult(submitResults.Dequeue());
                });
            });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tagDialog.Instance.IsCreateMode, Is.False);
                Assert.That(tagDialog.Instance.SubmitButtonText, Is.EqualTo("Save tag"));
                Assert.That(tagDialog.Instance.RawTagName, Is.EqualTo("sysml-v2"));
                Assert.That(tagDialog.FindComponents<BbCheckbox>(), Is.Empty);
            }

            // Case 1: Saving unchanged name closes dialog without invoking OnSubmit
            await tagDialog.Find("#tag-dialog-submit-button").ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(capturedResult, Is.Null);
                this.dialogReferenceMock.Verify(x => x.CloseAsync(It.IsAny<DialogResult>()), Times.Once);
            }

            // Case 2: OnSubmit error shows inline validation error without closing
            var nameInput = tagDialog.FindComponents<BbInput>().FirstOrDefault(x => string.Equals(x.Instance.Id, "tag-dialog-name-input", StringComparison.Ordinal));
            Assert.That(nameInput, Is.Not.Null);

            await tagDialog.InvokeAsync(() => nameInput!.Instance.ValueChanged.InvokeAsync("MBSE Core"));
            await tagDialog.Find("#tag-dialog-submit-button").ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tagDialog.Instance.ValidationManager.HasError(nameof(TagDialog.RawTagName)), Is.True);
                Assert.That(capturedResult, Is.Not.Null);
                Assert.That(capturedResult!.Name, Is.EqualTo("mbse-core"));
                Assert.That(capturedResult.Curate, Is.False);
                this.dialogReferenceMock.Verify(x => x.CloseAsync(It.IsAny<DialogResult>()), Times.Once);
            }

            // Case 3: OnSubmit success closes the dialog
            await tagDialog.Find("#tag-dialog-submit-button").ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tagDialog.Instance.ValidationManager.HasError(nameof(TagDialog.RawTagName)), Is.False);
                this.dialogReferenceMock.Verify(x => x.CloseAsync(It.IsAny<DialogResult>()), Times.Exactly(2));
            }
        }
    }
}
