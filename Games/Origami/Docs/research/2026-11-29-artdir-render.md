# Origami: rendering tech for a ForgeTax-like mood

## 0. What the reference needs (from t_ss1..t_ss3.jpg)
ForgeTax look: a dark, low-key interior. Most of the frame is near-black brick or wood. A few warm, saturated light pools
(an orange bell, a gold-trimmed display case with a soft top light, red emissive glyphs) are surrounded by strong vignetting
and contact darkness in corners and under objects. Hot spots have soft bloom, the palette is filmic/ACES-like (warm highlights,
desaturated shadows), and materials are textured (brick, plank grain, brushed metal), not flat colours. UI sits on glowing in-world panels.
The renderer needs: **linear colour space + HDR camera + tonemapping/grading + bloom + vignette + AO + several warm shadowed
local lights + emissive surfaces + light fog/depth falloff + AA**. Most of the gain comes from lighting and art direction.
Post-processing finishes the look but does not create it.

## 1. Current state (evidence)
- `Games/Origami/Unity/Packages/manifest.json`: only test-framework 1.4.6, ugui 2.0.0, 2d.sprite and built-in modules. No render pipeline and no post-processing package, so this is the **Built-in RP**.
- `Unity/ProjectSettings/` has only `ProjectVersion.txt` (6000.3.29f1). GraphicsSettings, QualitySettings, PlayerSettings (color space)
  and fog stripping are all **engine defaults**, created fresh in CI. Nothing pins Linear vs Gamma.
- `Scripts/Gameplay/WorkshopView.cs` `BuildLights()`: one directional "Sun" (1.15, soft shadows, strength 0.6), Trilight ambient
  (sky 0.62/0.6/0.6, equator 0.55/0.47/0.40, ground 0.34/0.27/0.21: a **bright** flat fill that works against a dark mood) and one
  lamp point light (0.9, range 2.4, no shadows). Comment: "built-in RP, no fog — ARCHITECTURE §14.5".
- `Scripts/Gameplay/CameraRig.cs` `Setup()`: perspective camera, `clearFlags = SolidColor`. No HDR/MSAA/post settings.
- `Scripts/Systems/Materials.cs`: runtime materials use "Legacy Shaders/Diffuse" → "Standard" (lit) and "Sprites/Default" (unlit).
- `Editor/ArtImportRules.cs`: every imported model material becomes **"Standard"**, metallic 0, smoothness 0.15.
- `Editor/StudioBuild.cs`: builds an **empty** generated scene `Assets/Game/Scenes/Generated/Bootstrap.unity`, StandaloneWindows64.
- `Docs/tech/ARCHITECTURE.md` §14.5 bans `RenderSettings.fog` because automatic variant stripping looks at the (empty) build scene.
- CI (`.github/workflows/unity.yml`): GameCI `unity-test-runner@v4.3.2` (EditMode+PlayMode) then `unity-builder@v4` with
  `buildMethod: StudioBuild.Build`. Last green run 46096898759 (ORIGAMI-019): tests 4m12s, Windows build 2m25s, whole job about 7 min
  (cached Library). Job timeout 40 min. The build log shows stripping works well: `Standard` FORWARD vp "Full variant space 1.328 →
  After built-in stripping 16".
- Art folder is 2.4 MB (budget 30 MB), so there is plenty of room for PBR texture sets.

## 2. Package facts (queried packages.unity.com on 2026-11-29)
| Package | Registry facts | For Unity 6000.3 |
|---|---|---|
| `com.unity.postprocessing` (PPv2) | latest **3.5.4** (published 2026-03-13; 3.5.3 2026-03-04, 3.5.1 2025-09). `unity: 2019.4`, **not flagged deprecated** | Built-in RP only. Still maintained, so use **3.5.4** |
| `com.unity.render-pipelines.universal` | public registry tops out at 10.10.1 (2020.3). From Unity 2023+ URP is a **core package shipped with the editor**, locked to the editor version | 6000.3 ships URP **17.3.0** (manifest `"com.unity.render-pipelines.universal": "17.3.0"`, which pulls core RP 17.3.0) |

