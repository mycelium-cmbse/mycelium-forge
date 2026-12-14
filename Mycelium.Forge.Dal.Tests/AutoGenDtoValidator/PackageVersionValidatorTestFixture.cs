// ------------------------------------------------------------------------------------------------
// <copyright file="PackageVersionValidatorTestFixture.cs" company="Starion Group S.A.">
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
    public class PackageVersionValidatorTestFixture
    {
        private PackageVersionValidator validator;

        [SetUp]
        public void SetUp()
        {
            this.validator = new PackageVersionValidator();
        }

        [TestCase("1.0.0", true)]
        [TestCase("1.0.0-alpha.1+build.5", true)]
        [TestCase("1.0", false)]
        [TestCase("01.0.0", false)]
        [TestCase("v1.0.0", false)]
        [TestCase(null, false)]
        [TestCase("", false)]
        [TestCase("   ", false)]
        public async Task VerifyValidateDto(string version, bool expectedValid)
        {
            var packageVersion = new PackageVersion
            {
                Id = Guid.NewGuid(),
                CheckSum = new string('a', 64),
                CreatedAt = DateTime.UtcNow,
                ModifiedAt = DateTime.UtcNow,
                DownloadCount = 0,
                FileExtension = "kpar",
                Listed = true,
                Owner = Guid.NewGuid(),
                PublicationDate = DateTime.UtcNow,
                SizeInBytes = 1024,
                Version = version
            };

            var result = await this.validator.ValidateDto(packageVersion);

            if (expectedValid)
            {
                Assert.That(result.IsError, Is.False);
            }
            else if (string.IsNullOrWhiteSpace(version))
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(result.IsError, Is.True);
                    Assert.That(result.Errors, Has.Count.EqualTo(1));
                    Assert.That(result.Errors.Any(e => e.Description == "Version must follow SemVer 2.0.0 format (e.g. 1.0.0)."), Is.False);
                }
            }
            else
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(result.IsError, Is.True);
                    Assert.That(result.Errors.Any(e => e.Description == "Version must follow SemVer 2.0.0 format (e.g. 1.0.0)."), Is.True);
                }
            }
        }

        [Test]
        public async Task VerifyValidateFields()
        {
            var validResult = await this.validator.ValidateFields(new PackageVersion { Version = "1.2.3" }, x => x.Version);
            var invalidResult = await this.validator.ValidateFields(new PackageVersion { Version = "invalid" }, x => x.Version);
            var emptyResult = await this.validator.ValidateFields(new PackageVersion { Version = string.Empty }, x => x.Version);
            var whitespaceResult = await this.validator.ValidateFields(new PackageVersion { Version = "   " }, x => x.Version);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(validResult.IsError, Is.False);
                Assert.That(invalidResult.IsError, Is.True);
                Assert.That(emptyResult.IsError, Is.True);
                Assert.That(emptyResult.Errors, Has.Count.EqualTo(1));
                Assert.That(whitespaceResult.IsError, Is.True);
                Assert.That(whitespaceResult.Errors, Has.Count.EqualTo(1));
            }
        }
    }
}
