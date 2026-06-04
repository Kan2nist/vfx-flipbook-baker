using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kan2nist.VfxFlipbookBaker.Editor
{
    /// <summary>
    /// Owns a throwaway preview scene containing a copy of the selected effect, a capture camera and
    /// a render texture. Capture mirrors the proven editor pattern: cam.Render() -> RenderTexture.active
    /// -> ReadPixels -> Apply -> restore. Dispose closes the scene and releases the RT.
    /// </summary>
    public sealed class FlipbookCaptureRig : IDisposable
    {
        private readonly Scene _scene;
        private readonly Camera _cam;
        private readonly GameObject _instance;
        private readonly int _size;
        private readonly FlipbookAxis _axis;
        private readonly bool _orthographic;
        private RenderTexture _rt;

        /// <summary>The preview-scene copy of the effect — drive this, never the scene original.</summary>
        public GameObject Instance => _instance;

        public FlipbookCaptureRig(GameObject source, int size, FlipbookAxis axis, bool orthographic)
        {
            _size = size;
            _axis = axis;
            _orthographic = orthographic;

            _scene = EditorSceneManager.NewPreviewScene();

            _instance = UnityEngine.Object.Instantiate(source);
            _instance.name = source.name + "__flipbook";
            _instance.hideFlags = HideFlags.HideAndDontSave;
            EditorSceneManager.MoveGameObjectToScene(_instance, _scene);
            _instance.transform.position = Vector3.zero;
            _instance.transform.rotation = Quaternion.identity;
            _instance.SetActive(true);

            var camGo = new GameObject("__FlipbookCamera");
            EditorSceneManager.MoveGameObjectToScene(camGo, _scene);
            _cam = camGo.AddComponent<Camera>();
            _cam.scene = _scene;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.orthographic = orthographic;
            _cam.nearClipPlane = 0.001f;
            _cam.farClipPlane = 10000f;
            _cam.allowMSAA = false;

            var lightGo = new GameObject("__FlipbookLight");
            EditorSceneManager.MoveGameObjectToScene(lightGo, _scene);
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;

            _rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            _cam.targetTexture = _rt;
        }

        /// <summary>Position and size the camera so <paramref name="worldBounds"/> fills the frame from the chosen axis.</summary>
        public void Frame(Bounds worldBounds)
        {
            GetAxisVectors(_axis, out Vector3 forward, out Vector3 up);

            Vector3 center = worldBounds.center;
            Vector3 ext = worldBounds.extents;

            _cam.transform.rotation = Quaternion.LookRotation(forward, up);
            Vector3 right = _cam.transform.right;
            Vector3 camUp = _cam.transform.up;

            // Project the AABB half-extents onto the camera basis to get the needed half sizes.
            float halfW = Mathf.Abs(right.x) * ext.x + Mathf.Abs(right.y) * ext.y + Mathf.Abs(right.z) * ext.z;
            float halfH = Mathf.Abs(camUp.x) * ext.x + Mathf.Abs(camUp.y) * ext.y + Mathf.Abs(camUp.z) * ext.z;
            float halfD = Mathf.Abs(forward.x) * ext.x + Mathf.Abs(forward.y) * ext.y + Mathf.Abs(forward.z) * ext.z;

            const float margin = 1.08f;
            float halfExtent = Mathf.Max(halfW, halfH) * margin;
            if (halfExtent < 0.0001f) halfExtent = 0.5f;

            float distance;
            if (_orthographic)
            {
                _cam.orthographicSize = halfExtent;
                distance = halfD + halfExtent + 1f;
            }
            else
            {
                _cam.fieldOfView = 50f;
                distance = halfD + halfExtent / Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            }

            _cam.transform.position = center - forward * distance;
            _cam.nearClipPlane = Mathf.Max(0.001f, distance - halfD - halfExtent - 1f);
            _cam.farClipPlane = distance + halfD + halfExtent + 10f;
        }

        public Texture2D Capture(FlipbookAlphaMode mode)
        {
            if (mode == FlipbookAlphaMode.DualBackground)
                return CaptureDualBackground();

            _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.Render();

            var tex = new Texture2D(_size, _size, TextureFormat.RGBA32, false);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            tex.ReadPixels(new Rect(0f, 0f, _size, _size), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            return tex;
        }

        // Render the current frame on black AND white, then recover premultiplied alpha from the
        // difference: out = premult + (1-a)*bg  =>  a = 1 - (white - black). Correct for additive
        // particles, which a single transparent pass cannot represent.
        private Texture2D CaptureDualBackground()
        {
            Color32[] onBlack = RenderRead(new Color(0f, 0f, 0f, 1f));
            Color32[] onWhite = RenderRead(new Color(1f, 1f, 1f, 1f));

            var px = new Color32[onBlack.Length];
            for (int i = 0; i < px.Length; i++)
            {
                float blackR = onBlack[i].r / 255f, blackG = onBlack[i].g / 255f, blackB = onBlack[i].b / 255f;
                float whiteR = onWhite[i].r / 255f, whiteG = onWhite[i].g / 255f, whiteB = onWhite[i].b / 255f;

                float a = 1f - ((whiteR - blackR) + (whiteG - blackG) + (whiteB - blackB)) / 3f;
                a = Mathf.Clamp01(a);
                if (a <= 0.0015f) { px[i] = new Color32(0, 0, 0, 0); continue; }

                // Premultiplied colour is the black-background capture; divide out alpha for straight RGBA.
                byte r = (byte)(Mathf.Clamp01(blackR / a) * 255f);
                byte g = (byte)(Mathf.Clamp01(blackG / a) * 255f);
                byte b = (byte)(Mathf.Clamp01(blackB / a) * 255f);
                px[i] = new Color32(r, g, b, (byte)(a * 255f));
            }

            var tex = new Texture2D(_size, _size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private Color32[] RenderRead(Color background)
        {
            _cam.backgroundColor = background;
            _cam.Render();

            var tmp = new Texture2D(_size, _size, TextureFormat.RGBA32, false);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            tmp.ReadPixels(new Rect(0f, 0f, _size, _size), 0, 0);
            tmp.Apply(false, false);
            RenderTexture.active = prev;

            Color32[] colors = tmp.GetPixels32();
            UnityEngine.Object.DestroyImmediate(tmp);
            return colors;
        }

        public void Dispose()
        {
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null)
            {
                _rt.Release();
                UnityEngine.Object.DestroyImmediate(_rt);
                _rt = null;
            }
            if (_scene.IsValid())
                EditorSceneManager.ClosePreviewScene(_scene);
        }

        private static void GetAxisVectors(FlipbookAxis axis, out Vector3 forward, out Vector3 up)
        {
            switch (axis)
            {
                case FlipbookAxis.Front:  forward = Vector3.forward; up = Vector3.up;      break;
                case FlipbookAxis.Back:   forward = Vector3.back;    up = Vector3.up;      break;
                case FlipbookAxis.Left:   forward = Vector3.right;   up = Vector3.up;      break;
                case FlipbookAxis.Right:  forward = Vector3.left;    up = Vector3.up;      break;
                case FlipbookAxis.Top:    forward = Vector3.down;    up = Vector3.forward; break;
                case FlipbookAxis.Bottom: forward = Vector3.up;      up = Vector3.back;    break;
                default:                  forward = Vector3.forward; up = Vector3.up;      break;
            }
        }
    }
}
