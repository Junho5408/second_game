# Review ORIGAMI-025 — desk-corner night slice (night lights, post volume, paper material)

- Reviewer: code-reviewer
- Date: 2026-11-29
- Base: 2c8d2c5 → impl 664f8bc (branch claude/serene-fermat-4bwjlo; CI head 7da7f5e contains 664f8bc)
- **Result: CHANGES_REQUESTED**. The code is clean and every automated check passes. The block is the **look of the
  seated folding shot**, which the user will check: it has the outlier props that criterion 9 / review 024 N-2 asked us to
  judge (modern ballpoint pens, yellow sticky block, a saturated red-orange desk), and its mean brightness is above the target band.
  The fix list is short and entirely inside the file scope (F-1 to F-3).

## Verification evidence

| Check | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-025` | `OK` |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735 dotnet) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| `python3 -m pytest studio/tests -q` | 62 passed |
| CI `unity` run **46235638780** (push, head 7da7f5e) | success: `unity (Origami)` + `screenshots (Origami)` |
| EditMode (CI) | 798/798 passed |
| PlayMode (CI) | 197 total: 196 passed, 0 failed, 1 inconclusive (`WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, known batch-mode OnGUI case). All 13 new `WorkshopNightTests` and 3 `PaperMeshLookTests` passed |
| Windows build (CI) | `Build Finished, Result: Success` |
| Player shot tour | status ok, exit 0, D3D11/WARP, Linear, hdr=True, ppLayer=True, `rtFormat=DefaultHDR postVolume=True volumeLayer=0 volumeObjectLayer=0`. 0 "template not found" warnings |

### `check_shots.py --strict` on the player shots (exit 1, only because bed and door are too dark; neither is in this slice)

| shot | mean | vignette | paper | magenta | strict |
|---|---|---|---|---|---|
| **desk** | **0.108** | 0.21 | - | 0.0 % | ok |
| desk_rt | 0.101 | 0.11 | - | 0.0 % | ok |
| desk_nopost | 0.201 | 0.66 | - | 0.0 % | ok |
| **seated** | **0.259** | 0.11 | **0.759** | 0.0 % | ok |
| seated_rt | 0.240 | 0.08 | 0.667 | 0.0 % | ok |
| counter | 0.071 | 0.15 | - | 0.0 % | ok |
| door | 0.051 | 0.16 | - | 0.0 % | mean < 0.06 |
| bed | 0.026 | 0.51 | - | 0.0 % | mean < 0.06 |

Post vs no post: desk vignette 0.21 / 0.66, mean 0.108 / 0.201. Vignette and grading are visible, and the HDR RT now matches the screen
shot (desk 0.101 vs 0.108; the bloom on the flame shows in `_rt` too). This settles review 022 W-1.
Extra measurements (PIL): desk has 52.8 % of pixels with L < 20/255 and 0.14 % with L > 200 (ForgeTax reference: 36–72 % and 0.0–0.4 %),
and mean RGB (0.19, 0.09, 0.04). Seated has 6.3 % with L < 20 and 7.0 % with L > 200 (the paper), mean RGB (0.42, 0.22, 0.13).

Criterion 5 (desk and seated pass, paper ≥ 0.30) is **met**. Bed and door are only lit by the candle, lantern and moon,
because the fireplace and the rest-of-room lights arrive in 026b ("나머지 방은 아직 그대로여도 됨"). These are noted, not blocking (W-4).

## Look assessment (player desk.png, seated.png; door, counter and bed checked for regressions)

**desk.png: good. This is the closest the game has come to the ForgeTax mood.** Most of the frame is warm near-black. The oil-lamp
flame is a small bloomed hot spot, the brick band has readable texture and normal relief, the dark moulding line works, and the desk
top and wall pick up a warm pool of light. The floor and the area under the desk fall into deep black. The dark share and the bright
share are inside the reference range. Problems:
- The upper "plaster" wall reads as **vertical drywall or panel boards**. The `OldPlaster_Albedo` texture has 4 vertical seams per tile,
  so you see a seam every ~0.55 m. The wall is also lit almost evenly from the desk to the far corner (LampGlow range 5 m), which
  flattens the "light falls off within ~2 m" look. The tint (1.00, 0.86, 0.64) is right.
- The legacy Kenney bookshelf on the left is cream and clean, and toy-like next to the CC0 desk. Acceptable for this slice (026b).
- No props float. The lamp, jug and notepads sit on the desk top, and the stool is in scale.

