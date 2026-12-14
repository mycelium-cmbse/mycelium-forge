// ------------------------------------------------------------------------------------------------
// <copyright file="PackageValidator.cs" company="Starion Group S.A.">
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
    /// Partial class extending <see cref="PackageValidator" /> with custom validation rules.
    /// </summary>
    public partial class PackageValidator
    {
        /// <summary>
        /// Adds custom validation rules for the <see cref="IPackage" /> entity.
        /// </summary>
        /// <remarks>
        /// Overrides must call <c>base.AddCustomValidation()</c> before adding rules and must not depend on state
        /// initialized in a derived constructor body because this method is invoked from the base constructor.
        /// </remarks>
        protected override void AddCustomValidation()
        {
            base.AddCustomValidation();

            this.RuleFor(x => x.DocumentationUrl)
                .Must(UrlValidator.IsValidHttpUrl)
                .When(x => !string.IsNullOrEmpty(x.DocumentationUrl))
                .WithMessage("Documentation URL must be a valid absolute http or https URL.");

            this.RuleFor(x => x.HomepageUrl)
                .Must(UrlValidator.IsValidHttpUrl)
                .When(x => !string.IsNullOrEmpty(x.HomepageUrl))
                .WithMessage("Homepage URL must be a valid absolute http or https URL.");

            this.RuleFor(x => x.RepositoryUrl)
                .Must(UrlValidator.IsValidHttpUrl)
                .When(x => !string.IsNullOrEmpty(x.RepositoryUrl))
                .WithMessage("Repository URL must be a valid absolute http or https URL.");
        }
    }
}
