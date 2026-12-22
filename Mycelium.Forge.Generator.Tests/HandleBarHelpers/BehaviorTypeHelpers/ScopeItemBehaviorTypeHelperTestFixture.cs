// ------------------------------------------------------------------------------------------------
// <copyright file="ScopeItemBehaviorTypeHelperTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.Tests.HandleBarHelpers.BehaviorTypeHelpers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;

    using Mycelium.Forge.Generator.Constants;
    using Mycelium.Forge.Generator.DataLoaders.PermissionModels;
    using Mycelium.Forge.Generator.HandleBarHelpers.BehaviorTypeHelpers;

    using uml4net.Extensions;
    using uml4net.Packages;
    using uml4net.StructuredClassifiers;

    [TestFixture]
    public class ScopeItemBehaviorTypeHelperTestFixture
    {
        private ScopeItemBehaviorTypeHelper helper;
        private IClass addressClass;
        private EntityPermissionDefinition definition;
        private EntityBehaviorDefinition behavior;

        [SetUp]
        public void SetUp()
        {
            this.helper = new ScopeItemBehaviorTypeHelper();

            this.addressClass = GeneratorSetupFixture.XmiReaderResult.Packages
                .SelectMany(package => package.QueryPackages())
                .SelectMany(package => package.PackagedElement.OfType<IClass>())
                .Single(x => x.Name == "Address");

            this.definition = new EntityPermissionDefinition
            {
                EntityName = "Address",
                OwnerProperty = "Owner"
            };

            this.behavior = new EntityBehaviorDefinition
            {
                EntityName = "Address",
                BehaviorType = BehaviorTypes.ScopeItem,
                Configuration = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    { ConfigurationKeys.PersonalManagePermission, "ManageOwnProfile" },
                    { ConfigurationKeys.PlatformManagePermission, "ManageOrganizations" }
                }
            };
        }

        [Test]
        public void VerifyHandlesOperation()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.helper.HandlesOperation(Operations.Create), Is.True);
                Assert.That(this.helper.HandlesOperation(Operations.Read), Is.True);
                Assert.That(this.helper.HandlesOperation(Operations.Update), Is.True);
                Assert.That(this.helper.HandlesOperation(Operations.Delete), Is.True);
            }
        }

        [Test]
        public void VerifyIsAsyncMethod()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.helper.IsAsyncMethod(Operations.Create), Is.True);
                Assert.That(this.helper.IsAsyncMethod(Operations.Read), Is.True);
                Assert.That(this.helper.IsAsyncMethod(Operations.Update), Is.True);
                Assert.That(this.helper.IsAsyncMethod(Operations.Delete), Is.True);
            }
        }

        [Test]
        public void VerifyGetAdditionalUsings()
        {
            var usings = this.helper.GetAdditionalUsings(this.definition, this.behavior).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(usings, Has.Count.EqualTo(1));
                Assert.That(usings, Does.Contain("Mycelium.Forge.Dal.Services"));
            }
        }

        [Test]
        public void VerifyWriteIsAllowedToCreate()
        {
            var configuredBuilder = new StringBuilder();
            this.helper.WriteIsAllowedToCreate(configuredBuilder, this.addressClass, this.definition, this.behavior);
            var configuredGenerated = configuredBuilder.ToString();

            var emptyBehavior = new EntityBehaviorDefinition
            {
                EntityName = "Address",
                BehaviorType = BehaviorTypes.ScopeItem,
                Configuration = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            };

            var emptyBuilder = new StringBuilder();
            new ScopeItemBehaviorTypeHelper().WriteIsAllowedToCreate(emptyBuilder, this.addressClass, this.definition, emptyBehavior);
            var emptyGenerated = emptyBuilder.ToString();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(configuredGenerated, Does.Contain("ScopeItemPermissionHelper.IsAllowedToManageScopeItem(userContext, toCreate.Owner, this.scopeService, \"address\", transaction, PermissionKind.ManageOwnProfile, PermissionKind.ManageOrganizations)"));
                Assert.That(emptyGenerated, Does.Contain(", null, null);"));
            }
        }

        [Test]
        public void VerifyWriteIsAllowedToRead()
        {
            var stringBuilder = new StringBuilder();
            this.helper.WriteIsAllowedToRead(stringBuilder, this.addressClass, this.definition, this.behavior);
            var generated = stringBuilder.ToString();

            Assert.That(generated, Does.Contain("ScopeItemPermissionHelper.IsAllowedToReadScopeItem(userContext, thing.Owner, this.scopeService, \"address\", transaction)"));
        }

        [Test]
        public void VerifyWriteIsAllowedToUpdate()
        {
            var configuredBuilder = new StringBuilder();
            this.helper.WriteIsAllowedToUpdate(configuredBuilder, this.addressClass, this.definition, this.behavior, []);
            var configuredGenerated = configuredBuilder.ToString();

            var emptyBehavior = new EntityBehaviorDefinition
            {
                EntityName = "Address",
                BehaviorType = BehaviorTypes.ScopeItem,
                Configuration = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            };

            var emptyBuilder = new StringBuilder();
            new ScopeItemBehaviorTypeHelper().WriteIsAllowedToUpdate(emptyBuilder, this.addressClass, this.definition, emptyBehavior, []);
            var emptyGenerated = emptyBuilder.ToString();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(configuredGenerated, Does.Contain("PermissionKind.ManageOwnProfile"));
                Assert.That(configuredGenerated, Does.Contain("PermissionKind.ManageOrganizations"));
                Assert.That(configuredGenerated, Does.Contain("PermissionGuard.GuardPermission(userContext, PermissionKind.ManageOrganizations)"));
                Assert.That(emptyGenerated, Does.Contain(", null, null)"));
                Assert.That(emptyGenerated, Does.Contain("Error.Forbidden(description: \"Access denied: cannot reassign address owner.\")"));
            }
        }

        [Test]
        public void VerifyWriteIsAllowedToDelete()
        {
            var configuredBuilder = new StringBuilder();
            this.helper.WriteIsAllowedToDelete(configuredBuilder, this.addressClass, this.definition, this.behavior);
            var configuredGenerated = configuredBuilder.ToString();

            var emptyBehavior = new EntityBehaviorDefinition
            {
                EntityName = "Address",
                BehaviorType = BehaviorTypes.ScopeItem,
                Configuration = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            };

            var emptyBuilder = new StringBuilder();
            new ScopeItemBehaviorTypeHelper().WriteIsAllowedToDelete(emptyBuilder, this.addressClass, this.definition, emptyBehavior);
            var emptyGenerated = emptyBuilder.ToString();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(configuredGenerated, Does.Contain("ScopeItemPermissionHelper.IsAllowedToManageScopeItem(userContext, thing.Owner, this.scopeService, \"address\", transaction, PermissionKind.ManageOwnProfile, PermissionKind.ManageOrganizations)"));
                Assert.That(emptyGenerated, Does.Contain(", null, null);"));
            }
        }

        [Test]
        public void VerifyBuildReadFilterPredicate()
        {
            var unrestrictedPredicate = this.helper.BuildReadFilterPredicate(this.addressClass, this.definition, this.behavior, _ => string.Empty);

            var mixedPredicate = this.helper.BuildReadFilterPredicate(this.addressClass, this.definition, this.behavior, entityName => entityName == "Organization" ? "    @canRead = true\n\n        OR organization.is_public = true" : string.Empty);

            var concretePackage = new Package { Name = "ConcreteTest" };
            var concreteAddress = new Class { Name = "Address" };
            var concreteScope = new Class { Name = "Scope", IsAbstract = false };
            concretePackage.PackagedElement.Add(concreteAddress);
            concretePackage.PackagedElement.Add(concreteScope);
            var concretePredicate = this.helper.BuildReadFilterPredicate(concreteAddress, this.definition, this.behavior, _ => "scope.id = @callerAccountId");

            var standaloneAddress = new Class { Name = "Address" };

            var missingScopePackage = new Package { Name = "MissingScopeTest" };
            var missingScopeAddress = new Class { Name = "Address" };
            missingScopePackage.PackagedElement.Add(missingScopeAddress);

            var emptyAbstractPackage = new Package { Name = "EmptyAbstractTest" };
            var emptyAbstractAddress = new Class { Name = "Address" };
            var emptyAbstractScope = new Class { Name = "Scope", IsAbstract = true };
            emptyAbstractPackage.PackagedElement.Add(emptyAbstractAddress);
            emptyAbstractPackage.PackagedElement.Add(emptyAbstractScope);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unrestrictedPredicate, Is.EqualTo(string.Empty));
                Assert.That(mixedPredicate, Does.Contain("EXISTS (SELECT 1 FROM forge.account AS account WHERE account.id = address.owner)"));
                Assert.That(mixedPredicate, Does.Contain("OR EXISTS (SELECT 1 FROM forge.organization AS organization INNER JOIN forge.thing AS thing ON thing.id = organization.id WHERE organization.id = address.owner AND (\r\n                        @canRead = true\r\n\r\n                            OR organization.is_public = true\r\n                    ))"));
                Assert.That(concretePredicate, Does.Contain("EXISTS (SELECT 1 FROM forge.scope AS scope INNER JOIN forge.thing AS thing ON thing.id = scope.id WHERE scope.id = address.owner AND ("));
                Assert.That(() => this.helper.BuildReadFilterPredicate(standaloneAddress, this.definition, this.behavior, _ => string.Empty), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("has no root package"));
                Assert.That(() => this.helper.BuildReadFilterPredicate(missingScopeAddress, this.definition, this.behavior, _ => string.Empty), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("was not found in the model"));
                Assert.That(() => this.helper.BuildReadFilterPredicate(emptyAbstractAddress, this.definition, this.behavior, _ => string.Empty), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("has no concrete subclasses"));
            }
        }
    }
}