**seated.png: paper good, desk too orange, outliers visible.** The paper is clearly the hero. It is the brightest large surface
(centre 0.76), the crumpled fibre normal reads, the crease guide line is crisp, there is a soft rim and contact shadow, and it is not
blown out (texture visible to the edges). Problems:
- The **desk wood fills ~85 % of the frame in saturated red-orange** (mean R/B ≈ 3.2). It is glossy and bright enough that the frame
  mean is 0.259, above the 0.08–0.20 target (it is still inside the 0.06–0.35 limit). It looks like the "red desk" from review 024 N-2.
  The grain scale is fine; nothing is stretched.
- **Pencils prop**: at the top centre the three **modern ballpoint pens** (black and silver clips) sit in a row with the pencils.
  They are out of period and draw the eye.
- **Notepads prop**: at the top right the **bright yellow sticky-note block** is the most saturated non-emissive thing in the shot.
- **Brass jug renders almost black** (top left, behind the lamp). It is metallic 0.8, the reflection intensity is 0.1 and there is no
  probe, so it reads as a black stapler, not brass. Its long shadow across the desk top is fine.

**Regressions**: door, counter and bed are much darker than before, as intended for the night room. There is no magenta and no
missing models. On the counter, the lantern glow and the teal accent are barely visible.

## Code review (checklist)

1. **Spec / criteria**:
   - Criterion 1: walls and floor use world UV (`MeshFactory.Box(size, metresPerTile)`), the desk, stool, lamp and props are
     placed, and all surfaces are template clones.
   - Criterion 2: ambient #0A0806, a shadowed spot plus a shadowed lamp-glow point (2 shadowed, both local), moon 0.2,
     glow cards, and shadows All/High/12/1 cascade. Covered by tests.
   - Criterion 3: ACES, bloom, vignette, SAO 0.3 ≤ 0.5. Tested.
   - Criterion 4: fibre UV per sheet, front and back colours, crease shade strip fading inwards, contact card. Fold logic is
     unchanged: vertex counts stay the same and the FoldTable tests are green.
   - Criterion 7: `CaptureFormat = DefaultHDR`, linear HDR → sRGB LDR blit, `QuickVolume` and the bloom probe removed.
   - Criterion 8: C-195 → C-196 in ArtKeys and ModelFit; `FromTemplate` takes the caller's alpha; the template-name test is in
     PlayMode via reflection (`Tests/EditMode/Render/` is out of scope; CI passed).
   - Criterion 9: lamp renderers cast no shadows and the spot is at 1.22 (+2 cm); the plaster tint is set. The N-2 judgement is
     below (F-1/F-2).
2. **Conventions**: no `Shader.Find` added. `FromTemplate` loads `Resources` `MatTemplates/<Name>` and caches the templates without
   modifying them. The only `Shader.Find` calls are the existing `Lit`/`Unlit` chains. No new keywords are enabled (only textures,
   `_Glossiness` and colour are set). There are no physics or primitives. Global quality and render settings are written only when
   they differ (019 W-4 pattern). The light limit of 6 pixel lights with 2 shadowed holds.
3. **Boundaries**: the WorkshopView → FoldTable coupling by renderer name (`"Static"`/`"Flap"`, submesh 0/1 swapped once in
   `ApplyPaperLook`) breaks the module boundary, but DECISIONS 2026-11-29 records it as temporary, and the test asserts it. See N-1.
4. **Null and invalid states**: a missing template gives `Lit` plus one warning. Missing textures are skipped. A null table or a
   table without renderers returns false, and the contact shadow hides when there is no sheet. OK.
5. **Performance and memory**: textures, meshes and materials are tracked and destroyed. `PostVolume` destroys its profile and
   settings, which is tested. The contact-shadow update is O(vertices) per `Refresh`. That is fine.
6. **Duplication**: none of note. The light table and post values are single-source constants.
7. **Breakage**: existing tests were adapted to the stool and night lights with equivalent strength (the seat height, the
   no-character-shadow-on-paper check, now against the lamp). No weakening found.
8. **Tests**: 16 new PlayMode tests cover lights, volume, templates, UV box, paper look, HDR capture and prop placement. Good.

## Findings

### F-1 (Medium, look, blocks the user check): modern pens and a yellow sticky block on the desk
- Where: `Scripts/Gameplay/WorkshopView.cs`, `BuildDeskProps()`: `Prop(ArtKeys.Pencils, ...)` and `Prop(ArtKeys.Notepads, ...)`.
- Problem: the `Pencils` mesh includes 3 modern ballpoint pens, and `Notepads` includes a bright yellow sticky block. Both are
  single meshes, so the parts can't be hidden from code. Both are clearly visible in `seated.png` and break the old-workshop mood.
