// ------------------------------------------------------------------------------------------------
// <copyright file="PackageContentsTabViewModelTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.ViewModels.PackageDetails
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Models.PackageDetails;
    using Mycelium.Forge.Services;
    using Mycelium.Forge.ViewModels.PackageDetails;

    [TestFixture]
    public class PackageContentsTabViewModelTestFixture
    {
        private Mock<IPackageArchiveService> packageArchiveServiceMock;
        private Mock<IArchiveFilePreviewService> archiveFilePreviewServiceMock;
        private Mock<INotificationService> notificationServiceMock;
        private Mock<ILogger<PackageContentsTabViewModel>> loggerMock;
        private IOptions<PackageLimitsOptions> packageLimitsOptions;
        private PackageContentsTabViewModel viewModel;
        private Package package;
        private Organization owner;
        private PackageVersion packageVersion;

        [SetUp]
        public void SetUp()
        {
            this.packageArchiveServiceMock = new Mock<IPackageArchiveService>();
            this.archiveFilePreviewServiceMock = new Mock<IArchiveFilePreviewService>();
            this.notificationServiceMock = new Mock<INotificationService>();
            this.loggerMock = new Mock<ILogger<PackageContentsTabViewModel>>();

            this.packageLimitsOptions = Options.Create(new PackageLimitsOptions { MaximumArchivePreviewSizeInMb = 10 });

            this.owner = new Organization { Id = Guid.NewGuid(), ShortName = "starion", Name = "Starion" };
            this.package = new Package { Id = Guid.NewGuid(), ShortName = "ecss-mm-pwr", Name = "ECSS-MM-PWR", Owner = this.owner.Id };

            this.packageVersion = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = this.package.Id,
                Version = "1.0.0",
                CheckSum = "hash123",
                SizeInBytes = 1024
            };

            this.viewModel = new PackageContentsTabViewModel(this.packageArchiveServiceMock.Object, this.archiveFilePreviewServiceMock.Object, this.notificationServiceMock.Object, this.packageLimitsOptions, this.loggerMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            this.viewModel.Dispose();
        }

        [Test]
        public async Task VerifyInitializeAsync()
        {
            // Case 1: Null inputs are ignored safely
            await this.viewModel.InitializeAsync(null!, null!, null!);
            this.packageArchiveServiceMock.Verify(x => x.SpoolArchiveToTempFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);

            // Case 2: Too large version sets IsTooLarge without spooling
            var largeVersion = new PackageVersion { Id = Guid.NewGuid(), Version = "2.0.0", SizeInBytes = (int)20L.MegabytesToBytes() };
            await this.viewModel.InitializeAsync(this.package, this.owner, largeVersion);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.viewModel.MaximumPreviewSize, Is.EqualTo(10L.MegabytesToBytes()));
                Assert.That(this.viewModel.IsTooLarge, Is.True);
                this.packageArchiveServiceMock.Verify(x => x.SpoolArchiveToTempFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
            }

            // Case 3: Spooling error sets ErrorMessage
            using var errorViewModel = new PackageContentsTabViewModel(this.packageArchiveServiceMock.Object, this.archiveFilePreviewServiceMock.Object, this.notificationServiceMock.Object, this.packageLimitsOptions, this.loggerMock.Object);

            this.packageArchiveServiceMock.Setup(x => x.SpoolArchiveToTempFileAsync("hash123", It.IsAny<CancellationToken>())).ReturnsAsync(Error.Failure(description: "Storage down"));

            await errorViewModel.InitializeAsync(this.package, this.owner, this.packageVersion);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(errorViewModel.IsTooLarge, Is.False);
                Assert.That(errorViewModel.ErrorMessage, Is.EqualTo("Storage down"));
                Assert.That(errorViewModel.IsLoading, Is.False);
            }

            // Case 4: Archive tree read error sets ErrorMessage
            using var treeErrorViewModel = new PackageContentsTabViewModel(this.packageArchiveServiceMock.Object, this.archiveFilePreviewServiceMock.Object, this.notificationServiceMock.Object, this.packageLimitsOptions, this.loggerMock.Object);

            this.packageArchiveServiceMock.Setup(x => x.SpoolArchiveToTempFileAsync("hash123", It.IsAny<CancellationToken>())).ReturnsAsync("corrupt-tree.zip");
            this.packageArchiveServiceMock.Setup(x => x.ReadArchiveTreeAsync("corrupt-tree.zip", It.IsAny<CancellationToken>())).ReturnsAsync(Error.Failure(description: "Corrupt zip"));

            await treeErrorViewModel.InitializeAsync(this.package, this.owner, this.packageVersion);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(treeErrorViewModel.ErrorMessage, Is.EqualTo("Corrupt zip"));
                Assert.That(treeErrorViewModel.TreeNodes, Is.Empty);
                Assert.That(treeErrorViewModel.IsLoading, Is.False);
            }

            // Case 5: Default file preview failure during initialization notifies and leaves SelectedNode null
            using var defaultPreviewErrorViewModel = new PackageContentsTabViewModel(this.packageArchiveServiceMock.Object, this.archiveFilePreviewServiceMock.Object, this.notificationServiceMock.Object, this.packageLimitsOptions, this.loggerMock.Object);
            var readmeNode = new ArchiveTreeNode { Name = "README.md", FullPath = "README.md", IsDirectory = false, SizeInBytes = 10 };

            this.packageArchiveServiceMock.Setup(x => x.SpoolArchiveToTempFileAsync("hash123", It.IsAny<CancellationToken>())).ReturnsAsync("broken-default.zip");
            this.packageArchiveServiceMock.Setup(x => x.ReadArchiveTreeAsync("broken-default.zip", It.IsAny<CancellationToken>())).ReturnsAsync(([readmeNode], 1));
            this.archiveFilePreviewServiceMock.Setup(x => x.FindDefaultDisplayableFile(It.IsAny<IReadOnlyList<ArchiveTreeNode>>())).Returns(readmeNode);
            this.archiveFilePreviewServiceMock.Setup(x => x.ReadFilePreviewAsync("broken-default.zip", "README.md", It.IsAny<long>(), It.IsAny<CancellationToken>())).ReturnsAsync(Error.Failure(description: "Preview failed"));

            await defaultPreviewErrorViewModel.InitializeAsync(this.package, this.owner, this.packageVersion);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(defaultPreviewErrorViewModel.SelectedNode, Is.Null);
                Assert.That(defaultPreviewErrorViewModel.SelectedFilePreview, Is.Null);
                Assert.That(defaultPreviewErrorViewModel.IsLoading, Is.False);
                this.notificationServiceMock.Verify(x => x.AddNotification("Preview failed", "Error", NotificationType.Error), Times.Once);
            }

            // Case 6: Happy path spools archive, reads tree, loads default file preview once during initialization, and cleans up on dispose
            var happyViewModel = new PackageContentsTabViewModel(this.packageArchiveServiceMock.Object, this.archiveFilePreviewServiceMock.Object, this.notificationServiceMock.Object, this.packageLimitsOptions, this.loggerMock.Object);
            var expectedPreview = new ArchiveFilePreviewModel { FileName = "README.md", FullPath = "README.md", PreviewKind = ArchiveFilePreviewKind.Markdown, MarkdownContent = "# Hi" };

            this.packageArchiveServiceMock.Setup(x => x.SpoolArchiveToTempFileAsync("hash123", It.IsAny<CancellationToken>())).ReturnsAsync("archive1.zip");
            this.packageArchiveServiceMock.Setup(x => x.ReadArchiveTreeAsync("archive1.zip", It.IsAny<CancellationToken>())).ReturnsAsync(([readmeNode], 1));
            this.archiveFilePreviewServiceMock.Setup(x => x.FindDefaultDisplayableFile(It.IsAny<IReadOnlyList<ArchiveTreeNode>>())).Returns(readmeNode);
            this.archiveFilePreviewServiceMock.Setup(x => x.ReadFilePreviewAsync("archive1.zip", "README.md", It.IsAny<long>(), It.IsAny<CancellationToken>())).ReturnsAsync(expectedPreview);

            await happyViewModel.InitializeAsync(this.package, this.owner, this.packageVersion);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(happyViewModel.ErrorMessage, Is.Empty);
                Assert.That(happyViewModel.TotalFileCount, Is.EqualTo(1));
                Assert.That(happyViewModel.TreeNodes, Has.Count.EqualTo(1));
                Assert.That(happyViewModel.SelectedNode, Is.EqualTo(readmeNode));
                Assert.That(happyViewModel.SelectedFilePreview, Is.EqualTo(expectedPreview));
                Assert.That(happyViewModel.IsLoading, Is.False);
                this.archiveFilePreviewServiceMock.Verify(x => x.ReadFilePreviewAsync("archive1.zip", "README.md", It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Once);
            }

            happyViewModel.Dispose();
            happyViewModel.Dispose();
            this.packageArchiveServiceMock.Verify(x => x.CleanupTempFile("archive1.zip"), Times.Once);
        }

        [Test]
        public async Task VerifySelectionCancellationAndErrorHandling()
        {
            var firstNode = new ArchiveTreeNode { Name = "first.txt", FullPath = "first.txt", SizeInBytes = 10 };
            var secondNode = new ArchiveTreeNode { Name = "second.txt", FullPath = "second.txt", SizeInBytes = 20 };
            var slowNode = new ArchiveTreeNode { Name = "slow.txt", FullPath = "slow.txt", SizeInBytes = 22 };
            var errorResultNode = new ArchiveTreeNode { Name = "corrupt.txt", FullPath = "corrupt.txt", SizeInBytes = 25 };
            var throwingNode = new ArchiveTreeNode { Name = "failing.txt", FullPath = "failing.txt", SizeInBytes = 30 };

            this.packageArchiveServiceMock.Setup(x => x.SpoolArchiveToTempFileAsync("hash123", It.IsAny<CancellationToken>())).ReturnsAsync("archive.zip");
            this.packageArchiveServiceMock.Setup(x => x.ReadArchiveTreeAsync("archive.zip", It.IsAny<CancellationToken>())).ReturnsAsync(([firstNode, secondNode, slowNode, errorResultNode, throwingNode], 5));
            this.archiveFilePreviewServiceMock.Setup(x => x.FindDefaultDisplayableFile(It.IsAny<IReadOnlyList<ArchiveTreeNode>>())).Returns((ArchiveTreeNode)null!);

            await this.viewModel.InitializeAsync(this.package, this.owner, this.packageVersion);

            var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var firstTokenCancelled = false;

            this.archiveFilePreviewServiceMock.Setup(x => x.ReadFilePreviewAsync("archive.zip", "first.txt", It.IsAny<long>(), It.IsAny<CancellationToken>())).Returns(async (string _, string _, long _, CancellationToken token) =>
                {
                    token.Register(() => firstTokenCancelled = true);
                    firstStarted.TrySetResult();
                    await Task.Delay(Timeout.Infinite, token);
                    return ErrorOrFactory.From(new ArchiveFilePreviewModel());
                });

            var secondPreview = new ArchiveFilePreviewModel { FileName = "second.txt", FullPath = "second.txt", PreviewKind = ArchiveFilePreviewKind.Text, Lines = ["ok"] };

            this.archiveFilePreviewServiceMock.Setup(x => x.ReadFilePreviewAsync("archive.zip", "second.txt", It.IsAny<long>(), It.IsAny<CancellationToken>())).ReturnsAsync(secondPreview);

            var slowStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var slowTokenCancelled = false;

            this.archiveFilePreviewServiceMock.Setup(x => x.ReadFilePreviewAsync("archive.zip", "slow.txt", It.IsAny<long>(), It.IsAny<CancellationToken>())).Returns(async (string _, string _, long _, CancellationToken token) =>
                {
                    token.Register(() => slowTokenCancelled = true);
                    slowStarted.TrySetResult();
                    await Task.Delay(Timeout.Infinite, token);
                    return ErrorOrFactory.From(new ArchiveFilePreviewModel());
                });

            this.archiveFilePreviewServiceMock.Setup(x => x.ReadFilePreviewAsync("archive.zip", "corrupt.txt", It.IsAny<long>(), It.IsAny<CancellationToken>())).ReturnsAsync(Error.Failure(description: "Corrupt entry"));
            this.archiveFilePreviewServiceMock.Setup(x => x.ReadFilePreviewAsync("archive.zip", "failing.txt", It.IsAny<long>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Boom"));

            this.loggerMock.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(true);
            var previewCancelLogged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            this.loggerMock.Setup(x => x.Log(LogLevel.Debug, It.IsAny<EventId>(), It.Is<It.IsAnyType>((v, t) => true), It.IsAny<OperationCanceledException>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>())).Callback(() => previewCancelLogged.TrySetResult());

            // Case 1: Rapidly switching selection cancels first request and loads second
            this.viewModel.SelectedNode = firstNode;
            await firstStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

            var secondCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            PropertyChangedEventHandler secondHandler = (_, args) =>
            {
                if (args.PropertyName == nameof(PackageContentsTabViewModel.IsLoading) && !this.viewModel.IsLoading && this.viewModel.SelectedFilePreview == secondPreview)
                {
                    secondCompleted.TrySetResult();
                }
            };

            this.viewModel.PropertyChanged += secondHandler;

            try
            {
                this.viewModel.SelectedNode = secondNode;
                await secondCompleted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            }
            finally
            {
                this.viewModel.PropertyChanged -= secondHandler;
            }

            await previewCancelLogged.Task.WaitAsync(TimeSpan.FromSeconds(5));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstTokenCancelled, Is.True);
                Assert.That(this.viewModel.SelectedFilePreview, Is.EqualTo(secondPreview));
                Assert.That(this.viewModel.IsLoading, Is.False);
                this.loggerMock.Verify(x => x.Log(LogLevel.Debug, It.IsAny<EventId>(), It.Is<It.IsAnyType>((v, t) => true), It.IsAny<OperationCanceledException>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.AtLeastOnce);
            }

            // Case 2: Switching A -> B (in-flight) -> A cancels B and resets IsLoading to false
            this.viewModel.SelectedNode = slowNode;
            await slowStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(this.viewModel.IsLoading, Is.True);

            this.viewModel.SelectedNode = secondNode;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(slowTokenCancelled, Is.True);
                Assert.That(this.viewModel.SelectedNode, Is.EqualTo(secondNode));
                Assert.That(this.viewModel.SelectedFilePreview, Is.EqualTo(secondPreview));
                Assert.That(this.viewModel.IsLoading, Is.False);
            }

            // Case 3: ErrorOr failure clears SelectedFilePreview and shows error notification
            var errorCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            PropertyChangedEventHandler errorHandler = (_, args) =>
            {
                if (args.PropertyName == nameof(PackageContentsTabViewModel.IsLoading) && this.viewModel is { IsLoading: false, SelectedFilePreview: null })
                {
                    errorCompleted.TrySetResult();
                }
            };

            this.viewModel.PropertyChanged += errorHandler;

            try
            {
                this.viewModel.SelectedNode = errorResultNode;
                await errorCompleted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            }
            finally
            {
                this.viewModel.PropertyChanged -= errorHandler;
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.viewModel.SelectedFilePreview, Is.Null);
                Assert.That(this.viewModel.IsLoading, Is.False);
                this.notificationServiceMock.Verify(x => x.AddNotification("Corrupt entry", "Error", NotificationType.Error), Times.Once);
            }

            // Case 4: Exception during preview clears SelectedFilePreview and shows error notification
            var exceptionCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            PropertyChangedEventHandler exceptionHandler = (_, args) =>
            {
                if (args.PropertyName == nameof(PackageContentsTabViewModel.IsLoading) && this.viewModel is { IsLoading: false, SelectedFilePreview: null })
                {
                    exceptionCompleted.TrySetResult();
                }
            };

            this.viewModel.PropertyChanged += exceptionHandler;

            try
            {
                this.viewModel.SelectedNode = throwingNode;
                await exceptionCompleted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            }
            finally
            {
                this.viewModel.PropertyChanged -= exceptionHandler;
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.viewModel.SelectedFilePreview, Is.Null);
                Assert.That(this.viewModel.IsLoading, Is.False);
                this.notificationServiceMock.Verify(x => x.AddNotification("Unable to load the selected file preview.", "Error", NotificationType.Error), Times.Once);
            }

            // Case 5: Dispose cancels in-flight spooling
            var inFlightViewModel = new PackageContentsTabViewModel(this.packageArchiveServiceMock.Object, this.archiveFilePreviewServiceMock.Object, this.notificationServiceMock.Object, this.packageLimitsOptions, this.loggerMock.Object);
            var spoolStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var spoolCancelled = false;

            this.packageArchiveServiceMock.Setup(x => x.SpoolArchiveToTempFileAsync("hash123", It.IsAny<CancellationToken>())).Returns(async (string _, CancellationToken token) =>
                {
                    token.Register(() => spoolCancelled = true);
                    spoolStarted.TrySetResult();
                    await Task.Delay(Timeout.Infinite, token);
                    return ErrorOrFactory.From("never.zip");
                });

            var initializeTask = inFlightViewModel.InitializeAsync(this.package, this.owner, this.packageVersion);
            await spoolStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            inFlightViewModel.Dispose();
            await initializeTask;

            Assert.That(spoolCancelled, Is.True);
        }
    }
}
