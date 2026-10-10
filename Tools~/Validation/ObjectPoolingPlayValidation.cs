// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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
    /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
    [UnityTest] public IEnumerator ReloadDomainAndScene() => Run(EnterPlayModeOptions.None);
    /// <summary>Runs without domain reload.</summary>
    /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
    [UnityTest] public IEnumerator PreserveDomain() => Run(EnterPlayModeOptions.DisableDomainReload);
    /// <summary>Runs without scene reload.</summary>
    /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
    [UnityTest] public IEnumerator PreserveScene() => Run(EnterPlayModeOptions.DisableSceneReload);
    /// <summary>Runs with both reload operations disabled.</summary>
    /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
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
    /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
    [UnityTearDown] public IEnumerator Cleanup() { if (EditorApplication.isPlaying) yield return new ExitPlayMode(); }
}
