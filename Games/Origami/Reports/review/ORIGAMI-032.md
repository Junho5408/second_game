# Review: ORIGAMI-032 (delete legacy Kenney/Crafter art and old surfaces)

**Verdict: APPROVED_WITH_WARNINGS**

Base `d777dd6`, commits `78cf801`, `fc88df6`. Reviewer: code-reviewer.

## Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-032` | OK |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735) |
| Sum of `git cat-file -s` over the 21 deleted non-meta files at base | 21 files, 2,145,755 B (matches the docs) |
| `du -cb` of Art files excluding `.meta`/`.md`/`Tools~` | 5,929,890 B (matches the docs) |

## Deletion safety (independent grep of `Games/Origami/Unity`)
- Deleted: `Art/Workshop/` (18 FBX + folder metas), `Art/Characters/` (Crafter.fbx + folder metas), `Surfaces/WoodFloor.jpg`, `Surfaces/PlasterWall.jpg` (+ metas). Each asset was deleted together with its `.meta`. No orphan metas.
- `ArtKeys.cs`: every `Models`/`Textures` constant points to `Props/`, `PropsSmall/`, `Surfaces/<20 remaining files>`, `Paper/`. Each of the 20 remaining `Surfaces` JPGs has a key, and no key starts with a `RemovedSetPrefixes` entry.
- `Resources.Load` call sites (`ModelFit`, `Materials`, ArtSet/AssetPipeline/AudioSet tests): every key comes from `ArtKeys`, a test list of night-set keys, `_PipelineSample`, `Audio/`, or `MatTemplates/`. I found no string concatenation that builds a `Workshop/`, `Characters/`, `WoodFloor` or `PlasterWall` key. `Resources.LoadAll` is only used on `_PipelineSample`.
- `AssetDatabase` usages: `LoadAllAssetsAtPath` on `_PipelineSample`/night-set paths only. `WorkshopRoomTests:419` only asserts that loaded asset paths do NOT contain the legacy folders (still valid).
- Remaining mentions are pure strings or negative checks and need no asset: `ArtImportRulesTests:61,75,87,88` (path classification), `WorkshopAssetsTests:61` (prefix list), `ArtKeys.RemovedSetPrefixes`. Matches like `"Table"`, `"Bed"` and `"Workshop"` in WorkshopView and the tests are GameObject names or Core ids, not Resources keys.
- `Art/Tools~/*.py`: no reference to the deleted files.
- Docs: `ASSETS.md`, `CREDITS.md` and `README.md` were updated consistently. CREDITS sources K, Q, A1 and A2 are marked "no longer used", and their file rows were removed. K is still needed as the source of `_PipelineSample/Chair.fbx`, and that row is still there.

## Acceptance criteria
1. Explicit deletion permission: given by the task itself, and the deletions stay within `Art/` (scope OK). Met.
2. No remaining key references a deleted file: met for ArtKeys and the grep. The Unity CI PlayMode part is pending (QA/CI).
3. CREDITS/ASSETS cleaned, check_meta OK, size reported (`art_size_before` 8.7M, `art_size_after` 6.4M, byte figures in the docs). Met, see W-1.
4. Screenshot equals 031 (mean brightness ±0.01): cannot be checked here. Pending Unity CI/QA. Because no runtime key changed, I expect no visual difference.

## Findings

### W-1 (minor, doc accuracy): whole-folder size figure does not match
- Location: `Games/Origami/Unity/Assets/Game/Art/CREDITS.md`, ORIGAMI-032 bullet: "6,071,340 B for the whole `Art/` folder".
- Problem: `git ls-files Games/Origami/Unity/Assets/Game/Art | xargs du -cb` (and `du -sb Art`) at HEAD gives **6,056,684 B**. The 14,656 B difference is about the size of the ASSETS.md text that was removed, so the figure was probably measured before the docs were edited.
- Impact: cosmetic. The main figures (5,929,890 B remaining, 2,145,755 B removed) are correct.
- Fix: correct the figure to 6,056,684 B in a later art-doc touch. This does not block.

### I-1 (info, outside scope): dead legacy entries in editor code and tech docs
- `Unity/Assets/Game/Editor/ArtImportRules.cs:110` `LegacySets = { "_PipelineSample", "Workshop", "Characters" }`: the `Workshop` and `Characters` entries now match no files. This is harmless, and the tests `ArtImportRulesTests:87-88` still exercise them as path strings. `Docs/tech/ARCHITECTURE.md:390` still mentions `Characters/Crafter` as history. Editor and tech docs are architect-owned, so this task correctly left them alone. An optional cleanup can be done in an architect task.

## Side effects
None found. The commits changed no code, tests, ProjectSettings or Packages.
