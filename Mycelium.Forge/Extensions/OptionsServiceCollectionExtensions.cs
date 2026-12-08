// ------------------------------------------------------------------------------------------------
// <copyright file="OptionsServiceCollectionExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Common;

    /// <summary>
    /// Extension methods for registering strongly typed configuration option sections in <see cref="IServiceCollection" />.
    /// </summary>
    public static class OptionsServiceCollectionExtensions
    {
        /// <summary>
        /// Registers and binds <typeparamref name="TOptions" /> to the configuration section identified by
        /// <see cref="IOptionsSection.SectionName" />.
        /// </summary>
        /// <typeparam name="TOptions">The options type implementing <see cref="IOptionsSection" />.</typeparam>
        /// <param name="services">The service collection to configure.</param>
        /// <param name="configuration">The application configuration root.</param>
        /// <returns>The <see cref="OptionsBuilder{TOptions}" /> for further configuration.</returns>
        public static OptionsBuilder<TOptions> AddOptionsSection<TOptions>(this IServiceCollection services, IConfiguration configuration) where TOptions : class, IOptionsSection
        {
            return services.AddOptions<TOptions>().Bind(configuration.GetSection(TOptions.SectionName));
        }
    }
}
