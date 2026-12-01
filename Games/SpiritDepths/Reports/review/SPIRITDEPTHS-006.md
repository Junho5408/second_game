# Review — SPIRITDEPTHS-006 (P04 턴 엔진·세션·이동·자동 행동·호스트 골격·시험 구성)

**RESULT: CHANGES_REQUESTED**

- base_commit: 7953d2c · 검토 커밋: c85433a, bdaee0f (branch worktree-agent-ab4fc1d298af92a24)
- 리뷰어: code-reviewer (다중 관점 사전 리뷰의 검증된 결과를 하나씩 다시 확인함)

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-006` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 1118/1118 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 7953d2c` | 97 files, +7655/−4. 모두 file_scope 안의 새 파일 + 자기 task 파일 |

## 총평
구조는 좋다. Core에 UnityEngine 없음, 의존 방향 준수(Session→Testing 예외는 CONV §1.2/W3-07 그대로), RuleSet 슬롯으로 위임
(Growth/Status/Brains/TimePhases/CommandHandlers), 결정적인 턴 엔진. TurnEngine.Advance는 ARCH §4.2 의사코드와 일치한다
(tEvt ≤ tAct → 시각 사건 먼저, 주인공 ▸ 동료(영입 순 `w.Allies`) ▸ 야생(Id 순), AD-19 시작 시각 사건 없음, 시간 미소비 두뇌 감지).
R-029 거부 우선순위와 거부 시 지문 불변도 맞다.
그러나 시험 API(IC-13)의 계약 검증 누락, F-024 AC-05 로그 이름 결함, 그리고 이 작업이 가장 중요하다고 꼽은 R-002 동률 순서와 IC-13 "조용함"
의미를 실제로는 검사하지 못하는 시험이 있다. 모두 싸게 고칠 수 있고, 이후 모든 작업이 이 시험 API에 기댄다. 그래서 이번에 고친다.

## 반드시 고칠 것 (medium)

### F1 (contract-01) ScenarioBuilder.Build가 "벽 위 생물" 검증을 FromNewRun 기반에서 하지 않음
- 위치: `Core/Testing/ScenarioBuilder.cs` BuildWithoutStart(:362–372), ApplyMoves(:443), ApplyTerrain(:421), CheckCreatures(:471)
- 문제: IC-13은 Build가 겹침·벽 위 생물·주인공 1을 검증하고 위반 시 InvalidOperationException을 던진다고 정한다. 지나침(Passable) 검사는
  AddPuts에만 있다. 그래서 `FromNewRun(...).MoveHero(0,0)`(벽)이나, 이미 있는 주인공 밑에 `Wall((x,y))`/SecretDoor를 놓아도 Build가 성공한다.
- 영향: 게임에서 나올 수 없는 상태가 조용히 만들어지고, 이후 작업의 시험이 엉뚱한 곳에서 실패한다.
- 수정: 지형·이동·Put·Modify를 모두 적용한 뒤 `w.Creatures` 전체를 돌며 범위 밖, `!Tiles.Passable(grid[c.Pos])`, 겹침이면 예외를 던진다.
  `IC13_BuildRejectsInvalidScenarios`에 TestCase 두 개를 추가한다(FromNewRun MoveHero를 벽으로, 주인공 밑에 Wall).

### F2 (correctness-01) LogWriter가 떠나보낸 동료·소환 해제의 이름을 "누군가"로 씀 (F-024 AC-05 / R-030)
- 위치: `Core/Session/LogWriter.cs:411–421` Who. 사용처는 AllyReleased(:208–212), CreatureRemoved(SummonDispelled)(:136–142)
- 문제: Describe는 단계가 끝난 뒤의 World로 이름을 찾는다. 대체 경로는 같은 단계의 CreatureFainted/CreatureSpawned 이벤트뿐이다.
  `AllyReleasedEvent(int Id)`와 `CreatureRemovedEvent(Id, Reason)`(IC-05)에는 종 정보가 없고, 떠난 동료와 해제된 소환물은 이미 World에서 빠져 있다.
  그래서 줄이 "누군가를 떠나보냈다." / "누군가가 흙으로 돌아갔다."가 된다(사전 리뷰 probe로 재현됨).
  같은 원인으로 한 단계 안에서 진화 전 LeveledUp에 진화 후 종명이 붙고, 같은 단계에서 영입된 야생의 줄에서 '야생 ' 접두사가 빠진다.