Caveat: Unity has announced that the Built-in RP is being phased out in a future Unity 6.x release. It is fully supported
in 6000.3, and our Unity version is pinned (AGENTS.md §5), so this does not block anything now. Record it in DECISIONS as a known long-term risk.

## 3. Options compared

### (A) Built-in RP + Post Processing Stack v2 3.5.4 (recommended)
Effects: Bloom (threshold, intensity, soft knee, dirt), Color Grading (HDR mode, ACES tonemapper, temperature/tint, lift-gamma-gain,
channel mixer), Vignette, Ambient Occlusion (Scalable AO, or Multi-Scale Volumetric AO on DX11 compute), Auto Exposure, Depth of Field,
Grain, Chromatic Aberration, and AA (FXAA/SMAA/TAA) on `PostProcessLayer`.

Code-first setup, no editor needed:
- Runtime volume: `PostProcessManager.instance.QuickVolume(layer, priority, settings...)` builds a global volume from
  `ScriptableObject.CreateInstance<Bloom>()` etc. This API exists so code can set up volumes. Set each setting with
  `bloom.enabled.Override(true); bloom.intensity.Override(3f);`. Destroy the volume and profile in OnDestroy (our ownership rule).
- `PostProcessLayer` on the main camera: `volumeLayer = 1 << N`, `antialiasingMode = SubpixelMorphologicalAntialiasing`.
  **Risk: PostProcessResources.** The layer needs the package's `PostProcessResources` asset
  (`Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset`, which references all PPv2 shaders). In the editor it is
  found automatically. In a player the asset must be referenced by something in the build. Fix it in `StudioBuild.Build`: when generating
  the Bootstrap scene, add a "Main Camera" (tag MainCamera) with a `PostProcessLayer` and call
  `layer.Init(AssetDatabase.LoadAssetAtPath<PostProcessResources>(path))` before `SaveScene`. `CameraRig.EnsureCamera()` already prefers
  `Camera.main`, so it will pick that camera up. For PlayMode tests (no Bootstrap scene), use a `#if UNITY_EDITOR` AssetDatabase fallback.
  Its shaders then go into the player through that reference. Verify this in a spike before building anything else on it.
- Keeps every existing decision: Standard materials, `ArtImportRules`, `Materials.cs`, the "Standard" assertions in
  `Tests/PlayMode/AssetPipeline/AssetPipelineTests.cs`, and the stripping behaviour (16 variants).
- IMGUI: `OnGUI` draws after camera rendering and post-processing, so the HUD is not bloomed or graded. That is what we want.
- CI cost: one package import plus PPv2 shader compiles (bloom/uber/AO/SMAA, small variant counts). Expect +1–3 min on the first
  (cold-cache) run. The `Library-<game>-<hash(manifest)>` cache key changes with the manifest, so the first run is cold anyway.
- Packages change = an **architect task** (AGENTS.md §12).

### (B) Switch to URP 17.3.0
Pros: better long-term support, Forward+ (many local lights without per-object limits), SSAO renderer feature, built-in Volume
post-processing (Bloom, Tonemapping ACES, ColorAdjustments, Vignette, etc.), decals, cheaper point-light shadows via the shadow atlas.

What it costs here:
1. **Pipeline assets from code.** In the editor at build/test time (an `[InitializeOnLoad]` editor class plus `StudioBuild`):
   `var data = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(data, ".../Generated/Renderer.asset");`
   `var rp = UniversalRenderPipelineAsset.Create(data); AssetDatabase.CreateAsset(rp, ".../Generated/URP.asset");`
   then `GraphicsSettings.defaultRenderPipeline = rp; QualitySettings.renderPipeline = rp;` (for every quality level:
   loop `QualitySettings.SetQualityLevel(i)`). This writes `ProjectSettings/GraphicsSettings.asset`/`QualitySettings.asset`
   inside the CI checkout. That is fine because they are not committed, but they must be recreated identically on every run before the first
   import. URP 17 also needs the `UniversalRenderPipelineGlobalSettings` asset (it holds the runtime shader resources). Unity creates it
   automatically when URP becomes active, but in batchmode that has to be checked (`Assets/Settings/` or similar, random GUID each CI run).
   Creating the pipeline asset at *runtime* with `CreateInstance` is not reliable in a player: renderer resources and post-process shaders
   are only wired up through editor-side resource reloading and global settings that must be part of the build. Do it at editor/build time.
