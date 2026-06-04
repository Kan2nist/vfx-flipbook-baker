using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Kan2nist.VfxFlipbookBaker.Editor
{
    /// <summary>
    /// Tools/VFX/Flipbook Baker — pick an effect (scene object OR project prefab), Preview to a temp
    /// file, then Save the sprite-sheet to the Assets path once you like it. Backends (Shuriken /
    /// VFX Graph) plug in via <see cref="FlipbookSourceRegistry"/>.
    /// </summary>
    public sealed class VfxFlipbookBakerWindow : EditorWindow
    {
        private const int DeterminismSeed = 12345;
        private const string PreviewTempPath = "Temp/FlipbookBakerPreview.png";

        private static readonly int[] FramePresets = { 16, 25, 64 };
        private static readonly int[] SizePresets = { 128, 256, 512, 1024 };

        private GameObject _source;
        private int _frameCount = 16;
        private FlipbookLoopMode _loopMode = FlipbookLoopMode.OneShot;
        private float _durationOverride;
        private FlipbookAxis _axis = FlipbookAxis.Front;
        private int _renderSize = 256;
        private bool _orthographic = true;
        private FlipbookAlphaMode _alphaMode = FlipbookAlphaMode.Transparent;
        private string _outputPath = "Assets/FlipbookBaker/output.png";

        private Texture2D _preview;
        private string _status;
        private Vector2 _scroll;

        [MenuItem("Tools/VFX/Flipbook Baker")]
        public static void Open() => GetWindow<VfxFlipbookBakerWindow>("Flipbook Baker").Show();

        private void OnEnable()
        {
            if (_source == null) _source = GetSelectedGameObject();
        }

        private void OnDisable()
        {
            if (_preview != null) { DestroyImmediate(_preview); _preview = null; }
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            IFlipbookSourceProvider provider = _source != null ? FlipbookSourceRegistry.Resolve(_source) : null;

            EditorGUILayout.LabelField("Source", EditorStyles.boldLabel);
            _source = (GameObject)EditorGUILayout.ObjectField("Effect", _source, typeof(GameObject), true);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Use Selection")) _source = GetSelectedGameObject();
                if (GUILayout.Button("Select from project…"))
                    FlipbookSourcePicker.Show(go => { _source = go; Repaint(); });
            }

            if (_source == null)
                EditorGUILayout.HelpBox("Pick an effect — a scene object or a project prefab with a Particle System / VFX Graph.", MessageType.Info);
            else if (provider == null)
                EditorGUILayout.HelpBox($"'{_source.name}' has no supported effect (Particle System / VFX Graph).", MessageType.Warning);
            else
                EditorGUILayout.HelpBox($"{_source.name}  →  {provider.Label}", MessageType.None);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Frames", EditorStyles.boldLabel);
            DrawPresetRow("Count", FramePresets, ref _frameCount);
            _frameCount = Mathf.Clamp(EditorGUILayout.IntField("Custom count", _frameCount), 2, 256);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Timing", EditorStyles.boldLabel);
            _loopMode = (FlipbookLoopMode)EditorGUILayout.EnumPopup("Loop mode", _loopMode);
            _durationOverride = Mathf.Max(0f, EditorGUILayout.FloatField("Duration override (0 = auto)", _durationOverride));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Camera", EditorStyles.boldLabel);
            _axis = (FlipbookAxis)EditorGUILayout.EnumPopup("Axis", _axis);
            _orthographic = EditorGUILayout.Toggle("Orthographic", _orthographic);
            DrawPresetRow("Render size", SizePresets, ref _renderSize);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Alpha", EditorStyles.boldLabel);
            _alphaMode = (FlipbookAlphaMode)EditorGUILayout.EnumPopup("Mode", _alphaMode);
            EditorGUILayout.HelpBox(_alphaMode == FlipbookAlphaMode.Transparent
                ? "Transparent: one render, correct for alpha-blended effects (smoke, dust)."
                : "Dual-background: two renders, recovers alpha for additive effects (sparks, explosions, lightning).",
                MessageType.None);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);
            _outputPath = EditorGUILayout.TextField("Save path", _outputPath);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(provider == null))
                    if (GUILayout.Button("Preview", GUILayout.Height(32f)))
                        RunPreview(provider);
                using (new EditorGUI.DisabledScope(_preview == null))
                    if (GUILayout.Button("Save", GUILayout.Height(32f)))
                        Save();
            }

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, MessageType.None);

            if (_preview != null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
                float w = EditorGUIUtility.currentViewWidth - 30f;
                Rect r = GUILayoutUtility.GetRect(w, w);
                EditorGUI.DrawTextureTransparent(r, _preview, ScaleMode.ScaleToFit);
            }

            EditorGUILayout.EndScrollView();
        }

        private static GameObject GetSelectedGameObject()
        {
            if (Selection.activeGameObject != null) return Selection.activeGameObject;
            return Selection.activeObject as GameObject; // project prefab selected in the Project window
        }

        private static void DrawPresetRow(string label, int[] presets, ref int value)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(label);
            foreach (int p in presets)
            {
                bool on = value == p;
                if (GUILayout.Toggle(on, p.ToString(), EditorStyles.miniButton) && !on)
                    value = p;
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>Bake into memory + a temp PNG for review. Does NOT write to the Save path.</summary>
        private void RunPreview(IFlipbookSourceProvider provider)
        {
            if (_preview != null) { DestroyImmediate(_preview); _preview = null; }
            _status = null;

            int n = _frameCount;
            var frames = new List<Texture2D>(n);
            FlipbookCaptureRig rig = null;
            try
            {
                rig = new FlipbookCaptureRig(_source, _renderSize, _axis, _orthographic);
                IFlipbookSource source = provider.Create(rig.Instance);
                source.PrepareDeterminism(DeterminismSeed);

                float duration = _durationOverride > 0f ? _durationOverride : source.ComputeDuration(_loopMode);

                // Pass 1 — measure the union of particle bounds across every sampled frame.
                var bounds = new Bounds();
                bool hasBounds = false;
                for (int i = 0; i < n; i++)
                {
                    source.SampleTo(TimeForFrame(i, n, duration));
                    if (source.TryGetCurrentBounds(out Bounds b))
                    {
                        if (!hasBounds) { bounds = b; hasBounds = true; }
                        else bounds.Encapsulate(b);
                    }
                }
                if (!hasBounds) bounds = new Bounds(Vector3.zero, Vector3.one);
                rig.Frame(bounds);

                // Pass 2 — capture each frame.
                for (int i = 0; i < n; i++)
                {
                    EditorUtility.DisplayProgressBar("Flipbook Baker", $"Frame {i + 1}/{n}", (float)i / n);
                    source.SampleTo(TimeForFrame(i, n, duration));
                    frames.Add(rig.Capture(_alphaMode));
                }

                int cols = FlipbookSheetBuilder.ColumnsFor(n);
                _preview = FlipbookSheetBuilder.Build(frames, _renderSize, cols, out int rows);
                FlipbookSheetBuilder.WritePng(_preview, PreviewTempPath); // temp file, outside Assets

                _status = $"Preview: {n} frames → {cols}×{rows} grid ({_preview.width}×{_preview.height}px).\nTemp: {PreviewTempPath}. Press Save to write '{_outputPath}'.";
                Debug.Log($"[Flipbook Baker] {_status}");
            }
            catch (System.Exception e)
            {
                _status = "Preview failed: " + e.Message;
                Debug.LogException(e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                foreach (Texture2D f in frames)
                    if (f != null) DestroyImmediate(f);
                rig?.Dispose();
            }
        }

        /// <summary>Commit the last preview to the Save path (imports + pings when under Assets/).</summary>
        private void Save()
        {
            if (_preview == null) return;
            try
            {
                FlipbookSheetBuilder.WritePng(_preview, _outputPath);
                if (_outputPath.Replace('\\', '/').StartsWith("Assets/"))
                {
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    Object obj = AssetDatabase.LoadMainAssetAtPath(_outputPath);
                    if (obj != null) EditorGUIUtility.PingObject(obj);
                }
                _status = "Saved → " + _outputPath;
                Debug.Log($"[Flipbook Baker] {_status}");
            }
            catch (System.Exception e)
            {
                _status = "Save failed: " + e.Message;
                Debug.LogException(e);
            }
        }

        private static float TimeForFrame(int i, int n, float duration) =>
            n <= 1 ? duration : (float)i / (n - 1) * duration;
    }
}
