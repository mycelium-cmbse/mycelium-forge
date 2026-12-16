// ------------------------------------------------------------------------------------------------
// <copyright file="UpdateAccountEmailRequest.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Api.Requests
{
    /// <summary>
    /// Represents the request payload sent by the Keycloak SPI when an account's email address is updated.
    /// </summary>
    /// <param name="Email">The verified email address committed in Keycloak.</param>
    public sealed record UpdateAccountEmailRequest(string Email);
}
