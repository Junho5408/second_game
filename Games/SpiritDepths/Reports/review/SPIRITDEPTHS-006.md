# Review — SPIRITDEPTHS-006 (P04 턴 엔진·세션·이동·자동 행동·호스트 골격·시험 구성)

**RESULT: APPROVED_WITH_WARNINGS** (2차 재리뷰)

- base_commit: 7953d2c · 1차 리뷰 커밋: 8547681 · 재리뷰 범위: 30d1a42..0b5144b (수정 패스 1, 커밋 12개)
- branch: worktree-agent-ab4fc1d298af92a24

## 이력
- **1차 (8547681): CHANGES_REQUESTED.** medium 4건이 근거였다. F1은 ScenarioBuilder 벽·겹침 검증 누락, F2는 LogWriter가 떠난 생물을 "누군가"로 쓴 것,
  F3은 실패할 수 없던 훅 조용함 시험, F4는 R-002 영입 순 시험이 없던 것. low 8건(L1–L8)과 계약 갱신 6건도 함께 냈다.
- **2차 (이번):** F1–F4와 L1–L8을 모두 고쳤다. 남은 것은 low 경고 2건(외부 검사자 X-01, X-02 둘 다 사실로 확인됨)이다.

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-006` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 1133/1133 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 8547681 HEAD` | 22 files, +623/−87. 전부 file_scope 안(새 파일 CreatureNames.cs와 BossFloorBuilder.cs는 .meta 있음) + 자기 task 파일 |
| 변이 시험(스크래치 복사본): `AutoPickUp`의 `if (!w.Run.Ended)` 가드 제거 | 1133/1133 통과 → X-01 사실 |

## 1차 요구 항목 확인
| 항목 | 해결 | 근거 |
|---|---|---|
| F1 벽·범위·겹침 검증 | 예 | `ScenarioBuilder.CheckCreatures`가 모든 단계 뒤에 생물 전체의 InBounds·Passable·겹침을 검사한다. `IC13_FromNewRunBuildRejectsCreaturesOnWallsOutsideOrOverlapping` TestCase 5개(벽으로 MoveHero, 주인공 밑 Wall/SecretDoor, 범위 밖, 겹침) |
| F2 로그 이름 | 예 | `CreatureNames` 단계 시작 스냅숏을 Start/Submit/Continue/RunOutsideCommand가 만든다. internal `Describe(w, events, names)`가 Evolved·Recruit(성공)·Spawned·Fainted를 따라 갱신한다. 공개 `Describe(World, events)`는 그대로다. `F024_AC05_ReleasedAllyAndDismissedSummonAreNamed`, `R030_NamesFollowTheStepOrderForEvolutionAndRecruitment` |
| F3 훅 조용함 | 예 | Spawn·SetHp·Remove 뒤에 `PendingEvents.Count == 0`를 단언하고, `AssertNextStepSilent`로 다음 단계에 해당 이벤트가 없는지 확인한다 |
| F4 동료 영입 순 | 예 | `R002_SameTime_AlliesActInRecruitOrderNotIdOrder`: #3을 #2보다 먼저 영입하고 `ally#3@1, ally#2@1`을 단언한다 |
| L1 런 종료 뒤 큐 처리 | 예(경고 W1) | 가드 4곳(Proceed, TurnEngine 두 곳, AutoPickUp). `R027_NoQueueProcessingAfterTheRunEnded`(command/wild/time). AutoPickUp 가드는 시험이 없다(W1) |
| L2 Submit 중 중단 보고 | 예(경고 W2) | `_interrupted`를 Rejected/Finish 결과 앞에 둔다. `AutoStop = autoStop ?? Interrupted`. 시험 2개. 계약 문구가 달라졌다(W2) |
| L3 GiveExp 중 자동 행동 | 예 | RunOutsideCommand가 EvaluateAutomation을 쓴다. `F023_Cond5_GiveExpDuringTravelStopsIt`(레벨업/선택 두 경우) |
| L4 층 상한 | 예 | FromNewRun과 Floor(int)가 floors.json 최대 층을 넘으면 ArgumentOutOfRangeException을 던진다. 층 11 시험 |
| L5 함정·아이템 칸 | 예 | 함정은 IsFloorLike, 아이템은 Passable. `IC13_TrapsAndItemsNeedAFloorCell` 6건과 허용 사례(계단 위 아이템, 풀 위 함정) |
| L6 물→시야 순서 | 예 | 가짜 Remove가 StatusRemoved를 낸다. `"CreatureMoved,StatusRemoved,VisionChanged"`를 단언한다 |
| L7 FromNewRun 보스 행 | 예 | `BossFloorBuilder` 가짜로 10층 bellcrab을 놓는다. `IC13_FromNewRunBossOnFloorTenInPhaseTwo`가 BossPhase 2, fire, 2페이즈 기술, Hp 1을 확인한다 |
| L8 시험 규약 | 예 | 기대값을 명세 리터럴로 바꿨다(500, "sparknut", 100, 10, 80, "moss", "kiln", 6/11, bellcrab 기술). `R002_*`로 이름을 바꿨다. F003_AC01을 한 시험으로 합쳤다 |

