// ------------------------------------------------------------------------------------------------
// <copyright file="ScopeItemPermissionHelper.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.PermissionService
{
    using ErrorOr;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Dal.Services;

    using Npgsql;

    /// <summary>
    /// Helper providing common authorization evaluation logic for scope-owned child entities
    /// such as addresses and profile links.
    /// </summary>
    public static class ScopeItemPermissionHelper
    {
        /// <summary>
        /// Determines whether the user described by <paramref name="userContext" /> is allowed to manage (create, update, or delete)
        /// an entity owned by <paramref name="ownerScopeId" />.
        /// </summary>
        /// <param name="userContext">The contextual user information and assigned roles.</param>
        /// <param name="ownerScopeId">The unique identifier of the owning scope.</param>
        /// <param name="scopeService">The (injected) <see cref="IScopeService" /> domain service.</param>
        /// <param name="itemName">The friendly name of the managed entity type.</param>
        /// <param name="transaction">The database transaction.</param>
        /// <param name="personalManagePermission">The optional permission required for personal scope management.</param>
        /// <param name="platformManagePermission">The optional permission required for platform administrator management.</param>
        /// <returns>An awaitable <see cref="Task{ErrorOr}" /> indicating whether management is permitted.</returns>
        public static async Task<ErrorOr<Success>> IsAllowedToManageScopeItem(IUserContext userContext, Guid ownerScopeId, IScopeService scopeService, string itemName, NpgsqlTransaction transaction, PermissionKind? personalManagePermission = null, PermissionKind? platformManagePermission = null)
        {
            if (!userContext.IsAuthenticated || !userContext.AccountId.HasValue)
            {
                return Error.Unauthorized(description: $"Unauthenticated user cannot manage a {itemName}.");
            }

            if (personalManagePermission.HasValue && ownerScopeId == userContext.AccountId.Value && PermissionGuard.HasPermission(userContext, personalManagePermission.Value))
            {
                return Result.Success;
            }

            if (platformManagePermission.HasValue && PermissionGuard.HasPermission(userContext, platformManagePermission.Value))
            {
                return Result.Success;
            }

            var scopeResult = await scopeService.ReadAsync(userContext, transaction, CancellationToken.None, [ownerScopeId]);

            if (scopeResult.IsError || scopeResult.Value == null || scopeResult.Value.Count == 0)
            {
                return Error.Forbidden(description: "Access denied: user is not an administrator of the target organization.");
            }

            if (scopeResult.Value[0] is IOrganization organization && organization.Administrator.Contains(userContext.AccountId.Value))
            {
                return Result.Success;
            }

            return Error.Forbidden(description: "Access denied: user is not an administrator of the target organization.");
        }

        /// <summary>
        /// Determines whether the user described by <paramref name="userContext" /> is allowed to read
        /// an entity owned by <paramref name="ownerScopeId" /> by delegating read authorization to <paramref name="scopeService" />.
        /// </summary>
        /// <param name="userContext">The contextual user information and assigned roles.</param>
        /// <param name="ownerScopeId">The unique identifier of the owning scope.</param>
        /// <param name="scopeService">The (injected) <see cref="IScopeService" /> domain service.</param>
        /// <param name="itemName">The friendly name of the entity type being read.</param>
        /// <param name="transaction">The database transaction.</param>
        /// <returns>An awaitable <see cref="Task{ErrorOr}" /> indicating whether reading is permitted.</returns>
        public static async Task<ErrorOr<Success>> IsAllowedToReadScopeItem(IUserContext userContext, Guid ownerScopeId, IScopeService scopeService, string itemName, NpgsqlTransaction transaction)
        {
            var scopeResult = await scopeService.ReadAsync(userContext, transaction, CancellationToken.None, [ownerScopeId]);

            if (scopeResult is { IsError: false, Value.Count: > 0 })
            {
                return Result.Success;
            }

            return Error.Forbidden(description: $"Access denied: owning scope for {itemName} was not found or is not accessible.");
        }
    }
}
