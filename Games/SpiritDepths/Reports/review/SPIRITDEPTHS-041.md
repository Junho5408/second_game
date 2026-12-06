# Review SPIRITDEPTHS-041 — 엔진 포화: 편집된 저장의 카운터·능력치 넘침 방지

- 검토자: code-reviewer · 날짜: 2026-12-06 · base `a8dfdbf` → HEAD `31f246d` (브랜치 worktree-agent-ad520356959d595ad)
- **결과: CHANGES_REQUESTED**

## 검증
| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-041` | OK (확장된 범위: Gen/RespawnPhase.cs, Rules/Boss/SummonMoveEffect.cs — DECISIONS 2026-12-06 '041 nextCreatureId 포화'. eadf19a·43c6898은 Orchestrator 커밋) |
| `verify_core.sh SpiritDepths` | PASS 3213/3213 |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test --filter "TestCategory=Sim&(…Bot.BotSimTests\|…SaveRangeFuzzSimTests)"` | 5/5 pass (3 m 14 s) |
| `dotnet test --filter …EditedSaveHardeningTests` | 48/48 pass |
| 디코더 프로브(스크래치 복사본) | 아래 R-1: 생물 id 2^30·int.MaxValue → `SaveCodec.Decode`에서 `NullReferenceException` |
| 변이 4개(스크래치 복사본, 동시 적용) | EditedSaveHardening·Respawn·Deck·Growth·Dew 363/363 그대로 통과 → R-2, W-1, W-2 |

## 핵심 점검
1. **합법 플레이 동일**: 모든 한도(2^30·2^20·int.MaxValue)는 합법 값보다 훨씬 크다. Deck 뽑기 순서·RNG 소비는 그대로(카운터만 포화). RespawnPhase는 뽑기·굴림 뒤에 null을 건너뛴다(Draw → WildLevel → Below → CreateWild → RespawnsDone++ → null skip). LevelUp/Evolve의 `gained`, SturdyDew의 `Hp − oldHp`는 합법 HP에서 `delta`와 같다. SetLevel의 long 계산은 합법 HP에서 int 식과 같은 결과. Bot Sim 통과, 개발자 보고 Sim 50/50·BalanceReport 동일. → 문제 없음.
2. **디코더 한도 = 엔진 한도**: `WorldDecoder.MaxNextCreatureId/MaxStatBoost/MaxHp`가 `World.*` 상수를 그대로 쓰고, `Deck.CountersMatch`가 동결 쌍(draws = int.MaxValue, refills = int.MaxValue / size, 남은 수 무관)을 받는다. 포화 지점 도달 시 refills = MaxDrawCount / Size가 되는 것은 불변식 draws = refills×size + (size − remaining)(0 ≤ size − remaining < size)에서 성립. hp 2^30, perm 2^20, nextCreatureId 2^30, 동결 덱 쌍 모두 왕복 테스트 있음. → 문제 없음.
3. **AddCreature의 새 null 반환 호출자 감사**: RespawnPhase·SummonMoveEffect는 처리, DungeonGenerator·BossFloors는 결과를 쓰지 않음, FloorTransition은 새 월드(Id 1)에서만 호출, ScenarioBuilder.AddPuts는 Build/FromNewRun의 새 월드에서만 호출(도달 불가). **WorldDecoder.ReadCreature가 빠졌다(R-1)**, SessionTestHooks.Spawn도 빠졌다(W-3).
4. **테스트가 수정 없이 실패하는가**: 주요 수정(AddCreature 한도, Deck DrawCount 포화, perm 포화, hp 포화, SetLevel long)은 해당 S041 테스트의 단언이 직접 잡는다. 그러나 Deck 동결 refill 가드, RespawnPhase의 "뽑고 굴린 뒤 건너뜀" 순서, HpChanged 양은 변이가 살아남는다(R-2, W-1, W-2).

## Required fixes

