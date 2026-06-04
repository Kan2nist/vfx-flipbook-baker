using System.Collections.Generic;
using UnityEngine;

namespace Kan2nist.VfxFlipbookBaker.Editor
{
    /// <summary>How the effect length is interpreted.</summary>
    public enum FlipbookLoopMode
    {
        /// <summary>One-shot effect (explosion, lightning): length = duration + longest particle lifetime.</summary>
        OneShot,

        /// <summary>Looping effect (aura): length = one loop period.</summary>
        Loop
    }

    /// <summary>Capture viewing axis. Free orbit is a later addition.</summary>
    public enum FlipbookAxis
    {
        Front,
        Back,
        Left,
        Right,
        Top,
        Bottom
    }

    /// <summary>How transparency is recovered from the rendered frames.</summary>
    public enum FlipbookAlphaMode
    {
        /// <summary>Single render on a transparent background. Correct for alpha-blended particles only.</summary>
        Transparent,

        /// <summary>Render on black AND white, recover premultiplied alpha. Correct for additive/blended.</summary>
        DualBackground
    }

    /// <summary>
    /// A live, deterministically samplable effect instance living inside the preview scene.
    /// Implementations wrap a Particle System (Shuriken) or a VFX Graph.
    /// </summary>
    public interface IFlipbookSource
    {
        /// <summary>Auto-computed effect length in seconds for the given loop mode.</summary>
        float ComputeDuration(FlipbookLoopMode mode);

        /// <summary>Lock randomness so repeated bakes are identical (where the backend allows).</summary>
        void PrepareDeterminism(int seed);

        /// <summary>Jump the simulation to absolute time <paramref name="t"/> (seconds from start).</summary>
        void SampleTo(float t);

        /// <summary>World-space bounds of the currently simulated particles, if any are alive.</summary>
        bool TryGetCurrentBounds(out Bounds bounds);
    }

    /// <summary>Detects whether it can drive a given object and builds an <see cref="IFlipbookSource"/> for it.</summary>
    public interface IFlipbookSourceProvider
    {
        /// <summary>Human-readable backend name shown in the window.</summary>
        string Label { get; }

        /// <summary>True if this provider can bake the given selection root.</summary>
        bool CanHandle(GameObject root);

        /// <summary>Wrap the preview-scene copy of the effect. <paramref name="instanceRoot"/> is the copy, not the scene original.</summary>
        IFlipbookSource Create(GameObject instanceRoot);
    }

    /// <summary>
    /// Decoupling seam: each backend registers its provider on load. The window resolves a provider
    /// for the current selection without referencing the backend assemblies directly — this is what
    /// lets VFX Graph support live in an optional add-on assembly that self-gates on the package.
    /// </summary>
    public static class FlipbookSourceRegistry
    {
        private static readonly List<IFlipbookSourceProvider> Providers = new List<IFlipbookSourceProvider>();

        public static void Register(IFlipbookSourceProvider provider)
        {
            if (provider == null) return;
            foreach (var existing in Providers)
                if (existing.GetType() == provider.GetType()) return; // idempotent across domain reloads
            Providers.Add(provider);
        }

        public static IFlipbookSourceProvider Resolve(GameObject root)
        {
            if (root == null) return null;
            foreach (var provider in Providers)
                if (provider.CanHandle(root)) return provider;
            return null;
        }

        public static IReadOnlyList<IFlipbookSourceProvider> All => Providers;
    }
}
