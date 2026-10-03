// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling
{
    /// <summary>Resources-backed project content; direct references include definitions and their prefabs in players.</summary>
    public sealed class ObjectPoolCatalogue : ScriptableObject
    {
        [ForgeSection("Definitions"), BoxGroup("Definitions/Values", false), Tooltip("Available definitions. Duplicate identifiers are rejected; identical references are deduplicated.")]
        public ObjectPoolObject[] Definitions = Array.Empty<ObjectPoolObject>();
        [ForgeSection("Startup"), BoxGroup("Startup/Values", false), Tooltip("Persistent definitions selected for owner-activation preparation at service startup.")]
        public ObjectPoolObject[] PersistentStartup = Array.Empty<ObjectPoolObject>();
    }

    /// <summary>Global scalar settings persisted by God's existing JSON store.</summary>
    [Serializable]
    public sealed class ObjectPoolingSettings
    {
        [ForgeSection("Settings"), BoxGroup("Settings/Values", false), Tooltip("Resources key of the authored catalogue, without extension.")]
        public string CatalogueResource = "GeurtsGameForge/ObjectPoolCatalogue";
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
        /// <summary>Validates budgets before a service starts.</summary>
        public string Validate() => DefaultMinimum < 0 || DefaultInitial < DefaultMinimum || DefaultMaximum < DefaultInitial || DefaultMaximum < 1 || CreationsPerFrame < 1 || DestructionsPerFrame < 1 || !ObjectPoolObject.Finite(PreparationMilliseconds) || PreparationMilliseconds <= 0 || !ObjectPoolObject.Finite(ShrinkInterval) || ShrinkInterval <= 0
            ? "Scheduler budgets must be positive and finite." : "";
    }
}
