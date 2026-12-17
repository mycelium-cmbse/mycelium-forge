// ------------------------------------------------------------------------------------------------
// <copyright file="PropertyExtension.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.Extensions
{
    using uml4net.Classification;
    using uml4net.CommonStructure;
    using uml4net.Extensions;
    using uml4net.Profiling;
    using uml4net.SimpleClassifiers;
    using uml4net.StructuredClassifiers;
    using uml4net.Values;

    using EnterpriseArchitectAttribute = uml4net.xmi.Extensions.EnterpriseArchitect.Structure.IAttribute;
    using EnterpriseArchitectConnector = uml4net.xmi.Extensions.EnterpriseArchitect.Structure.IConnector;
    using EnterpriseArchitectTag = uml4net.xmi.Extensions.EnterpriseArchitect.Structure.ITag;

    /// <summary>
    /// Extension class for the <see cref="IProperty" /> interface for SQL schema generation.
    /// </summary>
    public static class PropertyExtension
    {
        /// <summary>
        /// A mapping of the known UML / SysML value types to PostgreSQL types.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> SqlTypeMapping = new Dictionary<string, string>
        {
            { "Boolean", "boolean" },
            { "Integer", "integer" },
            { "Real", "double precision" },
            { "UnlimitedNatural", "integer" },
            { "String", "text" },
            { "DateTime", "timestamp" },
            { "Date", "date" },
            { "UUID", "uuid" },
            { "Uuid", "uuid" },
            { "URI", "text" },
            { "SemVer", "text" },
            { "Markdown", "text" }
        };

        /// <param name="property">The <see cref="IProperty" /> to assert.</param>
        extension(IProperty property)
        {
            /// <summary>
            /// Asserts that the <see cref="IProperty" /> is an enum type with a default value provided.
            /// </summary>
            /// <returns>True if the <see cref="IProperty" /> has a default value for an enum.</returns>
            public bool QueryIsEnumPropertyWithDefaultValue()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (!property.QueryIsEnum())
                {
                    return false;
                }

                var defaultValue = property.QueryDefaultValueAsString();

                if (defaultValue == "null")
                {
                    return false;
                }

                var valueSpecification = property.DefaultValue.FirstOrDefault();

                if (valueSpecification is IInstanceValue instanceValue)
                {
                    return instanceValue.Instance is IEnumerationLiteral;
                }

                if (valueSpecification is ILiteralString)
                {
                    return true;
                }

                return false;
            }

            /// <summary>
            /// Gets the name of the property based on UML properties.
            /// </summary>
            /// <returns>
            /// The <see cref="IProperty.Name" /> with the first letter lower-cased in case of derived property, upper-cased
            /// otherwise.
            /// </returns>
            public string QueryPropertyNameBasedOnUmlProperties()
            {
                ArgumentNullException.ThrowIfNull(property);

                return property.IsDerived || property.IsDerivedUnion ? property.Name.LowerCaseFirstLetter() : property.Name.CapitalizeFirstLetter();
            }

            /// <summary>
            /// Calculates whether the property needs an attribute on the owning class's SQL table.
            /// </summary>
            /// <returns>True if the SQL table needs an attribute, false otherwise.</returns>
            public bool QueryOwnedAttributeNeedsSqlAttribute()
            {
                ArgumentNullException.ThrowIfNull(property);

            if (property.Type == null || property.QueryIsManyToMany() || property.QueryIsDataType() || property.QueryIsEnumerable())
            {
                return false;
            }

                if (property.Opposite == null || property.Opposite.QueryIsEnumerable() || property.Opposite.Class == null)
                {
                    return true;
                }

                if (property.Lower == 1 && property.QueryUpperValue() == 1)
                {
                    return true;
                }

                return property.Opposite.Lower != 1;
            }

            /// <summary>
            /// Calculates whether a property is a member of a many-to-many relationship or requires a junction table.
            /// </summary>
            /// <returns>True if the property uses a many-to-many junction table, false otherwise.</returns>
            public bool QueryIsManyToMany()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (property.QueryIsMemberOfManyToMany())
                {
                    return true;
                }

                // Workaround (To be fixed in model by #226): a unidirectional non-composite association to many whose opposite end
                // is missing or unowned (e.g. Package.appliedTags -> Tag, PackageVersion.applicableLicenses -> License in
                // model 0.6.0) cannot be mapped as a foreign key column and is mapped as a junction table instead.
                if (property.QueryIsEnumerable() && property.Type != null && !property.QueryIsDataType() && !property.IsComposite && (property.Opposite == null || property.Opposite.Class == null))
                {
                    return true;
                }

                return property.QueryIsEnumerable() && property.Type != null && !property.QueryIsDataType() && !property.IsComposite && property.SubsettedProperty.Count > 0;
            }

            /// <summary>
            /// Calculates whether the opposite property needs an attribute on the SQL table.
            /// </summary>
            /// <returns>True if the SQL table needs an attribute, false otherwise.</returns>
            public bool QueryOppositeAttributeNeedsSqlAttribute()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (property.Type == null || property.QueryIsManyToMany() || property.QueryIsDataType() || property.QueryIsEnumerable() || property.Opposite == null)
                {
                    return false;
                }

                if (property.Opposite.QueryIsEnumerable() || property.Opposite.IsComposite)
                {
                    return true;
                }

                if (property.Opposite.Lower == 1 && property.Opposite.QueryUpperValue() == 1)
                {
                    return false;
                }

                return property.Lower == 1 && property.QueryUpperValue() == 1;
            }

            /// <summary>
            /// Queries the SQL table name for a many-to-many junction table.
            /// </summary>
            /// <returns>A string representation of the junction table name.</returns>
            public string QueryManyToManyTableName()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (!property.QueryIsManyToMany())
                {
                    throw new ArgumentException($"{property.Name} is not a many-to-many property", nameof(property));
                }

                var ownerName = (property.Owner as INamedElement)?.Name ?? property.Namespace?.Name ?? string.Empty;
                var typeName = property.Type?.Name ?? string.Empty;

                return $"{ownerName.ToSnakeCase()}_{property.Name.ToSnakeCase()}__{typeName.ToSnakeCase()}";
            }

            /// <summary>
            /// Queries the SQL table's target property type name for a many-to-many junction table.
            /// </summary>
            /// <returns>The target property type name.</returns>
            public string QueryManyToManyTargetPropertyTypeName()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (!property.QueryIsManyToMany())
                {
                    throw new ArgumentException($"{property.Name} is not a many-to-many property", nameof(property));
                }

                return property.Type?.Name.CapitalizeFirstLetter() ?? string.Empty;
            }

            /// <summary>
            /// Queries the SQL table's target property column name for a many-to-many junction table.
            /// </summary>
            /// <returns>The target property column name.</returns>
            public string QueryManyToManyTargetPropertyName()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (!property.QueryIsManyToMany())
                {
                    throw new ArgumentException($"{property.Name} is not a many-to-many property", nameof(property));
                }

                return $"target{property.QueryManyToManyTargetPropertyTypeName()}".ToSnakeCase();
            }

            /// <summary>
            /// Queries the SQL table's source property type name for a many-to-many junction table.
            /// </summary>
            /// <returns>The source property type name.</returns>
            public string QueryManyToManySourcePropertyTypeName()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (!property.QueryIsManyToMany())
                {
                    throw new ArgumentException($"{property.Name} is not a many-to-many property", nameof(property));
                }

                var ownerName = (property.Owner as INamedElement)?.Name ?? property.Namespace?.Name ?? string.Empty;
                return ownerName.CapitalizeFirstLetter();
            }

            /// <summary>
            /// Queries the SQL table's source property column name for a many-to-many junction table.
            /// </summary>
            /// <returns>The source property column name.</returns>
            public string QueryManyToManySourcePropertyName()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (!property.QueryIsManyToMany())
                {
                    throw new ArgumentException($"{property.Name} is not a many-to-many property", nameof(property));
                }

                return $"source{property.QueryManyToManySourcePropertyTypeName()}".ToSnakeCase();
            }

            /// <summary>
            /// Queries the SQL type name of the <see cref="IProperty" />.
            /// </summary>
            /// <returns>The PostgreSQL data type.</returns>
            public string QuerySqlTypeName()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (property.Type == null)
                {
                    return string.Empty;
                }

                if (property.QueryIsDataType())
                {
                    return property.QueryIsEnum()
                        ? "text"
                        : SqlTypeMapping.GetValueOrDefault(property.Type.Name, "text");
                }

                return property.QueryIsEnumerable() ? "[uuid]" : "uuid";
            }

            /// <summary>
            /// Gets the SQL attribute (column) name for this property.
            /// </summary>
            /// <returns>The SQL attribute name in snake_case.</returns>
            public string QuerySqlAttributeName()
            {
                ArgumentNullException.ThrowIfNull(property);

                return string.IsNullOrWhiteSpace(property.Name)
                    ? string.Empty
                    : property.Name.ToSnakeCase();
            }

            /// <summary>
            /// Checks whether the property is a built-in Thing attribute (id or classKind).
            /// </summary>
            /// <returns>True if the property is id or classKind, false otherwise.</returns>
            public bool IsThingAttribute()
            {
                ArgumentNullException.ThrowIfNull(property);

                return string.Equals(property.Name, "id", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(property.Name, "classKind", StringComparison.OrdinalIgnoreCase);
            }

            /// <summary>
            /// Returns a JSONB select data type suffix that can be used in a SQL select query.
            /// </summary>
            /// <returns>The data type suffix string.</returns>
            public string QueryJsonbSelectDataTypeSuffix()
            {
                ArgumentNullException.ThrowIfNull(property);

                var typeName = property.QuerySqlTypeName();

                if (typeName is "text" or "timestamp" or "" || (property.QueryIsEnumerable() && !property.IsComposite))
                {
                    return string.Empty;
                }

                return $"::{typeName}";
            }

            /// <summary>
            /// Returns a string representation of a type conversion expression for reading a property from an NpgsqlDataReader.
            /// </summary>
            /// <returns>The conversion expression string.</returns>
            public string QueryReadConversion()
            {
                ArgumentNullException.ThrowIfNull(property);

                var propName = property.QuerySqlAttributeName();
                var typeName = property.QuerySqlTypeName();

                if (typeName == "timestamp")
                {
                    return property.QueryIsNullable()
                        ? $"reader[\"{propName}\"] is DBNull ? null : DateTime.Parse((string)reader[\"{propName}\"], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)"
                        : $"DateTime.Parse((string)reader[\"{propName}\"], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)";
                }

                if (typeName == "date")
                {
                    return property.QueryIsNullable()
                        ? $"reader[\"{propName}\"] is DBNull ? null : DateOnly.Parse((string)reader[\"{propName}\"], CultureInfo.InvariantCulture)"
                        : $"DateOnly.Parse((string)reader[\"{propName}\"], CultureInfo.InvariantCulture)";
                }

                if (property.Type is IEnumeration enumerationType)
                {
                    return property.QueryIsEnumerable()
                        ? $"JsonSerializer.Deserialize<List<{enumerationType.Name}>>((string)reader[\"{propName}\"])"
                        : $"{enumerationType.Name}Provider.Parse((string)reader[\"{propName}\"])";
                }

                if (property.QueryIsEnumerable() && !property.IsComposite)
                {
                    return $"JsonSerializer.Deserialize<List<{property.QueryCSharpTypeName()}>>((string)reader[\"{propName}\"])";
                }

                var csharpType = property.QueryCSharpTypeName();
                return $"({csharpType})reader[\"{propName}\"]";
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> is indexable based on the Mycelium profile <c>&lt;&lt;index&gt;&gt;</c> stereotype,
            /// including transitive inheritance along <see cref="IProperty.RedefinedProperty" />.
            /// </summary>
            /// <returns>True if the property or any property it redefines has the <c>Mycelium:index</c> stereotype, false otherwise.</returns>
            public bool QueryIsIndexable()
            {
                ArgumentNullException.ThrowIfNull(property);

                return QueryHasMyceliumStereotype(property, ModelConstants.IndexStereotypeName, []);
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> carries the Mycelium profile <c>&lt;&lt;managed&gt;&gt;</c> stereotype,
            /// including transitive inheritance along <see cref="IProperty.RedefinedProperty" />.
            /// </summary>
            /// <returns>True if the property or any property it redefines has the <c>Mycelium:managed</c> stereotype, false otherwise.</returns>
            public bool QueryIsManaged()
            {
                ArgumentNullException.ThrowIfNull(property);

                return QueryHasMyceliumStereotype(property, ModelConstants.ManagedStereotypeName, []);
            }

            /// <summary>
            /// Queries the Enterprise Architect <c>onAction</c> tokens declared on a <c>&lt;&lt;managed&gt;&gt;</c> property,
            /// including transitive inheritance along <see cref="IProperty.RedefinedProperty" />.
            /// </summary>
            /// <returns>A deduplicated list of supported <c>onAction</c> tokens, or an empty list if not managed.</returns>
            /// <exception cref="InvalidOperationException">Thrown when an unsupported <c>onAction</c> token is encountered.</exception>
            public IReadOnlyList<string> QueryManagedOnActions()
            {
                ArgumentNullException.ThrowIfNull(property);

                if (!property.QueryIsManaged())
                {
                    return [];
                }

                List<string> actions = [];
                CollectManagedOnActions(property, [], actions);

                return actions.Distinct(StringComparer.Ordinal).ToArray();
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> is managed with the <c>OnCreate</c> action.
            /// </summary>
            /// <returns>True if the property is managed on creation, false otherwise.</returns>
            public bool QueryIsManagedOnCreate()
            {
                ArgumentNullException.ThrowIfNull(property);

                return property.QueryManagedOnActions().Contains(ModelConstants.OnCreateAction, StringComparer.Ordinal);
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> is managed with the <c>OnUpdate</c> action.
            /// </summary>
            /// <returns>True if the property is managed on update, false otherwise.</returns>
            public bool QueryIsManagedOnUpdate()
            {
                ArgumentNullException.ThrowIfNull(property);

                return property.QueryManagedOnActions().Contains(ModelConstants.OnUpdateAction, StringComparer.Ordinal);
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> is managed exclusively on creation and not on update.
            /// </summary>
            /// <returns>True if the property is managed on creation only, false otherwise.</returns>
            public bool QueryIsManagedOnCreateOnly()
            {
                ArgumentNullException.ThrowIfNull(property);

                return property.QueryIsManagedOnCreate() && !property.QueryIsManagedOnUpdate();
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> is a database-managed timestamp declared on <c>Thing</c>.
            /// </summary>
            /// <returns>True if the property is a managed <see cref="DateTime" /> timestamp owned by <c>Thing</c>, false otherwise.</returns>
            public bool QueryIsDatabaseManagedTimestamp()
            {
                ArgumentNullException.ThrowIfNull(property);

                return property.QueryIsManaged() && (property.QueryIsManagedOnCreate() || property.QueryIsManagedOnUpdate()) && property.QueryIsDataType() && string.Equals(property.Type?.Name, nameof(DateTime), StringComparison.Ordinal) && (property.Class != null || property.Owner is IClass || property.Opposite?.Type is IClass) && property.QueryDeclaringClass().IsThingClass();
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> is a single-valued <c>Account</c> reference assigned on creation.
            /// </summary>
            /// <returns>True if the property is managed on creation and references a single <c>Account</c>, false otherwise.</returns>
            public bool QueryIsManagedAccountReferenceOnCreate()
            {
                ArgumentNullException.ThrowIfNull(property);

                return property.QueryIsManagedOnCreate() && QueryIsSingleAccountReference(property);
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> is a single-valued <c>Account</c> reference assigned on update.
            /// </summary>
            /// <returns>True if the property is managed on update and references a single <c>Account</c>, false otherwise.</returns>
            public bool QueryIsManagedAccountReferenceOnUpdate()
            {
                ArgumentNullException.ThrowIfNull(property);

                return property.QueryIsManagedOnUpdate() && QueryIsSingleAccountReference(property);
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> is a non-timestamp data-type value that is immutable on update.
            /// </summary>
            /// <returns>True if the property is an <c>OnCreate</c>-only non-<see cref="DateTime" /> data type, false otherwise.</returns>
            public bool QueryIsManagedImmutableValueOnUpdate()
            {
                ArgumentNullException.ThrowIfNull(property);

                // TODO (#271): DateTime properties are excluded from OnCreate-only update immutability because Invitation.experiesAt (renamed expiresAt in 0.7.0) is legitimately updated on resend. Once #271 removes onAction="OnCreate" from it, replace the DateTime exclusion with !property.QueryIsDatabaseManagedTimestamp().
                return property.QueryIsManagedOnCreateOnly() && property.QueryIsDataType() && !string.Equals(property.Type?.Name, nameof(DateTime), StringComparison.Ordinal);
            }

            /// <summary>
            /// Queries whether the <see cref="IProperty" /> is a single-valued or multi-valued non-data-type reference that is immutable on update.
            /// </summary>
            /// <returns>True if the property is an <c>OnCreate</c>-only reference, false otherwise.</returns>
            public bool QueryIsManagedImmutableReferenceOnUpdate()
            {
                ArgumentNullException.ThrowIfNull(property);

                return property.QueryIsManagedOnCreateOnly() && !property.QueryIsDataType();
            }

            /// <summary>
            /// Resolves the declaring <see cref="IClass" /> for the <see cref="IProperty" />.
            /// </summary>
            /// <returns>The declaring <see cref="IClass" />.</returns>
            /// <exception cref="InvalidOperationException">Thrown when no declaring <see cref="IClass" /> can be resolved.</exception>
            public IClass QueryDeclaringClass()
            {
                ArgumentNullException.ThrowIfNull(property);

                return property.Class
                       ?? property.Owner as IClass
                       ?? property.Opposite?.Type as IClass
                       ?? throw new InvalidOperationException($"Cannot resolve declaring class for property '{property.Name}' (XmiId: '{property.XmiId}').");
            }
        }

        /// <summary>
        /// Determines whether <paramref name="property" /> is a single-valued reference to the <c>Account</c> class.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to inspect.</param>
        /// <returns>True if the property is non-enumerable and typed as <c>Account</c>, false otherwise.</returns>
        private static bool QueryIsSingleAccountReference(IProperty property)
        {
            return !property.QueryIsEnumerable() && property.Type is IClass targetClass && string.Equals(targetClass.Name, ModelConstants.AccountName, StringComparison.Ordinal);
        }

        /// <summary>
        /// Recursively determines whether <paramref name="property" /> or any property along its
        /// <see cref="IProperty.RedefinedProperty" /> chain carries the specified stereotype from the Mycelium profile.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to inspect.</param>
        /// <param name="stereotypeName">The Mycelium stereotype name to match.</param>
        /// <param name="visited">The set of already visited <see cref="IProperty" /> instances to guard against cycles.</param>
        /// <returns>True if the matching stereotype is found, false otherwise.</returns>
        private static bool QueryHasMyceliumStereotype(IProperty property, string stereotypeName, HashSet<IProperty> visited)
        {
            if (!visited.Add(property))
            {
                return false;
            }

            if (property.QueryStereoTypeApplication(stereotypeName) is { ProfileName: ModelConstants.MyceliumProfileName })
            {
                return true;
            }

            return property.RedefinedProperty.Any(redefined => QueryHasMyceliumStereotype(redefined, stereotypeName, visited));
        }

        /// <summary>
        /// Recursively collects validated <c>onAction</c> tokens from Enterprise Architect attribute and connector extenders
        /// across <paramref name="property" /> and its <see cref="IProperty.RedefinedProperty" /> chain.
        /// </summary>
        /// <param name="property">The <see cref="IProperty" /> to inspect.</param>
        /// <param name="visited">The set of already visited <see cref="IProperty" /> instances to guard against cycles.</param>
        /// <param name="actions">The list accumulating parsed action tokens.</param>
        /// <exception cref="InvalidOperationException">Thrown when an unsupported <c>onAction</c> token is encountered.</exception>
        private static void CollectManagedOnActions(IProperty property, HashSet<IProperty> visited, List<string> actions)
        {
            if (!visited.Add(property))
            {
                return;
            }

            if (property.Cache?.TryGetExtenders(property, out var attributeExtenders) == true && attributeExtenders != null)
            {
                foreach (var attribute in attributeExtenders.OfType<EnterpriseArchitectAttribute>())
                {
                    AddOnActionTags(attribute.Tags, property, actions);
                }
            }

            if (property.Association is { } association && association.Cache?.TryGetExtenders(association, out var connectorExtenders) == true && connectorExtenders != null)
            {
                var isSourceEnd = property.XmiId != null && property.XmiId.Contains("src", StringComparison.Ordinal);

                foreach (var connector in connectorExtenders.OfType<EnterpriseArchitectConnector>())
                {
                    var connectorEnd = isSourceEnd ? connector.Source : connector.Target;
                    AddOnActionTags(connectorEnd?.Tags, property, actions);
                }
            }

            foreach (var redefined in property.RedefinedProperty)
            {
                CollectManagedOnActions(redefined, visited, actions);
            }
        }

        /// <summary>
        /// Parses and validates <c>onAction</c> tag values from the supplied Enterprise Architect tags.
        /// </summary>
        /// <param name="tags">The Enterprise Architect tags to inspect.</param>
        /// <param name="property">The <see cref="IProperty" /> used in exception messages for invalid tokens.</param>
        /// <param name="actions">The list accumulating parsed action tokens.</param>
        /// <exception cref="InvalidOperationException">Thrown when an unsupported <c>onAction</c> token is encountered.</exception>
        private static void AddOnActionTags(IEnumerable<EnterpriseArchitectTag> tags, IProperty property, List<string> actions)
        {
            if (tags == null)
            {
                return;
            }

            foreach (var tag in tags)
            {
                if (!string.Equals(tag.Name, ModelConstants.OnActionTaggedValueName, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(tag.Value))
                {
                    continue;
                }

                var tokens = tag.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                foreach (var token in tokens)
                {
                    if (!string.Equals(token, ModelConstants.OnCreateAction, StringComparison.Ordinal) && !string.Equals(token, ModelConstants.OnUpdateAction, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException($"Unsupported {ModelConstants.OnActionTaggedValueName} value '{token}' on property '{property.Name}' (XmiId: '{property.XmiId}').");
                    }

                    actions.Add(token);
                }
            }
        }
    }
}