2. **Every material breaks.** Built-in shaders ("Standard", "Legacy Shaders/Diffuse") render **magenta** in URP.
   `ArtImportRules.ApplyMaterialRules` must switch to "Universal Render Pipeline/Lit" (`_BaseColor`, `_BaseMap`, `_Smoothness`,
   `_Metallic`) and bump `Version` to force a reimport. Set the shader explicitly instead of relying on the active pipeline's
   `MaterialDescription` preprocessor, so the import order (assets imported before the pipeline is assigned) does not matter.
   `Materials.cs` lit chain → "Universal Render Pipeline/Lit"/"Simple Lit". These are kept in the build only if a built
   material references them (same trick as §14.5) or through a ShaderVariantCollection. "Sprites/Default" still works (unlit pass without
   LightMode renders as SRPDefaultUnlit). `CharacterView`/`WorkshopView` code that uses `_Color` MaterialPropertyBlocks must move
   to `_BaseColor`. The "Standard" assertions in `AssetPipelineTests.cs` need rewriting.
3. Post-processing from code: `var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.Add<Bloom>(true).intensity.Override(2f);`
   then a `Volume { isGlobal = true, sharedProfile = p }` and `cam.GetUniversalAdditionalCameraData().renderPostProcessing = true`.
   This part is easy. SSAO, though, is a *renderer feature* added to the renderer data asset at editor time
   (`ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>()` + `AssetDatabase.AddObjectToAsset` + `rendererFeatures.Add`,
   then `SetDirty`). In 17.x the `rendererFeatures` list and its feature map have to be kept in sync, so a hand-built asset is fragile.
4. IMGUI works under URP (drawn after the camera stack).
5. CI: URP/Lit is a large shader (thousands of variants before stripping), and URP's own stripper depends on the asset settings.
   Expect the first cold build at **+5–15 min** and the test run at +2–5 min (URP package import and shader compile). With the cache it is
   probably +1–3 min, which still fits the 40/25-min timeouts but cuts into the margin.
6. Risk summary: high. It touches ArtImportRules, Materials, all views, tests and ProjectSettings generation at once, and ships every
   future visual bug only through CI. It needs a dedicated architect migration task.

### (C) Built-in RP + hand-rolled effects
`OnRenderImage(src, dst)` with our own `.shader` text files (kept in the build by putting them in a `Resources/` folder or
referencing them from a Resources material). Vignette, lift/gamma/gain, ACES-fit tonemap and grain fit in one ~80-line uber shader.
Bloom (13-tap downsample/tent upsample chain) is about 150 lines and doable. A usable AO (SAO with a depth-normals texture) is the
hard part. Edge cases (HDR formats, MSAA resolve, odd resolutions) are already solved in PPv2. Feasible, but it reimplements a
maintained Unity package with no gain. Keep it **only as a fallback** if PPv2 fails the CI spike (vignette + grade + tonemap + simple bloom).

## 4. Lighting and other features (all from code; same advice for A, URP notes in brackets)
- **Linear colour space:** do it first. `PlayerSettings.colorSpace = ColorSpace.Linear` works in batchmode. Put it in an editor
  `[InitializeOnLoad]` class (not only in `StudioBuild`) so EditMode/PlayMode tests render the same as the player. It triggers a texture
  reimport once per cold Library. Log `PlayerSettings.colorSpace` in `StudioBuild` and assert `QualitySettings.activeColorSpace == Linear` in a
  PlayMode test. All light/ambient colours must be retuned after the switch (linear makes falloff and highlights look physically correct).
