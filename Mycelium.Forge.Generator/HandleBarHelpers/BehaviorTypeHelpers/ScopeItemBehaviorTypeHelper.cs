// ------------------------------------------------------------------------------------------------
// <copyright file="ScopeItemBehaviorTypeHelper.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.HandleBarHelpers.BehaviorTypeHelpers
{
    using System.Text;

    using Mycelium.Forge.Generator.Constants;
    using Mycelium.Forge.Generator.DataLoaders.PermissionModels;
    using Mycelium.Forge.Generator.Extensions;
    using Mycelium.Forge.Generator.Models;

    using uml4net.StructuredClassifiers;

    /// <summary>
    /// Generates permission verification hooks and dependency injection for scope-owned child entities
    /// such as addresses and profile links that delegate management to <c>ScopeItemPermissionHelper</c>.
    /// </summary>
    public class ScopeItemBehaviorTypeHelper : ScopedBehaviorTypeHelperBase<ScopeItemConfiguration>
    {
        /// <summary>
        /// Determines whether this behavior helper handles the specified operation.
        /// </summary>
        /// <param name="operation">The permission operation.</param>
        /// <returns><c>true</c> if the behavior handles the operation; otherwise <c>false</c>.</returns>
        public override bool HandlesOperation(Operations operation)
        {
            return true;
        }

        /// <summary>
        /// Determines whether the specified operation requires an asynchronous implementation hook.
        /// </summary>
        /// <param name="operation">The permission operation.</param>
        /// <returns><c>true</c> if the operation is asynchronous; otherwise <c>false</c>.</returns>
        public override bool IsAsyncMethod(Operations operation)
        {
            return true;
        }

        /// <summary>
        /// Writes the create permission verification implementation body.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to write code into.</param>
        /// <param name="class">The UML <see cref="IClass" /> being generated.</param>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="behavior">The behavior definition.</param>
        public override void WriteIsAllowedToCreate(StringBuilder stringBuilder, IClass @class, EntityPermissionDefinition definition, EntityBehaviorDefinition behavior)
        {
            var config = this.GetConfiguration(definition, behavior);
            var (personalArg, platformArg) = FormatManageArguments(config);
            PermissionHelper.WriteManagedAccountReferenceCreateChecks(stringBuilder, @class, true, true, "userContext.AccountId.Value", config.OwnerProperty);
            stringBuilder.Append($"            return await ScopeItemPermissionHelper.IsAllowedToManageScopeItem(userContext, toCreate.{config.OwnerProperty}, this.{config.ScopeServiceField}, \"{@class.Name.ToLowerInvariant()}\", transaction, {personalArg}, {platformArg});");
        }

        /// <summary>
        /// Writes the read permission verification implementation body.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to write code into.</param>
        /// <param name="class">The UML <see cref="IClass" /> being generated.</param>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="behavior">The behavior definition.</param>
        public override void WriteIsAllowedToRead(StringBuilder stringBuilder, IClass @class, EntityPermissionDefinition definition, EntityBehaviorDefinition behavior)
        {
            var config = this.GetConfiguration(definition, behavior);

            var bypassArg = config.ReadBypassPermissions.Length > 0
                ? $"[{string.Join(", ", config.ReadBypassPermissions.Select(p => $"PermissionKind.{p}"))}]"
                : "null";

            stringBuilder.Append($"            return await ScopeItemPermissionHelper.IsAllowedToReadScopeItem(userContext, thing.{config.OwnerProperty}, this.{config.ScopeServiceField}, transaction, {bypassArg});");
        }

        /// <summary>
        /// Writes the update permission verification implementation body.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to write code into.</param>
        /// <param name="class">The UML <see cref="IClass" /> being generated.</param>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="behavior">The behavior definition.</param>
        /// <param name="propertyDefinitions">The list of property-level permission definitions for this entity.</param>
        public override void WriteIsAllowedToUpdate(StringBuilder stringBuilder, IClass @class, EntityPermissionDefinition definition, EntityBehaviorDefinition behavior, List<PropertyPermissionDefinition> propertyDefinitions)
        {
            var config = this.GetConfiguration(definition, behavior);
            var (personalArg, platformArg) = FormatManageArguments(config);
            var entityLower = @class.Name.ToLowerInvariant();
            var ownerProperty = PermissionHelper.QueryMatchingProperty(@class, config.OwnerProperty);
            var isOwnerManagedOnCreateOnly = ownerProperty != null && ownerProperty.QueryIsManagedOnCreateOnly();

            var ownerChangeStatement = !isOwnerManagedOnCreateOnly && !string.IsNullOrWhiteSpace(config.PlatformManagePermission)
                ? $"PermissionGuard.GuardPermission(userContext, PermissionKind.{config.PlatformManagePermission})"
                : $"Error.Forbidden(description: \"Access denied: cannot reassign {entityLower} owner.\")";

            var immutableChecksBuilder = new StringBuilder();
            var hasImmutableChecks = PermissionHelper.WriteManagedImmutablePropertyChecks(immutableChecksBuilder, @class, true, config.OwnerProperty);

            if (!hasImmutableChecks)
            {
                stringBuilder.Append($$"""
                                                   var existingResult = await ScopeItemPermissionHelper.IsAllowedToManageScopeItem(userContext, existingThing.{{config.OwnerProperty}}, this.{{config.ScopeServiceField}}, "{{entityLower}}", transaction, {{personalArg}}, {{platformArg}});

                                                   if (existingResult.IsError || existingThing.{{config.OwnerProperty}} == updatedThing.{{config.OwnerProperty}})
                                                   {
                                                       return existingResult;
                                                   }

                                                   return {{ownerChangeStatement}};
                                       """);

                return;
            }

            stringBuilder.AppendLine($$"""
                                                   var existingResult = await ScopeItemPermissionHelper.IsAllowedToManageScopeItem(userContext, existingThing.{{config.OwnerProperty}}, this.{{config.ScopeServiceField}}, "{{entityLower}}", transaction, {{personalArg}}, {{platformArg}});

                                                   if (existingResult.IsError)
                                                   {
                                                       return existingResult;
                                                   }

                                       """);

            stringBuilder.Append(immutableChecksBuilder);

            stringBuilder.Append($$"""
                                               if (existingThing.{{config.OwnerProperty}} == updatedThing.{{config.OwnerProperty}})
                                               {
                                                   return existingResult;
                                               }

                                               return {{ownerChangeStatement}};
                                   """);
        }

        /// <summary>
        /// Writes the delete permission verification implementation body.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to write code into.</param>
        /// <param name="class">The UML <see cref="IClass" /> being generated.</param>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="behavior">The behavior definition.</param>
        public override void WriteIsAllowedToDelete(StringBuilder stringBuilder, IClass @class, EntityPermissionDefinition definition, EntityBehaviorDefinition behavior)
        {
            var config = this.GetConfiguration(definition, behavior);
            var (personalArg, platformArg) = FormatManageArguments(config);
            stringBuilder.Append($"            return await ScopeItemPermissionHelper.IsAllowedToManageScopeItem(userContext, thing.{config.OwnerProperty}, this.{config.ScopeServiceField}, \"{@class.Name.ToLowerInvariant()}\", transaction, {personalArg}, {platformArg});");
        }

        /// <summary>
        /// Builds the SQL read filter predicate for an entity configured with this behavior.
        /// </summary>
        /// <param name="class">The UML <see cref="IClass" /> being generated.</param>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="behavior">The behavior definition.</param>
        /// <param name="resolveEntityPredicate">A delegate to resolve the SQL read filter predicate of another entity by name.</param>
        /// <returns>The SQL predicate string, or empty string if unrestricted.</returns>
        public override string BuildReadFilterPredicate(IClass @class, EntityPermissionDefinition definition, EntityBehaviorDefinition behavior, Func<string, string> resolveEntityPredicate)
        {
            var entityName = behavior.EntityName;
            var config = this.GetConfiguration(definition, behavior);
            var bypassSql = string.Join(" OR ", config.ReadBypassPermissions.Select(p => $"@can{p} = true"));
            var memberCheck = ManyToManyPredicateBuilder.BuildCallerAccountExistsClause(config.ScopeEntity, "member", entityName, config.OwnerColumn);
            var administratorCheck = ManyToManyPredicateBuilder.BuildCallerAccountExistsClause(config.ScopeEntity, "administrator", entityName, config.OwnerColumn);

            return $"""
                                        {bypassSql}
                                        OR (@callerAccountId IS NOT NULL AND (
                                            {entityName.ToSnakeCase()}.{config.OwnerColumn} = @callerAccountId
                                            OR {memberCheck}
                                            OR {administratorCheck}
                                        ))
                    """;
        }

        /// <summary>
        /// Factory method to create a new <see cref="ScopeItemConfiguration" /> instance.
        /// </summary>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="behavior">The entity behavior definition.</param>
        /// <returns>A new <see cref="ScopeItemConfiguration" /> instance.</returns>
        protected override ScopeItemConfiguration CreateConfiguration(EntityPermissionDefinition definition, EntityBehaviorDefinition behavior)
        {
            return new ScopeItemConfiguration(definition, behavior);
        }

        /// <summary>
        /// Formats the permission arguments for calling IsAllowedToManageScopeItem
        /// </summary>
        /// <param name="config">The scope item configuration.</param>
        /// <returns>A tuple containing the personal and platform permission argument expressions.</returns>
        private static (string PersonalArg, string PlatformArg) FormatManageArguments(ScopeItemConfiguration config)
        {
            var personalArg = !string.IsNullOrWhiteSpace(config.PersonalManagePermission)
                ? $"PermissionKind.{config.PersonalManagePermission}"
                : "null";

            var platformArg = !string.IsNullOrWhiteSpace(config.PlatformManagePermission)
                ? $"PermissionKind.{config.PlatformManagePermission}"
                : "null";

            return (personalArg, platformArg);
        }
    }
}
