# Origami — art direction from the ForgeTax reference

Reference: ForgeTax (Steam app 5245810), described in the store data as a "first-person forging roguelite".
Screenshots examined: `scratchpad/ref/ss1.jpg` to `ss4.jpg` (1920×1080 originals of `t_ss*.jpg`).
The goal is to reproduce the **feel**. Copy no assets, logos or names.

Measured with PIL, using luminance 0.2126R + 0.7152G + 0.0722B on a 192×108 downsample:

| shot | content | mean L | median | p95 | px with L<20 | px with L>200 | centre vs corner L |
|---|---|---|---|---|---|---|---|
| ss1 | counter, caged dragon eye, bell | 24 | 15 | 82 | 58 % | 0.0 % | 9 / 16 (dark subject in the centre) |
| ss2 | anvil close-up, stat sign, wall calendar | 51 | 36 | 152 | 36 % | 0.4 % | **85 / 39** |
| ss3 | relic vending machine, brass display cases | 33 | 19 | 109 | 52 % | 0.4 % | 33 / 28 |
| ss4 | forge fire, ghost merchant, brick wall | 20 | 11 | 72 | 72 % | 0.1 % | **44 / 9** |

**Main finding.** These are dark images. About half the frame is near-black, the median is about 15–36 out of 255, and only
0.1–0.4 % of the pixels are bright. Pools of warm light pick out the subject. Our workshop does the opposite: bright plaster
walls `WallColor (0.93,0.88,0.79)`, a 1.15-intensity directional "sun", bright trilight ambient (sky 0.62) and a 0.6 shadow
strength (`Scripts/Gameplay/WorkshopView.cs` lines 50–77). That gives an evenly lit, low-contrast, toy-like room.

---

## 1. Camera

- **First person, eye height.** The player character is never seen. This is the biggest reason ForgeTax does not look
  "crude": there is no player avatar to judge. The only character on screen (ss4) is a stylised, faceless hooded ghost.
- **FOV:** about 60–70° vertical (estimated). The edges converge strongly: the relic cases in ss3 and the counter planks in
  ss1 recede quickly. It reads as a "natural eye" FOV, not a telephoto one.
- **The workbench is very close.** In ss2 the anvil, sword and sign fill the whole width, about 0.7–1.0 m from the eye.
  Props are cropped by the frame edges: the hammer handle bottom-right, the calendar top-left, the counter edge
  bottom-left in ss1. Cropping hints at a room beyond the frame without showing it.
- **Framing:** the subject is centred and slightly low, and the frame has a lot of dark negative space. There is a 1–2 px
  centre dot reticle: ss1 pixel (960,540) = (179,174,154) on a black background.
- **No depth of field.** Everything is sharp, as the frame is small.

Our current camera is a third-person quarter view: offset (0, 6.0, −5.5), which is about 47° down, at FOV 50
(`CameraRig.cs` lines 21–24). It shows the whole room from above, like a dollhouse, and shows the chibi character all the time.

## 2. Lighting

- **No sun or sky light.** No light source covers the whole frame. The ambient is near-black and slightly warm/olive.
  Shadowed walls sample `#0A0A05` (ss4), and the floor `#17150E` (ss3).
- **Key lights are practical lights:**
  - Forge fire (ss4): an emissive core `#FDDD8E` at the top of the range, an orange falloff on the brick arch `#6F2D14`, and
    a light radius of about 2 m. The wall beyond it goes black.
  - A warm light over the anvil/sign (ss2) lights a disc about 1.5 m across. The lit brick is `#412211` and the lit paper
    `#B39462`.
  - Small spotlights at the top of each relic case (ss3): a white hot spot `#FEFEFD` falls on teal-green backs `#4E5D3F` and
    makes a highlight along the brass trim `#EFDDA1`.
- **Colour temperature:** mostly warm (about 2000–2700 K: fire and tungsten), with **one cool accent** per scene for contrast.
  Examples are the teal relic cases (ss3), the cyan ghost (ss4) and the blue scale icons on the calendar `#144A58`.
- **Contrast:** very high. The lit subject is 4–10× brighter than its surroundings. Light falls off fast (small range,
  quadratic attenuation).
- **Shadows:** soft and dark. The corners have contact darkening (brick mortar, under the counter lip, behind the bell).
  This looks like SSAO or baked AO.