- **HDR camera:** `cam.allowHDR = true` (BiRP default render target becomes ARGBHalf when the tier allows it). This is needed for bloom on emissive values above 1.
- **Lights:** drop the bright Trilight ambient. Use `AmbientMode.Flat` or Trilight at ~0.05–0.12 (warm-dark), or set
  `RenderSettings.ambientProbe` to a hand-built `SphericalHarmonicsL2` for a cheap fake bounce. Lower the directional "Sun" heavily
  (or night-only window light). Add 3–5 warm point/spot lights: desk lamp, counter spot, bedside, book corner.
  BiRP: set `QualitySettings.pixelLightCount = 6..8` at runtime, otherwise extra lights fall back to per-vertex (default count is 4).
  [URP: per-object limit 8 in Forward; Forward+ removes it.]
- **Point-light shadows cost:** BiRP renders a cubemap shadow (6 depth passes of the shadow casters in range) per shadowed point light
  every frame. Our room has about 30 renderers, so 2–3 shadowed point lights (Soft, `shadowResolution` Medium) are fine on desktop.
  Prefer **spot lights** for the hero lights (1 pass each) and leave fill lights unshadowed. Set `QualitySettings.shadowDistance` ≈ 12,
  `shadowCascades` 2 or 4 and `shadowResolution` High at runtime (no QualitySettings asset exists). [URP: additional-light shadow atlas.]
- **Reflection probe:** `new GameObject().AddComponent<ReflectionProbe>()`, `mode = Realtime`, `refreshMode = ViaScripting`,
  `boxProjection = true`, size = room bounds, `RenderProbe()` once after the room is built (and on day/night change). This gives the gold
  trims/metal of the display case their glints and needs no baking.
- **Baked GI / light probes:** not practical. The room is built at runtime, and baking (`Lightmapping.Bake`) would need the room in an
  editor scene plus CPU lightmapper time in CI. Use fake bounce lights and the ambient SH probe instead.
- **Fake AO:** (1) PPv2 Scalable AO (screen-space, fast, best value). (2) Blob/contact shadows: an unlit multiply quad with a radial
  gradient texture generated in code (`Texture2D` + `SetPixels`) under furniture and the character's feet. (3) AO baked into vertex colours or
  the texture sets of new assets. [URP: SSAO renderer feature.]
- **Emissive glow:** the most reliable route is an **unlit** material ("Sprites/Default", always in the build) with HDR colour intensity
  2–6 on the lamp bulb, candle flame, sign glyphs and the "selected fold" highlight. Bloom picks it up. Do not rely on the Standard
  `_EMISSION` keyword on runtime-made materials: the variant is stripped unless a built material uses it. If needed, add a
  ShaderVariantCollection or make the model's FBX material emissive at import time.
- **Fog** (lifts the §14.5 ban): automatic fog stripping keeps fog variants only for fog modes used by scenes in the build. The build
  scene is generated by `StudioBuild`, so **set `RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;`
  in `StudioBuild.Build()` on the new scene before `SaveScene`**. Variants for that mode are then kept, and runtime code can turn fog on
  and adjust density/colour. Alternative: set GraphicsSettings fog stripping to Custom (`m_FogStripping`, `m_FogKeepExp2`) through
  `new SerializedObject(GraphicsSettings.GetGraphicsSettings())`. PlayMode tests in the editor are not affected by stripping, so only a
  player-side check (screenshot job, §6) catches a regression. Use a very light, dark-brown exp2 fog (density ~0.04–0.08) for depth.
- **Anti-aliasing:** `QualitySettings.antiAliasing = 4` (MSAA, BiRP forward; works with HDR in 6000.x) or PPv2 SMAA on the layer
  (cheaper, also smooths specular). Use SMAA with PPv2, or MSAA x4 if no post. [URP: `msaaSampleCount` on the asset.]
- **Materials:** textured PBR sets (brick, wood planks, plaster, paper) from ambientCG/Poly Haven (CC0; 1K JPG ≈ 1–3 MB per set incl.
  normal) under the 30 MB budget. ArtImportRules already maps `_NormalGL` names to NormalMap. Runtime materials should be
  `new Material(model.sharedMaterial)` copies with `mainTexture`/`_BumpMap` set (with `_NORMALMAP` enabled only if an imported material
  already uses that variant). The cleanest route is to apply textures at import time in a new rule so the variant exists.

