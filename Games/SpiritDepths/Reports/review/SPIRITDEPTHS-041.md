# Review SPIRITDEPTHS-041 — 엔진 포화: 편집된 저장의 카운터·능력치 넘침 방지

- 검토자: code-reviewer · 날짜: 2026-12-06 · base `a8dfdbf` → HEAD `50afc27` (수정 커밋 `1ce519e`, 브랜치 worktree-agent-ad520356959d595ad)
- **결과(2회차 재검토): APPROVED_WITH_WARNINGS** → 다음 상태 AWAITING_UNITY (검증 항목 `unity-editmode`)

## 이력
- **1회차 (HEAD `31f246d`) — CHANGES_REQUESTED**: R-1(high) 생물 id ≥ 2^30 저장에서 `WorldDecoder`가 `AddCreature`의 null을 역참조해 `NullReferenceException`이 `SaveCodec.Decode` 밖으로 샘(041 회귀). R-2(medium) 동결 덱의 refill 경로 미검증(변이 생존). 경고 W-1(재출현 한도에서 뽑기·굴림 순서 미검증), W-2(HpChanged 실제 증가분 미검증), W-3(SessionTestHooks.Spawn 한도 NRE), W-4(Deck 계약 밖 public 멤버), W-5(hp% int 넘침, 041 이전부터), Nit(`WorldDecoder.MaxHp` 이름).
- **2회차 (HEAD `50afc27`) — 이 보고서.** Orchestrator가 범위에 SessionTestHooks.cs·SpawnRules.cs·RecruitRules.cs·Targeting.cs를 추가(커밋 `1d734fa`, DECISIONS 2026-12-06 "041 리뷰 후속").

## 검증 (2회차)
| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-041` | OK |
| `verify_core.sh SpiritDepths` | PASS 3227/3227 |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test --filter "TestCategory=Sim&(…Bot.BotSimTests\|…SaveRangeFuzzSimTests)"` | 5/5 pass (3 m 2 s); 개발자 보고 전체 Sim 50/50, BalanceReport가 a8dfdbf와 동일 |
| 변이(스크래치 복사본, 하나씩, EditedSaveHardeningTests 62개) | R-2 `RefillCount++` 무조건 → 1 실패 · W-1 한도 조기 반환 → 3 실패 · W-2 LevelUp `delta` → 4 실패 · W-5 Targeting int 계산 → 2 실패 · W-5 영입 HP 상한 제거 → 1 실패 · R-1 두 가드 동시 제거 → 5 실패 (R-1 가드 하나씩 제거는 생존 — 아래 W-6) |

## 1회차 지적 해결 확인
| 항목 | 수정 | 테스트 | 판정 |
|---|---|---|---|
| R-1 디코더 NRE | `WorldDecoder` 7단계 `if (id >= nextId) throw Bad(…)` (생물을 만들기 전, nextId ≤ 2^30이므로 AddCreature는 항상 Id를 줌) + `ReadCreature`의 `AddCreature(init) ?? throw Bad(…)` | `S041_ACreatureIdAtOrPastTheLimitIsCorrupt`(2^30·int.MaxValue × nextCreatureId 원래/2^30, throw 없이 Corrupt), `S041_TheLastIdBelowTheLimitLoads`, 감사 시험 `S041_EveryNumberAtTheLimitsNeverThrowsOutOfDecode`(두 저장의 모든 숫자 잎 × 한도 8값) | 해결 |
| R-2 동결 덱 refill | 코드 변경 없음(원래 올바름), 시험 보강 | `S041_AFrozenDeckWithOneCardLeft_RefillsWithoutCountingAndIsSavedAgain`: Remaining 1 전제, DescendNow 뒤 Remaining 복귀·DrawCount = int.MaxValue·RefillCount = int.MaxValue/Size·재저장 | 해결(변이 포착 재현) |
| W-1 재출현 순서 | 코드 변경 없음 | 기존 시험에 SpawnDeck.DrawCount +2 단언, `S041_ARespawnCheckAtTheLimitDrawsAndRollsLikeOneThatSpawns`(2^30−1 vs 2^30 저장에서 progress·spawnDeck JSON 동일) | 해결 |
| W-2 HpChanged 양 | 코드는 1회차에 이미 `gained` | LevelUp·Evolve·SturdyDew를 한도/한도−1 TestCase로, `HpChange` 헬퍼로 Delta·HpAfter 단언 | 해결 |
| W-3 Spawn 훅 | `?? throw new InvalidOperationException("Spawn: creature Id limit reached …")`, 문서 갱신 | `S041_SpawnHookAtTheLimitThrowsInvalidOperation` | 해결 |
| W-4 Deck public 표면 | `MaxDrawCount`·`CountersMatch` → `internal` | 기존 시험(InternalsVisibleTo) | 해결 |
| W-5 hp% 넘침 | `Targeting.HpPct` long + int.MaxValue 상한, `RecruitRules.HpPercent`/`Chance` long, 영입 HP ≤ `World.HpLimit` | `S041_RecruitAtTheHpLimit_UsesTheRealHpPercentAndIsSavedAgain`, `S041_TargetingHpPercentAtTheHpLimitIsNotDanger` | 해결. 합법 값(hp ≤ 최대 HP×수 배)에서는 int 식과 같은 결과 |
| Nit `MaxHp` 이름 | `WorldDecoder.MaxSavedHp`로 변경, 남은 참조 없음 | — | 해결 |
| (기타) `SpawnRules.CreateWild` null 문서 | 문서 주석 추가 | — | 해결 |

