# Changelog

All notable changes to this package are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-06-05

### Added
- `Tools/VFX/Flipbook Baker` editor window: pick an effect, Preview, then Save a PNG sprite-sheet.
- **Particle System (Shuriken)** backend — deterministic `ParticleSystem.Simulate` sampling, fixed seed.
- **VFX Graph** backend — optional add-on assembly, auto-enabled (asmdef `versionDefines`) only when
  `com.unity.visualeffectgraph` is installed; `Reinit()` + `Simulate()` stepping (best-effort determinism).
- Source selection: scene object, drag-in, **Use Selection**, or a filtered **Select from project…** picker.
- Isolated preview-scene capture rig (ARGB32 render texture) with two-pass auto-framing across all frames.
- Alpha modes: **Transparent** (alpha-blended) and **Dual-background** (recovers alpha for additive effects).
- 6 axis presets, orthographic/perspective, grid sprite-sheet assembly (ceil(sqrt(N)) columns), PNG export.
- **Preview** (temp file) / **Save** (Assets path) split.
- Backend provider-registry seam decoupling the window from the effect backends.