## 5. Recommendation
1. **Stay on the Built-in RP and add `com.unity.postprocessing` 3.5.4** (architect task: manifest + `StudioBuild` scene camera with
   PostProcessLayer/resources + linear colour space `[InitializeOnLoad]` + fog-mode on the build scene + ARCHITECTURE §14.5 update).
2. A developer task then retunes the lighting (dark ambient, 3–5 warm local lights with 2 shadowed spots, reflection probe, HDR,
   emissive unlit bulbs, contact blob shadows) and adds a code-built global volume: ACES tonemapping, post-exposure ~ +0.3,
   temperature +10, saturation −10, Bloom intensity ~2 / threshold 1.0 / soft knee 0.5, Vignette 0.35–0.45 smooth 0.4, Scalable AO
   intensity ~1.0 / radius 0.25, SMAA.
3. Keep URP (B) as a separate, later migration only if PPv2 fails the spike or we hit the light-count/shadow cost ceiling. Use (C) as
   the emergency fallback.

Why: (A) gets ~90% of the ForgeTax look (the look is lighting + grading + bloom + vignette + AO + textures) while keeping every existing
decision, test and the 16-variant stripping profile. (B) adds a full material/test migration and generated ProjectSettings in exchange for
features we barely need in a single small room.

Risks for (A): (r1) PostProcessResources not reaching the player. Mitigated by the scene reference and checked by the screenshot job.
(r2) Linear switch makes current colours look washed out until retuned (expected; do it in the same task). (r3) BiRP long-term deprecation
(documented, version pinned). (r4) Point-light shadow cost if someone shadows every light (rule: max 2 shadowed local lights).

## 6. Verification in CI
- **Editor PlayMode tests (existing runner):** assert configuration, not pixels. GameCI's test runner runs headless
  (`-batchmode -nographics`; `Materials.cs` already notes that shaders report unsupported in such runs), so `Camera.Render` produces nothing.
  Tests: camera has `PostProcessLayer` with non-null resources, global volume with Bloom/Vignette/ColorGrading enabled,
  `QualitySettings.activeColorSpace == Linear`, `cam.allowHDR`, at least N lights and ≤ 2 shadowed local lights, ambient intensity below a threshold,
  `RenderSettings.fog` state, and the reflection probe exists. Any pixel test must `Assert.Ignore` when
  `SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null`.
- **New job `screenshots` (recommended, lets humans review the look without running the game):**
  `needs: unity`, `runs-on: windows-latest`. Download the `<G>-windows-build` artifact and run
  `Origami.exe -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -force-d3d11 -capture-shots shots -logFile shots/player.log`.
  GitHub's Windows runners have no GPU but D3D11 falls back to the WARP software rasterizer, which is slow but fine for a few frames.
  Bootstrap code: if `-capture-shots <dir>` is on the command line, run a scripted tour (walking view, near the counter, seated
  fold view, book open, night/lamp view). Each pose waits 3 frames, then `ScreenCapture.CaptureScreenshot(path)`
  (or render to a 1280×720 `RenderTexture` → `ReadPixels` → `EncodeToPNG`), then `Application.Quit(0)`. Upload `shots/` with
  `actions/upload-artifact@v4` as `<G>-screenshots` and also write them into `$GITHUB_STEP_SUMMARY`. This tests the **real player**
  (stripping, PostProcessResources, fog variants, magenta shaders), which editor tests cannot. No Unity licence is needed in this job.
  Add a pixel sanity script (Python/Pillow) that fails if a screenshot is >5% pure magenta (missing shader), mean luminance is outside
  0.06–0.35 (too bright/black), or the corner/centre luminance ratio is above 0.8 (no vignette). Cost: ~3–5 Windows minutes
  (2× billing on private repos). Timeout 10 min.
- If WARP turns out unusable, fall back to a Linux job running the editor in PlayMode with graphics under
  `xvfb-run` + `-force-glcore` (Mesa llvmpipe). This needs the licence and a custom step instead of the test runner.
- Before the full rollout, do a **spike task** (architect): add the PPv2 package + StudioBuild camera + linear + the screenshot job, with only
  bloom+vignette on, and check one CI run for (a) build time delta, (b) screenshot shows bloom/vignette, (c) no magenta.
