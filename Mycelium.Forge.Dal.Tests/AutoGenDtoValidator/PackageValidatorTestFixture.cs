// ------------------------------------------------------------------------------------------------
// <copyright file="PackageValidatorTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.Tests.AutoGenDtoValidator
{
    using Mycelium.Forge.Common;
    using Mycelium.Forge.Dal.AutoGenDtoValidator;

    using NUnit.Framework;

    [TestFixture]
    public class PackageValidatorTestFixture
    {
        private PackageValidator validator;

        [SetUp]
        public void SetUp()
        {
            this.validator = new PackageValidator();
        }

        [Test]
        public async Task VerifyValidateDto()
        {
            var validPackage = new Package
            {
                Id = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
                ModifiedAt = DateTime.UtcNow,
                Name = "TestPackage",
                ShortName = "test-pkg",
                Description = "A valid test package description",
                Owner = Guid.NewGuid(),
                PackageOwner = [Guid.NewGuid()],
                PackageType = Guid.NewGuid(),
                Version = [Guid.NewGuid()],
                Listed = true,
                Visibility = VisibilityKind.PUBLIC
            };

            var invalidPackage = new Package
            {
                Id = Guid.Empty,
                CreatedAt = default,
                ModifiedAt = default,
                Name = string.Empty,
                ShortName = string.Empty,
                Owner = Guid.Empty,
                PackageOwner = [],
                PackageType = Guid.Empty
            };

            var validResult = await this.validator.ValidateDto(validPackage);
            var invalidResult = await this.validator.ValidateDto(invalidPackage);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(validResult.IsError, Is.False);
                Assert.That(invalidResult.IsError, Is.True);
            }
        }

        [Test]
        public async Task VerifyValidateFields()
        {
            var packageWithValidNameOnly = new Package
            {
                Name = "ValidName",
                ShortName = string.Empty
            };

            var packageWithPackageType = new Package
            {
                PackageType = Guid.NewGuid()
            };

            var packageWithEmptyPackageType = new Package
            {
                PackageType = Guid.Empty
            };

            var whitespaceDescPackage = new Package { Description = "   " };
            var emptyOwnerPackage = new Package { PackageOwner = [] };
            var emptyGuidOwnerPackage = new Package { PackageOwner = [Guid.Empty] };
            var validOwnerPackage = new Package { PackageOwner = [Guid.NewGuid()] };
            var invalidRegexPackage = new Package { ShortName = "INVALID_NAME" };
            var validRegexPackage = new Package { ShortName = "valid-pkg-1" };
            var nullDocUrlPackage = new Package { DocumentationUrl = null };
            var emptyDocUrlPackage = new Package { DocumentationUrl = string.Empty };
            var validHttpDocUrlPackage = new Package { DocumentationUrl = "http://docs.example.com" };
            var validHttpsDocUrlPackage = new Package { DocumentationUrl = "https://docs.example.com/guide" };
            var invalidDocUrlPackage = new Package { DocumentationUrl = "ftp://docs.example.com" };
            var nullHomepageUrlPackage = new Package { HomepageUrl = null };
            var emptyHomepageUrlPackage = new Package { HomepageUrl = string.Empty };
            var validHttpHomepageUrlPackage = new Package { HomepageUrl = "http://example.com" };
            var validHttpsHomepageUrlPackage = new Package { HomepageUrl = "https://example.com" };
            var invalidHomepageUrlPackage = new Package { HomepageUrl = "not-a-url" };
            var nullRepoUrlPackage = new Package { RepositoryUrl = null };
            var emptyRepoUrlPackage = new Package { RepositoryUrl = string.Empty };
            var validHttpRepoUrlPackage = new Package { RepositoryUrl = "http://git.example.com/repo" };
            var validHttpsRepoUrlPackage = new Package { RepositoryUrl = "https://github.com/org/repo" };
            var invalidRepoUrlPackage = new Package { RepositoryUrl = "https:///path" };

            var nameResult = await this.validator.ValidateFields(packageWithValidNameOnly, x => x.Name);
            var shortNameResult = await this.validator.ValidateFields(packageWithValidNameOnly, x => x.ShortName);
            var validPackageTypeResult = await this.validator.ValidateFields(packageWithPackageType, x => x.PackageType);
            var invalidPackageTypeResult = await this.validator.ValidateFields(packageWithEmptyPackageType, x => x.PackageType);
            var whitespaceDescResult = await this.validator.ValidateFields(whitespaceDescPackage, x => x.Description);
            var emptyOwnerResult = await this.validator.ValidateFields(emptyOwnerPackage, x => x.PackageOwner);
            var emptyGuidOwnerResult = await this.validator.ValidateFields(emptyGuidOwnerPackage, x => x.PackageOwner);
            var validOwnerResult = await this.validator.ValidateFields(validOwnerPackage, x => x.PackageOwner);
            var invalidRegexResult = await this.validator.ValidateFields(invalidRegexPackage, x => x.ShortName);
            var validRegexResult = await this.validator.ValidateFields(validRegexPackage, x => x.ShortName);
            var nullDocUrlResult = await this.validator.ValidateFields(nullDocUrlPackage, x => x.DocumentationUrl);
            var emptyDocUrlResult = await this.validator.ValidateFields(emptyDocUrlPackage, x => x.DocumentationUrl);
            var validHttpDocUrlResult = await this.validator.ValidateFields(validHttpDocUrlPackage, x => x.DocumentationUrl);
            var validHttpsDocUrlResult = await this.validator.ValidateFields(validHttpsDocUrlPackage, x => x.DocumentationUrl);
            var invalidDocUrlResult = await this.validator.ValidateFields(invalidDocUrlPackage, x => x.DocumentationUrl);
            var nullHomepageUrlResult = await this.validator.ValidateFields(nullHomepageUrlPackage, x => x.HomepageUrl);
            var emptyHomepageUrlResult = await this.validator.ValidateFields(emptyHomepageUrlPackage, x => x.HomepageUrl);
            var validHttpHomepageUrlResult = await this.validator.ValidateFields(validHttpHomepageUrlPackage, x => x.HomepageUrl);
            var validHttpsHomepageUrlResult = await this.validator.ValidateFields(validHttpsHomepageUrlPackage, x => x.HomepageUrl);
            var invalidHomepageUrlResult = await this.validator.ValidateFields(invalidHomepageUrlPackage, x => x.HomepageUrl);
            var nullRepoUrlResult = await this.validator.ValidateFields(nullRepoUrlPackage, x => x.RepositoryUrl);
            var emptyRepoUrlResult = await this.validator.ValidateFields(emptyRepoUrlPackage, x => x.RepositoryUrl);
            var validHttpRepoUrlResult = await this.validator.ValidateFields(validHttpRepoUrlPackage, x => x.RepositoryUrl);
            var validHttpsRepoUrlResult = await this.validator.ValidateFields(validHttpsRepoUrlPackage, x => x.RepositoryUrl);
            var invalidRepoUrlResult = await this.validator.ValidateFields(invalidRepoUrlPackage, x => x.RepositoryUrl);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nameResult.IsError, Is.False);
                Assert.That(shortNameResult.IsError, Is.True);
                Assert.That(validPackageTypeResult.IsError, Is.False);
                Assert.That(invalidPackageTypeResult.IsError, Is.True);
                Assert.That(whitespaceDescResult.IsError, Is.True);
                Assert.That(emptyOwnerResult.IsError, Is.True);
                Assert.That(emptyGuidOwnerResult.IsError, Is.True);
                Assert.That(validOwnerResult.IsError, Is.False);
                Assert.That(invalidRegexResult.IsError, Is.True);
                Assert.That(validRegexResult.IsError, Is.False);
                Assert.That(nullDocUrlResult.IsError, Is.False);
                Assert.That(emptyDocUrlResult.IsError, Is.False);
                Assert.That(validHttpDocUrlResult.IsError, Is.False);
                Assert.That(validHttpsDocUrlResult.IsError, Is.False);
                Assert.That(invalidDocUrlResult.IsError, Is.True);
                Assert.That(nullHomepageUrlResult.IsError, Is.False);
                Assert.That(emptyHomepageUrlResult.IsError, Is.False);
                Assert.That(validHttpHomepageUrlResult.IsError, Is.False);
                Assert.That(validHttpsHomepageUrlResult.IsError, Is.False);
                Assert.That(invalidHomepageUrlResult.IsError, Is.True);
                Assert.That(nullRepoUrlResult.IsError, Is.False);
                Assert.That(emptyRepoUrlResult.IsError, Is.False);
                Assert.That(validHttpRepoUrlResult.IsError, Is.False);
                Assert.That(validHttpsRepoUrlResult.IsError, Is.False);
                Assert.That(invalidRepoUrlResult.IsError, Is.True);
            }
        }
    }
}
