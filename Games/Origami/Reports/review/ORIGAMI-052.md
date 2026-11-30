# Review ORIGAMI-052 (round 1) — v3 T11 Runtime: story props, receipts, result/settlement screens, lamp oil + §15.6 shim deletion

**Result: BLOCKED** (scope only — the code itself is approvable; see "Resolution")

Base `881051d`, commits `6e7f2e0` (implementation), `6de6a12` (task → REVIEW). Worktree branch `worktree-wf_8aeee9df-5eb-1`.

## Verification run by the reviewer

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-052` | **2 files out of scope**: `Tests/EditMode/Core/Game/V3ShimTests.cs`, `V3ShimTests.cs.meta` (deleted) |
| `bash studio/scripts/verify_core.sh Origami` | PASS — 1165/1165, 0 × CS0618 in the log |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `grep -rn Obsolete G/Core` | 0 hits (AC met); `GameSurfaceTests.Core_HasNoObsoleteShimLeft` pins it by reflection |
| grep for `BookLayout`, `PopularModelId`, `TotalDays`, `BuyPage`, `PagePrice`, `OpenBook()` in `Unity/Assets` | only the "type is gone" assertion and comments — no consumer left |
| Scratch compile against the CI-build Unity DLLs (`ci12` Managed/): Core + `Scripts/**` as `Origami.Runtime`, then `Tests/PlayMode/**` (excl. Render) against it | both **Build succeeded, 0 errors** |

Note: git's rename detection shows `BookLayout.cs.meta → StoryPropsView.cs.meta` and `V3ShimTests.cs.meta → WorkshopStoryScreensTests.cs.meta`; the GUIDs are new (`2eb85af4…`, `fa900bc6…` vs old `9c6c9fd3…`) — no GUID reuse, only similar file bodies.

## Spec compliance

- **Story texts (R-024)**: Runtime takes every sentence from Core `StoryCatalog` (no copy in Runtime). Catalogue S1–S11 compared to GAME_RULES R-024 table: identical.
- **Overlay order A3-16**: driven by Core `ScreenFlow` (unchanged); tests confirm settlement → S3 receipt card → walking (paid) and settlement → Result (failed).
- **Result Enter A3-17**: buttons = `GameTexts.ResultButtons`, first = Enter; test presses「이 장 다시 하기 (1장)」→ day 1, RetryCount 1, start pose (−1.6, yaw 90°) (F-012 AC-09). Ending name is now the panel title, body = rest of `ResultLines`.
- **F-011 AC-09**: quota line ("빚 30원 냄 → 남은 돈 12원" / "빚 30원 — 모자람 10원") drawn gold-bold, also after wrapping (`WrappedText.LineSources`). Tested paid and failed.
- **F-003 AC-09 door**: at 1.05 m from the door point candidate = Door, "E: 편지 보기" shown, E → Letters overlay, snapshot reference unchanged (no rule state change); list = S1, S3 (F-015 AC-06).
- **Day 13**: table range prompt "E: 마지막 밤" (not "E: 앉기"), bed no candidate/no prompt, `BossEveHint` while walking; counter shows S8 receipt + "기름 사기 (100)" → `BuyLampOil`, one coin, button removed, second purchase AlreadyOwned → no coin (F-016 AC-08, F-014 AC-04).
- **C-395 story props**: letter (S1 in StoryLog), receipt (morning after a paid quota, amount digits + coin), paper scale (S6 → day 8 to end, not day 7, with display), oil bottle + "100" card (day 13, card until bought). Positions/sizes/colours match CONTENT §6.10. No Korean text in the room.
- **F-014 AC-04 / C-397 T11 sounds**: coin per `TotalOilCost` growth, one immediate coin for a paid quota in addition to scheduled sale coins, `paper_unfold` on Story card opening / letter selection. Tested (night-3: 1 coin + 1 unfold; letters list opening silent, each pick 1 unfold).
- Shims: all §15.6 rows deleted (`BookLayout` file, `BookPages.Get(int,…)`, `CoverInfo/ContentsEntry.PagePrice·Owned·Buyable`, `OpenBook()`, `BuyPage`, `PopularModelId`, `TotalDays`, `Pricing.SalePrice(string,Grade,int)`); surface tests changed from "is shim" to "is gone".

Architecture: Core still engine-free; Runtime World reads only the snapshot; GUI issues only `ScreenFlow` commands. No new packages, no ProjectSettings.

## Findings

### B-1 (blocking — scope) `Tests/EditMode/Core/Game/V3ShimTests.cs` (+ `.meta`) deleted outside `file_scope`
- Problem: the file is not in the task's `file_scope`; `check_scope.py` reports it. Reviewer procedure: any out-of-scope file → BLOCKED.
- Impact: process only. Technically the deletion is required: the file only tested the §15.6 shims this task must delete (it would no longer compile/pass), so the change is correct and the developer recorded it in the task notes.
- Correction: **no developer code change needed.** The Orchestrator extends ORIGAMI-052's `file_scope` with `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Game/V3ShimTests.cs` (and, recommended, `ShimAssert.cs` — see W-4) and re-dispatches review; with `check_scope` OK this change is APPROVED_WITH_WARNINGS on the findings below.

### W-1 `Scripts/Audio/SoundBoard.cs` ~L153/L202 — new-run S1 letter opens silently
- Problem: a new run (sheet change Reset → `Rebaseline`/`TakeBase`) records the S1 card as baseline, so the S1 letter at boot and after「처음부터」plays no `paper_unfold`. F-014 description / CONTENT §6.9 list "이야기 덮개(편지·영수증·「마지막 쪽」)가 열릴 때 1번"; the S1 letter is a 편지 overlay. Documented in the class remarks as intentional, and AC-04 only tests S3, so not an AC failure.
- Impact: small audio-feel deviation; ambiguous spec.
- Correction: either record the decision in DECISIONS (new run silent, like all new-run state) or, in `TakeBase` after a Reset, play `paper_unfold` once when `Overlay == Story`.

### W-2 `Scripts/UI/OrigamiGui.cs` `QuotaLinePrefix = "빚 "` — emphasis keyed on Core text
- Problem: the quota line is found by `StartsWith("빚 ")` on `GameTexts.SettlementLines` output (guarded by `Quota.Status != None`).
- Impact: a wording change in Core C-370 silently drops the gold emphasis (the PlayMode test would catch it, though).
- Correction (later, contract change): have Core expose the quota line (e.g. `GameTexts.QuotaLine(SettlementResult)`) and compare equality instead of a prefix.

### W-3 New Runtime-only Korean texts not in CONTENT
- `WorkshopTexts.LetterTitle "편지"`, `GuestTitle "밤손님"`, `ReceiptTitle "영수증 · Q원"`, `BuyLampOil "기름 사기 (100)"` (CONTENT §6.8/§6.10 write "기름 사기(100)", C-394 writes "등불 기름 100" button).
- Impact: small budget/consistency drift vs the R-024 600-character budget and two inconsistent spec spellings.
- Correction: game-designer/architect add these labels to CONTENT §6.8 / C-394 (one spelling), or the developer aligns to the spec spelling when the spec is settled.

### W-4 Leftovers outside scope (follow-up task)
- `Tests/EditMode/Core/Game/ShimAssert.cs` is now unused dead code; `Core/Book/BookPage.cs` L34 doc comment still mentions the deleted `Get(int, …)` shim; `INTERFACE_CONTRACTS.md` C-120 (`BookLayout`), C-350/C-351/C-371 and the `[shim T5→T11]` rows still describe deleted members.
- Impact: misleading docs for T12/T14.
- Correction: Orchestrator adds ShimAssert.cs to this task's scope for deletion (or a small follow-up), and an architect doc task marks the shims as deleted in INTERFACE_CONTRACTS.

### Notes (no action)
- `OrigamiGui.EmphasizedLines` allocates a list per call — test hook only, fine.
- `StoryPropsView` receipt texture replaced only when the amount changes, old one destroyed; `Show` early-outs on unchanged values (tested `Show_SameValues_AppliesNothing`). No per-frame allocation.
- Tests: 6 Workshop + 6 World + 3 Audio PlayMode tests, assertions are concrete (texts, counts, positions, snapshot identity). Unity execution itself is CI-only (unity-compile/editmode/playmode pending).

## Resolution
BLOCKED for B-1 only. After the Orchestrator extends `file_scope` (V3ShimTests.cs, optionally ShimAssert.cs) the reviewer expects APPROVED_WITH_WARNINGS (W-1..W-4) without further code changes.
