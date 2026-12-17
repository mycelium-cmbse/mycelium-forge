// ------------------------------------------------------------------------------------------------
// <copyright file="PermissionHelper.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.HandleBarHelpers
{
    using System.Text;

    using HandlebarsDotNet;

    using Mycelium.Forge.Generator.Constants;
    using Mycelium.Forge.Generator.DataLoaders.PermissionModels;
    using Mycelium.Forge.Generator.Extensions;
    using Mycelium.Forge.Generator.HandleBarHelpers.BehaviorTypeHelpers;

    using uml4net.Classification;
    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;

    /// <summary>
    /// Handlebars helpers for generating entity-specific permission logic in permission service classes.
    /// </summary>
    public static class PermissionHelper
    {
        /// <summary>
        /// Registry of behavior type helpers keyed by behavior type name.
        /// </summary>
        private static readonly Dictionary<string, IBehaviorTypeHelper> BehaviorTypeHelpers = new()
        {
            { BehaviorTypes.ScopeItem, new ScopeItemBehaviorTypeHelper() },
            { BehaviorTypes.ParentDelegation, new ParentDelegationBehaviorTypeHelper() },
            { BehaviorTypes.OrganizationScope, new OrganizationScopeBehaviorTypeHelper() },
            { BehaviorTypes.InvitationWorkflow, new InvitationWorkflowBehaviorTypeHelper() }
        };

        /// <summary>
        /// Cache of entity permission definitions loaded from CSV.
        /// </summary>
        private static Dictionary<string, EntityPermissionDefinition> entityPermissions = [];

        /// <summary>
        /// Cache of property-level permission definitions loaded from CSV, grouped by entity name.
        /// </summary>
        private static Dictionary<string, List<PropertyPermissionDefinition>> propertyPermissions = [];

        /// <summary>
        /// Cache of entity behavior definitions loaded from CSV.
        /// </summary>
        private static Dictionary<string, EntityBehaviorDefinition> entityBehaviors = [];

        /// <summary>
        /// Sets all configuration dictionaries: entity permissions, property permissions, and entity behaviors.
        /// </summary>
        /// <param name="entityDefinitions">The dictionary of entity permission definitions.</param>
        /// <param name="propertyDefinitions">The dictionary of property permission definitions grouped by entity name.</param>
        /// <param name="behaviorDefinitions">The dictionary of entity behavior definitions.</param>
        public static void SetConfigurations(
            Dictionary<string, EntityPermissionDefinition> entityDefinitions,
            Dictionary<string, List<PropertyPermissionDefinition>> propertyDefinitions,
            Dictionary<string, EntityBehaviorDefinition> behaviorDefinitions)
        {
            entityPermissions = entityDefinitions ?? [];
            propertyPermissions = propertyDefinitions ?? [];
            entityBehaviors = behaviorDefinitions ?? [];
        }

        /// <summary>
        /// Registers the permission helpers with the given <see cref="IHandlebars" /> instance.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> instance to register with.</param>
        public static void RegisterPermissionHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            RegisterAsyncModifier(handlebars, "Permission.WriteAsyncModifierCreate", Operations.Create);
            RegisterAsyncModifier(handlebars, "Permission.WriteAsyncModifierRead", Operations.Read);
            RegisterAsyncModifier(handlebars, "Permission.WriteAsyncModifierUpdate", Operations.Update);
            RegisterAsyncModifier(handlebars, "Permission.WriteAsyncModifierDelete", Operations.Delete);

            RegisterFieldsAndConstructors(handlebars);
            RegisterIsAllowedToCreate(handlebars);
            RegisterIsAllowedToRead(handlebars);
            RegisterIsAllowedToUpdate(handlebars);
            RegisterIsAllowedToDelete(handlebars);
        }

        /// <summary>
        /// Writes create guard checks for managed <c>Account</c> reference properties assigned on creation.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to append to.</param>
        /// <param name="class">The <see cref="IClass" /> being generated.</param>
        /// <param name="isAsync">A value indicating whether the enclosing method is asynchronous.</param>
        /// <param name="emitUnauthenticatedCheck">Whether to emit an unauthenticated user guard before the property checks.</param>
        /// <param name="accountIdExpression">The C# expression yielding the current user's account identifier.</param>
        /// <param name="excludedPropertyNames">Optional property names already guarded by the caller.</param>
        /// <returns><c>true</c> if any checks were emitted; otherwise <c>false</c>.</returns>
        public static bool WriteManagedAccountReferenceCreateChecks(StringBuilder stringBuilder, IClass @class, bool isAsync, bool emitUnauthenticatedCheck, string accountIdExpression, params string[] excludedPropertyNames)
        {
            var managedAccountProperties = @class.QueryManagedAccountReferencesAssignedOnCreate()
                .Where(property => excludedPropertyNames == null || !excludedPropertyNames.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
                .ToList();

            if (managedAccountProperties.Count == 0)
            {
                return false;
            }

            var entityLower = @class.Name.ToLowerInvariant();

            if (emitUnauthenticatedCheck)
            {
                stringBuilder.AppendLine($$"""
                                                       if (!userContext.IsAuthenticated || !userContext.AccountId.HasValue)
                                                       {
                                                           {{PermissionStatementHelper.GetUnauthorizedReturn($"\"Unauthenticated user cannot create a {entityLower}.\"", isAsync)}}
                                                       }

                                           """);
            }

            foreach (var property in managedAccountProperties)
            {
                var propertyName = property.Name.CapitalizeFirstLetter();
                var failReturn = PermissionStatementHelper.GetFailReturn($"\"Access denied: cannot set managed account property '{propertyName}' on {entityLower} to another account.\"", isAsync);

                stringBuilder.AppendLine($$"""
                                                       if (toCreate.{{propertyName}} != {{accountIdExpression}})
                                                       {
                                                           {{failReturn}}
                                                       }

                                           """);
            }

            return true;
        }

        /// <summary>
        /// Writes immutability guard checks for managed data-type and reference properties that must not change during an update.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to append to.</param>
        /// <param name="class">The <see cref="IClass" /> being generated.</param>
        /// <param name="isAsync">A value indicating whether the enclosing method is asynchronous.</param>
        /// <param name="excludedPropertyNames">Optional property names already guarded by the caller.</param>
        /// <returns><c>true</c> if any checks were emitted; otherwise <c>false</c>.</returns>
        public static bool WriteManagedImmutablePropertyChecks(StringBuilder stringBuilder, IClass @class, bool isAsync, params string[] excludedPropertyNames)
        {
            var immutableProperties = @class.QueryManagedImmutableValuesOnUpdate()
                .Concat(@class.QueryManagedImmutableReferencesOnUpdate())
                .Where(property => excludedPropertyNames == null || !excludedPropertyNames.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
                .DistinctBy(property => property.Name, StringComparer.Ordinal)
                .OrderBy(property => property.Name, StringComparer.Ordinal)
                .ToList();

            if (immutableProperties.Count == 0)
            {
                return false;
            }

            var entityLower = @class.Name.ToLowerInvariant();

            foreach (var property in immutableProperties)
            {
                var propertyName = property.Name.CapitalizeFirstLetter();
                string condition;

                if (property.QueryIsEnumerable())
                {
                    condition = property.QueryIsDataType()
                        ? $"!(existingThing.{propertyName} ?? []).SequenceEqual(updatedThing.{propertyName} ?? [])"
                        : $"!(existingThing.{propertyName} ?? []).Order().SequenceEqual((updatedThing.{propertyName} ?? []).Order())";
                }
                else
                {
                    condition = $"existingThing.{propertyName} != updatedThing.{propertyName}";
                }

                var failReturn = PermissionStatementHelper.GetFailReturn($"\"Access denied: cannot modify immutable managed property '{propertyName}' on {entityLower}.\"", isAsync);

                stringBuilder.AppendLine($$"""
                                                       if ({{condition}})
                                                       {
                                                           {{failReturn}}
                                                       }

                                           """);
            }

            return true;
        }

        /// <summary>
        /// Finds the non-redefined DTO class property matching the specified property name.
        /// </summary>
        /// <param name="class">The <see cref="IClass" /> to inspect.</param>
        /// <param name="propertyName">The property name to resolve.</param>
        /// <returns>The matching <see cref="IProperty" />, or <see langword="null" /> if not found.</returns>
        public static IProperty QueryMatchingProperty(IClass @class, string propertyName)
        {
            return @class.QueryDtoClassProperties().FirstOrDefault(property => !property.TryQueryRedefinedByProperty(@class, out _) && property.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Writes property change guard checks for updated properties requiring specific permissions.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to append to.</param>
        /// <param name="class">The <see cref="IClass" /> being generated.</param>
        /// <param name="propertyDefs">The list of property permission definitions.</param>
        /// <param name="isAsync">A value indicating whether the enclosing method is asynchronous.</param>
        public static void WritePropertyChangePermissionChecks(StringBuilder stringBuilder, IClass @class, List<PropertyPermissionDefinition> propertyDefs, bool isAsync)
        {
            var allProperties = @class.QueryDtoClassProperties().ToList();

            foreach (var propDef in propertyDefs)
            {
                var matchingProp = allProperties.FirstOrDefault(p => !p.TryQueryRedefinedByProperty(@class, out _) && p.Name.Equals(propDef.Property, StringComparison.OrdinalIgnoreCase));
                var isEnum = matchingProp != null && matchingProp.QueryIsEnumerable();

                if (isEnum)
                {
                    stringBuilder.AppendLine($"            if (!existingThing.{propDef.Property}.SequenceEqual(updatedThing.{propDef.Property}))");
                }
                else
                {
                    stringBuilder.AppendLine($"            if (existingThing.{propDef.Property} != updatedThing.{propDef.Property})");
                }

                stringBuilder.AppendLine("            {");
                var propGuardExpr = EmitPermissionGuard(propDef.RequiredPermission);
                stringBuilder.AppendLine($"                var guard = {propGuardExpr};");
                stringBuilder.AppendLine();
                stringBuilder.AppendLine("                if (guard.IsError)");
                stringBuilder.AppendLine("                {");
                stringBuilder.AppendLine($"                    {PermissionStatementHelper.GetReturnStatement("guard", isAsync)}");
                stringBuilder.AppendLine("                }");
                stringBuilder.AppendLine("            }");
                stringBuilder.AppendLine();
            }
        }

        /// <summary>
        /// Emits a check verifying whether the user's account matches the specified property on the entity.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to append to.</param>
        /// <param name="class">The <see cref="IClass" /> being generated.</param>
        /// <param name="propertyName">The property name to inspect on the entity.</param>
        /// <param name="targetEntityName">The parameter name of the target entity instance.</param>
        /// <param name="isAsync">Whether the enclosing method is asynchronous.</param>
        /// <param name="checkAccountIdHasValue">
        /// Whether to emit a <c>userContext.AccountId.HasValue</c> guard instead of
        /// referencing a pre-resolved <c>accountId</c> local.
        /// </param>
        public static void WritePropertyOwnershipCheck(StringBuilder stringBuilder, IClass @class, string propertyName, string targetEntityName, bool isAsync = false, bool checkAccountIdHasValue = true)
        {
            if (string.IsNullOrWhiteSpace(propertyName))
            {
                return;
            }

            var allProperties = @class.QueryDtoClassProperties();
            var property = allProperties.FirstOrDefault(p => !p.TryQueryRedefinedByProperty(@class, out _) && p.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase));

            var isEnumerable = property != null && property.QueryIsEnumerable();

            var okReturn = PermissionStatementHelper.GetOkReturn(isAsync);
            var accountIdExpr = checkAccountIdHasValue ? "userContext.AccountId.Value" : "accountId";
            var guardPrefix = checkAccountIdHasValue ? "userContext.AccountId.HasValue && " : string.Empty;

            var condition = isEnumerable
                ? $"{guardPrefix}{targetEntityName}.{propertyName}.Contains({accountIdExpr})"
                : $"{guardPrefix}{targetEntityName}.{propertyName} == {accountIdExpr}";

            stringBuilder.AppendLine($$"""
                                                   if ({{condition}})
                                                   {
                                                       {{okReturn}}
                                                   }

                                       """);
        }

        /// <summary>
        /// Appends a permission guard statement or Result.Success to the string builder.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to append to.</param>
        /// <param name="permission">The required permission expression.</param>
        /// <param name="isAsync">A value indicating whether the enclosing method is asynchronous.</param>
        public static void AppendPermissionGuardOrOk(StringBuilder stringBuilder, string permission, bool isAsync)
        {
            if (!string.IsNullOrWhiteSpace(permission))
            {
                var guardExpr = EmitPermissionGuard(permission);
                stringBuilder.Append($"            {PermissionStatementHelper.GetReturnStatement(guardExpr, isAsync)}");
            }
            else
            {
                stringBuilder.Append($"            {PermissionStatementHelper.GetOkReturn(isAsync)}");
            }
        }

        /// <summary>
        /// Determines whether the specified class and operation require an asynchronous implementation hook.
        /// </summary>
        /// <param name="class">The <see cref="IClass" /> being generated.</param>
        /// <param name="operation">The permission operation.</param>
        /// <returns>True if the operation requires async; otherwise false.</returns>
        private static bool IsAsyncMethod(IClass @class, Operations operation)
        {
            if (entityBehaviors.TryGetValue(@class.Name, out var behavior) &&
                behavior != null &&
                BehaviorTypeHelpers.TryGetValue(behavior.BehaviorType, out var helper) &&
                helper.HandlesOperation(operation))
            {
                return helper.IsAsyncMethod(operation);
            }

            return false;
        }

        /// <summary>
        /// Registers the Permission.WriteFieldsAndConstructors helper.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> instance to register with.</param>
        private static void RegisterFieldsAndConstructors(IHandlebars handlebars)
        {
            handlebars.RegisterHelper("Permission.WriteFieldsAndConstructors", (writer, _, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Permission.WriteFieldsAndConstructors");

                entityPermissions.TryGetValue(@class.Name, out var definition);
                entityBehaviors.TryGetValue(@class.Name, out var behavior);
                var stringBuilder = new StringBuilder();

                if (behavior != null && BehaviorTypeHelpers.TryGetValue(behavior.BehaviorType, out var helper))
                {
                    helper.WriteFieldsAndConstructors(stringBuilder, @class, definition, behavior);
                }
                else
                {
                    stringBuilder.AppendLine($$"""
                                                       /// <summary>
                                                       /// Initializes a new instance of the <see cref="{{@class.Name}}PermissionService"/> class.
                                                       /// </summary>
                                                       public {{@class.Name}}PermissionService()
                                                       {
                                                       }
                                               """);
                }

                writer.WriteSafeString(stringBuilder.ToString());
            });
        }

        /// <summary>
        /// Registers the Permission.WriteIsAllowedToCreate helper.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> instance to register with.</param>
        private static void RegisterIsAllowedToCreate(IHandlebars handlebars)
        {
            RegisterOperationHelper(handlebars, "Permission.WriteIsAllowedToCreate", Operations.Create, (stringBuilder, @class, definition, behavior, helper, _) => { helper.WriteIsAllowedToCreate(stringBuilder, @class, definition, behavior); }, WriteDefaultAllowedToCreate);
        }

        /// <summary>
        /// Writes the default create permission check when no custom behavior is configured.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to append to.</param>
        /// <param name="class">The <see cref="IClass" /> being generated.</param>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="isAsync">A value indicating whether the enclosing method is asynchronous.</param>
        private static void WriteDefaultAllowedToCreate(StringBuilder stringBuilder, IClass @class, EntityPermissionDefinition definition, bool isAsync)
        {
            if (definition == null)
            {
                WriteManagedAccountReferenceCreateChecks(stringBuilder, @class, isAsync, true, "userContext.AccountId.Value");
                stringBuilder.Append($"            {PermissionStatementHelper.GetOkReturn(isAsync)}");
                return;
            }

            if (HasMutableScalarOwnerProperty(@class, definition) && !string.IsNullOrWhiteSpace(definition.CreatePermission))
            {
                var entityLower = @class.Name.ToLowerInvariant();
                var createGuardExpr = EmitPermissionGuard(definition.CreatePermission);
                var overridePermission = !string.IsNullOrWhiteSpace(definition.UpdatePermission) ? definition.UpdatePermission : definition.DeletePermission;
                var overrideStatement = !string.IsNullOrWhiteSpace(overridePermission) ? PermissionStatementHelper.GetReturnStatement(EmitPermissionGuard(overridePermission), isAsync) : PermissionStatementHelper.GetFailReturn($"\"Access denied: cannot create {entityLower} for another owner.\"", isAsync);

                var managedChecksBuilder = new StringBuilder();
                var hasManagedChecks = WriteManagedAccountReferenceCreateChecks(managedChecksBuilder, @class, isAsync, false, "userContext.AccountId.Value", definition.OwnerProperty);

                stringBuilder.Append($$"""
                                                   if (!userContext.IsAuthenticated || !userContext.AccountId.HasValue)
                                                   {
                                                       {{PermissionStatementHelper.GetUnauthorizedReturn($"\"Unauthenticated user cannot create a {entityLower}.\"", isAsync)}}
                                                   }

                                                   var guard = {{createGuardExpr}};

                                                   if (guard.IsError)
                                                   {
                                                       {{PermissionStatementHelper.GetReturnStatement("guard", isAsync)}}
                                                   }
                                       """);

                if (hasManagedChecks)
                {
                    stringBuilder.Append(ModelConstants.DoubleNewLine);
                    stringBuilder.Append(managedChecksBuilder.ToString().TrimEnd('\r', '\n'));
                }

                stringBuilder.Append(ModelConstants.DoubleNewLine);

                stringBuilder.Append($$"""
                                                   if (toCreate.{{definition.OwnerProperty}} != userContext.AccountId.Value)
                                                   {
                                                       {{overrideStatement}}
                                                   }

                                                   {{PermissionStatementHelper.GetOkReturn(isAsync)}}
                                       """);

                return;
            }

            WriteManagedAccountReferenceCreateChecks(stringBuilder, @class, isAsync, true, "userContext.AccountId.Value");
            AppendPermissionGuardOrOk(stringBuilder, definition.CreatePermission, isAsync);
        }

        /// <summary>
        /// Registers the Permission.WriteIsAllowedToRead helper.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> instance to register with.</param>
        private static void RegisterIsAllowedToRead(IHandlebars handlebars)
        {
            RegisterOperationHelper(handlebars, "Permission.WriteIsAllowedToRead", Operations.Read,
                (stringBuilder, @class, definition, behavior, helper, _) => { helper.WriteIsAllowedToRead(stringBuilder, @class, definition, behavior); },
                WriteDefaultAllowedToRead);
        }

        /// <summary>
        /// Writes the default read permission check when no custom behavior is configured.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to append to.</param>
        /// <param name="class">The <see cref="IClass" /> being generated.</param>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="isAsync">A value indicating whether the enclosing method is asynchronous.</param>
        private static void WriteDefaultAllowedToRead(StringBuilder stringBuilder, IClass @class, EntityPermissionDefinition definition, bool isAsync)
        {
            if (definition == null || (string.IsNullOrWhiteSpace(definition.ReadPermission) && string.IsNullOrWhiteSpace(definition.VisibilityProperty)))
            {
                stringBuilder.Append($"            {PermissionStatementHelper.GetOkReturn(isAsync)}");
                return;
            }

            if (!string.IsNullOrWhiteSpace(definition.VisibilityProperty))
            {
                var okReturn = PermissionStatementHelper.GetOkReturn(isAsync);

                stringBuilder.AppendLine($$"""
                                                       if (thing.{{definition.VisibilityProperty}} == VisibilityKind.PUBLIC)
                                                       {
                                                           {{okReturn}}
                                                       }

                                           """);
            }

            WritePropertyOwnershipCheck(stringBuilder, @class, definition.OwnerProperty, "thing", isAsync);

            if (!string.IsNullOrWhiteSpace(definition.MaintainerProperty))
            {
                var okReturn = PermissionStatementHelper.GetOkReturn(isAsync);

                stringBuilder.AppendLine($$"""
                                                       if (userContext.AccountId.HasValue && thing.{{definition.MaintainerProperty}}.Contains(userContext.AccountId.Value))
                                                       {
                                                           {{okReturn}}
                                                       }

                                           """);
            }

            AppendPermissionGuardOrOk(stringBuilder, definition.ReadPermission, isAsync);
        }

        /// <summary>
        /// Registers the Permission.WriteIsAllowedToUpdate helper.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> instance to register with.</param>
        private static void RegisterIsAllowedToUpdate(IHandlebars handlebars)
        {
            RegisterOperationHelper(handlebars, "Permission.WriteIsAllowedToUpdate", Operations.Update,
                (stringBuilder, @class, definition, behavior, helper, _) =>
                {
                    propertyPermissions.TryGetValue(@class.Name, out var propertyDefs);
                    helper.WriteIsAllowedToUpdate(stringBuilder, @class, definition, behavior, propertyDefs);
                },
                WriteDefaultAllowedToUpdate);
        }

        /// <summary>
        /// Writes the default update permission check when no custom behavior is configured.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to append to.</param>
        /// <param name="class">The <see cref="IClass" /> being generated.</param>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="isAsync">A value indicating whether the enclosing method is asynchronous.</param>
        private static void WriteDefaultAllowedToUpdate(StringBuilder stringBuilder, IClass @class, EntityPermissionDefinition definition, bool isAsync)
        {
            propertyPermissions.TryGetValue(@class.Name, out var propertyDefs);

            var handlesOwnerSeparately = definition != null && HasMutableScalarOwnerProperty(@class, definition) && (propertyDefs == null || !propertyDefs.Any(p => p.Property.Equals(definition.OwnerProperty, StringComparison.OrdinalIgnoreCase)));
            var immutableChecksBuilder = new StringBuilder();
            var hasImmutableChecks = WriteManagedImmutablePropertyChecks(immutableChecksBuilder, @class, isAsync, handlesOwnerSeparately ? [definition.OwnerProperty] : []);

            if (definition != null && (hasImmutableChecks || handlesOwnerSeparately))
            {
                var entityLower = @class.Name.ToLowerInvariant();

                stringBuilder.AppendLine($$"""
                                                       if (!userContext.IsAuthenticated || !userContext.AccountId.HasValue)
                                                       {
                                                           {{PermissionStatementHelper.GetUnauthorizedReturn($"\"Unauthenticated user cannot update {entityLower}.\"", isAsync)}}
                                                       }

                                           """);
            }

            if (hasImmutableChecks)
            {
                stringBuilder.Append(immutableChecksBuilder);
            }

            if (definition == null)
            {
                stringBuilder.Append($"            {PermissionStatementHelper.GetOkReturn(isAsync)}");
                return;
            }

            if (handlesOwnerSeparately)
            {
                var entityLower = @class.Name.ToLowerInvariant();
                var ownerProperty = QueryMatchingProperty(@class, definition.OwnerProperty);
                var isManagedOnCreateOnly = ownerProperty != null && ownerProperty.QueryIsManagedOnCreateOnly();
                var overridePermission = !string.IsNullOrWhiteSpace(definition.UpdatePermission) ? definition.UpdatePermission : definition.DeletePermission;
                var overrideStatement = !isManagedOnCreateOnly && !string.IsNullOrWhiteSpace(overridePermission) ? PermissionStatementHelper.GetReturnStatement(EmitPermissionGuard(overridePermission), isAsync) : PermissionStatementHelper.GetFailReturn($"\"Access denied: cannot reassign {entityLower} owner.\"", isAsync);

                stringBuilder.AppendLine($$"""
                                                       if (existingThing.{{definition.OwnerProperty}} != updatedThing.{{definition.OwnerProperty}})
                                                       {
                                                           {{overrideStatement}}
                                                       }

                                           """);
            }

            WritePropertyOwnershipCheck(stringBuilder, @class, definition.OwnerProperty, "existingThing", isAsync);

            if (propertyDefs != null)
            {
                WritePropertyChangePermissionChecks(stringBuilder, @class, propertyDefs, isAsync);
            }

            AppendPermissionGuardOrOk(stringBuilder, definition.UpdatePermission, isAsync);
        }

        /// <summary>
        /// Determines whether the entity defines a mutable scalar owner property (excluding <c>Id</c> and collection properties).
        /// </summary>
        /// <param name="class">The <see cref="IClass" /> being inspected.</param>
        /// <param name="definition">The entity permission definition.</param>
        /// <returns><c>true</c> if the entity has a mutable scalar owner property; otherwise <c>false</c>.</returns>
        private static bool HasMutableScalarOwnerProperty(IClass @class, EntityPermissionDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.OwnerProperty) || definition.OwnerProperty.Equals(PropertyNames.Id, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var property = QueryMatchingProperty(@class, definition.OwnerProperty);
            return property == null || !property.QueryIsEnumerable();
        }

        /// <summary>
        /// Registers the Permission.WriteIsAllowedToDelete helper.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> instance to register with.</param>
        private static void RegisterIsAllowedToDelete(IHandlebars handlebars)
        {
            RegisterOperationHelper(handlebars, "Permission.WriteIsAllowedToDelete", Operations.Delete,
                (stringBuilder, @class, definition, behavior, helper, _) => { helper.WriteIsAllowedToDelete(stringBuilder, @class, definition, behavior); },
                (stringBuilder, @class, definition, isAsync) =>
                {
                    if (definition == null)
                    {
                        stringBuilder.Append($"            {PermissionStatementHelper.GetOkReturn(isAsync)}");
                        return;
                    }

                    WritePropertyOwnershipCheck(stringBuilder, @class, definition.OwnerProperty, "thing", isAsync);
                    AppendPermissionGuardOrOk(stringBuilder, definition.DeletePermission, isAsync);
                });
        }

        /// <summary>
        /// Emits a C# permission guard expression, handling single permissions, OR expressions ('|'), and AND expressions ('&amp;
        /// ').
        /// Mixed expressions containing both '|' and '&amp;' are not supported and will throw.
        /// </summary>
        /// <param name="permissionExpression">The permission expression.</param>
        /// <param name="userContextName">The parameter name for the user context.</param>
        /// <returns>A string representation of the permission guard expression.</returns>
        private static string EmitPermissionGuard(string permissionExpression, string userContextName = "userContext")
        {
            if (string.IsNullOrWhiteSpace(permissionExpression))
            {
                return "Result.Success";
            }

            var hasOr = permissionExpression.Contains('|');
            var hasAnd = permissionExpression.Contains('&');

            if (hasOr && hasAnd)
            {
                throw new InvalidOperationException($"Permission expression '{permissionExpression}' mixes '|' and '&' operators, which is not supported. Use one operator type per expression.");
            }

            if (hasOr)
            {
                var parts = permissionExpression.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var enumList = string.Join(", ", parts.Select(p => $"PermissionKind.{p}"));
                return $"PermissionGuard.GuardAnyPermission({userContextName}, {enumList})";
            }

            if (hasAnd)
            {
                var parts = permissionExpression.Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var enumList = string.Join(", ", parts.Select(p => $"PermissionKind.{p}"));
                return $"PermissionGuard.GuardAllPermissions({userContextName}, {enumList})";
            }

            return $"PermissionGuard.GuardPermission({userContextName}, PermissionKind.{permissionExpression.Trim()})";
        }

        /// <summary>
        /// Registers a Handlebars helper for a CRUD permission operation, handling the common setup boilerplate
        /// of resolving the entity class, permission definition, behavior, and async flag.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> instance to register with.</param>
        /// <param name="helperName">The name of the Handlebars helper to register.</param>
        /// <param name="operation">The CRUD operation this helper targets.</param>
        /// <param name="behaviorAction">
        /// The action to execute when a matching behavior helper is found. Receives the string builder, class,
        /// definition, behavior, resolved helper, and async flag.
        /// </param>
        /// <param name="fallbackAction">
        /// The action to execute when no behavior helper matches. Receives the string builder, class,
        /// definition (may be null), and async flag.
        /// </param>
        private static void RegisterOperationHelper(IHandlebars handlebars, string helperName, Operations operation, Action<StringBuilder, IClass, EntityPermissionDefinition, EntityBehaviorDefinition, IBehaviorTypeHelper, bool> behaviorAction, Action<StringBuilder, IClass, EntityPermissionDefinition, bool> fallbackAction)
        {
            handlebars.RegisterHelper(helperName, (writer, _, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>(helperName);

                entityPermissions.TryGetValue(@class.Name, out var definition);
                entityBehaviors.TryGetValue(@class.Name, out var behavior);
                var isAsync = IsAsyncMethod(@class, operation);
                var stringBuilder = new StringBuilder();

                if (behavior != null &&
                    BehaviorTypeHelpers.TryGetValue(behavior.BehaviorType, out var helper) &&
                    helper.HandlesOperation(operation))
                {
                    behaviorAction.Invoke(stringBuilder, @class, definition, behavior, helper, isAsync);
                }
                else
                {
                    fallbackAction.Invoke(stringBuilder, @class, definition, isAsync);
                }

                writer.WriteSafeString(stringBuilder.ToString());
            });
        }

        /// <summary>
        /// Registers a Handlebars helper for the async modifier on a CRUD operation.
        /// </summary>
        /// <param name="handlebars">The Handlebars instance.</param>
        /// <param name="helperName">The name of the helper.</param>
        /// <param name="operation">The permission operation.</param>
        private static void RegisterAsyncModifier(IHandlebars handlebars, string helperName, Operations operation)
        {
            handlebars.RegisterHelper(helperName, (writer, _, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>(helperName);

                if (IsAsyncMethod(@class, operation))
                {
                    writer.WriteSafeString("async ");
                }
            });
        }
    }
}
