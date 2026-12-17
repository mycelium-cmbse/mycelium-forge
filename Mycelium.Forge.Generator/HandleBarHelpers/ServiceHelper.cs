// ------------------------------------------------------------------------------------------------
// <copyright file="ServiceHelper.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.HandleBarHelpers
{
    using HandlebarsDotNet;

    using Mycelium.Forge.Generator.Extensions;

    using uml4net.Classification;
    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;

    /// <summary>
    /// A Handlebars helper for domain service code generation.
    /// </summary>
    public static class ServiceHelper
    {
        /// <summary>
        /// Registers the <see cref="ServiceHelper" /> helpers.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> context with which the helpers need to be registered.</param>
        public static void RegisterServiceHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Class.QueryOwnerScopedUniquenessRules", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.QueryOwnerScopedUniquenessRules");

                return @class.QueryOwnerScopedUniquenessRules();
            });

            handlebars.RegisterHelper("Class.HasOwnerScopedUniquenessRules", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.HasOwnerScopedUniquenessRules");

                return @class.QueryOwnerScopedUniquenessRules().Count > 0;
            });

            handlebars.RegisterHelper("Class.NeedsServiceTransactionImports", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.NeedsServiceTransactionImports");

                return @class.QueryIndexableProperties().Any() || @class.QueryOwnerScopedUniquenessRules().Count > 0 || @class.QueryManagedAccountReferencesAssignedOnCreate().Count > 0 || @class.QueryManagedAccountReferencesAssignedOnUpdate().Count > 0;
            });

            handlebars.RegisterHelper("Class.QueryManagedAccountReferencesAssignedOnCreate", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.QueryManagedAccountReferencesAssignedOnCreate");

                return @class.QueryManagedAccountReferencesAssignedOnCreate();
            });

            handlebars.RegisterHelper("Class.HasManagedAccountReferencesAssignedOnCreate", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.HasManagedAccountReferencesAssignedOnCreate");

                return @class.QueryManagedAccountReferencesAssignedOnCreate().Count > 0;
            });

            handlebars.RegisterHelper("Class.QueryManagedAccountReferencesAssignedOnUpdate", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.QueryManagedAccountReferencesAssignedOnUpdate");

                return @class.QueryManagedAccountReferencesAssignedOnUpdate();
            });

            handlebars.RegisterHelper("Class.HasManagedAccountReferencesAssignedOnUpdate", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.HasManagedAccountReferencesAssignedOnUpdate");

                return @class.QueryManagedAccountReferencesAssignedOnUpdate().Count > 0;
            });

            handlebars.RegisterHelper("Service.WriteUnsetGuidCondition", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("Service.WriteUnsetGuidCondition");
                var propertyName = property.Name.CapitalizeFirstLetter();
                
                var condition = property.QueryIsNullable()
                    ? $"(!dto.{propertyName}.HasValue || dto.{propertyName} == Guid.Empty)"
                    : $"dto.{propertyName} == Guid.Empty";

                writer.WriteSafeString(condition);
            });
        }
    }
}
