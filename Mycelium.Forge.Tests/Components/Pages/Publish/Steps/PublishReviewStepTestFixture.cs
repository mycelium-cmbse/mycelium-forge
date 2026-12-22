// ------------------------------------------------------------------------------------------------
// <copyright file="PublishReviewStepTestFixture.cs" company="Starion Group S.A.">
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
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Models.Publish;
    using Mycelium.Forge.Models.Validation;
    using Mycelium.Forge.ViewModels.Publish;

    [TestFixture]
    public class PublishReviewStepTestFixture
    {
        private BunitContext context;
        private Mock<IPublishViewModel> viewModelMock;
        private Package package;
        private PackageVersion packageVersion;
        private Organization scope;
        private List<ValidationCheckModel> validationChecks;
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

            this.package = new Package
            {
                Name = "test-pkg",
                ShortName = "test-pkg",
                Description = "A test package",
                HomepageUrl = "https://example.com",
                DocumentationUrl = "https://docs.example.com",
                RepositoryUrl = "https://github.com/org/repo"
            };

            this.apacheLicense = new License { Id = Guid.NewGuid(), Name = "Apache License 2.0", SpdxIdentifier = "Apache-2.0", LicenseText = "Apache text" };
            this.mitLicense = new License { Id = Guid.NewGuid(), Name = "MIT License", SpdxIdentifier = "MIT", LicenseText = "MIT text" };

            this.packageVersion = new PackageVersion { Version = "1.0.0", ApplicableLicenses = [this.mitLicense.Id], ReleaseNotes = "Initial release notes" };
            this.scope = new Organization { Id = Guid.NewGuid(), Name = "Org", ShortName = "org" };
            this.validationChecks = [];
            this.stagedArtefact = new PublishArtefactModel { FileName = "pkg.kpar", Format = "SysML v2", SizeInBytes = 1024 };

            this.viewModelMock = new Mock<IPublishViewModel>();
            this.viewModelMock.Setup(x => x.Package).Returns(this.package);
            this.viewModelMock.Setup(x => x.PackageVersion).Returns(this.packageVersion);
            this.viewModelMock.Setup(x => x.AvailableLicenses).Returns([this.apacheLicense, this.mitLicense]);
            this.viewModelMock.SetupProperty(x => x.SelectedLicenses, [this.mitLicense]);
            this.viewModelMock.Setup(x => x.Tags).Returns(["tag1", "tag2"]);
            this.viewModelMock.Setup(x => x.Dependencies).Returns([("dep1", ">=1.0.0", true)]);
            this.viewModelMock.Setup(x => x.SelectedScope).Returns(this.scope);
            this.viewModelMock.Setup(x => x.ValidationChecks).Returns(this.validationChecks);
            this.viewModelMock.Setup(x => x.StagedArtefact).Returns(this.stagedArtefact);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyDisplayHelpers()
        {
            var renderedStep = this.context.Render<PublishReviewStep>(p => p.Add(x => x.ViewModel, this.viewModelMock.Object));
            var step = renderedStep.Instance;

            // Case 1: Populated fields produce correct display coordinates and summaries
            using (Assert.EnterMultipleScope())
            {
                Assert.That(step.GetScopePackageCoordinate(), Is.EqualTo("@org/test-pkg"));
                Assert.That(step.GetLicenseText(), Is.EqualTo("MIT"));
                Assert.That(step.GetHomepageUrlText(), Is.EqualTo("https://example.com"));
                Assert.That(step.GetDocumentationUrlText(), Is.EqualTo("https://docs.example.com"));
                Assert.That(step.GetRepositoryUrlText(), Is.EqualTo("https://github.com/org/repo"));
                Assert.That(step.GetTagsText(), Is.EqualTo("tag1, tag2"));
                Assert.That(step.GetDependenciesText(), Is.EqualTo("dep1 >=1.0.0"));
                Assert.That(step.GetReleaseNotesText(), Is.EqualTo("Initial release notes"));
                Assert.That(renderedStep.Markup, Does.Contain("Release notes"));
                Assert.That(renderedStep.Markup, Does.Contain("Initial release notes"));
                Assert.That(step.GetValidationStatusText(), Is.EqualTo("Passed all validation checks"));
            }

            // Case 2: Multiple applicable licenses are joined with comma separator
            this.viewModelMock.Object.SelectedLicenses = [this.apacheLicense, this.mitLicense];
            Assert.That(step.GetLicenseText(), Is.EqualTo("Apache-2.0, MIT"));

            // Case 3: Empty metadata fields fall back to None
            this.viewModelMock.Object.SelectedLicenses = [];
            this.viewModelMock.Setup(x => x.Tags).Returns([]);
            this.viewModelMock.Setup(x => x.Dependencies).Returns([]);
            this.package.HomepageUrl = string.Empty;
            this.package.DocumentationUrl = "   ";
            this.package.RepositoryUrl = null;
            this.packageVersion.ReleaseNotes = "   ";

            var emptyReleaseNotesStep = this.context.Render<PublishReviewStep>(p => p.Add(x => x.ViewModel, this.viewModelMock.Object));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(step.GetLicenseText(), Is.EqualTo("None"));
                Assert.That(step.GetHomepageUrlText(), Is.EqualTo("None"));
                Assert.That(step.GetDocumentationUrlText(), Is.EqualTo("None"));
                Assert.That(step.GetRepositoryUrlText(), Is.EqualTo("None"));
                Assert.That(step.GetTagsText(), Is.EqualTo("None"));
                Assert.That(step.GetDependenciesText(), Is.EqualTo("None"));
                Assert.That(step.GetReleaseNotesText(), Is.EqualTo("None"));
                Assert.That(emptyReleaseNotesStep.Markup, Does.Contain("Release notes"));
                Assert.That(emptyReleaseNotesStep.Markup, Does.Contain("None"));
            }

            // Case 4: Validation warnings and errors affect review status text
            this.validationChecks.Add(new ValidationCheckModel(ValidationTypes.License, ValidationStatus.Warning, "License warning"));
            Assert.That(step.GetValidationStatusText(), Does.Contain("Passed with 1 warning"));

            this.validationChecks.Add(new ValidationCheckModel(ValidationTypes.License, ValidationStatus.Warning, "License warning 2"));
            Assert.That(step.GetValidationStatusText(), Does.Contain("Passed with 2 warnings"));

            this.validationChecks.Add(new ValidationCheckModel(ValidationTypes.SchemaValidation, ValidationStatus.Fail, "Schema fail"));
            Assert.That(step.GetValidationStatusText(), Does.Contain("Failed with 1 error"));

            this.validationChecks.Add(new ValidationCheckModel(ValidationTypes.PackageVersion, ValidationStatus.Fail, "Version fail"));
            Assert.That(step.GetValidationStatusText(), Does.Contain("Failed with 2 errors"));
        }

        [Test]
        public async Task VerifyHandlePublish()
        {
            var published = false;
            var onPublish = new EventCallbackFactory().Create(this, () => { published = true; });

            var renderedStep = this.context.Render<PublishReviewStep>(parameters =>
            {
                parameters.Add(x => x.ViewModel, this.viewModelMock.Object);
                parameters.Add(x => x.OnPublish, onPublish);
            });

            // Case 1: Publishing without terms acknowledgment fails validation
            var publishButton = renderedStep.Find("#publish-submit-button");
            await publishButton.ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(published, Is.False);
                Assert.That(renderedStep.Instance.ValidationManager.HasError(nameof(PublishReviewStep.IsAcknowledged)), Is.True);
            }

            // Case 2: Acknowledging terms permits publishing callback invocation
            renderedStep.Instance.OnAcknowledgmentChanged(true);
            await publishButton.ClickAsync(new MouseEventArgs());

            Assert.That(published, Is.True);

            // Case 3: When already publishing, button click does not invoke callback
            published = false;
            this.viewModelMock.Setup(x => x.IsPublishing).Returns(true);
            await publishButton.ClickAsync(new MouseEventArgs());

            Assert.That(published, Is.False);
        }

        [Test]
        public async Task VerifyNavigationCallbacks()
        {
            var replaced = false;
            var navigatedStep = -1;
            var onReplace = new EventCallbackFactory().Create(this, () => { replaced = true; });
            var onNavigate = new EventCallbackFactory().Create(this, (int step) => { navigatedStep = step; });

            var renderedStep = this.context.Render<PublishReviewStep>(parameters =>
            {
                parameters.Add(x => x.ViewModel, this.viewModelMock.Object);
                parameters.Add(x => x.OnReplaceArtefact, onReplace);
                parameters.Add(x => x.OnNavigateToStep, onNavigate);
            });

            // Case 1: HandleReplaceArtefact triggers OnReplaceArtefact callback
            await renderedStep.Find("#publish-review-replace-button").ClickAsync(new MouseEventArgs());
            Assert.That(replaced, Is.True);

            // Case 2: HandleEditMetadata navigates to metadata step (1)
            await renderedStep.Find("#publish-review-edit-button").ClickAsync(new MouseEventArgs());
            Assert.That(navigatedStep, Is.EqualTo(1));

            // Case 3: HandleViewValidationDetails navigates to validation step (2)
            await renderedStep.Find("#publish-review-details-button").ClickAsync(new MouseEventArgs());
            Assert.That(navigatedStep, Is.EqualTo(2));
        }

        [Test]
        public void VerifyReadmePreview()
        {
            var emptyStep = this.context.Render<PublishReviewStep>(p => p.Add(x => x.ViewModel, this.viewModelMock.Object));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyStep.Instance.HasReadme, Is.False);
                Assert.That(emptyStep.FindComponents<ForgeMarkdown>(), Is.Empty);
                Assert.That(emptyStep.Markup, Does.Contain("No README provided."));
                Assert.That(emptyStep.Markup, Does.Not.Contain("README preview"));
            }

            this.packageVersion.Readme = "# Review Title\n\nSome **bold** text.";
            var populatedStep = this.context.Render<PublishReviewStep>(p => p.Add(x => x.ViewModel, this.viewModelMock.Object));
            var collapsible = populatedStep.FindComponents<BbCollapsible>()[0];
            var markdown = populatedStep.FindComponents<ForgeMarkdown>()[0];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(populatedStep.Instance.HasReadme, Is.True);
                Assert.That(collapsible, Is.Not.Null);
                Assert.That(markdown, Is.Not.Null);
                Assert.That(markdown.Instance.Content, Is.EqualTo(this.packageVersion.Readme));
                Assert.That(populatedStep.Markup, Does.Contain("README preview"));
                Assert.That(populatedStep.Markup, Does.Contain("<h1"));
                Assert.That(populatedStep.Markup, Does.Contain("Review Title</h1>"));
                Assert.That(populatedStep.Markup, Does.Contain("<strong>bold</strong>"));
                Assert.That(populatedStep.Markup, Does.Not.Contain("No README provided."));
            }
        }
    }
}
