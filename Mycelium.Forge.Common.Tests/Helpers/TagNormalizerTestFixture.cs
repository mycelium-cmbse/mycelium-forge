// ------------------------------------------------------------------------------------------------
// <copyright file="TagNormalizerTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common.Tests.Helpers
{
    using Mycelium.Forge.Common.Helpers;

    [TestFixture]
    public class TagNormalizerTestFixture
    {
        [Test]
        public void VerifyNormalize()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TagNormalizer.Normalize(null), Is.EqualTo(string.Empty));
                Assert.That(TagNormalizer.Normalize(string.Empty), Is.EqualTo(string.Empty));
                Assert.That(TagNormalizer.Normalize("   \t\r\n "), Is.EqualTo(string.Empty));
                Assert.That(TagNormalizer.Normalize("SysML v2"), Is.EqualTo("sysml-v2"));
                Assert.That(TagNormalizer.Normalize("  MBSE__Core---Lib  "), Is.EqualTo("mbse-core-lib"));
                Assert.That(TagNormalizer.Normalize("---leading-and-trailing---"), Is.EqualTo("leading-and-trailing"));
                Assert.That(TagNormalizer.Normalize("___"), Is.EqualTo(string.Empty));
                Assert.That(TagNormalizer.Normalize("Thermal_Analysis 2026"), Is.EqualTo("thermal-analysis-2026"));
            }
        }

        [Test]
        public void VerifyTryNormalizeQuery()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TagNormalizer.TryNormalizeQuery(null, out var nullQuery), Is.True);
                Assert.That(nullQuery, Is.EqualTo(string.Empty));
                Assert.That(TagNormalizer.TryNormalizeQuery("   ", out var whitespaceQuery), Is.True);
                Assert.That(whitespaceQuery, Is.EqualTo(string.Empty));
                Assert.That(TagNormalizer.TryNormalizeQuery("  SysML v2 ", out var rawQuery), Is.True);
                Assert.That(rawQuery, Is.EqualTo("sysml-v2"));
                Assert.That(TagNormalizer.TryNormalizeQuery("---", out var separatorQuery), Is.False);
                Assert.That(separatorQuery, Is.EqualTo(string.Empty));
            }
        }

        [Test]
        public void VerifyIsValidNormalized()
        {
            var maxLengthTag = new string('a', TagNormalizer.MaxLength);
            var tooLongTag = new string('a', TagNormalizer.MaxLength + 1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TagNormalizer.IsValidNormalized("a"), Is.True);
                Assert.That(TagNormalizer.IsValidNormalized("sysml-v2"), Is.True);
                Assert.That(TagNormalizer.IsValidNormalized("ecss-e-st-10c"), Is.True);
                Assert.That(TagNormalizer.IsValidNormalized(maxLengthTag), Is.True);
                Assert.That(TagNormalizer.IsValidNormalized(tooLongTag), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized(null), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized(string.Empty), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized("SysML"), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized("sysml--v2"), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized("-sysml"), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized("sysml-"), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized("sysml_v2"), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized("sysml.v2"), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized("sysml v2"), Is.False);
                Assert.That(TagNormalizer.IsValidNormalized("café"), Is.False);
            }
        }

        [Test]
        public void VerifyNormalizeAndDeduplicate()
        {
            var tooLongTag = new string('z', TagNormalizer.MaxLength + 1);
            string[] inputs = ["  SysML v2 ", "mbse", "sysml_v2", "MBSE", "", "   ", "!!!", tooLongTag, "thermal---analysis", "thermal analysis"];

            var result = TagNormalizer.NormalizeAndDeduplicate(inputs);
            var nullResult = TagNormalizer.NormalizeAndDeduplicate(null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo((string[])["sysml-v2", "mbse", "thermal-analysis"]));
                Assert.That(nullResult, Is.Empty);
            }
        }
    }
}
