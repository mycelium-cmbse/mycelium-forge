// ------------------------------------------------------------------------------------------------
// <copyright file="PropertyHelper.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.HandleBarHelpers
{
    using System.Globalization;
    using System.Text;

    using HandlebarsDotNet;

    using Mycelium.Forge.Generator.Constants;
    using Mycelium.Forge.Generator.Extensions;

    using uml4net.Classification;
    using uml4net.CommonStructure;
    using uml4net.Extensions;
    using uml4net.SimpleClassifiers;
    using uml4net.StructuredClassifiers;

    /// <summary>
    /// A Handlebars block helper for the <see cref="IProperty" /> interface, adapted from
    /// SysML2.NET.CodeGenerator's own local PropertyHelper: DTO reference properties render as the
    /// referenced type's unique identifier (<c>Guid</c>/<c>Guid?</c>/<c>List&lt;Guid&gt;</c>), not as
    /// an embedded object or interface, per the reference-property conventions documented at
    /// https://github.com/STARIONGROUP/uml4net/wiki/code-generation-conventions.
    /// </summary>
    public static class PropertyHelper
    {
        /// <summary>
        /// Registers the <see cref="PropertyHelper" />
        /// </summary>
        /// <param name="handlebars">
        /// The <see cref="IHandlebars" /> context with which the helper needs to be registered
        /// </param>
        public static void RegisterPropertyHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            // uml4net's QueryOwnedAttributeOrdered misses reverse composite association ends; unions owned attributes with owner properties
            handlebars.RegisterHelper("Class.QueryDtoInterfaceProperties", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.QueryDtoInterfaceProperties");

                return @class.QueryDtoInterfaceProperties();
            });

            // uml4net's QueryAllProperties misses reverse composite association ends; unions full hierarchy properties with superclass owner properties
            handlebars.RegisterHelper("Class.QueryDtoClassProperties", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.QueryDtoClassProperties");

                return @class.QueryDtoClassProperties();
            });

            handlebars.RegisterHelper("Class.QueryIndexableProperties", (_, arguments) =>
            {
                var @class = arguments.QuerySingle<IClass>("Class.QueryIndexableProperties");

                return @class.QueryIndexableProperties();
            });

            handlebars.RegisterHelper("Property.QueryIsIndexable", (_, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("Property.QueryIsIndexable");

                return property.QueryIsIndexable();
            });

            handlebars.RegisterHelper("Property.QueryIndexableTypeName", (_, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("Property.QueryIndexableTypeName");

                return property.QueryCSharpTypeName();
            });

            // Writes XML documentation for a property, providing a default summary for owner properties
            handlebars.RegisterHelper("Property.WriteDocumentation", (in writer, in options, in context, in arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("Property.WriteDocumentation");

                if (property.OwnedComment.Count == 0 && property.Name.Equals(PropertyNames.Owner, StringComparison.OrdinalIgnoreCase))
                {
                    var ownerTypeName = property.Type?.Name
                                        ?? property.Opposite?.Class?.Name
                                        ?? property.Opposite?.Type?.Name
                                        ?? "container";

                    writer.WriteSafeString($"        /// <summary>{Environment.NewLine}        /// The unique identifier of the owning {ownerTypeName}.{Environment.NewLine}        /// </summary>{Environment.NewLine}");
                    return;
                }

                if (handlebars.Configuration.Helpers.TryGetValue("Documentation", out var docHelper))
                {
                    docHelper.Invoke(writer, options, context, arguments);
                }
            });

            // Writes [Implements] attribute on DTO class properties referencing the declaring interface
            handlebars.RegisterHelper("Decorator.WriteImplementsAttribute", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("Decorator.WriteImplementsAttribute");

                var propertyName = property.Name.CapitalizeFirstLetter();

                // Computes the declaring interface name from the property's class, owner, or opposite type
                var className = QueryDeclaringClassName(property);

                writer.WriteSafeString($"[Implements(implementation: \"I{className}.{propertyName}\")]{Environment.NewLine}");
            });

            handlebars.RegisterHelper("Property.WriteForDTOInterface", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("Property.WriteForDTOInterface");

                var sb = new StringBuilder();

                if (HasRedefinedPropertyWithSameName(property, property.Name, []))
                {
                    sb.Append("new ");
                }

                sb.Append(QueryDtoPropertyTypeName(property));
                sb.Append(' ');

                var propertyName = property.Name.CapitalizeFirstLetter();

                if (property.IsDerived || property.IsDerivedUnion)
                {
                    propertyName = propertyName.LowerCaseFirstLetter();
                }

                sb.Append(propertyName);
                sb.Append(' ');

                if (property.IsReadOnly || property.IsDerived || property.IsDerivedUnion)
                {
                    sb.Append("{ get; }");
                }
                else
                {
                    sb.Append("{ get; set; }");
                }

                writer.WriteSafeString(sb + Environment.NewLine);
            });

            handlebars.RegisterHelper("Property.WriteForDTOClass", (writer, _, parameters) =>
            {
                var property = parameters.QueryFirst<IProperty>("Property.WriteForDTOClass");
                var classContext = parameters.QueryAt<IClass>(1, "Property.WriteForDTOClass");

                var sb = new StringBuilder();
                var propertyName = property.Name.CapitalizeFirstLetter();
                var isRedefinedPropertyInContext = property.TryQueryRedefinedByProperty(classContext, out var redefiningProperty);

                if (!isRedefinedPropertyInContext)
                {
                    var visibility = (property.Visibility ?? VisibilityKind.Public).ToString().ToLower(CultureInfo.InvariantCulture);
                    sb.Append(visibility);
                    sb.Append(' ');
                }

                sb.Append(QueryDtoPropertyTypeName(property));
                sb.Append(' ');

                if (property.IsDerived || property.IsDerivedUnion)
                {
                    propertyName = propertyName.LowerCaseFirstLetter();
                }

                if (isRedefinedPropertyInContext)
                {
                    // Every generated type lives in the single flat Mycelium.Forge.Common namespace
                    // (the AutoGenDto/AutoGenEnum split is folder-only, not reflected in the C#
                    // namespace), so the explicit interface implementation never needs qualifying
                    // with anything beyond the bare interface name.
                    propertyName = $"I{QueryDeclaringClassName(property)}.{propertyName}";
                }

                sb.Append(propertyName);
                sb.Append(' ');

                if (property.IsReadOnly || property.IsDerived || property.IsDerivedUnion)
                {
                    if (isRedefinedPropertyInContext)
                    {
                        sb.Append($"=> {GetRedefinedPropertyGetterImplementationForDto(property, redefiningProperty, classContext)}");
                    }
                    else
                    {
                        sb.Append("{ get; internal set; }");

                        if (property.QueryIsEnumerable())
                        {
                            sb.Append(" = [];");
                        }
                    }
                }
                else
                {
                    if (isRedefinedPropertyInContext)
                    {
                        sb.AppendLine("{");
                        sb.AppendLine($"\tget => {GetRedefinedPropertyGetterImplementationForDto(property, redefiningProperty, classContext)}");
                        var setterImplementation = GetRedefinedPropertySetterImplementationForDto(property, redefiningProperty, classContext);

                        if (string.IsNullOrWhiteSpace(setterImplementation))
                        {
                            sb.AppendLine("\tset { }");
                        }
                        else if (!setterImplementation.Contains('\n', StringComparison.Ordinal))
                        {
                            sb.AppendLine($"\tset => {setterImplementation}");
                        }
                        else
                        {
                            sb.AppendLine("\tset ");
                            sb.AppendLine("{");
                            sb.AppendLine($"\t{setterImplementation}");
                            sb.Append('}');
                        }

                        sb.Append('}');
                    }
                    else
                    {
                        sb.Append("{ get; set; }");

                        if (property.QueryIsEnumerable())
                        {
                            sb.Append(" = [];");
                        }
                    }
                }

                if (!isRedefinedPropertyInContext)
                {
                    if (property.QueryIsEnumPropertyWithDefaultValue())
                    {
                        sb.Append($" = {property.Type.Name.CapitalizeFirstLetter()}.{property.QueryDefaultValueAsString().CapitalizeFirstLetter()};");
                    }
                    else if (property.QueryIsDefaultValueDifferentThanDefault())
                    {
                        if (property.QueryIsString())
                        {
                            sb.Append($" = \"{property.QueryDefaultValueAsString()}\";");
                        }
                        else
                        {
                            sb.Append($" = {property.QueryDefaultValueAsString()};");
                        }
                    }
                }

                writer.WriteSafeString(sb + Environment.NewLine);
            });

            // Writes the object initializer assignments copying properties in the generated Clone() method without a trailing comma
            handlebars.RegisterHelper("Property.WriteCloneAssignments", (writer, _, parameters) =>
            {
                var classContext = parameters.QueryFirst<IClass>("Property.WriteCloneAssignments");

                var properties = classContext.QueryDtoClassProperties()
                    .Where(p => !p.TryQueryRedefinedByProperty(classContext, out var _))
                    .ToList();

                var lines = properties.Select(property =>
                {
                    var propertyName = property.Name.CapitalizeFirstLetter();

                    if (property.IsDerived || property.IsDerivedUnion)
                    {
                        propertyName = propertyName.LowerCaseFirstLetter();
                    }

                    var value = property.QueryIsEnumerable() ? $"[.. this.{propertyName}]" : $"this.{propertyName}";
                    return $"                {propertyName} = {value}";
                });

                writer.WriteSafeString(string.Join("," + Environment.NewLine, lines));
            });
        }

        /// <summary>
        /// Computes the C# type name for a DTO property, mapping DataTypes and entity references to C# types or GUIDs.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to compute the type name for.</param>
        /// <returns>The C# type name string.</returns>
        private static string QueryDtoPropertyTypeName(IProperty property)
        {
            if (property.Type is IDataType)
            {
                if (property.QueryIsEnumerable())
                {
                    return $"List<{property.QueryCSharpTypeName()}>";
                }

                var nullable = property.QueryIsNullableAndNotString() ? "?" : string.Empty;
                return $"{property.QueryCSharpTypeName()}{nullable}";
            }

            if (property.QueryIsEnumerable())
            {
                return "List<Guid>";
            }

            var guidNullable = property.QueryIsNullableAndNotString() ? "?" : string.Empty;
            return $"Guid{guidNullable}";
        }

        /// <summary>
        /// Resolves the declaring class name for the specified <see cref="IProperty" />.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to inspect.</param>
        /// <returns>The declaring class name, or <c>null</c> if none can be resolved.</returns>
        private static string QueryDeclaringClassName(IProperty property)
        {
            return property.Class?.Name
                   ?? (property.Owner as IClass)?.Name
                   ?? (property.Opposite?.Type as IClass)?.Name
                   ?? (property.Owner as INamedElement)?.Name;
        }

        /// <summary>
        /// Recursively determines whether <paramref name="property" /> transitively redefines any property with the specified <paramref name="targetName" />.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to inspect.</param>
        /// <param name="targetName">The property name to match.</param>
        /// <param name="visited">The set of already visited <see cref="IProperty" /> instances to guard against cycles.</param>
        /// <returns><c>true</c> if a redefined property with <paramref name="targetName" /> is found; otherwise, <c>false</c>.</returns>
        private static bool HasRedefinedPropertyWithSameName(IProperty property, string targetName, HashSet<IProperty> visited)
        {
            if (!visited.Add(property))
            {
                return false;
            }

            foreach (var redefined in property.RedefinedProperty)
            {
                if (visited.Contains(redefined))
                {
                    continue;
                }

                if (string.Equals(redefined.Name, targetName, StringComparison.Ordinal) || HasRedefinedPropertyWithSameName(redefined, targetName, visited))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Resolves the property name expression for a redefinition in the specified class context.
        /// </summary>
        /// <param name="redefinition">The redefinition <see cref="IProperty" />.</param>
        /// <param name="context">The <see cref="IClass" /> context.</param>
        /// <returns>The property name expression string.</returns>
        private static string GetRedefinitionPropertyName(IProperty redefinition, IClass context)
        {
            if (redefinition.TryQueryRedefinedByProperty(context, out _))
            {
                return $"((I{QueryDeclaringClassName(redefinition)})this).{redefinition.QueryPropertyNameBasedOnUmlProperties()}";
            }

            return $"this.{redefinition.QueryPropertyNameBasedOnUmlProperties()}";
        }

        /// <summary>
        /// Gets the getter implementation for an <see cref="IProperty" /> that has been redefined, for DTO generation
        /// </summary>
        /// <param name="redefinedProperty">The redefined property</param>
        /// <param name="redefinition">The property that redefines <paramref name="redefinedProperty" /></param>
        /// <param name="context">Gets the <see cref="IClass" /> context</param>
        /// <returns>The getter implementation</returns>
        private static string GetRedefinedPropertyGetterImplementationForDto(IProperty redefinedProperty, IProperty redefinition, IClass context)
        {
            var redefinitionPropertyName = GetRedefinitionPropertyName(redefinition, context);

            if (redefinedProperty.QueryIsEnumerable() && redefinition.QueryIsEnumerable())
            {
                return $"[..{redefinitionPropertyName}];";
            }

            if (redefinedProperty.QueryIsEnumerable() && !redefinition.QueryIsEnumerable())
            {
                return redefinition.QueryIsNullableAndNotString()
                    ? $"{redefinitionPropertyName}.HasValue ? [{redefinitionPropertyName}.Value] : [];"
                    : $"[{redefinitionPropertyName}];";
            }

            return redefinition.QueryIsNullableAndNotString()
                ? $"{redefinitionPropertyName}.HasValue ? {redefinitionPropertyName}.Value : {(redefinedProperty.QueryIsReferenceType() ? "Guid.Empty" : "default")};"
                : $"{redefinitionPropertyName};";
        }

        /// <summary>
        /// Gets the setter implementation for an <see cref="IProperty" /> that has been redefined, for DTO generation
        /// </summary>
        /// <param name="redefinedProperty">The redefined property</param>
        /// <param name="redefinition">The property that redefines <paramref name="redefinedProperty" /></param>
        /// <param name="context">Gets the <see cref="IClass" /> context</param>
        /// <returns>The setter implementation</returns>
        private static string GetRedefinedPropertySetterImplementationForDto(IProperty redefinedProperty, IProperty redefinition, IClass context)
        {
            if (redefinition.IsDerived || redefinition.IsDerivedUnion || redefinition.IsReadOnly)
            {
                return string.Empty;
            }

            var redefinitionPropertyName = GetRedefinitionPropertyName(redefinition, context);

            if (redefinedProperty.QueryIsEnumerable() == redefinition.QueryIsEnumerable())
            {
                return $"{redefinitionPropertyName} = value;";
            }

            var stringBuilder = new StringBuilder();
            stringBuilder.AppendLine("if(value.Count != 0)");
            stringBuilder.AppendLine("{");
            stringBuilder.AppendLine($"\t{redefinitionPropertyName} = value[0];");
            stringBuilder.AppendLine("}");
            return stringBuilder.ToString();
        }
    }
}
