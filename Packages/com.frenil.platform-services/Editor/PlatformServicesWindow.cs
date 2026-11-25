using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Frenil.PlatformServices.Editor
{
    /// <summary>
    /// 플랫폼(카테고리 목록) → 카테고리(제공사 목록) → 제공사(매뉴얼, 설정) 세 단계 설정 창 (SPEC 5.4).
    /// </summary>
    internal sealed class PlatformServicesWindow : EditorWindow
    {
        private static readonly string[] s_targetNames = { "Android", "Windows", "WebGL" };

        [SerializeField] private string _categoryId;
        [SerializeField] private string _providerId;
        [SerializeField] private ProfileTarget _target;
        [SerializeField] private bool _targetInitialized;
        [SerializeField] private AssemblyDefinitionAsset _gameAssembly;
        [SerializeField] private List<string> _linkSkipped = new List<string>();
        [SerializeField] private bool _linkTesting;

        private readonly Dictionary<string, List<ProviderDescriptor>> _catalogCache =
            new Dictionary<string, List<ProviderDescriptor>>();

        private readonly List<string> _issues = new List<string>();

        private HashSet<string> _loadedAssemblies;
        private PlatformServicesConfig _config;
        private bool _configSearched;
        private Vector2 _scroll;
        private UnityEditor.Editor _settingsEditor;

        private GUIStyle _rowButton;
        private GUIStyle _stateLabel;

        [MenuItem("Window/Frenil/Platform Services")]
        private static void Open()
        {
            var window = GetWindow<PlatformServicesWindow>();
            window.titleContent = new GUIContent("Platform Services");
            window.minSize = new Vector2(460f, 380f);
            window.Show();
        }

        private void OnEnable()
        {
            PackageState.Changed += OnPackagesChanged;
            if (!_targetInitialized)
            {
                _target = PlatformServicesAssets.TargetFromActiveBuild();
                _targetInitialized = true;
            }
        }

        private void OnDisable()
        {
            PackageState.Changed -= OnPackagesChanged;
            if (_settingsEditor != null) DestroyImmediate(_settingsEditor);
        }

        private void OnFocus() => Invalidate();

        private void OnProjectChange() => Invalidate();

        private void OnPackagesChanged()
        {
            Invalidate();
            Repaint();
        }

        private void Invalidate()
        {
            _catalogCache.Clear();
            _loadedAssemblies = null;
            _configSearched = false;
        }

        private void OnGUI()
        {
            EnsureStyles();
            if (_loadedAssemblies == null) _loadedAssemblies = PackageState.LoadedAssemblyNames();
            if (!_configSearched)
            {
                _config = PlatformServicesAssets.FindConfig();
                _configSearched = true;
            }

            DrawToolbar();

            var pending = PackageState.PendingLabel;
            if (pending != null) EditorGUILayout.HelpBox($"{pending} 진행 중입니다. 끝나면 스크립트가 다시 컴파일됩니다.", MessageType.Info);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.Space(4f);

            if (string.IsNullOrEmpty(_categoryId)) DrawPlatformScreen();
            else if (string.IsNullOrEmpty(_providerId)) DrawCategoryScreen();
            else DrawProviderScreen();

            EditorGUILayout.EndScrollView();
        }

        // ---------------------------------------------------------------- 공통

        private void EnsureStyles()
        {
            if (_rowButton != null) return;
            _rowButton = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, fixedHeight = 26f, fontSize = 12 };
            _stateLabel = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fixedHeight = 26f };
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (!string.IsNullOrEmpty(_categoryId) &&
                    GUILayout.Button("◀", EditorStyles.toolbarButton, GUILayout.Width(24f)))
                {
                    Navigate(string.IsNullOrEmpty(_providerId) ? null : _categoryId, null);
                }

                if (GUILayout.Button("플랫폼", EditorStyles.toolbarButton, GUILayout.ExpandWidth(false))) Navigate(null, null);

                var category = CategoryInfo.Find(_categoryId);
                if (category != null)
                {
                    GUILayout.Label("›", EditorStyles.toolbarButton, GUILayout.Width(14f));
                    if (GUILayout.Button(category.DisplayName, EditorStyles.toolbarButton, GUILayout.ExpandWidth(false)))
                    {
                        Navigate(_categoryId, null);
                    }
                }

                if (!string.IsNullOrEmpty(_providerId))
                {
                    GUILayout.Label("›", EditorStyles.toolbarButton, GUILayout.Width(14f));
                    var descriptor = FindDescriptor(_categoryId, _providerId);
                    GUILayout.Label(descriptor != null ? descriptor.DisplayName : _providerId, EditorStyles.toolbarButton,
                        GUILayout.ExpandWidth(false));
                }

                GUILayout.FlexibleSpace();

                var target = (ProfileTarget)GUILayout.Toolbar((int)_target, s_targetNames, EditorStyles.toolbarButton,
                    GUILayout.Width(210f));
                if (target != _target)
                {
                    _target = target;
                    _issues.Clear();
                }
            }
        }

        private void Navigate(string categoryId, string providerId)
        {
            _categoryId = categoryId;
            _providerId = providerId;
            _scroll = Vector2.zero;
            if (_settingsEditor != null) DestroyImmediate(_settingsEditor);
            GUI.FocusControl(null);
            GUIUtility.ExitGUI();
        }

        /// <summary>설정 에셋과 현재 빌드 대상 프로필 상태. 프로필이 있으면 돌려준다.</summary>
        private PlatformServicesProfile DrawProfileStatus()
        {
            if (_config == null)
            {
                EditorGUILayout.HelpBox(
                    "설정 에셋(PlatformServicesConfig)이 없습니다. 만들면 빌드 대상별 프로필을 연결할 수 있습니다.",
                    MessageType.Warning);
                if (GUILayout.Button("설정 에셋 만들기"))
                {
                    _config = PlatformServicesAssets.CreateConfig();
                    EditorGUIUtility.PingObject(_config);
                    GUIUtility.ExitGUI();
                }

                return null;
            }

            var profile = PlatformServicesAssets.GetProfile(_config, _target);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.ObjectField($"{_target} 프로필", profile, typeof(PlatformServicesProfile), false);
                }

                if (profile == null && GUILayout.Button("만들기", GUILayout.Width(60f)))
                {
                    profile = PlatformServicesAssets.CreateProfile(_config, _target);
                    EditorGUIUtility.PingObject(profile);
                    GUIUtility.ExitGUI();
                }
            }

            if (profile == null)
            {
                EditorGUILayout.HelpBox($"{_target} 프로필이 없어 제공사를 적용할 수 없습니다.", MessageType.Info);
            }

            return profile;
        }

        private List<ProviderDescriptor> Catalog(string categoryId)
        {
            if (!_catalogCache.TryGetValue(categoryId, out var list))
            {
                list = ProviderCatalog.GetProviders(categoryId);
                _catalogCache[categoryId] = list;
            }

            return list;
        }

        private ProviderDescriptor FindDescriptor(string categoryId, string providerId)
        {
            if (string.IsNullOrEmpty(categoryId)) return null;
            foreach (var descriptor in Catalog(categoryId))
            {
                if (descriptor.ProviderId == providerId) return descriptor;
            }

            return null;
        }

        private static void Section(string title)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        // ---------------------------------------------------------------- 1. 플랫폼

        private void DrawPlatformScreen()
        {
            EditorGUILayout.LabelField("카테고리", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("체크 표시는 카테고리 패키지가 설치됐다는 뜻입니다. 설치된 카테고리를 누르면 제공사 목록으로, 설치되지 않은 카테고리를 누르면 설치합니다.",
                EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4f);

            foreach (var category in CategoryInfo.All)
            {
                var installed = PackageState.IsInstalled(category.PackageName);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(category.DisplayName, _rowButton))
                    {
                        if (installed) Navigate(category.Id, null);
                        else InstallCategory(category);
                    }

                    using (new EditorGUI.DisabledScope(true))
                    {
                        GUILayout.Toggle(installed, GUIContent.none, GUILayout.Width(18f), GUILayout.Height(26f));
                    }
                }
            }

            Section("현재 빌드 대상");
            DrawProfileStatus();

            Section("게임 어셈블리 참조");
            DrawAssemblyLinker();
        }

        /// <summary>게임 asmdef에 고른 카테고리의 어셈블리 참조를 넣는다. asmdef 없이(Assembly-CSharp) 쓰면 필요 없다.</summary>
        private void DrawAssemblyLinker()
        {
            EditorGUILayout.LabelField("게임 코드를 asmdef로 나눴다면 쓸 카테고리의 어셈블리(카테고리 Core와 서비스, 공통 둘)를 참조해야 합니다. asmdef 없이 쓰면 자동으로 참조되므로 필요 없습니다.",
                EditorStyles.wordWrappedMiniLabel);
            _gameAssembly = (AssemblyDefinitionAsset)EditorGUILayout.ObjectField("게임 asmdef", _gameAssembly, typeof(AssemblyDefinitionAsset), false);

            var chosen = new List<string>();
            foreach (var category in CategoryInfo.All)
            {
                if (!PackageState.IsInstalled(category.PackageName)) continue;
                var on = !_linkSkipped.Contains(category.Id);
                var next = EditorGUILayout.ToggleLeft($"{category.DisplayName} ({category.Id})", on);
                if (next != on)
                {
                    if (next) _linkSkipped.Remove(category.Id);
                    else _linkSkipped.Add(category.Id);
                }

                if (next) chosen.Add(category.Id);
            }

            if (chosen.Count == 0) EditorGUILayout.HelpBox("설치된 카테고리가 없습니다.", MessageType.Info);

            if (PackageState.IsInstalled(CategoryInfo.PackagePrefix + "testing"))
            {
                _linkTesting = EditorGUILayout.ToggleLeft("가짜 서버(testing)도 참조 (적용 확인용, 출시 코드에는 넣지 않음)", _linkTesting);
            }

            using (new EditorGUI.DisabledScope(_gameAssembly == null || chosen.Count == 0))
            {
                if (GUILayout.Button("참조 넣기"))
                {
                    var added = GameAssemblyLinker.Link(_gameAssembly, chosen, _linkTesting && PackageState.IsInstalled(CategoryInfo.PackagePrefix + "testing"));
                    Debug.Log(added.Count == 0
                        ? $"[PlatformServices] {_gameAssembly.name}: 넣을 참조가 없습니다(이미 모두 있음)."
                        : $"[PlatformServices] {_gameAssembly.name}: 참조 {added.Count}개 추가 - {string.Join(", ", added)}");
                    GUIUtility.ExitGUI();
                }
            }
        }

        private static void InstallCategory(CategoryInfo category)
        {
            var installId = PackageState.SiblingInstallId(category.PackageName, out var reason);
            if (installId == null)
            {
                EditorUtility.DisplayDialog("카테고리 설치", reason, "확인");
                GUIUtility.ExitGUI();
                return;
            }

            if (EditorUtility.DisplayDialog("카테고리 설치",
                    $"{category.DisplayName} 카테고리 패키지를 설치합니다.\n\n{installId}", "설치", "취소"))
            {
                PackageState.Add(installId, $"{category.DisplayName} 설치");
            }

            GUIUtility.ExitGUI();
        }

        // ---------------------------------------------------------------- 2. 카테고리

        private void DrawCategoryScreen()
        {
            var category = CategoryInfo.Find(_categoryId);
            if (category == null || !PackageState.IsInstalled(category.PackageName))
            {
                EditorGUILayout.HelpBox("이 카테고리 패키지가 설치돼 있지 않습니다.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField(category.DisplayName, EditorStyles.boldLabel);
            EditorGUILayout.LabelField("여러 제공사: " + CategoryInfo.ModeLabel(category.Mode), EditorStyles.miniLabel);
            EditorGUILayout.Space(4f);

            var profile = DrawProfileStatus();
            var entries = profile == null ? new List<ProviderEntry>() : PlatformServicesAssets.GetEntries(profile, category.Id);

            var providers = Catalog(category.Id);
            if (providers.Count == 0)
            {
                EditorGUILayout.HelpBox("이 카테고리는 아직 제공사가 없습니다 (뼈대 단계).", MessageType.Info);
            }
            else
            {
                Section("제공사");
                foreach (var descriptor in OrderByProfile(providers, entries, false))
                {
                    DrawProviderRow(category, descriptor, profile, entries);
                }

                var testProviders = OrderByProfile(providers, entries, true);
                if (testProviders.Count > 0)
                {
                    Section("테스트용");
                    foreach (var descriptor in testProviders) DrawProviderRow(category, descriptor, profile, entries);
                }
            }

            EditorGUILayout.Space(16f);
            if (GUILayout.Button($"{category.DisplayName} 카테고리 제거", GUILayout.Width(180f))) RemoveCategory(category);
        }

        private void DrawProviderRow(CategoryInfo category, ProviderDescriptor descriptor, PlatformServicesProfile profile,
            List<ProviderEntry> entries)
        {
            var state = ProviderStatus.Evaluate(descriptor, _loadedAssemblies, entries, null);
            var applied = ProviderStatus.IsApplied(state);
            var index = PlatformServicesAssets.IndexOf(entries, descriptor.ProviderId);

            using (new EditorGUILayout.HorizontalScope())
            {
                var label = descriptor.DisplayName;
                if (applied && category.Mode == CompositionMode.Priority) label = $"{index + 1}. {label}";
                if (GUILayout.Button(label, _rowButton)) Navigate(category.Id, descriptor.ProviderId);

                GUILayout.Label(ProviderStatus.Label(state), _stateLabel, GUILayout.Width(64f));

                if (category.Mode == CompositionMode.Priority)
                {
                    using (new EditorGUI.DisabledScope(!applied || index <= 0))
                    {
                        if (GUILayout.Button("▲", GUILayout.Width(22f), GUILayout.Height(26f))) Move(profile, category, entries, index, -1);
                    }

                    using (new EditorGUI.DisabledScope(!applied || index < 0 || index >= entries.Count - 1))
                    {
                        if (GUILayout.Button("▼", GUILayout.Width(22f), GUILayout.Height(26f))) Move(profile, category, entries, index, +1);
                    }
                }

                using (new EditorGUI.DisabledScope(profile == null || !ProviderStatus.CanApply(state)))
                {
                    var toggled = GUILayout.Toggle(applied, GUIContent.none, GUILayout.Width(18f), GUILayout.Height(26f));
                    if (toggled != applied) SetApplied(profile, category, descriptor, toggled);
                }
            }
        }

        /// <summary>
        /// 적용된 제공사를 프로필 순서(우선순위)대로 앞에, 적용되지 않은 제공사를 카탈로그 순서대로 뒤에 둔다.
        /// ▲▼로 순서를 바꾸면 목록도 그 순서로 보인다.
        /// </summary>
        private static List<ProviderDescriptor> OrderByProfile(List<ProviderDescriptor> providers, List<ProviderEntry> entries,
            bool testOnly)
        {
            var applied = new List<(int index, ProviderDescriptor descriptor)>();
            var rest = new List<ProviderDescriptor>();
            foreach (var descriptor in providers)
            {
                if (descriptor.IsTestOnly != testOnly) continue;
                var index = PlatformServicesAssets.IndexOf(entries, descriptor.ProviderId);
                if (index >= 0) applied.Add((index, descriptor));
                else rest.Add(descriptor);
            }

            applied.Sort((a, b) => a.index.CompareTo(b.index));
            var ordered = new List<ProviderDescriptor>(applied.Count + rest.Count);
            foreach (var (_, descriptor) in applied) ordered.Add(descriptor);
            ordered.AddRange(rest);
            return ordered;
        }

        private static void Move(PlatformServicesProfile profile, CategoryInfo category, List<ProviderEntry> entries, int index, int delta)
        {
            var other = index + delta;
            if (profile == null || index < 0 || other < 0 || other >= entries.Count) return;

            (entries[index], entries[other]) = (entries[other], entries[index]);
            PlatformServicesAssets.SetEntries(profile, category.Id, entries, "Reorder provider");
            GUIUtility.ExitGUI();
        }

        private static void SetApplied(PlatformServicesProfile profile, CategoryInfo category, ProviderDescriptor descriptor, bool apply)
        {
            if (profile == null) return;
            var entries = PlatformServicesAssets.GetEntries(profile, category.Id);
            var index = PlatformServicesAssets.IndexOf(entries, descriptor.ProviderId);

            if (!apply)
            {
                if (index >= 0) entries.RemoveAt(index);
                PlatformServicesAssets.SetEntries(profile, category.Id, entries, "Remove provider");
                GUIUtility.ExitGUI();
                return;
            }

            if (index >= 0) return;

            if (category.Mode == CompositionMode.Single && entries.Count > 0)
            {
                var current = entries[0]?.ProviderId;
                if (!EditorUtility.DisplayDialog("단일 제공사 카테고리",
                        $"{category.DisplayName}는 제공사를 하나만 쓸 수 있습니다.\n'{current}'를 빼고 '{descriptor.ProviderId}'를 적용할까요?",
                        "바꾸기", "취소"))
                {
                    GUIUtility.ExitGUI();
                    return;
                }

                entries.Clear();
            }

            entries.Add(new ProviderEntry(descriptor.ProviderId, EnsureSettings(descriptor)));
            PlatformServicesAssets.SetEntries(profile, category.Id, entries, "Apply provider");
            GUIUtility.ExitGUI();
        }

        /// <summary>설정 타입이 있으면 설정 에셋을 찾거나 만든다. 설정이 없는 제공사는 null.</summary>
        private static ProviderSettings EnsureSettings(ProviderDescriptor descriptor)
        {
            var type = descriptor.ResolveSettingsType();
            if (type == null) return null;
            return PlatformServicesAssets.FindSettings(descriptor.CategoryId, descriptor.ProviderId, type)
                   ?? PlatformServicesAssets.CreateSettings(descriptor.CategoryId, descriptor.ProviderId, type);
        }

        private void RemoveCategory(CategoryInfo category)
        {
            var package = PackageState.Find(category.PackageName);
            if (package != null && package.source == UnityEditor.PackageManager.PackageSource.Embedded)
            {
                EditorUtility.DisplayDialog("카테고리 제거",
                    "임베디드 패키지(개발 환경)는 Package Manager로 제거할 수 없습니다. Packages 폴더에서 직접 지우세요.", "확인");
                GUIUtility.ExitGUI();
                return;
            }

            if (!EditorUtility.DisplayDialog("카테고리 제거",
                    $"{category.DisplayName} 카테고리 패키지를 제거합니다.\n모든 빌드 대상 프로필에서 이 카테고리의 제공사 목록도 지웁니다.",
                    "제거", "취소"))
            {
                GUIUtility.ExitGUI();
                return;
            }

            if (_config != null)
            {
                foreach (ProfileTarget target in Enum.GetValues(typeof(ProfileTarget)))
                {
                    var profile = PlatformServicesAssets.GetProfile(_config, target);
                    if (profile != null && profile.GetProviders(category.Id).Count > 0)
                    {
                        PlatformServicesAssets.SetEntries(profile, category.Id, new List<ProviderEntry>(), "Remove category");
                    }
                }
            }

            PackageState.Remove(category.PackageName, $"{category.DisplayName} 제거");
            Navigate(null, null);
        }

        // ---------------------------------------------------------------- 3. 제공사

        private void DrawProviderScreen()
        {
            var category = CategoryInfo.Find(_categoryId);
            var descriptor = FindDescriptor(_categoryId, _providerId);
            if (category == null || descriptor == null)
            {
                EditorGUILayout.HelpBox("제공사를 찾을 수 없습니다.", MessageType.Warning);
                return;
            }

            var profile = DrawProfileStatus();
            var entries = profile == null ? new List<ProviderEntry>() : PlatformServicesAssets.GetEntries(profile, category.Id);
            var state = ProviderStatus.Evaluate(descriptor, _loadedAssemblies, entries, _issues);
            var compiled = ProviderStatus.IsCompiled(descriptor, _loadedAssemblies);

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField(descriptor.DisplayName, EditorStyles.boldLabel);
            EditorGUILayout.LabelField("ID", descriptor.ProviderId);
            EditorGUILayout.LabelField("플랫폼", descriptor.Platforms ?? "-");
            EditorGUILayout.LabelField("상태", ProviderStatus.Label(state));

            using (new EditorGUI.DisabledScope(profile == null || !ProviderStatus.CanApply(state)))
            {
                var applied = ProviderStatus.IsApplied(state);
                if (GUILayout.Button(applied ? "적용 해제" : "적용", GUILayout.Width(120f)))
                {
                    SetApplied(profile, category, descriptor, !applied);
                }
            }

            DrawSdkSection(category, descriptor, state, compiled);
            DrawSettingsSection(category, descriptor, profile, entries);
            DrawExtensionSection(descriptor, profile, entries);

            Section("검사");
            if (_issues.Count == 0)
            {
                EditorGUILayout.LabelField(ProviderStatus.IsApplied(state) ? "문제 없음" : "적용하면 검사합니다.",
                    EditorStyles.miniLabel);
            }
            else
            {
                foreach (var issue in _issues) EditorGUILayout.HelpBox(issue, MessageType.Warning);
            }
        }

        private void DrawSdkSection(CategoryInfo category, ProviderDescriptor descriptor, ProviderState state, bool compiled)
        {
            if (descriptor.InstallKind == SdkInstallKind.None && string.IsNullOrEmpty(descriptor.ManualPath)) return;

            Section("SDK");

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(descriptor.ManualPath)))
                {
                    if (GUILayout.Button("SDK 설치 매뉴얼", GUILayout.Width(140f))) OpenManual(category, descriptor);
                }

                var url = ManualUrl(category, descriptor);
                if (url != null && GUILayout.Button("GitHub에서 보기", GUILayout.Width(120f))) Application.OpenURL(url);
            }

            if (descriptor.InstallKind == SdkInstallKind.None) return;

            if (!string.IsNullOrEmpty(descriptor.SdkPackageName))
            {
                EditorGUILayout.LabelField("SDK 패키지", descriptor.SdkPackageName);
            }

            if (state == ProviderState.SdkMissing)
            {
                if (!string.IsNullOrEmpty(descriptor.SdkUpmInstallId))
                {
                    if (GUILayout.Button($"SDK 설치 ({descriptor.SdkUpmInstallId})", GUILayout.ExpandWidth(false)) &&
                        EditorUtility.DisplayDialog("SDK 설치", $"{descriptor.SdkUpmInstallId}를 설치합니다.", "설치", "취소"))
                    {
                        PackageState.Add(descriptor.SdkUpmInstallId, $"{descriptor.DisplayName} SDK 설치");
                        GUIUtility.ExitGUI();
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox("SDK가 설치되지 않았습니다. 매뉴얼의 '설치' 절을 따라 설치하세요.", MessageType.Info);
                }
            }

            if (descriptor.InstallKind == SdkInstallKind.PackageOrAssets && !string.IsNullOrEmpty(descriptor.SdkSymbol))
            {
                var hasSymbol = PlatformServicesAssets.HasSymbol(_target, descriptor.SdkSymbol);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"심볼 {descriptor.SdkSymbol} ({_target})", hasSymbol ? "있음" : "없음");
                    if (!hasSymbol && descriptor.IsSdkTypePresent() && GUILayout.Button("심볼 추가", GUILayout.Width(80f)))
                    {
                        PlatformServicesAssets.SetSymbol(_target, descriptor.SdkSymbol, true);
                        GUIUtility.ExitGUI();
                    }

                    if (hasSymbol && GUILayout.Button("심볼 제거", GUILayout.Width(80f)))
                    {
                        PlatformServicesAssets.SetSymbol(_target, descriptor.SdkSymbol, false);
                        GUIUtility.ExitGUI();
                    }
                }

                EditorGUILayout.LabelField(
                    "UPM으로 설치한 SDK는 심볼이 자동으로 잡혀 필요 없습니다. .unitypackage로 Assets/에 설치했을 때만 추가합니다.",
                    EditorStyles.wordWrappedMiniLabel);
            }

            if (state == ProviderState.SymbolMissing)
            {
                EditorGUILayout.HelpBox("SDK가 Assets/에 있지만 심볼이 없어 제공사가 컴파일되지 않았습니다.", MessageType.Warning);
            }
            else if (!compiled && state != ProviderState.SdkMissing)
            {
                EditorGUILayout.HelpBox("제공사 어셈블리가 아직 컴파일되지 않았습니다.", MessageType.Info);
            }
        }

        private void DrawSettingsSection(CategoryInfo category, ProviderDescriptor descriptor, PlatformServicesProfile profile,
            List<ProviderEntry> entries)
        {
            Section("설정");

            var settingsType = descriptor.ResolveSettingsType();
            if (settingsType == null)
            {
                EditorGUILayout.LabelField(
                    string.IsNullOrEmpty(descriptor.SettingsTypeName)
                        ? "이 제공사는 설정할 값이 없습니다."
                        : "SDK를 설치해 제공사가 컴파일되면 설정 항목이 나타납니다.",
                    EditorStyles.wordWrappedMiniLabel);
                return;
            }

            var settings = PlatformServicesAssets.FindSettings(descriptor.CategoryId, descriptor.ProviderId, settingsType);
            if (settings == null)
            {
                if (GUILayout.Button("설정 에셋 만들기", GUILayout.Width(140f)))
                {
                    settings = PlatformServicesAssets.CreateSettings(descriptor.CategoryId, descriptor.ProviderId, settingsType);
                    LinkSettings(profile, category, entries, descriptor, settings);
                    GUIUtility.ExitGUI();
                }

                return;
            }

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("에셋", settings, settingsType, false);
            }

            var index = PlatformServicesAssets.IndexOf(entries, descriptor.ProviderId);
            if (index >= 0 && entries[index].Settings != settings &&
                GUILayout.Button("프로필에 이 설정 연결", GUILayout.Width(160f)))
            {
                LinkSettings(profile, category, entries, descriptor, settings);
                GUIUtility.ExitGUI();
            }

            EditorGUILayout.Space(2f);
            UnityEditor.Editor.CreateCachedEditor(settings, null, ref _settingsEditor);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _settingsEditor.OnInspectorGUI();
            }

            EditorGUILayout.LabelField(
                "공개돼도 되는 값(앱 ID, 테스트 광고 단위 ID)만 넣습니다. 비밀 값(SDK 키, 토큰)은 이 에셋에 넣지 않습니다.",
                EditorStyles.wordWrappedMiniLabel);
        }

        private static void LinkSettings(PlatformServicesProfile profile, CategoryInfo category, List<ProviderEntry> entries,
            ProviderDescriptor descriptor, ProviderSettings settings)
        {
            if (profile == null) return;
            var index = PlatformServicesAssets.IndexOf(entries, descriptor.ProviderId);
            if (index < 0) return;

            entries[index] = new ProviderEntry(descriptor.ProviderId, settings);
            PlatformServicesAssets.SetEntries(profile, category.Id, entries, "Link provider settings");
        }

        private static void DrawExtensionSection(ProviderDescriptor descriptor, PlatformServicesProfile profile,
            List<ProviderEntry> entries)
        {
            if (descriptor.InstallKind == SdkInstallKind.None) return;

            Section("SDK 설정 파일");
            var extension = ProviderCatalog.FindExtension(descriptor.CategoryId, descriptor.ProviderId);
            if (extension == null)
            {
                EditorGUILayout.LabelField(
                    "SDK가 설치돼 제공사 Editor 어셈블리가 컴파일되면 SDK 설정 파일 연결과 검사가 나타납니다.",
                    EditorStyles.wordWrappedMiniLabel);
                return;
            }

            // 적용 여부와 상관없이 이 제공사의 설정 에셋을 넘긴다. 적용 전에도 테스트 ID 채우기, SDK 반영을 할 수 있게 한다.
            // 설정 에셋이 없을 때만 프로필 항목에 연결된 설정을 쓴다.
            var settingsType = descriptor.ResolveSettingsType();
            ProviderSettings settings = settingsType == null
                ? null
                : PlatformServicesAssets.FindSettings(descriptor.CategoryId, descriptor.ProviderId, settingsType);

            if (settings == null && profile != null)
            {
                var index = PlatformServicesAssets.IndexOf(entries, descriptor.ProviderId);
                if (index >= 0) settings = entries[index].Settings;
            }

            if (settings == null && settingsType != null)
            {
                EditorGUILayout.HelpBox("설정 에셋이 없습니다. 위 '설정' 영역에서 '설정 에셋 만들기'를 누르거나 제공사를 적용하세요.",
                    MessageType.Info);
            }

            extension.DrawSdkSection(settings);
        }

        private static void OpenManual(CategoryInfo category, ProviderDescriptor descriptor)
        {
            var package = PackageState.Find(category.PackageName);
            var path = package == null ? null : Path.Combine(package.resolvedPath, descriptor.ManualPath);
            if (path != null && File.Exists(path))
            {
                EditorUtility.OpenWithDefaultApp(path);
            }
            else
            {
                EditorUtility.DisplayDialog("SDK 설치 매뉴얼", $"매뉴얼 파일을 찾지 못했습니다.\n{path ?? descriptor.ManualPath}", "확인");
            }

            GUIUtility.ExitGUI();
        }

        private static string ManualUrl(CategoryInfo category, ProviderDescriptor descriptor)
        {
            if (string.IsNullOrEmpty(descriptor.ManualPath)) return null;
            var core = PackageState.CorePackage;
            return core == null
                ? null
                : PackageSourceUtil.BuildGitHubFileUrl(core.name, PackageState.CoreSource(), category.PackageName, descriptor.ManualPath);
        }
    }
}
