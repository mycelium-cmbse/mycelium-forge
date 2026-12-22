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

    using uml4net.Extensions;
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
        /// Returns any additional namespaces required as <c>using</c> directives by the generated permission service.
        /// </summary>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="behavior">The behavior definition.</param>
        /// <returns>The collection of additional namespace names.</returns>
        public override IEnumerable<string> GetAdditionalUsings(EntityPermissionDefinition definition, EntityBehaviorDefinition behavior)
        {
            return ["Mycelium.Forge.Dal.Services"];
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
            stringBuilder.Append($"            return await ScopeItemPermissionHelper.IsAllowedToReadScopeItem(userContext, thing.{config.OwnerProperty}, this.{config.ScopeServiceField}, \"{@class.Name.ToLowerInvariant()}\", transaction);");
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

            var ownerChangeStatement = !string.IsNullOrWhiteSpace(config.PlatformManagePermission)
                ? $"PermissionGuard.GuardPermission(userContext, PermissionKind.{config.PlatformManagePermission})"
                : $"Error.Forbidden(description: \"Access denied: cannot reassign {entityLower} owner.\")";

            stringBuilder.Append($$"""
                                               var existingResult = await ScopeItemPermissionHelper.IsAllowedToManageScopeItem(userContext, existingThing.{{config.OwnerProperty}}, this.{{config.ScopeServiceField}}, "{{entityLower}}", transaction, {{personalArg}}, {{platformArg}});

                                               if (existingResult.IsError || existingThing.{{config.OwnerProperty}} == updatedThing.{{config.OwnerProperty}})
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
            var config = this.GetConfiguration(definition, behavior);
            var targetScopeClasses = ResolveTargetScopeClasses(@class, config.ScopeEntity);
            var resolvedScopes = targetScopeClasses.Select(sc => (ScopeClass: sc, Predicate: resolveEntityPredicate(sc.Name))).ToList();

            if (resolvedScopes.All(x => string.IsNullOrWhiteSpace(x.Predicate)))
            {
                return string.Empty;
            }

            var entityTable = @class.QuerySqlTableName();
            List<string> clauses = [];

            foreach (var (scopeClass, scopePredicate) in resolvedScopes)
            {
                var scopeTable = scopeClass.QuerySqlTableName();

                if (string.IsNullOrWhiteSpace(scopePredicate))
                {
                    clauses.Add($"EXISTS (SELECT 1 FROM forge.{scopeTable} AS {scopeTable} WHERE {scopeTable}.id = {entityTable}.{config.OwnerColumn})");
                }
                else
                {
                    var indentedPredicate = IndentPredicateLines(scopePredicate, 24);
                    clauses.Add($"EXISTS (SELECT 1 FROM forge.{scopeTable} AS {scopeTable} INNER JOIN forge.thing AS thing ON thing.id = {scopeTable}.id WHERE {scopeTable}.id = {entityTable}.{config.OwnerColumn} AND (\r\n{indentedPredicate}\r\n                    ))");
                }
            }

            return "                    " + string.Join("\r\n                    OR ", clauses);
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

        /// <summary>
        /// Resolves the target concrete scope entity classes for the configured scope entity name.
        /// </summary>
        /// <param name="class">The scope item UML <see cref="IClass" /> used to locate the root model package.</param>
        /// <param name="scopeEntityName">The configured scope entity name.</param>
        /// <returns>The list of concrete scope <see cref="IClass" /> definitions.</returns>
        private static IReadOnlyList<IClass> ResolveTargetScopeClasses(IClass @class, string scopeEntityName)
        {
            if (@class.QueryRootPackage() == null)
            {
                throw new InvalidOperationException($"Class '{@class.Name}' has no root package.");
            }

            var scopeClass = @class.QueryClassByName(scopeEntityName) ?? throw new InvalidOperationException($"Scope entity class '{scopeEntityName}' referenced by '{@class.Name}' was not found in the model.");

            if (!scopeClass.IsAbstract)
            {
                return [scopeClass];
            }

            var concreteSubclasses = scopeClass.QueryConcreteSubclasses();

            if (concreteSubclasses.Count == 0)
            {
                throw new InvalidOperationException($"Abstract scope entity class '{scopeEntityName}' referenced by '{@class.Name}' has no concrete subclasses.");
            }

            return concreteSubclasses;
        }

        /// <summary>
        /// Normalizes and re-indents a multi-line SQL predicate to the specified number of leading spaces while preserving
        /// relative indentation.
        /// </summary>
        /// <param name="predicate">The SQL predicate text to indent.</param>
        /// <param name="targetSpaces">The target number of leading spaces for the least-indented non-empty line.</param>
        /// <returns>The re-indented SQL predicate joined with CRLF line endings.</returns>
        private static string IndentPredicateLines(string predicate, int targetSpaces)
        {
            var lines = predicate.NormalizeLineEndings().Split("\r\n");

            var minIndent = lines
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => line.Length - line.TrimStart(' ').Length)
                .DefaultIfEmpty(0)
                .Min();

            var indent = new string(' ', targetSpaces);
            var reindented = lines.Select(line => string.IsNullOrWhiteSpace(line) ? string.Empty : indent + line[minIndent..]);

            return string.Join("\r\n", reindented);
        }
    }
}