- 영향: P08(Release)·P10(소환)이 들어오면 바로 보이는 잠복 결함이다. F-024 AC-05는 이 작업 소유다.
  `F024_AC05_…` 시험은 SampleWorld가 모든 생물을 살려 두어 잡지 못한다.
- 수정: 단계 시작 때(Start/Submit/Continue/RunOutsideCommand에서 Execute 전) Id→(SpeciesId, Side) 스냅숏을 만들어 internal
  `LogWriter.Describe(World, events, snapshot)` 오버로드로 넘긴다. Who는 World → 스냅숏 → 이벤트 순으로 찾는다. 이벤트를 훑으며
  Evolved 뒤에는 ToSpeciesId로, 성공한 RecruitAttempted 뒤에는 Side=Ally로 스냅숏을 갱신한다. 공개 `Describe(World, events)`는 계약대로 둔다.
  시험: 이미 제거된 동료(Released)와 소환물(SummonDispelled)의 줄에 종명이 나오는지 단언한다.

### F3 (tests-unity-01) SessionTestHooks의 "조용함" 시험이 실패할 수 없음
- 위치: `Tests/EditMode/Core/Testing/SessionTestHooksTests.cs` IC13_SpawnAddsALiveCreature(:108/:118), IC13_SetHpChangesOnlyHp(:129/:135),
  IC13_RemoveTakesACreatureOutSilently
- 문제: Spawn 시험은 Spawn이 건드리지 않는 `LastResult.Events.Count`를, SetHp 시험은 Finish에서만 쓰이는 `World.Log.Lines`를 비교한다.
  훅이 Emit한 이벤트는 `World.PendingEvents`에 남아 보이지 않는다. 사전 리뷰의 변이 시험(Spawn·SetHp에 Emit 추가)에서도 8/8 통과했다.
- 영향: IC-13 "이벤트·리스너·쓰러짐 없음"(AC: `SetHp`·`Remove` 의미 포함)이 실제로는 시험되지 않는다.
- 수정: 각 훅 바로 뒤에 `Assert.AreEqual(0, s.World.PendingEvents.Count)`를 둔다(InternalsVisibleTo로 접근 가능).
  또는 `Submit(Command.Wait())` 뒤 결과에 CreatureSpawned/HpChanged/CreatureRemoved가 없음을 단언한다. Remove 시험에도 같은 검사를 넣는다.

### F4 (tests-unity-02) R-002 ③ "동료는 영입 순"을 시험하지 않음
- 위치: `Tests/EditMode/Core/Session/TurnEngineTests.cs:17–38` (코드 `Core/Session/TurnEngine.cs:106–110`)
- 문제: 같은 시각 시험에 동료가 하나뿐이다. Put한 동료는 언제나 Id 순으로 영입된다. NextActor를 Id 순 또는 `w.Creatures` 순으로 바꿔도
  1118개 시험이 모두 통과한다(사전 리뷰 변이로 확인).
- 영향: 이 작업이 가장 중요하다고 꼽은 동률 순서 AC(§4.2 같은 시각 순서)의 경계 사례가 빠져 있다.
- 수정: 같은 시각에 행동하는 동료 둘의 영입 순서가 Id 순서와 다르게 만든다. 예: 야생 #3을 #2보다 먼저 `World.SetSide`로 동료로 바꾼다
  (WorldTests의 기존 패턴). RecordingBrain 기록이 ally#3 → ally#2 순인지 단언한다.

## 같은 수정 패스에서 처리 권장 (low)

- **L1 (contract-02)** `TurnEngine.cs:51, :68`, `GameSession.cs:245, :280`: 런이 끝난 뒤에도 `Growth.ProcessLearnQueue`를 부른다.
  그래서 RunEnded 뒤에 MoveLearned/LearnChoiceRequired가 올 수 있다(R-027 "즉시 런 종료"). `if (!w.Run.Ended)`로 막고
  GrowthDelegationTests에 1건을 추가한다.
