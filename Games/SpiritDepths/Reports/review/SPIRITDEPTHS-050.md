# Review — SPIRITDEPTHS-050 (계약 동기화 10: 045 봇 표면·049 봉인 탐색·lightDim 150)

- Reviewer: code-reviewer
- Branch: worktree-agent-aa68bc14f40fe1736. Base commit: cc51470. Reviewed commits: aa4004b and 706afb6 (task file).
- Implementation compared against (read-only): worktree-agent-a6a6301254508b85f (c315633) — `Core/Bot/ReferenceBot.cs`, `BotRunner.cs`, `BotRunResult.cs`, `BalanceReport.cs`, and the test locations named in IC-16.
- Specs: CONTENT_SPECS §13.2 (rule 1, 4b, 9 봉인 탐색, 보스 층, 수치 한계), §13.3, FEATURE_SPECS F-025 AC-05..AC-08. Source lists: review 045 "계약 갱신 필요" 1–7 and review 049 "계약 갱신 필요" 1–4 plus the round-2 additions.

## Result: **CHANGES_REQUESTED**

The sync is mostly accurate. Every item in review 045 (1–7) and review 049 (1–4 plus the additions) is addressed: `LightDim`, the Aggregate exception text, the label format, the dim rule, sealed search steps ①–⑥, determinism (Now + ArrivalTime, three `DistanceField` buffers), the boss floor, rejected Move → Search → Wait, and the AC-06..08 test locations. `lightDim 100` no longer appears in Docs/tech. I checked these against the code. The dispatch rubric says a contract that states behaviour different from code or spec has to be fixed, and five small text defects remain. Four are in text that 050 wrote or rewrote, and 050 declares "CONTENT §13.2가 기준" for it. Each fix is one line.

## Verification run by the reviewer
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-050` | OK (ARCHITECTURE.md, DATA_STRUCTURE.md, INTERFACE_CONTRACTS.md, own task file) |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 3227/3227 (docs-only task, no code change) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `grep` for lightDim 100 in Docs/tech | only the sync-10 note that says it is absent. IC-05:591 says `balance.lightDim` (150), DS-14:295 says 150 |
| `git diff cc51470 -- Core Scripts` in the 045 worktree (public/internal lines) | new members: `public int LightDim`, `internal static CoverSpots`. `HudTexts.DefaultLightDim` 100→150 (HudTexts is "구현 재량, 계약 아님" in IC-18:3265) |

## Required fixes

### R-1 (low; pre-review code-2 + spec-8, merged) — the IC-16 internal list leaves out `CoverSpots`
- Location: INTERFACE_CONTRACTS.md IC-16 ReferenceBot block, the comment `// internal static BotScoreX100(...), KnotRank(...)`.
- Problem: ReferenceBot.cs:435 adds `internal static List<Pos> CoverSpots(IReadOnlyList<Pos> area, IReadOnlyList<Pos> toCover, int radius)`, which is the greedy cover of 봉인 탐색 ③. The contract enumerates the internals that tests can reach through InternalsVisibleTo, but this one is missing. The sync note "공개 시그니처 변경은 LightDim 하나" is correct for the public surface, but it says nothing about the new internal one.
- Impact: QA is still owed review 045 W-1/W-2, and this member is the natural test hook. A list that names some internals and not others is misleading.
- Fix: add `CoverSpots(IReadOnlyList<Pos> area, IReadOnlyList<Pos> toCover, int radius)` to the comment, described as: 봉인 탐색 ③ greedy cover, `area` scanned in (y, x) order, the most uncovered cells within Chebyshev `radius` wins and the first cell wins ties, the result is sorted (y, x), and empty `toCover` returns an empty list.

### R-2 (low; pre-review code-3 + spec-6, merged) — the DS-14 key note says something false for two of its three keys
- Location: DATA_STRUCTURE.md:303, the bullet "기준 봇(IC-16)도 읽는 키(045·049)".
- Problem: the bullet lists `lightDim`, `searchRadius` and `stabPct`, then says "이 값을 바꾸면 … 9번 수치 한계(k·P 유도)와 F-025 AC-07 기대 열이 함께 바뀐다". In the code only `searchRadius` feeds the cover (ReferenceBot.cs:403) and therefore k, D, P and AC-07. `lightDim` feeds rule 3, the dim rule (:131, :541) and the Recorder (BotRunner.cs:137), so changing it moves F-025 AC-05 (the 150/151 cases) and the `dim_no_fruit_rate` Name. `stabPct` affects only the rule-1 score (:166).
- Impact: someone tuning `lightDim` would expect AC-07 to change and would not look at AC-05.
- Fix: state the consequence per key. `searchRadius` → §13.2 9번 수치 한계 (k·P) and the F-025 AC-07 sequence. `lightDim` → F-025 AC-05 boundaries and the `dim_no_fruit_rate` name. `stabPct` → rule 1 bot score.

### R-3 (low; pre-review spec-2) — the rule-1 score text differs from code and spec
- Location: INTERFACE_CONTRACTS.md IC-16 rule paragraph, rule 1 "위력 없는 기술 = 800".
- Problem: ReferenceBot.cs:165 returns 800 when `Power <= 0 || Shape == Self || Shape == Ally`. CONTENT §13.2 rule 1 says "위력 0인 기술과 자신·아군 기술은 8". By the contract, a Self or Ally move with power > 0 would score power × S. No current move is like that, so the gap is latent.
- Impact: the contract is the reference for tests and for any later bot change, and it describes a different function.
- Fix: write "위력 0인 기술과 자신(Self)·아군(Ally) 기술 = 800".