- Impact: the first screenshot the user judges has obvious out-of-period clutter (the N-2 question, answered "yes, it is an outlier").
- Fix: remove both `Prop(...)` calls from `BuildDeskProps` for now (keep the ArtKeys and assets). Adjust
  `DeskProps_StandOnTheDeskTop_ClearOfTheSheet` and `WorkshopArtTests` PropCount if needed (the floor is still ≥ 10?, so check the
  count). The Orchestrator should open a content follow-up (024b) for period replacements (quill and inkwell, plain paper stack) or
  an asset edit that drops the pens and the yellow block.

### F-2 (Medium, look): seated desk is too saturated and orange, seated mean 0.259 > target 0.20
- Where: `WorkshopView.cs` desk model (`"Table"` furniture renderers); `PostVolume.Temperature`.
- Problem: the CC0 desk albedo (graded ×0.85) under the `#FFB36B` lamp plus temperature +10 comes out red-orange and fills the
  seated frame.
- Fix (starting values; re-run the CI shots):
  - (a) Darken and desaturate the desk with a `MaterialPropertyBlock` `_Color` = **(0.80, 0.74, 0.70)** on the renderers under the
    `"Table"` wrapper (no new material, so the template rule is untouched). This is the "×0.8" option from N-2 with a slight
    shift away from red.
  - (b) Set `PostVolume.Temperature` **+10 → +5**.
  - Expected result: seated mean ≈ 0.19–0.22 and seated paper ≥ 0.6 (still the brightest surface); desk mean stays ≈ 0.09–0.10.
  - Keep `PostExposure` at 0.5: the desk shot is already in the middle of its band. If (a)+(b) leave seated > 0.22, lower
    `DeskLampIntensity` 1.6 → 1.4 rather than the exposure.
  - Add or extend a test that asserts the desk tint is applied.

### F-3 (Low, look): the lamp glow lights the whole room evenly
- Where: `Scripts/Systems/NightLights.cs`, `LampGlowRange = 5.0f`, `LampGlowIntensity = 1.8f`.
- Problem: in `door.png` and `desk.png` the plaster is lit almost uniformly from the desk to the far corners, so there is no
  "pool of light". The reference has a ~2 m light radius and the wall beyond goes black.
- Fix: `LampGlowRange` **5.0 → 3.0**, `LampGlowIntensity` **1.8 → 2.0** (keeps the desk/back-wall level, darkens the far walls).
  Check that the desk mean stays ≥ 0.08. If it drops below, use 3.5 m.

## Warnings (not blocking)

- **W-1**: Brass jug renders black (metal 0.8 with no reflections). It belongs to 026b's reflection probe (ARCHITECTURE §7 "반사").
  Until then you could leave it, or move it 0.1 m into the spot cone so it catches a highlight.
- **W-2**: The `OldPlaster_Albedo` vertical seams make the upper wall look like drywall or boards. This is an asset matter
  (content-designer, 024b): replace the texture or regrade it to remove the seams. It is not in this task's scope.
- **W-3**: Values differ from the docs, and the docs need updating (Orchestrator or architect):
  - Desk lamp 1.6 (CONTENT §6.4 says 2.8), with the reason given in the code: gamma light intensity in Linear.
  - The extra shadowed `LampGlow` point (recorded in DECISIONS 2026-11-29).
  - Candle at (−2.2, 0.95, 2.6) instead of (−3.85, 0.95, 2.7): it follows the current nightstand.
  - `PostExposure` +0.5 instead of +0.3, and bloom 1.5/threshold 1.5 instead of 2/1 (ARCHITECTURE §7 line 156).
  - Record these in DECISIONS and ARCHITECTURE §7 so 026b starts from the real numbers.
- **W-4**: Bed (0.026) and door (0.051) fail the strict mean. They are expected to pass after 026b adds the fireplace. Their strict
  check belongs to 026b's criteria.

## Notes
- **N-1**: The renderer-name coupling in `ApplyPaperLook` (temporary, per DECISIONS) has a teardown order issue. The paper materials
  are owned by WorkshopView, so if WorkshopView is destroyed before the FoldTable, the sheet keeps destroyed materials for that last
  frame. This is harmless now, and the follow-up that moves the paper material into FoldTable (DECISIONS) removes it.
- **N-2**: The test name `Lights_SixRealtime_OneShadowedLocalLamp_...` says "One" but the scene has 2 shadowed lights. It is
  cosmetic; rename it when the file is next touched.

## Local artifacts (CI run 46235638780)
- `/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/ci9/shots/player/desk.png`
- `/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/ci9/shots/player/seated.png`
- `/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/ci9/shots/contact_sheet.png`

## Re-review (fix pass 1)

- Fix commit 3702d18 (CI head 08cc353). Scope `check_scope.py Origami ORIGAMI-025` → `OK`.
- **Result: APPROVED_WITH_WARNINGS** → QA.

