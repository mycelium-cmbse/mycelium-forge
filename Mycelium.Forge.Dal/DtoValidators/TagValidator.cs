// ------------------------------------------------------------------------------------------------
// <copyright file="TagValidator.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.AutoGenDtoValidator
{
    using FluentValidation;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Common.Helpers;

    /// <summary>
    /// Partial class extending <see cref="TagValidator" /> with custom validation rules.
    /// </summary>
    public partial class TagValidator
    {
        /// <summary>
        /// Adds custom validation rules for the <see cref="ITag" /> entity.
        /// </summary>
        /// <remarks>
        /// Overrides must call <c>base.AddCustomValidation()</c> before adding rules and must not depend on state
        /// initialized in a derived constructor body because this method is invoked from the base constructor.
        /// </remarks>
        protected override void AddCustomValidation()
        {
            base.AddCustomValidation();

            this.RuleFor(x => x.Name)
                .Must(TagNormalizer.IsValidNormalized)
                .When(x => !string.IsNullOrWhiteSpace(x.Name))
                .WithMessage($"Tag name must be at most {TagNormalizer.MaxLength} characters and contain only lowercase ASCII letters, digits, and single hyphens.");
        }
    }
}