## 외부 검사자 결과 판단
- **X-01: 사실이다. low로 유지한다.** 변이 시험으로 재현했다.
- **X-02: 사실이다. 코드 결함이 아니라 계약 갱신 대상이다.** 코드 주석(`Submit` doc)은 동작을 정확히 적었다. 아래 계약 갱신 7번에 추가한다.
- 버린 항목은 없다.

## 경고 (low, 차단하지 않음)

### W1 (X-01) AutoPickUp의 R-027 가드에 시험이 없음
- 위치: `Core/Session/GameSession.cs:296` (`AutoPickUp`), 시험 `Tests/EditMode/Core/Session/GrowthDelegationTests.cs` `R027_NoQueueProcessingAfterTheRunEnded`
- 문제: 이 가드를 지워도 1133/1133이 통과한다. 나머지 세 가드는 각각 TestCase가 잡는다.
- 영향: 나중에 회귀가 생겨도 시험이 잡지 못한다. P08의 PickUp 처리기가 런을 끝내는 경우는 드물어서 위험은 낮다.
- 수정: `TestCase("pickup")`를 추가한다. 런을 끝내는 가짜 PickUp 처리기를 쓰고, Travel 목적지에 아이템을 둔 뒤 RunAuto를 돌린다.
  pick-up 뒤에 "process@…"가 없음을 단언한다. qa-engineer의 QA 패스나 후속 작업(P08)에서 처리할 수 있다.

### W2 (X-02) Submit 중단 보고 형태가 IC-14a 문구와 다름
- 위치: `Core/Session/GameSession.cs:248-257` (Rejected), `:308-326` (Finish). `Docs/tech/INTERFACE_CONTRACTS.md:1090` StepResult.Events 주석
- 문제: 자동 행동 중에 거부된 Submit의 결과는 `[AutoStopped, CommandRejected, LogLine, LogLine]`이다. 계약은 "거부면 [CommandRejected, LogLine]"이라고 한다.
  자동 행동 중 Submit(Travel/Rest)이 받아들여져 새 자동 행동이 계속되면, 결과는 `AutoStop = Interrupted`이면서 `State = AutoActive`다.
  또 받아들여진 결과에서 중단 LogLine은 단계 이벤트 뒤, 단계 줄 앞에 온다.
- 영향: 코드는 1차 리뷰가 요구한 대로 동작한다. 하지만 UI(호스트)가 공개 계약을 그대로 읽으면 첫 이벤트를 CommandRejected로 가정하거나,
  AutoStop이 null이 아니면 자동 행동이 끝났다고 잘못 판단할 수 있다.
- 수정: 코드 변경은 필요 없다. architect가 IC-14a를 갱신한다(아래 7번).

## 계약 갱신 필요 (architect → INTERFACE_CONTRACTS / CODING_CONVENTION; 코드 결함 아님, 승인 가능한 편차)
1. **RuleCosts 위치 (contract-07)**: CONV §1.6은 Session 상수라고 하지만 구현은 `SpiritDepths.Core.Rules.Movement.RuleCosts`이고
   FastMovePercent=50, PercentBase=100을 더했다. Combat/Status(P05)가 Session을 볼 수 없으므로(ARCH §2.1) 이 편차가 옳다.
   CONV §1.6과 IC-09b를 갱신한다.
2. **Texts.DeathCause 시그니처 (contract-08a)**: `DeathCause(World, HpCause, Creature source, string detailId)`로 확정하고,
   Attack/Drain/Trap에서 detailId의 뜻을 IC-09c에 적는다(P05/P09가 그대로 호출함).
3. **LogWriter 침묵 집합 (contract-08b)**: 공개 `LogWriter.SilentKinds`(CreatureMoved, DoorChanged, TileChanged, VisionChanged, StatusTicked,
   GuideTriggered, LogLine)와 조건부 침묵(HpChanged Attack, Hunting/Fleeing 외 AiStateChanged, 문턱을 넘지 않은 LightChanged,
   SummonDispelled 외 CreatureRemoved)을 IC-09c/IC-05에 적는다. 세션이 단계 시작 생물 스냅숏(internal `CreatureNames`)으로 이름을 짓는다는 점도
   적는다(공개 `Describe(World, events)`는 현재 World와 같은 단계의 쓰러짐/생성 이벤트로만 이름을 짓는다).
