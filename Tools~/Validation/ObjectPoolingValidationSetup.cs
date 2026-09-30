// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.God;
using Geurts.GameForge.ObjectPooling;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Only runs inside a marked isolated fixture. Creates real assets through Unity APIs and builds explicit Windows profiles.</summary>
public static class ObjectPoolingValidationSetup
{
    private const string Data = "Assets/_Project/Testing/ObjectPooling";
    private static string Root => Path.GetDirectoryName(Application.dataPath);
    private static string Evidence => Path.GetFullPath(Path.Combine(Root, "../Evidence"));
    /// <summary>Creates prefab, catalogue and scene fixtures without accessing the user's live project.</summary>
    public static void Setup()
    {
        Guard(); Directory.CreateDirectory(Evidence);
        var playerSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var inputHandler = playerSettings.FindProperty("activeInputHandler"); if (inputHandler == null) throw new InvalidOperationException("Input System player setting was not found."); inputHandler.intValue = 1; playerSettings.ApplyModifiedPropertiesWithoutUndo();
        Ensure(Data); Ensure("Assets/_Project/Scenes/Boot"); Ensure("Assets/_Project/Scenes/Test"); Ensure("Assets/_Project/Settings/Resources/GeurtsGameForge");
        var generalObject = new GameObject("General"); generalObject.AddComponent<PoolProbeLifecycle>();
        var general = Definition("General", generalObject); general.Maximum = 1;
        var effectObject = new GameObject("Effect");
        var particle = effectObject.AddComponent<ParticleSystem>(); var main = particle.main; main.loop = false; main.duration = 0.1f; main.startLifetime = 0.05f; main.playOnAwake = true; main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = particle.emission; emission.rateOverTime = 0; emission.SetBursts(new[] { new ParticleSystem.Burst(0, 1) });
        CreateWave(Data + "/CompatibilitySilence.wav"); AssetDatabase.ImportAsset(Data + "/CompatibilitySilence.wav");
        var audio = effectObject.AddComponent<AudioSource>(); audio.playOnAwake = false; audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Data + "/CompatibilitySilence.wav");
        var compatibility = effectObject.AddComponent<ObjectPoolAudioSourceCompatibility>(); var serializedAudio = new SerializedObject(compatibility); serializedAudio.FindProperty("_source").objectReferenceValue = audio; serializedAudio.ApplyModifiedPropertiesWithoutUndo();
        var effect = Definition("Effect", effectObject); effect.ReturnOnCompletion = true; effect.Particles = new[] { effect.Prefab.GetComponent<ParticleSystem>() }; effect.CompletionSources = new MonoBehaviour[] { effect.Prefab.GetComponent<ObjectPoolAudioSourceCompatibility>() };
        var two = new GameObject("Physics 2D"); two.AddComponent<BoxCollider2D>().isTrigger = true; var rb2 = two.AddComponent<Rigidbody2D>(); rb2.gravityScale = 0;
        var physics2D = Definition("Physics2D", two); physics2D.Trigger2D = true; physics2D.AllowedLayers = 1 << 8;
        var three = new GameObject("Physics 3D"); three.AddComponent<BoxCollider>().isTrigger = true; var rb3 = three.AddComponent<Rigidbody>(); rb3.useGravity = false;
        var physics3D = Definition("Physics3D", three); physics3D.Trigger3D = true; physics3D.AllowedLayers = 1 << 8;
        var collisionTwo = new GameObject("Collision 2D"); collisionTwo.AddComponent<BoxCollider2D>(); var collisionRb2 = collisionTwo.AddComponent<Rigidbody2D>(); collisionRb2.gravityScale = 0;
        var collision2D = Definition("Collision2D", collisionTwo); collision2D.Collision2D = true; collision2D.AllowedLayers = 1 << 8; collision2D.MinimumImpact = 5;
        var collisionThree = new GameObject("Collision 3D"); collisionThree.AddComponent<BoxCollider>(); var collisionRb3 = collisionThree.AddComponent<Rigidbody>(); collisionRb3.useGravity = false;
        var collision3D = Definition("Collision3D", collisionThree); collision3D.Collision3D = true; collision3D.AllowedLayers = 1 << 8; collision3D.MinimumImpact = 5;
        var resetObject = new GameObject("Reset"); var resetBody = resetObject.AddComponent<Rigidbody>(); resetBody.useGravity = false; resetBody.linearDamping = .3f; resetBody.angularDamping = .7f; resetBody.constraints = RigidbodyConstraints.FreezeRotationX;
        var resetChild = new GameObject("Reset Child"); resetChild.transform.SetParent(resetObject.transform, false); resetChild.transform.localPosition = Vector3.up; resetChild.AddComponent<TrailRenderer>(); var childBody = resetChild.AddComponent<Rigidbody2D>(); childBody.gravityScale = 0; childBody.bodyType = RigidbodyType2D.Kinematic;
        var reset = Definition("Reset", resetObject); reset.ResetTransforms = new[] { reset.Prefab.transform.GetChild(0) }; reset.ResetActiveStates = new[] { reset.Prefab.transform.GetChild(0).gameObject };
        foreach (var definition in new[] { collision2D, collision3D, reset }) EditorUtility.SetDirty(definition);
        foreach (var definition in new[] { general, effect, physics2D, physics3D }) EditorUtility.SetDirty(definition);
        var catalogue = ScriptableObject.CreateInstance<ObjectPoolCatalogue>(); catalogue.Definitions = new[] { general, effect, physics2D, physics3D }; Save(catalogue, "Assets/_Project/Settings/Resources/GeurtsGameForge/ObjectPoolCatalogue.asset");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var owner = new GameObject("Object Pooling Player Probe"); owner.AddComponent<AudioListener>(); var probe = owner.AddComponent<ObjectPoolingPlayerProbe>();
        var serialized = new SerializedObject(probe); serialized.FindProperty("_general").objectReferenceValue = general; serialized.FindProperty("_effect").objectReferenceValue = effect; serialized.FindProperty("_physics2D").objectReferenceValue = physics2D; serialized.FindProperty("_physics3D").objectReferenceValue = physics3D; serialized.ApplyModifiedPropertiesWithoutUndo();
        serialized.FindProperty("_collision2D").objectReferenceValue = collision2D; serialized.FindProperty("_collision3D").objectReferenceValue = collision3D; serialized.FindProperty("_reset").objectReferenceValue = reset; serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/Boot/SCN_BigBang.unity");
        var readiness = UnityEngine.Object.Instantiate(general); readiness.Identifier = "validation-readiness"; readiness.Initial = 8; readiness.Maximum = 8; readiness.Preparation = POOL_PREPARATION.EXPLICIT; readiness.BlockReadiness = true; Save(readiness, Data + "/Readiness.asset");
        var playground = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var config = new GameObject("Required pooling readiness").AddComponent<ObjectPoolSceneConfiguration>();
        var configData = new SerializedObject(config); var definitions = configData.FindProperty("_definitions"); definitions.arraySize = 1; definitions.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<ObjectPoolObject>(Data + "/Readiness.asset"); configData.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(playground, "Assets/_Project/Scenes/Test/SCN_DevPlayground.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/_Project/Scenes/Boot/SCN_BigBang.unity", true), new EditorBuildSettingsScene("Assets/_Project/Scenes/Test/SCN_DevPlayground.unity", true) };
        var settings = new BrickSettingsStore(Path.Combine(Root, "ProjectSettings/GeurtsGameForge")); settings.SetEnabled("com.geurts.gameforge.sceneloading", false); settings.Save(ObjectPoolingBrick.PackageId, new ObjectPoolingSettings());
        PlayerSettings.companyName = "GeurtsValidation"; PlayerSettings.productName = "ObjectPoolingIsolatedValidation";
        AssetDatabase.SaveAssets(); File.WriteAllText(Path.Combine(Evidence, "Fixture.txt"), "Unity " + Application.unityVersion + "\nGenerated through Unity Editor APIs; two required scenes, four prefab policies, silent AudioSource compatibility fixture.\n");
    }
    /// <summary>Builds a Windows x64 Mono development player using the shared Windows platform profile and explicit scene list.</summary>
    public static void BuildMono() => Build(false);
    /// <summary>Builds a nondevelopment Windows x64 IL2CPP player with High stripping.</summary>
    public static void BuildIL2CPP() => Build(true);
    private static void Build(bool il2cpp)
    {
        Guard(); BuildProfile.SetActiveBuildProfile(null);
        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64)) throw new InvalidOperationException("Windows x64 target switch failed.");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, il2cpp ? ManagedStrippingLevel.High : ManagedStrippingLevel.Low);
        PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
        string name = il2cpp ? "IL2CPP" : "Mono"; string folder = Path.Combine(Evidence, name); Directory.CreateDirectory(folder);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/_Project/Scenes/Boot/SCN_BigBang.unity", "Assets/_Project/Scenes/Test/SCN_DevPlayground.unity" }, target = BuildTarget.StandaloneWindows64, locationPathName = Path.Combine(folder, "ObjectPoolingProbe.exe"), options = il2cpp ? BuildOptions.None : BuildOptions.Development });
        File.WriteAllText(Path.Combine(Evidence, "Build" + name + ".txt"), "Result=" + report.summary.result + "\nErrors=" + report.summary.totalErrors + "\nWarnings=" + report.summary.totalWarnings + "\nProfile=shared Windows platform profile, x64; backend=" + name + "; development=" + !il2cpp + "; stripping=" + (il2cpp ? "High" : "Low") + "\nBytes=" + report.summary.totalSize);
        if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException(name + " build failed.");
    }
    private static ObjectPoolObject Definition(string name, GameObject source)
    {
        source.SetActive(true); string prefabPath = Data + "/" + name + ".prefab"; var prefab = PrefabUtility.SaveAsPrefabAsset(source, prefabPath); UnityEngine.Object.DestroyImmediate(source);
        var definition = ScriptableObject.CreateInstance<ObjectPoolObject>(); definition.Identifier = "validation-" + name; definition.DisplayName = name; definition.Prefab = prefab; definition.Initial = 0; definition.Minimum = 0; definition.Maximum = 10; definition.Shrink = false;
        Save(definition, Data + "/" + name + ".asset"); return AssetDatabase.LoadAssetAtPath<ObjectPoolObject>(Data + "/" + name + ".asset");
    }
    private static void Save(ScriptableObject value, string path) { var existing = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path); if (existing) { EditorUtility.CopySerialized(value, existing); EditorUtility.SetDirty(existing); UnityEngine.Object.DestroyImmediate(value); } else AssetDatabase.CreateAsset(value, path); }
    private static void Ensure(string path) { if (AssetDatabase.IsValidFolder(path)) return; string parent = Path.GetDirectoryName(path).Replace('\\', '/'); Ensure(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path)); }
    private static void Guard() { if (!File.Exists(Path.Combine(Root, "OBJECT_POOLING_VALIDATION_ONLY.txt"))) throw new InvalidOperationException("Refusing to modify an unmarked project."); }
    private static void CreateWave(string path)
    {
        const int samples = 22050; using (var writer = new BinaryWriter(File.Create(path))) { writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + samples * 2); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(44100); writer.Write(88200); writer.Write((short)2); writer.Write((short)16); writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(samples * 2); for (int i = 0; i < samples; i++) writer.Write((short)0); }
    }
}