### R-1 (high) — 디코더에서 NullReferenceException 누출 (041 회귀)
- 위치: `Core/Save/WorldDecoder.cs` 7단계 `int id = Int(c, "id")`(≈ line 234, 오름차순·≥1만 검사) → `ReadCreature`의 `w.SetNextCreatureId(id); Creature cr = w.AddCreature(init); cr.BossPhase = bossPhase;`(≈ line 740-742).
- 문제: 생물 `id` ≥ 2^30인 편집 저장에서 041의 `World.AddCreature`가 null을 돌려주고 다음 줄이 역참조한다. `WorldDecoder.Decode`의 catch 목록에 NRE가 없어 `WorldDecoder.Decode`/`SaveCodec.Decode` 밖으로 샌다.
- 증거: 스크래치 프로브(SmallRun 저장, `EditedSave(w, "creatures[1].id", …)` → `SaveFixtures.Load`): `id=1073741824 -> THROWS NullReferenceException`, `id=2147483647 -> THROWS NullReferenceException`. base에서는 10단계 `SetNextCreatureId`의 ArgumentOutOfRange → FormatException → `Corrupt`였다.
- 영향: INTERFACE_CONTRACTS(WorldDecoder 복원 절차, line 2335 "`NullReferenceException`… 밖으로 새면 안 된다")와 DS-20 `creatures[].id` "< nextCreatureId … 검사" 위반. 수용 기준 2 "No exception from any saturated path" 위반. 타이틀은 `GameHost.DecodeSafely`의 포괄 catch로만 가려지며(메시지가 'NullReferenceException …'), `SaveCodec.Decode`를 직접 쓰는 호출자(Probe/도구/테스트)는 예외를 받는다.
- 수정: 7단계에서 id 상한을 디코더가 직접 검사 — `nextId`는 2단계에서 이미 읽었으므로 `int id = IntIn(c, "id", lastId + 1, nextId - 1)` 또는 `if (id >= nextId) throw Bad(c, "id", …)`. 방어로 `w.AddCreature(init) ?? throw Bad(c, "id", "creature id limit")`. EditedSaveHardeningTests에 `AssertCorrupt` 사례 추가: 생물 id = 2^30, int.MaxValue (nextCreatureId 원래 값 / 2^30 둘 다), 그리고 `Load`가 throw하지 않음을 확인.

### R-2 (medium) — 덱 동결 뒤 refill 경로 미검증 (수용 기준 1 "deck draws/refills … played … saved again")
- 위치: `Tests/EditMode/Core/Save/EditedSaveHardeningTests.cs` `S041_DeckDrawsNearTheirLimit_*` / `Core/Util/Deck.cs:97` `if (counting) RefillCount++;`
- 문제: `WithDeckCounters`가 남기는 카드 수가 많아 층 생성의 몇 번 뽑기로 덱이 비지 않는다. 그래서 동결 상태의 refill이 한 번도 일어나지 않고, `RefillCount == MaxDrawCount / Size` 단언은 가드 없이도 성립한다.
- 증거: 변이 `if (counting) RefillCount++;` → `RefillCount++;` 에서 EditedSaveHardening/Deck 테스트 모두 통과(재현함). 이 변이는 동결 덱이 refill하면 `CountersMatch`가 거부하는(다시 저장할 수 없는) 저장을 만든다.
- 수정: 동결 덱을 Remaining = 1로 시작하는 사례 추가(`extraTaken = size − 1 − int.MaxValue % size`). DescendNow 뒤 refill이 일어났음(Remaining이 Size 근처로 복귀 또는 카드 남은 수 리셋), DrawCount == int.MaxValue, RefillCount == int.MaxValue / Size, `SaveAndContinue` 성공을 단언.

## Warnings (같은 수정 회차에서 함께 처리 권장 — 모두 041 범위 안)

### W-1 (low) — RespawnPhase 한도에서 "뽑고 굴린 뒤 건너뜀" 순서 미검증
- 위치: `S041_RespawnsNearTheNextCreatureIdLimit` / `Core/Gen/RespawnPhase.cs:19-21, 41-47` (DECISIONS 2026-12-06 행).
- 증거: `FloorDef def = …` 앞에 `if (w.NextCreatureIdPeek >= World.MaxNextCreatureId) { f.RespawnsDone++; return; }` 삽입 변이가 통과(재현함).
- 영향: 문서화된 Progress 스트림·스폰 덱 소비가 한도에서 바뀌어도 아무 테스트도 잡지 못함(편집 저장 한정).
- 수정: 두 검사 전후 `w.Floor.SpawnDeck.DrawCount`가 정확히 2 늘었음을 단언. 가능하면 2^30과 2^30−1 저장에서 한 번의 검사 뒤 `progress`·`floor.spawnDeck` JSON이 같음을 비교(CreateWild는 RNG를 쓰지 않음).

### W-2 (low) — HpChanged 양(실제 증가분) 미검증
- 위치: `Core/Rules/Growth/GrowthRules.cs:230, 260`, `Core/Rules/Items/DewEffects.cs:70`; 테스트 `S041_LevelUpAtTheHpLimit…`, `S041_EvolutionAtTheHpLimit…`, `S041_SturdyDewAtTheHpLimit…`.
- 증거: 세 곳 모두 `delta`로 되돌린 변이가 통과(재현함).
- 수정: 해당 단계의 `Of<HpChangedEvent>`를 모아 HpLimit에서 Amount == 0, NewHp == HpLimit 단언. HpLimit − 1 사례에서 Amount == 1을 추가하면 더 좋다.

