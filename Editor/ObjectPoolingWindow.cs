// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEditor.UIElements;

namespace Geurts.GameForge.ObjectPooling.Editor
{
    /// <summary>Unified authoring, isolated preview and live inspection through the shared Forge theme.</summary>
    public sealed class ObjectPoolingWindow : EditorWindow
    {
        private ObjectPoolObject _draft, _selected;
        private ObjectPoolCatalogue _catalogue;
        private UnityEditor.Editor _draftEditor;
        private ObjectPoolingPreview _preview;
        private Label _status, _analysis, _live;
        private VisualElement _list, _draftPanel;
        private string _search = "";
        private ObjectPoolingSettings _settings;
        private PropertyTree _settingsTree;
        private IVisualElementScheduledItem _refresh;
        private ForgeEditorTheme _theme;

        /// <summary>Opens authoring without writing assets, settings or scenes.</summary>
        [MenuItem("Tools/Geurts Game Forge/Object Pooling")]
        [BrickEditorMenu(ObjectPoolingBrick.PackageId)]
        public static void Open() => ForgeEditorTheme.OpenWindow<ObjectPoolingWindow>(new Vector2(360, 300), "Object Pooling");

        /// <summary>Builds the scrollable UI Toolkit workflow while retaining Odin draft authoring.</summary>
        public void CreateGUI()
        {
            _refresh?.Pause(); _settingsTree?.Dispose(); _settingsTree = null;
            var root = rootVisualElement; root.Clear(); ForgeEditorTheme.ApplyToolkit(root);
            var scroll = new ScrollView { name = "pooling-content" }; scroll.style.flexGrow = 1; root.Add(scroll);
            var overview = Card(scroll, "Object Pooling · " + ObjectPoolingBrick.PackageVersion);
            overview.Add(Text("Create prefab policies, configure scene ownership, and inspect safe reuse."));
            _status = Text(Application.isPlaying ? ObjectPoolingRuntime.Describe() : "Authoring ready. Runtime pools are available in Play Mode."); _status.name = "pooling-status"; overview.Add(_status);
            _settings = Store().Load<ObjectPoolingSettings>(ObjectPoolingBrick.PackageId);
            _catalogue = Resources.Load<ObjectPoolCatalogue>(_settings.CatalogueResource);
            var catalogue = new ObjectField("Active catalogue") { objectType = typeof(ObjectPoolCatalogue), allowSceneObjects = false, value = _catalogue };
            catalogue.RegisterValueChangedCallback(change => _catalogue = change.newValue as ObjectPoolCatalogue); overview.Add(catalogue);
            overview.Add(Action("Create catalogue…", () => { string path = EditorUtility.SaveFilePanelInProject("Create pool catalogue", "ObjectPoolCatalogue", "asset", "Choose a project Resources folder for build inclusion."); if (path.Length == 0) return; _catalogue = ObjectPoolAuthoring.CreateCatalogue(path); catalogue.value = _catalogue; Message("Complete: catalogue created. Set its Resources key in Settings."); }));
            var objects = Card(scroll, "Object Pool Objects");
            var search = new ToolbarSearchField { value = _search }; search.RegisterValueChangedCallback(change => { _search = change.newValue; RefreshList(); }); objects.Add(search);
            objects.Add(Action("Create New", () => BeginDraft(null)));
            objects.Add(Action("Duplicate selected", () => { RequireSelection(); BeginDraft(_selected); }));
            objects.Add(Action("Select Asset", () => { RequireSelection(); Selection.activeObject = _selected; EditorGUIUtility.PingObject(_selected); }));
            objects.Add(Action("Validate selected", () => { string error = ObjectPoolAuthoring.Validate(_selected); Message(error.Length == 0 ? "Pass: definition is valid. " + ObjectPoolAuthoring.Analyze(_selected) : "Failed: " + error); }));
            objects.Add(Action("Repair selected identifier", () => { RequireSelection(); ObjectPoolAuthoring.RepairIdentifier(_selected); Message("Complete: identifier repaired. Update identifier-based callers explicitly."); }));
            _list = new VisualElement(); objects.Add(_list); RefreshList();
            _draftPanel = Card(scroll, "Creation draft"); BuildDraftPanel();
            var scene = Card(scroll, "Scene Pools");
            scene.Add(Text("Select a definition first. This explicitly edits the active scene, reuses its configuration, and supports Undo."));
            scene.Add(Action("Add Scene Pool Configuration", () => { RequireSelection(); Selection.activeObject = ObjectPoolAuthoring.ConfigureScene(SceneManager.GetActiveScene(), _selected); Message("Complete: active scene configuration updated. Save the scene when ready."); }));
            var live = Card(scroll, "Live Pools"); _live = Text(ObjectPoolingRuntime.Describe()); live.Add(_live);
            live.Add(Text("Pending returns remain owned until the next frame. Changes apply next service/pool lifetime."));
            var preview = Card(scroll, "Isolated preview");
            preview.Add(Text("Preview uses a separate scene. Audio and custom hooks require isolated Play Mode tests. Opening this window creates no preview objects."));
            preview.Add(Action("Start preview", () => { _preview?.Dispose(); _preview = null; RequireSelection(); _preview = new ObjectPoolingPreview(_selected); Message("Preview ready in an isolated scene."); }));
            preview.Add(Action("Single spawn", () => PreviewResult(_preview?.Spawn())));
            preview.Add(Action("Return", () => PreviewResult(_preview?.Return())));
            preview.Add(Action("Repeat 100 reuse cycles", () => PreviewResult(_preview?.Repeat(100))));
            preview.Add(Action("Test capacity (maximum 1000)", () => PreviewResult(_preview?.Capacity())));
            preview.Add(Action("Close preview", () => { _preview?.Dispose(); _preview = null; Message("Preview closed."); }));
            var settings = Card(scroll, "Settings"); _settingsTree = PropertyTree.Create(_settings);
            settings.Add(new IMGUIContainer(() => { if (_theme == null) _theme = new ForgeEditorTheme(); using (_theme.Scope()) _settingsTree?.Draw(false); }));
            settings.Add(Action("Save settings", () => { string error = _settings.Validate(); if (error.Length > 0) throw new InvalidOperationException(error); Store().Save(ObjectPoolingBrick.PackageId, _settings); Message("Complete: settings saved; God's enabled state retained. Changes apply next service lifetime."); }));
            var help = Card(scroll, "Help and Examples");
            help.Add(Text("Create a catalogue in Assets/_Project/Settings/Resources/GeurtsGameForge and definitions in Assets/_Project/Data/ObjectPooling. Assign a prefab, choose a preset, create the asset, and add its scene configuration. Call ObjectPoolingRuntime.TrySpawn(definition, request, out lease) and TryReturn(lease). Read Documentation~ for exact examples and validation limits."));
            help.Add(Text("Audio provides Unity clips by default and an optional FMOD integration. AudioSource compatibility supports existing authored content. Without Diagnostics command policy, pooling console commands remain unavailable; code and Editor inspection still work."));
            _refresh = root.schedule.Execute(() => { if (_live != null) _live.text = ObjectPoolingRuntime.Describe(); }).Every(250);
        }
        private void RequireSelection() { if (!_selected) throw new InvalidOperationException("Select a definition first."); }
        private void BeginDraft(ObjectPoolObject source) { ClearDraft(); _draft = ObjectPoolAuthoring.Draft(source); if (!source) { _draft.Initial = _settings.DefaultInitial; _draft.Minimum = _settings.DefaultMinimum; _draft.Maximum = _settings.DefaultMaximum; } _draftEditor = UnityEditor.Editor.CreateEditor(_draft); BuildDraftPanel(); }
        private void BuildDraftPanel()
        {
            if (_draftPanel == null) return; _draftPanel.Clear(); _draftPanel.Add(Text("Creation draft", "forge-eyebrow"));
            if (!_draft) { _draftPanel.Add(Text("Choose Create New or Duplicate. Cancelling a draft writes nothing.")); return; }
            var preset = new EnumField("Preset", POOL_PRESET.GENERAL); _draftPanel.Add(preset);
            _draftPanel.Add(Text("Apply changes lifetime/contact/completion defaults and motion reset; contact layers become Nothing. Identity, capacity and advanced hooks are retained."));
            _draftPanel.Add(Action("Apply preset to draft", () => { ObjectPoolAuthoring.ApplyPreset(_draft, (POOL_PRESET)preset.value); _analysis.text = ObjectPoolAuthoring.Analyze(_draft); }));
            _draftPanel.Add(new IMGUIContainer(() => { if (_draftEditor) _draftEditor.OnInspectorGUI(); }));
            _analysis = Text(ObjectPoolAuthoring.Analyze(_draft)); _draftPanel.Add(_analysis);
            _draftPanel.Add(Action("Analyze prefab", () => _analysis.text = ObjectPoolAuthoring.Analyze(_draft)));
            _draftPanel.Add(Action("Create Object Pool Object…", () => {
                string path = EditorUtility.SaveFilePanelInProject("Create Object Pool Object", _draft.DisplayName, "asset", "Select a project data folder. Existing assets receive unique names."); if (path.Length == 0) return;
                _selected = ObjectPoolAuthoring.Create(_draft, path, _catalogue); Selection.activeObject = _selected; EditorGUIUtility.PingObject(_selected); ClearDraft(); BuildDraftPanel(); RefreshList(); Message("Complete: definition created and registered. Add Scene Pool Configuration next.");
            }));
            _draftPanel.Add(Action("Cancel draft", () => { ClearDraft(); BuildDraftPanel(); }));
        }
        private void RefreshList()
        {
            if (_list == null) return; _list.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:ObjectPoolObject")) {
                string path = AssetDatabase.GUIDToAssetPath(guid); var value = AssetDatabase.LoadAssetAtPath<ObjectPoolObject>(path);
                if (!value || (!string.IsNullOrEmpty(_search) && (value.DisplayName + " " + path).IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                _list.Add(Action(value.DisplayName + " · " + path, () => { _selected = value; Message("Selected: " + path + ". " + ObjectPoolAuthoring.Analyze(value)); }));
            }
        }
        private void PreviewResult(ForgePoolResult? result) { if (!result.HasValue) throw new InvalidOperationException("Start an isolated preview first."); Message(result.Value.Success ? "Complete: preview operation succeeded." : "Failed: " + result.Value.Code + " " + result.Value.Message); }
        private Button Action(string label, System.Action action) => new Button(() => { try { action(); } catch (Exception error) { Message("Failed: " + error.Message); ForgeLog.Exception(error, null, "Object Pooling"); } }) { text = label, style = { whiteSpace = WhiteSpace.Normal, height = StyleKeyword.Auto, minHeight = 28 } };
        private void Message(string text) { if (_status != null) { _status.text = text; _status.style.color = text.StartsWith("Failed:") ? ForgeEditorTheme.Error : text.StartsWith("Complete:") || text.StartsWith("Pass:") ? ForgeEditorTheme.Green : ForgeEditorTheme.Text; } }
        private static VisualElement Card(VisualElement parent, string title) { var card = new VisualElement(); card.AddToClassList("forge-card"); card.Add(Text(title, "forge-eyebrow")); parent.Add(card); return card; }
        private static Label Text(string value, string style = null) { var label = new Label(value); label.style.whiteSpace = WhiteSpace.Normal; if (style != null) label.AddToClassList(style); return label; }
        private static BrickSettingsStore Store() => new BrickSettingsStore(Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings/GeurtsGameForge"));
        private void ClearDraft() { if (_draftEditor) DestroyImmediate(_draftEditor); if (_draft) DestroyImmediate(_draft); _draft = null; _draftEditor = null; }
        private void OnDisable() { _refresh?.Pause(); _preview?.Dispose(); _preview = null; ClearDraft(); _settingsTree?.Dispose(); _settingsTree = null; _theme?.Dispose(); _theme = null; }
    }
}
