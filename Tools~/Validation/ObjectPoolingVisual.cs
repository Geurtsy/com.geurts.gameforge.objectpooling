// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.ObjectPooling.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>Explicit visual inspection helper, confined to the marked validation project.</summary>
[InitializeOnLoad]
public static class ObjectPoolingVisual
{
    private static string Root => Path.GetDirectoryName(Application.dataPath);
    private static string Command => Path.Combine(Root, "Library/ObjectPoolingVisualCommand.txt");
    static ObjectPoolingVisual() { if (File.Exists(Path.Combine(Root, "OBJECT_POOLING_VALIDATION_ONLY.txt"))) EditorApplication.update += Update; }
    /// <summary>Shows the real isolated package window for native inspection.</summary>
    public static void Open()
    {
        if (!File.Exists(Path.Combine(Root, "OBJECT_POOLING_VALIDATION_ONLY.txt"))) throw new InvalidOperationException("Isolated validation marker required.");
        ObjectPoolingWindow.Open(); var window = EditorWindow.GetWindow<ObjectPoolingWindow>(); window.position = new Rect(80, 80, 1000, 760); window.Focus();
        File.WriteAllText(Path.Combine(Root, "../Evidence/VisualEnvironment.txt"), "Unity=" + Application.unityVersion + "\nDarkHost=" + EditorGUIUtility.isProSkin + "\nPixelsPerPoint=" + EditorGUIUtility.pixelsPerPoint + "\n");
    }
    private static void Update()
    {
        if (!File.Exists(Command)) return;
        string command; try { command = File.ReadAllText(Command).Trim(); File.Delete(Command); } catch (IOException) { return; }
        if (command == "narrow") { var window = EditorWindow.GetWindow<ObjectPoolingWindow>(); window.position = new Rect(80, 80, 380, 760); window.Focus(); }
        if (command == "normal") { var window = EditorWindow.GetWindow<ObjectPoolingWindow>(); window.position = new Rect(80, 80, 1000, 760); window.Focus(); }
        if (command == "quit") EditorApplication.Exit(0);
    }
}
