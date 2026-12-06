# Review: SPIRITDEPTHS-039 — 계약 동기화 7 (037·038·P10 후속), fix pass 1 re-review

- Reviewer: code-reviewer
- Base commit: cc5f7a3. Fix pass reviewed: 833bc47 → 4ed39a7 (branch worktree-agent-a5de15cc28d6541c0)
- P10 code compared against: branch `worktree-agent-a25095f6858406528` (head f0be5de)
- **Result: APPROVED**

## Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-039` | OK |
| `git diff --stat 833bc47 HEAD` | only `Docs/tech/{ARCHITECTURE,DATA_STRUCTURE,INTERFACE_CONTRACTS}.md` and the task file |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2502/2502). No code changed, run for the procedure |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

## Previous findings (first review, bdd342a): status
- **F-1 (`Probe` reads only the header): fixed.**
  - IC header, IC:2289 (`SaveStatus` paragraph), IC:2318-2320 (`Probe` comment), ARCH:9, ARCH §2.1, ARCH:254 ③, ARCH:265, AD-54 ④ and AD-55 now all say the same thing: `Probe` parses the whole JSON and reads only `saveVersion`, without running `WorldDecoder`. Non-JSON or no version → `Incompatible`. A valid-JSON v1 save that fails decoding → `Resumable`, then `Corrupt` at `ContinueRun`.
  - AD-55's test input is now "a valid-JSON v1 save with a decoder error" and explicitly excludes truncated files.
  - I checked this against `SaveCodec.PeekVersion` on f0be5de (`VersionOf(JsonReader.Parse(json))`, null on `JsonException`), and it matches.
- **F-2 (`winsByStarter`): fixed.** DS:435 and IC:2358 now say "every other Id, 0 included, in Ordinal order". This matches `ProfileCodec.Encode`, which has no `> 0` filter (f0be5de, lines 38-45).
- **F-3 (`AutoRules.Plan`): fixed.** IC:1419 says "private `AutoRules.Plan`". This matches `SessionCommandHandlers.cs:109`, where `ValidateTravel`, `CanTravelStep` and `TravelStep` are internal.
- **F-4 (`FoundVersion`): fixed.** IC:2189 now covers the cases where the host's `DecodeSafely` gives 0, so it agrees with the IC-14a load-path paragraph.
- **F-5 (§8 save timing): fixed.** ARCH:256 records the abandon only when the save decodes, and any other save is deleted without a record. This matches ④ and `GameHost.NewRun`.
- **F-6 (`ConfirmNewRun` comment): fixed.** The IC-18 comment now says the abandon is recorded only when the save decodes and refers to IC-14a.

I grepped Docs/tech for leftover header-only or wins-only wording (머리만, 본문이 깨진, 승리가 있는, internal AutoRules). Nothing contradicts the code. The remaining uses of "머리" refer to the `saveVersion` field and are explained right after.

## New findings
None.

## Note (not blocking, carried over)
- The P10 owner could still update the XML comment on `RunPersistence.Probe` ("only the header is read") to "parses JSON, reads only saveVersion". That is code on the P10 branch and outside this task.
- AD-55 needs `Scripts/UI/Screens/ScreenFlow.cs` in the P15 (SPIRITDEPTHS-017) scope. The Orchestrator should handle this when planning P15.

## Summary
All six findings are fixed at every location listed, the wording matches the P10 code, and no new inconsistencies were introduced. Both acceptance criteria are met: every item is reflected, and names and signatures match the code.
