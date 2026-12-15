// ------------------------------------------------------------------------------------------------
// <copyright file="PublishMetadataStepTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.Publish.Steps
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Microsoft.AspNetCore.Components;
    using Microsoft.AspNetCore.Components.Web;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Common;
    using Mycelium.Forge.Components.Pages.Publish.Steps;
    using Mycelium.Forge.Extractors.Enums;
    using Mycelium.Forge.Models.Publish;
    using Mycelium.Forge.Tests.TestHelpers;
    using Mycelium.Forge.ViewModels.Publish;

    [TestFixture]
    public class PublishMetadataStepTestFixture
    {
        private BunitContext context;
        private Mock<IPublishViewModel> viewModelMock;
        private Mock<IPublishMetadataViewModel> metadataViewModelMock;
        private Package package;
        private PackageVersion packageVersion;
        private Organization organizationScope;
        private Account accountScope;
        private PublishArtefactModel stagedArtefact;
        private License apacheLicense;
        private License mitLicense;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();
            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

            this.package = new Package { Name = "test-pkg", ShortName = "test-pkg", Description = "A description" };
            this.packageVersion = new PackageVersion { Version = "1.0.0" };
            this.organizationScope = new Organization { Id = Guid.NewGuid(), Name = "Org", ShortName = "org", DefaultPackageVisibility = VisibilityKind.INTERNAL };
            this.accountScope = new Account { Id = Guid.NewGuid(), Name = "User", ShortName = "user", IsVerified = false, DefaultPackageVisibility = VisibilityKind.PRIVATE };
            this.stagedArtefact = new PublishArtefactModel { Kind = ArtifactKind.Kpar, StagingToken = "token-kpar" };
            this.apacheLicense = new License { Id = Guid.NewGuid(), Name = "Apache License 2.0", SpdxIdentifier = "Apache-2.0", LicenseText = "Apache text" };
            this.mitLicense = new License { Id = Guid.NewGuid(), Name = "MIT License", SpdxIdentifier = "MIT", LicenseText = "MIT text" };

            this.metadataViewModelMock = new Mock<IPublishMetadataViewModel>();
            this.metadataViewModelMock.SetupProperty(x => x.SelectedScope, this.organizationScope);
            this.metadataViewModelMock.Setup(x => x.SelectedLicenses).Returns([]);
            this.metadataViewModelMock.Setup(x => x.SelectedTags).Returns([]);
            this.metadataViewModelMock.Setup(x => x.CuratedTags).Returns([]);
            this.metadataViewModelMock.Setup(x => x.AvailableLicenses).Returns([this.apacheLicense, this.mitLicense]);
            this.metadataViewModelMock.Setup(x => x.ScopeOptions).Returns([this.organizationScope, this.accountScope]);

            this.viewModelMock = new Mock<IPublishViewModel>();
            this.viewModelMock.Setup(x => x.MetadataViewModel).Returns(this.metadataViewModelMock.Object);
            this.viewModelMock.Setup(x => x.Package).Returns(this.package);
            this.viewModelMock.Setup(x => x.PackageVersion).Returns(this.packageVersion);
            this.viewModelMock.Setup(x => x.StagedArtefact).Returns(this.stagedArtefact);
            this.viewModelMock.Setup(x => x.CanUpdateExistingPackage).Returns(true);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public async Task VerifyChangeHandlers()
        {
            var renderedStep = this.context.Render<PublishMetadataStep>(p => p.Add(x => x.ViewModel, this.viewModelMock.Object));
            var step = renderedStep.Instance;

            // Case 1: Changing scope updates selected scope and synchronizes package defaults
            step.OnScopeChanged(this.accountScope);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.metadataViewModelMock.Object.SelectedScope, Is.EqualTo(this.accountScope));
                Assert.That(this.package.Visibility, Is.EqualTo(VisibilityKind.PRIVATE));
            }

            // Case 2: Changing metadata fields updates underlying models
            step.OnPackageNameChanged("New Name");
            step.OnPackageShortNameChanged("new-short-name");
            step.OnVersionChanged("2.3.4");
            step.OnReleaseNotesChanged("Notes");
            step.OnDescriptionChanged("New Description");
            step.OnHomepageUrlChanged("https://example.com");
            step.OnDocumentationUrlChanged("https://docs.example.com");
            step.OnRepositoryUrlChanged("https://github.com/org/repo");
            step.OnVisibilityChanged(VisibilityKind.PUBLIC);
            step.OnTagsChanged([" Tag_1 ", "tag2", "tag-1"]);
            var curatedTag = new Tag { Id = Guid.NewGuid(), Name = "sysml-v2" };
            step.OnToggleCuratedTag(curatedTag);

            var readmeEditor = renderedStep.FindComponents<BbMarkdownEditor>().FirstOrDefault(x => string.Equals(x.Instance.Id, "publish-readme", StringComparison.Ordinal));
            Assert.That(readmeEditor, Is.Not.Null);

            step.ValidationManager.Check(nameof(IPackageVersion.Readme), false, "README error");
            await renderedStep.InvokeAsync(() => readmeEditor!.Instance.ValueChanged.InvokeAsync("# Release README"));

            var licenseSelector = renderedStep.FindComponents<BbMultiSelect<ILicense>>().FirstOrDefault(x => x.Instance.HasId("publish-license"));
            Assert.That(licenseSelector, Is.Not.Null);
            Assert.That(licenseSelector!.Instance.Options!.Select(x => x.Text), Is.EqualTo((string[])["Apache License 2.0", "MIT License"]));
            await renderedStep.InvokeAsync(() => licenseSelector.Instance.ValuesChanged.InvokeAsync([this.mitLicense, this.apacheLicense]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.package.Name, Is.EqualTo("New Name"));
                Assert.That(this.package.ShortName, Is.EqualTo("new-short-name"));
                Assert.That(this.packageVersion.Version, Is.EqualTo("2.3.4"));
                Assert.That(this.packageVersion.ReleaseNotes, Is.EqualTo("Notes"));
                Assert.That(this.packageVersion.Readme, Is.EqualTo("# Release README"));
                Assert.That(step.ValidationManager.HasError(nameof(IPackageVersion.Readme)), Is.False);
                Assert.That(this.package.Description, Is.EqualTo("New Description"));
                Assert.That(this.package.HomepageUrl, Is.EqualTo("https://example.com"));
                Assert.That(this.package.DocumentationUrl, Is.EqualTo("https://docs.example.com"));
                Assert.That(this.package.RepositoryUrl, Is.EqualTo("https://github.com/org/repo"));
                string[] expectedTags = ["tag-1", "tag2"];
                ILicense[] expectedLicenses = [this.mitLicense, this.apacheLicense];
                this.metadataViewModelMock.Verify(x => x.UpdateSelectedLicenses(It.Is<IEnumerable<ILicense>>(licenses => licenses.SequenceEqual(expectedLicenses))), Times.Once);
                Assert.That(this.package.Visibility, Is.EqualTo(VisibilityKind.PUBLIC));
                this.metadataViewModelMock.Verify(x => x.UpdateSelectedTags(It.Is<IEnumerable<string>>(tags => tags.SequenceEqual(expectedTags))), Times.Once);
                this.metadataViewModelMock.Verify(x => x.ToggleCuratedTag(curatedTag), Times.Once);
            }

            // Case 3: Passing null license selection clears licenses
            step.OnLicensesChanged(null);
            this.metadataViewModelMock.Verify(x => x.UpdateSelectedLicenses(It.Is<IEnumerable<ILicense>>(licenses => !licenses.Any())), Times.Once);
        }

        [Test]
        public async Task VerifyHandleContinue()
        {
            var continued = false;
            var onContinue = new EventCallbackFactory().Create(this, () => { continued = true; });

            var renderedStep = this.context.Render<PublishMetadataStep>(parameters =>
            {
                parameters.Add(x => x.ViewModel, this.viewModelMock.Object);
                parameters.Add(x => x.OnContinue, onContinue);
                parameters.Add(x => x.OnBack, EventCallback.Empty);
            });

            var continueButton = renderedStep.Find("#publish-continue-to-validation-button");

            // Case 1: Valid initial state continues to validation step
            await continueButton.ClickAsync(new MouseEventArgs());

            Assert.That(continued, Is.True);

            // Case 2: Missing package name prevents continuation
            continued = false;
            this.package.Name = string.Empty;
            await continueButton.ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(continued, Is.False);
                Assert.That(renderedStep.Instance.ValidationManager.HasError(nameof(IPackage.Name)), Is.True);
            }

            // Case 3: Invalid package short name prevents continuation
            this.package.Name = "Valid Name";
            this.package.ShortName = "Invalid_ShortName";
            await continueButton.ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(continued, Is.False);
                Assert.That(renderedStep.Instance.ValidationManager.HasError(nameof(IPackage.ShortName)), Is.True);
            }

            // Case 4: Invalid semantic version prevents continuation
            this.package.ShortName = "valid-short-name";
            this.packageVersion.Version = "not-semver";
            await continueButton.ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(continued, Is.False);
                Assert.That(renderedStep.Instance.ValidationManager.HasError(nameof(IPackageVersion.Version)), Is.True);
            }

            // Case 5: Empty description prevents continuation
            this.packageVersion.Version = "1.0.0";
            this.package.Description = string.Empty;
            await continueButton.ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(continued, Is.False);
                Assert.That(renderedStep.Instance.ValidationManager.HasError(nameof(IPackage.Description)), Is.True);
            }

            // Case 6: Invalid optional URLs prevent continuation
            this.package.Description = "Valid Description";
            this.package.HomepageUrl = "not-a-url";
            this.package.DocumentationUrl = "ftp://docs.example.com";
            this.package.RepositoryUrl = "https:///path";
            await continueButton.ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(continued, Is.False);
                Assert.That(renderedStep.Instance.ValidationManager.HasError(nameof(IPackage.HomepageUrl)), Is.True);
                Assert.That(renderedStep.Instance.ValidationManager.HasError(nameof(IPackage.DocumentationUrl)), Is.True);
                Assert.That(renderedStep.Instance.ValidationManager.HasError(nameof(IPackage.RepositoryUrl)), Is.True);
            }

            // Case 7: Existing package with update permission validates editable metadata; read-only skips metadata validation
            this.package.HomepageUrl = "https://example.com";
            this.package.DocumentationUrl = "https://docs.example.com";
            this.package.RepositoryUrl = "https://github.com/org/repo";
            this.viewModelMock.Setup(x => x.IsExistingPackage).Returns(true);
            this.viewModelMock.Setup(x => x.CanUpdateExistingPackage).Returns(true);
            this.packageVersion.Version = "invalid-ver";

            var existingStep = this.context.Render<PublishMetadataStep>(parameters =>
            {
                parameters.Add(x => x.ViewModel, this.viewModelMock.Object);
                parameters.Add(x => x.OnContinue, onContinue);
                parameters.Add(x => x.OnBack, EventCallback.Empty);
            });

            var existingContinueButton = existingStep.Find("#publish-continue-to-validation-button");
            await existingContinueButton.ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(continued, Is.False);
                Assert.That(existingStep.Instance.ValidationManager.HasError(nameof(IPackageVersion.Version)), Is.True);
            }

            this.packageVersion.Version = "2.0.0";
            await existingContinueButton.ClickAsync(new MouseEventArgs());
            Assert.That(continued, Is.True);

            continued = false;
            this.viewModelMock.Setup(x => x.CanUpdateExistingPackage).Returns(false);
            this.package.Name = string.Empty;
            this.package.HomepageUrl = "invalid";
            await existingContinueButton.ClickAsync(new MouseEventArgs());
            Assert.That(continued, Is.True);
        }

        [Test]
        public void VerifyPropertiesAndHelpers()
        {
            var renderedStep = this.context.Render<PublishMetadataStep>(p => p.Add(x => x.ViewModel, this.viewModelMock.Object));
            var step = renderedStep.Instance;

            // Case 1: Organization scope verified properties and visibility constraints
            using (Assert.EnterMultipleScope())
            {
                Assert.That(step.IsKpar, Is.True);
                Assert.That(step.IsPackageNameDisabled, Is.True);
                Assert.That(step.IsSelectedScopeVerified, Is.True);
                Assert.That(step.IsScopeOrganization, Is.True);
                Assert.That(step.GetScopePackageCoordinate(), Is.EqualTo("@org/test-pkg"));
                Assert.That(step.IsVisibilityItemDisabled(VisibilityKind.INTERNAL), Is.False);
            }

            // Case 2: Account scope unverified properties and internal visibility disabled
            this.metadataViewModelMock.Object.SelectedScope = this.accountScope;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(step.IsSelectedScopeVerified, Is.False);
                Assert.That(step.IsScopeOrganization, Is.False);
                Assert.That(step.IsVisibilityItemDisabled(VisibilityKind.INTERNAL), Is.True);
                Assert.That(step.IsVisibilityItemDisabled(VisibilityKind.PUBLIC), Is.False);
                Assert.That(step.HasSelectedLicenses, Is.False);
                Assert.That(renderedStep.FindComponents<LicenseBadges>(), Is.Empty);
            }

            // Case 3: Selecting applicable licenses exposes HasSelectedLicenses and LicenseBadges
            this.metadataViewModelMock.Setup(x => x.SelectedLicenses).Returns([this.mitLicense]);
            renderedStep.Render();

            var licenseBadges = renderedStep.FindComponents<LicenseBadges>();

            var curatedTag = new Tag { Id = Guid.NewGuid(), Name = "sysml-v2" };
            var unselectedTag = new Tag { Id = Guid.NewGuid(), Name = "mbse" };
            this.metadataViewModelMock.Setup(x => x.CuratedTags).Returns([curatedTag, unselectedTag]);
            this.metadataViewModelMock.Setup(x => x.SelectedTags).Returns([curatedTag]);
            this.metadataViewModelMock.Setup(x => x.IsTagSelected(It.IsAny<ITag>())).Returns<ITag>(tag => this.metadataViewModelMock.Object.SelectedTags.Any(selected => selected.Id == tag.Id));
            renderedStep.Render();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(step.HasSelectedLicenses, Is.True);
                Assert.That(step.HasCuratedTags, Is.True);
                Assert.That(step.SelectedTagNames, Is.EqualTo((string[])["sysml-v2"]));
                Assert.That(step.GetCuratedTagVariant(curatedTag), Is.EqualTo(ButtonVariant.Default));
                Assert.That(step.GetCuratedTagVariant(unselectedTag), Is.EqualTo(ButtonVariant.Outline));
                Assert.That(licenseBadges, Has.Count.EqualTo(1));
                Assert.That(licenseBadges[0].Instance.Licenses, Is.EqualTo((ILicense[])[this.mitLicense]));
                Assert.That(renderedStep.Markup, Does.Contain("Click a badge to view the full license text."));
            }

            // Case 4: Read-only metadata flags for existing package without update permission
            this.stagedArtefact.Kind = ArtifactKind.EcssC3;
            this.viewModelMock.Setup(x => x.IsExistingPackage).Returns(true);
            this.viewModelMock.Setup(x => x.CanUpdateExistingPackage).Returns(true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(step.IsPackageMetadataReadOnly, Is.False);
                Assert.That(step.IsPackageNameDisabled, Is.False);
            }

            this.viewModelMock.Setup(x => x.CanUpdateExistingPackage).Returns(false);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(step.IsPackageMetadataReadOnly, Is.True);
                Assert.That(step.IsPackageNameDisabled, Is.True);
            }

            // Case 5: Applied tags load failure disables tag input and curated tag buttons
            this.viewModelMock.Setup(x => x.CanUpdateExistingPackage).Returns(true);
            renderedStep.Render();

            var tagInput = renderedStep.FindComponent<BbTagInput>();
            var curatedButtonsBefore = renderedStep.FindComponents<BbButton>().Where(x => x.Markup.Contains("sysml-v2")).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(step.IsTagsReadOnly, Is.False);
                Assert.That(tagInput.Instance.Disabled, Is.False);
                Assert.That(curatedButtonsBefore, Is.Not.Empty);
                Assert.That(curatedButtonsBefore.All(x => !x.Instance.Disabled), Is.True);
            }

            this.metadataViewModelMock.Setup(x => x.HasAppliedTagsLoadFailed).Returns(true);
            renderedStep.Render();

            var disabledTagInput = renderedStep.FindComponent<BbTagInput>();
            var curatedButtonsAfter = renderedStep.FindComponents<BbButton>().Where(x => x.Markup.Contains("sysml-v2")).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(step.IsTagsReadOnly, Is.True);
                Assert.That(disabledTagInput.Instance.Disabled, Is.True);
                Assert.That(curatedButtonsAfter, Is.Not.Empty);
                Assert.That(curatedButtonsAfter.All(x => x.Instance.Disabled), Is.True);
            }
        }
    }
}
