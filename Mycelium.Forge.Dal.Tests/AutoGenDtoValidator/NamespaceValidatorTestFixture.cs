// ------------------------------------------------------------------------------------------------
// <copyright file="NamespaceValidatorTestFixture.cs" company="Starion Group S.A.">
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
    public class NamespaceValidatorTestFixture
    {
        private AccountValidator validator;

        [SetUp]
        public void SetUp()
        {
            this.validator = new AccountValidator();
        }

        [TestCase("a", true)]
        [TestCase("0", true)]
        [TestCase("my-namespace", true)]
        [TestCase("abc-123", true)]
        [TestCase("", false)]
        [TestCase("-a", false)]
        [TestCase("a-", false)]
        [TestCase("A", false)]
        [TestCase("a b", false)]
        [TestCase("a.b", false)]
        [TestCase("a_b", false)]
        public void VerifyShortNameFormatRegex(string shortName, bool expectedValid)
        {
            var isMatch = NamespaceValidator<IAccount>.ShortNameFormatRegex().IsMatch(shortName);

            Assert.That(isMatch, Is.EqualTo(expectedValid));
        }

        [Test]
        public async Task VerifyValidateFields()
        {
            var validResult = await this.validator.ValidateFields(new Account { ShortName = "valid-name" }, x => x.ShortName);
            var emptyResult = await this.validator.ValidateFields(new Account { ShortName = string.Empty }, x => x.ShortName);
            var whitespaceResult = await this.validator.ValidateFields(new Account { ShortName = "   " }, x => x.ShortName);
            var invalidResult = await this.validator.ValidateFields(new Account { ShortName = "Invalid_Name" }, x => x.ShortName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(validResult.IsError, Is.False);
                Assert.That(emptyResult.IsError, Is.True);
                Assert.That(emptyResult.Errors, Has.Count.EqualTo(1));
                Assert.That(whitespaceResult.IsError, Is.True);
                Assert.That(whitespaceResult.Errors, Has.Count.EqualTo(1));
                Assert.That(invalidResult.IsError, Is.True);
                Assert.That(invalidResult.Errors, Has.Count.EqualTo(1));
            }
        }
    }
}