4. **World BFS 버퍼 (contract-09)**: ARCH §11은 World 소유의 재사용 DistanceField를 요구하지만 IC-07(P03)에 없다. 그래서
   MovementRules.Approach가 호출마다 W×H 배열을 할당한다. P03 소유 후속 작업으로 `internal DistanceField World.PathBuffer`를 추가하고,
   그때까지는 DECISIONS에 기록한다.
5. **PutSpec.Phase 의미 (contract-05)**: IC-13은 "전환 효과 적용된 상태"라고 하지만 구현은 페이즈·속성·기술만 바꾼다. P10 스크립트 효과는
   P10 훅 또는 Status Put으로 넣는다고 IC-13을 갱신하거나 P10 훅을 마련한다.
6. **동작 선택·공개 추가 멤버 (contract-10)**:
   - FallbackFloorBuilder는 마지막 층에 (9,9) 계단을 두지 않는다(IC-09c "항상 (9,9)"와 다름).
   - Put의 기본 NextTime은 시작 시각이다(FEATURE_SPECS "따로 말하지 않으면 0"과 다름. Time 미지정이면 같음).
   - Start 뒤 ApplyAt(t ≤ Now)은 즉시 적용된다.
   - FromNewRun에서 Room/Seed/Starter/Floor/Time/Respawn/Spawning을 쓰면 InvalidOperationException이다.
   - 수정 패스 1에서 추가된 Build 검증: 함정은 바닥류 칸(IsFloorLike)에만, 아이템은 지나갈 수 있는 칸에만 놓는다.
     floors.json의 최대 층을 넘는 층은 ArgumentOutOfRangeException이다. 이것들을 IC-13에 적는다.
   - 저장이 없을 때 GameHost.ContinueRun은 `Failure(Corrupt,0,"no saved run")`을 돌려주고, Persistence=null이면 예외다.
   - 공개로 추가된 멤버: LogWriter.SilentKinds, Texts.LightOut/Unknown/ItemName, Profile.WinsOf/RecentCapacity와 public 생성자,
     Settings.Default/DefaultVolume/MaxVolume와 public 생성자, RunRecord public 생성자, FallbackFloorBuilder.RoomSize.
   - StopAuto, 거부 로그 줄, Submit 중단 줄은 World.Log에 넣지 않는다(지문 불변).
   이 항목들을 IC-09c/IC-13/IC-14a에 적는다.
7. **Submit 중 자동 행동 중단 (X-02, 신규)**: IC-14a `StepResult.Events` 주석을 고친다. 거부면 `[CommandRejected, LogLine]`이고,
   자동 행동 중 Submit이면 앞에 `AutoStopped(Interrupted)`가 오고 그 줄이 붙는다. 받아들여진 경우 중단 줄은 단계 이벤트 뒤, 단계 줄 앞에 온다.
   `AutoStop`의 뜻도 적는다. 이번 결과에서 멈춘 자동 행동의 이유이며, Submit이 새 Travel/Rest를 시작해 계속되면
   `AutoStop=Interrupted`이고 `State=AutoActive`다. 호스트는 자동 행동이 진행 중인지를 `State`로 판단한다.

## 체크리스트
1. 명세·AC: 충족. F-024 AC-05 이름, IC-13 검증·표기별 시험(보스 행 포함), R-002 동률 순서, F-023 조건 5(GiveExp)를 모두 시험한다.
2. 규약: Core에 UnityEngine 없음. 새 `CreatureNames`는 internal이고 Session 네임스페이스다. 시험 기대값을 명세 리터럴로 썼다(CONV §2).
3. 모듈 경계: 지켜짐. 시험용 가짜(FakeReleaseHandler, EvolvingGrowth, EndRunHandler, BossFloorBuilder)는 시험 폴더에 있다.
4. null·무효 상태: 모든 Finish 경로가 `_names`를 먼저 설정한다. `_interrupted`는 Submit마다 초기화하고 꺼낼 때 비운다. 런 종료 뒤 큐 처리를 막는다.
5. 성능: `CreatureNames.Take`가 단계마다 Dictionary를 하나 할당한다(생물 수 크기, Travel 한 칸마다 한 번). 예산 문제는 아니라고 보고, 기록만 해 둔다.
   BFS 할당은 계약 갱신 4번에 있다.
6. 불필요한 추상화나 중복: 없음.
7. 기존 기능 파손: 1133/1133 통과. 공개 API 시그니처 변경 없음(Describe 오버로드는 internal).
8. 시험 충분성: 1차 부족분이 모두 채워졌다. W1 하나만 남았다.

## 상태
APPROVED_WITH_WARNINGS → QA (review=pass). 다음은 qa-engineer 패스(W1 TestCase를 추가하면 좋다), 그 뒤 unity-compile/unity-editmode CI다.
계약 갱신 1–7은 architect 작업으로 넘긴다.
