# Review: SPIRITDEPTHS-039 — 계약 동기화 7 (037·038·P10 후속)

- Reviewer: code-reviewer
- Base commit: cc5f7a3 → head 872ad35 (branch worktree-agent-a5de15cc28d6541c0)
- P10 code compared against: branch `worktree-agent-a25095f6858406528` (head f0be5de)
- **Result: CHANGES_REQUESTED**

## Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-039` | OK |
| `git diff cc5f7a3 --stat` | only `Docs/tech/{ARCHITECTURE,CODING_CONVENTION,DATA_STRUCTURE,INTERFACE_CONTRACTS}.md` + task file |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2502/2502) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

## What is good
- Every listed item is present in the docs: IC-09b `ForTravel(World, Pos)` replaces the old overload and blocks springs; IC-10g `ValidateEquip` check order; IC-13 `Spring` marked as existing; IC-10h public/internal surface, install order, phase change, summon and defeat order; IC-14a load path; IC-14b signatures, decoder invariant list, ProfileCodec and RecordKeeper rules; DS-20 `floor` null rule (W-4); AD-53..AD-56; §14.4 rows for 012/037/038.
- I spot-checked these against the code and they match: `MovePolicy.ForTravel(World w, Pos destination)` (main); `BossInstall` order, `BossRules.Find`/`ScriptOf` internal, `BossSteps.Defeat` order (summons with FocusChanged(null) → reward → stairs → exp → EndInVictory); `GameHost.NewRun` records an abandon only when the save decodes; `ContinueRun` wraps `FromWorld`/`Start`; `DecodeSafely`.
- AD-55 is clearly marked as not implemented yet, owned by P15, and notes the scope needed for `ScreenFlow.cs`.

## Findings

I re-checked all six pre-review findings against the code and accept all of them. accuracy-1 and completeness-2 are the same issue, so they are merged into F-2.

