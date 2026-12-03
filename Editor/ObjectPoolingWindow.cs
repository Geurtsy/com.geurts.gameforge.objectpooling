// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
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
        private ObjectField _catalogueField;
        private string _search = "";
        private readonly List<(ObjectPoolObject Definition, string Path)> _definitions = new List<(ObjectPoolObject, string)>();
        private bool _definitionsDirty = true;
        private ObjectPoolingSettings _settings;
        private PropertyTree _settingsTree;
        private IVisualElementScheduledItem _refresh;
        private ForgeEditorTheme _theme;
        private Image _statusIcon;
        private ForgeAuthoringValidation _settingsValidation;
        private readonly Dictionary<string, VisualElement> _tabContents = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, List<ForgeAuthoringValidation>> _tabCaches = new Dictionary<string, List<ForgeAuthoringValidation>>();
        private readonly Dictionary<string, Label> _tabLabels = new Dictionary<string, Label>();
        private readonly Dictionary<string, Image> _tabIcons = new Dictionary<string, Image>();
        private IVisualElementScheduledItem _navigationRefresh;
        private string _activeTab = "Authoring";
        private const string NavigationKey = "Geurts.ObjectPooling.ActiveTab";
        private const string RuntimeTab = "Scenes and runtime";
        private const int LiveRefreshMilliseconds = 250;
        private const string EditModePoolStatus = "Unavailable. Enable Object Pooling and enter Play Mode.";
        private readonly List<ForgeAuthoringSection> _sections = new List<ForgeAuthoringSection>();
        private readonly List<ForgeAuthoringValidation> _validationCaches = new List<ForgeAuthoringValidation>();

        /// <summary>Opens authoring without writing assets, settings or scenes.</summary>
        [MenuItem("Tools/Geurts Game Forge/Object Pooling")]
        [BrickEditorMenu(ObjectPoolingBrick.PackageId)]
        public static void Open() => ForgeEditorTheme.OpenWindow<ObjectPoolingWindow>(new Vector2(360, 300), "Object Pooling");

        /// <summary>Builds the scrollable UI Toolkit workflow while retaining Odin draft authoring.</summary>
        public void CreateGUI()
        {
            ResetLiveRefresh(); DisposeSections(); _settingsTree?.Dispose(); _settingsTree = null;
            var root = rootVisualElement; root.Clear(); ForgeEditorTheme.ApplyToolkit(root);
            var statusRow = new VisualElement(); statusRow.style.flexDirection = FlexDirection.Row;
            _statusIcon = new Image { image = ForgeAuthoringPresentation.Icon(FORGE_AUTHORING_SEVERITY.INFORMATION) }; _statusIcon.style.width = _statusIcon.style.height = 20; _statusIcon.style.marginRight = 6;
            statusRow.Add(_statusIcon); _status = Text(Application.isPlaying ? "Information · See Scenes and runtime for live pool counts." : "Information · Authoring ready. Runtime pools are available in Play Mode."); _status.name = "pooling-status"; _status.style.flexShrink = 1; statusRow.Add(_status); root.Add(statusRow);
            var cancellation = new VisualElement(); cancellation.style.flexDirection = FlexDirection.Row; cancellation.style.flexWrap = Wrap.Wrap;
            cancellation.Add(Action("Cancel creation draft", () => { ClearDraft(); BuildDraftPanel(); Message("Draft cancelled; no asset created."); }));
            cancellation.Add(Action("Close preview", () => { _preview?.Dispose(); _preview = null; Message("Preview closed."); })); root.Add(cancellation);
            _settings = _settings ?? Store().Load<ObjectPoolingSettings>(ObjectPoolingBrick.PackageId);
            if (!_catalogue)
            {
                try
                {
                    var binding = ObjectPoolBootstrapCatalogue.Find(ObjectPoolAuthoring.FindOpenBootstrap());
                    _catalogue = binding ? binding.RequireCatalogue() : Resources.Load<ObjectPoolCatalogue>(_settings.CatalogueResource);
                }
                catch (InvalidOperationException error) { Message("Failed: " + error.Message); }
            }
            var navigation = new VisualElement { name = "pooling-tabs" }; navigation.style.flexDirection = FlexDirection.Row; navigation.style.flexWrap = Wrap.Wrap; root.Add(navigation);
            var scroll = new ScrollView { name = "pooling-content" }; scroll.style.flexGrow = 1; root.Add(scroll);
            _activeTab = SessionState.GetString(NavigationKey, "Authoring");
            foreach (string tab in new[] { "Authoring", RuntimeTab, "Preview", "Settings and help" })
            {
                var panel = new VisualElement { name = "pooling-tab-" + tab }; scroll.Add(panel); _tabContents.Add(tab, panel); _tabCaches.Add(tab, new List<ForgeAuthoringValidation>());
                string selectedTab = tab;
                var button = new Button(() => SelectTab(selectedTab)) { tooltip = "Open " + tab }; button.style.minWidth = 160; button.style.flexGrow = 1;
                var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row;
                var icon = new Image(); icon.style.width = icon.style.height = 20; icon.style.marginRight = 6; row.Add(icon); _tabIcons.Add(tab, icon);
                var label = Text(tab); label.style.flexShrink = 1; row.Add(label); _tabLabels.Add(tab, label); button.Add(row); navigation.Add(button);
            }
            var overview = Card(_tabContents["Authoring"], "Object Pooling · " + ObjectPoolingBrick.PackageVersion);
            overview.Add(Text("Create prefab policies, configure scene ownership, and inspect safe reuse."));

            _catalogueField = new ObjectField("Selected catalogue") { objectType = typeof(ObjectPoolCatalogue), allowSceneObjects = false, value = _catalogue };
            _catalogueField.RegisterValueChangedCallback(change => { _catalogue = change.newValue as ObjectPoolCatalogue; InvalidateFindings(); }); overview.Add(_catalogueField);
            overview.Add(Text("Create a catalogue here, or let Create Object Pool Object create it for you. Open SCN_BigBang to connect its typed startup reference. Save that scene after binding."));
            overview.Add(Action("Create or reuse catalogue", () => { EnsureCatalogue(); ConnectNewCatalogue(); Message("Complete: catalogue ready. " + AssetDatabase.GetAssetPath(_catalogue)); }, () => Application.isPlaying ? "Create catalogues outside Play Mode." : null));
            overview.Add(Action("Use selected catalogue in bootstrap", () => {
                ObjectPoolAuthoring.BindBootstrapCatalogue(_catalogue);
                Message("Complete: catalogue assigned. Save SCN_BigBang to retain the reference.");
            }, () => Application.isPlaying ? "Bind catalogues outside Play Mode." : !_catalogue ? "Select a saved catalogue first." : !ObjectPoolAuthoring.FindOpenBootstrap().isLoaded ? "Open the saved SCN_BigBang." : null));
            var objects = Card(_tabContents["Authoring"], "Object Pool Objects");
            var search = new ToolbarSearchField { value = _search }; search.RegisterValueChangedCallback(change => { _search = change.newValue; RefreshList(); }); objects.Add(search);
            objects.Add(Action("Create New", () => BeginDraft(null)));
            objects.Add(Action("Duplicate selected", () => BeginDraft(_selected), SelectionReason));
            objects.Add(Action("Select Asset", () => { RequireSelection(); Selection.activeObject = _selected; EditorGUIUtility.PingObject(_selected); }, SelectionReason));
            objects.Add(Action("Validate selected", () => { string error = ObjectPoolAuthoring.Validate(_selected); Message(error.Length == 0 ? "Pass: definition is valid. " + ObjectPoolAuthoring.Analyze(_selected) : "Failed: " + error); }));
            objects.Add(Action("Repair selected identifier", () => { RequireSelection(); ObjectPoolAuthoring.RepairIdentifier(_selected); Message("Complete: identifier repaired. Update identifier-based callers explicitly."); }, SelectionReason));
            _list = new VisualElement(); objects.Add(_list); RefreshList();
            _draftPanel = Card(_tabContents["Authoring"], "Creation draft"); BuildDraftPanel();
            var scene = Card(_tabContents[RuntimeTab], "Scene Pools");
            scene.Add(Text("Select a definition first. This explicitly edits the active scene, reuses its configuration, and supports Undo."));
            scene.Add(Action("Add Scene Pool Configuration", () => { RequireSelection(); Selection.activeObject = ObjectPoolAuthoring.ConfigureScene(SceneManager.GetActiveScene(), _selected); Message("Complete: active scene configuration updated. Save the scene when ready."); }, () => SelectionReason() ?? (Application.isPlaying ? "Configure scenes outside Play Mode." : !SceneManager.GetActiveScene().isLoaded ? "Select a loaded editable scene." : null)));
            var live = Card(_tabContents[RuntimeTab], "Live Pools");
            _live = Text(EditModePoolStatus);
            _live.name = "pooling-live-counts";
            live.Add(_live);
            live.Add(Text("Pending returns remain owned until the next frame. Changes apply next service/pool lifetime."));
            var preview = Card(_tabContents["Preview"], "Isolated preview");
            preview.Add(Text("Preview uses a separate scene. Audio and custom hooks require isolated Play Mode tests. Opening this window creates no preview objects."));
            preview.Add(Action("Start preview", () => { _preview?.Dispose(); _preview = null; _preview = new ObjectPoolingPreview(_selected); Message("Preview ready in an isolated scene."); }, () => ObjectPoolingPreview.ValidateDefinition(_selected)));
            preview.Add(Action("Single spawn", () => PreviewResult(_preview?.Spawn()), PreviewReason));
            preview.Add(Action("Return", () => PreviewResult(_preview?.Return()), PreviewReason));
            preview.Add(Action("Repeat 100 reuse cycles", () => PreviewResult(_preview?.Repeat(100)), PreviewReason));
            preview.Add(Action("Test capacity (maximum 1000)", () => PreviewResult(_preview?.Capacity()), PreviewReason));

            var settings = Card(_tabContents["Settings and help"], "Settings"); _settingsTree = PropertyTree.Create(_settings);
            settings.Add(new IMGUIContainer(() => { if (_theme == null) _theme = new ForgeEditorTheme(); using (_theme.Scope()) using (ForgeAuthoringPresentation.Scope(_settingsValidation, _theme)) { EditorGUI.BeginChangeCheck(); _settingsTree?.Draw(false); if (EditorGUI.EndChangeCheck()) InvalidateFindings(); } }));
            settings.Add(Action("Save settings", () => { string error = _settings.Validate(); if (error.Length > 0) throw new InvalidOperationException(error); Store().Save(ObjectPoolingBrick.PackageId, _settings); Message("Complete: settings saved; God's enabled state retained. Changes apply next service lifetime."); }, () => _settings.Validate()));
            var help = Card(_tabContents["Settings and help"], "Help and Examples");
            BuildHelp(help);
            SelectTab(_tabContents.ContainsKey(_activeTab) ? _activeTab : "Authoring"); UpdateNavigation();
        }
        /// <summary>Rejects an action that requires a selected definition when the selection is missing.</summary>
        private void RequireSelection() { if (!_selected) throw new InvalidOperationException("Select a definition first."); }
        /// <summary>Replaces the transient draft and applies authoring defaults for a new definition.</summary>
        /// <param name="source">Optional selected definition to copy into the draft.</param>
        private void BeginDraft(ObjectPoolObject source) { ClearDraft(); _draft = ObjectPoolAuthoring.Draft(source); if (!source) { _draft.Initial = _settings.DefaultInitial; _draft.Minimum = _settings.DefaultMinimum; _draft.Maximum = _settings.DefaultMaximum; } _draftEditor = UnityEditor.Editor.CreateEditor(_draft); BuildDraftPanel(); }
        /// <summary>Rebuilds drafting controls and binds explicit preset, analysis and asset creation actions.</summary>
        private void BuildDraftPanel()
        {
            if (_draftPanel == null) return; _draftPanel.Clear();
            if (!_draft) { _draftPanel.Add(Text("Choose Create New or Duplicate. Cancelling a draft writes nothing.")); return; }
            var preset = new EnumField("Preset", POOL_PRESET.GENERAL); _draftPanel.Add(preset);
            _draftPanel.Add(Text("Apply changes lifetime/contact/completion defaults and motion reset; contact layers become Nothing. Identity, capacity and advanced hooks are retained."));
            _draftPanel.Add(Action("Apply preset to draft", () => { ObjectPoolAuthoring.ApplyPreset(_draft, (POOL_PRESET)preset.value); _analysis.text = ObjectPoolAuthoring.Analyze(_draft); }));
            _draftPanel.Add(new IMGUIContainer(() => { if (_draftEditor) { EditorGUI.BeginChangeCheck(); _draftEditor.OnInspectorGUI(); if (EditorGUI.EndChangeCheck()) InvalidateFindings(); } }));
            _analysis = Text(ObjectPoolAuthoring.Analyze(_draft)); _draftPanel.Add(_analysis);
            _draftPanel.Add(Action("Analyze prefab", () => _analysis.text = ObjectPoolAuthoring.Analyze(_draft)));
            _draftPanel.Add(Text("Create saves this definition in the standard project data folder. A missing catalogue is created automatically. Open SCN_BigBang to connect it. Existing definitions receive unique filenames."));
            _draftPanel.Add(Action("Create Object Pool Object", () => {
                EnsureCatalogue();
                _selected = ObjectPoolAuthoring.CreateInStandardFolder(_draft, _catalogue); ConnectNewCatalogue();
                Selection.activeObject = _selected; EditorGUIUtility.PingObject(_selected); ClearDraft(); BuildDraftPanel(); DefinitionsChanged(); Message("Complete: definition saved and registered. Add Scene Pool Configuration next.");
            }, () => Application.isPlaying ? "Create assets outside Play Mode." : ObjectPoolAuthoring.Validate(_draft)));

        }
        /// <summary>Resolves or creates the selected catalogue during an explicit authoring action.</summary>
        private void EnsureCatalogue()
        {
            var scene = ObjectPoolAuthoring.FindOpenBootstrap();
            var binding = ObjectPoolBootstrapCatalogue.Find(scene);
            if (!_catalogue && binding) _catalogue = binding.Catalogue;
            if (!_catalogue)
            {
                // Existing offline authoring on an explicitly selected legacy key remains compatible.
                string key = _settings.CatalogueResource;
                _catalogue = !scene.isLoaded && key != ObjectPoolingSettings.LegacyDefaultCatalogueResource
                    ? ObjectPoolAuthoring.GetOrCreateCatalogue(key)
                    : ObjectPoolAuthoring.GetOrCreateBootstrapCatalogue();
            }
            if (!scene.isLoaded && _settings.CatalogueResource != ObjectPoolingSettings.LegacyDefaultCatalogueResource)
            {
                string key = ObjectPoolAuthoring.ResourceKey(AssetDatabase.GetAssetPath(_catalogue));
                if (!string.IsNullOrEmpty(key)) _catalogue = ObjectPoolAuthoring.GetOrCreateCatalogue(key);
            }
            _catalogueField?.SetValueWithoutNotify(_catalogue);
        }

        /// <summary>Connects a new catalogue without replacing an existing typed assignment implicitly.</summary>
        private void ConnectNewCatalogue()
        {
            var scene = ObjectPoolAuthoring.FindOpenBootstrap();
            if (scene.isLoaded)
            {
                var binding = ObjectPoolBootstrapCatalogue.Find(scene);
                if (!binding || !binding.Catalogue) ObjectPoolAuthoring.BindBootstrapCatalogue(_catalogue);
                return;
            }
            string key = ObjectPoolAuthoring.ResourceKey(AssetDatabase.GetAssetPath(_catalogue));
            if (string.IsNullOrEmpty(key) || _settings.CatalogueResource == ObjectPoolingSettings.LegacyDefaultCatalogueResource) return;
            var store = Store();
            var saved = store.Load<ObjectPoolingSettings>(ObjectPoolingBrick.PackageId);
            saved.CatalogueResource = key;
            store.Save(ObjectPoolingBrick.PackageId, saved);
            _settings.CatalogueResource = key;
        }

        /// <summary>Adds local instructions for authoring, leasing and optional integrations.</summary>
        /// <param name="help">The control group that receives the instructional content.</param>
        private static void BuildHelp(VisualElement help)
        {
            help.name = "pooling-help-content";
            HelpBlock(help, "Get started",
                "1. In Authoring, choose Create New and assign a prefab asset.",
                "2. Choose a preset, apply it to the draft, and review its settings. Projectile presets still need contact layers.",
                "3. Choose Create Object Pool Object. The brick saves the definition, creates or reuses a catalogue, and can connect it directly to an open bootstrap.",
                "4. Select the intended loaded scene and choose Add Scene Pool Configuration. Save the scene when ready.");
            HelpBlock(help, "Saving is automatic",
                "You do not need to choose a save location or create folders. Definitions are saved in the standard project data folder; catalogues are saved with project settings.",
                "Existing assets stay in place. New definitions get unique filenames. Opening this window and cancelling a draft create nothing.");
            HelpBlock(help, "Spawn and return from code",
                "Enter Play from the retained bootstrap scene. Spawn using a definition and an explicit owner scene:",
                "ObjectPoolingRuntime.TrySpawn(definition, request, out lease)",
                "Check the result, keep the returned lease, and return that exact lease when finished:",
                "ObjectPoolingRuntime.TryReturn(lease)",
                "Return stops gameplay access immediately. The object becomes available for reuse from the next frame. Do not use SetActive(false) to return it.");
            HelpBlock(help, "Optional integrations",
                "Audio supports Unity clips by default, with FMOD as an optional integration. AudioSource compatibility supports existing authored content.",
                "Pooling console commands need Diagnostics command policy. Code access and Editor inspection are still available without it.");
            var examples = new Button(() => Application.OpenURL("https://github.com/Geurtsy/com.geurts.gameforge.objectpooling/blob/main/Documentation~/GettingStarted.md")) { text = "Open getting started and code examples" };
            examples.AddToClassList("forge-primary"); help.Add(examples);
        }
        /// <summary>Appends a titled group of wrapping help paragraphs.</summary>
        /// <param name="parent">The parent help container.</param>
        /// <param name="title">The heading for the group.</param>
        /// <param name="paragraphs">The local instructions in reading order.</param>
        private static void HelpBlock(VisualElement parent, string title, params string[] paragraphs)
        {
            var block = new VisualElement(); block.AddToClassList("forge-card");
            var heading = Text(title, "forge-title"); heading.style.fontSize = 18; block.Add(heading);
            foreach (string paragraph in paragraphs)
            {
                var body = Text(paragraph); body.style.fontSize = 14; body.style.marginTop = 6; body.style.marginBottom = 8; block.Add(body);
            }
            parent.Add(block);
        }
        /// <summary>Filters a retained asset inventory; typing a search does not rescan the Asset Database.</summary>
        private void RefreshList()
        {
            if (_list == null) return; _list.Clear();
            if (_definitionsDirty)
            {
                _definitions.Clear();
                foreach (string guid in AssetDatabase.FindAssets("t:ObjectPoolObject"))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var value = AssetDatabase.LoadAssetAtPath<ObjectPoolObject>(path);
                    if (value) _definitions.Add((value, path));
                }
                _definitionsDirty = false;
            }
            foreach (var definition in _definitions) {
                string path = definition.Path; var value = definition.Definition;
                if (!value || (!string.IsNullOrEmpty(_search) && (value.DisplayName + " " + path).IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                _list.Add(Action(value.DisplayName + " · " + path, () => { _selected = value; Message("Selected: " + path + ". " + ObjectPoolAuthoring.Analyze(value)); }));
            }
        }
        /// <summary>Reports the isolated preview outcome using the window's shared status.</summary>
        /// <param name="result">The preview result, or null when the preview has not started.</param>
        private void PreviewResult(ForgePoolResult? result) { if (!result.HasValue) throw new InvalidOperationException("Start an isolated preview first."); Message(result.Value.Success ? "Complete: preview operation succeeded." : "Failed: " + result.Value.Code + " " + result.Value.Message); }
        /// <summary>Creates an explicit action control with admission feedback and exception reporting.</summary>
        /// <param name="label">The visible button label.</param>
        /// <param name="action">Work to invoke only after admission succeeds.</param>
        /// <param name="admission">Optional callback returning a reason to block the action.</param>
        /// <returns>An unparented action button.</returns>
        private Button Action(string label, System.Action action, Func<string> admission = null) => new Button(() =>
        {
            string reason;
            try { reason = admission?.Invoke(); }
            catch (Exception error) { Message("Failed: " + error.Message); ForgeLog.Exception(error, null, "Object Pooling"); return; }
            if (!string.IsNullOrEmpty(reason)) { Message("Warning · " + reason); return; }
            try { action(); InvalidateFindings(); }
            catch (Exception error) { Message("Failed: " + error.Message); ForgeLog.Exception(error, null, "Object Pooling"); }
        }) { text = label, style = { whiteSpace = WhiteSpace.Normal, height = StyleKeyword.Auto, minHeight = 28 } };
        /// <summary>Checks whether a definition is selected for an explicit action.</summary>
        /// <returns>An actionable reason or null when a definition is selected.</returns>
        private string SelectionReason() => _selected ? null : "Select a definition first.";
        /// <summary>Checks whether the window currently owns an isolated preview.</summary>
        /// <returns>An actionable reason or null when a preview is available.</returns>
        private string PreviewReason() => _preview == null ? "Start an isolated preview first." : null;
        /// <summary>Presents the latest operation message with its associated severity text and icon.</summary>
        /// <param name="text">The outcome or guidance to show in the status row.</param>
        private void Message(string text)
        {
            var severity = text.StartsWith("Failed:") ? FORGE_AUTHORING_SEVERITY.ERROR : text.StartsWith("Warning") ? FORGE_AUTHORING_SEVERITY.WARNING : FORGE_AUTHORING_SEVERITY.INFORMATION;
            if (_status != null) { _status.text = ForgeAuthoringPresentation.NoticeTitle(text, severity); _status.style.color = ForgeAuthoringPresentation.Accent(severity); }
            if (_statusIcon != null) _statusIcon.image = ForgeAuthoringPresentation.Icon(severity);
        }
        /// <summary>Creates a section that shares one validation cache with its parent tab.</summary>
        /// <param name="parent">The tab content that owns the card.</param>
        /// <param name="title">The section title and validation scope.</param>
        /// <returns>The container for the section's controls.</returns>
        private VisualElement Card(VisualElement parent, string title)
        {
            var cache = new ForgeAuthoringValidation(() => SectionResults(title)); _validationCaches.Add(cache); if (title == "Settings") _settingsValidation = cache;
            string tab = _tabContents.Single(pair => pair.Value == parent).Key; _tabCaches[tab].Add(cache); cache.Invalidated += ScheduleNavigation;
            var section = new ForgeAuthoringSection(title, "", cache, true, "ObjectPooling/" + title); section.Root.name = title; _sections.Add(section); parent.Add(section.Root); return section.Controls;
        }
        /// <summary>Evaluates the owned source checks for one section without running gameplay or a preview.</summary>
        /// <param name="title">The card whose authored inputs are inspected.</param>
        /// <returns>Section findings and their actual inspection state.</returns>
        private IEnumerable<ForgeAuthoringObjectResult> SectionResults(string title)
        {
            if (title == "Settings") yield return ObjectPoolingAuthoringRules.Settings(_settings);
            else if (title == "Object Pool Objects" && _selected) yield return ObjectPoolingAuthoringRules.Definition(_selected);
            else if (title == "Creation draft" && _draft) yield return ObjectPoolingAuthoringRules.Definition(_draft);
            else if (title == "Isolated preview") yield return ObjectPoolingAuthoringRules.Preview(_selected);
            else if (title == "Scene Pools")
            {
                Scene scene = SceneManager.GetActiveScene();
                if (!scene.IsValid() || !scene.isLoaded) yield return new ForgeAuthoringObjectResult("Active scene", FORGE_AUTHORING_STATE.UNAVAILABLE, detail: "Select a loaded editable scene for configuration.");
                else foreach (var root in scene.GetRootGameObjects()) foreach (var configuration in root.GetComponentsInChildren<ObjectPoolSceneConfiguration>(true)) yield return ObjectPoolingAuthoringRules.SceneConfiguration(configuration);
                if (_selected) yield return ObjectPoolingAuthoringRules.Definition(_selected);
                else yield return new ForgeAuthoringObjectResult("Scene action selection", FORGE_AUTHORING_STATE.NOT_CHECKED,
                    new[] { new ForgeAuthoringFinding("Scene Pools", "Definition", "Select a definition before adding it to the active scene configuration.", FORGE_AUTHORING_SEVERITY.WARNING) });
            }
            else if (title.StartsWith("Object Pooling ·") && _catalogue) yield return ObjectPoolingAuthoringRules.Catalogue(_catalogue);
            else yield return new ForgeAuthoringObjectResult(title, FORGE_AUTHORING_STATE.NOT_CHECKED, detail: "Informational workflow or no authored object selected. Runtime and preview checks require their explicit actions.");
        }
        /// <summary>Selects a tab, updates navigation emphasis and remembers the selection for this session.</summary>
        /// <param name="tab">The tab whose controls should be shown.</param>
        private void SelectTab(string tab)
        {
            _activeTab = tab; SessionState.SetString(NavigationKey, tab);
            foreach (var pair in _tabContents) pair.Value.style.display = pair.Key == tab ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var pair in _tabLabels) pair.Value.style.unityFontStyleAndWeight = pair.Key == tab ? FontStyle.Bold : FontStyle.Normal;
            UpdateLiveRefresh();
        }
        /// <summary>Refreshes live counts immediately on the active runtime tab and schedules updates during Play Mode.</summary>
        private void UpdateLiveRefresh()
        {
            if (_live == null || _activeTab != RuntimeTab)
            {
                _refresh?.Pause();
                return;
            }

            RefreshLivePools();
            if (Application.isPlaying)
            {
                _refresh ??= _live.schedule.Execute(RefreshLivePools).Every(LiveRefreshMilliseconds);
                _refresh.ExecuteLater(LiveRefreshMilliseconds);
            }
            else _refresh?.Pause();
        }

        /// <summary>Reads the current runtime snapshot and updates the live label when its contents change.</summary>
        private void RefreshLivePools()
        {
            if (_live == null || _activeTab != RuntimeTab) return;

            string status = Application.isPlaying ? ObjectPoolingRuntime.Describe() : EditModePoolStatus;
            if (_live.text != status) _live.text = status;
        }

        /// <summary>Releases the scheduler and label owned by the previous visual tree.</summary>
        private void ResetLiveRefresh()
        {
            _refresh?.Pause();
            _refresh = null;
            _live = null;
        }
        /// <summary>Queues one navigation refresh for a batch of section invalidations.</summary>
        private void ScheduleNavigation()
        {
            if (_navigationRefresh != null) return;
            _navigationRefresh = rootVisualElement.schedule.Execute(() => { _navigationRefresh = null; UpdateNavigation(); });
        }
        /// <summary>Updates every tab's finding count and highest severity from its shared section summaries.</summary>
        private void UpdateNavigation()
        {
            foreach (var pair in _tabCaches)
            {
                ForgeAuthoringSummary highest = null;
                int findingCount = 0;
                foreach (var cache in pair.Value)
                {
                    var summary = cache.Summary();
                    findingCount += summary.FindingCount;
                    if (highest == null || (int)summary.Severity > (int)highest.Severity) highest = summary;
                }
                _tabLabels[pair.Key].text = findingCount > 0 ? pair.Key + " · " + highest.SeverityLabel + " · " + findingCount : pair.Key;
                _tabIcons[pair.Key].image = ForgeAuthoringPresentation.Icon(highest?.Severity ?? FORGE_AUTHORING_SEVERITY.INFORMATION);
            }
        }
        /// <summary>Marks the owned section findings for reevaluation after relevant changes.</summary>
        private void InvalidateFindings() { foreach (var cache in _validationCaches) cache.Invalidate(); }
        /// <summary>Disposes the sections, their validation caches and any scheduled navigation refresh.</summary>
        private void DisposeSections()
        {
            _navigationRefresh?.Pause();
            _navigationRefresh = null;
            _tabContents.Clear();
            _tabCaches.Clear();
            _tabLabels.Clear();
            _tabIcons.Clear();
            _settingsValidation = null;
            foreach (var section in _sections) section.Dispose();
            _sections.Clear();
            foreach (var cache in _validationCaches) cache.Dispose();
            _validationCaches.Clear();
        }
        /// <summary>Only new controlled filenames use Naming; existing assets and chosen custom destinations are preserved.</summary>
        internal static string SuggestedDefinitionName(string displayName)
        {
            string suffix = System.Text.RegularExpressions.Regex.Replace(displayName ?? "Pool", @"[^A-Za-z0-9]+", " ");
            suffix = System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(suffix.ToLowerInvariant()).Replace(" ", "");
            if (suffix.Length > 0 && char.IsDigit(suffix[0])) suffix = "Pool" + suffix;
            return "DATA_ObjectPooling_" + (suffix.Length == 0 ? "Pool" : suffix);
        }
        /// <summary>Creates a wrapping label with an optional theme class.</summary>
        /// <param name="value">The text shown to the user.</param>
        /// <param name="style">The optional class provided by the shared theme.</param>
        /// <returns>An unparented label.</returns>
        private static Label Text(string value, string style = null) { var label = new Label(value); label.style.whiteSpace = WhiteSpace.Normal; if (style != null) label.AddToClassList(style); return label; }
        /// <summary>Opens the existing project settings location for Object Pooling.</summary>
        /// <returns>A store scoped to the current project's Forge settings.</returns>
        private static BrickSettingsStore Store() => new BrickSettingsStore(Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings/GeurtsGameForge"));
        /// <summary>Destroys the window-owned draft and its temporary inspector without saving an asset.</summary>
        private void ClearDraft() { if (_draftEditor) DestroyImmediate(_draftEditor); if (_draft) DestroyImmediate(_draft); _draft = null; _draftEditor = null; }
        /// <summary>Observes project and scene changes for this window's lifetime.</summary>
        private void OnEnable() { _definitionsDirty = true; EditorApplication.projectChanged += DefinitionsChanged; EditorSceneManager.activeSceneChangedInEditMode += SceneContextChanged; EditorApplication.playModeStateChanged += PlayContextChanged; }
        /// <summary>Refreshes the browser after imported, created, renamed or removed definitions change.</summary>
        private void DefinitionsChanged() { _definitionsDirty = true; RefreshList(); }
        /// <summary>Invalidates findings when the active Edit Mode scene changes.</summary>
        /// <param name="previous">The previously active scene.</param>
        /// <param name="next">The newly active scene.</param>
        private void SceneContextChanged(Scene previous, Scene next) => InvalidateFindings();
        /// <summary>Invalidates findings and reconciles live refresh when Unity changes its Play Mode state.</summary>
        /// <param name="state">The Play Mode transition reported by Unity.</param>
        private void PlayContextChanged(PlayModeStateChange state)
        {
            InvalidateFindings();
            if (state == PlayModeStateChange.ExitingPlayMode) _refresh?.Pause();
            else if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode)
                UpdateLiveRefresh();
        }
        /// <summary>Releases owned callbacks, cached definitions and transient authoring resources.</summary>
        private void OnDisable() { EditorApplication.projectChanged -= DefinitionsChanged; _definitions.Clear(); _definitionsDirty = true; EditorSceneManager.activeSceneChangedInEditMode -= SceneContextChanged; EditorApplication.playModeStateChanged -= PlayContextChanged; ResetLiveRefresh(); DisposeSections(); _preview?.Dispose(); _preview = null; ClearDraft(); _settingsTree?.Dispose(); _settingsTree = null; _theme?.Dispose(); _theme = null; }
    }
}
