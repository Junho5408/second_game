# 리뷰: SPIRITDEPTHS-022 계약 동기화 3 (P04 구현 → IC-05·09b·09c·13·14a, CONV §1.6)

- 결과: **APPROVED_WITH_WARNINGS**
- 기준 커밋: 822dbb0 → 검토 커밋 7e5730f (문서), 1bf49a4 (상태)
- 대조한 코드 (읽기 전용, 병합 전 P04): `.claude/worktrees/agent-ab4fc1d298af92a24` @ 649f5e2
  `Core/Rules/Movement/{RuleCosts,ActionClock,MovementRules}.cs`, `Core/Session/{Texts,LogWriter,CreatureNames,StepResult,GameSession,FallbackFloorBuilder,GameHost,Profile,Settings,RunRecord,FloorTransition}.cs`, `Core/Testing/{ScenarioBuilder,PutSpec,SessionTestHooks}.cs`

## 실행한 검사
- `check_scope.py SpiritDepths SPIRITDEPTHS-022` → OK (변경: CODING_CONVENTION.md, INTERFACE_CONTRACTS.md, 자기 작업 파일만)
- `verify_core.sh SpiritDepths` → PASS (969/969; 이 브랜치에는 P04 코드가 아직 없음 — 문서 작업이라 영향 없음)
- `check_meta.py Games/SpiritDepths/Unity` → OK
- `task.py validate SpiritDepths` → OK (22 tasks)

## 리뷰 006 "계약 갱신 필요" 1~7 대조

| # | 항목 | 문서 위치 | 코드 대조 | 판정 |
|---|---|---|---|---|
| 1 | RuleCosts 위치·상수 | CONV §1.6, IC-09b `RuleCosts` | `Rules/Movement/RuleCosts.cs` 상수 13개 값·이름 일치. `ActionClock.Spend` 공식(speed%×status%/(PercentBase²)), 예외 4종(ArgNull w·c, AOORE baseQuarters<0, IOE status<0, IOE 비정수) 일치. `Wait = Spend(RuleCosts.Wait, ActionKind.Wait)` 일치 | 충족 |
| 2 | `Texts.DeathCause(World, HpCause, Creature, string)` + detailId 뜻 | IC-09c 시그니처 + 인자 표 | `Texts.cs:61-81` switch와 표 5행이 정확히 대응(Attack·Drain → "종 · 기술", Burn → burn 이름/Unknown, Light → LightOut, Trap → 함정 이름/Unknown, 그 밖 → source 종/Unknown) | 충족 |
| 3 | SilentKinds·조건부 침묵·CreatureNames·Describe | IC-05 LogLine 행, IC-09c "로그 침묵 규칙"·"생물 이름" | `LogWriter.cs:23-32` 7종 일치. `return null` 6곳(106·124·149·159·301·367)이 문서 조건 5개 + SilentKinds와 1:1. `CreatureNames.Take/Copy/TryGet/After` 시그니처·After 4가지 갱신 일치. 공개 Describe 대체 경로(World → 같은 단계 Fainted/Spawned → "누군가", `LogWriter.cs:420-433`) 일치 | 충족 |
| 4 | World BFS 버퍼 | IC-09b "BFS 버퍼(미해결)" | `MovementRules.cs:121` Approach, `:150` PlaceArrivals 할당 확인. P03 후속 + DECISIONS 기록으로 넘김 | 충족 (아래 I-2) |
| 5 | PutSpec.Phase 의미 | IC-13 `Phase` 주석 | `PutSpec.ApplyPhase` (332-340): 페이즈·속성·기술만, 비보스 IOE. 스크립트 효과는 `.Status`/P10 훅으로 | 충족 |
| 6 | 동작 선택·공개 추가 멤버 | IC-09c `FallbackFloorBuilder`, IC-13 `Put`·`ApplyAt`·`FromNewRun`·검증 규칙, IC-14a | 마지막 층 계단 없음(`floor < lastFloor`), Put 기본 NextTime=시작 시각, Start 뒤 ApplyAt(t≤Now) 즉시(`GameSession.cs:153`), FromNewRun 금지 목록 = `RoomOnly` 호출 7곳 + RoomKnown(Room 경유) 일치, 함정 IsFloorLike·아이템 Passable(`ScenarioBuilder.cs:438,445`), Floor/FromNewRun 최대 층 AOORE(158,283), ContinueRun "no saved run"(GameHost.cs:113), Persistence null 대입 ArgNull(64). 공개 멤버 LightOut·Unknown·ItemName·SilentKinds·Profile(ctor·RecentCapacity·WinsOf·Settings internal set)·Settings(ctor·Default·DefaultVolume·MaxVolume)·RunRecord ctor·RoomSize 모두 시그니처 일치. 거부·StopAuto·중단 줄이 World.Log에 안 들어감(`Finish` 320행만 w.Log.Add) 일치 | 충족 (W1 참고) |
| 7 | Submit 중 자동 행동 중단 / AutoStop 뜻 | IC-09c `StepResult` 주석 + "StepResult.Events 구성" 표 | `GameSession.Submit/Rejected/Finish/TakeInterrupted`(72-89, 248-257, 308-335)를 표 5행과 대조: 거부·중단+거부 `[AutoStopped, CommandRejected, Line(중단), Line(거부)]`·State AwaitingCommand·AutoStop Interrupted, 받아들여짐+중단 `[AutoStopped, 단계…, Line(중단), Line(단계)…]`·`autoStop ?? interrupted`, StopAuto LastResult 모두 일치. `Combine` 의미 일치. "자동 행동 진행 여부 = State" 명시 | 충족 |