### F-1 (medium, must fix) — `Probe` is described as reading only the header, but it parses the whole JSON
- **Location:** INTERFACE_CONTRACTS.md:11 (header), :2289 (`SaveStatus`는 머리만 본 값), :2318-2319 (`RunPersistence.Probe` comment); ARCHITECTURE.md:9 (header), :67 (§2.1 Save row), :254 item ③, :265 (screen flow "머리만 본 값"), :416 (AD-54 ④ and its rationale), :417 (AD-55 test sentence).
- **Problem:** On the P10 branch, `RunPersistence.Probe` calls `SaveCodec.PeekVersion`, which runs `VersionOf(JsonReader.Parse(json))` on the whole text and returns null on `JsonException`. So:
  - a v1 file whose text is not valid JSON (for example truncated) gives `Incompatible`, not `Resumable`;
  - only a v1 save that is valid JSON but fails `WorldDecoder` (shape, ID or invariant error) gives `Resumable` and then `Corrupt` at `ContinueRun`.
  The docs say "머리만 읽는다 — 본문이 깨진 v1은 Resumable". That is wrong for the first case. (The code's XML comment, "only the header is read here", is just as loose.)
- **Impact:** AD-55 tells P15 (SPIRITDEPTHS-017) to test with "본문이 깨진 v1 저장". If the test author truncates the file, `Probe` gives `Incompatible`, the Continue / continue-failed path never happens, and the test either fails for the wrong reason or the author has to guess which kind of broken file is meant. Checklist item 9 counts a gap that forces guessing as a required change. AD-54 ④'s rationale ("본문 전체를 디코드하면 타이틀이 느려지고") also suggests the body is not touched at startup, but it is parsed (just not decoded).
- **Fix:** In every location above, say: "`Probe`는 JSON 전체를 해석하고 `saveVersion`만 본다(`WorldDecoder`는 돌리지 않음). JSON이 아니거나 버전이 없으면 `Incompatible`, 디코드에 실패하는 올바른 JSON v1 저장은 `Resumable` → `ContinueRun`에서 `Corrupt`." In the AD-55 test sentence, specify the input as "올바른 JSON인 v1 저장에 디코더 오류(예: 모르는 아이템 Id, 벽 위의 생물)", not a truncated file. In AD-54 ④, write "본문은 해석하지만 디코드하지 않는다".

### F-2 (low, must fix with F-1) — the `winsByStarter` encoding rule contradicts the decoding rule and the code
- **Location:** INTERFACE_CONTRACTS.md:2357 (IC-14b "ProfileCodec 규칙", encoding bullet); DATA_STRUCTURE.md:435 (DS-21).
- **Problem:** The docs say that after the three starters, only other Ids "승리가 있는" (with wins) are written. `ProfileCodec.Encode` writes every non-starter key in `Profile.WinsByStarter` with no `> 0` filter. `Decode` keeps non-starter Ids with 0 (`if (n > 0 || !IsListedStarter(starter)) p.SetWins(...)`), and the decoding bullet on IC-14b line 2358 says so too. So `["x",0]` is written back on a round trip, which contradicts the encoding sentence.
- **Impact:** A test written from the doc (expect 0-win non-starters to be dropped) would fail against correct code.
- **Fix:** Replace "승리가 있는 그 밖의 Id" with "`Profile.WinsByStarter`의 그 밖의 Id 전부(0 포함 — 디코드가 남긴 0도 다시 씀)를 Ordinal 순" in both places.

### F-3 (low, must fix with F-1) — `AutoRules.Plan` is called internal
- **Location:** INTERFACE_CONTRACTS.md:1419 (ForTravel paragraph).
- **Problem:** In `Core/Session/SessionCommandHandlers.cs:109` the method is `private static StepDecision Plan(...)`. Only `ValidateTravel`, `CanTravelStep` and `TravelStep` are internal.
- **Impact:** A test author might try to call `AutoRules.Plan` through InternalsVisibleTo, and it would not compile. Fixing this also meets the acceptance criterion "names match the code".
- **Fix:** Write "private `AutoRules.Plan`" and keep the wording for the three internal methods.

### F-4 (low, must fix with F-1) — the `LoadResult.FoundVersion` comment is stale
- **Location:** INTERFACE_CONTRACTS.md:2189.
- **Problem:** The comment "머리에서 읽은 saveVersion, 못 읽으면 0" ignores two cases where `GameHost.DecodeSafely` returns `Failure(Corrupt, 0, …)` even for a readable v1 header: when the codec throws, and when it returns null. The new load-path paragraph (:2288) describes this correctly, so the two passages contradict each other.
- **Impact:** A host test that asserts `FoundVersion == 1` after a codec exception would be wrong.
- **Fix:** Add "(호스트 `DecodeSafely`가 코덱 예외·null 결과를 바꾼 실패도 0 — IC-14a 불러오기 경로)".

### F-5 (low, must fix with F-1) — the §8 save-timing sentence contradicts ④
- **Location:** ARCHITECTURE.md:256.
- **Problem:** The sentence "저장이 있는데 새 런 → "포기" 기록 후 삭제" contradicts item ④ two lines above, AD-54 ③, IC-14a `NewRun`, and the code: `GameHost.NewRun` records an abandon only when `SaveStatus == Resumable && DecodeSafely(...).Ok`.
- **Fix:** Change it to "이어할 수 있는 저장(디코드 성공)이 있는데 새 런 → "포기" 기록 후 삭제, 그 밖의 저장은 기록 없이 삭제(④)".

### F-6 (note, optional) — the `ConfirmNewRun` comment
- **Location:** INTERFACE_CONTRACTS.md, IC-18 `ScreenFlow.ConfirmNewRun` comment "(옛 런 포기 기록·저장 삭제, R-028)".
- **Problem:** Until AD-55 is implemented, this modal path also runs for a save that does not decode, and then no abandon is recorded.
- **Fix (optional):** Add "(디코드 성공 시 — IC-14a)" so the comment matches IC-14a.

## Summary
The sync is thorough and almost entirely accurate. One behavioral statement (`Probe` "header only"), repeated in about nine places, is wrong for non-JSON input and makes the AD-55 test recipe ambiguous for P15. Together with four small inaccuracies, this is a CHANGES_REQUESTED for a docs task whose purpose is matching the code. All fixes are wording changes in Docs/tech only.

## Contract update needed
None beyond the fixes above. Optional code follow-up for the P10 owner: change the `RunPersistence.Probe` XML comment ("only the header is read") to "parses JSON, reads only saveVersion".
