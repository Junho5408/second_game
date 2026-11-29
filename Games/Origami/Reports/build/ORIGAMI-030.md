# Build verification ORIGAMI-030

- Run: https://github.com/Junho5408/second_game/actions/runs/46239601161 (`unity`, event push, attempt 1)
- Branch: `claude/serene-fermat-4bwjlo`. Head commit **6c50b1e** ("orchestrator: notes from ORIGAMI-027 review into 029"), a
  descendant of the 030 merge **7eb7396** (`git merge-base --is-ancestor 7eb7396 6c50b1e` true). It contains all 030 commits.
- The push run for 7eb7396 itself (46239459869) was **cancelled** (superseded) before any job ran.
- Conclusion: **failure**, caused only by one ORIGAMI-026 test (below). Judged for 030 on its own verify items.

| Job / step | Result |
|---|---|
| detect | success |
| unity (Origami): Unity tests (EditMode + PlayMode) | failure (exit code 2: 1 failed test, ORIGAMI-026) |
| unity (Origami): Windows build | skipped (because the test step failed) |
| Origami Unity Test Results | neutral |
| screenshots (Origami) | failure: `Artifact not found for name: Origami-windows-build` (follows from the skipped build) |
| skipped | skipped (normal: licence present) |

## Test counts
- Compile: OK. 0 `error CS` in the job log; both test assemblies ran.
- EditMode: 798 total, 798 passed, 0 failed.
- PlayMode: 305 total, 301 passed, **1 failed**, 3 inconclusive.
  - Failed: `ArtSet.RoomArtTests.Model_Loads_WithRenderers_AndNativeSize(PropsSmall/Spectacles)` ("bottom should rest on y = 0",
    min y -0.0231). Owner: ORIGAMI-026, not 030.
  - Inconclusive: `AudioSet.AudioSetTests.LoopsAreSeamless` ("loadType CompressedInMemory, GetData needs DecompressOnLoad" for
    amb_room and amb_fire); `Workshop.WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` and
    `OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` ("OnGUI was not called in this environment (batch mode without repaint)").
- **AudioSet (ORIGAMI-030): 32 total, 31 passed, 0 failed, 1 inconclusive.**
- Audio import: all 28 `.ogg` imported by AudioImporter (log lines about 2088-2115), no audio warning or error in the log.

## Verdict for ORIGAMI-030
| Item | Result |
|---|---|
| unity-compile | pass |
| unity-editmode | pass (798/798) |
| unity-playmode | pass for 030 (AudioSet 31 pass + 1 inconclusive, no failure; the only PlayMode failure belongs to ORIGAMI-026) |
| unity-build | not a 030 verify item; skipped in this run |

## Artifacts
- Windows build `Origami-windows-build`: **not produced** in this run (build skipped).

## Failure excerpt
```
<test-case ... fullname="Origami.Tests.PlayMode.ArtSet.RoomArtTests.Model_Loads_WithRenderers_AndNativeSize(PropsSmall/Spectacles)" ... result="Failed">
  PropsSmall/Spectacles: bottom should rest on y = 0
  PropsSmall/Spectacles: 1 renderer(s), native size (0.1578, 0.0463, 0.1490), min (-0.0789, -0.0231, -0.1481)
Test run completed. Exiting with code 2 (Failed). One or more tests failed.
```
