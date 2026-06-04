using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Kan2nist.VfxFlipbookBaker.Editor
{
    /// <summary>
    /// Filtered project picker: lists every prefab that a registered backend can bake (contains a
    /// Particle System / VFX Graph), with a search box. Picking one invokes the callback and closes.
    /// </summary>
    public sealed class FlipbookSourcePicker : EditorWindow
    {
        private struct Entry
        {
            public GameObject Go;
            public string Path;
            public string Backend;
        }

        private Action<GameObject> _onPick;
        private readonly List<Entry> _entries = new List<Entry>();
        private string _search = string.Empty;
        private Vector2 _scroll;

        public static void Show(Action<GameObject> onPick)
        {
            var window = CreateInstance<FlipbookSourcePicker>();
            window.titleContent = new GUIContent("Pick Effect");
            window._onPick = onPick;
            window.minSize = new Vector2(380f, 360f);
            window.Rescan();
            window.ShowUtility();
        }

        private void Rescan()
        {
            _entries.Clear();
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                IFlipbookSourceProvider provider = FlipbookSourceRegistry.Resolve(go);
                if (provider == null) continue;
                _entries.Add(new Entry { Go = go, Path = path, Backend = provider.Label });
            }
            _entries.Sort((a, b) => string.Compare(a.Go.name, b.Go.name, StringComparison.OrdinalIgnoreCase));
        }

        private void OnGUI()
        {
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
                if (GUILayout.Button("Rescan", EditorStyles.toolbarButton, GUILayout.Width(60f)))
                    Rescan();
            }

            int shown = 0;
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (Entry e in _entries)
            {
                if (!string.IsNullOrEmpty(_search) &&
                    e.Go.name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0 &&
                    e.Path.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                shown++;

                using (new EditorGUILayout.HorizontalScope("box"))
                {
                    GUILayout.Label(AssetPreview.GetMiniThumbnail(e.Go), GUILayout.Width(22f), GUILayout.Height(22f));
                    using (new EditorGUILayout.VerticalScope())
                    {
                        EditorGUILayout.LabelField(e.Go.name, EditorStyles.boldLabel);
                        EditorGUILayout.LabelField($"{e.Backend}  ·  {e.Path}", EditorStyles.miniLabel);
                    }
                    if (GUILayout.Button("Use", GUILayout.Width(50f), GUILayout.Height(30f)))
                    {
                        _onPick?.Invoke(e.Go);
                        Close();
                    }
                }
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.LabelField($"{shown} effect prefab(s)", EditorStyles.miniLabel);
        }
    }
}
