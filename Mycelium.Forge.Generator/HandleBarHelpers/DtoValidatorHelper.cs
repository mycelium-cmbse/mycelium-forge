// ------------------------------------------------------------------------------------------------
// <copyright file="DtoValidatorHelper.cs" company="Starion Group S.A.">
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
    /// A Handlebars block helper for generating validation rules and inheritance in DTO Validator classes.
    /// </summary>
    public static class DtoValidatorHelper
    {
        /// <summary>
        /// Registers the <see cref="DtoValidatorHelper" /> with the given <see cref="IHandlebars" /> context.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> context with which this helper needs to be registered.</param>
        public static void RegisterDtoValidatorHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("DtoValidator.WriteRulesIfApplicable", (writer, _, arguments) => WriteRulesIfApplicable(writer, arguments));
            handlebars.RegisterHelper("DtoValidator.BaseClass", (writer, _, arguments) => WriteBaseClass(writer, arguments));
            handlebars.RegisterHelper("DtoValidator.QueryRedefinedProperties", (_, arguments) => QueryRedefinedProperties(arguments));
            handlebars.RegisterHelper("DtoValidator.QuerySuppressedProperties", (_, arguments) => QuerySuppressedProperties(arguments));
            handlebars.RegisterHelper("DtoValidator.FlagName", (_, arguments) => QueryValidationFlagName(arguments.QuerySingle<IProperty>("DtoValidator.FlagName")));
            handlebars.RegisterHelper("DtoValidator.DeclaringPropertyCref", (_, arguments) => QueryDeclaringPropertyCref(arguments.QuerySingle<IProperty>("DtoValidator.DeclaringPropertyCref")));
        }

        /// <summary>
        /// Writes the validation rule for the property, if applicable.
        /// </summary>
        /// <param name="writer">The output text writer.</param>
        /// <param name="arguments">The Handlebars helper arguments containing an <see cref="IProperty" />.</param>
        private static void WriteRulesIfApplicable(EncodedTextWriter writer, Arguments arguments)
        {
            var property = arguments.QuerySingle<IProperty>("DtoValidator.WriteRulesIfApplicable");

            if (ShouldSkipProperty(property))
            {
                return;
            }

            var condition = IsRedefinedBySubclass(property) ? $".When(_ => this.{QueryValidationFlagName(property)})" : string.Empty;
            var rule = GenerateValidationRule(property, condition);

            if (string.IsNullOrEmpty(rule))
            {
                return;
            }

            writer.WriteSafeString($"{Environment.NewLine}{rule.TrimEnd()}");
        }

        /// <summary>
        /// Queries the properties owned by the <see cref="IClass" /> that are redefined by subtypes and produce generated
        /// validation rules.
        /// </summary>
        /// <param name="arguments">The Handlebars helper arguments containing an <see cref="IClass" />.</param>
        /// <returns>A list of redefined <see cref="IProperty" /> instances.</returns>
        private static List<IProperty> QueryRedefinedProperties(Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("DtoValidator.QueryRedefinedProperties");

            return QueryRedefinedProperties(@class);
        }

        /// <summary>
        /// Queries the properties owned by the <see cref="IClass" /> that are redefined by subtypes and produce generated
        /// validation rules, ordered deterministically by validation flag name.
        /// </summary>
        /// <param name="class">The <see cref="IClass" /> to inspect.</param>
        /// <returns>A list of redefined <see cref="IProperty" /> instances.</returns>
        private static List<IProperty> QueryRedefinedProperties(IClass @class)
        {
            return @class.QueryDtoInterfaceProperties().Where(HasValidationFlag).OrderBy(QueryValidationFlagName, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Determines whether the specified <see cref="IProperty" /> produces a generated validation flag on its declaring validator.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to evaluate.</param>
        /// <returns><c>true</c> if the property is redefined by a descendant subclass and produces a generated validation rule; otherwise, <c>false</c>.</returns>
        private static bool HasValidationFlag(IProperty property)
        {
            return IsRedefinedBySubclass(property) && !string.IsNullOrEmpty(GenerateValidationRule(property));
        }

        /// <summary>
        /// Determines whether the specified <see cref="IProperty" /> is redefined by any descendant subclass.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to evaluate.</param>
        /// <returns><c>true</c> if any descendant subclass redefines <paramref name="property" />; otherwise, <c>false</c>.</returns>
        private static bool IsRedefinedBySubclass(IProperty property)
        {
            var declaringClass = property.QueryDeclaringClass();

            return declaringClass.QueryAllDescendantSpecializations().Any(subclass => subclass.QueryDtoInterfaceProperties().Any(subProperty => subProperty.RedefinedProperty.Any(redefined => redefined.XmiId == property.XmiId)));
        }

        /// <summary>
        /// Queries the inherited properties redefined on the <see cref="IClass" /> whose generated validation rules should be
        /// suppressed.
        /// </summary>
        /// <param name="arguments">The Handlebars helper arguments containing an <see cref="IClass" />.</param>
        /// <returns>A list of suppressed base <see cref="IProperty" /> instances.</returns>
        private static List<IProperty> QuerySuppressedProperties(Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("DtoValidator.QuerySuppressedProperties");

            return QuerySuppressedProperties(@class);
        }

        /// <summary>
        /// Queries the inherited properties redefined on the <see cref="IClass" /> whose declaring class is an ancestor in the
        /// validator inheritance chain and whose generated validation rules are not already suppressed by an ancestor validator.
        /// </summary>
        /// <param name="class">The <see cref="IClass" /> to inspect.</param>
        /// <returns>A list of suppressed base <see cref="IProperty" /> instances ordered deterministically by validation flag name.</returns>
        private static List<IProperty> QuerySuppressedProperties(IClass @class)
        {
            var alreadySuppressedXmiIds = QueryValidatorAncestors(@class)
                .SelectMany(QueryDirectSuppressedProperties)
                .Select(redefined => redefined.XmiId)
                .ToHashSet(StringComparer.Ordinal);

            return QueryDirectSuppressedProperties(@class)
                .Where(redefined => !alreadySuppressedXmiIds.Contains(redefined.XmiId))
                .DistinctBy(redefined => redefined.XmiId, StringComparer.Ordinal)
                .OrderBy(QueryValidationFlagName, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// Queries the ancestor properties directly suppressed on the specified <see cref="IClass" />.
        /// </summary>
        /// <param name="class">The <see cref="IClass" /> to inspect.</param>
        /// <returns>An enumerable of directly suppressed ancestor <see cref="IProperty" /> instances.</returns>
        private static IEnumerable<IProperty> QueryDirectSuppressedProperties(IClass @class)
        {
            var ancestorXmiIds = QueryValidatorAncestors(@class).Select(ancestor => ancestor.XmiId).ToHashSet(StringComparer.Ordinal);

            return @class.QueryDtoInterfaceProperties()
                .SelectMany(property => property.RedefinedProperty)
                .Where(redefined => !string.IsNullOrEmpty(GenerateValidationRule(redefined)) && ancestorXmiIds.Contains(redefined.QueryDeclaringClass().XmiId));
        }

        /// <summary>
        /// Computes the validation flag property name for a redefined <see cref="IProperty" />, disambiguating with the
        /// declaring class name whenever any ancestor in the validator hierarchy declares a validation flag for a property with the same name.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to compute the flag name for.</param>
        /// <returns>The validation flag property name.</returns>
        private static string QueryValidationFlagName(IProperty property)
        {
            var propertyName = property.Name.CapitalizeFirstLetter();
            var declaringClass = property.QueryDeclaringClass();
            var hasAncestorFlagWithSameName = QueryValidatorAncestors(declaringClass).SelectMany(ancestor => ancestor.QueryDtoInterfaceProperties()).Any(ancestorProperty => string.Equals(ancestorProperty.Name, property.Name, StringComparison.OrdinalIgnoreCase) && HasValidationFlag(ancestorProperty));

            if (hasAncestorFlagWithSameName)
            {
                return $"Validate{declaringClass.Name.CapitalizeFirstLetter()}{propertyName}";
            }

            return $"Validate{propertyName}";
        }

        /// <summary>
        /// Formats the XML documentation <c>cref</c> target for the declaring type and member of the specified <see cref="IProperty" />.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to format.</param>
        /// <returns>The XML documentation <c>cref</c> string (for example <c>INamespace.ShortName</c>).</returns>
        private static string QueryDeclaringPropertyCref(IProperty property)
        {
            var declaringClass = property.QueryDeclaringClass();
            var prefix = declaringClass.IsAbstract ? "I" : string.Empty;

            return $"{prefix}{declaringClass.Name}.{property.Name.CapitalizeFirstLetter()}";
        }

        /// <summary>
        /// Writes the base class declaration for the validator of the specified <see cref="IClass" />.
        /// </summary>
        /// <param name="writer">The output text writer.</param>
        /// <param name="arguments">The Handlebars helper arguments containing an <see cref="IClass" />.</param>
        private static void WriteBaseClass(EncodedTextWriter writer, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("DtoValidator.BaseClass");
            writer.WriteSafeString(QueryBaseClass(@class));
        }

        /// <summary>
        /// Resolves the direct base <see cref="IClass" /> in the validator inheritance hierarchy for the specified <see cref="IClass" />.
        /// </summary>
        /// <param name="class">The <see cref="IClass" /> to evaluate.</param>
        /// <returns>The direct parent <see cref="IClass" />, or <c>null</c> for <c>Thing</c>.</returns>
        private static IClass QueryValidatorBaseClass(IClass @class)
        {
            if (@class.IsThingClass())
            {
                return null;
            }

            var directParents = @class.Generalization.Select(generalization => generalization.General).OfType<IClass>().Where(parentClass => parentClass.IsThingClass() || parentClass.HasThingClass()).ToList();

            return directParents.Count switch
            {
                0 => throw new InvalidOperationException($"Class {@class.Name} has no parent in the Thing hierarchy."),
                1 => directParents[0],
                _ => directParents.OrderByDescending(parentClass => parentClass.QueryAllGeneralClassifiers().Count).First()
            };
        }

        /// <summary>
        /// Collects all ancestor <see cref="IClass" /> instances along the validator base class chain up to <c>Thing</c>.
        /// </summary>
        /// <param name="class">The <see cref="IClass" /> whose validator ancestors are queried.</param>
        /// <returns>A list of ancestor <see cref="IClass" /> instances.</returns>
        private static List<IClass> QueryValidatorAncestors(IClass @class)
        {
            List<IClass> ancestors = [];
            HashSet<IClass> visited = [@class];
            var current = QueryValidatorBaseClass(@class);

            while (current != null && visited.Add(current))
            {
                ancestors.Add(current);
                current = QueryValidatorBaseClass(current);
            }

            return ancestors;
        }

        /// <summary>
        /// Computes the base class name for a validator.
        /// </summary>
        /// <param name="class">The <see cref="IClass" /> to evaluate.</param>
        /// <returns>The base class declaration string.</returns>
        private static string QueryBaseClass(IClass @class)
        {
            var parent = QueryValidatorBaseClass(@class);

            if (parent == null)
            {
                return "DtoValidatorBase<T>";
            }

            var parentName = parent.Name.CapitalizeFirstLetter();

            return @class.IsAbstract ? $"{parentName}Validator<T>" : $"{parentName}Validator<I{@class.Name.CapitalizeFirstLetter()}>";
        }

        /// <summary>
        /// Generates the FluentValidation rule string for the specified property, or an empty string if no rule applies.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to generate a rule for.</param>
        /// <param name="condition">An optional FluentValidation condition suffix (for example <c>.When(...)</c>).</param>
        /// <returns>The generated rule code string.</returns>
        private static string GenerateValidationRule(IProperty property, string condition = "")
        {
            if (ShouldSkipProperty(property))
            {
                return string.Empty;
            }

            var propertyName = property.Name.CapitalizeFirstLetter();
            var typeName = property.QueryCSharpTypeName();
            var isGuid = !property.QueryIsDataType() || typeName.Equals(nameof(Guid), StringComparison.OrdinalIgnoreCase);
            var isString = property.QueryIsString() || typeName.Equals(nameof(String), StringComparison.OrdinalIgnoreCase);

            if (property.QueryIsEnumerable())
            {
                return GenerateEnumerableValidationRule(property, propertyName, isGuid, isString, condition);
            }

            return GenerateScalarValidationRule(property, propertyName, typeName, isGuid, isString, condition);
        }

        /// <summary>
        /// Generates the FluentValidation rule string for an enumerable property.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to generate a rule for.</param>
        /// <param name="propertyName">The capitalized property name.</param>
        /// <param name="isGuid">A value indicating whether the property is a GUID type.</param>
        /// <param name="isString">A value indicating whether the property is a string type.</param>
        /// <param name="condition">An optional FluentValidation condition suffix (for example <c>.When(...)</c>).</param>
        /// <returns>The generated rule code string.</returns>
        private static string GenerateEnumerableValidationRule(IProperty property, string propertyName, bool isGuid, bool isString, string condition = "")
        {
            var stringBuilder = new StringBuilder();

            if (property.Lower > 0)
            {
                stringBuilder.AppendLine($"            this.RuleFor(x => x.{propertyName}).Must(value => value is {{ Count: >= {property.Lower} }}){condition};");
            }

            if (isGuid)
            {
                stringBuilder.AppendLine($"            this.RuleForEach(x => x.{propertyName}).NotEmpty(){condition};");
            }
            else if (isString)
            {
                stringBuilder.AppendLine($"            this.RuleForEach(x => x.{propertyName}).Must(value => !string.IsNullOrWhiteSpace(value)){condition};");
            }

            return stringBuilder.ToString();
        }

        /// <summary>
        /// Generates the FluentValidation rule string for a scalar property.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to generate a rule for.</param>
        /// <param name="propertyName">The capitalized property name.</param>
        /// <param name="typeName">The C# type name of the property.</param>
        /// <param name="isGuid">A value indicating whether the property is a GUID type.</param>
        /// <param name="isString">A value indicating whether the property is a string type.</param>
        /// <param name="condition">An optional FluentValidation condition suffix (for example <c>.When(...)</c>).</param>
        /// <returns>The generated rule code string.</returns>
        private static string GenerateScalarValidationRule(IProperty property, string propertyName, string typeName, bool isGuid, bool isString, string condition = "")
        {
            if (isGuid)
            {
                return property.Lower == 0 ? $"            this.RuleFor(x => x.{propertyName}).Must(value => !value.HasValue || value.Value != Guid.Empty){condition};{Environment.NewLine}" : $"            this.RuleFor(x => x.{propertyName}).NotEmpty(){condition};{Environment.NewLine}";
            }

            if (property.Lower < 1)
            {
                return string.Empty;
            }

            if (isString)
            {
                return $"            this.RuleFor(x => x.{propertyName}).Must(value => !string.IsNullOrWhiteSpace(value)){condition};{Environment.NewLine}";
            }

            if (typeName is nameof(DateTime) or nameof(DateOnly))
            {
                return $"            this.RuleFor(x => x.{propertyName}).NotEmpty(){condition};{Environment.NewLine}";
            }

            return $"            this.RuleFor(x => x.{propertyName}).NotNull(){condition};{Environment.NewLine}";
        }

        /// <summary>
        /// Determines whether validation rule generation should be skipped for the specified property.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to evaluate.</param>
        /// <returns>True if the property should be skipped; otherwise false.</returns>
        private static bool ShouldSkipProperty(IProperty property)
        {
            return property.IsDerived ||
                   property.IsDerivedUnion ||
                   property.IsReadOnly ||
                   property.Name.Equals("classKind", StringComparison.OrdinalIgnoreCase) ||
                   property.Name.Equals(PropertyNames.CreatedAt, StringComparison.OrdinalIgnoreCase) ||
                   property.Name.Equals(PropertyNames.ModifiedAt, StringComparison.OrdinalIgnoreCase);
        }
    }
}