- **L2 (contract-04)** `GameSession.cs:71`: AutoActive에서 Submit하면 StopAuto의 AutoStopped(Interrupted)와 로그 줄이 LastResult에만 담겼다가
  덮어써져 사라진다(GameHost 관찰자도 못 봄). 이벤트를 World에 Emit하거나 결과에 합치고 AutoStop=Interrupted로 둔다.
  ARCH45_SubmitDuringTravelStopsItFirst에서 이를 단언한다.
- **L3 (correctness-02)** `GameSession.cs:199–210` RunOutsideCommand(GiveExp): 자동 행동 중 선택이 생기면 `_auto=null`만 하고
  AutoStopped(GrowthOrChoice)를 내지 않는다. 레벨업·진화만 일어나면 F-023 조건 5인데도 멈추지 않는다.
  Proceed와 같이 StopAutomation과 CheckStop을 Finish 전에 적용한다.
- **L4 (correctness-03)** `ScenarioBuilder.cs:278–288` FromNewRun(그리고 Room의 Floor(int)): db.Floors의 최대 층을 넘는 층(11, 12)을 받아들인다.
  ArgumentOutOfRangeException을 던지고 시험을 추가한다.
- **L5 (correctness-04)** `ScenarioBuilder.cs:431–440, :586–589`: Trap/Item이 벽·외곽 칸에 놓여도 받아들여진다(클래스 주석은 "방 밖 칸" 예외를
  약속함). 지형 적용 뒤 Passable을 요구하고, 계단 위 함정도 거부한다(R-020).
- **L6 (tests-unity-03 = contract-06(1))** `Tests/.../Rules/Movement/EnterSequenceTests.cs:17–44`: 물이 화상을 지우는 단계의 위치(시야·리스너 전)를
  검사하지 못한다(MovementRules.cs:234를 리스너 뒤로 옮겨도 통과). 프로브 리스너에서 `status.Removed.Count`를 기록하거나 가짜 Remove가
  StatusRemovedEvent를 내게 해서 "CreatureMoved,StatusRemoved,VisionChanged"를 단언한다.
- **L7 (tests-unity-04 = contract-06(2))** IC-13 표 행 `FromNewRun(...).FindFirst("bellcrab").Hp(1).Phase(2)`가 타는 경로
  (PutSpec.ApplyToExisting→ApplyPhase, PutSpec.cs:239/:332)를 시험하지 않는다. AC "각 표기 시험 1개 이상"을 채우지 못한다.
  가짜 IFloorBuilder로 bellcrab을 놓은 뒤 BossPhase 2, fire, 2페이즈 기술, Hp 1을 단언한다.
- **L8 (tests-unity-05)** CONV §2 위반:
  - 기대값을 명세 리터럴이 아니라 데이터나 코드에서 가져온다. ScenarioBuilderTests.cs:120 `Db.Balance.Get("lightStart")`는 500으로,
    :130 `Db.Starters[0].Id`는 "sparknut"로, LogWriterTests.cs:227 `MessageLog.Capacity`는 100으로 바꾼다.
  - 시험 이름에 명세 ID가 없다. ArrivalAndCostTests의 `ActionClock_*`는 `R002_*`로 바꾼다.
  - F003_AC01이 두 시험으로 나뉘어 있다. TestCase로 합치거나 `_Part`로 표시한다.

## 사전 리뷰 결과에 대한 판단
- 검증된 결과 18건을 모두 코드에서 다시 확인했다. 버리는 항목은 없다.
- contract-06은 tests-unity-03/04와 같은 내용이라 L6/L7로 합쳤다.
- 심각도는 사전 리뷰와 같다. medium 4건(F1–F4)은 계약 위반, 이 작업이 소유한 AC의 결함, 또는 이 작업의 최우선 항목을 검사하지 못하는 시험이라서
  CHANGES_REQUESTED의 근거로 삼는다.
- 추가 확인: TurnEngine의 시각 사건 대 행동 동률(tEvt ≤ tAct → 사건 먼저)과 ApplyAt(tEvt)이 TimePhases보다 먼저 오는 순서는 ARCH §4.2와 맞다.
  새로 찾은 결함은 없다.

