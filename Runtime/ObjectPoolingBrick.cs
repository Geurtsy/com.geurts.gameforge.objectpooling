// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine.Scripting;
using UnityEngine;

namespace Geurts.GameForge.ObjectPooling
{
    /// <summary>Publishes the runtime pooling provider through God; Editor registration leaves gameplay content unchanged.</summary>
    [Brick, Preserve]
    public sealed class ObjectPoolingBrick : IBrick, IBrickSettingsValidation
    {
        /// <summary>Checks supported saved configuration while disabled or running, without starting services or repairing stored values.</summary>
        /// <param name="json">The complete object payload from this owner's settings envelope.</param>
        public void ValidateSettingsJson(string json) => BrickSettingsStore.ValidateJson<ObjectPoolingSettings>(json);

        /// <summary>The stable Unity Package Manager identity.</summary>
        public const string PackageId = "com.geurts.gameforge.objectpooling";
        /// <summary>The version shared by the package manifest and God registration.</summary>
        public const string PackageVersion = "0.9.10";
        private ObjectPoolingService _service;
        private ObjectPoolingRunner _runner;
        private GameObject _owner;
        /// <summary>The full name displayed in Game Forge God.</summary>
        public const string PackageName = "Geurts Game Forge Object Pooling";

        /// <summary>The package identity used by God's lifecycle coordinator.</summary>
        public string Id => PackageId;
        /// <summary>The package's full display name.</summary>
        public string DisplayName => PackageName;
        /// <summary>The installed implementation version.</summary>
        public string Version => PackageVersion;
        /// <summary>God is the sole mandatory Geurts brick; peer integrations remain optional.</summary>
        public string[] Dependencies => new[] { BrickHost.GodId };

        /// <summary>Starts runtime pooling, authored catalogue registration and owned diagnostic registrations during Play.</summary>
        /// <param name="context">God-owned capability, settings and resource lifetime.</param>
        public void Start(BrickContext context)
        {
            if (!Application.isPlaying) return;
            Stop();
            try
            {
                var settings = context.Settings.Load<ObjectPoolingSettings>(PackageId);
                _service = new ObjectPoolingService(settings);
                _owner = ForgeBootstrap.CreateRuntimeHost("CTRL_ObjectPooling_Scheduler");
                _runner = _owner.AddComponent<ObjectPoolingRunner>(); _runner.Service = _service;
                var binding = ObjectPoolBootstrapCatalogue.Find(_owner.scene);
                // Unmigrated projects retain their existing persisted Resources contract.
                var catalogue = binding ? binding.RequireCatalogue() : Resources.Load<ObjectPoolCatalogue>(settings.CatalogueResource);
                if (catalogue)
                {
                    foreach (var definition in catalogue.Definitions) Require(_service.Register(definition));
                    foreach (var definition in catalogue.PersistentStartup)
                    {
                        Require(_service.Register(definition));
                        if (definition.Lifetime != POOL_LIFETIME.PERSISTENT) throw new System.InvalidOperationException("Startup pool definitions must be persistent.");
                        if (definition.Preparation == POOL_PREPARATION.OWNER_ACTIVATION) _ = _service.PrepareAsync(definition.Identifier, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                    }
                }
                context.Provide<IForgeObjectPooling>(_service);
                context.Own(ForgeDiagnostics.Register(new ForgeInspection { Owner = PackageId, Id = "ObjectPooling.State", Label = "Object Pooling", Audience = FORGE_AUDIENCE.DEVELOPER, Read = ObjectPoolingRuntime.Describe }));
                context.Own(ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = PackageId, Id = "ObjectPooling.Ownership", Description = "Checks local ownership counts without spawning.", Run = ReadOwnershipHealth }));
                ObjectPoolSceneConfiguration.RebindExisting();
            }
            catch { Stop(); throw; }
        }

        /// <summary>Reads the ownership snapshot once so the severity and message describe the same state.</summary>
        /// <returns>The diagnostic result for the current runtime snapshot.</returns>
        private static ForgeCheckResult ReadOwnershipHealth()
        {
            string message = ObjectPoolingRuntime.Validate();
            var status = message.StartsWith("Pass:", System.StringComparison.Ordinal)
                ? FORGE_CHECK_STATUS.PASS
                : FORGE_CHECK_STATUS.WARNING;
            return new ForgeCheckResult("ObjectPooling.Ownership", status, message);
        }

        /// <summary>Stops brick setup when an owned pool operation reports failure.</summary>
        /// <param name="result">The result of the required setup operation.</param>
        private static void Require(ForgePoolResult result) { if (!result.Success) throw new System.InvalidOperationException(result.Code + ": " + result.Message); }

        /// <summary>Immediately invalidates runtime work and safely releases owned resources, including partial startup.</summary>
        public void Stop()
        {
            _service?.Dispose(); _service = null;
            if (_runner) _runner.Service = null;
            if (_owner) { _owner.SetActive(false); Object.Destroy(_owner); }
            _runner = null; _owner = null;
        }
    }
}
