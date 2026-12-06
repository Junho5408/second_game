# Review: SPIRITDEPTHS-030 — tests for the new ACs from design pass 029

- Reviewer: code-reviewer
- Base commit: a20085ed32339b8d011af88a6c5a0b16c3b0fea2
- Commits reviewed: 1b59024 (tests + QA report), 50a5a31 (status)
- Result: **APPROVED_WITH_WARNINGS**

## Verification
- `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-030` → OK
- `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` → OK
- `bash studio/scripts/verify_core.sh SpiritDepths` → PASS (2031/2031)
- `git diff a20085e -- Games/SpiritDepths/Unity/Assets/Game/Core` → empty (no production code changed)

## Checklist
1. Spec / AC: each listed AC (F-001 AC-12 a/b, F-002 AC-09, F-010 AC-19 a/b plus the no-burn control, AC-20 a/b/c,
   AC-21, F-012 AC-08, F-023 AC-11, F-023 AC-12 condition 1) has a test that uses the setup, numbers and event order
   given in FEATURE_SPECS. An independent check with mutations confirmed that 10 targeted production mutations
   (investigate count reset, wander check timing, goal update, respawn reachability, status-only score scaling,
   move cost order, dazed-turn AI, party tie order, Arrived-before-condition-1, AutoStopped on run end) each make
   the matching test fail.
2. Conventions: tests sit in `Tests/EditMode/Core/Qa/`. They use only NUnit allowlist APIs (CODING_CONVENTION §2)
   and have no UnityEngine dependency. The `.meta` is present.
3. Boundaries: only the test file, its meta, the QA report and the task file changed.
4–6. Not applicable to production code. The test helpers are local and not duplicated elsewhere.
7. No production change, so no regression risk. The full suite passes.
8. Test sufficiency: sufficient for the scoped ACs. Two adjusted tests were checked:
   - AC-19 checks the state after each tick. Per R-017 a tick switches the wild to hunting at once, so this is the
     correct observation point and not a weaker property.
   - AC-21 uses `BuildWithoutStart` and calls `ActionScoring.ScoreX100` directly. This is the literal check of a
     score-value AC.
   One warning is listed below.

## Findings

### W-1 (warning): "no pickup" assertions in F-023 AC-12 cannot fail yet, and the QA report does not say so
- Location: `Unity/Assets/Game/Tests/EditMode/Core/Qa/Qa029AcceptanceTests.cs`,
  `F023_AC12_Condition1OnTheArrivalStep_StopsAsNewWildSeen_NoPickup_Time4` (lines 415–420). Also
  `Reports/qa/SPIRITDEPTHS-030.md`, row "F-023 AC-12 (condition-1 part)".
- Problem: `GameSession.AutoPickUp()` (Core/Session/GameSession.cs:288) returns without doing anything when no
  `PickUp` command handler is installed. That handler arrives in P08. So the asserts "dew still on the floor" and
  "bag empty" pass whatever the stop reason is. The independent checker changed line 278 to pick up on every Travel
  stop, and the test still passed. The stop-reason asserts (lines 409–413) do work: they fail when Arrived is
  checked before condition 1.
- Impact: the QA report lists these asserts as PASS evidence, but they are vacuous today. If no later test covers
  them, a regression in the "condition 1 beats Arrived → no auto-pickup" rule could go unnoticed once P08 installs
  the handler. The task scope is only the condition-1 part of AC-12, and SPIRITDEPTHS-011 (P09) already owns the
  pickup part (commit 96ce4c9), so this is a warning and not a blocker.
- Recommended correction:
  (a) P09 (SPIRITDEPTHS-011) must include this same scenario, with the PickUp handler installed, among its
      F-023 AC-12 pickup tests. The dew must stay on the floor after a condition-1 stop on the arrival step.
  (b) When the QA report is next touched, add a note that the no-pickup asserts in the AC-12 test are vacuous
      until the P08 PickUp handler exists. Alternatively, the P09 tests can replace those asserts.

## Status
APPROVED_WITH_WARNINGS → COMPLETED (verification items: core-tests, review; no qa or unity-* item).