- **Emissive:** the fire, the sign's colour bars (they glow), the dragon eye `#F57637` (unlit, emissive) and the ghost's
  rim. Emissive surfaces bloom.

## 3. Post-processing (inferred)

| effect | evidence | strength |
|---|---|---|
| HDR + filmic tonemap (ACES-like) | the fire core turns pale yellow `#FDDD8E` instead of clipping to orange, and the highlights roll off smoothly | strong |
| Bloom | halo around the fire grate, the sign's coloured bars, the brass case trim and the hot spots in ss3 | medium, threshold about 1, soft knee |
| Vignette | ss2 centre/corner 85/39 and ss4 44/9 | medium–strong (about 0.35–0.45) |
| Ambient occlusion | dark mortar lines and dark creases where props meet the floor | medium |
| Colour grade | warm shadows (black is `#090604`/`#130703`, not neutral), slightly desaturated mid-tones, saturated only at emitters | subtle |
| Film grain / DOF / chromatic aberration | not visible | none |

## 4. Materials and textures

- **Stylised but textured.** Nothing is flat colour. Every surface has a low-frequency hand-painted noise or grain texture.
- **Low texel density, crunchy pixels.** The stone lintel in ss1 and the brick in ss2 show visible square texels, which
  means low-resolution textures (about 64–256 px per metre) with point or near-point filtering. This "PS1-meets-painterly"
  grain makes simple geometry look crafted.
- **Wood:** strong long grain streaks (the counter in ss1, the relic machine housing in ss3). Dark stained boards
  `#1C1F1A` on the counter, light raw planks `#CB9861` on the coffin sword.
- **Brick and stone:** each brick is modelled proud of the wall with a deep mortar gap. The plaster is torn at the edges in
  patches (ss4), showing brick underneath. The decals add age.
- **Metal:** dark iron with rounded rivets (ss1 cage), a brass bell (`#82401C` in shadow up to `#BDA764` in light), and a
  real specular highlight. Metal is the only glossy material. Wood and stone are matte.
- **Wear:** chipped bevels, small wood splinter cubes (ss3 counter), scuffed edges.

## 5. Geometry style

- Low–mid poly with **chunky bevels on everything**: the sign board, counter lip, case frames and anvil. Proportions are
  slightly exaggerated (thick planks, oversized rivets, a fat bell).
- There are many small props per square metre: bell, calendar, plaque, flip counter, hammer, rivets, splinters.
  This density reads as "a lived-in place". Our room has about 20 props spread over an 8×6 m floor seen from above.
- Clean silhouettes that read in the dark. The fire glow outlines the ghost.

## 6. Palette (sampled from the screenshots)

| role | hex | where |
|---|---|---|
| shadow black (warm) | `#090604` | ss2/ss4 dominant cluster |
| deep brown shadow | `#2E170A` | ss2 brick in half-shadow |
| lit brick / wood mid | `#57351C` | ss2 dominant cluster (13 %) |
| warm wood light | `#C19E6F` | ss2 cluster (12 %): sign and calendar paper |
| raw plank highlight | `#CB9861` | coffin-sword planks |
| fire core / warm highlight | `#FDDD8E` | forge embers |
| ember orange | `#F57637` | dragon eye, forge falloff `#6F2D14` |
| brass | `#EFDDA1` lit / `#BDA764` mid | case trim, bell |
| cool accent teal | `#4E5D3F` (case) / `#144A58` (ink) / ghost cyan | relic cases, calendar icons |
| ink red | `#661710` (mean) | calendar X marks |
| UI off-white | `#E9E7E1` | sign title |
| HUD gold | `#F9CA20` icon / `#F7DD9B` digits | bottom-left counter |
| stat colours | `#EB735F` `#C2F2CA` `#B5DFF0` `#EABBEC` | sign categories (pastel, they glow) |

The pattern: about 80 % of the frame is warm browns from `#090604` to `#57351C`, small warm highlights take the rest, one
cool accent, and saturated colour only on emitters and UI.

## 7. UI

- **Mostly diegetic:**
  - Wall **paper calendar** (ss2): handwritten numbers, red-ink X over days already passed, a circle around today, and blue
    icons on tribute days. It is a physical prop, lit by the scene light.
  - **Wooden sign board** above the anvil (ss2) with stats: item name and "+12" in a large semibold sans (off-white),
    small caps labels ("TRIBUTE VALUE"), coloured stat columns, a segmented progress bar of 10 small squares and an
    emissive multi-colour bar. It is in world space, so it catches light and blooms.
  - **Mechanical flip counter** "00" and a pictogram plaque on the relic machine (ss3). A small tilted plaque reads
    "Tribute due 2,100 / Offered 0" (ss3, bottom-left).
