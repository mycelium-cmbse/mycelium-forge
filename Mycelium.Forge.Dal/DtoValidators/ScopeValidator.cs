// ------------------------------------------------------------------------------------------------
// <copyright file="ScopeValidator.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.AutoGenDtoValidator
{
    using System.Text.RegularExpressions;

    using FluentValidation;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Common.Helpers;

    /// <summary>
    /// Partial class extending <see cref="ScopeValidator{T}" /> with custom validation rules.
    /// </summary>
    /// <typeparam name="T">The <see cref="IScope" /> type to validate.</typeparam>
    public abstract partial class ScopeValidator<T> where T : class, IScope
    {
        /// <summary>
        /// Regular expression used to validate the email address format.
        /// </summary>
        /// <returns>A compiled <see cref="Regex" /> instance.</returns>
        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.None, 1000)]
        public static partial Regex EmailFormatRegex();

        /// <summary>
        /// Adds custom validation rules for the <see cref="IScope" /> entity.
        /// </summary>
        /// <remarks>
        /// Overrides must call <c>base.AddCustomValidation()</c> before adding rules and must not depend on state
        /// initialized in a derived constructor body because this method is invoked from the base constructor.
        /// </remarks>
        protected override void AddCustomValidation()
        {
            base.AddCustomValidation();
            this.RuleFor(x => x.Email).Matches(EmailFormatRegex()).When(x => !string.IsNullOrWhiteSpace(x.Email)).WithMessage("Email must be a valid email address.");
            this.RuleFor(x => x.BillingEmail).Matches(EmailFormatRegex()).When(x => !string.IsNullOrEmpty(x.BillingEmail)).WithMessage("Billing email must be a valid email address.");
            this.RuleFor(x => x.Website).Must(UrlValidator.IsValidHttpUrl).When(x => !string.IsNullOrEmpty(x.Website)).WithMessage("Website must be a valid absolute http or https URL.");
        }
    }
}
