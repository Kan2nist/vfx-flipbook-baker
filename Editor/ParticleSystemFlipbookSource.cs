using UnityEditor;
using UnityEngine;

namespace Kan2nist.VfxFlipbookBaker.Editor
{
    /// <summary>
    /// Shuriken (<see cref="ParticleSystem"/>) backend — exact, deterministic time sampling via
    /// <c>ParticleSystem.Simulate(t, withChildren:true, restart:true, fixedTimeStep:true)</c>.
    /// </summary>
    public sealed class ParticleSystemFlipbookSource : IFlipbookSource
    {
        private readonly ParticleSystem _root;
        private readonly ParticleSystem[] _all;
        private readonly ParticleSystemRenderer[] _renderers;

        public ParticleSystemFlipbookSource(GameObject instanceRoot)
        {
            _root = instanceRoot.GetComponentInChildren<ParticleSystem>(true);
            _all = instanceRoot.GetComponentsInChildren<ParticleSystem>(true);
            _renderers = instanceRoot.GetComponentsInChildren<ParticleSystemRenderer>(true);
        }

        public float ComputeDuration(FlipbookLoopMode mode)
        {
            var main = _root.main;
            if (mode == FlipbookLoopMode.Loop)
                return Mathf.Max(0.0001f, main.duration);

            // One-shot: the tail must burn out, so add the longest start lifetime across all systems.
            float maxLifetime = 0f;
            foreach (var ps in _all)
            {
                float life = MaxStartLifetime(ps.main.startLifetime);
                if (life > maxLifetime) maxLifetime = life;
            }
            return Mathf.Max(0.0001f, main.duration + maxLifetime);
        }

        public void PrepareDeterminism(int seed)
        {
            foreach (var ps in _all)
            {
                ps.useAutoRandomSeed = false;
                ps.randomSeed = (uint)seed;
            }
        }

        public void SampleTo(float t)
        {
            // restart:true -> reset to time 0 then fast-forward to t; withChildren:true -> sub-emitters.
            _root.Simulate(t, true, true, true);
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

        private static float MaxStartLifetime(ParticleSystem.MinMaxCurve curve)
        {
            switch (curve.mode)
            {
                case ParticleSystemCurveMode.Constant: return curve.constant;
                case ParticleSystemCurveMode.TwoConstants: return curve.constantMax;
                case ParticleSystemCurveMode.Curve: return curve.curveMultiplier;
                case ParticleSystemCurveMode.TwoCurves: return curve.curveMultiplier;
                default: return curve.constantMax;
            }
        }

        private sealed class Provider : IFlipbookSourceProvider
        {
            public string Label => "Particle System (Shuriken)";

            public bool CanHandle(GameObject root) =>
                root != null && root.GetComponentInChildren<ParticleSystem>(true) != null;

            public IFlipbookSource Create(GameObject instanceRoot) =>
                new ParticleSystemFlipbookSource(instanceRoot);
        }

        [InitializeOnLoadMethod]
        private static void RegisterProvider() => FlipbookSourceRegistry.Register(new Provider());
    }
}