- **HUD is minimal:** one coin icon and a number bottom-left (about 40 px tall at 1080p), plus the centre dot. Nothing else.
- **Typography:** one clean humanist sans in semibold (Segoe/Noto Sans–like), tabular numbers, generous letter spacing on
  small caps. Prices use thousands separators ("92,264 G").

## 8. Why it reads as polished and ours reads as crude

| ForgeTax | Origami today |
|---|---|
| dark room, local warm practical lights, dark shadows | bright walls, sun + bright ambient, 0.6 shadow strength, even lighting |
| HDR, tonemapping, bloom, vignette, AO | nothing (built-in RP, no post; `Packages/manifest.json` has no post-processing package) |
| first person; no player model; faceless stylised NPC | top-down third person; a chibi Quaternius model on screen all the time |
| textured, grainy, worn surfaces | Kenney flat single-colour materials, a fixed 0.15 smoothness for everything (`ArtImportRules`) |
| close-up, cropped framing with negative space | whole-room dollhouse framing |
| UI is part of the world (calendar, signs, counters) | IMGUI panels laid over the screen |
| one consistent colour script: warm, plus one cool accent | mixed saturated colours: blue bed `(0.55,0.66,0.85)`, blue paper, primary-coloured books |
| dense, small, worn props | sparse room, clean new furniture |

---

## 9. Mapping to the Origami workshop: "a paper-folder's attic workshop at night"

Mood: late evening, one lamp on, a quiet craft room. Warm tungsten and candle light on paper, cold moonlight through one
window as the cool accent. Paper is the hero material: lit warm paper looks like ForgeTax's lit planks (`#C19E6F`–`#CB9861`).

### Camera
- **Walking:** first person at an eye height of about 1.55 m, vertical FOV 60–65°, mouse look plus WASD, centre dot.
  This removes the "crude character" problem outright. This changes how the game is presented, not its concept, but it
  changes the controls. The Orchestrator/designer decides; it needs an F-spec update.
- **If third person must stay:** use a low, close over-the-shoulder camera (about 2.5 m behind and 1.7 m high, pitch about
  15°), not the current 47° top-down view. Replace the chibi with a **faceless** figure in the ForgeTax-ghost idiom: a
  hooded robe or a folded-paper mannequin (a body made of paper planes and creases, matte off-white `#E9E2D0`, no face,
  rim-lit). A paper golem is on-theme and hides low animation quality.
- **Seated at the desk:** the eye is about 0.55 m above the desktop, looking down about 40°. The desk edge fills the bottom
  15 % of the frame. The lamp is cropped at the top-left and the calendar or pinned diagrams are visible at the top edge.
  The paper sheet takes about 40 % of the frame width (like the anvil in ss2).

### Lighting (built-in RP, code only)
- Remove the bright sun: either disable it, or use it as **moonlight** through the window at intensity 0.15–0.25,
  colour `#8FA8D8`, soft shadows.
- **Ambient:** trilight much darker, sky `#1A1820`, equator `#1A130D`, ground `#0B0806` (about 10× darker than now).
- **Desk lamp = key light.** A spot light over the table, colour `#FFB36B` (about 2700 K), intensity 2.5–3, range 3 m,
  spot angle 70–80°, **soft shadows on**. Use an emissive shade material (HDR colour >1 so that it blooms).
- **Counter:** a hanging paper lantern (point light `#FFC27A`, range 2.5, intensity 1.5, shadows on) plus a brass
  **service bell** on the counter (the direct analogue of the ForgeTax bell).
- **Bed corner:** a candle or a dim nightstand lamp (`#FF9A4A`, intensity 0.6, range 1.5). Moonlight on the blanket.
- At most 3–4 shadowed lights in view. Built-in forward: pixel light count, so set `QualitySettings.pixelLightCount` to 4.
- Background colour `#07060A` instead of `(0.11,0.12,0.16)`.

