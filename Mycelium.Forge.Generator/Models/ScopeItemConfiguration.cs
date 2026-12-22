// ------------------------------------------------------------------------------------------------
// <copyright file="ScopeItemConfiguration.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.Models
{
    using Mycelium.Forge.Generator.Constants;
    using Mycelium.Forge.Generator.DataLoaders.PermissionModels;
    using Mycelium.Forge.Generator.Extensions;

    /// <summary>
    /// Configuration class holding resolved values for scope item permission behavior.
    /// </summary>
    public class ScopeItemConfiguration : BehaviorConfigurationBase, IScopeConfiguration
    {
        /// <summary>
        /// The fixed scope entity name bound to <see cref="ScopeItemConfiguration" />.
        /// </summary>
        private const string ScopeEntityName = "Scope";

        /// <summary>
        /// Initializes a new instance of the <see cref="ScopeItemConfiguration" /> class.
        /// </summary>
        /// <param name="definition">The entity permission definition.</param>
        /// <param name="behavior">The entity behavior definition.</param>
        public ScopeItemConfiguration(EntityPermissionDefinition definition, EntityBehaviorDefinition behavior)
            : base(definition, behavior)
        {
            var config = behavior.Configuration;

            var ownerProp = config.TryGetValue(ConfigurationKeys.OwnerProperty, out var op) && !string.IsNullOrWhiteSpace(op) ? op : definition.OwnerProperty;

            if (string.IsNullOrWhiteSpace(ownerProp))
            {
                throw new InvalidOperationException($"Entity '{this.EntityName}' with ScopeItem behavior must configure '{ConfigurationKeys.OwnerProperty}' or have an OwnerProperty in entity permissions.");
            }

            var personalManage = GetValue(config, ConfigurationKeys.PersonalManagePermission, string.Empty, true);
            var platformManage = GetValue(config, ConfigurationKeys.PlatformManagePermission, string.Empty, true);

            this.ScopeEntity = ScopeEntityName;
            this.ScopeServiceField = FormatServiceField(ScopeEntityName);
            this.OwnerProperty = ownerProp;
            this.OwnerColumn = ownerProp.ToSnakeCase();
            this.PersonalManagePermission = personalManage;
            this.PlatformManagePermission = platformManage;
        }

        /// <summary>
        /// Gets the scope entity name.
        /// </summary>
        public string ScopeEntity { get; }

        /// <summary>
        /// Gets the injected domain service field name for the scope entity.
        /// </summary>
        public string ScopeServiceField { get; }

        /// <summary>
        /// Gets the owner property name on the scope item.
        /// </summary>
        public string OwnerProperty { get; }

        /// <summary>
        /// Gets the SQL column name for the owner property on the scope item.
        /// </summary>
        public string OwnerColumn { get; }

        /// <summary>
        /// Gets the permission required to manage personal scope items.
        /// </summary>
        public string PersonalManagePermission { get; }

        /// <summary>
        /// Gets the permission required to manage items as a platform administrator.
        /// </summary>
        public string PlatformManagePermission { get; }
    }
}
