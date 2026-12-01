# SpiritDepths 시스템 구조

> 담당: architect · 기준 태스크: SPIRITDEPTHS-002 · 입력: `Docs/design/` 4종(SPIRITDEPTHS-001 승인본), `Docs/REFERENCE_SPD.md`("따라 하지 않을 것"),
> `Docs/DECISIONS.md`, 리뷰 `Reports/review/SPIRITDEPTHS-001.md`의 넘긴 경고 C-01~C-07.
> 함께 읽을 문서: `INTERFACE_CONTRACTS.md`(C# 시그니처, IC-xx), `DATA_STRUCTURE.md`(JSON·세이브·월드 상태, DS-xx), `CODING_CONVENTION.md`.
> 이 문서의 결정은 AD-xx로 번호를 붙였다(§13). Orchestrator가 `Docs/DECISIONS.md`에 옮겨 적는다.

## 0. 요약

- **Core**(`SpiritDepths.Core`, 엔진 없음)가 게임 전부를 판정한다. 명령 하나를 받으면 **주인공의 다음 입력이 필요할 때까지 동기식으로 진행**하고, 그동안 일어난 일을 **순서 있는 이벤트 목록**으로 돌려준다. 스레드·전역 가변 상태·`UnityEngine` 없음.
- 모든 상태는 `World` 객체 하나에 있다. 굴림은 R-001의 네 흐름(층 생성·진행·런 준비·장식)으로 나뉜 **PCG32** 흐름에서만 나온다. 시각은 0.25 단위 정수(`GameTime`)다.
- **Runtime**(`SpiritDepths.Runtime`)은 입력을 명령으로 바꿔 넘기고, 받은 이벤트를 **재생만** 한다. 연출 시간·트윈·소리는 규칙 결과에 영향이 없다. 재생이 끝나면 `World`를 읽어 화면을 맞춘다.
- 수치는 JSON(ID 키, `Data/Resources/Content/`), 행동(기술 효과·아이템 효과·상태·AI·방 페인터·보스 스크립트)은 ID로 등록하는 C# 클래스다. `ContentValidator`가 데이터와 등록을 시험에서 검사한다.
- 세이브는 Core가 만드는 **정식(canonical) JSON**(버전 1, 다른 버전 거부)이다. 같은 상태면 같은 문자열이므로 이 문자열이 결정성 시험의 "상태 지문"이다.
- FEATURE_SPECS "공통 표기"(`Room`/`Put`/`Roll`/…)는 Core의 `ScenarioBuilder`(IC-13)로 그대로 옮겨 쓰며, 모든 [Core]·[Sim] AC는 dotnet(`Core.Tests`)과 Unity EditMode 양쪽에서 도는 NUnit 시험이 된다(무거운 [Sim]은 dotnet 전용).
- 구현은 15개 작업으로 나눈다(§14). Core 뼈대는 직렬, 생성·전투·Runtime·콘텐츠는 범위가 겹치지 않게 병렬.

## 1. 설계 원칙 — SPD에서 "따라 하지 않을 것"의 대응

| SPD 약점 (`REFERENCE_SPD.md`) | 우리 구조 | 위치 |
|---|---|---|
| 규칙 코드가 스프라이트를 부르고 판정 시점이 화면에 따라 달라짐 | Core는 즉시 판정 후 `GameEvent`만 쌓는다. Runtime은 재생만 하고 Core를 바꾸지 않는다 | §4, §5, IC-05 |
| 로직 스레드 + wait/notify | `GameSession.Submit(cmd)`가 동기식으로 "입력이 필요할 때까지" 진행. Travel·Rest는 한 걸음씩 `Continue()` | §4 |
| 전역 static(`Dungeon.hero`) | 모든 상태는 `World` 인스턴스. Core에 static 가변 필드 금지(CODING_CONVENTION). 시험마다 격리된 월드 | IC-07 |
| 특성 효과가 586곳 `if (hasTalent)` | 능력치는 단계별 수정자(`IStatModifierSource`), 상태는 `IStatusBehaviour`, 피해·이동·쓰러짐은 순서 있는 리스너 목록(`RuleSet`) | §3.2, IC-08 |
| 수치 하드코딩, 순서로 맞물린 확률표 | 수치는 JSON(ID 키, 배열 순서가 곧 덱 순서), 행동은 ID 등록 C# 클래스 + `ContentValidator` | §7, DS-1~DS-16 |
| 옛 세이브 거부, 테스트 0개 | 세이브에 버전 필드(v1은 다른 버전 거부 — 기획 결정, 마이그레이션 자리는 `SaveCodec`에 둠), Core 단위 시험 + 대량 시뮬레이션 | §8, §10 |

## 2. 모듈 지도

### 2.1 Core (`Unity/Assets/Game/Core/`, 어셈블리 `SpiritDepths.Core`, `noEngineReferences: true`)

네임스페이스 = 폴더(`SpiritDepths.Core.<폴더 경로를 점으로>`). 작업 번호는 §14.

| 폴더 / 네임스페이스 | 책임 | 의존(using 허용) | 작업 |
|---|---|---|---|
| (루트) `SpiritDepths.Core` | `GameInfo`(이름·버전) | — | 기존 |
| `Util/` | `GameTime`, `Pos`, `Dir`, `Pcg32`, `RngStream`, `Seeds`, `Deck`, `IntMath` | — | P01 |
| `Json/` | 자체 JSON 읽기·쓰기(`JsonValue`, `JsonReader`, `JsonWriter`) | Util | P01 |
| `Content/` | 정의 클래스(`SpeciesDef`…), `ContentDb`, `ContentLoader`, `ContentValidator`, `ElementChart` | Util, Json | P01 |
| `Commands/` | `Command`, `CommandKind`, `RejectReason`, `TargetRef`, `ChoiceRef`, `PartyMode` | Util | P01 |
| `Events/` | `GameEvent`와 모든 이벤트 클래스, `EventKind` | Util, Commands | P01 |
| `Map/` | `Tile`, `Grid`, 시야(대칭 섀도캐스팅), `DistanceField`(8방향 BFS), `StraightLine`, `StepPlanner`(한 칸 다가가기) | Util | P03 |
| `World/` | 상태 모델(`World`, `Creature`, `Party`, `Bag`, `FloorState`, `GenState`, `PendingState`, …), `RuleSet`과 확장 인터페이스, `WorldJson`(상태 → 정식 JSON = 지문) | Util, Json, Content, Commands, Events, Map | P03 |
| `Rules/Stats/` | R-005 능력치 단계 계산 | World, Content, Map | P03 |
| `Rules/Movement/` | `Move`·자리 바꾸기·문·풀·물, 이동 정책(C-05), 도착 배치(R-019) | World, Map, Rules/Stats | P04 |
| `Session/` | `GameSession`(명령 → 진행 → 이벤트), 턴 엔진, 명령 분배·거부 우선순위, Travel/Rest 자동 행동, `LogWriter`(한국어 로그), `RuleSetFactory`, `GameHost`(런·세이브·기록 창구 골격), `ISaveStore` | 위 전부 + Rules/Movement | P04 |
| `Testing/` | `ScenarioBuilder`(시험 구성 API), `SessionTestHooks` | Session, World, Map, Content, Rules/Stats, Rules/Movement | P04 |
| `Rules/Combat/` | 명중·피해·상성·쓰러짐 처리·회복, `UseMove` 명령 | World, Map, Rules/Stats, Rules/Movement (상태·기술 효과는 `RuleSet`으로) | P05 |
| `Rules/Status/` | 상태 11종 행동(`IStatusBehaviour`), 적용·다시 적용·면역·틱·만료, 강제 기다리기, 비용 배율 | World, Rules/Stats, Rules/Movement, Rules/Combat | P05 |
| `Rules/Moves/` | 기술 모양별 대상 판정, 효과 등록(`status`·`selfStatus`·`healPct`·`drain`) | World, Map, Rules/Combat, Rules/Status | P05 |
| `Ai/` | 야생 AI(R-017), 동료 AI·파티 명령(R-016), 행동 선택 점수(R-018), 보스 두뇌(R-017 보스 줄) | World, Map, Rules/* (P05까지) | P06 |
| `Gen/` | 런 준비(미확인 이름·등잔 층·덱 초기화), 일반 층 3단계 생성·제약 검사·다시 생성, 방 페인터 등록, 보스 지도, 출현 덱·재출현 | World, Map, Content, Rules/Stats | P07 |
| `Rules/Growth/` | 경험치·레벨업·배우기 대기 큐·진화 | World, Rules/Stats | P08 |
| `Rules/Recruit/` | 영입 확률·성공 처리·보내기 | World, Rules/Stats, Rules/Status | P08 |
| `Rules/Inventory/` | 가방 명령(`PickUp`·`Drop`·`UseItem` 분배·`ChooseItemTarget`), 식별, 리본 효과 | World, Rules/Recruit | P08 |
| `Rules/Items/` | 이슬·부적·열매·매듭 효과, `Throw`·`Equip`·`Unequip`, 드롭 굴림, 되살림 등잔 | World, Map, Rules/* (P08까지), Ai | P09 |
| `Rules/Survival/` | 빛 게이지, 자연 회복, 샘터 | World, Rules/Combat, Rules/Status | P09 |
| `Rules/Traps/` | 함정 4종 발동, 수동 발견, `Search`, 비밀 문 | World, Map, Rules/* (P08까지), Ai | P09 |
| `Rules/Boss/` | 보스 스크립트(페이즈·강제 소환·보상·승리), `summon` 기술 효과 | World, Map, Rules/*, Ai, Gen | P10 |
| `Save/` | `SaveCodec`(버전 머리 + `WorldJson` 본문, `WorldDecoder`로 복원), `ProfileCodec`, 기록 갱신(`RecordKeeper`), 호스트 저장 설치 | World, Session, Json, Content, Map | P10 |
| `Query/` | 정보 보기(F-020), 자동 조준 후보(F-022) | World, Map, Rules/*, Ai | P11 |
| `Guides/` | 상황 가이드 G01~G12 판정(F-021) | Session, World, Query | P11 |
| `Bot/` | 기준 봇(§13.2), `BotRunner`, 밸런스 지표 집계(§13.1) | Session, Query, World, Map, Rules/*, Ai | P11 |
| `Media/` | 픽셀아트 JSON 해석·검증, 소리 레시피 합성(PCM float 배열). **규칙 모듈은 참조 금지**(Runtime 전용 자료 해석기) | Util, Json | P12 |

### 2.2 Runtime (`Unity/Assets/Game/Scripts/`, 어셈블리 `SpiritDepths.Runtime`)

| 폴더 / 네임스페이스 | 책임 | 작업 |
|---|---|---|
| `Bootstrap.cs` (`SpiritDepths.Runtime`) | 템플릿 진입점. `GameApp`을 루트에 붙이는 한 줄만 추가 | P12 |
| `Systems/` (`.Systems`) | `GameApp`(유일한 `Update`), `AppContext`, `ContentBoot`(Resources → `ContentDb`), `FileSaveStore`, `InputReader`/`InputFrame`, `SoundBoard`(합성 → `AudioClip`), `SpriteBank`(픽셀아트 → `Sprite`), `WindowHost`(창 등록·입력 층) | P12 |
| `Gameplay/` (`.Gameplay`) | `BoardView`(지형 텍스처·생물·아이템), `EventPlayer`(이벤트 재생·빨리 감기), `CameraRig`, `InputMapper`(키 → 명령, F-024 표), 피해 숫자·탄 연출 | P12 |
| `UI/Kit/`, `UI/Screens/`, `UI/Hud/` (`.UI`) | UI Toolkit 루트(코드 생성 `PanelSettings`·한글 글꼴), 타이틀·스타터 선택·결과·HUD·로그 | P14 |
| `UI/Windows/`, `UI/Cursor/`, `UI/Info/`, `UI/Menus/` (`.UI`) | 가방·행동 메뉴·파티 창·선택 모달·보내기 확인·Esc 메뉴·설정·조준/던지기 커서·정보 패널·가이드 알림·보스 HP 막대 | P15 |

데이터·아트·소리 파일(content-designer): `Data/Resources/Content/*.json`(P02), `Art/Resources/Art/*.json`, `Audio/Resources/Audio/*.json`(P13).

## 3. 의존 방향과 확장 지점

### 3.1 방향 (화살표 = "참조한다", 순환 없음)

```
Util ◀─ Json ◀─ Content ◀──────────────┐
  ▲       ▲                            │
  ├─ Commands ◀─ Events ◀──────────────┤
  └─ Map ◀────────────────────────── World (+RuleSet 인터페이스)
                                       ▲
                Rules/Stats ───────────┤
                Rules/Movement ────────┤
                Session ◀── Testing    │   Session은 Rules/Movement·Stats만 직접 참조하고,
                   ▲                   │   나머지 규칙은 RuleSet(인터페이스·리스너)으로만 부른다.
     Rules/Combat·Status·Moves ────────┤
     Ai ───────────────────────────────┤   (뒤 작업 모듈은 앞 작업 모듈의 공개 클래스를 직접 써도 된다:
     Gen ──────────────────────────────┤    Ai → Rules/Combat, Items → Rules/Growth …)
     Rules/Growth·Recruit·Inventory ───┤
     Rules/Items·Survival·Traps ───────┤
     Rules/Boss ───────────────────────┤
     Save ◀─ (Session.GameHost가 인터페이스로 호출)
     Query ◀─ Guides, Bot
Media ─▶ Util, Json (다른 Core 모듈과 무관)

Runtime ─▶ Core (Session, World, Query, Media, Commands, Events, Content)
Tests/EditMode/Core ─▶ Core 전부 (UnityEngine 금지)
Tests/PlayMode ─▶ Runtime, Core
```

### 3.2 왜 `RuleSet`인가 (작업 순서와 의존 방향을 맞추는 방법)

턴 엔진(P04)은 전투(P05)·AI(P06)·생성(P07)·아이템(P09)보다 먼저 만들어지지만 그것들을 불러야 한다. 그래서 **앞 모듈이 뒤 모듈을 부르는 곳만** `World/RuleSet`의 인터페이스·리스너 목록으로 연다(IC-08).
뒤 모듈은 자기 폴더의 **설치 파일**(`<모듈>Install.cs`)에서 `RuleSetFactory`의 partial 메서드를 구현해 자기를 끼운다. 설치 파일은 물리적으로 그 모듈 폴더에 있지만 네임스페이스는 `SpiritDepths.Core.Session`이다(CODING_CONVENTION의 유일한 예외). 이렇게 하면

- 어떤 작업도 다른 작업의 파일을 고치지 않는다(범위가 겹치지 않음).
- 어느 단계에서도 컴파일된다(구현 없는 partial void 메서드는 호출째 사라짐).
- 아직 없는 모듈은 `RuleSet`의 빈 기본값(Null 구현)으로 돈다: AI 없음 → 야생은 기다리기, 생성 없음 → `FallbackFloorBuilder`의 빈 방, 회복·빛 없음 등.

열리는 지점(전부 IC-08): `ICombatRules`(이동 중 부딪힘 공격·피해 입구), `IStatusRules`(차례 시작 강제 기다리기·비용 배율·상태 적용 입구), `IFloorBuilder`(런 준비·층 생성), `IAiBrain`(두뇌 ID별), `IReviver`(되살림 등잔), 순서 있는 목록 `TimePhases`·`StatSources`·`MovementListeners`·`DamageListeners`·`KillRewards`, 등록표 `CommandHandlers`·`MoveEffects`·`ItemEffects`, 호스트 쪽 `IRunPersistence`·`IStepObserver`(GameHost).
그 밖의 ID 등록(상태 행동·방 페인터·함정·보스 스크립트)은 각 모듈 안의 등록표이고, 모듈이 `RuleSet.SubCatalogs`에 넣으면 `RuleSet` 자체(`IBehaviourCatalog` 구현)가 검증기에 알린다.

**행동 객체는 상태가 없다**(모든 상태는 `World`). 그래서 `RuleSet`은 한 번 만들고 `Freeze()`한 뒤 여러 세션이 공유해도 된다(병렬 시뮬레이션 안전).

## 4. 시뮬레이션 루프

### 4.1 명령 → 진행 → 이벤트

```
Runtime/봇/시험 ──Submit(cmd)──▶ GameHost ──▶ GameSession
                                               1. 공통 거부: RunEnded → LearnPending → ItemChoicePending (R-029)
                                               2. 명령 처리기(RuleSet.CommandHandlers[kind]).Validate → 거부면 상태·시각 불변, CommandRejected
                                               3. Execute: 주인공 행동(시각 소비) 또는 시각 0 명령
                                               4. 배우기 대기 큐 처리(§4.4) → 대기면 멈춤
                                               5. TurnEngine.Advance(): 주인공 입력이 필요해질 때까지 진행
                                               6. LogWriter: 이번 단계 이벤트 → 한국어 로그 줄(LogLine 이벤트 + World.Log)
                                    ◀── StepResult{Accepted, Reject, Events[], State}
                       GameHost: 관찰자(자동 저장·런 종료 기록·가이드)가 이벤트를 덧붙임
```

- `SessionState` = `AwaitingCommand` | `AwaitingLearnChoice` | `AwaitingItemChoice` | `AutoActive`(Travel/Rest 진행 중 → `Continue()`) | `RunEnded`.
- 이벤트에는 발생 시각과 "그 뒤 값"(`HpAfter` 등)이 들어 있어 Runtime이 단계 중간 상태를 그릴 수 있다. 최종 상태는 언제나 `World`다.

### 4.2 턴 엔진 (R-002)

```
Advance():
  loop
    if Run.Ended → return RunEnded
    if Pending(learn/item) → return Awaiting…
    tEvt = 다음 시각 사건 시각 = min( TimeEventsDoneAt 보다 큰 정수 시각,
                                     TimePhases[*].NextTime(> TimeEventsDoneAt)   // 정수 아닌 상태 틱
                                     시험 훅 ApplyAt 시각 )
    tAct = min(모든 생물의 NextTime)
    if tEvt <= tAct:
        Now = tEvt; 시험 훅 ApplyAt(tEvt) → TimePhases 순서대로 Run(tEvt)   // ① (a)상태 틱·만료 (b)자연 회복 (c)빛 (d)재출현
        TimeEventsDoneAt = tEvt                                               //   주인공이 쓰러져 런이 끝나면 즉시 중단
        배우기 대기 큐 처리(그을음 등으로 야생이 쓰러진 경우) → 대기면 return; continue
    Now = tAct
    actor = 주인공(NextTime==Now) ▸ 동료(영입 순) ▸ 야생(Id 오름차순 = 생성 순)
    if actor.IsHero:
        if StatusRules.ConsumeForcedWait(hero) → continue                    // 멍함·꾸벅잠: 1 감소 + 기다리기 비용까지 처리됨
        if Automation 진행 중 → return AutoActive (Session.Continue가 다음 걸음)
        return AwaitingCommand
    else:
        if !StatusRules.ConsumeForcedWait(actor):
            RuleSet.Brains[actor.BrainId].TakeTurn(world, actor)            // 두뇌가 반드시 시각을 쓴다 (없으면 기다리기)
        배우기 대기 큐 처리(이 행동으로 야생이 쓰러진 경우) → 대기면 return
```

- 시작 시각(새 런 0, 시험 `Time(t)`)의 시각 사건은 이미 처리된 것으로 본다(`TimeEventsDoneAt = 시작 시각`). 그래서 시각 0에 자연 회복이 일어나지 않는다(F-016 AC-03). (AD-19)
- 같은 시각에 생긴 생물(재출현·소환·층 생성)은 `NextTime = t + 1.0`이므로 그 시각에 행동하지 않는다(R-002).
- `Descend`는 시각 0이고 주인공의 `NextTime`을 바꾸지 않으므로, 도착 직후 바로 주인공 차례다. 그래서 **`FloorEntered`는 언제나 그 단계의 마지막 규칙 이벤트**다(로그·가이드 이벤트 제외).
- 행동 비용 = 기본 비용 × 배율(빠른 종 이동 50%, `IStatusRules.CostPercent`: 신속 50%·둔화 200%, 곱). 모두 0.25의 정수배(AD-02).

### 4.3 피해·쓰러짐 처리 순서

- 피해의 단일 입구 = `ICombatRules.ApplyDamage(world, target, amount, cause, source, deferFaint)`.
  1. HP 감소, `HpChanged` 이벤트.
  2. `DamageListeners`를 `Order` 순으로: 꾸벅잠 제거(P05, 100) → 야생 깨어남·쫓음·마지막 본 칸·특성 도망(P06, 200) → 보스 페이즈 전환(P10, 300, HP > 0일 때만).
  3. HP 0이면: 공격 행동 중(`deferFaint`)이면 목록에 모아 두고 **모든 대상의 ①~③이 끝난 뒤 대상 순서대로** 처리(R-008). 시각 사건·함정·빛 피해는 즉시 처리.
- 쓰러짐 처리(`ResolveFaint`, P05): 주인공 → `IReviver.TryRevive`(P09 등잔) 실패 시 `Run.End(Defeat, 사인)`. 동료 → 파티 제거, 매듭을 그 칸에. 야생 → 보스면 `IBossRules.OnDefeated`(P10), 아니면 소환물 제외하고 `KillRewards` 순서(경험치 P08 → 드롭 굴림 P09).
- 기술 대상마다 ① 명중 d100 → ② V → 피해 → 리스너 → ③ 효과 d100(살아 있을 때). 보스 2페이즈 전환이 ②의 리스너에서 일어난 뒤 ③이 굴려진다(벼락종게 상태 제거 후 새 효과 적용 가능).

### 4.4 선택 대기

- **기술 배우기**(R-013): 레벨업은 그 자리에서 끝까지 처리하고(능력치·진화 포함), 배울 기술은 `PendingState.LearnQueue`에 (파티원, 기술) 순서대로 쌓는다. 행동 하나가 끝나 다음 행동자에게 넘어가기 전에 큐를 앞에서부터 처리한다: 이미 앎 → 건너뜀, 빈 슬롯 → 자동 배움, 가득 → **대기**(멈춤). `LearnChoice`가 오면 이어서 처리한다. 대기 중 시각이 흐르지 않는다. (AD-16 — 결과는 "레벨마다 즉시 처리"와 같고, 진화 이벤트가 배우기 이벤트보다 먼저 기록되는 것만 다르다.)
- **아이템 대상**(R-022): `UseItem(부적)`이 부적을 소비·식별하고 후보 ≥ 2면 `PendingState.ItemChoice`를 만들고 멈춘다. 주인공의 다음 행동 시각은 읽을 때 이미 늘어 있다.
- 두 대기는 저장·복원된다(DS-20).

### 4.5 자동 행동 (Travel / Rest, R-010·R-019·F-023)

- `Submit(Travel(cell))`: 시작 검사(기억에 없음·경로 없음 → `NoPath`) 뒤 **첫 걸음**을 실행하고 진행한다. 멈출 조건이 없으면 상태 `AutoActive`. Runtime은 이벤트 재생이 끝나면 `Continue()`로 다음 걸음을, 아무 키·클릭이 들어오면 `StopAuto()`를 부른다. 봇·시험은 `RunAuto()`(멈출 때까지 `Continue`).
- 멈춤 조건 1~7은 **이번 걸음의 이벤트와 시야**만으로 판정한다(`CreatureSpawned`·시야 집합, `HpChanged`(파티·감소), `StatusApplied`(파티·나쁨), `LightChanged`(경계), `LearnChoiceRequired`·`ItemChoiceRequired`·`Evolved`·`LeveledUp`·`CreatureFainted`(동료), `TrapRevealed`·`TrapTriggered`, 다음 걸음 후보 없음). 그래서 P04가 만든 자동 행동이 뒤 모듈의 기능에도 그대로 맞는다.
- 자동 행동 상태는 저장하지 않는다. 저장 직전 `StopAuto()`(Runtime의 저장 경로가 먼저 부름).

## 5. 이벤트 흐름과 Runtime 재생

- Core는 `StepResult.Events`(시간순)를 돌려주고 끝. Runtime `EventPlayer`가 이벤트마다 연출 길이(CONTENT §14: 이동 0.12초/빠름 0.06초, 공격 0.2초, 그 밖 0~0.15초)를 정해 재생한다. 같은 단계 안의 연속된 비주인공 `CreatureMoved`는 함께 재생한다.
- 피해 숫자는 `AttackResolved`의 타격 시점(공격 연출의 60% 지점)에 띄운다(SPD "연출 동기화"만 가져옴).
- **입력이 오면**(F-024 AC-04): 남은 연출을 즉시 끝내고(`FinishAll`) 그 입력을 다음 명령으로 처리한다. 자동 행동 중이면 `StopAuto()`만 한다(F-023 AC-09).
- 재생이 끝나면(또는 빨리 감으면) `BoardView.SyncFromWorld()`가 `World`를 읽어 위치·HP·시야·기억을 정확히 맞춘다. 그래서 연출이 틀려도 최종 화면은 규칙과 같다.
- 소리는 이벤트를 듣기만 한다(`SoundBoard.OnEvent`). 음량 0·장치 없음·합성 실패여도 명령 결과는 같다(F-024 AC-06).

## 6. 결정성과 난수 (R-001)

### 6.1 흐름

| R-001 흐름 | 구현 (`Util/Seeds`) | 시드 (`Seeds.Create`) | 저장 |
|---|---|---|---|
| 층 생성 흐름 | 층 N의 **시도 k**마다 새 `RngStream` | `(runSeed, Gen, a = N, b = k)` | 안 함(층 생성은 도착 때 끝남) |
| 진행 흐름 | 런 전체 하나 | `(runSeed, Progress, 0, 0)` | `Pcg32` 상태 저장 |
| 런 준비 | 새 런에서 한 번 | `(runSeed, Setup, 0, 0)` | 안 함(결과 = 미확인 배정·등잔 층을 저장) |
| 장식 흐름 | 층마다, **Runtime만** 사용(타일 변형) | `(runSeed, Cosmetic, a = N, 0)` | 안 함(다시 만들 수 있음) |

- PRNG = **PCG32 (XSH-RR, 64비트 상태)**, 시드 파생 = SplitMix64(정확한 식은 IC-01). 정수 연산만 쓰므로 어느 플랫폼(dotnet·Mono·IL2CPP)에서나 같은 값.
- 굴림 함수: `D100()` = 1 + Below(100), `Variance()` = 90 + Below(21), `Below(n)` = PCG 표준 거절 방식. 균등 선택은 항상 결정적 순서의 목록(`(y, x)` 오름차순 칸, 정의 순서 ID)에서 인덱스를 뽑는다.
- **다시 생성(R-020)의 결정**(R-03이 맡긴 것): 시도마다 `(층, 시도 번호)`로 **다시 시드**한다. 생성 상태(`GenState` 덱·보장 남은 수)와 그 층 출현 덱은 시도 시작 전에 복제해 두고 실패하면 버린다. 그래서 N층 결과 = f(런 시드, 스타터, N, 그 층 시작 때의 생성 상태)이고, 생성 상태는 1→N 순서로만 바뀌므로 R-001을 만족한다. 시도 상한 100(넘으면 `GenerationFailedException` — 버그 신호, 시험이 잡음). (AD-03)
- **덱**(R-021·R-024·R-025·§7.2·§8·§9): 카드 수 = 가중치. 뽑기 = 남은 카드 합에서 `Below(합)` → 정의 순서로 누적해 찾음 → 1장 감소. **마지막 카드를 뽑는 즉시 다시 채운다**(F-012 AC-01). F-012 AC-07의 "합 = 덱 크기"는 실제 층 구성에서 일어나지 않는다(최대 초기+둥지 11 < 14). (AD-04)
- `Roll(...)`(시험)은 **진행 흐름의 `D100()`·`Variance()`만** 차례로 대신한다. 균등 선택(`Below`·`Pick` — 돌아다님 목표·재출현 칸·순간이동 칸)은 강제 값을 쓰지 않고 PRNG에서 나온다. 강제 값은 PRNG 상태를 진행시키지 않는다. 범위 밖 값(d100에 0, V에 89)은 `InvalidOperationException`(시험 작성 실수). (AD-17)
- 금지: `System.Random`, `DateTime.Now`, `Stopwatch`(규칙 경로), `Dictionary`/`HashSet` 열거 순서에 기대기, `float`/`double` 규칙 계산(전부 정수, §6.2).

### 6.2 정수 산술

- 시각: `GameTime`은 0.25 단위 정수(`Quarters`). 37.5 = 150.
- 성장률: JSON의 소수 1자리 값을 1/10 정수로 읽는다(`4.5` → 45). 레벨값 = `floor((기본×10 + 성장10×(Lv−1)) / 10)`.
- 백분율 곱: 단계마다 `floor(v × p / 100)`. 한 단계 안에 배율이 여럿이면 곱한 뒤 한 번 내린다(`floor(v × p1 × p2 / 10000)`, 현재 콘텐츠에서는 일어나지 않음). (AD-18)
- 피해(R-007): `(P + ATK) × 10 × V × E × S` 분자는 `long`으로 계산 후 한 번 나눈다.

## 7. 콘텐츠 파이프라인

- 파일: `Unity/Assets/Game/Data/Resources/Content/<이름>.json` 15개(DS-1~DS-16). Unity는 `Resources.Load<TextAsset>("Content/<이름>").text`로 읽어(`ContentBoot`, P12) `IContentSource`에 담아 넘긴다. 시험은 같은 파일을 디스크에서 읽는다(`Tests/EditMode/Core/Support/TestContent`, P01). Resources를 고른 이유: 스튜디오 관례(Origami `Audio/Resources`), 빌드에 자동 포함, 파일 입출력 없음(Windows 빌드에서 StreamingAssets 경로 처리 불필요). (AD-05)
- JSON 해석은 Core의 자체 `JsonReader`(P01) — netstandard2.1에 `System.Text.Json`이 없고, 패키지(Newtonsoft)를 추가하지 않으며, dotnet과 Unity에서 같은 코드가 돈다. `JsonUtility`는 Runtime 전용이라 Core 시험에서 못 쓰므로 쓰지 않는다.
- `ContentLoader.Load(source)` = 읽기 + 모양 검사 + `ContentValidator.ValidateData`(참조·범위·덱 합·지도). 오류가 하나라도 있으면 `ContentException`(오류 목록 포함). Runtime은 오류 화면을 띄우고 멈춘다.
- 행동 ID 검증: `ContentValidator.ValidateBehaviours(db, rules)`(`RuleSet`이 `IBehaviourCatalog`) — 각 모듈 작업이 자기 ID를 시험하고, P11이 "모든 ID 등록 + 모든 `CommandKind` 처리기"를 최종 시험한다.
- `ContentDb`는 불변. 시험은 `TestContent.Db`(지연 생성, `static readonly Lazy<ContentDb>`)를 공유한다.
- 아트·소리도 같은 방식: `Art/Resources/Art/*.json`, `Audio/Resources/Audio/*.json`을 Core `Media`가 해석·검증(dotnet 시험 가능), Runtime이 `Texture2D`·`AudioClip`으로 만든다. 바이너리 그림·소리 파일은 커밋하지 않는다(CONTENT §14 "코드 생성"·"외부 음원 없음"). 소리는 **실행 중 합성**(부팅 때 효과음, 배경음은 처음 쓸 때). (AD-12)

## 8. 저장 전략 (R-028, F-019)

- 저장 칸 1개 = `run.json`, 기록·설정 = `profile.json`, 위치 `Application.persistentDataPath`(Runtime `FileSaveStore`: 임시 파일에 쓰고 바꿔치기). Core는 문자열만 다룬다(`ISaveStore`).
- `SaveCodec.Encode(World)` = `{saveVersion, gameVersion, world}`이고 `world` 본문은 `WorldJson`(P03 — 모든 필드를 정의한 모듈이 직렬화도 맡음)이 만든 정식 JSON: 키 순서 고정, 숫자 불변 문화권, 공백 없음, 컬렉션은 정해진 순서(생물 Id 순, 칸 인덱스 순, 정의 순서). 내용: 버전 1, 런 정보, 시각, `TimeEventsDoneAt`, 다음 생물 Id, 진행 흐름 PCG 상태, 현재 층 전부(타일·기억·함정·바닥 더미·출현 덱·재출현 기준·생성 진단), 모든 생물(상태·재사용·AI 필드 포함), 파티, 가방, 빛, 식별·미확인 배정, 생성 상태(모든 덱·보장 남은 수·등잔 층), 드롭 덱, 선택 대기, 로그 100줄, 직전 조준 대상. 전체 필드는 DS-20.
- 저장하지 않는 것: `ContentDb`·`RuleSet`(다시 로드), 시험 훅(강제 굴림·`ApplyAt`), 자동 행동, 시야 캐시(불러온 뒤 다시 계산).
- `SaveCodec.Decode` → `LoadResult{Ok | Version | Corrupt}`. 버전 ≠ 1이면 월드를 만들지 않고 `Version`(F-019 AC-04). 알 수 없는 ID·모양 오류는 `Corrupt` — UI는 둘 다 "이어할 수 없는 저장"(삭제만, 기록에 넣지 않음, F-019 AC-07·AC-10).
- **상태 지문**: 같은 상태 ⇔ 같은 `WorldJson.Encode` 문자열(`GameSession.Fingerprint()`, P03부터 모든 작업이 씀). F-001 AC-03, F-011 AC-02, F-019 AC-01·AC-02·AC-08 시험은 지문을 비교한다.
- 저장 시점은 `GameHost`가 정한다: 층 도착(`FloorEntered`가 있는 단계 뒤), `SaveNow()`(저장하고 타이틀로·끄기·창 닫기), 런 종료 시 삭제 + 기록 갱신, 저장이 있는데 새 런 → "포기" 기록 후 삭제.
- 버전 필드는 첫날부터 쓴다. v2가 생기면 `SaveCodec`에 마이그레이션을 추가할 자리가 있으나 v1은 기획 결정대로 거부한다(DECISIONS 2026-12-01).

## 9. Runtime 구조

- **진입**: `Bootstrap`(템플릿) → 루트 오브젝트에 `GameApp` 추가. `GameApp`이 유일한 `MonoBehaviour.Update` 소유자: `InputReader.Read()` → `WindowHost`(맨 위 창이 입력을 먹음) → `InputMapper`(게임 화면) → `GameHost.Submit` → `EventPlayer.Enqueue` → 매 프레임 `EventPlayer.Tick(dt)`·`BoardView.Tick(dt)`·`SoundBoard.Tick`. `Time.deltaTime`을 읽는 곳은 `GameApp.Update` 한 곳.
- **보드**: 1칸 = 1 월드 단위, 스프라이트 16 px(PPU 16), 점 필터, 정수 배율 정사영 카메라(주인공 따라가기, 지도 가장자리에서 멈춤). 지형은 층마다 `Texture2D` 하나(640×480)에 칸 단위로 그리고 시야/기억 음영을 덮는다(바뀐 칸만 다시 그림). 생물·아이템·연출은 `SpriteRenderer` 풀. 정렬: 지형 0 < 보스 2×2 그림 5 < 아이템 10 < 생물 20 < 연출 30 < 커서 40(CONTENT §14 "이웃 칸 생물·아이템·커서는 보스 그림 위").
- **UI**: **UI Toolkit, 코드로 구성**(UXML/USS 파일 없음). `PanelSettings`·빈 `ThemeStyleSheet`를 `ScriptableObject.CreateInstance`로 만들고, 기준 해상도 1280×720(`ScaleWithScreenSize`, 높이 맞춤). 한글 글꼴은 OS 글꼴(Malgun Gothic 등, Origami `KoreanFont`와 같은 후보 목록)로 만든 `Font` → `FontDefinition`, 실패 시 기본 글꼴(CI에서 글자가 □여도 시험은 요소·문자열로 검사). 요소 `name`은 계약(IC-18). 이 경로가 CI 플레이어에서 글자를 못 그리면 P14가 막힘으로 보고하고 architect가 IMGUI 대체를 결정한다. (AD-11)
- **입력**: 레거시 Input Manager만(`Input.GetKeyDown`…), 읽는 곳은 `InputReader` 하나. `InputFrame`(구조체) → 처리 분리, PlayMode 시험은 `GameApp.Current.ProcessFrame(frame)`로 넣는다.
- **소리**: `SoundBoard`만 `AudioSource`를 만든다. Core `Media.Synth`가 만든 float 배열 → `AudioClip.Create` + `SetData`. 이벤트 → 효과음 ID 표(IC-18).
- **그림**: `SpriteBank`가 Core `Media.PixelArtLibrary` → `Texture2D`(점 필터) → `Sprite`. 미확인 이슬·부적은 템플릿 그림의 바꿈 색 문자에 그 런의 배정 색을 넣는다(진짜 종류와 무관, CONTENT §14). 그림이 없으면 속성 색 사각형 + 글자(대체 그림)로 그리고 경고 한 번.
- **세이브**: `FileSaveStore : ISaveStore`. 창 닫기: `Application.wantsToQuit`에서 `GameHost.SaveNow()`(런 진행 중일 때).
- **설정**: 음량(배경음·효과음), 가이드 켜기/끄기·초기화, 이동 연출 속도, 전체 화면 — `Profile.Settings`에 저장, Runtime이 적용(`Screen.fullScreen`). ProjectSettings·패키지는 바꾸지 않는다.

## 10. 테스트 전략

| 종류 | 위치 | 실행 | 내용 |
|---|---|---|---|
| [Core] | `Tests/EditMode/Core/<모듈 폴더>/` | dotnet(`verify_core.sh`) + Unity EditMode | 명령 열 시험. `ScenarioBuilder`로 구성, `Roll`로 굴림 고정, 이벤트·`World` 단언 |
| [Sim] | 같은 폴더, 파일 전체를 `#if !UNITY_5_3_OR_NEWER`로 감싸고 `[Category("Sim")]` | dotnet만 | 시드 범위 대량 실행(생성 제약·비율·봇 런). 같은 폴더에 1~3 시드짜리 가벼운 판은 감싸지 않음(Unity에서도 컴파일·실행 확인) |
| 콘텐츠 데이터 | `Tests/EditMode/Core/ContentData/`, `…/MediaData/` | 둘 다 | 실제 JSON이 검증기를 통과, 기획 표의 대표값 전사 확인 |
| [Unity] | `Tests/PlayMode/<영역>/` | Unity CI | 부팅·보드·입력·창·HUD 배치(1920×1080·1280×720)·소리 사건 |
| QA | `Tests/EditMode/Core/Qa/` | 둘 다(무거우면 Sim 규칙) | qa-engineer |

- FEATURE_SPECS 표기 ↔ API 대응은 IC-13 표. 시험 이름에 AC ID(`F004_AC01_…`).
- 시험용 콘텐츠: 실제 JSON(`TestContent.Db`). P03처럼 데이터보다 먼저 오는 작업은 시험 안의 작은 JSON 문자열로 `ContentDb`를 만든다.
- [Sim] 병렬: Core에 정적 가변 상태가 없고 `RuleSet`이 불변이므로 시험 코드가 `Parallel.For`(최대 `Environment.ProcessorCount`)로 런을 나눠 돌리고 **시드 순서로** 모아 집계할 수 있다(Core 자체는 단일 스레드).

## 11. 성능 예산 (dotnet `verify_core.sh` = Debug 빌드, GitHub `ubuntu-latest` 4 vCPU 기준)

| 항목 | 목표 |
|---|---|
| `Move`/`Wait` 1회 처리(야생 10, 동료 2) | 평균 ≤ 0.2 ms |
| 일반 층 생성 1회(다시 생성 포함) | 평균 ≤ 5 ms, 최대 ≤ 50 ms |
| 기준 봇 1런(≤ 15,000 시각) | 평균 ≤ 0.5 s (단일 스레드) |
| F-025 AC-01(900런) + §13.1 지표 집계(같은 런 재사용) | ≤ 3분(4 병렬) |
| 생성 전용 Sim(F-011·F-015·F-010 AC-10, 시드 ≤ 1,000 × 9층) | ≤ 1분 |
| `verify_core.sh SpiritDepths` 전체 | ≤ 8분 |
| Unity EditMode의 Core 시험(Sim 제외) | ≤ 3분 (Unity CI 시험 단계 25분 제한 안) |

수단: 시야는 파티원마다 캐시(위치·`Grid.Version` 바뀔 때만 다시 계산), 야생의 "보인다"는 대칭성으로 파티원 시야에서 판정(야생 시야를 따로 계산하지 않음, AD-14), BFS는 `World`가 가진 재사용 버퍼(`DistanceField`)로 하고 목표에서 거꾸로 퍼뜨려 이동자 칸 + 1층에서 멈춤, 규칙 경로에 LINQ·박싱·문자열 결합 금지, 이벤트 객체는 단계당 한 번 할당. P11이 [Sim] 시험 안에서 시간을 측정해 보고하고, 예산을 넘으면 Orchestrator에 알린다(시험 실패 조건은 아님 — CI 기계 편차).

## 12. 넘겨받은 경고 처리 (C-01~C-07)

| ID | 처리 |
|---|---|
| C-01 | §14 작업표에서 F-001 AC-01을 나눴다: 층·시각·능력치·기술·동료·입구·종료 아님 = P07(M1), 빛 500·가방 = P09(M3), 중단 저장 있음 = P10(M4). AC-05: 패배·사인·RunEnded = P05(M1), 중단 저장 없음·기록 = P10(M4) |
| C-02 | P07의 F-011 AC-09 시험은 리뷰의 세 식을 검사한다: 종류 덱 뽑기 합 = 생성 덱 아이템 수, 분류 덱 뽑기 = 생성 덱 아이템 수 − 비밀 방 추가 매듭 수, 매듭 종류 덱 = 분류에서 나온 매듭 + 추가 매듭. 이를 위해 `Deck.DrawCount`와 `FloorState.Diagnostics`(IC-07)를 둔다 |
| C-03 | P05의 F-003 AC-08·F-006 AC-07 시험은 불이 아닌 종(흙강아지·서리토)으로 그을음을 건다 |
| C-04 | **결정 AD-08**: 살핌에서 "후보 없음"으로 한 기다리기도 3번에 센다. 돌아다님에서 후보 없음이면 기다리기 후 목표를 버려 다음 차례에 새 목표를 고른다. 보스는 그대로 기다린다. 다른 AC 결과는 바뀌지 않는다(F-010 AC-04·16·18, F-018 AC-11 확인). Orchestrator가 DECISIONS에 기록하고 다음 기획 수정 때 R-017에 반영 |
| C-05 | **결정 AD-09**: 공통 약속 1단계의 "파티 시야에 보이는 생물만 센다"는 **파티원이 이동할 때만**. 야생이 이동할 때는 모든 생물을 막힌 칸으로 센다. 이동 정책 `MovePolicy.ForWild / ForPartyMember / ForTravel`(IC-09)로 코드화 |
| C-06 | **결정 AD-10**: 시험 구성에 `Put(...).Status(상태, n)`(시작 상태, t0 = 시작 시각)과 `ApplyAt(t, 대상, 상태, n)`(시각 t의 ① 앞, R-009 다시 적용·면역 규칙 그대로)을 둔다(IC-13) |
| C-07 | P08의 F-007 AC-14 시험은 리뷰의 구성(주인공·동료 모두 화롯다람쥐 Lv8 경험치 40, 야생 Lv8 처치)을 쓴다 |

## 13. 아키텍처 결정 (Orchestrator가 `Docs/DECISIONS.md`에 옮겨 적을 것)

| ID | 결정 | 이유 |
|---|---|---|
| AD-01 | Core = 단일 스레드 동기식 결정적 시뮬레이션. 명령 → 입력 필요까지 진행 → 이벤트 목록. Runtime은 재생만 | REFERENCE_SPD "따라 하지 않을 것", 시험 가능성 |
| AD-02 | 시각 = 0.25 단위 정수 `GameTime` | 최소 비용 0.25(R-002), 부동소수 오차 없음 |
| AD-03 | PRNG PCG32 + SplitMix64 시드 파생, R-001 흐름 4개. 층 생성은 (층, 시도 번호)로 다시 시드, 실패 시 생성 상태 복제본 버림 | R-001·R-020, 포터블 |
| AD-04 | 덱은 마지막 카드를 뽑는 즉시 다시 채움 | F-012 AC-01 |
| AD-05 | 자체 JSON 파서(패키지 추가 없음). 콘텐츠는 `Data/Resources/Content/*.json` → `TextAsset` | netstandard2.1, dotnet·Unity 같은 코드 |
| AD-06 | 행동은 ID 등록 C# 클래스, 앞 모듈이 뒤 모듈을 부르는 곳은 `RuleSet` 인터페이스·순서 있는 리스너, 각 모듈은 설치 파일(partial)로 끼움 | 작업 범위 비중첩, 단계마다 컴파일 |
| AD-07 | 세이브 = 정식 JSON, `saveVersion` 1 외 거부, 인코딩 문자열 = 상태 지문 | R-028, 결정성 시험 |
| AD-08 | (C-04) 살핌의 후보 없음 기다리기도 3번에 셈, 돌아다님은 후보 없으면 목표 버림 | AI 정지 방지 |
| AD-09 | (C-05) "보이는 생물만"은 파티원 이동에만 | R-003·F-010 AC-18과 일치 |
| AD-10 | (C-06) 시험 구성 `Status`·`ApplyAt` | 시작 상태·시각 t 적용 표기 |
| AD-11 | UI = UI Toolkit 코드 구성 + OS 한글 글꼴, 입력 = 레거시 Input Manager | AGENTS §5, 패키지·설정 변경 없음 |
| AD-12 | 픽셀아트 = JSON 문자 격자, 소리 = JSON 레시피를 실행 중 합성. 해석·합성은 Core `Media`(엔진 없음, dotnet 시험) | CONTENT §14 |
| AD-13 | 무거운 [Sim]은 dotnet 전용(`#if !UNITY_5_3_OR_NEWER`), 시험 코드에서만 병렬 | Unity CI 시간 제한 |
| AD-14 | 시야 = 대칭 섀도캐스팅(반경 d² ≤ 72). "야생이 파티원을 본다" = 그 파티원의 시야에 야생 칸이 있음 | R-004 대칭, 성능 |
| AD-15 | 규칙 수치는 전부 정수(성장률 1/10, 백분율, 피해 분자 `long`) | R-005·R-007 내림 일치 |
| AD-16 | 배우기 대기는 큐로 쌓고 행동 끝·다음 행동자 전에 처리 | 행동 도중 멈춤 없이 R-013 결과 유지 |
| AD-17 | 시험 `Roll`은 진행 흐름 d100·V만 대신함(균등 선택은 PRNG) | 공통 표기 "d100 또는 V" |
| AD-18 | 같은 단계의 배율 여럿은 곱한 뒤 한 번 내림 | R-005 "각 단계 뒤 내림" |
| AD-19 | 시작 시각의 시각 사건은 처리된 것으로 봄 | F-016 AC-03(시각 0 회복 없음) |

## 14. 구현 작업 분해 (Orchestrator가 `task.py new`로 만든다)

`--scope` 표기: `G/` = `Games/SpiritDepths/Unity/Assets/Game/`, `GT/` = `G/Tests/EditMode/Core/`, `GP/` = `G/Tests/PlayMode/`. 폴더는 끝에 `/`. 새 파일·폴더의 `.meta`는 각 범위에 포함(`gen_meta.py`).
**공통 금지**(모든 작업): asmdef, `G/Editor/`, `Unity/Packages/`, `Unity/ProjectSettings/`, `Core.Build/`, `Core.Tests/`, `Docs/`, 다른 작업의 폴더. 범위 밖 공개 표면이 바뀌어야 하면 구현하지 말고 계약 변경을 요청한다(INTERFACE_CONTRACTS 끝 절).
작업 번호 P01~P15는 계획 번호다(실제 ID는 Orchestrator가 SPIRITDEPTHS-003부터 붙인다).

### 14.1 순서 (DAG)

```
P01 ─┬─▶ P02 ─────────────┐
     └─▶ P03 ─────────────┴─▶ P04 ─┬─▶ P05 ──┐
                                   ├─▶ P07 ──┴─▶ P06 ─▶ P08 ─▶ P09 ─▶ P10 ─▶ P11 ─┐
                                   └─▶ P12 ─┬─▶ P13 ───────────────────────────────┼─▶ P15
                                            └─▶ P14 ───────────────────────────────┘
```

- **병렬 가능**: P02 ∥ P03(데이터 vs 지도·월드, P03 시험은 인라인 JSON). P04 뒤: **P05 ∥ P07 ∥ P12**(Rules/Combat·Status·Moves vs Gen vs Runtime — 범위 겹침 없음, 서로의 결과 불필요). P12 뒤: **P13 ∥ P14**, 그리고 이 둘은 P06~P11(Core)과도 병렬.
- **직렬**: Core 뼈대 P01 → P03 → P04. M2~M4 Core(P06 → P08 → P09 → P10 → P11)는 앞 작업의 공개 클래스를 쓰므로 직렬. P15는 Core 마지막(P11)·그림(P13)·화면(P14) 뒤.
- 마일스톤: **M1** = P01~P05, P07, P12, P14(+P06의 M1 AC) / **M2** = P06·P08 / **M3** = P09, P13 / **M4** = P10, P11, P15. GAME_DESIGN의 "각 AC는 쓰는 기능이 모두 들어온 마일스톤에서 검증" 원칙에 따라 AC를 아래처럼 작업에 나눴다(C-01 반영).

### 14.2 작업표

| P | 담당 | 제목 | 의존 | file_scope | verify (권장) | 수용 기준 (작업 파일에 그대로) |
|---|---|---|---|---|---|---|
| P01 | developer | Core 기반 계약: Util·Json·Content·Commands·Events | 002 | `G/Core/Util/`, `G/Core/Json/`, `G/Core/Content/`, `G/Core/Commands/`, `G/Core/Events/`, `GT/Util/`, `GT/Json/`, `GT/Content/`, `GT/Support/` | core-tests, review | IC-01~IC-05 표면 그대로. PCG32 기준값(IC-01 시험 벡터: 시드 → 첫 5개 출력)·`Below` 거절·`Seeds.Create` 고정값, `GameTime` 연산·문자열, `Deck` 즉시 재충전·`DrawCount`·`Clone`, `RngStream` 강제 값(d100·V만, 범위 검사). JSON: RFC 8259 읽기(중복 키·주석·후행 쉼표 거부, 줄·열 오류 위치), 정식 쓰기 왕복. `ContentLoader`가 DS-1~DS-16 15개 파일을 읽고 `ContentValidator.ValidateData`가 DS의 검증 규칙 전부를 오류로 보고(규칙마다 인라인 픽스처 시험 1개 이상). `ElementChart`가 R-007 표 25칸 + 무속성(F-004 AC-13, 픽스처 고리로). 모든 이벤트 클래스·명령 팩토리 존재(표면 시험). `TestContent`(디스크에서 `Data/Resources/Content`·`Art/Resources/Art`·`Audio/Resources/Audio` 찾기 — dotnet·Unity 경로 둘 다, 못 찾으면 시도한 경로를 담은 예외) |
| P02 | content-designer | 규칙 데이터 JSON (CONTENT §1~§13 전사) | P01 | `G/Data/Resources/Content/`, `GT/ContentData/` | core-tests, review | DS-1~DS-16 형식으로 15개 파일. `ContentLoader.Load` 오류 0. 전사 시험: 종 16(스타터 3·보스 2, 공통 표기 "자주 쓰는 값" 9개 = R-005 계산), 기술 31(§3 표 전 열), 상태 11, 아이템 20, 함정 4·지역 덱 합 8·9, 미확인 풀 8·8, 층 10행(§7), 출현 덱 8층(합 10·11·12·12·13·14·14·14), 방 덱(§7.2·§8), 아이템 덱(분류 합 15, 종류 덱 §9), 보장 묶음 2, 시작 가방, 보스 지도 2장(21×21, §10 좌표 표의 모든 칸), 경험치 표(§11 누적 Lv7 135·Lv13 450·Lv20 1045), 가이드 12. IP 원칙(이름 한국어 원문 그대로) |
| P03 | developer | 지도·월드 모델·능력치 단계 | P01 | `G/Core/Map/`, `G/Core/World/`, `G/Core/Rules/Stats/`, `GT/Map/`, `GT/World/`, `GT/Rules/Stats/` | core-tests, review | IC-06·IC-07·IC-08(인터페이스·`RuleSet` 기본값·`Freeze`)·IC-09의 `StatCalculator` 그대로. 시야: F-003 AC-05의 반경 칸, 닫힌 문·키 큰 풀 막힘(칸 자체는 보임), 대칭성 무작위 지도 100개 검사. `DistanceField`·걸음 거리(벽·숨은 비밀 문만 막음), `StraightLine`(F-005 AC-17 칸 목록), `StepPlanner`(공통 약속 1~4단계·도착 정의, F-010 AC-18의 A·B 선택을 순수 함수로). 능력치: R-005 예(흙강아지 Lv5 야생 40→30·11→7), 공통 표기 "자주 쓰는 값" 9개, `StatOverride`, 수정자 단계·내림 순서(가짜 소스로). `Bag` 쌓기 규칙(R-022: 20·16칸·일부 넣기), 바닥 더미 LIFO·합치기. `WorldJson.Encode`가 DS-20 "world" 본문의 모든 필드를 정해진 순서로 씀(필드마다 값을 바꾸면 문자열이 바뀌는 시험). 시험 콘텐츠는 인라인 JSON |
| P04 | developer | 턴 엔진·세션·이동·자동 행동·호스트 골격·시험 구성 | P02, P03 | `G/Core/Session/`, `G/Core/Rules/Movement/`, `G/Core/Testing/`, `GT/Session/`, `GT/Rules/Movement/`, `GT/Testing/` | core-tests, review, qa, unity-compile, unity-editmode | IC-09·IC-13·IC-14의 `GameHost`/`ISaveStore`/`MemorySaveStore`/`IRunPersistence` 골격 그대로. 턴 엔진 §4.2(같은 시각 순서, 생성 시각+1, 시작 시각 사건 없음, `ApplyAt` 순서), 거부 우선순위(R-029)·거부 시 지문 불변, `RuleSetFactory` partial 설치 선언 전부, `FallbackFloorBuilder`, 도착 배치 R-019, `LogWriter`(모든 이벤트 종류의 한국어 줄, 100줄 보관 — F-024 AC-05). **M1**: F-002 AC-06; F-003 AC-01·02·03·05·06·07·09·10; F-023 AC-01·02·06·07. `ScenarioBuilder`가 IC-13 표의 모든 표기를 지원(각 표기 시험 1개 이상) |
| P05 | developer | 전투·상태·기술 | P04 | `G/Core/Rules/Combat/`, `G/Core/Rules/Status/`, `G/Core/Rules/Moves/`, `GT/Rules/Combat/`, `GT/Rules/Status/`, `GT/Rules/Moves/` | core-tests, review, qa | IC-10 Combat·Status·Moves 표면. 쓰러짐 처리 §4.3, `DamageListeners`/`KillRewards`/`IReviver` 호출 순서. **M1**: F-001 AC-05(패배·사인 "흙강아지 · 기본 공격"·이후 RunEnded 부분만); F-002 AC-02; F-004 AC-01·02·03·06·07·08·09·12. **M2**: F-001 AC-08; F-002 AC-03·04·07·08; F-003 AC-04·08·11(C-03: 불 아닌 종); F-004 AC-04·05·11; F-005 AC-01~14·16·17, AC-15(b); F-006 AC-01~12(C-03); F-008 AC-07. 상태 11종 `IStatusBehaviour` 등록, 기술 효과 4종 등록 + 콘텐츠의 이 ID들 `ValidateBehaviours` 통과 |
| P06 | developer | AI: 야생·동료·파티 명령·행동 선택·보스 두뇌 | P05, P07 | `G/Core/Ai/`, `GT/Ai/` | core-tests, review, qa | IC-11 표면. AD-08(C-04)·AD-09(C-05) 그대로. **M1**: F-002 AC-01; F-010 AC-01~04·06·08·13·18; F-023 AC-03·10. **M2**: F-009 AC-01~14; F-010 AC-05·12·15·16·17. **M4(두뇌만)**: F-010 AC-11; F-018 AC-11·13. C-04 결정 시험 2개(1칸 복도를 막은 자는 야생: 살핌 3번 뒤 돌아다님, 돌아다님 목표 다시 고름) |
| P07 | developer | 던전 생성·런 준비·출현 덱·재출현 | P04 | `G/Core/Gen/`, `GT/Gen/` | core-tests, review, qa | IC-12 표면. 방 페인터 9종 등록, 다시 생성(AD-03) 진단(시도 수). **M1**: F-001 AC-01(층 1·시각 0·주인공 Lv1·HP 20/20·ATK 7·DEF 4·AGI 6·경험치 0·기술·동료 0·입구·종료 아님 — 빛·가방·저장 제외), AC-02, AC-04; F-002 AC-05; F-010 AC-10; F-011 AC-01~09(AC-09는 C-02의 세 식). **M3**: F-012 AC-01~07; F-014 AC-01·02; F-015 AC-01~06. 생성 Sim 시간(§11) 보고 |
| P08 | developer | 성장·영입·가방 명령·식별 | P06 | `G/Core/Rules/Growth/`, `G/Core/Rules/Recruit/`, `G/Core/Rules/Inventory/`, `GT/Rules/Growth/`, `GT/Rules/Recruit/`, `GT/Rules/Inventory/` | core-tests, review, qa | IC-10 Growth·Recruit·Inventory 표면. 배우기 큐(AD-16), `KillRewards` 경험치(Order 100), 리본 `IItemEffect`. **M2**: F-007 AC-01~07·09~14(AC-14는 C-07 구성); F-008 AC-01~06·08~11. **M3**: F-013 AC-01·02·11·21·22·25 |
| P09 | developer | 아이템 효과·던지기·매듭·빛·회복·샘터·함정·드롭·등잔 | P07, P08 | `G/Core/Rules/Items/`, `G/Core/Rules/Survival/`, `G/Core/Rules/Traps/`, `GT/Rules/Items/`, `GT/Rules/Survival/`, `GT/Rules/Traps/` | core-tests, review, qa | IC-10 Items·Survival·Traps 표면. **M3**: F-001 AC-01(빛 500·가방 {리본 1, 작은 빛열매 1} 부분), AC-06, AC-09; F-004 AC-10; F-005 AC-15(a); F-006 AC-13; F-007 AC-08; F-010 AC-07·09·14; F-013 AC-03~10·12~20·23·24; F-014 AC-03~08; F-015 AC-07·09; F-016 AC-01~10; F-017 AC-01~08; F-023 AC-04·05·08. 아이템·함정 행동 ID 전부 등록 |
| P10 | developer | 보스·저장·기록 | P09 | `G/Core/Rules/Boss/`, `G/Core/Save/`, `GT/Rules/Boss/`, `GT/Save/` | core-tests, review, qa, unity-editmode | IC-10 Boss·IC-14 표면, DS-20·DS-21 형식. **M4**: F-001 AC-01(중단 저장 있음), AC-05(중단 저장 없음·기록 총 런 +1·승리 불변), AC-07, AC-10; F-015 AC-08; F-018 AC-01~10·12·15; F-019 AC-01~05·08~10. `WorldDecoder` + 지문 왕복(모든 필드를 바꾼 월드 → Encode → Decode → Encode 같음) |
| P11 | developer | 정보 조회·자동 조준·상황 가이드·기준 봇·밸런스 시뮬 | P10 | `G/Core/Query/`, `G/Core/Guides/`, `G/Core/Bot/`, `GT/Query/`, `GT/Guides/`, `GT/Bot/` | core-tests, review, qa | IC-15·IC-16 표면. **M4**: F-001 AC-03; F-020 AC-01~04; F-021 AC-01~05; F-022 AC-01~05; F-025 AC-01·02, AC-03은 측정 보고(`BalanceReport` 마크다운을 완료 보고에). 완전성 시험: 모든 `CommandKind`에 처리기, 콘텐츠의 모든 행동 ID 등록(`NotSupported` 거부가 나오지 않음). 성능 예산(§11) 측정 보고 |
| P12 | developer | Runtime 기반: 앱 루프·보드·이벤트 재생·입력·저장 파일·Media | P04 | `G/Scripts/Bootstrap.cs`, `G/Scripts/Systems/`, `G/Scripts/Gameplay/`, `G/Core/Media/`, `GT/Media/`, `GP/BootstrapTests.cs`, `GP/Board/` | core-tests, review, unity-compile, unity-editmode, unity-playmode, unity-build | IC-17·IC-18 표면. Resources에서 콘텐츠 로드(오류 화면), `GameHost`로 새 런(스타터 고정 임시 진입 — P14가 화면으로 대체), 보드 그리기(시야·기억 음영, 대체 그림), 키·마우스 → 명령(F-024 표의 게임 화면 키), Travel 클릭·중단. **M1**: F-023 AC-09; F-024 AC-04·06. Media: 픽셀아트 형식(DS-30) 해석·검증 오류, 합성 결정성(같은 레시피 = 같은 배열)·범위 [−1, 1] |
| P13 | content-designer | 픽셀아트·소리 데이터 (CONTENT §14) | P12 | `G/Art/Resources/Art/`, `G/Audio/Resources/Audio/`, `GT/MediaData/` | core-tests, review, unity-editmode | DS-30~DS-32 형식. 종 16(2프레임, 보스 32×32), 지형(지역 2 × 바닥 변형 ≥ 2 등 DS-31 목록), 아이템 아이콘 20 + 미확인 템플릿 2·무늬 8, 속성 아이콘 6, 상태 아이콘 11, 커서·표시. 효과음 11종·배경음 3곡(DS-32). `MediaValidator` 오류 0, 모든 콘텐츠 ID에 그림 있음(시험). IP 원칙·§2.2 생김새 |
| P14 | developer | UI Toolkit 기반·타이틀·스타터 선택·결과·HUD·로그 | P12 | `G/Scripts/UI/Kit/`, `G/Scripts/UI/Screens/`, `G/Scripts/UI/Hud/`, `GP/Screens/` | review, unity-compile, unity-editmode, unity-playmode, unity-build | IC-18 UI 이름 계약. 타이틀(새 런·이어하기(`SaveStatus`에 따라)·기록·설정 자리), 스타터 선택, 결과 화면 7항목, HUD(F-024 목록), 로그 4줄/전체 100줄, 거부 사유 문구. F-001 AC-11; F-024 AC-02·03 |
| P15 | developer | 창·모달·커서·정보 패널·메뉴·설정·가이드 알림·보스 막대 | P11, P13, P14 | `G/Scripts/UI/Windows/`, `G/Scripts/UI/Cursor/`, `G/Scripts/UI/Info/`, `G/Scripts/UI/Menus/`, `GP/Windows/` | review, unity-compile, unity-editmode, unity-playmode, unity-build | F-026 AC-01~08; F-009 AC-15; F-018 AC-14; F-019 AC-06·07; F-020 AC-05; F-021 AC-06; F-022 AC-06; F-024 AC-01·07 |

### 14.3 작업별 메모

- **P02**는 데이터만 쓴다. 표 값이 기획과 다르게 보이면 고치지 말고 보고(기획 수정은 game-designer).
- **P04**가 가장 크다. 너무 크면 Orchestrator가 **같은 범위·직렬**로 P04a(Session·Movement — 턴 엔진·명령·자동 행동·로그·호스트 골격)와 P04b(Testing — `ScenarioBuilder`·훅)로 나눌 수 있다. 단 P04a의 시험은 P04b 없이 쓰기 어렵다 — 권장: 나누지 않음.
- **P05·P07·P12 병렬**: 셋 다 `RuleSetFactory`의 서로 다른 partial을 자기 폴더의 설치 파일로 구현한다(P12는 Core 설치 없음). 병합 충돌이 없어야 한다.
- **P06**이 P07 뒤인 이유: F-009 AC-11이 실제 생성 층을 쓴다. P07이 늦으면 P06은 AC-11만 남기고 REVIEW로 올리지 말고 기다린다.
- **P10**의 `IRunPersistence` 구현(`RunPersistence` — 세이브·프로필 코덱·`RecordKeeper`)은 `Save/` 안의 설치 파일(`HostWiring.InstallPersistence` partial)로 끼운다. **P11**의 가이드는 `Guides/` 안의 설치 파일로 `IStepObserver`를 끼운다.
- **P12**는 P14 이전에 쓸 임시 진입(새 런 바로 시작)을 `Systems/`에 둔다. P14가 `AppWiring.InstallScreens`(partial)를 구현하면 임시 진입 대신 타이틀이 뜬다(P12 파일 수정 없이). P15는 `AppWiring.InstallWindows`로 창을 등록한다.
- **QA 추천**: `qa`는 상태·규칙 엣지가 많은 P04~P11. Unity 항목은 Runtime 작업과 Core 마일스톤 마감 작업(P04·P10)에만 — Core 변경도 Unity EditMode에서 컴파일·시험되므로 마일스톤마다 한 번 확인.
