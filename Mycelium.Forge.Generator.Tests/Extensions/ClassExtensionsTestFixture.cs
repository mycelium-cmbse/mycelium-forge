// ------------------------------------------------------------------------------------------------
// <copyright file="ClassExtensionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.Tests.Extensions
{
    using System;
    using System.Linq;

    using uml4net;
    using uml4net.Classification;
    using uml4net.CommonStructure;
    using uml4net.Extensions;
    using uml4net.Packages;
    using uml4net.Profiling;
    using uml4net.SimpleClassifiers;
    using uml4net.StructuredClassifiers;
    using uml4net.Values;

    using GeneratorClassExtensions = Mycelium.Forge.Generator.Extensions.ClassExtensions;

    [TestFixture]
    public class ClassExtensionsTestFixture
    {
        private IClass accountClass;
        private IClass organizationClass;
        private IClass thingClass;
        private IClass scopeClass;

        [SetUp]
        public void SetUp()
        {
            this.accountClass = GetClass("Account");
            this.organizationClass = GetClass("Organization");
            this.thingClass = GetClass("Thing");
            this.scopeClass = GetClass("Scope");
        }

        [Test]
        public void VerifyHasThingClass()
        {
            var standaloneClass = new Class { Name = "Standalone" };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.HasThingClass(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(GeneratorClassExtensions.HasThingClass(this.accountClass), Is.True);
                Assert.That(GeneratorClassExtensions.HasThingClass(this.scopeClass), Is.True);
                Assert.That(GeneratorClassExtensions.HasThingClass(this.thingClass), Is.False);
                Assert.That(GeneratorClassExtensions.HasThingClass(standaloneClass), Is.False);
            }
        }

        [Test]
        public void VerifyIsThingClass()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.IsThingClass(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(GeneratorClassExtensions.IsThingClass(this.thingClass), Is.True);
                Assert.That(GeneratorClassExtensions.IsThingClass(this.accountClass), Is.False);
                Assert.That(GeneratorClassExtensions.IsThingClass(this.scopeClass), Is.False);
            }
        }

        [Test]
        public void VerifyIsConcreteThingClass()
        {
            var standaloneClass = new Class { Name = "Standalone", IsAbstract = false };
            var standaloneAbstractClass = new Class { Name = "StandaloneAbstract", IsAbstract = true };
            var concreteThing = new Class { Name = "Thing", IsAbstract = false };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.IsConcreteThingClass(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(GeneratorClassExtensions.IsConcreteThingClass(this.accountClass), Is.True);
                Assert.That(GeneratorClassExtensions.IsConcreteThingClass(this.organizationClass), Is.True);
                Assert.That(GeneratorClassExtensions.IsConcreteThingClass(this.scopeClass), Is.False);
                Assert.That(GeneratorClassExtensions.IsConcreteThingClass(this.thingClass), Is.False);
                Assert.That(GeneratorClassExtensions.IsConcreteThingClass(concreteThing), Is.True);
                Assert.That(GeneratorClassExtensions.IsConcreteThingClass(standaloneClass), Is.False);
                Assert.That(GeneratorClassExtensions.IsConcreteThingClass(standaloneAbstractClass), Is.False);
            }
        }

        [Test]
        public void VerifyQueryAllOppositeReferencesToMe()
        {
            var isolatedClass = new Class { Name = "Isolated" };
            var emptyResult = GeneratorClassExtensions.QueryAllOppositeReferencesToMe(isolatedClass).ToList();
            var accountReferences = GeneratorClassExtensions.QueryAllOppositeReferencesToMe(this.accountClass).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.QueryAllOppositeReferencesToMe(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(emptyResult, Has.Count.EqualTo(0));
                Assert.That(accountReferences, Is.Not.Null);
            }
        }

        [Test]
        public void VerifyQueryDerivesFrom()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.QueryDerivesFrom(null!, "Thing"), Throws.TypeOf<ArgumentNullException>());
                Assert.That(() => GeneratorClassExtensions.QueryDerivesFrom(this.accountClass, null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(() => GeneratorClassExtensions.QueryDerivesFrom(this.accountClass, string.Empty), Throws.TypeOf<ArgumentException>());
                Assert.That(() => GeneratorClassExtensions.QueryDerivesFrom(this.accountClass, "   "), Throws.TypeOf<ArgumentException>());
                Assert.That(GeneratorClassExtensions.QueryDerivesFrom(this.accountClass, "Scope"), Is.True);
                Assert.That(GeneratorClassExtensions.QueryDerivesFrom(this.accountClass, "Thing"), Is.True);
                Assert.That(GeneratorClassExtensions.QueryDerivesFrom(this.accountClass, "NonExistentClass"), Is.False);
                Assert.That(GeneratorClassExtensions.QueryDerivesFrom(this.thingClass, "Thing"), Is.False);
            }
        }

        [Test]
        public void VerifyQueryOppositeCompositeProperties()
        {
            var accountProperties = GeneratorClassExtensions.QueryOppositeCompositeProperties(this.accountClass).ToList();
            var thingProperties = GeneratorClassExtensions.QueryOppositeCompositeProperties(this.thingClass).ToList();
            var scopeProperties = GeneratorClassExtensions.QueryOppositeCompositeProperties(this.scopeClass).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.QueryOppositeCompositeProperties(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(accountProperties, Has.Count.EqualTo(1));
                Assert.That(accountProperties[0].Name, Is.EqualTo("owner"));
                Assert.That(thingProperties, Has.Count.EqualTo(0));
                Assert.That(scopeProperties, Has.Count.EqualTo(0));
            }
        }

        [Test]
        public void VerifyQueryOwnedManyToManyProperties()
        {
            var organizationManyToMany = GeneratorClassExtensions.QueryOwnedManyToManyProperties(this.organizationClass).ToList();
            var thingManyToMany = GeneratorClassExtensions.QueryOwnedManyToManyProperties(this.thingClass).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.QueryOwnedManyToManyProperties(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(organizationManyToMany, Has.Count.EqualTo(2));
                Assert.That(organizationManyToMany.Any(x => x.Name == "administrator"), Is.True);
                Assert.That(organizationManyToMany.Any(x => x.Name == "member"), Is.True);
                Assert.That(thingManyToMany, Has.Count.EqualTo(0));
            }
        }

        [Test]
        public void VerifyQuerySqlSingleReferenceProperties()
        {
            var accountReferences = GeneratorClassExtensions.QuerySqlSingleReferenceProperties(this.accountClass).ToList();
            var thingReferences = GeneratorClassExtensions.QuerySqlSingleReferenceProperties(this.thingClass).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.QuerySqlSingleReferenceProperties(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(accountReferences, Is.Not.Null);
                Assert.That(accountReferences.Any(x => x.Name is "owner" or "forge"), Is.True);
                Assert.That(thingReferences, Is.Not.Null);
            }
        }

        [Test]
        public void VerifyQuerySqlTableName()
        {
            var customClass = new Class { Name = "customEntity" };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.QuerySqlTableName(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(GeneratorClassExtensions.QuerySqlTableName(this.accountClass), Is.EqualTo("account"));
                Assert.That(GeneratorClassExtensions.QuerySqlTableName(this.organizationClass), Is.EqualTo("organization"));
                Assert.That(GeneratorClassExtensions.QuerySqlTableName(customClass), Is.EqualTo("custom_entity"));
            }
        }

        [Test]
        public void VerifyQueryUniquelyIndexedProperties()
        {
            var namespaceClass = GetClass("Namespace");
            var licenseClass = GetClass("License");
            var tagClass = GetClass("Tag");
            var packageTypeClass = GetClass("PackageType");
            var countryClass = GetClass("Country");

            var namespaceUnique = GeneratorClassExtensions.QueryUniquelyIndexedProperties(namespaceClass);
            var licenseUnique = GeneratorClassExtensions.QueryUniquelyIndexedProperties(licenseClass);
            var tagUnique = GeneratorClassExtensions.QueryUniquelyIndexedProperties(tagClass);
            var packageTypeUnique = GeneratorClassExtensions.QueryUniquelyIndexedProperties(packageTypeClass);
            var countryUnique = GeneratorClassExtensions.QueryUniquelyIndexedProperties(countryClass);

            var cache = new XmiElementCache();
            var stringType = new PrimitiveType { XmiId = "type-string", Name = "String", Cache = cache };
            cache.TryAdd(stringType);

            var syntheticPackage = new Package { XmiId = "pkg-unique", Name = "SyntheticUnique", Cache = cache };
            cache.TryAdd(syntheticPackage);

            var syntheticCountry = new Class { XmiId = "cls-country", Name = "Country", Cache = cache };
            syntheticPackage.PackagedElement.Add(syntheticCountry);
            cache.TryAdd(syntheticCountry);

            var alpha3CodeProperty = CreateIndexedStringProperty(cache, "prop-alpha3", "alpha3Code", stringType);
            syntheticCountry.OwnedAttribute.Add(alpha3CodeProperty);
            AddOclConstraint(cache, syntheticCountry, "c-alpha3", "uniqueAlpha3Code", "inv uniqueAlpha3Code: Country.allInstances()->isUnique(Alpha3Code)");

            var syntheticNamespace = new Class { XmiId = "cls-namespace", Name = "Namespace", IsAbstract = true, Cache = cache };
            var syntheticScope = new Class { XmiId = "cls-scope", Name = "Scope", IsAbstract = true, Cache = cache };
            var syntheticAccount = new Class { XmiId = "cls-account", Name = "Account", IsAbstract = false, Cache = cache };
            var syntheticOrganization = new Class { XmiId = "cls-organization", Name = "Organization", IsAbstract = false, Cache = cache };

            syntheticPackage.PackagedElement.Add(syntheticNamespace);
            syntheticPackage.PackagedElement.Add(syntheticScope);
            syntheticPackage.PackagedElement.Add(syntheticAccount);
            syntheticPackage.PackagedElement.Add(syntheticOrganization);

            cache.TryAdd(syntheticNamespace);
            cache.TryAdd(syntheticScope);
            cache.TryAdd(syntheticAccount);
            cache.TryAdd(syntheticOrganization);

            var shortNameProperty = CreateIndexedStringProperty(cache, "prop-shortname", "shortName", stringType);
            syntheticNamespace.OwnedAttribute.Add(shortNameProperty);

            AddGeneralization(cache, "gen-scope-namespace", syntheticScope, syntheticNamespace);
            AddGeneralization(cache, "gen-account-scope", syntheticAccount, syntheticScope);
            AddGeneralization(cache, "gen-organization-scope", syntheticOrganization, syntheticScope);
            AddOclConstraint(cache, syntheticScope, "c-scope-shortname", "uniqueScope", "inv uniqueScope: Scope.allInstances()->isUnique(shortName)");

            var syntheticCountryUnique = GeneratorClassExtensions.QueryUniquelyIndexedProperties(syntheticCountry);
            var syntheticScopeUnique = GeneratorClassExtensions.QueryUniquelyIndexedProperties(syntheticScope);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.QueryUniquelyIndexedProperties(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(namespaceUnique.Select(x => x.Name), Is.EquivalentTo(["name", "shortName"]));
                Assert.That(licenseUnique.Select(x => x.Name), Is.EqualTo(["spdxIdentifier"]));
                Assert.That(tagUnique.Select(x => x.Name), Is.EqualTo(["name"]));
                Assert.That(packageTypeUnique.Select(x => x.Name), Is.EqualTo(["name"]));
                Assert.That(countryUnique, Is.Empty);
                Assert.That(syntheticCountryUnique.Select(x => x.Name), Is.EqualTo(["alpha3Code"]));
                Assert.That(syntheticScopeUnique.Select(x => x.Name), Is.EqualTo(["shortName"]));
            }
        }

        [Test]
        public void VerifyQueryOwnerScopedUniquenessRules()
        {
            var apiKeyClass = GetClass("APIKey");
            var packageVersionClass = GetClass("PackageVersion");
            var tagClass = GetClass("Tag");

            var apiKeyRules = GeneratorClassExtensions.QueryOwnerScopedUniquenessRules(apiKeyClass);
            var packageVersionRules = GeneratorClassExtensions.QueryOwnerScopedUniquenessRules(packageVersionClass);
            var tagRules = GeneratorClassExtensions.QueryOwnerScopedUniquenessRules(tagClass);

            var cache = new XmiElementCache();
            var stringType = new PrimitiveType { XmiId = "type-string-owner", Name = "String", Cache = cache };
            cache.TryAdd(stringType);

            var syntheticPackage = new Package { XmiId = "pkg-owner-scoped", Name = "SyntheticOwnerScoped", Cache = cache };
            cache.TryAdd(syntheticPackage);

            var syntheticNamespace = new Class { XmiId = "cls-owner-namespace", Name = "Namespace", IsAbstract = true, Cache = cache };
            var syntheticScope = new Class { XmiId = "cls-owner-scope", Name = "Scope", IsAbstract = true, Cache = cache };
            var syntheticOwnedPackage = new Class { XmiId = "cls-owner-package", Name = "Package", IsAbstract = false, Cache = cache };

            syntheticPackage.PackagedElement.Add(syntheticNamespace);
            syntheticPackage.PackagedElement.Add(syntheticScope);
            syntheticPackage.PackagedElement.Add(syntheticOwnedPackage);

            cache.TryAdd(syntheticNamespace);
            cache.TryAdd(syntheticScope);
            cache.TryAdd(syntheticOwnedPackage);

            var shortNameProperty = new Property { XmiId = "prop-owner-shortname", Name = "shortName", Type = stringType, Cache = cache };
            syntheticNamespace.OwnedAttribute.Add(shortNameProperty);
            cache.TryAdd(shortNameProperty);

            AddGeneralization(cache, "gen-owner-package-namespace", syntheticOwnedPackage, syntheticNamespace);

            var association = new Association { XmiId = "assoc-scope-package", Name = "ScopeOwnedPackage", Cache = cache };
            syntheticPackage.PackagedElement.Add(association);
            cache.TryAdd(association);

            var ownedPackageProperty = new Property { XmiId = "prop-owned-package", Name = "ownedPackage", Type = syntheticOwnedPackage, Aggregation = AggregationKind.Composite, Association = association, Cache = cache };
            ownedPackageProperty.UpperValue.Add(new LiteralUnlimitedNatural { XmiId = "val-owned-package-upper", Value = "*", Cache = cache });
            syntheticScope.OwnedAttribute.Add(ownedPackageProperty);
            cache.TryAdd(ownedPackageProperty);

            var ownerProperty = new Property { XmiId = "prop-package-owner", Name = "owner", Type = syntheticScope, Association = association, Cache = cache };
            ownerProperty.LowerValue.Add(new LiteralInteger { XmiId = "val-owner-lower", Value = 1, Cache = cache });
            ownerProperty.UpperValue.Add(new LiteralUnlimitedNatural { XmiId = "val-owner-upper", Value = "1", Cache = cache });
            association.OwnedEnd.Add(ownerProperty);
            cache.TryAdd(ownerProperty);

            association.MemberEnd.Add(ownedPackageProperty);
            association.MemberEnd.Add(ownerProperty);

            AddOclConstraint(cache, syntheticScope, "c-owned-package", "uniqueOwnedPackage", "inv uniqueOwnedPackage: self.ownedPackage->isUnique(p | p.shortName)");

            var syntheticPackageRules = GeneratorClassExtensions.QueryOwnerScopedUniquenessRules(syntheticOwnedPackage);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => GeneratorClassExtensions.QueryOwnerScopedUniquenessRules(null!), Throws.TypeOf<ArgumentNullException>());
                Assert.That(apiKeyRules, Has.Count.EqualTo(1));
                Assert.That(apiKeyRules[0].OwnerProperty.Name, Is.EqualTo("owner"));
                Assert.That(apiKeyRules[0].UniqueProperty.Name, Is.EqualTo("name"));
                Assert.That(packageVersionRules, Has.Count.EqualTo(1));
                Assert.That(packageVersionRules[0].OwnerProperty.Name, Is.EqualTo("owner"));
                Assert.That(packageVersionRules[0].UniqueProperty.Name, Is.EqualTo("version"));
                Assert.That(tagRules, Is.Empty);
                Assert.That(syntheticPackageRules, Has.Count.EqualTo(1));
                Assert.That(syntheticPackageRules[0].OwnerProperty.Name, Is.EqualTo("owner"));
                Assert.That(syntheticPackageRules[0].UniqueProperty.Name, Is.EqualTo("shortName"));
            }
        }

        private static Property CreateIndexedStringProperty(XmiElementCache cache, string xmiId, string name, PrimitiveType stringType)
        {
            var property = new Property { XmiId = xmiId, Name = name, Type = stringType, Cache = cache };
            cache.TryAdd(property);
            cache.AddStereoTypeApplication(property, new StereoTypeApplication { ProfileName = "Mycelium", StereoTypeName = "index" });
            return property;
        }

        private static void AddGeneralization(XmiElementCache cache, string xmiId, Class specific, Class general)
        {
            var generalization = new Generalization { XmiId = xmiId, Specific = specific, General = general, Cache = cache };
            specific.Generalization.Add(generalization);
            cache.TryAdd(generalization);
        }

        private static void AddOclConstraint(XmiElementCache cache, Class owner, string xmiId, string name, string body)
        {
            var expression = new OpaqueExpression { XmiId = $"{xmiId}-expr", Cache = cache };
            expression.Body.Add(body);
            cache.TryAdd(expression);

            var constraint = new Constraint { XmiId = xmiId, Name = name, Cache = cache };
            constraint.Specification.Add(expression);
            owner.OwnedRule.Add(constraint);
            cache.TryAdd(constraint);
        }

        /// <summary>
        /// Gets a class from the shared XMI model by name.
        /// </summary>
        /// <param name="className">The name of the class.</param>
        /// <returns>The <see cref="IClass" /> instance.</returns>
        private static IClass GetClass(string className)
        {
            return GeneratorSetupFixture.XmiReaderResult.Packages
                .SelectMany(package => package.QueryPackages())
                .SelectMany(package => package.PackagedElement.OfType<IClass>())
                .Single(x => x.Name == className);
        }
    }
}
