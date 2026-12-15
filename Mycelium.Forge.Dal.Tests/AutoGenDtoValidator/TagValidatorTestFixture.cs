// ------------------------------------------------------------------------------------------------
// <copyright file="TagValidatorTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.Tests.AutoGenDtoValidator
{
    using Mycelium.Forge.Common;
    using Mycelium.Forge.Common.Helpers;
    using Mycelium.Forge.Dal.AutoGenDtoValidator;

    using NUnit.Framework;

    [TestFixture]
    public class TagValidatorTestFixture
    {
        private TagValidator validator;

        [SetUp]
        public void SetUp()
        {
            this.validator = new TagValidator();
        }

        [Test]
        public async Task VerifyValidateDto()
        {
            var validTag = new Tag
            {
                Id = Guid.NewGuid(),
                Owner = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
                ModifiedAt = DateTime.UtcNow,
                Name = "sysml-v2"
            };

            var invalidTag = new Tag
            {
                Id = Guid.Empty,
                Owner = Guid.Empty,
                Name = string.Empty
            };

            var validResult = await this.validator.ValidateDto(validTag);
            var invalidResult = await this.validator.ValidateDto(invalidTag);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(validResult.IsError, Is.False);
                Assert.That(invalidResult.IsError, Is.True);
                Assert.That(invalidResult.Errors.Select(e => e.Code).ToList(), Does.Contain(nameof(Tag.Name)));
            }
        }

        [Test]
        public async Task VerifyValidateFields()
        {
            string[] validNames = ["a", "sysml-v2", "ecss-10", new('a', TagNormalizer.MaxLength)];
            string[] invalidNames = [string.Empty, "   ", "SysML", "sysml_v2", "sysml--v2", "-sysml", "sysml-", "sysml.v2", new('a', TagNormalizer.MaxLength + 1)];

            using (Assert.EnterMultipleScope())
            {
                foreach (var name in validNames)
                {
                    var result = await this.validator.ValidateFields(new Tag { Name = name }, x => x.Name);
                    Assert.That(result.IsError, Is.False);
                }

                foreach (var name in invalidNames)
                {
                    var result = await this.validator.ValidateFields(new Tag { Name = name }, x => x.Name);
                    Assert.That(result.IsError, Is.True);
                }
            }
        }
    }
}
