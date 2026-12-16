// ------------------------------------------------------------------------------------------------
// <copyright file="SqlSchemaHelperTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.Tests.HandleBarHelpers
{
    using System;
    using System.Linq;

    using HandlebarsDotNet;
    using HandlebarsDotNet.Helpers;

    using Mycelium.Forge.Generator.HandleBarHelpers;

    using uml4net;
    using uml4net.Classification;
    using uml4net.CommonStructure;
    using uml4net.Extensions;
    using uml4net.Packages;
    using uml4net.Profiling;
    using uml4net.SimpleClassifiers;
    using uml4net.StructuredClassifiers;
    using uml4net.Values;

    [TestFixture]
    public class SqlSchemaHelperTestFixture
    {
        private IHandlebars handlebars;
        private IClass accountClass;
        private IClass organizationClass;
        private IClass thingClass;

        [SetUp]
        public void SetUp()
        {
            this.handlebars = Handlebars.CreateSharedEnvironment();
            HandlebarsHelpers.Register(this.handlebars);
            this.handlebars.RegisterSqlSchemaHelpers();

            this.accountClass = GetClass("Account");
            this.organizationClass = GetClass("Organization");
            this.thingClass = GetClass("Thing");
        }

        [Test]
        public void VerifyDeleteBaseTableTriggerFunctions()
        {
            var template = this.handlebars.Compile("{{#Forge.SQL.DeleteBaseTableTriggerFunctions this}}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => template("not-a-collection"), Throws.TypeOf<HandlebarsException>());

                var allClasses = GeneratorSetupFixture.XmiReaderResult.Packages
                    .SelectMany(package => package.QueryPackages())
                    .SelectMany(package => package.PackagedElement.OfType<IClass>())
                    .ToList();

                var result = template(allClasses);
                Assert.That(result, Does.Contain("CREATE OR REPLACE FUNCTION forge.scope_delete()"));
                Assert.That(result, Does.Contain("EXECUTE 'DELETE FROM forge.scope WHERE id = $1' USING OLD.id;"));
            }
        }

        [Test]
        public void VerifyRegisterSqlSchemaHelpers()
        {
            Assert.That(() => SqlSchemaHelper.RegisterSqlSchemaHelpers(null!), Throws.TypeOf<ArgumentNullException>());
        }

        [Test]
        public void VerifyWriteBaseTableDeleteTriggers()
        {
            var template = this.handlebars.Compile("{{#Forge.SQL.WriteBaseTableDeleteTriggers this}}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => template("not-a-class"), Throws.TypeOf<HandlebarsException>());

                var thingResult = template(this.thingClass);
                Assert.That(thingResult, Is.Empty);

                var accountResult = template(this.accountClass);
                Assert.That(accountResult, Does.Contain("CREATE OR REPLACE TRIGGER trg_scope_on_account_delete"));
                Assert.That(accountResult, Does.Contain("AFTER DELETE ON forge.account"));
                Assert.That(accountResult, Does.Contain("EXECUTE FUNCTION forge.scope_delete()"));
            }
        }

        [Test]
        public void VerifyWriteBasicTableDefinitions()
        {
            var template = this.handlebars.Compile("{{#Forge.SQL.WriteBasicTableDefinitions this}}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => template("not-a-class"), Throws.TypeOf<HandlebarsException>());

                var thingResult = template(this.thingClass);
                Assert.That(thingResult, Is.Empty);

                var accountResult = template(this.accountClass);
                Assert.That(accountResult, Does.Contain("CREATE TABLE forge.account"));
                Assert.That(accountResult, Does.Contain("id uuid NOT NULL"));
                Assert.That(accountResult, Does.Contain("owner uuid NOT NULL"));
                Assert.That(accountResult, Does.Contain("PRIMARY KEY (id)"));
            }
        }

        [Test]
        public void VerifyWriteBasicTableThingConstraints()
        {
            var template = this.handlebars.Compile("{{#Forge.SQL.WriteBasicTableThingConstraints this}}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => template("not-a-class"), Throws.TypeOf<HandlebarsException>());

                var thingResult = template(this.thingClass);
                Assert.That(thingResult, Is.Empty);

                var accountResult = template(this.accountClass);
                Assert.That(accountResult, Does.Contain("ALTER TABLE forge.account ADD CONSTRAINT account_thing_fk_source FOREIGN KEY (id) REFERENCES forge.thing (id)"));
            }
        }

        [Test]
        public void VerifyWriteBasicTableThingDeleteTriggers()
        {
            var template = this.handlebars.Compile("{{#Forge.SQL.WriteBasicTableThingDeleteTriggers this}}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => template("not-a-class"), Throws.TypeOf<HandlebarsException>());

                var thingResult = template(this.thingClass);
                Assert.That(thingResult, Is.Empty);

                var accountResult = template(this.accountClass);
                Assert.That(accountResult, Does.Contain("CREATE OR REPLACE TRIGGER trg_thing_delete"));
                Assert.That(accountResult, Does.Contain("AFTER DELETE ON forge.account"));
                Assert.That(accountResult, Does.Contain("EXECUTE FUNCTION forge.thing_delete()"));
            }
        }

        [Test]
        public void VerifyWriteManyToManyTableDefinitionsAndConstraints()
        {
            var template = this.handlebars.Compile("{{#Forge.SQL.WriteManyToManyTableDefinitionsAndConstraints this}}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => template("not-a-class"), Throws.TypeOf<HandlebarsException>());

                var thingResult = template(this.thingClass);
                Assert.That(thingResult, Is.Empty);

                var orgResult = template(this.organizationClass);
                Assert.That(orgResult, Does.Contain("CREATE TABLE forge.organization_administrator__account"));
                Assert.That(orgResult, Does.Contain("CREATE TABLE forge.organization_member__account"));

                var accountResult = template(this.accountClass);
                Assert.That(accountResult, Is.Empty);
            }
        }

        [Test]
        public void VerifyWriteNormalReferenceConstraints()
        {
            var template = this.handlebars.Compile("{{#Forge.SQL.WriteNormalReferenceConstraints this}}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => template("not-a-class"), Throws.TypeOf<HandlebarsException>());

                var thingResult = template(this.thingClass);
                Assert.That(thingResult, Is.Empty);

                var accountResult = template(this.accountClass);
                Assert.That(accountResult, Does.Contain("ALTER TABLE forge.account ADD CONSTRAINT"));
                Assert.That(accountResult, Does.Contain("CREATE INDEX"));
            }
        }

        [Test]
        public void VerifyWriteIndexableValuePropertyIndexes()
        {
            var template = this.handlebars.Compile("{{#Forge.SQL.WriteIndexableValuePropertyIndexes this}}");

            var licenseClass = GetClass("License");
            var namespaceClass = GetClass("Namespace");
            var apiKeyClass = GetClass("APIKey");
            var countryClass = GetClass("Country");

            var cache = new XmiElementCache();
            var stringType = new PrimitiveType { XmiId = "sql-type-string", Name = "String", Cache = cache };
            cache.TryAdd(stringType);

            var syntheticPackage = new Package { XmiId = "sql-pkg", Name = "SyntheticSql", Cache = cache };
            cache.TryAdd(syntheticPackage);

            var syntheticNamespace = new Class { XmiId = "sql-cls-namespace", Name = "Namespace", IsAbstract = true, Cache = cache };
            var syntheticScope = new Class { XmiId = "sql-cls-scope", Name = "Scope", IsAbstract = true, Cache = cache };
            var syntheticAccount = new Class { XmiId = "sql-cls-account", Name = "Account", IsAbstract = false, Cache = cache };
            var syntheticOrganization = new Class { XmiId = "sql-cls-organization", Name = "Organization", IsAbstract = false, Cache = cache };
            var syntheticForge = new Class { XmiId = "sql-cls-forge", Name = "Forge", IsAbstract = false, Cache = cache };
            var syntheticOwnedPackage = new Class { XmiId = "sql-cls-package", Name = "Package", IsAbstract = false, Cache = cache };

            syntheticPackage.PackagedElement.Add(syntheticNamespace);
            syntheticPackage.PackagedElement.Add(syntheticScope);
            syntheticPackage.PackagedElement.Add(syntheticAccount);
            syntheticPackage.PackagedElement.Add(syntheticOrganization);
            syntheticPackage.PackagedElement.Add(syntheticForge);
            syntheticPackage.PackagedElement.Add(syntheticOwnedPackage);

            cache.TryAdd(syntheticNamespace);
            cache.TryAdd(syntheticScope);
            cache.TryAdd(syntheticAccount);
            cache.TryAdd(syntheticOrganization);
            cache.TryAdd(syntheticForge);
            cache.TryAdd(syntheticOwnedPackage);

            var shortNameProperty = new Property { XmiId = "sql-prop-shortname", Name = "shortName", Type = stringType, Cache = cache };
            syntheticNamespace.OwnedAttribute.Add(shortNameProperty);
            cache.TryAdd(shortNameProperty);
            cache.AddStereoTypeApplication(shortNameProperty, new StereoTypeApplication { ProfileName = "Mycelium", StereoTypeName = "index" });

            AddGeneralization(cache, "sql-gen-scope-namespace", syntheticScope, syntheticNamespace);
            AddGeneralization(cache, "sql-gen-account-scope", syntheticAccount, syntheticScope);
            AddGeneralization(cache, "sql-gen-organization-scope", syntheticOrganization, syntheticScope);
            AddGeneralization(cache, "sql-gen-forge-namespace", syntheticForge, syntheticNamespace);
            AddGeneralization(cache, "sql-gen-package-namespace", syntheticOwnedPackage, syntheticNamespace);

            var expression = new OpaqueExpression { XmiId = "sql-c-scope-expr", Cache = cache };
            expression.Body.Add("inv uniqueScope: Scope.allInstances()->isUnique(shortName)");
            cache.TryAdd(expression);

            var constraint = new Constraint { XmiId = "sql-c-scope", Name = "uniqueScope", Cache = cache };
            constraint.Specification.Add(expression);
            syntheticScope.OwnedRule.Add(constraint);
            cache.TryAdd(constraint);

            var licenseResult = template(licenseClass);
            var namespaceResult = template(namespaceClass);
            var apiKeyResult = template(apiKeyClass);
            var countryResult = template(countryClass);
            var syntheticScopeResult = template(syntheticScope);
            var syntheticNamespaceResult = template(syntheticNamespace);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => template("not-a-class"), Throws.TypeOf<HandlebarsException>());
                Assert.That(template(this.thingClass), Is.Empty);

                Assert.That(licenseResult, Does.Contain("CREATE UNIQUE INDEX uq_license_spdx_identifier"));
                Assert.That(namespaceResult, Does.Contain("CREATE UNIQUE INDEX uq_namespace_name"));
                Assert.That(namespaceResult, Does.Contain("CREATE UNIQUE INDEX uq_namespace_short_name"));
                Assert.That(apiKeyResult, Does.Contain("CREATE INDEX idx_api_key_name"));
                Assert.That(apiKeyResult, Does.Not.Contain("CREATE UNIQUE INDEX uq_api_key_name"));
                Assert.That(countryResult, Does.Contain("CREATE INDEX idx_country_name"));
                Assert.That(countryResult, Does.Not.Contain("alpha2_code"));
                Assert.That(countryResult, Does.Not.Contain("alpha2Code"));

                Assert.That(syntheticScopeResult, Does.Contain("CREATE UNIQUE INDEX uq_scope_short_name ON forge.thing ((data ->> 'shortName')) WHERE class_kind IN ('Account', 'Organization');"));
                Assert.That(syntheticNamespaceResult, Does.Contain("CREATE INDEX idx_namespace_short_name ON forge.thing ((data ->> 'shortName')) WHERE class_kind IN ('Forge', 'Package');"));
                Assert.That(syntheticNamespaceResult, Does.Not.Contain("Account"));
                Assert.That(syntheticNamespaceResult, Does.Not.Contain("Organization"));
            }
        }

        private static void AddGeneralization(XmiElementCache cache, string xmiId, Class specific, Class general)
        {
            var generalization = new Generalization { XmiId = xmiId, Specific = specific, General = general, Cache = cache };
            specific.Generalization.Add(generalization);
            cache.TryAdd(generalization);
        }

        /// <summary>
        /// Retrieves a class from the model by name.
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