## 다른 계약 의미 변경 여부 (git diff 822dbb0..7e5730f)
의미가 바뀐 곳은 모두 위 1~7 또는 코드와 같은 보충(예외 조건·null 처리 주석, `Approach`의 goalHasBlockingCreature 정의, `RunAuto`/`Continue(NoStep)`/`NewRun` 예외)이다. 각각 코드와 대조해 일치했다. `StopAuto`의 옛 문구 "상태 변화 없음"이 "World 변화 없음, State = AwaitingCommand"로 바뀐 것은 코드(126-128행)와 ARCHITECTURE §5(203행 "입력 → StopAuto")에 맞는 정정이다. ARCHITECTURE·DATA_STRUCTURE·design 문서와 모순되는 곳은 찾지 못했다(`CommandRejected`·`StopAuto`·`AutoStop` 검색). 범위 밖 파일 변경 없음.

## 발견 사항

### W1 (경고) — IC-13 "ScenarioBuilder 검증 규칙"이 일부 예외의 발생 시점을 Build로 잘못 적음
- 위치: `Docs/tech/INTERFACE_CONTRACTS.md` IC-13 "`ScenarioBuilder` 검증 규칙" 첫 항목 "Build/BuildWithoutStart에서 `InvalidOperationException`: … `Modify`/`FindFirst`/`MoveCreature`의 대상 없음".
- 문제: 코드에서 이 세 경우(그리고 `MoveHero`의 주인공 없음)는 **호출 즉시** 던진다 — `ScenarioBuilder.cs:300`(Modify), `:324`(FindFirst), `:334`(MoveHero), `:348`(MoveCreature). 예외 타입은 맞다. 또 `Phase(n)`이 보스 페이즈 수를 넘으면 Build에서 `ArgumentOutOfRangeException`(`PutSpec.cs:336`)인데 목록에 없다. (`Room(w<1)`, `Time(<0)`, `Light(<0)`, `Item/Bag count<1`의 즉시 AOORE도 빠졌지만 리뷰 006 요청 범위 밖이라 참고만.)
- 영향: 낮음. 일반 시험 작성자는 빌더를 구성 도구로만 쓴다. ScenarioBuilder 자체의 검증을 시험하는 사람이 `Assert.Throws(() => b.Build())`를 쓰면 예외가 그 전 줄에서 나서 시험이 틀린다. 이 시험들은 P04에 이미 있으므로 다음 구현 작업을 막지는 않는다.
- 권장: 다음 계약 동기화 때 이 항목을 "즉시 예외" 목록으로 옮기고(`Modify`·`FindFirst`·`MoveHero`·`MoveCreature` 대상 없음 → 호출 시 IOE) `Phase` 페이즈 수 초과 → Build에서 AOORE를 추가한다. 별도 작업은 필요 없다.

