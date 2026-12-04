// ------------------------------------------------------------------------------------------------
// <copyright file="ServiceConditionConstants.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.AppHost
{
    using System.Diagnostics.CodeAnalysis;

    /// <summary>
    /// Provides Docker Compose dependency condition constants used across the Aspire AppHost.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public static class ServiceConditionConstants
    {
        /// <summary>
        /// The Docker Compose dependency condition requiring a referenced service to be healthy.
        /// </summary>
        public const string ServiceHealthy = "service_healthy";

        /// <summary>
        /// The Docker Compose dependency condition requiring a referenced one-shot service to complete successfully.
        /// </summary>
        public const string ServiceCompletedSuccessfully = "service_completed_successfully";
    }
}
