// ------------------------------------------------------------------------------------------------
// <copyright file="DtoComparerHelper.cs" company="Starion Group S.A.">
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
    using Mycelium.Forge.Generator.Extensions;

    using uml4net.Classification;
    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;

    /// <summary>
    /// A Handlebars helper for generating property comparison statements for DTO comparers.
    /// </summary>
    public static class DtoComparerHelper
    {
        /// <summary>
        /// Registers the <see cref="DtoComparerHelper" /> with the given <see cref="IHandlebars" /> instance.
        /// </summary>
        /// <param name="handlebars">
        /// The <see cref="IHandlebars" /> context with which the helper needs to be registered.
        /// </param>
        public static void RegisterDtoComparerHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("forge.DtoComparer.WriteComparisonIfApplicable", (writer, _, arguments) =>
            {
                var property = arguments.QueryFirst<IProperty>("forge.DtoComparer.WriteComparisonIfApplicable");

                if (property.IsDerived || property.IsDerivedUnion || property.Name.Equals(PropertyNames.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                var classContext = arguments.QueryAt<IClass>(1, "forge.DtoComparer.WriteComparisonIfApplicable");

                if (property.TryQueryRedefinedByProperty(classContext, out var _))
                {
                    return;
                }

                var propertyName = property.QueryPropertyNameBasedOnUmlProperties();
                var propertyReference = $"I{classContext.Name}.{propertyName}";

                var stringBuilder = new StringBuilder();
                AppendPropertyComparison(stringBuilder, propertyName, propertyReference, property.QueryIsEnumerable());

                writer.WriteSafeString(stringBuilder.ToString());
            });
        }

        /// <summary>
        /// Appends the comparison logic for a property to the <see cref="StringBuilder" />.
        /// </summary>
        /// <param name="stringBuilder">The <see cref="StringBuilder" /> to append to.</param>
        /// <param name="propertyName">The name of the property.</param>
        /// <param name="propertyReference">The nameof reference for the property.</param>
        /// <param name="isEnumerable">A value indicating whether the property is an enumerable collection.</param>
        public static void AppendPropertyComparison(StringBuilder stringBuilder, string propertyName, string propertyReference, bool isEnumerable)
        {
            if (isEnumerable)
            {
                stringBuilder.AppendLine($"            var old{propertyName} = oldDto.{propertyName} ?? [];");
                stringBuilder.AppendLine($"            var new{propertyName} = newDto.{propertyName} ?? [];");
                stringBuilder.AppendLine();
                stringBuilder.AppendLine($"            if (!old{propertyName}.SequenceEqual(new{propertyName}))");
                stringBuilder.AppendLine("            {");
                stringBuilder.AppendLine($"                changes.Add(new PropertyChange(nameof({propertyReference}), oldDto.{propertyName}, newDto.{propertyName}));");
                stringBuilder.AppendLine("            }");
                stringBuilder.AppendLine();
                return;
            }

            stringBuilder.AppendLine($"            if (oldDto.{propertyName} != newDto.{propertyName})");
            stringBuilder.AppendLine("            {");
            stringBuilder.AppendLine($"                changes.Add(new PropertyChange(nameof({propertyReference}), oldDto.{propertyName}, newDto.{propertyName}));");
            stringBuilder.AppendLine("            }");
            stringBuilder.AppendLine();
        }
    }
}
