// ------------------------------------------------------------------------------------------------
// <copyright file="ModelConstants.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator
{
    /// <summary>
    /// Provides shared model and schema constant values used across the code generators.
    /// </summary>
    public static class ModelConstants
    {
        /// <summary>
        /// The name of the root Thing class in the model and database schema.
        /// </summary>
        public const string ThingName = "Thing";

        /// <summary>
        /// A double newline string used to separate code blocks in generated output.
        /// </summary>
        public const string DoubleNewLine = "\r\n\r\n";

        /// <summary>
        /// The name of the Mycelium UML profile.
        /// </summary>
        public const string MyceliumProfileName = "Mycelium";

        /// <summary>
        /// The name of the <c>&lt;&lt;index&gt;&gt;</c> stereotype in the Mycelium profile.
        /// </summary>
        public const string IndexStereotypeName = "index";

        /// <summary>
        /// The name of the <c>&lt;&lt;managed&gt;&gt;</c> stereotype in the Mycelium profile.
        /// </summary>
        public const string ManagedStereotypeName = "managed";

        /// <summary>
        /// The name of the Enterprise Architect tagged value specifying managed actions on a property.
        /// </summary>
        public const string OnActionTaggedValueName = "onAction";

        /// <summary>
        /// The <c>onAction</c> token indicating a property is managed on creation.
        /// </summary>
        public const string OnCreateAction = "OnCreate";

        /// <summary>
        /// The <c>onAction</c> token indicating a property is managed on update.
        /// </summary>
        public const string OnUpdateAction = "OnUpdate";

        /// <summary>
        /// The name of the Account class in the model.
        /// </summary>
        public const string AccountName = "Account";
    }
}
