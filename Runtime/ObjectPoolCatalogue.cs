// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling
{
    /// <summary>Authoring catalogue whose typed references include definitions and their prefabs in players.</summary>
    public sealed class ObjectPoolCatalogue : ScriptableObject
    {
        [ForgeSection("Definitions"), BoxGroup("Definitions/Values", false), Tooltip("Available definitions. Duplicate identifiers are rejected; identical references are deduplicated.")]
        public ObjectPoolObject[] Definitions = Array.Empty<ObjectPoolObject>();
        [ForgeSection("Startup"), BoxGroup("Startup/Values", false), Tooltip("Persistent definitions selected for owner-activation preparation at service startup.")]
        public ObjectPoolObject[] PersistentStartup = Array.Empty<ObjectPoolObject>();
    }

    /// <summary>Global scalar settings persisted by God's existing JSON store.</summary>
    [Serializable]
    public sealed class ObjectPoolingSettings : IValidatedBrickSettings
    {
        /// <summary>The original Resources key used by existing configuration envelopes.</summary>
        public const string LegacyDefaultCatalogueResource = "GeurtsGameForge/ObjectPoolCatalogue";

        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), Tooltip("Legacy Resources key used only without a typed Bootstrap Catalogue. New scene bindings use a direct reference.")]
        public string CatalogueResource = LegacyDefaultCatalogueResource;
        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), LabelWidth(210), MinValue(1), Tooltip("Shared maximum creations across all spread preparation producers each frame.")]
        public int CreationsPerFrame = 4;
        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), LabelWidth(210), MinValue(0.01), Tooltip("Shared unscaled millisecond budget, checked between creations.")]
        public float PreparationMilliseconds = 2;
        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), LabelWidth(210), MinValue(0.01), Tooltip("Unscaled interval between idle candidate checks.")]
        public float ShrinkInterval = 1;
        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), LabelWidth(210), MinValue(1), Tooltip("Shared maximum shrink destructions per frame.")]
        public int DestructionsPerFrame = 2;
        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), Tooltip("Emit detailed Developer lifecycle records; disabled by default.")]
        public bool DetailedLogging;
        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), LabelWidth(210), MinValue(0), Tooltip("Initial quantity used for new Editor drafts only.")]
        public int DefaultInitial = 10;
        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), LabelWidth(210), MinValue(0), Tooltip("Minimum retained quantity used for new Editor drafts only.")]
        public int DefaultMinimum = 10;
        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), LabelWidth(210), MinValue(1), Tooltip("Maximum total quantity used for new Editor drafts only.")]
        public int DefaultMaximum = 100;
        /// <summary>Checks scheduler budgets and catalogue lookup configuration without loading assets or changing values.</summary>
        /// <returns>An unsupported configuration reason, or null for supported scalar settings.</returns>
        public string ValidateSettings() => string.IsNullOrWhiteSpace(CatalogueResource) || CatalogueResource.Contains("\\") || CatalogueResource.Split('/').Any(part => part.Length == 0 || part == "." || part == "..")
            ? "Choose a nonempty relative catalogue Resources key without traversal." : Validate();
        /// <summary>Validates budgets before a service starts.</summary>
        /// <returns>An actionable invalid-input reason, or an empty string/null for supported values as defined by this owner.</returns>
        public string Validate() => DefaultMinimum < 0 || DefaultInitial < DefaultMinimum || DefaultMaximum < DefaultInitial || DefaultMaximum < 1 || CreationsPerFrame < 1 || DestructionsPerFrame < 1 || !ObjectPoolObject.Finite(PreparationMilliseconds) || PreparationMilliseconds <= 0 || !ObjectPoolObject.Finite(ShrinkInterval) || ShrinkInterval <= 0
            ? "Scheduler budgets must be positive and finite." : "";
    }
}