### R-4 (low; pre-review spec-1) — wrong knot names in the knot preference
- Location: INTERFACE_CONTRACTS.md IC-16 rule paragraph, "선호 = items.json 매듭 종류 순서: 튼튼 → 날쌘 → 울림".
- Problem: the spec (CONTENT §13.2 4b and §5.1:174-176) says 단단 → 날쌘 → 공명 (`sturdy_knot`, `nimble_knot`, `resonance_knot`). 튼튼 is the dew used by rule 4, and 울림 is not an item. The text predates 050, but 050 rewrote this paragraph under "§13.2가 기준". The behaviour (content-list order, KnotRank) is the same, so only the names are wrong.
- Fix: write "단단 → 날쌘 → 공명(`sturdy_knot` → `nimble_knot` → `resonance_knot`, items.json 순서 = CONTENT §5.1 표 순서)".

### R-5 (low-medium; pre-review spec-7) — the BotRunner exception lists are incomplete
- Location: INTERFACE_CONTRACTS.md IC-16 `BotRunner` block (`Run`, `RecordCommands`).
- Problem: `Run` and `RecordCommands` throw `ArgumentNullException` for a null `db` (BotRunner.cs:31, :70). `RecordCommands` throws `ArgumentOutOfRangeException` for `count < 0` (:71). The contract lists only "음수 한도 → ArgumentOutOfRangeException" for `Run`. This has been true since 013, but IC-16 is the section being resynced, and every other IC-16 member states its exceptions.
- Fix: add "db null → ArgumentNullException" to both methods and "count < 0 → ArgumentOutOfRangeException" to `RecordCommands`.

## Warnings (do them in the same fix round, they do not block on their own)

### W-1 (low; pre-review spec-4) — the AC-08 limits summary leaves out scoping rules
- Location: IC-16, the "보스 층" bullet, "수치 한계는 일반 층에만 … 연속 Search ≤ 5 …".
- Problem: the summary does not say that streaks and segments do not cross floors, or that a command from another rule ends a segment, which then runs to the next decision or to the run end. It also lists "연속 Search ≤ 5" as a sealed-search limit. AC-08 (a) counts every consecutive `Search` on normal floors, and that includes rule-9 Searches that have a target. §13.2 lists the limits under 봉인 탐색 itself, and the contract already names AC-08 as authoritative, so the harm is limited.
- Fix: add "(정확한 정의는 F-025 AC-08 — 연속·구간은 층을 넘지 않음, (a)는 일반 층의 모든 연속 `Search`, 다른 규칙의 명령이 끼면 구간이 끊김)", or say plainly that the definitions are not repeated here.

### W-2 (low; pre-review spec-5) — §14.4 SPIRITDEPTHS-046 row is stale
- Location: ARCHITECTURE.md:526, which ends `| REVIEW |`.
- Problem: Tasks/SPIRITDEPTHS-046.json is COMPLETED. 050 updated the neighbouring rows to the 050 state but not this one.
- Fix: set it to COMPLETED.

## Pre-review findings not taken
- **spec-3 (rule 9 excludes the stairs when the hero stands on them)**: dropped. The exclusion cannot change a decision. Rule 9 reaches its stairs branch only when the rule-9 walk finds no frontier. Travel cells are a subset of rule-9 walk cells, since `TravelPassable` adds the spring and revealed-trap exclusions to `WalkPassable`, and the frontier definition is the same in both. So no rule-9 frontier means no Travel frontier. In that case rule 8 (ExploreDecision:312-321) issues `Descend` when the hero stands on `StairsDown`, and `DescendHandler.Validate` checks only `Floor != null` and that the hero's tile is `StairsDown`, so `Descend` always validates there. The pre-review's "reachable when Descend is rejected" case does not exist, and the contract's "그때는 8번이 이미 Descend를 냄" is correct. There is no spec/impl difference to flag. Optionally, the contract could add "(Descend는 계단 칸이면 항상 유효)" to make the reason explicit.

## Checked, no finding
- `BotRunResult.LightDim` and its trailing internal ctor parameter (BotRunResult.cs:16, :82). The Aggregate message "runs measured with different lightDim values" (BalanceReport.cs:65). The Name format (:119).
- The dim rule order: spring first, then the dim check, then rest (RestOrSpring :517-536). Rule 2 falls to 3 and rule 6 falls to 7.
- Sealed search ①–⑥ against SealedSearch/CoverSpots/StepOrSearch: A includes the hero cell, B is Wall or SecretDoor and remembered or visible next to A, D is BFS inside A, P = D + 3, τ = `(Now − ArrivalTime).FloorTurns`, m = floorDiv mod k, and both k = 0 and standing on the goal give Search. Both a rejected Move and no first step give Search, and a rejected Search gives Wait.
- Determinism: three `DistanceField` fields (:95-97) and nothing else.
- Test locations: `Bot/BotSimTests` AllPass, `Qa013.Trace.Ac08Violations` in `Qa013BotPolicySimTests`.
- AD-68 and the §11 note agree with the task description (QA owns the sample normalisation, budgets unchanged, AC run ranges not reduced).