### CI evidence: `unity` run **46236803971** (push, head 08cc353)
- All jobs succeeded: `unity (Origami)` and `screenshots (Origami)`.
- EditMode: 798/798 passed.
- PlayMode: 197 total, 196 passed, 0 failed, 1 inconclusive (the known `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`).
- Windows build: `Build Finished, Result: Success`.
- Shot tour: `rtFormat=DefaultHDR postVolume=True volumeLayer=0`.

### `check_shots.py --strict` (player): before → after

| shot | mean | vignette | paper | magenta | strict |
|---|---|---|---|---|---|
| **desk** | 0.108 → **0.084** | 0.21 → 0.25 | - | 0 % | ok |
| desk_rt | 0.101 → 0.077 | 0.11 | - | 0 % | ok |
| desk_nopost | 0.201 → 0.169 | 0.66 → 0.72 | - | 0 % | ok |
| **seated** | 0.259 → **0.201** | 0.11 → 0.08 | 0.759 → **0.725** | 0 % | ok |
| seated_rt | 0.240 → 0.172 | 0.05 | 0.667 → 0.621 | 0 % | ok |
| counter | 0.071 → 0.059 | 0.17 | - | 0 % | mean below 0.06 (out of slice) |
| door | 0.051 → 0.041 | 0.20 | - | 0 % | mean below 0.06 (out of slice) |
| bed | 0.026 → 0.023 | 0.54 | - | 0 % | mean below 0.06 (out of slice) |

PIL measurements:
- desk: 60.6 % of pixels have L < 20, 0.14 % have L > 200, mean RGB (0.15, 0.07, 0.03). This is inside the ForgeTax range (36–72 % / 0.0–0.4 %).
- seated: mean RGB (0.32, 0.17, 0.11), against (0.42, 0.22, 0.13) before.

### Fix check
- **F-1 resolved.** The Pencils and Notepads props are no longer placed; the keys and assets stay. In seated.png the pens and the
  yellow block are gone. A test asserts that both are absent.
- **F-2 resolved.** The desk gets a MaterialPropertyBlock `_Color` of (0.80, 0.74, 0.70) on every renderer, and a test checks the
  applied tint. Temperature is +5 and `DeskLampIntensity` is 1.4.
  - The seated mean is **0.201**, inside the 0.19–0.22 target, and the paper is **0.725** (at least 0.6).
  - The desk now reads as dark red-brown wood rather than saturated orange.
- **F-3 resolved.** The lamp glow is 2.0 with a 3.5 m range (3.0 m was not used because the estimate put the desk mean under 0.08,
  which the original fix allowed). The desk mean is **0.084**, at least 0.08.
  - The right-hand plaster and the far walls fall off into darkness more clearly. The light is now a pool around the lamp.
- **W-3 addressed.** `Scripts/Systems/README.md` now has a table of the final light and post values, the doc deviations and the
  reasons. The Orchestrator or architect still needs to carry it into CONTENT §6.4 and ARCHITECTURE §7.
- **N-2 addressed.** The test name was fixed.

### Look
- **desk.png** is still the best frame and is now closer to the reference:
  - Most of the frame is warm black.
  - Light falls off from the lamp across the brick and the plaster.
  - The flame bloom is a small hot spot.
  - There are no out-of-period props.
- **seated.png** reads well:
  - The paper is clearly the hero, with fibre visible and not blown out, under a slightly peach lamp tint.
  - The desk is a darker, less saturated wood with a deep vignette edge.
  - There is no clutter.

### Remaining warnings (not blocking)
- **W-5**: The desk top is now bare apart from the lamp and the jug. Period replacements (quill and inkwell, a paper stack, and the
  §6.7 info items) are for 024b and 027.
- **W-6**: The counter shot dropped to 0.059, just under the 0.06 limit, because the glow range is shorter. It is out of this slice,
  like bed and door, and belongs to 026b's strict check (with the fireplace and lantern balance).
- **W-7**: desk_rt is 0.077, a little under the 0.08 target. The screen shot is the gate (DECISIONS: the player screen shot is the
  standard).
  - If the user finds the desk too dark: next values are `LampGlowIntensity` **2.2**, range **4.0**. That should give a desk mean of
    about 0.10 and lift the counter to about 0.065.
  - If the user finds the seated view too bright: `DeskLampIntensity` **1.2**. That should give a seated mean of about 0.18 and paper
    of about 0.65.
- W-1 (black brass jug, waiting for 026b's reflection probe), W-2 (seams in the plaster texture, 024b) and W-4 (bed/door,
  026b) remain open.
- Cosmetic: the indentation of one doc-comment line in `NightLights.cs` (the LampGlow summary) is off.

### Local artifacts (run 46236803971)
- `/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/ci10/shots/player/desk.png`
- `/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/ci10/shots/player/seated.png`
- `/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/ci10/shots/contact_sheet.png`
