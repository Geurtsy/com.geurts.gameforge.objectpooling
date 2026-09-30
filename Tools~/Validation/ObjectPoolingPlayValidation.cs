// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Exercises actual engine Play sessions under all four reload configurations in the marked fixture.</summary>
public sealed class ObjectPoolingPlayValidation
{
    /// <summary>Runs with ordinary domain and scene reload.</summary>
    [UnityTest] public IEnumerator ReloadDomainAndScene() => Run(EnterPlayModeOptions.None);
    /// <summary>Runs without domain reload.</summary>
    [UnityTest] public IEnumerator PreserveDomain() => Run(EnterPlayModeOptions.DisableDomainReload);
    /// <summary>Runs without scene reload.</summary>
    [UnityTest] public IEnumerator PreserveScene() => Run(EnterPlayModeOptions.DisableSceneReload);
    /// <summary>Runs with both reload operations disabled.</summary>
    [UnityTest] public IEnumerator PreserveDomainAndScene() => Run(EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload);
    private static IEnumerator Run(EnterPlayModeOptions options)
    {
        Assert.That(System.IO.File.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "OBJECT_POOLING_VALIDATION_ONLY.txt")), Is.True);
        EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = options;
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Boot/SCN_BigBang.unity");
        yield return new EnterPlayMode();
        float deadline = Time.realtimeSinceStartup + 120;
        while (!ObjectPoolingPlayerProbe.Complete && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(ObjectPoolingPlayerProbe.Complete, Is.True, "Runtime probe timed out.");
        Assert.That(ObjectPoolingPlayerProbe.Failure, Is.Null);
        yield return new ExitPlayMode();
    }
    /// <summary>Always exits the fixture's Play session, including assertion failure.</summary>
    [UnityTearDown] public IEnumerator Cleanup() { if (EditorApplication.isPlaying) yield return new ExitPlayMode(); }
}
