// ------------------------------------------------------------------------------------------------
// <copyright file="TagsManagerTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.Administration.Tabs
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using DynamicData;

    using ErrorOr;

    using Microsoft.AspNetCore.Components.Web;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Common;
    using Mycelium.Forge.Components.Pages.Administration.Dialogs;
    using Mycelium.Forge.Components.Pages.Administration.Tabs;
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Models.DialogResults;
    using Mycelium.Forge.Tests.TestHelpers;
    using Mycelium.Forge.ViewModels.Administration;

    [TestFixture]
    public class TagsManagerTestFixture
    {
        private BunitContext context;
        private IRenderedComponent<BbPortalHost> portalHost;
        private IRenderedComponent<BbDialogProvider> dialogProvider;
        private Mock<ITagsManagerViewModel> viewModelMock;
        private SourceList<Tag> tagsSourceList;
        private Tag curatedTag;
        private Tag communityTag;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();

            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

            this.curatedTag = new Tag { Id = Guid.NewGuid(), Name = "sysml-v2" };
            this.communityTag = new Tag { Id = Guid.NewGuid(), Name = "custom-tag" };

            this.tagsSourceList = new SourceList<Tag>();
            this.tagsSourceList.AddRange([this.curatedTag, this.communityTag]);

            this.viewModelMock = new Mock<ITagsManagerViewModel>();
            this.viewModelMock.Setup(x => x.Tags).Returns(this.tagsSourceList);
            this.viewModelMock.Setup(x => x.FilteredTags).Returns([this.curatedTag, this.communityTag]);
            this.viewModelMock.Setup(x => x.CuratedCount).Returns(1);
            this.viewModelMock.Setup(x => x.IsBusy).Returns(false);
            this.viewModelMock.Setup(x => x.IsInitialized).Returns(true);
            this.viewModelMock.Setup(x => x.CanManageTags).Returns(true);
            this.viewModelMock.Setup(x => x.InitializeViewModel()).Returns(Task.CompletedTask);
            this.viewModelMock.SetupProperty(x => x.SearchQuery, string.Empty);
            this.viewModelMock.SetupProperty(x => x.SelectedFilter, TagFilterOption.All);
            this.viewModelMock.Setup(x => x.IsCurated(this.curatedTag.Id)).Returns(true);
            this.viewModelMock.Setup(x => x.IsCurated(this.communityTag.Id)).Returns(false);
            this.viewModelMock.Setup(x => x.ToggleCurated(It.IsAny<Tag>())).ReturnsAsync(Result.Success);
            this.viewModelMock.Setup(x => x.CreateTag(It.IsAny<string>(), It.IsAny<bool>())).ReturnsAsync(Result.Success);
            this.viewModelMock.Setup(x => x.RenameTag(It.IsAny<Tag>(), It.IsAny<string>())).ReturnsAsync(Result.Success);
            this.viewModelMock.Setup(x => x.DeleteTag(It.IsAny<Tag>())).ReturnsAsync(Result.Success);

            this.portalHost = this.context.Render<BbPortalHost>();
            this.dialogProvider = this.context.Render<BbDialogProvider>();
        }

        [TearDown]
        public async Task TearDown()
        {
            this.dialogProvider.Dispose();
            this.portalHost.Dispose();
            this.tagsSourceList.Dispose();
            await this.context.DisposeAsync();
        }

        [Test]
        public async Task VerifyRenderingAndFilterInteractions()
        {
            var tagsManager = this.context.Render<TagsManager>(parameters => parameters.Add(x => x.ViewModel, this.viewModelMock.Object));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TagsManager.FilterOptions, Has.Count.EqualTo(3));
                Assert.That(tagsManager.Markup, Does.Contain("1 curated · 2 total"));
                Assert.That(tagsManager.Markup, Does.Contain("sysml-v2"));
                Assert.That(tagsManager.Markup, Does.Contain("custom-tag"));
                Assert.That(tagsManager.Markup, Does.Contain("Curated"));
                Assert.That(tagsManager.Markup, Does.Contain("Community"));
                this.viewModelMock.Verify(x => x.InitializeViewModel(), Times.Once);
            }

            var searchInput = tagsManager.FindComponent<SearchInput>();
            await tagsManager.InvokeAsync(() => searchInput.Instance.ValueChanged.InvokeAsync("sysml"));
            Assert.That(this.viewModelMock.Object.SearchQuery, Is.EqualTo("sysml"));

            await tagsManager.InvokeAsync(() => searchInput.Instance.ValueChanged.InvokeAsync(null));
            Assert.That(this.viewModelMock.Object.SearchQuery, Is.EqualTo(string.Empty));

            var filterSelect = tagsManager.FindComponent<ForgeSelect<TagFilterOption>>();
            await tagsManager.InvokeAsync(() => filterSelect.Instance.ValueChanged.InvokeAsync(TagFilterOption.Curated));
            Assert.That(this.viewModelMock.Object.SelectedFilter, Is.EqualTo(TagFilterOption.Curated));

            // Empty state
            this.viewModelMock.Setup(x => x.FilteredTags).Returns([]);
            var emptyManager = this.context.Render<TagsManager>(parameters => parameters.Add(x => x.ViewModel, this.viewModelMock.Object));
            Assert.That(emptyManager.Markup, Does.Contain("No tags match the current filter."));

            // Loading state when not initialized
            this.viewModelMock.Setup(x => x.IsInitialized).Returns(false);
            var loadingManager = this.context.Render<TagsManager>(parameters => parameters.Add(x => x.ViewModel, this.viewModelMock.Object));
            Assert.That(loadingManager.Markup, Does.Contain("Loading tags..."));

            // Access denied state when initialized without permission
            this.viewModelMock.Setup(x => x.IsInitialized).Returns(true);
            this.viewModelMock.Setup(x => x.CanManageTags).Returns(false);
            var deniedManager = this.context.Render<TagsManager>(parameters => parameters.Add(x => x.ViewModel, this.viewModelMock.Object));
            Assert.That(deniedManager.Markup, Does.Contain("Access denied"));
        }

        [Test]
        public async Task VerifyAddTagDialogAndRowActions()
        {
            var tagsManager = this.context.Render<TagsManager>(parameters => parameters.Add(x => x.ViewModel, this.viewModelMock.Object));

            // Case 1: Clicking Add tag opens TagDialog in create mode and forwards OnResult to CreateTag
            _ = tagsManager.Find("#admin-add-tag-button").ClickAsync(new MouseEventArgs());
            var createDialog = this.dialogProvider.FindComponent<TagDialog>();
            Assert.That(createDialog.Instance.IsCreateMode, Is.True);
            await this.dialogProvider.InvokeAsync(() => createDialog.Instance.OnResult.InvokeAsync(new TagDialogResult("new-tag", true)));
            await this.dialogProvider.InvokeAsync(() => createDialog.Instance.DialogReference.CloseAsync(DialogResult.Ok()));
            this.viewModelMock.Verify(x => x.CreateTag("new-tag", true), Times.Once);

            // Case 2: Curate / Uncurate menu item delegates to ToggleCurated
            await tagsManager.Find($"#tag-actions-{this.curatedTag.Id}").ClickAsync(new MouseEventArgs());
            var curatedToggleItem = this.portalHost.FindComponents<BbDropdownMenuItem>().FirstOrDefault(x => x.Instance.HasId($"tag-curate-{this.curatedTag.Id}"));
            Assert.That(curatedToggleItem, Is.Not.Null);
            await tagsManager.InvokeAsync(() => curatedToggleItem!.Instance.OnClick.InvokeAsync());
            this.viewModelMock.Verify(x => x.ToggleCurated(this.curatedTag), Times.Once);

            // Case 3: Rename menu item opens TagDialog in rename mode and forwards OnResult to RenameTag
            var renameItem = this.portalHost.FindComponents<BbDropdownMenuItem>().FirstOrDefault(x => x.Instance.HasId($"tag-rename-{this.curatedTag.Id}"));
            Assert.That(renameItem, Is.Not.Null);
            _ = tagsManager.InvokeAsync(() => renameItem!.Instance.OnClick.InvokeAsync());
            await this.dialogProvider.WaitForStateAsync(() => this.dialogProvider.FindComponents<TagDialog>().Count > 0);
            var renameDialog = this.dialogProvider.FindComponent<TagDialog>();
            Assert.That(renameDialog.Instance.Tag, Is.EqualTo(this.curatedTag));
            await this.dialogProvider.InvokeAsync(() => renameDialog.Instance.OnResult.InvokeAsync(new TagDialogResult("renamed-tag", false)));
            await this.dialogProvider.InvokeAsync(() => renameDialog.Instance.DialogReference.CloseAsync(DialogResult.Ok()));
            this.viewModelMock.Verify(x => x.RenameTag(this.curatedTag, "renamed-tag"), Times.Once);

            // Case 4: Delete menu item opens confirmation dialog and deletes when confirmed
            await tagsManager.Find($"#tag-actions-{this.communityTag.Id}").ClickAsync(new MouseEventArgs());
            var deleteItem = this.portalHost.FindComponents<BbDropdownMenuItem>().FirstOrDefault(x => x.Instance.HasId($"tag-delete-{this.communityTag.Id}"));
            Assert.That(deleteItem, Is.Not.Null);
            _ = tagsManager.InvokeAsync(() => deleteItem!.Instance.OnClick.InvokeAsync());
            await this.dialogProvider.WaitForStateAsync(() => this.dialogProvider.FindAll("button").Any(button => button.TextContent.Trim() == "Delete"));
            var confirmButton = this.dialogProvider.FindAll("button").First(button => button.TextContent.Trim() == "Delete");
            await this.dialogProvider.InvokeAsync(() => confirmButton.ClickAsync());
            this.viewModelMock.Verify(x => x.DeleteTag(this.communityTag), Times.Once);
        }
    }
}