## 계약 갱신 필요 (architect → INTERFACE_CONTRACTS / CODING_CONVENTION; 코드 결함 아님, 승인 가능한 편차)
1. **RuleCosts 위치 (contract-07)**: CONV §1.6은 Session 상수라고 하지만 구현은 `SpiritDepths.Core.Rules.Movement.RuleCosts`이고
   FastMovePercent=50, PercentBase=100을 더했다. Combat/Status(P05)가 Session을 볼 수 없으므로(ARCH §2.1) 이 편차가 옳다.
   CONV §1.6과 IC-09b를 갱신한다.
2. **Texts.DeathCause 시그니처 (contract-08a)**: `DeathCause(World, HpCause, Creature source, string detailId)`로 확정하고,
   Attack/Drain/Trap에서 detailId의 뜻을 IC-09c에 적는다(P05/P09가 그대로 호출함).
3. **LogWriter 침묵 집합 (contract-08b)**: 공개 `LogWriter.SilentKinds`(CreatureMoved, DoorChanged, TileChanged, VisionChanged, StatusTicked,
   GuideTriggered, LogLine)와 조건부 침묵(HpChanged Attack, Hunting/Fleeing 외 AiStateChanged, 문턱을 넘지 않은 LightChanged,
   SummonDispelled 외 CreatureRemoved)을 IC-09c/IC-05에 적는다.
4. **World BFS 버퍼 (contract-09)**: ARCH §11은 World 소유의 재사용 DistanceField를 요구하지만 IC-07(P03)에 없다. 그래서
   MovementRules.Approach(:120–122)가 호출마다 W×H 배열을 할당한다. P03 소유 후속 작업으로 `internal DistanceField World.PathBuffer`를 추가하고,
   그때까지는 DECISIONS에 기록한다.
5. **PutSpec.Phase 의미 (contract-05)**: IC-13은 "전환 효과 적용된 상태"라고 하지만 구현은 페이즈·속성·기술만 바꾼다. P10 스크립트 효과는
   P10 훅 또는 Status Put으로 넣는다고 IC-13을 갱신하거나 P10 훅을 마련한다.
6. **동작 선택·공개 추가 멤버 (contract-10)**:
   - FallbackFloorBuilder는 마지막 층에 (9,9) 계단을 두지 않는다(IC-09c "항상 (9,9)"와 다름).
   - Put의 기본 NextTime은 시작 시각이다(FEATURE_SPECS "따로 말하지 않으면 0"과 다름. Time 미지정이면 같음).
   - Start 뒤 ApplyAt(t ≤ Now)은 즉시 적용된다.
   - FromNewRun에서 Room/Seed/Starter/Floor/Time/Respawn/Spawning을 쓰면 InvalidOperationException이다.
   - 저장이 없을 때 GameHost.ContinueRun은 `Failure(Corrupt,0,"no saved run")`을 돌려주고, Persistence=null이면 예외다.
   - 공개로 추가된 멤버: LogWriter.SilentKinds, Texts.LightOut/Unknown/ItemName, Profile.WinsOf/RecentCapacity와 public 생성자,
     Settings.Default/DefaultVolume/MaxVolume와 public 생성자, RunRecord public 생성자, FallbackFloorBuilder.RoomSize.
   - StopAuto와 거부 로그 줄은 World.Log에 넣지 않는다(지문 불변).
   이 항목들을 IC-09c/IC-13/IC-14a에 적는다.

## 체크리스트
1. 명세·AC: 대부분 충족. F1(IC-13 검증), F2(F-024 AC-05), L7(표기별 시험)이 미흡하다.
2. 규약: Core에 UnityEngine 없음, 네임스페이스·의존 방향 준수. 시험 규약 위반은 L8.
3. 모듈 경계: 지켜짐(RuleCosts 편차는 정당함 → 계약 갱신).
4. null·무효 상태: 대체로 처리됨. 런 종료 뒤 학습 큐(L1)와 자동 행동 상태 누락(L2/L3)이 남아 있다.
5. 성능: Approach가 호출마다 할당한다(계약 갱신 4). 예산 위반을 측정하지는 않았다.
6. 불필요한 추상화나 중복: 없음.
7. 기존 기능 파손: 기존 파일 변경 없음. 1118/1118 통과.
8. 시험 충분성: F3, F4, L6, L7 부족.

## 상태
FIX_REQUIRED (review=fail). 수정 후 재리뷰한다. 그 뒤 qa → unity-compile/unity-editmode CI 순서로 진행한다.
