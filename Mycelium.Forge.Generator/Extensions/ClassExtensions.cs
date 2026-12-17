// ------------------------------------------------------------------------------------------------
// <copyright file="ClassExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.Extensions
{
    using System.Net;
    using System.Text.RegularExpressions;

    using Mycelium.Forge.Generator.Models;

    using uml4net.Classification;
    using uml4net.CommonStructure;
    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;
    using uml4net.Values;

    /// <summary>
    /// Defines extension methods to the <see cref="IClass" /> interface for SQL schema generation.
    /// </summary>
    public static partial class ClassExtensions
    {
        /// <summary>
        /// The OCL operation that, together with <see cref="IsUniqueOperation" />, marks an invariant as stating uniqueness across
        /// every instance
        /// of a class.
        /// </summary>
        private const string AllInstancesOperation = "allInstances()";

        /// <summary>
        /// The OCL operation that, together with <see cref="AllInstancesOperation" />, marks an invariant as stating uniqueness
        /// across every
        /// instance of a class.
        /// </summary>
        private const string IsUniqueOperation = "isUnique";

        /// <param name="class">The subject <see cref="IClass" /> for which the query is executed.</param>
        extension(IClass @class)
        {
            /// <summary>
            /// Queries whether the specified <see cref="IClass" /> derives from
            /// another <see cref="IClass" /> with the specified name.
            /// </summary>
            /// <param name="derivesFrom">The name of the <see cref="IClass" /> for which the query is executed.</param>
            /// <returns>
            /// true if the <see cref="IClass" /> derives (direct or indirect) from <paramref name="derivesFrom" />,
            /// false if not.
            /// </returns>
            public bool QueryDerivesFrom(string derivesFrom)
            {
                ArgumentNullException.ThrowIfNull(@class);
                ArgumentException.ThrowIfNullOrWhiteSpace(derivesFrom);

                return @class.QueryAllGeneralClassifiers()
                    .OfType<IClass>()
                    .Where(superClass => superClass != @class)
                    .Any(superClass => superClass.Name == derivesFrom);
            }

            /// <summary>
            /// Checks all super classes in the class hierarchy up to the top if the class name equals "Thing".
            /// </summary>
            /// <returns>A value indicating whether the Thing (root) class is present in the hierarchy of super classes.</returns>
            public bool HasThingClass()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return @class.QueryDerivesFrom(ModelConstants.ThingName);
            }

            /// <summary>
            /// Checks if the class's name equals "Thing".
            /// </summary>
            /// <returns>A value indicating whether the class is the Thing (root) class.</returns>
            public bool IsThingClass()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return @class.Name == ModelConstants.ThingName;
            }

            /// <summary>
            /// Checks whether the <see cref="IClass" /> is a non-abstract class that is or derives from Thing.
            /// </summary>
            /// <returns>A value indicating whether the class is a concrete Thing class.</returns>
            public bool IsConcreteThingClass()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return (@class.HasThingClass() || @class.IsThingClass()) && !@class.IsAbstract;
            }

            /// <summary>
            /// Gets the SQL table name for this class.
            /// </summary>
            /// <returns>The SQL table name in snake_case.</returns>
            public string QuerySqlTableName()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return @class.Name.ToSnakeCase();
            }

            /// <summary>
            /// Returns all the properties that are owned single reference properties on this class.
            /// </summary>
            /// <returns>A collection of owned single reference properties.</returns>
            public IEnumerable<IProperty> QueryOwnedSingleReferenceProperties()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return @class.OwnedAttribute
                    .Where(x => !x.IsComposite && x.QueryOwnedAttributeNeedsSqlAttribute())
                    .Distinct()
                    .OrderBy(x => x.Name)
                    .ToArray();
            }

            /// <summary>
            /// Returns all the properties that need a single foreign key reference column in a table based on ownership and/or
            /// cardinality.
            /// </summary>
            /// <returns>A collection of single reference properties.</returns>
            public IEnumerable<IProperty> QuerySqlSingleReferenceProperties()
            {
                ArgumentNullException.ThrowIfNull(@class);

                var ownedSingleReferenceProperties = @class.QueryOwnedSingleReferenceProperties();
                var oppositeSingleReferenceProperties = @class.QueryOppositeCompositeProperties();

                var results = ownedSingleReferenceProperties
                    .Union(oppositeSingleReferenceProperties)
                    .Distinct()
                    .OrderBy(x => x.Name)
                    .ToArray();

                return results;
            }

            /// <summary>
            /// Queries all the references from all packages to find those associated at any member end with the class.
            /// </summary>
            /// <returns>All matching <see cref="IProperty" /> references.</returns>
            public IEnumerable<IProperty> QueryAllOppositeReferencesToMe()
            {
                ArgumentNullException.ThrowIfNull(@class);

                var rootPackage = @class.QueryRootPackage();

                if (rootPackage == null)
                {
                    return [];
                }

                var packages = rootPackage.QueryAllNestedAndImportedPackages();

                return packages.SelectMany(p => p.PackagedElement.OfType<IClass>())
                    .SelectMany(x => x.OwnedAttribute)
                    .Where(x => x.Type == @class)
                    .Distinct();
            }

            /// <summary>
            /// Returns all the properties that are owned and represent a ManyToMany relationship.
            /// </summary>
            /// <returns>A list of many-to-many properties.</returns>
            public IEnumerable<IProperty> QueryOwnedManyToManyProperties()
            {
                ArgumentNullException.ThrowIfNull(@class);

                var results = @class.OwnedAttribute
                    .Where(x => x.QueryIsManyToMany())
                    .OrderBy(x => x.Name)
                    .Distinct()
                    .ToList();

                return results;
            }

            /// <summary>
            /// Queries all the <see cref="IProperty" /> instances that are owned by the current
            /// <paramref name="class" /> or by a super-class that do not derive from a specific
            /// named <see cref="IClass" /> that is typically at the root of the inheritance tree.
            /// </summary>
            /// <param name="derivesFrom">The name of the root <see cref="IClass" />.</param>
            /// <returns>A list of <see cref="IProperty" />.</returns>
            public IReadOnlyList<IProperty> QueryPropertiesThatAreOwnedAndUsableAndInheritedFromDirectNonDerivesFromClasses(string derivesFrom)
            {
                ArgumentNullException.ThrowIfNull(@class);
                ArgumentException.ThrowIfNullOrWhiteSpace(derivesFrom);

                var properties = @class.SuperClass
                    .Where(superClass => !superClass.QueryDerivesFrom(derivesFrom))
                    .SelectMany(superClass => superClass.OwnedAttribute)
                    .Concat(@class.OwnedAttribute)
                    .OrderBy(x => x.Name)
                    .ToList();

                return properties;
            }

            /// <summary>
            /// This returns the opposite composite properties for this class.
            /// </summary>
            /// <returns>The collection of opposite composite properties.</returns>
            /// <remarks>
            /// Resolves reverse composite aggregation relationships across all packages so the child class knows its container owner.
            /// </remarks>
            public IEnumerable<IProperty> QueryOppositeCompositeProperties()
            {
                ArgumentNullException.ThrowIfNull(@class);

                var references = @class.QueryAllOppositeReferencesToMe().ToList();

                var results = references
                    .Where(x => x.IsComposite)
                    .Select(x => x.Opposite)
                    .Distinct()
                    .ToArray();

                if (results.Contains(null))
                {
                    throw new InvalidOperationException("Unexpected null value as opposite property");
                }

                return results;
            }

            /// <summary>
            /// Gets the properties for a DTO interface.
            /// </summary>
            /// <returns>A collection of properties.</returns>
            /// <remarks>
            /// Combines owned attributes with reverse composite owner properties so DTO interfaces declare container ownership.
            /// </remarks>
            public IEnumerable<IProperty> QueryDtoInterfaceProperties()
            {
                ArgumentNullException.ThrowIfNull(@class);

                var owned = @class.OwnedAttribute;
                var opposite = @class.QueryOppositeCompositeProperties();

                return owned.Union(opposite).Distinct().OrderBy(property => property.Name);
            }

            /// <summary>
            /// Gets the properties for a DTO class, including all properties from superclasses.
            /// </summary>
            /// <returns>A collection of properties.</returns>
            /// <remarks>
            /// Combines full inheritance hierarchy properties with reverse composite owner properties across superclasses for concrete
            /// DTO classes.
            /// </remarks>
            public IEnumerable<IProperty> QueryDtoClassProperties()
            {
                ArgumentNullException.ThrowIfNull(@class);

                var all = @class.QueryAllProperties().ToList();

                List<IProperty> opposite = [];

                foreach (var superClass in @class.QueryAllGeneralClassifiers().OfType<IClass>())
                {
                    opposite.AddRange(superClass.QueryOppositeCompositeProperties());
                }

                opposite.AddRange(@class.QueryOppositeCompositeProperties());

                return all.Union(opposite).Distinct().OrderBy(property => property.Name);
            }

            /// <summary>
            /// Queries all general classifiers (superclasses) that derive from the "Thing" root class in reverse hierarchy order.
            /// </summary>
            /// <returns>A list of <see cref="IClass" /> superclasses deriving from Thing in reverse order.</returns>
            public IReadOnlyList<IClass> QuerySuperClassesDerivingFromThing()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return @class.QueryAllGeneralClassifiers()
                    .OfType<IClass>()
                    .Where(x => x.QueryDerivesFrom(ModelConstants.ThingName))
                    .Reverse()
                    .ToList();
            }

            /// <summary>
            /// Queries the class and all its superclasses that derive from "Thing" or is the "Thing" class in reverse hierarchy order.
            /// </summary>
            /// <returns>A list of <see cref="IClass" /> hierarchy classes in reverse order.</returns>
            public IReadOnlyList<IClass> QueryThingHierarchyClasses()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return @class.QueryAllGeneralClassifiers()
                    .OfType<IClass>()
                    .Where(x => x.QueryDerivesFrom(ModelConstants.ThingName) || x.IsThingClass())
                    .Reverse()
                    .ToList();
            }

            /// <summary>
            /// Queries all many-to-many properties for a class.
            /// </summary>
            /// <param name="derivesFrom">The root class name to exclude.</param>
            /// <returns>A list of many-to-many <see cref="IProperty" /> instances.</returns>
            public IReadOnlyList<IProperty> QueryManyToManyProperties(string derivesFrom = ModelConstants.ThingName)
            {
                ArgumentNullException.ThrowIfNull(@class);
                ArgumentException.ThrowIfNullOrWhiteSpace(derivesFrom);

                return @class
                    .QueryPropertiesThatAreOwnedAndUsableAndInheritedFromDirectNonDerivesFromClasses(derivesFrom)
                    .Where(x => x.QueryIsManyToMany())
                    .ToList();
            }

            /// <summary>
            /// Queries all concrete (non-abstract) classes that specialize or derive from the specified class.
            /// </summary>
            /// <returns>A list of concrete <see cref="IClass" /> instances in alphabetical order.</returns>
            public IReadOnlyList<IClass> QueryConcreteSubclasses()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return @class.QueryAllDescendantSpecializations()
                    .Where(subclass => !subclass.IsAbstract)
                    .OrderBy(subclass => subclass.Name, StringComparer.Ordinal)
                    .ToList();
            }

            /// <summary>
            /// Queries all indexable data-type properties for a class, including inherited properties from its hierarchy,
            /// excluding root Thing properties.
            /// </summary>
            /// <returns>A collection of indexable <see cref="IProperty" /> instances.</returns>
            public IEnumerable<IProperty> QueryIndexableProperties()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return @class.QueryDtoClassProperties()
                    .Where(p => !p.IsDerived && !p.IsDerivedUnion && p.QueryIsDataType() && p.QueryIsIndexable() && p.Class?.Name != ModelConstants.ThingName && !p.TryQueryRedefinedByProperty(@class, out _))
                    .DistinctBy(p => p.Name)
                    .OrderBy(p => p.Name, StringComparer.Ordinal);
            }

            /// <summary>
            /// Queries the indexable owned and inherited non-redefined data-type properties of the class that have a matching
            /// OCL <c>&lt;Class&gt;.allInstances()-&gt;isUnique(...)</c> uniqueness invariant.
            /// </summary>
            /// <returns>The uniquely indexed <see cref="IProperty" /> instances declared by the class.</returns>
            public IReadOnlyList<IProperty> QueryUniquelyIndexedProperties()
            {
                ArgumentNullException.ThrowIfNull(@class);

                var indexableProperties = @class.QueryIndexableProperties().ToList();

                List<IProperty> uniqueProperties = [];

                foreach (var invariant in @class.OwnedRule.SelectMany(QueryUniquenessInvariants))
                {
                    var match = UniquenessInvariantPattern().Match(invariant);

                    if (!match.Success || !string.Equals(match.Groups["class"].Value, @class.Name, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var matchedProperty = indexableProperties.FirstOrDefault(candidate => string.Equals(candidate.Name, match.Groups["property"].Value, StringComparison.OrdinalIgnoreCase));

                    if (matchedProperty != null)
                    {
                        uniqueProperties.Add(matchedProperty);
                    }
                }

                return uniqueProperties.Distinct().ToArray();
            }

            /// <summary>
            /// Queries the parent-scoped uniqueness rules targeting this class, derived from OCL
            /// <c>self.&lt;collection&gt;-&gt;isUnique(...)</c> invariants declared on composite owner classes or their superclasses.
            /// </summary>
            /// <returns>The ordered, deduplicated <see cref="OwnerScopedUniquenessRule" /> instances applicable to this class.</returns>
            /// <exception cref="InvalidOperationException">
            /// Thrown when a composite owner class declares a malformed owner-scoped <c>isUnique</c> OCL invariant or
            /// references an unresolved or ineligible property on the target class.
            /// </exception>
            public IReadOnlyList<OwnerScopedUniquenessRule> QueryOwnerScopedUniquenessRules()
            {
                ArgumentNullException.ThrowIfNull(@class);

                var compositeProperties = QuerySingleOwnerComposites(@class);

                if (compositeProperties.Count == 0)
                {
                    return [];
                }

                var candidateProperties = QueryOwnerScopedCandidateProperties(@class);
                var sqlTableName = @class.QuerySqlTableName();

                return compositeProperties.SelectMany(compositeProperty => QueryRulesForComposite(compositeProperty, candidateProperties, sqlTableName)).DistinctBy(rule => (rule.OwnerProperty.Name, rule.UniqueProperty.Name)).OrderBy(rule => rule.OwnerProperty.Name, StringComparer.Ordinal).ThenBy(rule => rule.UniqueProperty.Name, StringComparer.Ordinal).ToList();
            }

            /// <summary>
            /// Queries the database-managed timestamp properties on this class.
            /// </summary>
            /// <returns>The ordered, deduplicated <see cref="IProperty" /> instances representing database-managed timestamps.</returns>
            public IReadOnlyList<IProperty> QueryDatabaseManagedTimestampProperties()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return QueryFilteredDtoClassProperties(@class, property => property.QueryIsDatabaseManagedTimestamp());
            }

            /// <summary>
            /// Queries the single-valued <c>Account</c> reference properties assigned on creation for this class.
            /// </summary>
            /// <returns>The ordered, deduplicated <see cref="IProperty" /> instances representing managed account references assigned on create.</returns>
            public IReadOnlyList<IProperty> QueryManagedAccountReferencesAssignedOnCreate()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return QueryFilteredDtoClassProperties(@class, property => property.QueryIsManagedAccountReferenceOnCreate());
            }

            /// <summary>
            /// Queries the single-valued <c>Account</c> reference properties assigned on update for this class.
            /// </summary>
            /// <returns>The ordered, deduplicated <see cref="IProperty" /> instances representing managed account references assigned on update.</returns>
            public IReadOnlyList<IProperty> QueryManagedAccountReferencesAssignedOnUpdate()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return QueryFilteredDtoClassProperties(@class, property => property.QueryIsManagedAccountReferenceOnUpdate());
            }

            /// <summary>
            /// Queries the managed data-type properties that are immutable on update for this class.
            /// </summary>
            /// <returns>The ordered, deduplicated <see cref="IProperty" /> instances representing managed values immutable on update.</returns>
            public IReadOnlyList<IProperty> QueryManagedImmutableValuesOnUpdate()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return QueryFilteredDtoClassProperties(@class, property => property.QueryIsManagedImmutableValueOnUpdate());
            }

            /// <summary>
            /// Queries the managed single-valued reference properties that are immutable on update for this class.
            /// </summary>
            /// <returns>The ordered, deduplicated <see cref="IProperty" /> instances representing managed single references immutable on update.</returns>
            public IReadOnlyList<IProperty> QueryManagedImmutableReferencesOnUpdate()
            {
                ArgumentNullException.ThrowIfNull(@class);

                return QueryFilteredDtoClassProperties(@class, property => property.QueryIsManagedImmutableReferenceOnUpdate());
            }
        }

        /// <summary>
        /// Queries non-derived, non-redefined DTO class properties on <paramref name="class" /> matching <paramref name="predicate" />,
        /// deduplicated and ordered by property name.
        /// </summary>
        /// <param name="class">The subject <see cref="IClass" /> to inspect.</param>
        /// <param name="predicate">The predicate used to filter candidate properties.</param>
        /// <returns>The ordered, deduplicated list of matching <see cref="IProperty" /> instances.</returns>
        private static IReadOnlyList<IProperty> QueryFilteredDtoClassProperties(IClass @class, Func<IProperty, bool> predicate)
        {
            return @class.QueryDtoClassProperties().Where(property => !property.IsDerived && !property.IsDerivedUnion && !property.TryQueryRedefinedByProperty(@class, out _) && predicate(property)).DistinctBy(property => property.Name, StringComparer.Ordinal).OrderBy(property => property.Name, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Matches one uniqueness invariant in either recognized form: the explicit iterator
        /// <c>inv &lt;name&gt;: &lt;Class&gt;.allInstances()-&gt;isUnique(v | v.&lt;property&gt;)</c> or the implicit iterator
        /// <c>inv &lt;name&gt;: &lt;Class&gt;.allInstances()-&gt;isUnique(&lt;property&gt;)</c>.
        /// </summary>
        /// <returns>The compiled <see cref="Regex" /> matching the invariant pattern.</returns>
        [GeneratedRegex(@"^inv\s+\w+\s*:\s*(?<class>\w+)\.allInstances\(\)\s*->\s*isUnique\(\s*(?:(?<variable>\w+)\s*\|\s*\k<variable>\.)?(?<property>\w+)\s*\)$", RegexOptions.CultureInvariant)]
        private static partial Regex UniquenessInvariantPattern();

        /// <summary>
        /// Matches one owner-scoped uniqueness invariant in either recognized form: the explicit iterator
        /// <c>inv &lt;name&gt;: [self.]&lt;collection&gt;-&gt;isUnique(v | v.&lt;property&gt;)</c> or the implicit iterator
        /// <c>inv &lt;name&gt;: [self.]&lt;collection&gt;-&gt;isUnique(&lt;property&gt;)</c>.
        /// </summary>
        /// <returns>The compiled <see cref="Regex" /> matching the invariant pattern.</returns>
        [GeneratedRegex(@"^inv\s+\w+\s*:\s*(?:self\.)?(?<collection>\w+)\s*->\s*isUnique\(\s*(?:(?<variable>\w+)\s*\|\s*\k<variable>\.)?(?<property>\w+)\s*\)$", RegexOptions.CultureInvariant)]
        private static partial Regex OwnerScopedUniquenessInvariantPattern();

        /// <summary>
        /// Matches the position at which each invariant of an OCL body starts, so that a body holding several invariants is read
        /// one invariant
        /// at a time.
        /// </summary>
        /// <returns>The compiled zero-width <see cref="Regex" />.</returns>
        [GeneratedRegex(@"(?=\binv\s+\w+\s*:)", RegexOptions.CultureInvariant)]
        private static partial Regex InvariantStartPattern();

        /// <summary>
        /// Queries the invariants of a constraint that state uniqueness across every instance of a class: those containing both
        /// <c>allInstances()</c> and <c>isUnique</c>.
        /// </summary>
        /// <param name="constraint">The constraint whose opaque-expression bodies are read.</param>
        /// <returns>The normalized single-line text of each uniqueness invariant.</returns>
        private static IEnumerable<string> QueryUniquenessInvariants(IConstraint constraint)
        {
            return constraint.Specification
                .OfType<IOpaqueExpression>()
                .SelectMany(expression => expression.Body)
                .SelectMany(QueryInvariants)
                .Where(invariant => invariant.Contains(AllInstancesOperation, StringComparison.Ordinal) && 
                                    invariant.Contains(IsUniqueOperation, StringComparison.Ordinal));
        }

        /// <summary>
        /// Queries the invariants of a constraint that state uniqueness within a composite collection on a parent class:
        /// those containing <c>isUnique</c> and not containing <c>allInstances()</c>.
        /// </summary>
        /// <param name="constraint">The constraint whose opaque-expression bodies are read.</param>
        /// <returns>The normalized single-line text of each owner-scoped uniqueness invariant.</returns>
        private static IEnumerable<string> QueryOwnerScopedUniquenessInvariants(IConstraint constraint)
        {
            return constraint.Specification
                .OfType<IOpaqueExpression>()
                .SelectMany(expression => expression.Body)
                .SelectMany(QueryInvariants)
                .Where(invariant => invariant.Contains(IsUniqueOperation, StringComparison.Ordinal) &&
                                    !invariant.Contains(AllInstancesOperation, StringComparison.Ordinal));
        }

        /// <summary>
        /// Splits an OCL body into its invariants, each normalized onto a single line without comment lines.
        /// </summary>
        /// <param name="body">The raw OCL body text.</param>
        /// <returns>The normalized invariant strings extracted from <paramref name="body" />.</returns>
        private static IEnumerable<string> QueryInvariants(string body)
        {
            var statementLines = WebUtility.HtmlDecode(body).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith("--", StringComparison.Ordinal));

            return InvariantStartPattern().Split(string.Join(" ", statementLines)).Select(invariant => invariant.Trim()).Where(invariant => invariant.Length > 0);
        }

        /// <summary>
        /// Queries all composite opposite references targeting the specified class that have a single-valued owner opposite property.
        /// </summary>
        /// <param name="class">The target <see cref="IClass" />.</param>
        /// <returns>The matching composite <see cref="IProperty" /> instances.</returns>
        private static List<IProperty> QuerySingleOwnerComposites(IClass @class)
        {
            var hierarchy = new[] { @class }.Concat(@class.QueryAllGeneralClassifiers().OfType<IClass>());

            return hierarchy.SelectMany(classifier => classifier.QueryAllOppositeReferencesToMe()).Where(reference => reference.IsComposite && reference.Opposite != null && !reference.Opposite.QueryIsEnumerable()).Distinct().ToList();
        }

        /// <summary>
        /// Queries the non-derived, non-redefined, single-valued data-type properties of the specified class that are eligible for owner-scoped uniqueness rules.
        /// </summary>
        /// <param name="class">The subject <see cref="IClass" />.</param>
        /// <returns>The deduplicated candidate <see cref="IProperty" /> instances.</returns>
        private static List<IProperty> QueryOwnerScopedCandidateProperties(IClass @class)
        {
            return @class.QueryDtoClassProperties().Where(property => !property.IsDerived && !property.IsDerivedUnion && property.QueryIsDataType() && !property.QueryIsEnumerable() && !property.TryQueryRedefinedByProperty(@class, out _)).DistinctBy(property => property.Name).ToList();
        }

        /// <summary>
        /// Queries all owner-scoped uniqueness rules declared on the composite property's declaring class hierarchy that match any candidate property.
        /// </summary>
        /// <param name="compositeProperty">The composite collection property on the parent class.</param>
        /// <param name="candidateProperties">The candidate properties on the child class eligible for uniqueness rules.</param>
        /// <param name="sqlTableName">The snake_case SQL table name of the target class.</param>
        /// <returns>The matched <see cref="OwnerScopedUniquenessRule" /> instances for <paramref name="compositeProperty" />.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when an owner-scoped <c>isUnique</c> OCL invariant on the composite owner hierarchy is malformed or
        /// references an unresolved or ineligible property.
        /// </exception>
        private static IEnumerable<OwnerScopedUniquenessRule> QueryRulesForComposite(IProperty compositeProperty, List<IProperty> candidateProperties, string sqlTableName)
        {
            var parentClass = compositeProperty.QueryDeclaringClass();
            var parentConstraints = parentClass.OwnedRule.Concat(parentClass.QueryAllGeneralClassifiers().OfType<IClass>().SelectMany(superClass => superClass.OwnedRule));

            return parentConstraints.SelectMany(QueryOwnerScopedUniquenessInvariants).Select(invariant => TryMatchOwnerScopedRule(invariant, parentClass, compositeProperty, candidateProperties, sqlTableName)).Where(rule => rule != null);
        }

        /// <summary>
        /// Attempts to match an owner-scoped uniqueness invariant against a composite property and candidate child properties.
        /// </summary>
        /// <param name="invariant">The normalized OCL invariant text.</param>
        /// <param name="parentClass">The composite owner class declaring <paramref name="compositeProperty" />.</param>
        /// <param name="compositeProperty">The composite collection property on the parent class.</param>
        /// <param name="candidateProperties">The candidate properties on the child class eligible for uniqueness rules.</param>
        /// <param name="sqlTableName">The snake_case SQL table name of the target class.</param>
        /// <returns>The matched <see cref="OwnerScopedUniquenessRule" />, or <see langword="null" /> if the invariant targets a different collection.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <paramref name="invariant" /> is malformed or matches <paramref name="compositeProperty" /> but references an unresolved or ineligible property.
        /// </exception>
        private static OwnerScopedUniquenessRule TryMatchOwnerScopedRule(string invariant, IClass parentClass, IProperty compositeProperty, List<IProperty> candidateProperties, string sqlTableName)
        {
            var match = OwnerScopedUniquenessInvariantPattern().Match(invariant);

            if (!match.Success)
            {
                throw new InvalidOperationException($"Unsupported or malformed owner-scoped isUnique OCL invariant on '{parentClass.Name}' ({parentClass.XmiId}): '{invariant}'.");
            }

            if (!string.Equals(match.Groups["collection"].Value, compositeProperty.Name, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var matchedProperty = candidateProperties.FirstOrDefault(candidate => string.Equals(candidate.Name, match.Groups["property"].Value, StringComparison.OrdinalIgnoreCase));

            if (matchedProperty == null)
            {
                throw new InvalidOperationException($"Owner-scoped isUnique OCL invariant on '{parentClass.Name}.{compositeProperty.Name}' ({compositeProperty.XmiId}) references unresolved or ineligible property '{match.Groups["property"].Value}': '{invariant}'.");
            }

            return new OwnerScopedUniquenessRule(compositeProperty.Opposite, matchedProperty, sqlTableName, compositeProperty.Opposite.QuerySqlAttributeName(), $"{sqlTableName}-{matchedProperty.QuerySqlAttributeName()}");
        }
    }
}
