// ------------------------------------------------------------------------------------------------
// <copyright file="TagDialogResult.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Models.DialogResults
{
    /// <summary>
    /// Represents the normalized result submitted from <see cref="Mycelium.Forge.Components.Pages.Administration.Dialogs.TagDialog" />.
    /// </summary>
    /// <param name="Name">The normalized tag name.</param>
    /// <param name="Curate">Whether a newly created tag should be marked as curated.</param>
    public sealed record TagDialogResult(string Name, bool Curate);
}
