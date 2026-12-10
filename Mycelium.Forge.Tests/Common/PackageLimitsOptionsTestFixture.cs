// ------------------------------------------------------------------------------------------------
// <copyright file="PackageLimitsOptionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Common
{
    using System.Collections.Generic;

    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Common;

    [TestFixture]
    public class PackageLimitsOptionsTestFixture
    {
        [Test]
        public void VerifyPackageLimitsOptions()
        {
            // Case 1: Default values
            var defaultOptions = new PackageLimitsOptions();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(PackageLimitsOptions.SectionName, Is.EqualTo("PackageLimits"));
                Assert.That(defaultOptions.MaximumUploadFileSizeInMb, Is.EqualTo(250));
                Assert.That(defaultOptions.MaximumArchivePreviewSizeInMb, Is.EqualTo(100));
            }

            // Case 2: Section configuration keys bind case-insensitively through IOptions<PackageLimitsOptions>
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { { $"{PackageLimitsOptions.SectionName}:MaximumUploadFileSizeInMB", "300" }, { $"{PackageLimitsOptions.SectionName}:MaximumArchivePreviewSizeInMB", "64" } }).Build();
            var services = new ServiceCollection();
            services.Configure<PackageLimitsOptions>(configuration.GetSection(PackageLimitsOptions.SectionName));
            using var provider = services.BuildServiceProvider();
            var boundOptions = provider.GetRequiredService<IOptions<PackageLimitsOptions>>().Value;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(boundOptions.MaximumUploadFileSizeInMb, Is.EqualTo(300));
                Assert.That(boundOptions.MaximumArchivePreviewSizeInMb, Is.EqualTo(64));
            }
        }
    }
}