### W-3 (low, 범위 밖 후속) — SessionTestHooks.Spawn이 한도에서 NRE
- 위치: `Core/Testing/SessionTestHooks.cs:94-96` (`new PutSpec(c.Id, w)`), 문서 `Core/State/World.cs:252-254`.
- 문제/영향: 2^30에서 불러온 세션에서 테스트 훅 Spawn이 문서화된 InvalidOperationException 대신 NRE. 테스트 도구 전용.
- 수정: null이면 `InvalidOperationException("Spawn: creature Id limit reached")`; AddCreature 문서의 호출자 목록에 추가. Core/Testing은 041 범위 밖 → Orchestrator가 범위 확장 또는 후속 태스크.
- 참고: 사전 검토의 ScenarioBuilder.AddPuts 지적은 기각 — AddPuts는 Build/FromNewRun의 새 월드(Id 1부터)에서만 돌아 한도에 도달할 수 없다.

### W-4 (low) — Deck에 계약 밖 public 멤버
- 위치: `Core/Util/Deck.cs:70` `public const int MaxDrawCount`, `:108` `public bool CountersMatch`.
- 문제: IC-01 Deck에 없는 public 표면. CountersMatch는 디코더 규칙이며 유일한 호출자는 같은 어셈블리의 WorldDecoder. CODING_CONVENTION(IC public 표면 확장 대신 계약 변경 요청)·AD-53(모듈 내부 전용은 internal).
- 수정: 둘 다 `internal`로(테스트는 InternalsVisibleTo로 접근 가능). 아니면 아래 "계약 갱신 필요"에 따라 IC-01에 기재.

### W-5 (low, 041 이전부터·범위 밖) — hp% 헬퍼의 int 넘침
- 위치: `Core/Rules/Recruit/RecruitRules.cs:141`, `Core/Query/Targeting.cs:169` (`c.Hp * PercentBase / max` int).
- 문제: hp > 21,474,836(편집 저장만)에서 넘침, 2^30에서 0 %로 계산 → 영입 확률 최대, 영입 후 HP 1, Targeting.HpPct 0(G12 위험 안내). 예외는 없음.
- 판단: 041 이전에는 hp 상한이 아예 없었으므로 회귀 아님. `World.HpLimit` 문서는 "in long"만 주장하므로 문서 오류도 아님(사전 검토의 해당 부분은 기각). 후속 태스크로 long 계산(AiActions.HpPct와 같이) 권장.

### Nit (선택)
- `WorldDecoder.MaxHp`라는 이름이 `Creature.MaxHp`(최대 HP)와 뜻이 달라 혼동된다 — `MaxSavedHp`/`HpLimit` 등 제안. 스타일 사항이므로 판정에 반영하지 않음.

## 계약 갱신 필요 (Orchestrator → architect; 042는 041에 의존하지 않고 설명에 041 표면이 없음)
1. IC-03 `World.AddCreature`: 카운터가 `World.MaxNextCreatureId`(2^30)이면 아무것도 추가하지 않고 **null** 반환. 호출자 처리(RespawnPhase 건너뜀·RespawnsDone 계속 셈, SummonMoveEffect 나머지 소환 중단·기술은 사용됨, 생성기 결과 무시, 디코더는 R-1 수정 후 Corrupt).
2. `SpawnRules.CreateWild`(public): null 가능 — 메서드 문서 주석도 갱신 필요(Gen/SpawnRules.cs는 041 범위 밖).
3. IC-01 `Deck`: `MaxDrawCount`, `CountersMatch`(W-4에서 internal로 바꾸지 않는 경우), 카운터 포화 규칙(DrawCount가 int.MaxValue에서 멈추면 RefillCount도 멈춤).
4. 새 internal 엔진 한도: `World.MaxNextCreatureId`, `World.HpLimit`, `World.MaxStatBoost`, `World.SaturatingAdd`; `WorldDecoder.MaxHp`.
5. DS-20: `creatures[].hp` 0..2^30(현재 "상한 검사 안 함" 문구 교체), 덱 동결 쌍(draws = int.MaxValue ⇒ refills = int.MaxValue / size, 남은 수 무관), "nextCreatureId 상한" 근거의 "`AddCreature`의 계수기에는 넘침 보호가 없다" 문구 교체, 한도에 도달한 보스 층은 보스 없음(DECISIONS 수용).
6. IC GrowthRules(LevelUp/Evolve/SetLevel)·dew_sturdy·charm_temper: HP는 HpLimit, perm은 MaxStatBoost에서 포화, HpChanged는 실제 증가분.
7. ARCHITECTURE §14에 041 행.

## 판정 근거
R-1은 041이 만든 회귀로, 계약(디코더 밖 NRE 금지)과 수용 기준 2를 어긴다(high). R-2는 수용 기준 1의 refill 부분이 테스트로 고정되지 않은 것(medium). 둘 다 041 범위 안에서 고칠 수 있다 → **CHANGES_REQUESTED**.