### W2 (경고, 의도적으로 열어 둔 사항) — `Texts.DeathCause` 호출 경로 미결 (구현자 미결 1)
- 위치: IC-09c "**호출 경로 미결**" 단락. 근거는 ARCHITECTURE §2.1 표: `Rules/Combat`(P05)·`Rules/Survival`·`Rules/Traps`(P09)의 의존 열에 Session이 없다. `Texts`는 `SpiritDepths.Core.Session`에 있다.
- 평가: 이 작업에서 **해결하지 않고 표시한 것이 맞다**. 이 작업의 범위는 "구현이 정답"인 동기화이고, 해결하려면 모듈 경계(ARCH §2.1)나 RunState/DS 중 하나를 바꾸는 architect 결정이 필요하다. 문서는 시그니처·인자 의미를 확정하고, 결정 전에 P05/P09가 `using SpiritDepths.Core.Session`을 추가하지 말라고 명시해 임시 우회를 막았다. 표시 방식은 적절하다.
- 영향: **P05를 보내기 전에 막는 문제다.** P05의 Combat 쓰러짐 처리는 R-027 사인(`RunState.DeathCause`, IC-08 790행)을 써야 하는데, 현재 계약대로는 부를 수 없다. 개발자가 짐작으로 정하게 된다(using 추가, 문구 복제, 사인 미기록).
- 권장(Orchestrator): P05 구현 작업을 보내기 전에 architect 결정 작업을 하나 만든다. 선택지 예: (a) 사인 포매터(`DeathCause`, `LightOut`, `Unknown`)를 규칙 모듈이 볼 수 있는 하위 모듈(예: State 또는 Rules/Stats 쪽)로 옮기고 `Session.Texts`는 전달만 하게 한다(공개 API 위치 변경 → P04 수정 작업이 따름). (b) 규칙은 원자료(HpCause, 출처 종 Id, detailId)만 RunState에 남기고, 문자열은 Session/P10 기록 시점에 만든다(DS·세이브 영향 검토 필요. 출처 `Creature`는 그때 없을 수 있으므로 종 Id로 넘겨야 함). (c) RuleSet 슬롯/위임으로 주입한다. 결정 결과는 DECISIONS에 기록한다.

### I-1 (참고) — 문서화된 internal 멤버
IC-09c에 internal `CreatureNames`와 internal `Describe` 오버로드, `StepResult.Combine`을 적었다. 리뷰 006 3번이 요청한 것이고 "세션 전용"이라고 표시되어 있어 문제없다.

### I-2 (참고) — DECISIONS 미기록
IC-09b가 BFS 버퍼 편차를 "DECISIONS에 기록한다(Orchestrator)"라고 넘겼는데, 현재 `Docs/DECISIONS.md`에는 PathBuffer/contract-09 항목이 없다. Orchestrator가 P04 병합 때 함께 기록하고 P03 후속 작업을 만들 것.

## 체크리스트
1. 명세·AC: 1~7 모두 정확한 시그니처·의미로 기록됨. 위 표처럼 코드와 줄 단위로 대조함.
2. 규약: 문서 작업. CONV §1.6의 리터럴 예외(`RuleCosts`·`RuleOrder`)와 새 위치가 서로 맞음.
3. 모듈 경계: RuleCosts를 Movement에 두는 근거가 ARCH §2.1과 일치한다. DeathCause 경계 문제는 W2로 표시함.
4. null·무효 상태: 새로 적은 예외 조건은 모두 코드와 일치함(W1의 발생 시점만 예외).
5. 성능: BFS 할당을 계약에 명시함(I-2).
6. 중복·불필요한 추상화: 없음. 같은 문장이 IC-09c와 IC-05에 겹치지 않도록 IC-05에서 IC-09c를 가리키게 함.
7. 기존 기능 파손: 다른 계약의 의미 변경 없음. ARCH·DS·design과 모순 없음.
8. 시험: 해당 없음(문서).
9. 다음 작업이 짐작 없이 구현 가능한가: P04 관련 계약은 가능하다. P05/P09의 사인 호출 경로는 짐작이 필요하지만, 이 작업 범위 밖의 열린 결정으로 명시되어 있다(W2). Orchestrator는 P05 전에 결정해야 한다.

## 상태
APPROVED_WITH_WARNINGS → COMPLETED (verification = review만). W1은 다음 계약 동기화 때 반영한다. W2는 P05 배정 전에 architect 결정 작업으로 처리한다.