### Post (built-in RP)
Implement it as **one code-driven `OnRenderImage` pass with one hand-written shader** in `Resources/` (so `Shader.Find`
is not needed in the build). It does: bloom (4–5 downsample/upsample mips, threshold 1.0), ACES-approximation tonemap,
warm shadow lift, and a vignette of about 0.4. Use `Camera.allowHDR = true`.
Alternative: the `com.unity.postprocessing` (PPv2) package. It also gives AO and grain, but it needs an architect task, and
its `PostProcessResources` asset has to be referenced without the Editor, which is risky code-first.
Linear colour space would help the light falloff a lot. `ProjectSettings/` only holds `ProjectVersion.txt`, so the project
runs on Unity defaults. Check `PlayerSettings.colorSpace` in CI; changing it is an architect/ProjectSettings task.

### Materials
- Kenney flat colours cause the cheap look. Add grain without UV dependence through one **world-space triplanar
  "detail" shader** (a Resources shader): base colour × a low-resolution 128–256 px greyscale noise or wood-grain texture,
  point or bilinear filtered, at 64–128 px/m. Apply it to all furniture by swapping `sharedMaterial` copies. Or use
  ambientCG CC0 textures (reachable) downscaled to 256 px: wood planks, plaster, brick, fabric. This adds about 1–3 MB,
  well within the 30 MB budget.
- **Palette remap of the Kenney colours** (by `MaterialPropertyBlock` `_Color`): wood `(0.83,0.65,0.42)` → dark walnut
  `#3A2414`/`#57351C`; orange "carpet" cushion and bed cover → indigo-dyed cloth `#2B3448` (the cool accent) or faded
  rust `#6B2E1C`; drop the pale blue bed `BedColor`; books → muted leather `#5A2A1E`, `#2F3A2A`, `#6B5530`.
- Smoothness: wood and paper 0.1, brass/metal 0.6 with metallic 0.8. A per-material override, not the global 0.15.
- **Paper sheets** stay the brightest object on screen: washi off-white `#EFE6D2` on the back, a muted coloured face (indigo
  `#2E4A7A`, vermilion `#B5432E`, ochre `#C79A3A`) instead of the saturated `PaperFront (0.2,0.5,0.93)`, with a subtle
  fibre-noise texture.

### Room, prop by prop
| element | target look |
|---|---|
| walls | dark timber frame with plaster panels darkened to `#3A3027` (unlit) / `#7A6248` (in lamplight), torn plaster patches showing lath or brick, wainscot kept, plus wall-hung clutter: pinned crease diagrams, string with drying paper cranes |
| floor | dark worn planks with a texture, a rug kept in an indigo tone |
| table (fold desk) | thick-topped workbench, dark walnut, bevelled edge. Clutter on top: cutting mat (dark green `#2F3D2E`, the cool accent), bone folder, ruler, a jar of brushes, a stack of coloured paper squares, the lamp. In the seated view it takes the bottom of the frame like the ForgeTax anvil |
| book | a thick leather-bound book open on a lectern or the desk corner, with lit pages. The diagram is drawn on the page texture (diegetic), not only in an IMGUI panel |
| counter | a shop hatch or window counter with a brass bell, a wooden price sign above it (the "sign board" equivalent: fold name, grade, price in the semibold sans, a glowing grade bar), and finished folds on small stands under a lantern |
| calendar | a **paper wall calendar with 7 days** next to the desk, visible from the seat: red-ink X over days already passed, a circle on today, an ink stamp on goal days. It replaces the HUD day text |
| bed | a low futon/cot in the darkest corner, with a quilt in indigo and patchwork, lit by moonlight from the window plus a candle. Going to bed dims the lamps (diegetic end of day) |
| window | night: a dark blue sky quad `#1B2540`, emissive moon or stars, cold light spilling onto the floor |
| customers | faceless silhouettes behind a paper (shoji-like) screen or hatch, lit from behind: the "ghost merchant" idiom, cheap and atmospheric |
| HUD | money only (bottom-left, coin icon `#F9CA20`, digits `#F7DD9B`), a centre dot, and short interaction prompts. Everything else lives on world props |

### Priority (most visual gain for the least risk)
1. Lighting overhaul: dark ambient, desk lamp spot with soft shadows, moonlight, lantern. This is code only in
   `WorkshopView`.
2. Camera: first-person (or a low over-the-shoulder view), plus a close seated framing.
3. Post shader: HDR, bloom, ACES, vignette.
4. Palette remap and triplanar grain material.
5. Diegetic calendar, counter sign and bell. Replace or hide the chibi character.
6. Prop density pass (desk clutter, wall clutter, cranes on strings).