## 핵심 점검 (2회차 변경분)
1. **합법 플레이 동일**: 디코더의 새 id 검사는 기존 10단계(`SetNextCreatureId`)에서 이미 Corrupt였던 입력을 더 일찍 거부할 뿐 — 정상 저장 영향 없음. Recruit/Targeting의 long 계산은 합법 범위에서 int 식과 같은 값(나눗셈·클램프 순서 그대로). Sim 통과.
2. **예외 누출 없음**: 감사 시험이 두 저장의 모든 숫자 필드를 2^20±1, 2^30±1, int.MaxValue−1, int.MaxValue로 바꿔 Decode가 throw하지 않음을 확인 — 수용 기준 2의 디코더 쪽을 넓게 고정.
3. **범위**: 변경 파일 8개 모두 확장된 file_scope 안, check_scope OK.

## Warnings (판정에 영향 없음)

### W-6 (info) — R-1 이중 가드는 하나씩 제거하면 시험이 잡지 못함
- 위치: `Core/Save/WorldDecoder.cs:238` (`if (id >= nextId) throw Bad`) 와 `:744` (`AddCreature(init) ?? throw Bad`).
- 내용: 7단계 검사가 있으면 `??` 가드는 도달 불가(nextId ≤ 2^30), `??`가 있으면 7단계 검사 없이도 Corrupt(단 다른 생물이 이미 추가된 뒤). 그래서 둘 중 하나만 지우는 변이는 생존, 둘 다 지우면 5개 실패.
- 영향: 없음(의도된 방어 중복). 조치 불필요 — 나중에 한쪽을 지울 때 다른 쪽이 남는지만 확인.

### W-7 (low, 후속 후보) — `RecruitRules.Chance`가 recruitMin > recruitMax에서 더 이상 예외를 내지 않음
- 위치: `Core/Rules/Recruit/RecruitRules.cs` `Chance` — `IntMath.Clamp`(lo > hi → `ArgumentException`) 대신 `Math.Max(min, Math.Min(max, raw))`.
- 내용: 잘못된 콘텐츠(min > max)에서 예전엔 예외, 지금은 recruitMin 반환. `ContentValidator`는 두 키의 존재만 검사하고 순서를 검사하지 않는다. 실제 데이터는 5 ≤ 95라 동작 동일.
- 권장: 다음 콘텐츠 검증 작업에서 `recruitMin ≤ recruitMax`를 ContentValidator에 추가(041 범위 밖).

### Nit
- `EditedSaveHardeningTests.cs:621` `S041_SturdyDewNearTheHpLimit`에 `[Test]`가 `[TestCase]`와 함께 남아 있다. NUnit은 TestCase가 있으면 `[Test]`를 무시한다(`--list-tests`에 TestCase 2개만, NotRunnable 없음 확인). 정리 권장, 판정 무관.

## 계약 갱신 필요 (Orchestrator → architect; DECISIONS 2026-12-06에 따라 041 완료 뒤 계약 동기화 9)
1. IC-03 `World.AddCreature`: 카운터가 `World.MaxNextCreatureId`(2^30)이면 아무것도 추가하지 않고 **null** 반환. 호출자: RespawnPhase 건너뜀(뽑기·굴림 후, RespawnsDone 계속 셈), SummonMoveEffect 나머지 소환 중단(기술은 사용됨), `SessionTestHooks.Spawn`은 `InvalidOperationException`, 디코더는 id ≥ nextCreatureId를 Corrupt(7단계)·null도 Corrupt, DungeonGenerator·BossFloors·FloorTransition은 결과 무시, ScenarioBuilder는 새 월드만.
2. `SpawnRules.CreateWild`(public): null 가능(문서 주석은 이번에 반영됨).
3. IC-01 `Deck`: 카운터 포화 규칙(DrawCount가 int.MaxValue에서 멈추면 RefillCount도 멈춤; 동결 중 refill은 세지 않음). `MaxDrawCount`·`CountersMatch`는 internal(계약 표면 아님 — 디코더 규칙으로만 기재).
4. 새 internal 엔진 한도: `World.MaxNextCreatureId`, `World.HpLimit`, `World.MaxStatBoost`, `World.SaturatingAdd`; `WorldDecoder.MaxSavedHp`(= HpLimit).
5. DS-20: `creatures[].hp` 0..2^30(현재 "상한 검사 안 함" 문구 교체, IC-14b line ≈2381의 "상한을 검사하지 않는 필드" 목록에서 `hp`·DECK `draws`/`refills` 수정), `creatures[].id` < nextCreatureId를 7단계에서 검사, 덱 동결 쌍(draws = int.MaxValue ⇒ refills = int.MaxValue / size, 남은 수 무관), "nextCreatureId 상한" 근거의 "`AddCreature`의 계수기에는 넘침 보호가 없다" 문구 교체, "알려진 한계" 표의 041 4줄 처리 완료로, 한도에 도달한 보스 층은 보스 없음(DECISIONS 수용).
6. IC GrowthRules(LevelUp/Evolve/SetLevel)·dew_sturdy·charm_temper: HP는 HpLimit, perm은 MaxStatBoost에서 포화, HpChanged는 실제 증가분.
7. IC Recruit/Targeting: hp%는 long 계산(Targeting은 int.MaxValue 상한), 영입 HP ≤ `World.HpLimit`.
8. ARCHITECTURE §14 041 행 상태 갱신.

## 판정 근거
1회차의 필수 수정 R-1·R-2와 경고 W-1~W-5·Nit이 모두 해결되었고 변이 시험으로 각각 고정됨을 재현했다. verify_core 3227/3227, Sim 통과, 범위·meta OK. 남은 것은 정보성 W-6, 범위 밖 후속 W-7, 스타일 Nit, 그리고 계획된 계약 동기화 → **APPROVED_WITH_WARNINGS**. Unity EditMode는 CI에서 확인 필요(AWAITING_UNITY).
