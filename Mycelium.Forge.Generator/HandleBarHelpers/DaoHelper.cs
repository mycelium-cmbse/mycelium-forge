// ------------------------------------------------------------------------------------------------
// <copyright file="DaoHelper.cs" company="Starion Group S.A.">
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
    using uml4net.CommonStructure;
    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;

    /// <summary>
    /// A Handlebars block helper for Data Access Object (DAO) code generation.
    /// </summary>
    public static class DaoHelper
    {
        /// <summary>
        /// Registers the DAO Handlebars helpers with the specified Handlebars context.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> context.</param>
        public static void RegisterDaoHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Dao.CreateAsyncWriteValueTypeAndSingleReferenceProperties", CreateAsyncWriteValueTypeAndSingleReferenceProperties);
            handlebars.RegisterHelper("Dao.CreateAsyncWriteCommandParameters", CreateAsyncWriteCommandParameters);
            handlebars.RegisterHelper("Dao.CreateAsyncAppendMultiReferencePropertiesToSqlBuilder", CreateAsyncAppendMultiReferencePropertiesToSqlBuilder);
            handlebars.RegisterHelper("Dao.UpdateAsyncWriteValueTypeAndSingleReferenceProperties", UpdateAsyncWriteValueTypeAndSingleReferenceProperties);
            handlebars.RegisterHelper("Dao.UpdateAsyncWriteCommandParameters", UpdateAsyncWriteCommandParameters);
            handlebars.RegisterHelper("Dao.UpdateAsyncAppendMultiReferencePropertiesToSqlBuilder", UpdateAsyncAppendMultiReferencePropertiesToSqlBuilder);
            handlebars.RegisterHelper("Dao.ReadAsyncWriteReadSQL", ReadAsyncWriteReadSql);
            handlebars.RegisterHelper("Dao.WriteMapToDto", WriteMapToDto);
            handlebars.RegisterHelper("Dao.ToSnakeCase", WriteSnakeCase);
        }

        /// <summary>
        /// Converts the single string argument to snake_case.
        /// </summary>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        /// <returns>The snake_case representation of the argument.</returns>
        private static object WriteSnakeCase(Context context, Arguments arguments)
        {
            return arguments.QuerySingle<string>("Dao.ToSnakeCase").ToSnakeCase();
        }

        /// <summary>
        /// Writes the INSERT statements for the root Thing and superclass tables for <c>CreateAsync</c>.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void CreateAsyncWriteValueTypeAndSingleReferenceProperties(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Dao.CreateAsyncWriteValueTypeAndSingleReferenceProperties");

            var valueTypeAndSingleReferenceProperties = new StringBuilder();

            valueTypeAndSingleReferenceProperties.AppendLine("                -- Thing");
            valueTypeAndSingleReferenceProperties.AppendLine("                INSERT INTO forge.thing (id, class_kind, data)");
            valueTypeAndSingleReferenceProperties.AppendLine($"                VALUES (@id, @classKind, {BuildDataJsonbExpression(@class)});");

            var allSuperClassesThatDeriveFromThing = @class.QuerySuperClassesDerivingFromThing();

            foreach (var thingDerivedClass in allSuperClassesThatDeriveFromThing)
            {
                var sqlColumns = new StringBuilder("id");
                var sqlParameters = new StringBuilder("@id");

                var singleReferenceProperties = thingDerivedClass
                    .QuerySqlSingleReferenceProperties()
                    .Distinct()
                    .ToList();

                foreach (var singleReferenceProperty in singleReferenceProperties)
                {
                    sqlColumns.Append($", {singleReferenceProperty.QuerySqlAttributeName()}");
                    sqlParameters.Append($", @{QuerySqlParameterName(thingDerivedClass, singleReferenceProperty, @class)}");
                }

                valueTypeAndSingleReferenceProperties.AppendLine();
                valueTypeAndSingleReferenceProperties.AppendLine($"                -- {thingDerivedClass.Name}");
                valueTypeAndSingleReferenceProperties.AppendLine($"                INSERT INTO forge.{thingDerivedClass.QuerySqlTableName()} ({sqlColumns})");
                valueTypeAndSingleReferenceProperties.AppendLine($"                VALUES ({sqlParameters});");
            }

            writer.WriteSafeString(valueTypeAndSingleReferenceProperties);
        }

        /// <summary>
        /// Writes NpgsqlCommand parameter bindings for single reference properties during <c>CreateAsync</c>.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void CreateAsyncWriteCommandParameters(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Dao.CreateAsyncWriteCommandParameters");
            WriteCommandParameters(writer, @class, false);
        }

        /// <summary>
        /// Writes NpgsqlCommand parameter bindings for mutable single reference properties during <c>UpdateAsync</c>.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void UpdateAsyncWriteCommandParameters(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Dao.UpdateAsyncWriteCommandParameters");
            WriteCommandParameters(writer, @class, true);
        }

        /// <summary>
        /// Writes NpgsqlCommand parameter bindings for single reference properties, optionally omitting <c>OnCreate</c>-only
        /// properties.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="class">The concrete UML <see cref="IClass" /> being persisted.</param>
        /// <param name="excludeOnCreateOnly">Whether to exclude <c>OnCreate</c>-only managed foreign-key properties.</param>
        private static void WriteCommandParameters(EncodedTextWriter writer, IClass @class, bool excludeOnCreateOnly)
        {
            var allSuperClassesThatDeriveFromThing = @class.QuerySuperClassesDerivingFromThing();
            var commandParametersToWrite = new StringBuilder();
            var dtoName = @class.Name.LowerCaseFirstLetter();

            foreach (var thingDerivedClass in allSuperClassesThatDeriveFromThing)
            {
                var singleReferenceProperties = thingDerivedClass.QuerySqlSingleReferenceProperties().Where(property => !excludeOnCreateOnly || !property.QueryIsManagedOnCreateOnly()).Distinct().ToList();

                foreach (var singleReferenceProperty in singleReferenceProperties)
                {
                    var parameterName = QuerySqlParameterName(thingDerivedClass, singleReferenceProperty, @class);
                    var dtoAccess = QueryDtoPropertyAccess(dtoName, singleReferenceProperty, @class);

                    if (singleReferenceProperty.QueryIsNullable())
                    {
                        commandParametersToWrite.AppendLine($"                command.Parameters.Add(new NpgsqlParameter(\"@{parameterName}\", NpgsqlDbType.Uuid) {{ Value = (object){dtoAccess} ?? DBNull.Value }});");
                    }
                    else
                    {
                        commandParametersToWrite.AppendLine($"                command.Parameters.Add(new NpgsqlParameter(\"@{parameterName}\", NpgsqlDbType.Uuid) {{ Value = {dtoAccess} }});");
                    }
                }
            }

            if (commandParametersToWrite.Length > 0)
            {
                writer.WriteSafeString("\r\n");
                writer.WriteSafeString(commandParametersToWrite.ToString().TrimEnd());
            }
        }

        /// <summary>
        /// Appends multi-reference property INSERT statements to the SQL builder in <c>CreateAsync</c>.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void CreateAsyncAppendMultiReferencePropertiesToSqlBuilder(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Dao.CreateAsyncAppendMultiReferencePropertiesToSqlBuilder");

            var allSuperClassesThatDeriveFromThing = @class.QuerySuperClassesDerivingFromThing();
            var result = new StringBuilder();
            var dtoName = @class.Name.LowerCaseFirstLetter();

            foreach (var thingDerivedClass in allSuperClassesThatDeriveFromThing)
            {
                var properties = thingDerivedClass.QueryManyToManyProperties();

                if (properties.Count == 0)
                {
                    continue;
                }

                result.AppendLine($"                // {thingDerivedClass.Name} Multi Reference Properties");

                foreach (var property in properties)
                {
                    var variablePrefix = QueryMultiReferenceVariablePrefix(thingDerivedClass, property, @class);
                    var dtoAccess = QueryDtoPropertyAccess(dtoName, property, @class);
                    var manyToManyTableName = property.QueryManyToManyTableName();
                    var sourcePropertyName = property.QueryManyToManySourcePropertyName();
                    var targetPropertyName = property.QueryManyToManyTargetPropertyName();

                    result.AppendLine($"                var {variablePrefix}Counter = 0;");
                    result.AppendLine();
                    result.AppendLine($"                foreach (var item in {dtoAccess})");
                    result.AppendLine("                {");
                    result.AppendLine($"                    sqlBuilder.AppendLine(\"INSERT INTO forge.{manyToManyTableName}({sourcePropertyName},{targetPropertyName})\");");
                    result.AppendLine($"                    sqlBuilder.AppendLine($\"VALUES (@id, @{variablePrefix}{{{variablePrefix}Counter}});\");");
                    result.AppendLine("                    sqlBuilder.AppendLine(\"\");");
                    result.AppendLine();
                    result.AppendLine($"                    command.Parameters.Add(new NpgsqlParameter($\"@{variablePrefix}{{{variablePrefix}Counter}}\", NpgsqlDbType.Uuid) {{ Value = item }});");
                    result.AppendLine($"                    {variablePrefix}Counter++;");
                    result.AppendLine("                }");
                    result.AppendLine();
                }
            }

            if (result.Length > 0)
            {
                writer.WriteSafeString(ModelConstants.DoubleNewLine);
                writer.WriteSafeString(result.ToString().TrimEnd());
            }
        }

        /// <summary>
        /// Writes UPDATE statements for the root Thing and superclass tables for <c>UpdateAsync</c>.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void UpdateAsyncWriteValueTypeAndSingleReferenceProperties(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Dao.UpdateAsyncWriteValueTypeAndSingleReferenceProperties");

            var valueTypeAndSingleReferenceProperties = new StringBuilder();

            valueTypeAndSingleReferenceProperties.AppendLine("                -- Thing");
            valueTypeAndSingleReferenceProperties.AppendLine($"                UPDATE forge.thing SET data = {BuildDataJsonbExpression(@class)} WHERE id = @id;");

            var allSuperClassesThatDeriveFromThing = @class.QuerySuperClassesDerivingFromThing();

            foreach (var thingDerivedClass in allSuperClassesThatDeriveFromThing)
            {
                // OnCreate-only foreign key columns (APIKey.owner, OrganizationInvitation.owner, PackageInvitation.owner) are intentionally omitted on UPDATE to preserve creation-time ownership.
                var singleReferenceProperties = thingDerivedClass.QuerySqlSingleReferenceProperties().Where(property => !property.QueryIsManagedOnCreateOnly()).Distinct().ToList();

                var sqlSetters = singleReferenceProperties
                    .Select(property => $"{property.QuerySqlAttributeName()} = @{QuerySqlParameterName(thingDerivedClass, property, @class)}")
                    .ToList();

                if (sqlSetters.Count != 0)
                {
                    valueTypeAndSingleReferenceProperties.AppendLine();
                    valueTypeAndSingleReferenceProperties.AppendLine($"                -- {thingDerivedClass.Name}");
                    valueTypeAndSingleReferenceProperties.AppendLine($"                UPDATE forge.{thingDerivedClass.QuerySqlTableName()}");
                    valueTypeAndSingleReferenceProperties.Append("                SET");

                    for (var i = 0; i < sqlSetters.Count; i++)
                    {
                        valueTypeAndSingleReferenceProperties.AppendLine();
                        valueTypeAndSingleReferenceProperties.Append($"                    {sqlSetters[i]}{(i < sqlSetters.Count - 1 ? "," : string.Empty)}");
                    }

                    valueTypeAndSingleReferenceProperties.AppendLine();
                    valueTypeAndSingleReferenceProperties.AppendLine("                WHERE id = @id;");
                }
            }

            writer.WriteSafeString(valueTypeAndSingleReferenceProperties);
        }

        /// <summary>
        /// Appends multi-reference property MERGE/DELETE statements to the SQL builder in <c>UpdateAsync</c>.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void UpdateAsyncAppendMultiReferencePropertiesToSqlBuilder(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Dao.UpdateAsyncAppendMultiReferencePropertiesToSqlBuilder");

            var allSuperClassesThatDeriveFromThing = @class.QuerySuperClassesDerivingFromThing();
            var result = new StringBuilder();
            var dtoName = @class.Name.LowerCaseFirstLetter();

            foreach (var thingDerivedClass in allSuperClassesThatDeriveFromThing)
            {
                var properties = thingDerivedClass.QueryManyToManyProperties();

                if (properties.Count == 0)
                {
                    continue;
                }

                result.AppendLine($"                // {thingDerivedClass.Name} Multi Reference Properties");

                foreach (var property in properties)
                {
                    var parameterName = QueryMultiReferenceVariablePrefix(thingDerivedClass, property, @class);
                    var dtoAccess = QueryDtoPropertyAccess(dtoName, property, @class);
                    var manyToManyTableName = property.QueryManyToManyTableName();
                    var sourcePropertyName = property.QueryManyToManySourcePropertyName();
                    var targetPropertyName = property.QueryManyToManyTargetPropertyName();

                    result.AppendLine();
                    result.AppendLine("                sqlBuilder.AppendLine(");
                    result.AppendLine("                \"\"\"");
                    result.AppendLine($"                WITH wanted_{manyToManyTableName} AS (");
                    result.AppendLine($"                    SELECT @id AS {sourcePropertyName}, unnest(@{parameterName}::uuid[]) AS {targetPropertyName}");
                    result.AppendLine("                )");
                    result.AppendLine($"                MERGE INTO forge.{manyToManyTableName} current_{manyToManyTableName}");
                    result.AppendLine($"                    USING wanted_{manyToManyTableName}");
                    result.AppendLine($"                    ON current_{manyToManyTableName}.{sourcePropertyName} = wanted_{manyToManyTableName}.{sourcePropertyName} AND current_{manyToManyTableName}.{targetPropertyName} = wanted_{manyToManyTableName}.{targetPropertyName}");
                    result.AppendLine("                WHEN NOT MATCHED THEN");
                    result.AppendLine($"                    INSERT ({sourcePropertyName}, {targetPropertyName})");
                    result.AppendLine($"                        VALUES (wanted_{manyToManyTableName}.{sourcePropertyName}, wanted_{manyToManyTableName}.{targetPropertyName});");
                    result.AppendLine();
                    result.AppendLine($"                DELETE FROM forge.{manyToManyTableName}");
                    result.AppendLine($"                    WHERE  {sourcePropertyName} = @id");
                    result.AppendLine($"                      AND  {targetPropertyName} NOT IN (SELECT unnest(@{parameterName}::uuid[]));");
                    result.AppendLine("                \"\"\");");
                    result.AppendLine();
                    result.AppendLine($"                command.Parameters.Add(new NpgsqlParameter(\"@{parameterName}\", (NpgsqlDbType)((int)NpgsqlDbType.Array | (int)NpgsqlDbType.Uuid)) {{ Value = ({dtoAccess} ?? []).ToArray() }});");
                }
            }

            if (result.Length > 0)
            {
                writer.WriteSafeString(ModelConstants.DoubleNewLine);
                writer.WriteSafeString(result.ToString().TrimEnd());
            }
        }

        /// <summary>
        /// Generates the SELECT query SQL for <c>ReadAsync</c>.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void ReadAsyncWriteReadSql(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Dao.ReadAsyncWriteReadSQL");

            var hierarchyClasses = @class.QueryThingHierarchyClasses();
            var sql = new StringBuilder();

            var valueProperties = hierarchyClasses
                .SelectMany(x => x.QueryAllProperties())
                .Distinct()
                .Where(x => x.QueryIsDataType())
                .Where(x => !x.IsDerived && !x.IsDerivedUnion && !x.IsThingAttribute() && !x.TryQueryRedefinedByProperty(@class, out _))
                .OrderBy(x => x.Name)
                .ToList();

            var referenceProperties = hierarchyClasses
                .SelectMany(x => x.QueryPropertiesThatAreOwnedAndUsableAndInheritedFromDirectNonDerivesFromClasses(ModelConstants.ThingName).Union(x.QueryOppositeCompositeProperties()))
                .Distinct()
                .Where(x => !x.QueryIsDataType())
                .Where(x => !x.QueryIsManyToMany())
                .Where(x => !x.TryQueryRedefinedByProperty(@class, out _))
                .Where(x => x.Type is IClass targetClass && (targetClass.HasThingClass() || targetClass.IsThingClass()))
                .OrderBy(x => x.Name)
                .ToList();

            var manyToManyReferenceProperties = hierarchyClasses
                .SelectMany(x => x.QueryPropertiesThatAreOwnedAndUsableAndInheritedFromDirectNonDerivesFromClasses(ModelConstants.ThingName))
                .Distinct()
                .Where(x => !x.QueryIsDataType())
                .Where(x => x.QueryIsManyToMany())
                .Where(x => !x.TryQueryRedefinedByProperty(@class, out _))
                .OrderBy(x => x.Name)
                .ToList();

            sql.AppendLine("                    -- READ Thing");
            sql.AppendLine("                    SELECT");
            sql.AppendLine("                       thing.id AS id,");
            sql.AppendLine("                       thing.class_kind AS class_kind,");

            AppendValueColumns(sql, valueProperties);
            AppendReferenceColumns(sql, referenceProperties, hierarchyClasses);
            AppendManyToManyColumns(sql, manyToManyReferenceProperties);

            var lastCommaIndex = sql.ToString().LastIndexOf(',');

            if (lastCommaIndex >= 0)
            {
                sql.Remove(lastCommaIndex, 1);
            }

            sql.AppendLine("                    FROM forge.thing AS thing");

            AppendJoins(sql, hierarchyClasses);
            AppendLateralJoins(sql, referenceProperties, manyToManyReferenceProperties, @class);

            sql.AppendLine();
            sql.Append($"                    WHERE {@class.QuerySqlTableName()}.id = ANY(@include)");

            writer.WriteSafeString(sql);
        }

        /// <summary>
        /// Appends value column selections from JSONB data to the SQL SELECT statement.
        /// </summary>
        /// <param name="sql">The <see cref="StringBuilder" /> for SQL generation.</param>
        /// <param name="valueProperties">The list of value type properties.</param>
        private static void AppendValueColumns(StringBuilder sql, IEnumerable<IProperty> valueProperties)
        {
            foreach (var property in valueProperties)
            {
                var suffix = property.QueryJsonbSelectDataTypeSuffix();
                var propertyName = property.Name.LowerCaseFirstLetter();

                if (property.Type?.Name is "UnlimitedNatural" or "String")
                {
                    suffix = string.Empty;
                }

                sql.AppendLine($"                       (thing.data->>'{propertyName}'){suffix} AS {property.QuerySqlAttributeName()},");
            }
        }

        /// <summary>
        /// Appends single and composite reference column selections to the SQL SELECT statement.
        /// </summary>
        /// <param name="sql">The <see cref="StringBuilder" /> for SQL generation.</param>
        /// <param name="referenceProperties">The list of reference properties.</param>
        /// <param name="hierarchyClasses">The list of classes in the Thing hierarchy.</param>
        private static void AppendReferenceColumns(StringBuilder sql, IEnumerable<IProperty> referenceProperties, IEnumerable<IClass> hierarchyClasses)
        {
            var hierarchyClassesList = hierarchyClasses.ToList();

            foreach (var property in referenceProperties)
            {
                var propertyName = property.QuerySqlAttributeName();

                var ownerClass = hierarchyClassesList
                    .FirstOrDefault(c => c.QueryPropertiesThatAreOwnedAndUsableAndInheritedFromDirectNonDerivesFromClasses(ModelConstants.ThingName).Contains(property) || c.QueryOppositeCompositeProperties().Contains(property));

                var ownerName = (ownerClass?.Name ?? (property.Owner as INamedElement)?.Name ?? property.Namespace?.Name ?? string.Empty).ToSnakeCase();

                if (property.QueryIsEnumerable())
                {
                    sql.AppendLine($"                       COALESCE({ownerName}_{propertyName}.{propertyName},'{{}}'::uuid[]) AS {propertyName},");
                }
                else if (property.IsComposite)
                {
                    sql.AppendLine($"                       {ownerName}_{propertyName}.{propertyName}::uuid AS {propertyName},");
                }
                else
                {
                    sql.AppendLine($"                       {ownerName}.{propertyName} AS {propertyName},");
                }
            }
        }

        /// <summary>
        /// Appends many-to-many reference column selections to the SQL SELECT statement.
        /// </summary>
        /// <param name="sql">The <see cref="StringBuilder" /> for SQL generation.</param>
        /// <param name="manyToManyReferenceProperties">The list of many-to-many reference properties.</param>
        private static void AppendManyToManyColumns(StringBuilder sql, IEnumerable<IProperty> manyToManyReferenceProperties)
        {
            foreach (var property in manyToManyReferenceProperties)
            {
                var propertyName = property.QuerySqlAttributeName();
                sql.AppendLine($"                       COALESCE({property.QueryManyToManyTableName()}.{propertyName},'{{}}'::uuid[]) AS {propertyName},");
            }
        }

        /// <summary>
        /// Appends INNER JOIN statements for superclasses in the Thing hierarchy to the SQL query.
        /// </summary>
        /// <param name="sql">The <see cref="StringBuilder" /> for SQL generation.</param>
        /// <param name="hierarchyClasses">The list of classes in the Thing hierarchy.</param>
        private static void AppendJoins(StringBuilder sql, IEnumerable<IClass> hierarchyClasses)
        {
            foreach (var usedClassName in hierarchyClasses
                         .Where(x => !x.IsThingClass())
                         .Select(x => x.QuerySqlTableName()))
            {
                sql.AppendLine();
                sql.AppendLine($"                    -- READ {usedClassName}");
                sql.AppendLine($"                    INNER JOIN forge.{usedClassName} AS {usedClassName}");
                sql.AppendLine($"                            ON {usedClassName}.id = thing.id");
            }
        }

        /// <summary>
        /// Appends LEFT JOIN LATERAL subqueries for reference collections and many-to-many tables.
        /// </summary>
        /// <param name="sql">The <see cref="StringBuilder" /> for SQL generation.</param>
        /// <param name="referenceProperties">The list of reference properties.</param>
        /// <param name="manyToManyReferenceProperties">The list of many-to-many properties.</param>
        /// <param name="class">The current subject class.</param>
        private static void AppendLateralJoins(StringBuilder sql, IEnumerable<IProperty> referenceProperties, IEnumerable<IProperty> manyToManyReferenceProperties, IClass @class)
        {
            foreach (var property in referenceProperties)
            {
                var propName = property.QuerySqlAttributeName();
                var ownerName = ((property.Owner as INamedElement)?.Name ?? property.Namespace?.Name ?? string.Empty).ToSnakeCase();
                var typeName = (property.Type?.Name ?? string.Empty).ToSnakeCase();
                var oppositeName = property.Opposite?.QuerySqlAttributeName() ?? "owner";

                if (property.QueryIsEnumerable())
                {
                    sql.AppendLine();
                    sql.AppendLine($"                    -- READ {ownerName}.{propName}");
                    sql.AppendLine("                    LEFT JOIN LATERAL(");
                    sql.AppendLine("                        SELECT");
                    sql.AppendLine($"                            COALESCE(array_agg({typeName}.id::uuid), '{{}}'::uuid[]) AS {propName}");
                    sql.AppendLine($"                        FROM forge.{typeName} AS {typeName}");
                    sql.AppendLine($"                        WHERE {typeName}.{oppositeName} = {ownerName}.id");
                    sql.AppendLine($"                    ) AS {ownerName}_{propName} ON true");
                }
                else if (property.IsComposite)
                {
                    sql.AppendLine();
                    sql.AppendLine($"                    -- READ {ownerName}.{propName}");
                    sql.AppendLine("                    LEFT JOIN LATERAL(");
                    sql.AppendLine("                        SELECT");
                    sql.AppendLine($"                            {typeName}.id::uuid AS {propName}");
                    sql.AppendLine($"                        FROM forge.{typeName} AS {typeName}");
                    sql.AppendLine($"                        WHERE {typeName}.{oppositeName} = {ownerName}.id");
                    sql.AppendLine($"                    ) AS {ownerName}_{propName} ON true");
                }
            }

            foreach (var property in manyToManyReferenceProperties)
            {
                var manyToManyTableName = property.QueryManyToManyTableName();
                var propName = property.QuerySqlAttributeName();
                var ownerName = ((property.Owner as INamedElement)?.Name ?? property.Namespace?.Name ?? string.Empty).ToSnakeCase();

                sql.AppendLine();
                sql.AppendLine($"                    -- READ {ownerName}.{propName}");
                sql.AppendLine("                    LEFT JOIN LATERAL(");
                sql.AppendLine("                        SELECT");
                sql.AppendLine($"                                {manyToManyTableName}.{property.QueryManyToManySourcePropertyName()} AS id,");
                sql.AppendLine("                           COALESCE(");
                sql.AppendLine($"                               array_agg({manyToManyTableName}.{property.QueryManyToManyTargetPropertyName()}::uuid), '{{}}'::uuid[]");
                sql.AppendLine($"                           ) AS {propName}");
                sql.AppendLine($"                       FROM forge.{manyToManyTableName} AS {manyToManyTableName}");
                sql.AppendLine($"                       WHERE {manyToManyTableName}.{property.QueryManyToManySourcePropertyName()} = {@class.QuerySqlTableName()}.id");
                sql.AppendLine("                       GROUP BY 1");
                sql.AppendLine($"                    ) AS {manyToManyTableName} ON true");
            }
        }

        /// <summary>
        /// Writes DTO property mappings from the DataReader into the object initializer of <c>MapToDto</c>.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void WriteMapToDto(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Dao.WriteMapToDto");

            var hierarchyClasses = @class.QueryThingHierarchyClasses();

            var allProperties = hierarchyClasses
                .SelectMany(x => x.QueryPropertiesThatAreOwnedAndUsableAndInheritedFromDirectNonDerivesFromClasses(ModelConstants.ThingName).Union(x.QueryOppositeCompositeProperties()))
                .Distinct()
                .Where(x => !x.IsDerived && !x.IsDerivedUnion && !x.IsThingAttribute() && !x.TryQueryRedefinedByProperty(@class, out _))
                .Where(x => x.QueryIsDataType() || x.QueryIsManyToMany() || (x.Type is IClass targetClass && (targetClass.HasThingClass() || targetClass.IsThingClass())))
                .OrderBy(x => x.Name)
                .ToList();

            var mapBuilder = new StringBuilder();

            if (allProperties.Count > 0)
            {
                mapBuilder.AppendLine(",");
            }

            for (var i = 0; i < allProperties.Count; i++)
            {
                var property = allProperties[i];
                var isLast = i == allProperties.Count - 1;
                var comma = isLast ? string.Empty : ",";

                mapBuilder.Append(FormatDtoPropertyMapping(property, comma));

                if (!isLast)
                {
                    mapBuilder.AppendLine();
                }
            }

            writer.WriteSafeString(mapBuilder);
        }

        /// <summary>
        /// Formats the mapping line for a single DTO property from the data reader.
        /// </summary>
        /// <param name="property">The property to map.</param>
        /// <param name="comma">The trailing comma if not the last property.</param>
        /// <returns>The formatted mapping code string.</returns>
        private static string FormatDtoPropertyMapping(IProperty property, string comma)
        {
            var propName = property.QuerySqlAttributeName();
            var propCSharpName = property.Name.CapitalizeFirstLetter();

            if (!property.QueryIsDataType())
            {
                return FormatReferencePropertyMapping(property, propName, propCSharpName, comma);
            }

            return FormatDataTypePropertyMapping(property, propName, propCSharpName, comma);
        }

        /// <summary>
        /// Formats the mapping line for an entity reference property.
        /// </summary>
        /// <param name="property">The reference property.</param>
        /// <param name="propName">The snake_case SQL column name.</param>
        /// <param name="propCSharpName">The PascalCase property name.</param>
        /// <param name="comma">The trailing comma if not the last property.</param>
        /// <returns>The formatted mapping code string.</returns>
        private static string FormatReferencePropertyMapping(IProperty property, string propName, string propCSharpName, string comma)
        {
            if (property.QueryIsEnumerable())
            {
                return $"                {propCSharpName} = [.. (Guid[])reader[\"{propName}\"]]{comma}";
            }

            if (property.QueryIsNullable())
            {
                return $"                {propCSharpName} = reader[\"{propName}\"] is DBNull ? null : (Guid)reader[\"{propName}\"]{comma}";
            }

            if (property.IsComposite)
            {
                return $"                {propCSharpName} = reader[\"{propName}\"] is DBNull ? Guid.Empty : (Guid)reader[\"{propName}\"]{comma}";
            }

            return $"                {propCSharpName} = (Guid)reader[\"{propName}\"]{comma}";
        }

        /// <summary>
        /// Formats the mapping line for a value/data type property.
        /// </summary>
        /// <param name="property">The data type property.</param>
        /// <param name="propName">The snake_case SQL column name.</param>
        /// <param name="propCSharpName">The PascalCase property name.</param>
        /// <param name="comma">The trailing comma if not the last property.</param>
        /// <returns>The formatted mapping code string.</returns>
        private static string FormatDataTypePropertyMapping(IProperty property, string propName, string propCSharpName, string comma)
        {
            if (property.QueryIsNullable())
            {
                return $"                {propCSharpName} = reader[\"{propName}\"] is DBNull ? null : {property.QueryReadConversion()}{comma}";
            }

            return $"                {propCSharpName} = {property.QueryReadConversion()}{comma}";
        }

        /// <summary>
        /// Builds the SQL expression for the JSONB <c>data</c> parameter, stripping reference property keys when present.
        /// </summary>
        /// <param name="class">The UML class for which the SQL expression is generated.</param>
        /// <returns>The SQL expression for the <c>data</c> column.</returns>
        private static string BuildDataJsonbExpression(IClass @class)
        {
            // Database-managed timestamps are owned by the thing timestamp triggers, so they are never written from the DTO.
            var referencePropertyNames = @class.QueryDtoClassProperties()
                .Where(x => !x.IsDerived &&
                            !x.IsDerivedUnion &&
                            !x.Name.Equals(PropertyNames.Id, StringComparison.OrdinalIgnoreCase) &&
                            !x.TryQueryRedefinedByProperty(@class, out _) &&
                            !x.QueryIsDataType()).Select(x => x.Name)
                .Concat(@class.QueryDatabaseManagedTimestampProperties().Select(x => x.Name))
                .Select(x => $"'{x.LowerCaseFirstLetter()}'")
                .Distinct()
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToList();

            return $"@data - ARRAY[{string.Join(", ", referencePropertyNames)}]";
        }

        /// <summary>
        /// Computes the SQL parameter name for a single-reference property, qualifying with the table name when the property is
        /// redefined on <paramref name="targetClass" />.
        /// </summary>
        /// <param name="tableClass">The superclass owning the SQL table.</param>
        /// <param name="property">The single-reference <see cref="IProperty" />.</param>
        /// <param name="targetClass">The concrete <see cref="IClass" /> being persisted.</param>
        /// <returns>The SQL parameter name without leading <c>@</c>.</returns>
        private static string QuerySqlParameterName(IClass tableClass, IProperty property, IClass targetClass)
        {
            var attributeName = property.QuerySqlAttributeName();

            return property.TryQueryRedefinedByProperty(targetClass, out _) ? $"{tableClass.QuerySqlTableName()}_{attributeName}" : attributeName;
        }

        /// <summary>
        /// Computes the camelCase variable and SQL parameter prefix for a multi-reference property, qualifying with the table
        /// class name when the property is redefined on <paramref name="targetClass" />.
        /// </summary>
        /// <param name="tableClass">The superclass owning the many-to-many relationship.</param>
        /// <param name="property">The multi-reference <see cref="IProperty" />.</param>
        /// <param name="targetClass">The concrete <see cref="IClass" /> being persisted.</param>
        /// <returns>The camelCase identifier prefix.</returns>
        private static string QueryMultiReferenceVariablePrefix(IClass tableClass, IProperty property, IClass targetClass)
        {
            return property.TryQueryRedefinedByProperty(targetClass, out _) ? $"{tableClass.Name.LowerCaseFirstLetter()}{property.Name.CapitalizeFirstLetter()}" : property.Name.LowerCaseFirstLetter();
        }

        /// <summary>
        /// Builds the C# property access expression on the DTO parameter, casting to the declaring interface when the property is
        /// redefined on <paramref name="targetClass" />.
        /// </summary>
        /// <param name="dtoName">The DTO variable name.</param>
        /// <param name="property">The <see cref="IProperty" /> to access.</param>
        /// <param name="targetClass">The concrete <see cref="IClass" /> being persisted.</param>
        /// <returns>The C# property access expression.</returns>
        private static string QueryDtoPropertyAccess(string dtoName, IProperty property, IClass targetClass)
        {
            var propertyName = property.Name.CapitalizeFirstLetter();

            return property.TryQueryRedefinedByProperty(targetClass, out _) ? $"((I{property.QueryDeclaringClass().Name}){dtoName}).{propertyName}" : $"{dtoName}.{propertyName}";
        }
    }
}
