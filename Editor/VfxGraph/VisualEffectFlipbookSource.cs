#if VFXBAKER_VFXGRAPH
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;

namespace Kan2nist.VfxFlipbookBaker.Editor
{
    /// <summary>
    /// VFX Graph (<see cref="VisualEffect"/>) backend. VFX Graph exposes no absolute-time seek, so
    /// each frame is reached by Reinit() + Simulate() accumulation from zero. GPU randomness makes
    /// this less deterministic than the Shuriken backend (best-effort via a fixed start seed).
    ///
    /// This whole assembly only compiles when com.unity.visualeffectgraph is installed (the
    /// VFXBAKER_VFXGRAPH define comes from the asmdef versionDefines), so Shuriken-only projects
    /// that install the package never pull in VFX Graph.
    /// </summary>
    public sealed class VisualEffectFlipbookSource : IFlipbookSource
    {
        private const float StepDeltaTime = 1f / 60f;
        private const float DefaultDuration = 3f;

        private readonly VisualEffect _vfx;
        private readonly Renderer[] _renderers;

        public VisualEffectFlipbookSource(GameObject instanceRoot)
        {
            _vfx = instanceRoot.GetComponentInChildren<VisualEffect>(true);
            _renderers = instanceRoot.GetComponentsInChildren<Renderer>(true);
        }

        public float ComputeDuration(FlipbookLoopMode mode)
        {
            // VFX Graph has no total-duration API; use a default and rely on the manual override.
            return DefaultDuration;
        }

        public void PrepareDeterminism(int seed)
        {
            _vfx.resetSeedOnPlay = false;
            _vfx.startSeed = (uint)seed;
        }

        public void SampleTo(float t)
        {
            _vfx.Reinit(); // reset to time 0
            if (t <= 0f) return;
            uint steps = (uint)Mathf.Max(1, Mathf.CeilToInt(t / StepDeltaTime));
            _vfx.Simulate(StepDeltaTime, steps);
        }

        public bool TryGetCurrentBounds(out Bounds bounds)
        {
            bounds = default;
            bool has = false;
            foreach (var r in _renderers)
            {
                if (r == null || !r.enabled) continue;
                Bounds b = r.bounds;
                if (b.size == Vector3.zero) continue;
                if (!has) { bounds = b; has = true; }
                else bounds.Encapsulate(b);
            }
            return has;
        }

        private sealed class Provider : IFlipbookSourceProvider
        {
            public string Label => "VFX Graph (GPU sim — non-deterministic)";

            public bool CanHandle(GameObject root) =>
                root != null && root.GetComponentInChildren<VisualEffect>(true) != null;

            public IFlipbookSource Create(GameObject instanceRoot) =>
                new VisualEffectFlipbookSource(instanceRoot);
        }

        [InitializeOnLoadMethod]
        private static void RegisterProvider() => FlipbookSourceRegistry.Register(new Provider());
    }
}
#endif
