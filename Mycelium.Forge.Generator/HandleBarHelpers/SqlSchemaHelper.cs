// ------------------------------------------------------------------------------------------------
// <copyright file="SqlSchemaHelper.cs" company="Starion Group S.A.">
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

    using Mycelium.Forge.Generator.Extensions;

    using uml4net.Classification;
    using uml4net.CommonStructure;
    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;

    /// <summary>
    /// A Handlebars block helper for the SQL schema generation.
    /// </summary>
    public static class SqlSchemaHelper
    {
        /// <summary>
        /// Registers the SQL schema Handlebars helpers.
        /// </summary>
        /// <param name="handlebars">The <see cref="IHandlebars" /> context with which the helpers need to be registered.</param>
        public static void RegisterSqlSchemaHelpers(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Forge.SQL.WriteBasicTableDefinitions", WriteBasicTableDefinitions);
            handlebars.RegisterHelper("Forge.SQL.WriteBasicTableThingConstraints", WriteBasicTableThingConstraints);
            handlebars.RegisterHelper("Forge.SQL.WriteManyToManyTableDefinitionsAndConstraints", WriteManyToManyTableDefinitionsAndConstraints);
            handlebars.RegisterHelper("Forge.SQL.WriteNormalReferenceConstraints", WriteNormalReferenceConstraints);
            handlebars.RegisterHelper("Forge.SQL.WriteIndexableValuePropertyIndexes", WriteIndexableValuePropertyIndexes);
            handlebars.RegisterHelper("Forge.SQL.WriteThingTimestampTriggers", WriteThingTimestampTriggers);
            handlebars.RegisterHelper("Forge.SQL.DeleteBaseTableTriggerFunctions", DeleteBaseTableTriggerFunctions);
            handlebars.RegisterHelper("Forge.SQL.WriteBasicTableThingDeleteTriggers", WriteBasicTableThingDeleteTriggers);
            handlebars.RegisterHelper("Forge.SQL.WriteBaseTableDeleteTriggers", WriteBaseTableDeleteTriggers);
        }

        /// <summary>
        /// Writes basic table definitions for an <see cref="IClass" />.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void WriteBasicTableDefinitions(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Forge.SQL.WriteBasicTableDefinitions");

            if (@class.IsThingClass())
            {
                return;
            }

            var stringBuilder = new StringBuilder();

            stringBuilder.AppendLine($"CREATE TABLE forge.{@class.QuerySqlTableName()} (");
            stringBuilder.AppendLine("    id uuid NOT NULL,");

            foreach (var property in @class.QuerySqlSingleReferenceProperties())
            {
                // Preserves property UML multiplicity nullability without overriding non-owned composite properties
                var isNullable = property.QueryIsNullable();
                stringBuilder.AppendLine($"    {property.QuerySqlAttributeName()} {property.QuerySqlTypeName()}{(isNullable ? "" : " NOT NULL")},");
            }

            stringBuilder.AppendLine("    PRIMARY KEY (id)");
            stringBuilder.AppendLine(");");
            stringBuilder.AppendLine();
            stringBuilder.AppendLine($"ALTER TABLE forge.{@class.QuerySqlTableName()} SET (autovacuum_vacuum_scale_factor = 0.0);");
            stringBuilder.AppendLine($"ALTER TABLE forge.{@class.QuerySqlTableName()} SET (autovacuum_vacuum_threshold = 2500);");
            stringBuilder.AppendLine($"ALTER TABLE forge.{@class.QuerySqlTableName()} SET (autovacuum_analyze_scale_factor = 0.0);");
            stringBuilder.AppendLine($"ALTER TABLE forge.{@class.QuerySqlTableName()} SET (autovacuum_analyze_threshold = 2500);");
            stringBuilder.AppendLine();

            writer.WriteSafeString(stringBuilder);
        }

        /// <summary>
        /// Writes the Thing foreign key constraint for an <see cref="IClass" />.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void WriteBasicTableThingConstraints(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Forge.SQL.WriteBasicTableThingConstraints");

            if (@class.IsThingClass())
            {
                return;
            }

            var stringBuilder = new StringBuilder();
            stringBuilder.AppendLine($"ALTER TABLE forge.{@class.QuerySqlTableName()} ADD CONSTRAINT {@class.QuerySqlTableName()}_thing_fk_source FOREIGN KEY (id) REFERENCES forge.thing (id) ON DELETE CASCADE ON UPDATE CASCADE DEFERRABLE;");

            writer.WriteSafeString(stringBuilder);
        }

        /// <summary>
        /// Writes many-to-many junction table definitions and constraints for an <see cref="IClass" />.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void WriteManyToManyTableDefinitionsAndConstraints(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Forge.SQL.WriteManyToManyTableDefinitionsAndConstraints");

            if (@class.IsThingClass())
            {
                return;
            }

            var stringBuilder = new StringBuilder();
            var ownedManyToManyProperties = @class.QueryOwnedManyToManyProperties();

            foreach (var property in ownedManyToManyProperties)
            {
                var ownerName = (property.Owner as INamedElement)?.Name ?? property.Namespace?.Name ?? string.Empty;
                var tableName = property.QueryManyToManyTableName();
                var sourceColumn = property.QueryManyToManySourcePropertyName();
                var targetColumn = property.QueryManyToManyTargetPropertyName();
                var sourceTable = property.QueryManyToManySourcePropertyTypeName().ToSnakeCase();
                var targetTable = property.QueryManyToManyTargetPropertyTypeName().ToSnakeCase();

                stringBuilder.AppendLine($"CREATE TABLE forge.{tableName} (");
                stringBuilder.AppendLine($"    {sourceColumn} uuid NOT NULL,");
                stringBuilder.AppendLine($"    {targetColumn} uuid NOT NULL,");
                stringBuilder.AppendLine($"    PRIMARY KEY ({sourceColumn}, {targetColumn})");
                stringBuilder.AppendLine(");");
                stringBuilder.AppendLine();
                stringBuilder.AppendLine($"ALTER TABLE forge.{tableName} SET (autovacuum_vacuum_scale_factor = 0.0);");
                stringBuilder.AppendLine($"ALTER TABLE forge.{tableName} SET (autovacuum_vacuum_threshold = 2500);");
                stringBuilder.AppendLine($"ALTER TABLE forge.{tableName} SET (autovacuum_analyze_scale_factor = 0.0);");
                stringBuilder.AppendLine($"ALTER TABLE forge.{tableName} SET (autovacuum_analyze_threshold = 2500);");
                stringBuilder.AppendLine();

                stringBuilder.AppendLine($"ALTER TABLE forge.{tableName} ADD CONSTRAINT {sourceTable}_fk_source FOREIGN KEY ({sourceColumn}) REFERENCES forge.{sourceTable} (id) ON UPDATE CASCADE ON DELETE CASCADE DEFERRABLE;");

                stringBuilder.AppendLine($"CREATE INDEX idx_{ownerName.ToSnakeCase()}_{property.Name.ToSnakeCase()}_{sourceColumn} ON forge.{tableName} ({sourceColumn});");

                stringBuilder.AppendLine($"ALTER TABLE forge.{tableName} ADD CONSTRAINT {targetTable}_fk_target FOREIGN KEY ({targetColumn}) REFERENCES forge.{targetTable} (id) ON UPDATE CASCADE ON DELETE CASCADE DEFERRABLE;");

                stringBuilder.AppendLine($"CREATE INDEX idx_{ownerName.ToSnakeCase()}_{property.Name.ToSnakeCase()}_{targetColumn} ON forge.{tableName} ({targetColumn});");

                stringBuilder.AppendLine();
            }

            writer.WriteSafeString(stringBuilder);
        }

        /// <summary>
        /// Writes normal single reference foreign key constraints and indexes for an <see cref="IClass" />.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void WriteNormalReferenceConstraints(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Forge.SQL.WriteNormalReferenceConstraints");

            if (@class.IsThingClass())
            {
                return;
            }

            var stringBuilder = new StringBuilder();

            foreach (var property in @class.QuerySqlSingleReferenceProperties())
            {
                stringBuilder.AppendLine($"ALTER TABLE forge.{@class.QuerySqlTableName()} ADD CONSTRAINT {@class.QuerySqlTableName()}_{property.QuerySqlAttributeName()}_fk_source FOREIGN KEY ({property.QuerySqlAttributeName()}) REFERENCES forge.{property.QueryTypeName().ToSnakeCase()} (id){(property.Opposite?.IsComposite ?? false ? " ON DELETE CASCADE" : string.Empty)} ON UPDATE CASCADE DEFERRABLE;");

                stringBuilder.AppendLine($"CREATE INDEX idx_{@class.QuerySqlTableName()}_{property.QuerySqlAttributeName()} ON forge.{@class.QuerySqlTableName()} ({property.QuerySqlAttributeName()});");
            }

            writer.WriteSafeString(stringBuilder);
        }

        /// <summary>
        /// Writes indexes for value properties marked as indexable (<see cref="PropertyExtension.QueryIsIndexable" />).
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void WriteIndexableValuePropertyIndexes(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Forge.SQL.WriteIndexableValuePropertyIndexes");

            if (@class.IsThingClass())
            {
                return;
            }

            var uniqueProperties = @class.QueryUniquelyIndexedProperties().ToHashSet();

            var indexableValueProperties = @class.OwnedAttribute.Where(x => !x.IsDerived && !x.IsDerivedUnion && x.QueryIsDataType() && x.QueryIsIndexable()).Union(uniqueProperties).OrderBy(x => x.Name, StringComparer.Ordinal).ToList();

            if (indexableValueProperties.Count == 0)
            {
                return;
            }

            var stringBuilder = new StringBuilder();

            foreach (var property in indexableValueProperties)
            {
                var isUnique = uniqueProperties.Contains(property);
                var whereClause = QueryIndexWhereClause(@class, property, isUnique);

                if (string.IsNullOrEmpty(whereClause))
                {
                    continue;
                }

                var statementPrefix = isUnique ? "CREATE UNIQUE INDEX uq" : "CREATE INDEX idx";
                stringBuilder.AppendLine($"{statementPrefix}_{@class.QuerySqlTableName()}_{property.QuerySqlAttributeName()} ON forge.thing ((data ->> '{property.Name.LowerCaseFirstLetter()}')){whereClause};");
            }

            if (stringBuilder.Length > 0)
            {
                writer.WriteSafeString(stringBuilder);
            }
        }

        /// <summary>
        /// Queries the SQL WHERE clause for an index on <paramref name="property" /> of an <see cref="IClass" /> based on its
        /// concrete classes that do not redefine the property and, for non-unique indexes, are not covered by a subclass unique
        /// index.
        /// </summary>
        /// <param name="class">The subject <see cref="IClass" />.</param>
        /// <param name="property">The indexable <see cref="IProperty" />.</param>
        /// <param name="isUnique">A value indicating whether the index being generated is unique.</param>
        /// <returns>The SQL WHERE clause string, or empty if no concrete classes apply.</returns>
        private static string QueryIndexWhereClause(IClass @class, IProperty property, bool isUnique)
        {
            var concreteClasses = @class.QueryConcreteSubclasses().Where(subclass => !property.TryQueryRedefinedByProperty(subclass, out _) && (isUnique || !HasUniqueIndexOverride(@class, subclass, property))).ToList();

            if (!@class.IsAbstract)
            {
                concreteClasses.Add(@class);
                concreteClasses = concreteClasses.OrderBy(x => x.Name, StringComparer.Ordinal).ToList();
            }

            return concreteClasses.Count switch
            {
                0 => string.Empty,
                1 => $" WHERE class_kind = '{concreteClasses[0].Name}'",
                _ => $" WHERE class_kind IN ('{string.Join("', '", concreteClasses.Select(x => x.Name))}')"
            };
        }

        /// <summary>
        /// Determines whether <paramref name="subclass" /> or any intermediate superclass deriving from
        /// <paramref name="baseClass" /> declares a unique index on <paramref name="property" />.
        /// </summary>
        /// <param name="baseClass">The ancestor <see cref="IClass" /> whose non-unique index is being partitioned.</param>
        /// <param name="subclass">The concrete descendant <see cref="IClass" /> to evaluate.</param>
        /// <param name="property">The indexable <see cref="IProperty" />.</param>
        /// <returns><see langword="true" /> if <paramref name="subclass" /> is covered by a more specific unique index; otherwise, <see langword="false" />.</returns>
        private static bool HasUniqueIndexOverride(IClass baseClass, IClass subclass, IProperty property)
        {
            var candidates = subclass.QueryAllGeneralClassifiers().OfType<IClass>().Where(candidate => candidate != baseClass && candidate.QueryDerivesFrom(baseClass.Name)).Append(subclass).Distinct();

            return candidates.Any(candidate => candidate.QueryUniquelyIndexedProperties().Contains(property));
        }

        /// <summary>
        /// Writes the timestamp trigger functions and triggers for the Thing table based on its database-managed timestamp properties.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void WriteThingTimestampTriggers(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var classes = arguments.QuerySingle<IEnumerable<IClass>>("Forge.SQL.WriteThingTimestampTriggers");
            var thingClass = classes.FirstOrDefault(x => x.IsThingClass());
            var timestampProperties = thingClass?.QueryDatabaseManagedTimestampProperties() ?? [];

            if (timestampProperties.Count == 0)
            {
                return;
            }

            var insertProperties = timestampProperties.Where(property => property.QueryIsManagedOnCreate()).ToList();
            var updateProperties = timestampProperties.Where(property => property.QueryIsManagedOnUpdate()).ToList();

            var stringBuilder = new StringBuilder();
            stringBuilder.AppendLine("-- Timestamp Trigger Functions for Thing Table");

            if (insertProperties.Count > 0)
            {
                var insertPairs = string.Join(", ", insertProperties.Select(property => $"'{property.Name.LowerCaseFirstLetter()}', ts"));

                stringBuilder.AppendLine("CREATE OR REPLACE FUNCTION forge.thing_timestamps_insert()");
                stringBuilder.AppendLine("RETURNS trigger");
                stringBuilder.AppendLine("LANGUAGE plpgsql");
                stringBuilder.AppendLine("AS $$");
                stringBuilder.AppendLine("    DECLARE");
                stringBuilder.AppendLine("        ts text := to_char(transaction_timestamp() AT TIME ZONE 'UTC', 'YYYY-MM-DD\"T\"HH24:MI:SS.US\"Z\"');");
                stringBuilder.AppendLine("    BEGIN");
                stringBuilder.AppendLine();
                stringBuilder.AppendLine("        NEW.data = COALESCE(NEW.data, '{}'::jsonb)");
                stringBuilder.AppendLine($"                || jsonb_build_object({insertPairs});");
                stringBuilder.AppendLine();
                stringBuilder.AppendLine("        RETURN NEW;");
                stringBuilder.AppendLine("    END;");
                stringBuilder.AppendLine("$$;");
                stringBuilder.AppendLine();
            }

            var maxKeyLength = timestampProperties.Max(property => property.Name.LowerCaseFirstLetter().Length);

            var countWord = timestampProperties.Count == 2 ? "both" : "all";

            stringBuilder.AppendLine("CREATE OR REPLACE FUNCTION forge.thing_timestamps_update()");
            stringBuilder.AppendLine("RETURNS trigger");
            stringBuilder.AppendLine("LANGUAGE plpgsql");
            stringBuilder.AppendLine("AS $$");
            stringBuilder.AppendLine("    DECLARE");
            stringBuilder.AppendLine("        ts text := to_char(transaction_timestamp() AT TIME ZONE 'UTC', 'YYYY-MM-DD\"T\"HH24:MI:SS.US\"Z\"');");
            stringBuilder.AppendLine("    BEGIN");
            stringBuilder.AppendLine();
            stringBuilder.AppendLine($"        -- The timestamps are never taken from the payload: {countWord} are restored from the existing row (fallback: now)");
            stringBuilder.AppendLine("        NEW.data = COALESCE(NEW.data, '{}'::jsonb)");
            stringBuilder.AppendLine("                || jsonb_build_object(");

            for (var index = 0; index < timestampProperties.Count; index++)
            {
                var key = timestampProperties[index].Name.LowerCaseFirstLetter();
                var padding = new string(' ', maxKeyLength - key.Length + 1);
                var trailingComma = index < timestampProperties.Count - 1 ? "," : string.Empty;

                stringBuilder.AppendLine($"                       '{key}',{padding}COALESCE(OLD.data ->> '{key}', ts){trailingComma}");
            }

            stringBuilder.AppendLine("                   );");

            if (updateProperties.Count > 0)
            {
                var updateKeyNames = string.Join(", ", updateProperties.Select(property => property.Name.LowerCaseFirstLetter()));
                var updatePairs = string.Join(", ", updateProperties.Select(property => $"'{property.Name.LowerCaseFirstLetter()}', ts"));

                stringBuilder.AppendLine();
                stringBuilder.AppendLine($"        -- {updateKeyNames} is bumped only when the row actually changed (no-op updates keep it)");
                stringBuilder.AppendLine("        IF NEW IS DISTINCT FROM OLD THEN");
                stringBuilder.AppendLine($"            NEW.data = NEW.data || jsonb_build_object({updatePairs});");
                stringBuilder.AppendLine("        END IF;");
            }

            stringBuilder.AppendLine();
            stringBuilder.AppendLine("        RETURN NEW;");
            stringBuilder.AppendLine("    END;");
            stringBuilder.AppendLine("$$;");
            stringBuilder.AppendLine();
            stringBuilder.AppendLine("-- Timestamp Triggers for Thing Table");

            if (insertProperties.Count > 0)
            {
                stringBuilder.AppendLine("CREATE OR REPLACE TRIGGER trg_thing_timestamps_insert");
                stringBuilder.AppendLine("    BEFORE INSERT ON forge.thing");
                stringBuilder.AppendLine("    FOR EACH ROW");
                stringBuilder.AppendLine("        EXECUTE FUNCTION forge.thing_timestamps_insert();");
                stringBuilder.AppendLine();
            }

            stringBuilder.AppendLine("CREATE OR REPLACE TRIGGER trg_thing_timestamps_update");
            stringBuilder.AppendLine("    BEFORE UPDATE ON forge.thing");
            stringBuilder.AppendLine("    FOR EACH ROW");
            stringBuilder.AppendLine("        EXECUTE FUNCTION forge.thing_timestamps_update();");

            writer.WriteSafeString(stringBuilder);
        }

        /// <summary>
        /// Writes delete trigger functions for base tables.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void DeleteBaseTableTriggerFunctions(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var classes = arguments.QuerySingle<IEnumerable<IClass>>("Forge.SQL.DeleteBaseTableTriggerFunctions");

            var stringBuilder = new StringBuilder();

            foreach (var className in classes.Where(x => x.QueryAllSpecializations().Count != 0 && x.QueryDerivesFrom(ModelConstants.ThingName)).Select(@class => @class.Name))
            {
                var sql = $$"""
                            CREATE OR REPLACE FUNCTION forge.{{className.ToSnakeCase()}}_delete()
                                RETURNS trigger
                                LANGUAGE plpgsql
                                AS $$
                                BEGIN
                                    EXECUTE 'DELETE FROM forge.{{className.ToSnakeCase()}} WHERE id = $1' USING OLD.id;
                                    RETURN OLD;
                                END;
                            $$;
                            """;

                stringBuilder.AppendLine(sql);
                stringBuilder.AppendLine();
            }

            writer.WriteSafeString(stringBuilder);
        }

        /// <summary>
        /// Writes delete triggers to the Thing table for an <see cref="IClass" />.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void WriteBasicTableThingDeleteTriggers(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Forge.SQL.WriteBasicTableThingDeleteTriggers");

            if (@class.IsThingClass())
            {
                return;
            }

            var txt = $$"""
                        CREATE OR REPLACE TRIGGER trg_thing_delete
                            AFTER DELETE ON forge.{{@class.QuerySqlTableName()}}
                            FOR EACH ROW
                                EXECUTE FUNCTION forge.thing_delete();


                        """;

            writer.WriteSafeString(txt);
        }

        /// <summary>
        /// Writes delete triggers to base tables for an <see cref="IClass" />.
        /// </summary>
        /// <param name="writer">The <see cref="EncodedTextWriter" />.</param>
        /// <param name="context">The Handlebars <see cref="Context" />.</param>
        /// <param name="arguments">The Handlebars <see cref="Arguments" />.</param>
        private static void WriteBaseTableDeleteTriggers(EncodedTextWriter writer, Context context, Arguments arguments)
        {
            var @class = arguments.QuerySingle<IClass>("Forge.SQL.WriteBaseTableDeleteTriggers");

            if (@class.IsThingClass())
            {
                return;
            }

            foreach (var baseClassName in @class.Generalization.Select(x => x.General).OfType<IClass>().Where(x => x.QueryDerivesFrom(ModelConstants.ThingName)).Select(baseClass => baseClass.Name))
            {
                var txt = $$"""
                            CREATE OR REPLACE TRIGGER trg_{{baseClassName.ToSnakeCase()}}_on_{{@class.QuerySqlTableName()}}_delete
                                AFTER DELETE ON forge.{{@class.QuerySqlTableName()}}
                                FOR EACH ROW
                                    EXECUTE FUNCTION forge.{{baseClassName.ToSnakeCase()}}_delete();


                            """;

                writer.WriteSafeString(txt);
            }
        }
    }
}
