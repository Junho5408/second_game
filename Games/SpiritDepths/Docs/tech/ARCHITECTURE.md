# SpiritDepths 시스템 구조

> 담당: architect · 기준 태스크: SPIRITDEPTHS-002 · 입력: `Docs/design/` 4종(SPIRITDEPTHS-001 승인본), `Docs/REFERENCE_SPD.md`("따라 하지 않을 것"),
> `Docs/DECISIONS.md`, 리뷰 `Reports/review/SPIRITDEPTHS-001.md`의 넘긴 경고 C-01~C-07.
> 함께 읽을 문서: `INTERFACE_CONTRACTS.md`(C# 시그니처, IC-xx), `DATA_STRUCTURE.md`(JSON·세이브·월드 상태, DS-xx), `CODING_CONVENTION.md`.
> 이 문서의 결정은 AD-xx로 번호를 붙였다(§13). Orchestrator가 `Docs/DECISIONS.md`에 옮겨 적는다.
> **계약 동기화 5(SPIRITDEPTHS-032)**: §2.1 의존 열(리뷰 010 W-1), §8 `FileSaveStore` 대체 경로 문구(리뷰 026 W-1), §9 카메라·화면 흐름(리뷰 016·028), §11 성능 수단·측정(리뷰 027·031, `PickWanderGoal` 측정), AD-43~AD-46, §14 P15 행·작업 메모를 승인된 코드에 맞췄다. fix 1(리뷰 032): §11 예산 기준은 그대로 두고 초과를 기록, AD-44 수치·원인(다시 뽑기 헛돎)·후속 순서 정정.
> **계약 동기화 6(SPIRITDEPTHS-036)**: 승인·병합된 코드(P09 SPIRITDEPTHS-011, 성능 SPIRITDEPTHS-033)와 리뷰 011·033·034에서 옮겼다. §2.1 Rules/Items·Survival·Traps 행(열매 효과는 Survival, Survival → Map, 리뷰 011 W-5), §11 수단·측정(033 뒤 예산 안), AD-44 ①② 완료, AD-47~AD-52, §14.3 성능 메모.
> **계약 동기화 7(SPIRITDEPTHS-039)**: 병합된 SPIRITDEPTHS-037·038(리뷰 037·038)과 승인된 P10(SPIRITDEPTHS-012, 리뷰 012 3회차 — 브랜치 코드)에서 옮겼다. §2.1 Rules/Boss·Save 행, §8 불러오기 경로(예외 없음·불변식 검사·JSON만 해석하고 디코드하지 않는 `Probe`), §9 화면 흐름의 이어하기 실패 뒤 새 런(리뷰 012 W-1 — **아직 구현 안 됨**, P15 몫), AD-52 ② 완료, AD-53~AD-56, §14.4 계획 밖 작업 기록(037·038·012).
> **계약 동기화 8(SPIRITDEPTHS-042)**: 병합된 SPIRITDEPTHS-040(리뷰 040)과 P11(SPIRITDEPTHS-013, 리뷰·QA 013)에서 옮겼다. §2.1 Query·Guides·Bot 의존 열(Query → Session), §3.1 그래프, §8 이어하기 거부 규칙, §11 Sim 예산을 분류별로 다시 정함(AD-59), AD-54 ③ 보충, AD-57~AD-59, §14.4 기록(012 병합·040·013·041 예정·042).
> **계약 동기화 9(SPIRITDEPTHS-046)**: 병합된 P15(SPIRITDEPTHS-017, 리뷰 017·빌드 보고 017), 엔진 포화 SPIRITDEPTHS-041(리뷰 041), 밸런스 기획 SPIRITDEPTHS-043(리뷰 043 W-6)에서 옮겼다. §2.2 P14·P15 행(UI/Hud → UI/Cursor 참조 하나), §9 화면 흐름의 AD-55 구현됨·P15 창 메모, AD-55 문구, AD-60~AD-67(AD-62~AD-65·AD-67은 SPIRITDEPTHS-047이 구현할 설계 결정). 리뷰 046 수정: AD-63을 "미지 칸 = 열림"(화면 동작 그대로)으로, AD-60 ① 닫기 의미, AD-62 null 비교, AD-67 추가, §14.4 기록(017·041·042·043·046).
> **계약 동기화 10(SPIRITDEPTHS-050)**: 밸런스 1차 SPIRITDEPTHS-045(리뷰 045 — 045 브랜치 코드, QA 중·미병합)와 기획 SPIRITDEPTHS-049(리뷰 049)에서 옮겼다. §11 Sim 예산에 AD-68(표본 정규화는 045 QA 몫), §13 AD-68, §14.4 기록(044·045·049·050). 시그니처·규칙의 변경은 INTERFACE_CONTRACTS IC-16(기준 봇 `LightDim`·봉인 탐색)이다. 의존 방향은 바뀌지 않았다(Bot의 의존 열 그대로).
> **계약 동기화 11(SPIRITDEPTHS-052)**: 병합된 SPIRITDEPTHS-047(리뷰 047 "계약 갱신 필요" 1~7)과 SPIRITDEPTHS-045 QA 보고(`Reports/qa/SPIRITDEPTHS-045.md`)에서 옮겼다. AD-60 ① 커서 닫기 규칙(리뷰 046 W2-1의 최종 규칙 — `Close(WindowId.Cursor)` = 어떻게 시작했든 지금 고르기를 끝냄), AD-62 `IconOf`의 진짜 null, AD-63·AD-67 구현됨 문구, AD-66 AI hp% 자르기(047), §11 Sim 분류 측정 열 = 045 QA 최종 실행 값과 QA 퍼즈·정책 예산 480 s(AD-69 — Orchestrator 결정 2026-12-07, AD-68 대체), §13 AD-69, §14.4 기록(045·047·050·052). 의존 방향은 바뀌지 않았다.
> **계약 동기화 12(SPIRITDEPTHS-057)**: 연출 명세(PRESENTATION_SPECS, SPIRITDEPTHS-056)와 입력 규칙(SPIRITDEPTHS-055)에서 연출 층 구조를 정했다 — 새 §15(모듈·재생·입력·보드·UI·소리, P-01~P-67 → 모듈·계약·작업 표), §14.5(058~070 작업 나눔과 권장 `file_scope`), §2.2 `Fx/` 행, §4.5 새 자동 행동(`Approach`)·계단 Travel·쉬기, §5·§9의 옛 재생·입력·카메라·UI 배율 문장을 §15로 대체, §11 Sim 측정(051), AD-70~AD-80, §14.4 기록(041 COMPLETED — 리뷰 052 W-2, 051~057). 시그니처 IC-19~IC-21, 자료 DS-21·DS-33·DS-34. **1회차 수정(리뷰 057 CHANGES_REQUESTED, SPIRITDEPTHS-071 최종 병합 뒤)**: 기획 문서와 어긋난 계약을 기획에 맞춤(R-1~R-5·R-10), 빠진 접점·주인(알림 줄·떠오르는 낱말·화면 번쩍임·카메라 보기·곡 예약·입자) 정의, §14.5 범위·선행 확정(058 → 059 유지, 058에 Core 표면 — AD-81), AD-79 다시 씀, AD-81~AD-85, §15 갱신.

## 0. 요약

- **Core**(`SpiritDepths.Core`, 엔진 없음)가 게임 전부를 판정한다. 명령 하나를 받으면 **주인공의 다음 입력이 필요할 때까지 동기식으로 진행**하고, 그동안 일어난 일을 **순서 있는 이벤트 목록**으로 돌려준다. 스레드·전역 가변 상태·`UnityEngine` 없음.
- 모든 상태는 `World` 객체 하나에 있다(`SpiritDepths.Core.State`). 굴림은 R-001의 네 흐름(층 생성·진행·런 준비·장식)으로 나뉜 **PCG32** 흐름에서만 나온다. 시각은 0.25 단위 정수(`GameTime`)다.
- **Runtime**(`SpiritDepths.Runtime`)은 입력을 명령으로 바꿔 넘기고, 받은 이벤트를 **재생만** 한다. 연출 시간·트윈·소리는 규칙 결과에 영향이 없다. 재생이 끝나면 `World`를 읽어 화면을 맞춘다.
- 수치는 JSON(ID 키, `Data/Resources/Content/`), 행동(기술 효과·아이템 효과·상태·AI·방 페인터·보스 스크립트)은 ID로 등록하는 C# 클래스다. `ContentValidator`가 데이터와 등록을 시험에서 검사한다.
- 세이브는 Core가 만드는 **정식(canonical) JSON**(버전 1, 다른 버전 거부)이다. 같은 상태면 같은 문자열이므로 이 문자열이 결정성 시험의 "상태 지문"이다.
- FEATURE_SPECS "공통 표기"(`Room`/`Put`/`Roll`/…)는 Core의 `ScenarioBuilder`(IC-13)로 그대로 옮겨 쓰며, 모든 [Core]·[Sim] AC는 dotnet(`Core.Tests`)과 Unity EditMode 양쪽에서 도는 NUnit 시험이 된다(무거운 [Sim]은 dotnet 전용이고 `[Explicit]` — 별도 명령으로 돌림, AD-22).
- UI는 **IMGUI**(`OnGUI` 하나, 코드로 그림)와 OS 한글 글꼴 — 스튜디오에서 CI Windows 플레이어 화면 캡처로 한글 표시가 확인된 유일한 방식이다(AD-11).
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
**이름 규칙(AD-20)**: 어떤 타입 이름도 네임스페이스 마디(`Util`, `Json`, `Content`, `Commands`, `Events`, `Map`, `State`, `Rules`, `Stats`, `Movement`, `Session`, `Testing`, `Combat`, `Status`, `Moves`, `Ai`, `Gen`, `Growth`, `Recruit`, `Inventory`, `Items`, `Survival`, `Traps`, `Boss`, `Save`, `Query`, `Guides`, `Bot`, `Media`, 시험 쪽 `Support`·`ContentData`·`MediaData`·`Qa`·`PlayMode`)와 같으면 안 된다. C#은 파일 맨 위 `using`보다 둘러싼 네임스페이스의 멤버(하위 네임스페이스)를 먼저 찾기 때문이다(`World`라는 폴더 안의 `World` 타입 → CS0118). 그래서 상태 폴더는 `State/`이고 규칙 정적 클래스는 `MovementRules`·`GrowthRules`·`RecruitRules`처럼 `…Rules`로 끝난다.

| 폴더 / 네임스페이스 | 책임 | 의존(using 허용) | 작업 |
|---|---|---|---|
| (루트) `SpiritDepths.Core` | `GameInfo`(이름·버전) | — | 기존 |
| (루트) `AssemblyInfo.cs` | `[assembly: InternalsVisibleTo("Core.Tests")]`, `[assembly: InternalsVisibleTo("SpiritDepths.Tests.EditMode")]` — 두 시험 어셈블리만 internal 생성·변경 API를 쓴다(AD-21, CODING_CONVENTION §1.4) | — | P01 |
| `Util/` | `GameTime`, `Pos`, `Dir`, `Pcg32`, `RngStream`, `Seeds`, `Deck`, `IntMath`, `Tile`·`Tiles`(지형 종류 — 이벤트와 지도가 함께 씀) | — | P01 |
| `Json/` | 자체 JSON 읽기·쓰기(`JsonValue`, `JsonReader`, `JsonWriter`) | Util | P01 |
| `Content/` | 정의 클래스(`SpeciesDef`…), `ContentDb`, `ContentLoader`, `ContentValidator`, `ElementChart` | Util, Json | P01 |
| `Commands/` | `Command`, `CommandKind`, `RejectReason`, `TargetRef`, `ChoiceRef`, `PartyMode` | Util | P01 |
| `Events/` | `GameEvent`와 모든 이벤트 클래스, `EventKind` | Util, Commands | P01 |
| `Map/` | `TileGrid`, 시야(대칭 섀도캐스팅), `DistanceField`(8방향 BFS), `StraightLine`, `StepPlanner`(한 칸 다가가기) | Util | P03 |
| `State/` | 상태 모델(`World`, `Creature`, `Party`, `Bag`, `FloorState`, `GenState`, `PendingState`, …)과 internal 생성·변경 API(IC-07 — 런 종료 기록 `World.EndInDefeat`/`EndInVictory`·구조화 사인 `DeathRecord` 포함, AD-35), `RuleSet`과 확장 인터페이스, `WorldJson`(상태 → 정식 JSON = 지문) | Util, Json, Content, Commands, Events, Map | P03 |
| `Rules/Stats/` | R-005 능력치 단계 계산 | State, Content, Map | P03 |
| `Rules/Movement/` | `MovementRules`(`Move`·자리 바꾸기·문·풀·물·순간이동), 이동 정책(C-05), 도착 배치(R-019) | State, Map, Rules/Stats | P04 |
| `Session/` | `GameSession`(명령 → 진행 → 이벤트), 턴 엔진, 명령 분배·거부 우선순위, Travel/Rest 자동 행동, 런 종료 알림(구조화 사인 → `Texts.DeathCause` 문장 → `Run.DeathCause`, `RunEndedEvent` 발행 — AD-35), `LogWriter`(한국어 로그), `RuleSetFactory`, `GameHost`(런·세이브·기록 창구 골격, 호스트 설치 표시), `ISaveStore`, `SaveSlotStatus`·`LoadError`·`LoadResult`(Save가 만들어 돌려주는 결과 타입 — Session이 소유, AD-30). `GameSession.Testing`의 반환 타입으로만 `Testing.SessionTestHooks`를 참조(유일한 예외, W2-01) | 위 전부 + Rules/Movement | P04 |
| `Testing/` | `ScenarioBuilder`(시험 구성 API), `SessionTestHooks` | Session, State, Map, Content, Rules/Stats, Rules/Movement | P04 |
| `Rules/Combat/` | 명중·피해·상성·쓰러짐 처리·회복, 주인공 패배 기록(`World.EndInDefeat` — 런을 패배로 끝내는 유일한 곳, AD-35), `UseMove` 명령, 기술 모양별 범위·대상(`MoveShapes`), 직전 조준 대상 기록 | State, Map, Rules/Stats, Rules/Movement (상태·기술 효과는 `RuleSet`으로) | P05 |
| `Rules/Status/` | 상태 11종 행동(`IStatusBehaviour`), 적용·다시 적용·면역·틱·만료, 강제 기다리기, 비용 배율 | State, Rules/Stats, Rules/Movement, Rules/Combat | P05 |
| `Rules/Moves/` | 기술 효과 등록(`status`·`selfStatus`·`healPct`·`drain`) — 모양·대상 판정은 Combat(순환 방지) | State, Map, Rules/Combat, Rules/Status | P05 |
| `Ai/` | 야생 AI(R-017), 동료 AI·파티 명령(R-016), 행동 선택 점수(R-018), 보스 두뇌(R-017 보스 줄) | State, Map, Rules/* (P05까지) | P06 |
| `Gen/` | 런 준비(미확인 이름·등잔 층·덱 초기화), 일반 층 3단계 생성·제약 검사·다시 생성, 방 페인터 등록, 보스 지도, 출현 덱·재출현 | State, Map, Content, Rules/Stats | P07 |
| `Rules/Growth/` | `GrowthRules`: 경험치·레벨업·배우기 대기 큐·진화, `GrowthSlot`(`RuleSet.Growth` 구현, AD-31) | State, Rules/Stats | P08 |
| `Rules/Recruit/` | `RecruitRules`: 영입 확률·성공 처리·보내기 | State, Rules/Stats, Rules/Status(`StatusIds`·`w.Rules.Status`), Ai(실패 시 `Perception.BecomeHunting` — AD-46) | P08 |
| `Rules/Inventory/` | 가방 명령(`PickUp`·`Drop`·`UseItem` 분배·`ChooseItemTarget`), 식별, 리본 효과 | State, Rules/Movement(`ActionClock`·`RuleCosts` — AD-46), Rules/Recruit | P08 |
| `Rules/Items/` | 이슬·부적·매듭 효과(지도 부적의 비밀 문 드러냄 포함 — 순서는 IC-10g, AD-49), `Throw`·`Equip`·`Unequip`, 드롭 굴림, 되살림 등잔. 빛열매는 Survival 행 | State, Map, Rules/* (P08까지), Ai | P09 |
| `Rules/Survival/` | 빛 게이지(`SurvivalRules`·`LightPhase`), 자연 회복(`RegenPhase`), 샘터(`ShrineListener` — 샘을 마른 샘으로 `SetTile`), **빛열매 아이템 효과**(`FruitEffect` — `glow_fruit`·`small_glow_fruit`: 빛 게이지가 Survival 소유이고 Items → Survival 의존이 없으므로 여기, AD-48) | State, Map(`TileGrid` 읽기·`SetTile`), Content, Rules/Combat·Rules/Status(둘 다 `w.Rules.Combat`·`w.Rules.Status` 슬롯으로만 부름 — `using` 없음) | P09 |
| `Rules/Traps/` | 함정 4종 발동, 수동 발견, `Search`, 비밀 문 드러냄(`TrapRules.Reveal`) | State, Map, Rules/* (P08까지), Ai | P09 |
| `Rules/Boss/` | 보스 등록표·스크립트(`BossRules`, internal `MoundmotherScript`·`BellcrabScript` — 페이즈·강제·우선 소환·처치 순서·승리), 페이즈 전환 리스너(`BossPhaseListener`, DamageListener 300), 2페이즈 ATK(`BossPhaseStatSource`, StatSource 710), `summon` 기술 효과(`SummonMoveEffect`) — 공개 표면 AD-53 | State, Map, Content, Rules/*(Combat `MoveUse`, Movement `RuleCosts`, 그 밖은 `w.Rules` 슬롯), Ai(`Perception.BecomeHunting`), Gen(`SpawnRules.CreateWild`) | P10 |
| `Save/` | `SaveCodec`(버전 머리 + `WorldJson` 본문, `WorldDecoder`로 복원 — 모양·ID·**월드 불변식** 검사 → Session의 `LoadResult`, AD-54), `ProfileCodec`, 기록 갱신(`RecordKeeper`), `RunPersistence`(`Probe` = JSON 해석 + `saveVersion`만, 디코드 안 함), 호스트 저장 설치(`SaveInstall`) | State, Session, Json, Content, Map, Util, Commands, Events | P10 |
| `Query/` | 정보 보기(F-020 — 지형 이름·효과 문구는 `InfoQuery` 안의 한국어 표), 자동 조준 후보·던지기 미리보기(F-022 — "파티가 아는 직선", IC-15) | State, Map, Util, Content, Events(`WildAiState`), Rules/*(실제로 Combat `MoveShapes`·Recruit `RecruitRules`), **Session**(`Texts.ItemName` 하나 — 보이는 아이템 이름의 단일 출처, AD-46 ④·리뷰 013 1. Session은 Query를 참조하지 않음) | P11 |
| `Guides/` | 상황 가이드 G01~G12 판정(F-021), `GuideTracker`(호스트 관찰자 — 프로필을 `host.Persistence`·`host.Store`로 바로 씀), 설치 `GuidesInstall`(`guides`) | Session, State, Query(internal 도우미 포함), Events, Content | P11 |
| `Bot/` | 기준 봇(§13.2 + 대체 규칙 9), `BotRunner`, 밸런스 지표 집계(§13.1 — 목표 범위는 `BalanceReport` 상수) | Session, Query(internal 도우미 포함), State, Map, Util, Content, Commands, Events, Rules/*(Movement·Recruit), Ai(`ActionScoring`) | P11 |
| `Media/` | 픽셀아트 JSON 해석·검증, 소리 레시피 합성(PCM float 배열). **어떤 Core 모듈도 `Media`를 참조하지 않는다**(Runtime 전용 자료 해석기). `Content`는 필수 그림 ID 목록을 얻으려고 읽기만 한다(AD-28) | Util, Json, Content(읽기 전용) | P12 |

### 2.2 Runtime (`Unity/Assets/Game/Scripts/`, 어셈블리 `SpiritDepths.Runtime`)

| 폴더 / 네임스페이스 | 책임 | 작업 |
|---|---|---|
| `Bootstrap.cs` (`SpiritDepths.Runtime`) | 템플릿 진입점. `GameApp.Boot(AppOptions.Default())` 한 줄만 추가 | P12 |
| `Systems/` (`.Systems`) | `GameApp`(유일한 `Update`, `Boot`·시험 접점), `AppOptions`, `AppServices`, `AppWiring`(설치 진입점), `ContentBoot`(Resources → `ContentDb`), `FileSaveStore`(+ 시험 접점 `ISaveFileSystem`/`DiskSaveFileSystem`), `InputReader`/`InputFrame`/`GameKey`, `SoundBoard`(합성 → `AudioClip`), `SpriteBank`(픽셀아트 → `Sprite`), `WindowHost`(창 등록·입력 층), **IMGUI 바탕**: `UiRoot`(게임의 유일한 `OnGUI`), `UiItem`/`IUiLayer`(그릴 항목 모델), `IUiSkin`(스킨 접점 — `UiRoot.Skin`, null이면 내장 스타일, AD-32), `KoreanFont`(OS 한글 글꼴), `ShotTour`(CI 플레이어 화면 캡처, AD-25) | P12 |
| `Gameplay/` (`.Gameplay`) | `BoardView`(지형 텍스처·생물·아이템·장식 변형), `EventPlayer`(이벤트 재생·빨리 감기), `CameraRig`(주인공 칸을 HUD 안전 영역 `UiLayout.BoardSafeArea` 안에 둠 — SPIRITDEPTHS-028, 같은 Runtime 어셈블리 안의 Gameplay → UI 참조), `CellShade`, `InputMapper`(키 → 명령, F-024 표, 런 종료 뒤 입력 거름 — AD-41), 피해 숫자·탄 연출 | P12 |
| `Fx/` (`.Fx`, **계약 동기화 12**) | 연출 부품: 이징·트윈·연출 무작위·연출 설정·화면 페이더(058), 입자 풀·흔들림·떠오르는 글자·낱말 층·화면 번쩍임(060), 배너(062). `Systems`·Core만 참조(네임스페이스 규칙 — §15.2 끝). 재생·입력·보드·UI·소리의 바뀐 책임(클립 재생, 입력 버퍼·키 표, 11층 보드, 정수 UI 줌, 소리 풀·음악 전환)은 §15.2 표 | 058~068 |
| `UI/Kit/`, `UI/Screens/`, `UI/Hud/` (`.UI`) | IMGUI 스킨(`UiSkin : IUiSkin` — 코드 생성 텍스처·스타일, `ScreensInstall`이 `UiRoot.Skin`에 넣음), 배치 순수 함수(`UiLayout`), 항목 이름(`UiNames`)·스타일 번호(`UiStyles`)·항목 도우미(`UiItems` — 게이지 관례 AD-45), 화면 흐름(`ScreenFlow : IScreenFlow`), 타이틀(기록 패널 `title-records` 포함)·스타터 선택(새 런 확인 모달 포함)·결과·HUD·전체 로그 창(`LogWindow` = `WindowId.Log`, P14 소유 — AD-45), ShotTour 화면 장면 등록. **`UI/Hud` → `UI/Cursor` 참조 하나(AD-64, SPIRITDEPTHS-047)**: HUD 기술 버튼이 `WindowHost.Get(WindowId.Cursor) as CursorWindow`로 `BeginAim`을 부른다(같은 어셈블리·네임스페이스 — 등록 안 됐으면 null이라 바로 `UseMove`) | P14 |
| `UI/Windows/`, `UI/Cursor/`, `UI/Info/`, `UI/Menus/` (`.UI`) | 가방·행동 메뉴·파티 창·선택 모달·보내기 확인·Esc 메뉴·설정·조준/던지기 커서·정보 패널·가이드 알림·보스 HP 막대(`hud-boss` 자리 — P14 `UiLayout.Hud`가 예약)·호버 툴팁. 공통 `WindowContext`(명령 길·창 참조·시계)·`WindowBase`. `WindowId.Log`는 등록하지 않는다(P14 소유, AD-45). 공개 표면·층 순서는 IC-18 P15 절(AD-60) | P15 |

데이터·아트·소리 파일(content-designer): `Data/Resources/Content/*.json`(P02), `Art/Resources/Art/*.json`, `Audio/Resources/Audio/*.json`(P13).

## 3. 의존 방향과 확장 지점

### 3.1 방향 (화살표 = "참조한다", 순환 없음 — 예외 하나: `GameSession.Testing` → `SessionTestHooks`, 같은 어셈블리, CODING_CONVENTION §1.2)

```
Util ◀─ Json ◀─ Content ◀──────────────┐
  ▲       ▲                            │
  ├─ Commands ◀─ Events ◀──────────────┤
  └─ Map ◀────────────────────────── State (+RuleSet 인터페이스)
                                       ▲
                Rules/Stats ───────────┤
                Rules/Movement ────────┤
                Session ◀── Testing    │   Session은 Rules/Movement·Stats만 직접 참조하고,
                   ▲                   │   나머지 규칙은 RuleSet(인터페이스·리스너)으로만 부른다.
                   │                   │   (유일한 역방향: GameSession.Testing 속성의 반환 타입 SessionTestHooks, W2-01)
     Rules/Combat·Status·Moves ────────┤
     Ai ───────────────────────────────┤   (뒤 작업 모듈은 앞 작업 모듈의 공개 클래스를 직접 써도 된다:
     Gen ──────────────────────────────┤    Ai → Rules/Combat, Items → Rules/Growth …)
     Rules/Growth·Recruit·Inventory ───┤   (Recruit → Ai, Inventory → Rules/Movement: AD-46)
     Rules/Items·Survival·Traps ───────┤
     Rules/Boss ───────────────────────┤
     Save ─▶ Session (LoadResult·IRunPersistence) ◀ GameHost가 인터페이스로 호출 (AD-30)
     Query ─▶ Session (Texts.ItemName 하나, AD-46 ④)      Query ◀─ Guides, Bot (Guides·Bot ─▶ Session도)
Media ─▶ Util, Json, Content(읽기 전용)   (어떤 Core 모듈도 Media를 참조하지 않음)

Runtime ─▶ Core (Session, State, Query, Media, Commands, Events, Content)
Tests/EditMode/Core ─▶ Core 전부 (UnityEngine 금지)
Tests/PlayMode ─▶ Runtime, Core
```

### 3.2 왜 `RuleSet`인가 (작업 순서와 의존 방향을 맞추는 방법)

턴 엔진(P04)은 전투(P05)·AI(P06)·생성(P07)·아이템(P09)보다 먼저 만들어지지만 그것들을 불러야 한다. 그래서 **앞 모듈이 뒤 모듈을 부르는 곳만** `State/RuleSet`의 인터페이스·리스너 목록으로 연다(IC-08).
뒤 모듈은 자기 폴더의 **설치 파일**(`<모듈>Install.cs`)에서 `RuleSetFactory`의 partial 메서드를 구현해 자기를 끼운다. 설치 파일은 물리적으로 그 모듈 폴더에 있지만 네임스페이스는 `SpiritDepths.Core.Session`이다(CODING_CONVENTION의 유일한 예외). 이렇게 하면

- 어떤 작업도 다른 작업의 파일을 고치지 않는다(범위가 겹치지 않음).
- 어느 단계에서도 컴파일된다(구현 없는 partial void 메서드는 호출째 사라짐).
- 그 대가로 "설치가 빠져도 조용하다"는 위험이 있으므로 **설치 표시로 크게 실패하게 한다**(AD-23): 설치 메서드 본문의 첫 줄은 `r.MarkInstalled("<모듈>")`이고(같은 이름 두 번 → `InvalidOperationException`), 각 모듈 작업은 `RuleSetFactory.CreateDefault().InstalledModules`에 자기 이름이 있음을 시험한다. P11 완전성 시험은 13개 이름(`session` + IC-08의 12개) 전부를 단언한다. 호스트 설치(`HostWiring`)는 이미 동결된 `RuleSet`이 아니라 `GameHost.MarkInstalled`/`InstalledModules`에 표시한다(`persistence`·`guides`, AD-33). Runtime `AppWiring`도 같은 방식(`AppServices.InstalledModules`, IC-18).
- 아직 없는 모듈은 `RuleSet`의 빈 기본값(Null 구현)으로 돈다: AI 없음 → 야생은 기다리기, 생성 없음 → `FallbackFloorBuilder`의 빈 방, 회복·빛 없음 등.

열리는 지점(전부 IC-08): `ICombatRules`(이동 중 부딪힘 공격·피해 입구), `IStatusRules`(차례 시작 강제 기다리기·비용 배율·상태 적용 입구), `IFloorBuilder`(런 준비·층 생성), `IGrowthRules`(경험치 주기·배우기 대기 큐 처리 — 턴 엔진과 시험 훅 `GiveExp`가 부름, AD-31), `IAiBrain`(두뇌 ID별), `IReviver`(되살림 등잔), 순서 있는 목록 `TimePhases`·`StatSources`·`MovementListeners`·`DamageListeners`·`KillRewards`, 등록표 `CommandHandlers`·`MoveEffects`·`ItemEffects`, 호스트 쪽 `IRunPersistence`·`IStepObserver`(GameHost).
그 밖의 ID 등록(상태 행동·방 페인터·함정·보스 스크립트)은 각 모듈 안의 등록표이고, 모듈이 `RuleSet.SubCatalogs`에 넣으면 `RuleSet` 자체(`IBehaviourCatalog` 구현)가 검증기에 알린다.

**행동 객체는 상태가 없다**(모든 상태는 `World`). 그래서 `RuleSet`은 한 번 만들고 `Freeze()`한 뒤 여러 세션이 공유해도 된다(병렬 시뮬레이션 안전).

## 4. 시뮬레이션 루프

### 4.1 명령 → 진행 → 이벤트

```
Runtime/봇/시험 ──Submit(cmd)──▶ GameHost ──▶ GameSession
                                               1. 공통 거부: RunEnded → LearnPending → ItemChoicePending (R-029)
                                               2. 명령 처리기(RuleSet.CommandHandlers[kind]).Validate → 거부면 상태·시각 불변, CommandRejected
                                               3. Execute: 주인공 행동(시각 소비) 또는 시각 0 명령
                                               4. 배우기 대기 큐 처리(§4.4, RuleSet.Growth.ProcessLearnQueue) → 대기면 멈춤
                                               5. TurnEngine.Advance(): 주인공 입력이 필요해질 때까지 진행
                                               5a. 런 종료 알림(AD-35): 이번 단계에 런이 끝났으면(Run.EndPending) 사인 문장 → Run.DeathCause,
                                                   RunEndedEvent 발행(그 단계의 마지막 규칙 이벤트)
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
        Growth.ProcessLearnQueue(그을음 등으로 야생이 쓰러진 경우) → 대기면 return; continue
    Now = tAct
    actor = 주인공(NextTime==Now) ▸ 동료(영입 순) ▸ 야생(Id 오름차순 = 생성 순)
    if actor.IsHero:
        if StatusRules.ConsumeForcedWait(hero) → continue                    // 멍함·꾸벅잠: 1 감소 + 기다리기 비용까지 처리됨
        if Automation 진행 중 → return AutoActive (Session.Continue가 다음 걸음)
        return AwaitingCommand
    else:
        if !StatusRules.ConsumeForcedWait(actor):
            RuleSet.Brains[actor.BrainId].TakeTurn(world, actor)            // 두뇌가 반드시 시각을 쓴다 (없으면 기다리기)
        Growth.ProcessLearnQueue(이 행동으로 야생이 쓰러진 경우) → 대기면 return
```

- `TimePhases[*].Run(tEvt)`는 **모든 사건 시각**에 불린다 — 정수 시각뿐 아니라 어느 단계든 알린 소수 시각(상태 틱)과 `ApplyAt` 시각에도. 그래서 정수 턴 작업(자연 회복·빛·재출현·집중 카운트)은 `t.IsWhole`을 먼저 확인한다(QA 006 OBS-2, IC-08 호출 규칙, AD-42).
- 시작 시각(새 런 0, 시험 `Time(t)`)의 시각 사건은 이미 처리된 것으로 본다(`TimeEventsDoneAt = 시작 시각`). 그래서 시각 0에 자연 회복이 일어나지 않는다(F-016 AC-03). (AD-19)
- 같은 시각에 생긴 생물(재출현·소환·층 생성)은 `NextTime = t + 1.0`이므로 그 시각에 행동하지 않는다(R-002).
- `Descend`는 시각 0이고 주인공의 `NextTime`을 바꾸지 않으므로, 도착 직후 바로 주인공 차례다. 그래서 **`FloorEntered`는 언제나 그 단계의 마지막 규칙 이벤트**다(로그·가이드 이벤트 제외).
- 행동 비용 = 기본 비용 × 배율(빠른 종 이동 50%, `IStatusRules.CostPercent`: 신속 50%·둔화 200%, 곱). 모두 0.25의 정수배(AD-02).

### 4.3 피해·쓰러짐 처리 순서

- 피해의 단일 입구 = `ICombatRules.ApplyDamage(world, target, amount, cause, source, detailId, deferFaint)`. `detailId` = 기술 Id(`Attack` — 기본 공격은 `bump`)·함정 Id(`Trap`)·그 밖 null(AD-35).
  1. HP 감소, `HpChanged` 이벤트.
  2. `DamageListeners`를 `Order` 순으로: 꾸벅잠 제거(P05, 100) → 야생 깨어남·쫓음·마지막 본 칸·특성 도망(P06, 200) → 보스 페이즈 전환(P10, 300, HP > 0일 때만).
  3. HP 0이면: 공격 행동 중(`deferFaint`)이면 목록(`World.AddPendingFaint` — 대상·원인·출처 종·세부, 한 행동 안에서만 사는 internal 목록, 저장 안 함, AD-35)에 모아 두고 **모든 대상의 ①~③이 끝난 뒤 대상 순서대로** 처리(R-008). 시각 사건·함정·빛 피해는 즉시 처리.
- 쓰러짐 처리(`ResolveFaint`, P05): 주인공 → `IReviver.TryRevive`(P09 등잔) 실패 시 `w.EndInDefeat(cause, sourceSpeciesId, detailId)`(그 HP를 0으로 만든 피해의 값 — 구조화 사인, AD-35). 문장(`Run.DeathCause`)과 `RunEndedEvent`는 Session이 그 단계 끝에 만든다(§4.1 5a). 런이 끝나면 남은 쓰러짐·시각 사건은 처리하지 않는다(R-002·R-027). 동료 → 파티 제거, 매듭을 그 칸에. 야생 → 보스면 `IBossRules.OnDefeated`(P10), 아니면 소환물 제외하고 `KillRewards` 순서(경험치 P08 → 드롭 굴림 P09).
- 기술 대상마다 ① 명중 d100 → ② V → 피해 → 리스너 → ③ 효과 d100(살아 있을 때). ②에서 `AttackResolved`는 그 피해의 `HpChanged` **바로 앞**에 나온다(`HpAfter` = 피해 뒤 HP — CODING_CONVENTION §1.8의 유일한 예외, AD-36). 자신·아군·소환 기술은 `AttackResolved`를 내지 않는다. 보스 2페이즈 전환이 ②의 리스너에서 일어난 뒤 ③이 굴려진다(벼락종게 상태 제거 후 새 효과 적용 가능).

### 4.4 선택 대기

- **기술 배우기**(R-013): 레벨업은 그 자리에서 끝까지 처리하고(능력치·진화 포함), 배울 기술은 `PendingState.LearnQueue`에 (파티원, 기술) 순서대로 쌓는다. 행동 하나가 끝나 다음 행동자에게 넘어가기 전에 큐를 앞에서부터 처리한다: 이미 앎 → 건너뜀, 빈 슬롯 → 자동 배움, 가득 → **대기**(멈춤). `LearnChoice`가 오면 이어서 처리한다. 대기 중 시각이 흐르지 않는다. (AD-16 — 결과는 "레벨마다 즉시 처리"와 같고, 진화 이벤트가 배우기 이벤트보다 먼저 기록되는 것만 다르다.)
- **아이템 대상**(R-022): `UseItem(부적)`이 부적을 소비·식별하고 후보 ≥ 2면 `PendingState.ItemChoice`를 만들고 멈춘다. 주인공의 다음 행동 시각은 읽을 때 이미 늘어 있다.
- 두 대기는 저장·복원된다(DS-20).

### 4.5 자동 행동 (Travel / Rest, R-010·R-019·F-023)

- `Submit(Travel(cell))`: 시작 검사(기억에 없음·경로 없음 → `NoPath`) 뒤 **첫 걸음**을 실행하고 진행한다. 멈출 조건이 없으면 상태 `AutoActive`. Runtime은 이벤트 재생이 끝나면 `Continue()`로 다음 걸음을, 아무 키·클릭이 들어오면 `StopAuto()`를 부른다. 봇·시험은 `RunAuto()`(멈출 때까지 `Continue`).
- 멈춤 조건 1~7은 **이번 걸음의 이벤트와 시야**만으로 판정한다(`CreatureSpawned`·시야 집합, `HpChanged`(파티·감소), `StatusApplied`(파티·나쁨), `LightChanged`(경계), `LearnChoiceRequired`·`ItemChoiceRequired`·`Evolved`·`LeveledUp`·`CreatureFainted`(동료), `TrapRevealed`·`TrapTriggered`, 다음 걸음 후보 없음). 그래서 P04가 만든 자동 행동이 뒤 모듈의 기능에도 그대로 맞는다.
- **계약 동기화 12(055 → 059, IC-19c)**: 자동 행동 종류에 **`Approach(wild)`**(다가가 공격 — 이미 인접하면 자동 행동 없이 `Move` 공격 경로로 기본 공격 한 번(꽁꽁이어도 — 꽁꽁은 첫 걸음만 거부), 매 걸음 F-023 조건 1~6(조건 2는 대상 제외) → 대상 잃음(`TargetLost`) → 인접하면 기본 공격 한 번으로 끝(`AutoStopped` 없음) → 7)을 더하고, `Travel(cell, thenDescend)`는 도착 → 도착 줍기 → (보이는 야생 없음·런 진행·선택 대기 없음이면) `Descend`. `Rest`는 보이는 깬 야생·인접 야생이면 시작 거부(`EnemyInSight`), 진행 중 깬 야생이 보이면 `AwakeWild`로 끝. 플레이어의 `Move(dir, pickup)`은 다음 명령 요청 때 R-031 ① 조건으로 줍는다. 봇은 이 변경을 쓰지 않는다(Sim 불변).
- 자동 행동 상태는 저장하지 않는다. 저장 직전 `StopAuto()`(Runtime의 저장 경로가 먼저 부름).

## 5. 이벤트 흐름과 Runtime 재생

> **계약 동기화 12(SPIRITDEPTHS-057)**: 이 절의 옛 문장 — 연출 길이 "이동 0.12초/빠름 0.06초, 공격 0.2초, 피해 숫자 60% 지점"과 "**입력이 오면** 남은 연출을 즉시 끝내고(`FinishAll`) 그 입력을 다음 명령으로 처리" — 은 055·PRESENTATION_SPECS로 **대체되었다**: 클립 재생(이동 0.10초, 시간은 PRESENTATION §1.9), 타격 순간 훅, 입력 버퍼(입력은 막음 클립을 자르지 않음, `FinishAll`은 창을 여는 입력·화면 전환만). 새 구조는 **§15.3**, 시그니처는 IC-21c·d(AD-71).

- Core는 `StepResult.Events`(시간순)를 돌려주고 끝. Runtime `EventPlayer`가 이벤트를 클립으로 나눠 재생한다(§15.3).
- 재생이 끝나면(또는 창을 여는 입력으로 `FinishAll`) `BoardView.SyncFromWorld()`가 `World`를 읽어 위치·HP·시야·기억을 정확히 맞춘다. 그래서 연출이 틀려도 최종 화면은 규칙과 같다.
- 자동 행동 중이면 입력은 `StopAuto()`만 한다(F-023 AC-09).
- 소리는 이벤트를 듣기만 한다(`SoundBoard`, IC-21f). 음량 0·장치 없음·합성 실패여도 명령 결과는 같다(F-024 AC-06).

## 6. 결정성과 난수 (R-001)

### 6.1 흐름

| R-001 흐름 | 구현 (`Util/Seeds`) | 시드 (`Seeds.Create`) | 저장 |
|---|---|---|---|
| 층 생성 흐름 | 층 N의 **시도 k**마다 새 `RngStream` | `(runSeed, Gen, a = N, b = k)` | 안 함(층 생성은 도착 때 끝남) |
| 진행 흐름 | 런 전체 하나 | `(runSeed, Progress, 0, 0)` | `Pcg32` 상태 저장 |
| 런 준비 | 새 런에서 한 번 | `(runSeed, Setup, 0, 0)` | 안 함(결과 = 미확인 배정·등잔 층을 저장) |
| 장식 흐름 | 층마다. Core가 정의만 한다(`Core/Util/StreamKind.cs:9` `Cosmetic = 4`, `Seeds.cs:9`). **066부터 Runtime도 쓰지 않는다** — 타일 변형은 `Autotile.CellHash`(DATA_STRUCTURE DS-33 "고르는 규칙"); 자리만 남긴 예약 흐름(계약 동기화 14, 리뷰 086 W-2) | `(runSeed, Cosmetic, a = N, 0)` | 안 함(다시 만들 수 있음) |

- PRNG = **PCG32 (XSH-RR, 64비트 상태)**, 시드 파생 = SplitMix64(정확한 식은 IC-01). 정수 연산만 쓰므로 어느 플랫폼(dotnet·Mono·IL2CPP)에서나 같은 값.
- 굴림 함수: `D100()` = 1 + Below(100), `Variance()` = 90 + Below(21), `Below(n)` = PCG 표준 거절 방식. 균등 선택은 항상 결정적 순서의 목록(`(y, x)` 오름차순 칸, 정의 순서 ID)에서 인덱스를 뽑는다.
- **다시 생성(R-020)의 결정**(R-03이 맡긴 것): 시도마다 `(층, 시도 번호)`로 **다시 시드**한다. 생성 상태(`GenState` 덱·보장 남은 수)와 그 층 출현 덱은 시도 시작 전에 복제해 두고 실패하면 버린다. 그래서 N층 결과 = f(런 시드, 스타터, N, 그 층 시작 때의 생성 상태)이고, 생성 상태는 1→N 순서로만 바뀌므로 R-001을 만족한다. 시도 상한 = `rooms.json` `layout.maxAttempts`(100, 넘으면 `GenerationFailedException(floor, attempts, lastViolation)` — 버그 신호, Sim 시험이 잡음, IC-12). (AD-03)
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

- 저장 칸 1개 = `run.json`, 기록·설정 = `profile.json`, 위치 `Application.persistentDataPath`(플레이어). Core는 문자열만 다룬다(`ISaveStore`).
- `FileSaveStore` 쓰기 순서(W-08 — netstandard2.1에는 `File.Move(…, overwrite)`가 없다): ① `<이름>.json.tmp`에 UTF-8(BOM 없음)로 전부 쓴다 → ② 대상이 있으면 `File.Replace(tmp, 대상, null)`, 없으면 `File.Move(tmp, 대상)` → ③ **대상이 있었고** ②의 Replace가 `IOException`·`PlatformNotSupportedException`(`UnauthorizedAccessException` 제외)일 때만: 남은 `<이름>.json.bak`을 지우고 `File.Move(대상, bak)` → `File.Move(tmp, 대상)` → `File.Delete(bak)`. 그 밖의 ①·② 실패(대상이 없던 Move 실패, `UnauthorizedAccessException` 등)는 `.tmp`를 지우려 한 뒤 포기(`write` 경고). ③의 뒤 단계가 실패하면 `.bak`을 대상으로 되돌리고(실패하면 `rollback` 경고 — 다음 시작의 복구가 되돌림) `.tmp`를 지우려 한 뒤 포기, ③ 마지막 `.bak` 지우기 실패는 `cleanup` 경고뿐(대상은 완전함). 정확한 단계·경고 종류는 IC-18 `FileSaveStore`가 기준이다(리뷰 026 W-1). 대상을 먼저 지우지 않으므로 어느 순간에 멈춰도 완전한 사본(대상 또는 `.bak`)이 남는다(W2-05, AD-34). **생성자 복구**(이름마다): 대상 없음 + `.bak` 있음 → `.bak`을 대상으로 옮김(마지막으로 완성된 저장), 대상·`.bak` 둘 다 있음 → `.bak` 지움, 그 뒤 남은 `.tmp`는 쓰다 끊긴 것이므로 지운다(내용을 믿지 않음). 읽기는 대상 파일만. **입출력 예외**(`IOException`·`UnauthorizedAccessException`, ③ 실패 포함)는 `FileSaveStore` 안에서 잡아 경고 한 번(종류별) — 쓰기는 `.tmp`를 지우려 한 뒤 포기(이전 파일 그대로), 읽기는 null(저장·프로필 없음으로 취급). Core `GameHost`까지 예외가 올라가지 않는다. 루트 폴더는 생성자 인자(시험은 임시 폴더, §9 "시험 접점").
- `SaveCodec.Encode(World)` = `{saveVersion, gameVersion, world}`이고 `world` 본문은 `WorldJson`(P03 — 모든 필드를 정의한 모듈이 직렬화도 맡음)이 만든 정식 JSON: 키 순서 고정, 숫자 불변 문화권, 공백 없음, 컬렉션은 정해진 순서(생물 Id 순, 칸 인덱스 순, 정의 순서). 내용: 버전 1, 런 정보, 시각, `TimeEventsDoneAt`, 다음 생물 Id, 진행 흐름 PCG 상태, 현재 층 전부(타일·기억·함정·바닥 더미·출현 덱·재출현 기준·생성 진단), 모든 생물(상태·재사용·AI 필드 포함), 파티, 가방, 빛, 식별·미확인 배정, 생성 상태(모든 덱·보장 남은 수·등잔 층), 드롭 덱, 선택 대기, 로그 100줄, 직전 조준 대상. 전체 필드는 DS-20.
- 저장하지 않는 것: `ContentDb`·`RuleSet`(다시 로드), 시험 훅(강제 굴림·`ApplyAt`, `…ForTests` 훅), 자동 행동, 시야 캐시(불러온 뒤 다시 계산), 작업 공간(`World.PathBuffer` AD-38, 칸별 생물 색인 AD-43). 전체 목록은 DS-20 "저장하지 않는 것".
- `SaveCodec.Decode` → `LoadResult{Ok | Version | Corrupt}`(타입은 Session 소유 — IC-14a, AD-30). 버전 ≠ 1이면 월드를 만들지 않고 `Version`(F-019 AC-04). 알 수 없는 ID·모양 오류는 `Corrupt` — UI는 둘 다 "이어할 수 없는 저장"(삭제만, 기록에 넣지 않음, F-019 AC-07·AC-10).
- **불러오기 경로는 예외를 던지지 않는다(AD-54, P10)**: 저장 파일은 믿을 수 없는 입력이다. ① `WorldDecoder`는 모양·ID뿐 아니라 엔진이 믿는 **월드 불변식**(층 크기 상한·할당 전 행 검사, 층 번호, 생물 칸·시각, 주인공, 존재해야 하는 참조와 나눠 준 Id면 되는 참조)을 검사해 `Corrupt`로 돌린다(전체 목록 IC-14b·DS-20). ② `GameHost`는 코덱의 모든 예외와 `ContinueRun`의 `FromWorld`·`Start` 예외를 `Failure(Corrupt)`로 바꾸고 `Session`을 그대로 둔다. ③ `Probe`(시작 때 `SaveStatus`)는 파일 전체를 JSON으로 **해석**하고 `saveVersion`만 본다 — `WorldDecoder`는 돌리지 않는다. JSON이 아니거나(잘린 파일 등) 버전이 없으면 `Incompatible`(이어하기 안 보임), 디코드에 실패하는 **올바른 JSON v1 저장**은 `Resumable`로 보이고 이어하기에서야 `Corrupt`. ④ 새 런은 디코드할 수 없는 저장을 **포기 기록 없이** 지운다(기록할 월드가 없음). ⑤ **이어하기 거부 규칙(AD-57, SPIRITDEPTHS-040)**: 디코드된 월드도 곧바로 시작하지 않는다 — `GameHost`의 한 검사 `TryResume`(`ResumeProblem` → `FromWorld` + `Start` → 런이 끝나지 않음)이 끝난 런(편집된 승리·패배), 주인공 차례 > now + 64턴, 강제 대기 > 64회, `Start` 예외, `Start` 중 런 종료를 `Corrupt`로 거부한다(아무것도 기록하지 않음). `NewRun`은 이 검사를 통과하는 저장만 포기로 기록하고, 나머지는 기록 없이 지운다(④의 확장). ⑥ 디코더는 대기 아이템 선택의 후보를 먼저 선형으로 묶은 뒤(파티원·가방 종류, 중복 없음) 후보마다 `ApplyChoice`를 작업용 디코드 월드에 시험한다 — 복원 중 규칙 실행 금지의 유일한 예외(IC-14b).
- **상태 지문**: 같은 상태 ⇔ 같은 `WorldJson.Encode` 문자열(`GameSession.Fingerprint()`, P03부터 모든 작업이 씀). F-001 AC-03, F-011 AC-02, F-019 AC-01·AC-02·AC-08 시험은 지문을 비교한다.
- 저장 시점은 `GameHost`가 정한다: 층 도착(`FloorEntered`가 있는 단계 뒤), `SaveNow()`(저장하고 타이틀로·끄기·창 닫기), 런 종료 시 삭제 + 기록 갱신, 이어할 수 있는 저장(디코드 성공 + `TryResume` 통과 — `ContinueRun`이 재개할 저장)이 있는데 새 런 → "포기" 기록 후 삭제, 그 밖의 저장은 기록 없이 삭제(위 ④·⑤).
- 버전 필드는 첫날부터 쓴다. v2가 생기면 `SaveCodec`에 마이그레이션을 추가할 자리가 있으나 v1은 기획 결정대로 거부한다(DECISIONS 2026-12-01).

## 9. Runtime 구조

> **계약 동기화 12(SPIRITDEPTHS-057)**: 아래 문장 중 프레임 순서(입력 → `FinishAll`), 보드(텍스처 하나 + 음영, `sortingOrder` 6개), 카메라(지도 가장자리에서 멈춤 + 안전 영역), UI 배율(기준 1280×720 소수 배율), 입력(고정 키), 소리(단계당 한 번), 설정(7가지, Boot·AttachHost에서만 적용)은 **§15.3·§15.4가 대체한다**(IC-21a 대체 표). 나머지(진입·시험 접점·IMGUI·화면 흐름·ShotTour·세이브·창)는 그대로다.

- **진입**: `Bootstrap`(템플릿) → `GameApp.Boot(AppOptions.Default())`. `Boot`는 `[GameApp]` 오브젝트에 `GameApp`·`UiRoot`를 붙이고, 콘텐츠를 읽고(오류면 오류 화면), `GameHost`를 만들고, `AppWiring.Install(services)`(IC-18)를 **명시적으로** 부른다. 그 뒤 `services.Screens`가 있으면(P14 설치) 타이틀, 없으면 P12의 임시 진입(고정 스타터로 바로 새 런) + 경고 로그 한 줄. `GameApp`이 유일한 `MonoBehaviour.Update` 소유자: `InputReader.Read()` → `ProcessFrame(frame, dt)` = `WindowHost`(맨 위 창이 입력을 먹음) → `InputMapper`(게임 화면) → `GameHost.Submit` → `EventPlayer.Enqueue` → `EventPlayer.Tick(dt)`·`BoardView.Tick(dt)`·`SoundBoard.Tick` → `UiRoot.Refresh()`. `Time.deltaTime`을 읽는 곳은 `GameApp.Update` 한 곳.
- **시험 접점(AD-24, IC-18)**: `GameApp.Boot(AppOptions)`는 이미 있는 앱(Bootstrap이 만든 것 포함)을 없애고 새로 만든다. `AppOptions.ForTests(store)`는 `MemorySaveStore`·자동 `Update` 끔(시험이 `ProcessFrame(frame, dt)`로 직접 진행)·고정 시드. `GameApp.AttachHost(GameHost)`는 호스트(시험·ShotTour는 `ScenarioBuilder` 세션을 `GameHost.Attach`로 감싼 것, P14 `ScreenFlow`는 새 런·이어하기 뒤의 같은 호스트)를 붙여 게임(또는 끝난 런이면 결과, 세션이 없으면 타이틀) 화면을 띄운다. `Boot`·`AttachHost`·`UiRoot.Click`은 끝에 `UiRoot.Refresh()`를 부르고, 시험 `TearDown`은 `GameApp.Shutdown()`(옛 앱의 늦은 `OnDestroy`가 새 `Current`를 지우지 않음, W2-03·W2-04). 저장 폴더: 에디터(`Application.isEditor` — PlayMode 시험 포함)에서 `AppOptions.Default()`의 `FileSaveStore`는 `Application.temporaryCachePath/EditorSave`를 쓴다. 그래서 Bootstrap이 시험 시작 때 자동으로 만든 앱도 실제 저장 폴더를 건드리지 않는다. 규칙: **PlayMode 시험은 실제 `persistentDataPath`를 읽거나 쓰지 않는다**(`FileSaveStore` 자체 시험은 임시 폴더를 만들고 `TearDown`에서 지움).
- **보드**: 1칸 = 1 월드 단위, 스프라이트 16 px(PPU 16), 점 필터, 정수 배율 정사영 카메라(주인공 따라가기, 지도 가장자리에서 멈춤, 작은 지도는 가운데). **HUD 안전 영역(SPIRITDEPTHS-028)**: 가장자리 고정 뒤 카메라는 주인공 칸이 `UiLayout.BoardSafeArea`(어떤 HUD 패널도 덮지 않는 사각형 하나) 안에 오도록 축마다 필요한 만큼만 더 움직인다 — 그래서 맵 가장자리·모서리 근처에서는 **카메라가 맵 가장자리를 넘어** HUD 아래에 검은 여백이 생길 수 있다(주인공이 패널에 가려지는 것보다 낫다). 연속 함수라 카메라가 튀지 않고, 안전 영역은 화면 크기마다 캐시한다(IC-18 `CameraRig`). 지형은 층마다 `Texture2D` 하나(640×480)에 칸 단위로 그리고 시야/기억 음영을 덮는다(바뀐 칸만 다시 그림). 생물·아이템·연출은 `SpriteRenderer` 풀. 정렬: 지형 0 < 보스 2×2 그림 5 < 아이템 10 < 생물 20 < 연출 30 < 커서 40(CONTENT §14 "이웃 칸 생물·아이템·커서는 보스 그림 위").
- **UI (AD-11 개정)**: **IMGUI, 코드로 구성**. 게임 전체에서 `OnGUI`는 `UiRoot` 하나다. 화면·HUD·창(`IUiLayer`)은 `Refresh()` 때(= `OnGUI` 밖에서) 그릴 항목 목록(`UiItem`: 이름·사각형·문자열·종류·동작)을 만들고, `OnGUI`는 그 목록을 그리기만 한다(`GUILayout` 금지, 사각형은 `UiLayout`이 계산). 이유: (1) 코드만으로 만든 UI Toolkit 패널은 `PanelSettings`의 테마 스타일시트(에디터에서 만든 에셋)가 없으면 기본 컨트롤 모양과 글꼴이 정해지지 않고, 런타임 기본 테마를 코드로 얻는 길이 없다(Sandbox `ScoreView`가 같은 이유로 IMGUI를 택함). (2) Origami는 IMGUI + `Font.CreateDynamicFontFromOSFont`(맑은 고딕) 조합으로 CI Windows 플레이어(WARP) 화면 캡처에서 한글 HUD가 그려진 것을 확인했다(리뷰 ORIGAMI-022 "player/desk.png"). (3) 배치 모드 에디터는 `OnGUI`를 부르지 않으므로(Origami DECISIONS 2026-11-27) 시험은 항목 모델(`UiRoot.Find(name)`·`Click(name)`)과 배치 순수 함수로 하고, 실제 그림은 ShotTour 캡처로 본다. 한글 글꼴은 `KoreanFont`(Origami와 같은 후보 목록: Malgun Gothic → Apple SD Gothic Neo → Noto Sans CJK KR → NanumGothic → Arial, 설치된 이름만 요청, 실패하면 null → 기본 글꼴, 오류 로그 없음). 기준 해상도 1280×720, 배율 = min(w/1280, h/720)을 0.75 이상으로 자름, 글자 크기 = round(기준 × 배율).
- **화면 흐름(P14 `ScreenFlow`, AD-45)**: 타이틀 → "새 런"은 **언제나** 스타터 선택 화면 → 스타터를 고르는 순간 이어할 수 있는 저장(`SaveStatus == SaveSlotStatus.Resumable`)이 있으면 스타터 화면 위 확인 모달(`modal-new-run`), 없으면 바로 시작 → 게임 → 결과 → "다시 하기"(스타터 선택) 또는 "타이틀로". 확인 → `GameHost.NewRun`이 옛 런을 포기로 기록하고(ContinueRun이 재개할 저장일 때만 — 디코드 Ok + `TryResume` 통과, AD-57) 저장을 지운다(R-028·F-019 AC-06), 취소·뒤로 → 저장 유지. 런을 떠날 때(타이틀·스타터 화면으로) 진행 중인 런은 `SaveNow` 뒤 `CloseRun`(끝난 런은 저장 없음) — P15 "저장하고 타이틀로"는 `IScreenFlow.ShowTitle()`만 부르고 따로 저장하지 않는다. UI에서 시작·이어한 런의 첫 단계(도착·`Session.Start` 결과)도 `EventPlayer`로 재생한다. **이어하기 실패 뒤(AD-55, 리뷰 012 W-1 — SPIRITDEPTHS-017이 구현)**: `SaveStatus`는 디코드하지 않은 값(JSON 해석 + `saveVersion`)이라, 올바른 JSON v1 저장의 이어하기가 `Corrupt`가 되어도(이어할 수 없는 저장 — 디코드 실패 또는 `TryResume` 거부, AD-57) `Resumable`로 남는다. 그때(`ScreenFlow.ContinueFailed == true`) 스타터를 고르면 포기 확인 모달을 **열지 않고** 바로 새 런을 시작해야 한다 — `GameHost.NewRun`은 그 저장을 포기 기록 없이 지우므로 "옛 런을 포기로 기록" 확인은 사실과 다르다.
- **화면 배치 시험(F-024 AC-02, AD-25)**: 배치는 순수 함수 `UiLayout.Hud(int width, int height)`(P14)가 이름 → 사각형 표를 돌려주고 `UiRoot`는 그 사각형에 그린다. PlayMode 시험이 이 함수를 **1920×1080, 1280×720, 1024×720(CI 플레이어 창 크기), 1280×800(16:10), 1024×768(4:3)**에서 불러 모든 항목이 화면 안이고 서로 겹치지 않음을 검사한다(배치 모드에서 `Screen.SetResolution`은 효과가 없으므로 해상도를 실제로 바꾸지 않는다). 비 16:9 크기에서는 왼쪽·오른쪽·아래 고정 영역이 실제로 다른 위치가 된다. "스크린숏 검사"는 ShotTour가 CI Windows 플레이어에서 찍은 게임 화면(창 1280×720 요청 — 러너 화면 때문에 실제로는 1024×720일 수 있음)으로 하고, 1920×1080 실제 화면은 사용자 플레이테스트 항목이다.
- **플레이어 캡처(ShotTour, AD-25)**: `Systems/ShotTour.cs`(P12)는 Origami와 같은 인자 `-origami-shots <폴더>`(스튜디오 `unity.yml`이 고정으로 넘기는 이름)가 있을 때만 켜진다. `AppServices.ShotPoses`에 등록된 장면을 차례로 만들고(각 장면 = 이름 + 상태를 만드는 동작), 렌더된 프레임 10개(첫 장면)·5개를 기다려 `ScreenCapture`로 `<이름>.png`를 저장하고, `shots.json`을 쓰고, 종료 코드 0으로 끝낸다(제한 180초, 실패 2, 시간 초과 3). P12는 `board`(임시 진입 1층), P14는 `title`·`starter`·`game`·`result`, P15는 `bag`·`info`를 설치 파일에서 등록한다. `ShotTour.cs`가 생기면 `check_shots.py --games-with-tour`가 이 게임을 고르므로 `unity.yml`의 `screenshots` 작업(Windows, D3D11/WARP)이 돈다. 한글이 실제로 그려졌는지는 리뷰어가 `player/*.png`를 열어 확인하고 리뷰 보고에 적는다(픽셀 검사는 보고 전용).
- **입력**: 레거시 Input Manager만(`Input.GetKeyDown`…), 읽는 곳은 `InputReader` 하나. `InputFrame`(구조체) → 처리 분리, PlayMode 시험은 `GameApp.Current.ProcessFrame(frame, dt)`로 넣는다. 매핑 없는 키·지도 밖 클릭도 입력이다(`InputFrame.AnyPress` — Travel 중단·빨리 감기). 런이 끝나면 게임 키·클릭·창 키를 Core에 보내지 않는다(`InputMapper.AcceptsGameInput`, AD-41).
- **소리**: `SoundBoard`만 `AudioSource`를 만든다. Core `Media.Synth`가 만든 float 배열 → `AudioClip.Create` + `SetData`. 이벤트 → 효과음 ID 표(IC-18).
- **그림**: `SpriteBank`가 Core `Media.PixelArtLibrary` → `Texture2D`(점 필터) → `Sprite`. 미확인 이슬·부적은 템플릿 그림의 바꿈 색 문자에 그 런의 배정 색을 넣는다(진짜 종류와 무관, CONTENT §14). 그림이 없으면 속성 색 사각형 + 글자(대체 그림)로 그리고 경고 한 번.
- **세이브**: `FileSaveStore : ISaveStore`(쓰기 순서 §8). 창 닫기: `Application.wantsToQuit`에서 `GameHost.SaveNow()`(런 진행 중일 때).
- **설정**: 음량(배경음·효과음), 가이드 켜기/끄기·초기화, 이동 연출 속도, 전체 화면 — `Profile.Settings`에 저장, Runtime이 적용 — 음량·이동 연출은 `GameApp`이 Boot·`AttachHost` 때, 설정 창(P15)은 바꾼 뒤 스스로(`SoundBoard.SetVolumes`·`EventPlayer.MoveSeconds`·`Screen.fullScreen`, IC-18 "설정 적용"). ProjectSettings·패키지는 바꾸지 않는다.
- **창·커서·알림(P15, 계약 동기화 9 — AD-60~AD-65·AD-67)**: 창은 `WindowContext` 하나를 나눠 쓰고 모든 명령은 `WindowContext.Submit`(HUD와 같은 길)으로 보낸다. 조준 커서는 **상시 청취자**다 — 명령 대기 중이면 열린 창으로 치고(모달 아님·안 보임) 조준이 필요한 기술 키 1~3을 `InputMapper`보다 먼저 받아 조준을 시작한다(AD-60 ①, 새 훅 없음). HUD 기술 버튼도 같은 조준을 연다(AD-64). 층 순서는 띠 사이 값(보스 막대 210·툴팁 320·커서 350·확인·설정 450)까지 계약이다(IC-18 표). 시간 표시는 `WindowContext.Clock`(표시 전용), 툴팁 호버는 `InfoTooltipLayer.HoverSource`(기본은 `InputReader`의 읽기 전용 두 번째 읽기) — UI 틱 계약은 만들지 않았다(AD-60 ④). 가이드 알림·커서 안내는 HUD 왼쪽 옆 열(`BoardSafeArea` 밖)의 Panel이고 툴팁은 Label이라 어느 것도 보드 입력을 막지 않는다(AD-61, Label 배경 스타일 없음). 가방 아이콘은 보드와 같은 런별 그림(`UiItem.Sprite` ← `BoardView.ItemSprite`, AD-62). 조준 미리보기는 Core 기하(`Targeting.KnownLine`·`MoveShapes.Area`·`ThrowPath`, AD-63 — 미리보기는 본 적 없는 칸을 열림으로 그림)이고 Runtime은 R-008 판정을 복제하지 않는다. 모달 창 아래의 버튼은 HUD·타이틀·스타터 모두 꺼진다(AD-45 ⑤, AD-65).

## 10. 테스트 전략

| 종류 | 위치 | 실행 | 내용 |
|---|---|---|---|
| [Core] | `Tests/EditMode/Core/<모듈 폴더>/` | dotnet(`verify_core.sh`) + Unity EditMode | 명령 열 시험. `ScenarioBuilder`로 구성, `Roll`로 굴림 고정, 이벤트·`World` 단언. P03처럼 `ScenarioBuilder`보다 먼저 오는 작업은 internal 생성 API(IC-07, AD-21) |
| [Sim] | 같은 폴더, 파일 전체를 `#if !UNITY_5_3_OR_NEWER`로 감싸고 클래스에 `[Category("Sim"), Explicit("Sim")]` | dotnet만, **별도 명령** `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim`(AD-22). `verify_core.sh`(필터 없음)는 `[Explicit]`을 건너뛴다 | 시드 범위 대량 실행(생성 제약·비율·봇 런). 같은 폴더에 1~3 시드짜리 가벼운 판은 감싸지도 `Explicit`도 붙이지 않음(평소 검증·Unity에서도 실행). [Sim]이 있는 작업은 REVIEW 전에 위 명령을 돌려 결과 줄을 완료 보고에 적고, 리뷰어·QA도 같은 명령을 다시 돌린다 |
| 콘텐츠 데이터 | `Tests/EditMode/Core/ContentData/`, `…/MediaData/` | 둘 다 | 실제 JSON이 검증기를 통과, 기획 표의 대표값 전사 확인 |
| [Unity] | `Tests/PlayMode/<영역>/` | Unity CI | 부팅·보드·입력·창·소리 사건. 앱은 `GameApp.Boot(AppOptions.ForTests(…))`, 화면 상태는 `UiRoot` 항목 모델, HUD 배치는 `UiLayout.Hud`를 다섯 크기에서(§9) |
| 플레이어 캡처 | `Scripts/Systems/ShotTour.cs` + 설치 파일의 장면 등록 | Unity CI `screenshots` 작업(Windows 플레이어) | 종료 코드 0·PNG ≥ 1(작업 실패 조건), 한글·배치는 리뷰어가 그림으로 확인 |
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
| `verify_core.sh SpiritDepths`(Sim 제외) | ≤ 3분 |
| Sim 명령(`--filter TestCategory=Sim`) 전체 | ≤ 15분(분류별 예산의 합보다 작은 상한 — 아래 "Sim 분류별 예산", AD-59) |
| Unity EditMode의 Core 시험(Sim 제외) | ≤ 3분 (Unity CI 시험 단계 25분 제한 안) |

**Sim 분류별 예산(AD-59, SPIRITDEPTHS-042)** — 예전 "Sim 명령 전체 ≤ 6분"은 P04~P10 개발자 Sim만 있던 때의 값이다. P10·P11과 그 QA가 저장 퍼즈·누출 퍼즈·봇 정책 Sim을 더해 전체가 7~12분이 되었고(아래 측정), 늘어난 몫은 시험 범위를 넓힌 것이라 줄이지 않는다. 대신 **분류마다 예산**을 두어 어느 분류가 자라는지 보이게 한다. 판정은 지금처럼 보고용이다(Sim 안의 시간 단언 금지 — CI·공유 컨테이너 편차). 분류는 시험 파일(클래스)로 정한다. 새 Sim 파일은 아래 분류 중 하나에 들고, 작업 보고에 그 분류 시간을 적는다.

| 분류 | 파일(클래스) | 예산 | 측정(045 QA 최종 실행 — `Reports/qa/SPIRITDEPTHS-045.md` §5, 이 컨테이너 Debug 4코어. 괄호 = 같은 보고 §3의 기준 실행) |
|---|---|---|---|
| 봇·밸런스(F-025 AC-01 900런 + §13.1 집계) | `Bot/BotSimTests` | **≤ 3분(4 병렬) — 그대로** | 74.7 s(76.5 s) |
| 생성 | `Gen/GenSimTests`, `Gen/SecretRoomEscapeSimTests`, `Qa/QaGenSimTests` | ≤ 2분 | 22.3 s(24.5 s) |
| AI 동작·성능 | `Ai/AiPerfSimTests`, `Ai/AiStepEquivalenceSimTests` | ≤ 1분 | 16.3 s(16.9 s) |
| 저장 퍼즈 | `Save/SaveRangeFuzzSimTests`, `Qa/Qa012SaveFuzzSimTests`, `Qa/Qa012LegalEdgeSimTests` | ≤ 6분 | 267.2 s(277.1 s — SaveRangeFuzz 150.1 s, Qa012SaveFuzz 125.2 s) |
| QA 퍼즈·정책 | `Qa/Qa007FightFuzzTests`, `Qa/Qa008AiFuzzTests`, `Qa/Qa010FuzzTests`(이 셋은 파일 안의 Sim 범주 시험만), `Qa/Qa011FuzzSimTests`, `Qa/Qa013LeakFuzzSimTests`, `Qa/Qa013BotPolicySimTests`, `Qa/Qa013GuideSimTests` | **≤ 8분(480 s, AD-69 — 예전 6분)** | **045 시점 574.8 s — 초과**(Qa013LeakFuzz 339.6, Qa013BotPolicy 113.2, Qa013Guide 58.5, Qa010 24.6, Qa011 21.3, Qa008 14.3, Qa007 3.3 s; 같은 때 다른 실행 622.4 s) → **051 뒤 435 s**(새 측정 기계, 480 s 안 — 여유 얇음). 줄이는 작업 SPIRITDEPTHS-051(AD-69, 완료) |
| 그 밖 | `Rules/Items/DropSimTests` 등 | ≤ 1분 | 0.2 s(0.3 s) |
| **전체** | `--filter TestCategory=Sim` | **≤ 15분** | **16분 1초 — 초과(045 시점)** → **051 뒤 14분 51초(15분 안 — 여유 얇음)**(50/50, 시험 시간 합 955.5 s; 기준 실행 17분 3초, 합 1017.5 s — 둘의 차이는 기계 부하). 이전 측정(044 데이터 전): 042 12분 4초(합 714 s, 그때 QA 퍼즈·정책 289 s·저장 퍼즈 310 s·생성 70.4 s), QA 013 10분 58초, P11 개발자 6분 27초(QA Sim 전) |

- **051 뒤(SPIRITDEPTHS-051, 리뷰 051, DECISIONS 2026-12-12 — 새 측정 기계)**: 모든 검사·표본을 유지한 채 Sim 공유 실행 세트(`SimRunCache`·`BotSimRuns`·`Qa013SimRuns` — CODING_CONVENTION §2 예외)와 누출 표본 1회 인코딩으로 전체 Sim **18분 15초 → 14분 51초**, QA 퍼즈·정책 **662 s → 435 s**. 전후 결과 바이트 동일, 돌연변이 24종 검출 동일. 예산(전체 15분, QA 퍼즈·정책 480 s — AD-69)은 지켜지지만 여유가 얇다 — 이 분류에 시험을 더하는 작업은 완료 보고에 그 분류 시간을 꼭 적는다. 표의 다른 분류 측정은 045 시점 값이다(051은 분류별 표를 다시 재지 않음).
- **051의 알려진 진단 한계(리뷰 051 선택 항목, 계약 동기화 13에서 받아들임)**: 공유 실행 세트(`SimRunCache`·`Qa013SimRuns`)는 세트를 처음 만드는 시험 안에서 런을 모두 돌리므로, 누출 표본(`Qa013.LeakProbe`)이나 정책 검사기가 **예외**를 던지면 그 세트를 쓰는 Sim 클래스가 모두 같은 예외로 함께 실패한다(어느 시험이 원인인지는 첫 실패의 스택에서 읽음). 판정(통과·실패)은 바뀌지 않으므로 진단 편의만의 문제다 — 고치지 않는다. 다시 손볼 일이 생기면(예: 세트 생성 실패를 그 시험 하나의 실패로 바꾸기) qa-engineer 작업으로 한다(Core 공개 API 영향 없음).
- 분류 하나만 돌리기: `dotnet test Games/SpiritDepths/Core.Tests --filter "TestCategory=Sim&(FullyQualifiedName~SaveRangeFuzzSimTests|FullyQualifiedName~Qa012SaveFuzzSimTests)"`처럼 클래스 이름을 `|`로 묶는다(042에서 `AiPerfSimTests|DropSimTests`로 실행해 8/8 확인). `~Qa0`처럼 느슨한 이름은 저장 퍼즈 분류의 `Qa012…`까지 잡으므로 위 표의 클래스 이름을 그대로 쓴다. REVIEW 전 보고는 지금처럼 **전체** Sim 명령이다(CODING_CONVENTION §2) — 분류 명령은 개발 중 반복용이다.
- 분류 예산을 넘으면 그 작업이 Orchestrator에 알린다(시험 실패 조건 아님). 줄이는 순서: ① 같은 분류 안의 중복(같은 성질을 다른 시드로 두 번 보는 시험)을 시험 소유자가 합침 ② 표본 간격(예: "결정 2번에 1번")을 넓힘 ③ 시드 수를 줄임 — AC가 시드 범위를 정한 시험(F-011·F-015·F-025 등)은 줄이지 않는다. 테스트를 약하게 만드는 변경은 리뷰·QA 승인을 받는다(AGENTS.md §11). QA 퍼즈·정책 분류는 AD-69에 따라 ②·③을 쓰지 않고 검사·표본을 바꾸지 않는 줄이기만 한다.
- 전체 상한 15분은 분류 예산의 합(21분 — AD-69 뒤)보다 작다 — 모든 분류가 동시에 예산 끝에 가면 전체를 다시 본다.
- **AD-68(045 — 예산은 그대로, 표본 정규화는 QA 몫) — AD-69로 대체됨(아래)**: 044 데이터로 런이 길어져 전체 Sim이 18분 25초(045 1차, QA 퍼즈·정책 652 s > 360 s), 수정 회차 뒤 17분 21초(50/50, 045 개발자 기록)가 되었다. 늘어난 시간은 새 코드 경로가 아니라 런당 결정 수가 늘어난 것이므로 15분·분류 예산을 올리지 않는다. 045 QA 단계에서 qa-engineer가 `Qa013LeakFuzzSimTests` 등 QA 퍼즈·정책 분류의 표본을 **런당 결정 수 상한**으로 묶어 예산 안으로 맞춘다 — 런·스타터·시드 범위는 줄이지 않고(F-025 AC-01·AC-08은 900런 전부), 근거와 전후 표본 수·분류 시간을 QA 보고에 남긴다. 위 표의 측정 열은 그 보고가 나온 뒤 다음 계약 동기화에서 고친다. 봇·밸런스 분류(`BotSimTests`)만의 시간도 그 QA 보고로 확인한다 — 리뷰 045의 값은 F-025 AC-01 900런 103.7 s(1회차, 4 스레드), AC-01/03/06 + `Qa013BotPolicySimTests` 3개 3.1분(2회차, 정책 Sim 포함)이다.
- **AD-69(Orchestrator 결정 2026-12-07 — AD-68 대체)**: 045 QA가 보폭 표본 줄이기를 시험했더니 Query 누출 돌연변이(ThrowPath 문 누출 L5)를 잡는 런이 14 → 0~2로 떨어졌다(QA 045 §3). 그래서 표본을 줄이지 않는다. 모든 검사·표본을 유지한 채 Sim 실행 재사용·인코딩 최적화(QA 045 §3 안 (b))로 줄이고, QA 퍼즈·정책 예산을 **480 s**로 올린다(전체 ≤ 15분과 다른 분류 예산은 그대로). 작업은 SPIRITDEPTHS-051(qa-engineer). 위 표의 측정은 051 전 값이라 QA 퍼즈·정책(574.8 s)과 전체(16분 1초)가 아직 넘는다 — 051 보고가 나오면 다음 계약 동기화에서 측정 열을 고친다. 봇·밸런스 분류(`BotSimTests`) 74.7 s는 예산 안이다.

**`Move`/`Wait` 1회 목표는 위 표 그대로다**: Debug(`verify_core.sh`), 야생 10·동료 2, 평균 ≤ 0.2 ms. 측정은 `Tests/EditMode/Core/Ai/AiPerfSimTests`(Sim)의 모두 깨어 있는 구성(야생 10이 처음부터 돌아다님)으로 판단한다. **SPIRITDEPTHS-033 뒤 이 목표 안이다 — 여유는 얇다**(아래 "033 뒤" 측정, AD-44 ①② 완료). 033 전에는 넘었다("033 전" 측정, 기록용).

수단:
- 시야는 파티원마다 캐시(위치·`TileGrid.Version` 바뀔 때만 다시 계산), 야생의 "보인다"는 대칭성으로 파티원 시야에서 판정(야생 시야를 따로 계산하지 않음, AD-14).
- BFS는 `World`가 가진 재사용 버퍼(`World.PathBuffer`, AD-38 — SPIRITDEPTHS-024)로 하고 목표에서 거꾸로 퍼뜨려 이동자 칸 + 1층에서 멈춤. `DistanceField`는 **세대 표식(stamp)** 버퍼다(SPIRITDEPTHS-027·031): 계산마다 전체를 지우지 않고 본 칸에만 그 계산의 세대를 찍으며, 표식이 다른 칸은 `Unreachable`로 읽는다. 칸마다 통과 판정 콜백은 계산 한 번에 많아야 한 번(콜백은 현재 상태의 순수 함수). 세대가 `int.MaxValue`를 넘으면 표식을 모두 지우고 1로 돌아간다. 방향 오프셋 표는 인스턴스 필드(CODING_CONVENTION §1.4). 호출마다 할당 없음.
- **야생 걸음·돌아다님 목표 스냅숏(AD-44 ①②, SPIRITDEPTHS-033, IC-06)**: `DistanceField`(= `World.PathBuffer`)가 두 작업 공간을 더 가진다. ① **막힌 칸 스냅숏** — `AiActions.ApproachWild`가 `BeginBlockedSnapshot`으로 받은 함수에 이동자 아닌 모든 생물 칸을 `MarkBlocked`로 찍고 `StepPlanner.Next`에 넘기면, `ComputeForStep`이 그 함수(같은 객체·같은 격자)를 알아보고 칸마다 부르지 않고 배열에서 같은 답을 읽는다(야생 정책 `MovePolicy.ForWild`와 같은 `StepDecision`, 클로저 할당 없음). ② **지형 스냅숏** — 격자 객체 + `TileGrid.Version`별 걸음 연결 성분(8방향, `Tiles.Passable`)과 성분별 바닥류 칸 (y, x) 목록. `WildBrain.PickWanderGoal`은 `WalkCandidateCount`/`WalkCandidateAt`으로 BFS·훑기 없이 같은 후보 수·같은 `Below(count)`·같은 k번째 칸을 얻는다(지나갈 수 없는 칸에 선 야생 = −1 → 옛 BFS + 훑기). 지형 스냅숏은 `Version`이 바뀔 때만 다시 만들므로 **모든 지형 변경은 `TileGrid.SetTile`을 거쳐 `Version`을 올려야 한다**(AD-50). 둘 다 상태가 아니다(저장·지문 밖). 동작은 바이트 단위로 같다(`AiStepEquivalenceTests` — c59a1cd 기준값 20시드 × 2000걸음 × 깨어 있음/섞임).
- **칸별 생물 색인(AD-43, SPIRITDEPTHS-027·031)**: `World.CreatureAt`은 현재 층 격자 안 칸이면 O(1), 격자 밖 좌표는 생물 목록 선형 탐색. 야생 이동 정책(`MovePolicy.ForWild`)은 지형 한 번 + 색인 한 번만 읽는다.
- 규칙 경로에 LINQ·박싱·문자열 결합 금지, 이벤트 객체는 단계당 한 번 할당.
- **033 뒤 측정**(이 저장소 4 vCPU 컨테이너, `AiPerfSimTests` 모두 깨어 있는 구성 2000 `Wait` 걸음 평균, 시드 1·2·3, Debug ms/걸음; 다른 에이전트와 함께 도는 컨테이너라 부하(load)를 함께 적는다):

| 측정 | 033 전(c59a1cd) | 033 뒤 | 판정(Debug ≤ 0.2) |
|---|---|---|---|
| 작업자, 3회 최대, load ~3 | 0.215 / 0.459 / 0.213 | **0.138 / 0.167 / 0.156** | 안 |
| 작업자, 짝 측정, load ~6.5 | 0.219 / 0.412 / 0.201 | 0.154 / 0.211 / 0.152 | 시드 2 한계선(부하 잡음) |
| 리뷰어, 단독 3회 최대, load 4.0~4.3 | — | 0.180 / 0.211 / 0.161 | 시드 2 한 번 0.211(부하 잡음으로 판단) |
| 리뷰어, 짝 측정 2회, load ~3 | 0.250 / 0.496 / 0.228 · 0.183 / 0.372 / 0.217 | 0.191 / 0.166 / 0.143 · 0.132 / 0.159 / 0.145 | 안 |
| Release(작업자) | — | 0.083 / 0.091 / 0.080 | 참고 |
| 참고: 개방 방 78×38(콘텐츠에 없는 지도, 리뷰어) | 0.520~0.570 | 0.27~0.36 | 넘음(기준 아님) |

  시드 2는 약 2.3~3배 빨라졌다. 판정: 예산 충족(리뷰 033 AC1), **여유는 5~10%** — CI 4 vCPU 부하에서 한 번씩 0.2를 넘을 수 있다(리뷰 033 W-4). 더 줄여야 하면 AD-44 ③(헛돎 빈도 = 규칙, game-designer 결정)의 몫이다. 033은 헛돎 **빈도**(AD-08 목표 버림 걸음당 약 1번, 다시 뽑기 1.47번 — 시드 2)를 바꾸지 않고 한 번의 비용만 줄였다.
- **033 전 측정**(기록용 — SPIRITDEPTHS-032 + 리뷰 032, `AiPerfSimTests` 2000 `Wait` 걸음 평균, 잡음 ±10% 정도). 값 범위는 계측 없는 실행 두 번(작업자·리뷰어)이다:

| 구성(동료 2) | Debug ms/걸음 | Release ms/걸음 | 판정(Debug ≤ 0.2) |
|---|---|---|---|
| **모두 깨어 있음** — 시드 1·2층 / 2·2층 / 3·7층(40×30) | **0.183~0.206 / 0.361~0.392 / 0.196~0.198** | 0.097 / 0.195 / 0.090 | **넘음**: 시드 2는 약 2배, 시드 1·3은 한계선(±10% 안) |
| 참고: 같은 층, 시작 잠듦 6/10 | 0.086~0.132 / 0.089~0.096 / 0.070~0.082 | 0.050 / 0.048 / 0.042 | 목표 안 — 단 `Wait`만 하는 측정에서는 잠든 6이 2000걸음 내내 깨지 않아 사실상 야생 4개 측정이다 |
| 참고: 개방 방 78×38(80×40 격자, 끝에 모두 쫓음 — 콘텐츠에 없는 지도) | 0.520~0.570 | 0.307 | 넘음(실제로 나오지 않는 지도: 일반 층은 언제나 40×30 `rooms.json` `layout`, 보스 층 21×21) |

  Release 수치는 참고용이다(예산 기준은 Debug). 시드 2 Release 0.195는 목표 "안"이 아니라 **한계선**이다(잡음 ±10%).
  비용 분해(계측 실행 — `Stopwatch` 계측이 걸음당 몇 % 더함, 2000걸음, 값은 걸음당. 호출 횟수는 결정적):

| 구성 | `PickWanderGoal` 호출 | 그 시간 Debug / Release | 야생 `StepToward`(쫓음 접근 포함) 호출 | 그 시간 Debug / Release | AD-08 목표 버림 | 걸음 전체 Debug / Release(계측 포함) |
|---|---|---|---|---|---|---|
| 깨어 있음 시드 1 | 0.265 | 0.027 / 0.012 | 6.21 | 0.085 / 0.033 | 0.120 | 0.188 / 0.079 |
| **깨어 있음 시드 2** | **1.465** | **0.162 (39%) / 0.052 (35%)** | 9.48 | **0.195 (47%) / 0.079 (54%)** | **0.988** | 0.413 / 0.147 |
| 깨어 있음 시드 3 | 0.255 | 0.028 / 0.008 | 1.61 | 0.045 / 0.018 | 0.169 | 0.197 / 0.065 |
| 잠듦 6/10 시드 1 / 2 / 3 | 0.045 / 0.083 / 0.020 | ≤ 0.012 / ≤ 0.005 | 0.83 / 3.07 / 0.32 | ≤ 0.059 / ≤ 0.016 | ≤ 0.014 | 0.092~0.134 / 0.041~0.050 |
| 개방 방 78×38 | 0.105 | 0.045 / 0.020 | 3.38 | **0.357 (71%)** / 0.160 (59%) | 0 | 0.506 / 0.271 |

  **원인(033 전) — 다시 뽑기 헛돎(AD-44)**: 돌아다님 목표는 걸음 거리(생물 무시, `ComputeWalk`)로 고르지만, 한 칸 다가가기는 야생 정책(AD-09 — 다른 생물 모두 막힘)으로
  목표에서 거꾸로 BFS를 퍼뜨린다. 다른 생물이 길을 막으면 그 BFS가 목표 쪽 연결 영역 전체를 돌고도 이동자에 닿지 못해 `NoCandidate` → AD-08로 목표를 버리고 기다림 →
  다음 차례에 다시 `PickWanderGoal`(전체 BFS + 격자 2회 훑기) + 새 목표로의 BFS가 또 실패 → 다시 버림. 시드 2(끝에 돌아다님 7)에서는 걸음마다 약 1번 버리고 1.47번
  다시 뽑아, 막힌 야생이 **거의 매 차례 전체 BFS 두 번 + 훑기 두 번**을 낸다. 먼 목표로의 실패한 BFS는 `StepToward`, 다시 뽑기는 `PickWanderGoal` 몫이다.
- P11이 [Sim] 시험 안에서 시간을 측정해 보고하고(봇 런 예산 포함), 예산을 넘으면 Orchestrator에 알린다(시험 실패 조건은 아님 — CI 기계 편차). AD-44 후속 ①②는 SPIRITDEPTHS-033으로 끝났다. 다시 넘으면 ③(헛돎 빈도 — 규칙 변경이므로 game-designer 결정)을 묻는다.

## 12. 넘겨받은 경고 처리 (C-01~C-07)

| ID | 처리 |
|---|---|
| C-01 | §14 작업표에서 F-001 AC-01을 나눴다: 층·시각·능력치·기술·동료·입구·종료 아님 = P07(M1), 빛 500·가방 = P09(M3), 중단 저장 있음 = P10(M4). AC-05: 패배·사인·RunEnded = P06(M1 — 야생이 자기 차례에 공격해야 하므로 야생 두뇌가 필요), 중단 저장 없음·기록 = P10(M4) |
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
| AD-11 | (리뷰 002 M-14로 개정) UI = **IMGUI 코드 구성**(`OnGUI`는 `UiRoot` 하나, 항목 모델은 `OnGUI` 밖에서 만듦) + OS 한글 글꼴(`KoreanFont`), 입력 = 레거시 Input Manager. UI Toolkit은 쓰지 않는다 | 코드만으로는 UI Toolkit 테마·글꼴이 정해지지 않고 CI 플레이어에서 확인된 선례가 없음. IMGUI + OS 글꼴은 Origami CI 플레이어 캡처에서 한글 표시 확인(ORIGAMI-022), Sandbox도 같은 이유로 IMGUI. 패키지·설정 변경 없음 |
| AD-12 | 픽셀아트 = JSON 문자 격자, 소리 = JSON 레시피를 실행 중 합성. 해석·합성은 Core `Media`(엔진 없음, dotnet 시험) | CONTENT §14 |
| AD-13 | 무거운 [Sim]은 dotnet 전용(`#if !UNITY_5_3_OR_NEWER`), 시험 코드에서만 병렬 | Unity CI 시간 제한 |
| AD-14 | 시야 = 대칭 섀도캐스팅(반경 d² ≤ 72). "야생이 파티원을 본다" = 그 파티원의 시야에 야생 칸이 있음 | R-004 대칭, 성능 |
| AD-15 | 규칙 수치는 전부 정수(성장률 1/10, 백분율, 피해 분자 `long`) | R-005·R-007 내림 일치 |
| AD-16 | 배우기 대기는 큐로 쌓고 행동 끝·다음 행동자 전에 처리 | 행동 도중 멈춤 없이 R-013 결과 유지 |
| AD-17 | 시험 `Roll`은 진행 흐름 d100·V만 대신함(균등 선택은 PRNG) | 공통 표기 "d100 또는 V" |
| AD-18 | 같은 단계의 배율 여럿은 곱한 뒤 한 번 내림 | R-005 "각 단계 뒤 내림" |
| AD-19 | 시작 시각의 시각 사건은 처리된 것으로 봄 | F-016 AC-03(시각 0 회복 없음) |
| AD-20 | 타입 이름 ≠ 네임스페이스 마디. 상태 폴더 = `Core/State/`(`SpiritDepths.Core.State`), 규칙 정적 클래스는 `…Rules`(`MovementRules`·`GrowthRules`·`RecruitRules`). Runtime이 `UnityEngine`·`System`과 함께 쓰는 Core/Runtime 타입은 그 이름과 겹치지 않게(`Grid` → `TileGrid`, `AppContext` → `AppServices`). 클래스 멤버가 같은 이름의 타입을 가리면(`ScenarioBuilder.Bag`) 그 파일은 `using` 별칭을 쓴다 | 리뷰 002 M-01·W-05·W-06: CS0118·CS0104·CS0119 (scratch 컴파일로 재현) |
| AD-21 | `Core/AssemblyInfo.cs`(P01)의 `InternalsVisibleTo("Core.Tests")`·`("SpiritDepths.Tests.EditMode")`. 두 시험 어셈블리만 internal 생성·변경 API(IC-07)를 쓴다. 규칙 시험은 P04 이후 `ScenarioBuilder`를 우선 | 리뷰 002 M-03: P03은 `ScenarioBuilder`(P04) 전에 상태를 만들어야 함. 공개 setter를 열지 않음 |
| AD-22 | 무거운 [Sim]은 `[Category("Sim"), Explicit]` — `verify_core.sh`에서 빠지고 `dotnet test … --filter TestCategory=Sim`으로만 돈다. Sim이 있는 작업은 REVIEW 전에 이 명령 결과를 보고 | 리뷰 002 W-09: 평소 검증 시간. NUnit3TestAdapter 4.6에서 필터 없으면 제외·필터로 선택하면 실행됨을 scratch로 확인 |
| AD-23 | 설치 partial은 첫 줄에 `MarkInstalled("<모듈>")`. 모듈 작업은 자기 이름이 `InstalledModules`에 있음을 시험하고, P11(Core 13개)·P15(Runtime 2개)가 전부를 단언. 호스트 설치 2개는 AD-33 | 리뷰 002 M-11: 구현 없는 `partial void`는 조용히 사라짐 |
| AD-24 | Runtime 시험 접점: `GameApp.Boot(AppOptions)`(기존 앱 교체), `AppOptions.ForTests`(MemorySaveStore·자동 Update 끔), `GameApp.AttachHost(GameHost)`, `AppWiring.Install` 명시 호출. 에디터의 기본 저장 폴더 = `temporaryCachePath/EditorSave`. PlayMode 시험은 실제 저장 폴더를 건드리지 않음 | 리뷰 002 M-11·M-12 |
| AD-25 | HUD 배치 = 순수 함수 `UiLayout.Hud(w, h)`를 다섯 크기(1920×1080·1280×720·1024×720·1280×800·1024×768)에서 시험. 플레이어 그림 확인 = `Systems/ShotTour.cs`(`-origami-shots`, 장면은 설치 파일이 등록) → `unity.yml` `screenshots` 작업 | 리뷰 002 M-13·M-14: 배치 모드에서 해상도 변경 불가, CI 플레이어 경로 필요. F-024 AC-02 "스크린숏 검사"의 1920×1080 실화면은 사용자 플레이테스트로 넘김 |
| AD-26 | 칸에 들어설 때 리스너 루프는 리스너 하나가 끝날 때마다 "생물이 아직 `to`에 있고 살아 있고 런이 안 끝났는가"를 보고 아니면 멈춘다. 순간이동은 도착 칸에서 들어섬 처리 전체(리스너 포함)를 새로 돈다 | 리뷰 002 M-09, R-025 "순간이동이면 도착 칸에서 수동 발견" — 굴림 한 번·도착 칸 기준 |
| AD-27 | `World.LastHeroTargetId` = 주인공이 받아들여진 `UseMove`로 **노린** 칸에 있던 야생의 Id(근접·탄·줄기, 명중 여부 무관). 퍼짐·자신·아군·소환·기본 공격(`Move`)·조준 칸에 야생 없음 → 바꾸지 않음. 생물이 사라져도 지우지 않는다(Id는 재사용되지 않고 `Targeting`이 후보가 아니면 무시) | 리뷰 002 M-08, F-022 "직전에 주인공이 기술로 노린 야생" |
| AD-28 | `Media → Content`(읽기 전용) 허용, `MediaValidator`가 `ContentDb`에서 필수 그림 ID를 얻음. 어떤 Core 모듈도 `Media`를 참조하지 않음 | 리뷰 002 M-10: 문서 모순 해소 |
| AD-29 | 되살림 HP%의 출처는 `items.json` `revival_lamp.params.hpPct` 하나(balance의 `reviveHpPct` 삭제). 기술 모양·대상 판정(`MoveShapes`)은 `Rules/Combat`(Moves가 Combat을 참조하므로 순환 방지) | 리뷰 002 W-02, 의존 방향 정리 |
| AD-30 | `LoadError`·`LoadResult`는 `SpiritDepths.Core.Session`(IC-14a, P04)이 소유한다. `SaveCodec.Decode`(P10)는 그 타입을 만들어 돌려준다(`LoadResult.Success`/`Failure`). Save → Session만 있고 Session → Save는 없다 | 리뷰 002 N-01: P04 공개 시그니처(`IRunPersistence.DecodeRun`, `GameHost.ContinueRun`)가 P10 타입을 쓰면 P04가 컴파일되지 않음 |
| AD-31 | 성장 슬롯 `RuleSet.Growth`(`IGrowthRules`: `GiveExp`·`ProcessLearnQueue`, State/P03). Null: `GiveExp` → `InvalidOperationException("growth not installed")`, `ProcessLearnQueue` 아무것도 안 함. P08 `GrowthSlot`이 `GrowthRules`에 위임. 턴 엔진의 큐 처리와 `SessionTestHooks.GiveExp`는 이 슬롯만 부른다. P04는 가짜로 위임만, R-012 결과는 P08이 시험. 가짜를 넣는 길 = `RuleSetFactory.CreateSessionOnly()`(동결 전) | 리뷰 002 N-03: 앞 작업(P04)이 뒤 작업(P08) 로직을 부르는 곳은 RuleSet으로만(IC-08 패턴) |
| AD-32 | IMGUI 스킨 접점 `IUiSkin`(P12, `Scripts/Systems/`) + `UiRoot.Skin`(null → 내장 `GUI.skin` 스타일). `UiSkin : IUiSkin`은 P14(`UI/Kit/`)가 만들고 `ScreensInstall`이 넣는다. `GUIStyle`·텍스처는 `OnGUI` 안에서 처음 만들고 `Release()`로 놓음(`UiRoot`가 `OnDestroy`·교체 때 부름). OnGUI의 버튼 누름은 눌린 항목을 기억만 하고(`UiRoot.Press`) 다음 `ProcessFrame` 처음에 `RunPendingPress`로 실행(W3-08 — 처음 결정의 "이름만 기억"을 고침: 이름 없는 버튼도 동작). 스킨이 받는 글자 크기는 이미 화면 배율을 적용한 `UiRoot.FontSize`(W3-02) | 리뷰 002 N-02: 유일한 `OnGUI`(P12)와 스타일 표(P14) 사이 계약 부재 |
| AD-33 | 호스트 설치 표시: `GameHost.MarkInstalled`/`InstalledModules`(IC-14a). `HostWiring` 설치 첫 줄은 `h.MarkInstalled("persistence"|"guides")`(동결된 `h.Rules`에 표시하지 않음). `GameHost` 생성자·`Attach` 순서 = HostWiring 설치 → 프로필 읽기 → 저장 상태 확인. 앞 작업의 시험은 설치 결과(Null 슬롯·전체 목록)를 단언하지 않음 | 리뷰 002 N-04·W2-06: 동결 뒤 `MarkInstalled` 예외, 설치 전 프로필 해석이면 기록 무시 |
| AD-34 | `FileSaveStore`: 대체 경로는 대상을 지우지 않고 `.bak`으로 옮긴 뒤 교체, 생성자가 `.bak`에서 복구. 입출력 예외는 경고 한 번으로 흡수(쓰기 포기, 읽기 null) | 리뷰 002 W2-05: 지운 뒤 옮기는 사이에 멈추면 완전한 사본이 지워질 `.tmp`뿐 |
| AD-35 | **사인(R-027)은 규칙이 구조화 기록만 남기고 문장은 Session이 만든다.** ① 피해 입구에 원인 세부를 싣는다: `ICombatRules.ApplyDamage(w, target, amount, cause, source, detailId, deferFaint)` — `detailId` = 기술 Id(`Attack`, 기본 공격 `bump`)·함정 Id(`Trap`)·그 밖 null. ② 런을 끝내는 internal API는 State(P03)에 둘: `World.EndInDefeat(HpCause cause, string sourceSpeciesId, string detailId)`(P05 `ResolveFaint`만 — 주인공 HP 0 + 되살림 실패, 그 HP를 0으로 만든 피해의 값)·`World.EndInVictory()`(P10 벼락종게 처치). 둘 다 `Result`·그 순간의 동료(`SetFinalAllies`)·`Run.EndPending`(+ 패배면 `Run.PendingDeath`)을 쓰고, 이미 끝났으면 false·변화 없음(먼저 끝난 쪽이 이김 — F-001 "승리가 먼저"). ③ Session이 그 단계를 마무리할 때(`GameSession.Finish`, `TakeEvents`·`LogWriter` 전) `Run.EndPending`이면: 패배는 `Run.DeathCause = Texts.DeathCause(w, d.Cause, d.SourceSpeciesId, d.DetailId)`, `RunEndedEvent(Now, Result, DeathCause)`를 **한 번** 발행, `Run.ClearEndPending()`. 규칙 모듈은 `RunEndedEvent`를 내지 않고 `Run.Result`·`DeathCause`를 직접 쓰지 않는다. ④ DS-20 `run.cause`는 지금처럼 문장(형식 불변). 구조화 기록은 한 단계 안에서만 살고 저장하지 않는다(단계 사이에는 언제나 `EndPending == false`). ⑤ `CreatureFaintedEvent.Cause`는 `string` → `HpCause`(규칙이 문장을 만들 수 없으므로; 로그는 이 필드를 쓰지 않음). ⑥ 미룬 쓰러짐(`deferFaint`) 항목은 State의 internal 목록 `World.AddPendingFaint`/`TakePendingFaints`(`PendingFaint(targetId, cause, sourceSpeciesId, detailId)`)에 둔다 — 행동 객체는 상태가 없으므로(§3.2). `ResolvePendingFaints`가 꺼내 비우고, `EndIn…`도 비우며, 저장하지 않는다. ⑦ `Texts.DeathCause`의 출처 인자는 `Creature` → 종 Id(`string sourceSpeciesId`, 단계 끝에는 공격자가 없을 수 있음) | 리뷰 022 W2: Rules/Combat·Survival·Traps는 Session(`Texts`)을 참조할 수 없다(§2.1). (a)를 고른 이유: 의존 방향 그대로(규칙 → State), 한국어 문구는 `Session/Texts`에만(CODING_CONVENTION §1.7), 세이브 형식 불변 — 끝난 런은 저장되지 않으므로(R-028 삭제) 구조화 필드를 DS-20에 넣어도 실제 저장에 나타나지 않고 `WorldJson`·`WorldDecoder`만 바뀐다. `RunEnded`가 언제나 그 단계의 마지막 규칙 이벤트가 된다(로그 줄 "쓰러지고 말았다… (사인)"이 같은 단계에 나옴). 결정성: 문장은 콘텐츠 이름만 읽는다. 비교 — (b) 포매터를 State로 내림: 바뀌는 파일은 가장 적지만(이벤트 형식 그대로) 한국어 문구가 State로 퍼지고 `Texts`가 둘로 갈림. (c) `RuleSet` 문장 슬롯: 표현(문장)을 규칙 등록표에 넣고 `CreateBare` 시험마다 가짜 문장이 필요. 세 안 모두 ① `detailId` 추가는 똑같이 필요하다. 후속 코드 변경(P01 1파일·P03 6파일 — `ICombatRules`·`NullCombatRules`·`RunInfo`·`World` + 새 `DeathRecord`·`PendingFaint`·P04 2파일 + 시험)은 §14.3 "AD-35 적용" — **SPIRITDEPTHS-025에서 적용됨**(P05 SPIRITDEPTHS-007이 사인 기록을 씀) |
| AD-36 | **`AttackResolved` 순서·범위(리뷰 007 D-1·D-4·D-5 승인, DECISIONS 2026-12-06)**: 명중한 피해의 `AttackResolved`는 그 피해의 `HpChanged` **바로 앞**에 내고 `HpAfter` = 피해 뒤 HP(= max(0, 앞 HP − Damage) — `ApplyDamage`가 min(amount, HP)만 빼므로 언제나 실제 값). CODING_CONVENTION §1.8 "상태를 바꾼 뒤 이벤트"의 **유일한 예외**. 공격 모양(근접·탄·줄기·퍼짐, 기본 공격 포함)의 적대 대상에만 내고 자신·아군·소환 기술은 내지 않는다. 빗나감 → Damage 0·HpAfter = 지금 HP, 위력 0 명중 → Damage 0·Effectiveness 100(상성 문구 없음) | 피해 줄·피해 숫자가 같은 피해의 리스너 결과("꾸벅잠이 풀렸다"·AI "!"·보스 페이즈 전환)보다 먼저 기록·재생되어야 한다(§5, R-030). 예측한 HpAfter가 실제와 같으므로 Runtime이 단계 중간 상태를 정확히 그린다. 회복 기술이 `sfx_hit`을 울리지 않는다(IC-18 표). 대안(ApplyDamage 뒤에 냄)은 로그 순서가 리스너 줄 → 피해 줄로 뒤집힘 |
| AD-37 | **P05 공개 표면의 승인된 편차(리뷰 007 D-2~D-5·W-1·W-2·B-1)**: ① `MoveUse.ValidateMove` 거부 = OnCooldown → 효과마다 미등록 Type `NotSupported`·`CanUse == false` `NoTarget` → 모양별 `NoTarget`; AI·보스는 None이 아닌 모든 값을 "못 씀"으로 다룬다. ② `IStatusBehaviour.AddModifier/PercentModifier/CostPercent(World, Creature, …)` — 수치가 statuses.json params이므로. ③ `BlocksMove`·`MakesTargetAlwaysHit`는 설명용 플래그: Movement·HitRules가 상태 Id("icebound"·"asleep"·"dazed")를 직접 확인한다(`ForcesWait`·`RemovedByDamage`는 Rules/Status가 읽음). ④ `HitRules.HitMin/HitMax/AgiFactor` internal, 공개 `HitChance(int,int,int)`는 기본 수치(실제 굴림은 balance). ⑤ R-006 "자는 중" 항상 명중은 야생만. ⑥ `StatusRules(IEnumerable<IStatusBehaviour>)`·`Behaviour(string)`·`IBehaviourCatalog` 구현(`RuleSet.SubCatalogs`). ⑦ 쓰러짐 세부: 주인공은 World에 남고 `EndInDefeat`가 true일 때만 `CreatureFainted`; 동료 제거 → 매듭 떨굼; 야생 제거 → 집중 해제(`FocusChanged(null)`) → 보스 스크립트 / 소환물 없음 / `KillRewards`(killer = 행동한 생물). ⑧ 상태 경계: 젖음 Weaker 다시 적용은 그을음을 지우지 않음, 야생 아닌 생물의 겁먹음 → Immune, 같은 길이 다시 적용 → Weaker, 강제 기다리기 둘은 함께 감소 | 구현이 정답(DECISIONS 2026-12-06). Combat·Movement는 Rules/Status를 참조할 수 없다(§2.1 순환 방지) — 플래그를 공개 계약으로 읽게 하려면 IStatusRules 확장이 필요해 이득이 없다. 규칙 코드에 숫자 리터럴 금지(CODING_CONVENTION §1.6). P06 두뇌가 거부 사유별로 분기하지 않게 해 새 사유가 생겨도 안전 |
| AD-38 | **`World.PathBuffer`**(internal, SPIRITDEPTHS-024): 현재 층 크기의 재사용 `DistanceField` — 처음 쓸 때 만들고 크기가 바뀔 때만 다시 할당, 저장·지문 밖, 재진입 불가(계산 도중 정책 콜백은 쓰지 않음). `Approach`·`PlaceArrivals`와 이후 뜨거운 경로의 BFS가 쓴다 | §11 성능(호출마다 80×40 할당 제거), 리뷰 006 contract-09·리뷰 024. 상태가 아닌 작업 공간이라 DS-20·`WorldDecoder` 변경 없음. 먼 목표 비용은 P06·P11 Sim에서 재평가(DECISIONS 2026-12-05) — 돌아다님 목표 BFS는 AD-44에서 재평가함 |
| AD-39 | **생성 진단·실패 계약(리뷰 009)**: `RoomInfo.RoomTypeId`는 생성기가 null을 쓰지 않는다 — 입구·출구 `"room_empty"`, 비밀 `"room_secret"`, 일반·특수 = 뽑은 Id(DS-20 `type`은 id\|null로 남김 — 시험·디코더). `FloorDiagnostics.DeckDraws` 키 = `roomDeck`·`specialDeck`·`trapDeck`·`genCategory`·`genKind:<category>`(IC-07). `GenerationFailedException(floor, attempts, lastViolation)`(`InvalidOperationException` 파생). 문은 다른 문과 8방향으로 닿지 않게 놓는다(생성기 선택 — R-020 제약 아님) | 입구·출구는 `room_empty`로 칠하므로(DS-10) 그 Id가 사실이다(DECISIONS 2026-12-06). P10 저장·P11 Sim 보고가 키 문자열을 읽으므로 계약에 고정. 모서리에서 대각으로 닿은 두 문은 R-003 대각 이동으로 방을 거치지 않고 복도를 합쳐 "입구–특수 방 직접 연결" 판정을 깨뜨린다 |
| AD-40 | **R-021 재출현 후보는 문언대로**: 주인공에게서 걸음 거리 ≥ `respawnMinWalk`인 칸 — 닿을 수 없는 칸(걸음 거리 ∞)도 후보에 넣는다. 후보 없음 → 생략(덱도 뽑지 않음) | 리뷰 009 R1, DECISIONS 2026-12-05: 규칙 문서 수정 없이 최소 변경. 예: 아직 드러나지 않은 비밀 방(숨은 비밀 문이 걸음 거리를 막음)의 칸도 후보다 — 밸런스 영향은 P11 Sim이 본다 |
| AD-41 | **런이 끝난 뒤 게임 입력은 Runtime이 거른다**: `InputMapper.AcceptsGameInput(SessionState)` = state ≠ RunEnded. RunEnded면 게임 키·클릭·창 키를 Core에 보내지 않는다(이미 열린 창, Travel 중단, 재생 빨리 감기는 그대로). `IScreenFlow`에 멤버를 두지 않는다. Core는 여전히 `RunEnded`로 거부(R-029 불변) | 리뷰 014 contract-03, DECISIONS 2026-12-05: 결과 화면에서 거부 줄·거부음·창이 뜨지 않게. 표현 층의 결정이라 규칙·지문에 영향 없음. P14 결과 화면이 키를 직접 다룬다 |
| AD-42 | **`ITimePhase.Run`은 모든 사건 시각에 불린다**(정수 시각 + 어느 단계든 알린 소수 시각 + `ApplyAt` 시각). 정수 턴 작업은 `t.IsWhole`을 먼저 확인하고, 할 일이 없는 시각에는 할당 없이 돌아간다 | QA 006 OBS-2(§4.2 의사코드·`QaTurnEngineEdgeTests` C06과 같음). P06 집중 카운트·P09 자연 회복·빛이 소수 시각에 두 번 돌지 않게 계약에 명시. P07 `RespawnPhase.IsCheckTime`이 이미 따른다 |
| AD-43 | **칸별 생물 색인**(SPIRITDEPTHS-027·031): `World`가 현재 층 격자 크기의 색인(칸마다 Id가 가장 작은 생물 + 그 칸의 생물 수)을 가진다. `CreatureAt`은 격자 안 칸이면 O(1), 격자 밖 좌표(R-019 배치 전 옛 층 좌표의 동료 등)는 생물 목록 선형 탐색 — 정의(Id가 가장 작은 생물)는 그대로. 불변식: 생물은 `AddCreature`로만 들어오고 `RemoveCreature`로만 나가며, **위치는 `Creature.Pos` setter로만** 바뀌고 setter가 `World.OnCreatureMoved`로 색인을 고친다(목록에 있는 **같은 객체**일 때만 — `ReferenceEquals`, Id가 다시 쓰인 뒤 옛 객체에 쓴 위치는 무시). `SetFloor`가 목록에서 색인을 다시 만든다. 저장·`WorldJson`·지문 밖(작업 공간), DS-20·`WorldDecoder` 변경 없음(`SetFloor`·`AddCreature`를 어느 순서로 불러도 맞음). 시험 전용 internal 훅 `CreatureIndexActiveForTests`·`CreatureIndexHitsForTests`(저장·지문 밖)가 색인이 실제로 쓰이는지 지킨다 | §11(야생 이동 정책이 BFS 칸마다 `CreatureAt`을 부름), 리뷰 027 W-01·W-04·W-06, 리뷰 031. P07 Gen·P08 Recruit·P10 WorldDecoder도 위 불변식을 지킨다 |
| AD-44 | **(1) `WildBrain.PickWanderGoal`의 규칙(전체 걸음 거리 BFS로 닿는 바닥 칸 전체 중 균등)은 유지한다 — 탐색 한도·A*를 넣지 않는다. (2) §11 `Move`/`Wait` 예산(Debug, 야생 10·동료 2, ≤ 0.2 ms)은 그대로 두고, 지금 넘는다는 것을 기록한다. (3) developer 성능 후속 하나를 연다(Orchestrator가 엶 — 이 작업은 코드를 바꾸지 않음): 다시 뽑기 헛돎과 먼 목표 BFS를 줄이되 동작·굴림·지문은 바이트 단위로 같게**(SPIRITDEPTHS-032 fix 1, 리뷰 032 F-1·F-2, Orchestrator 결정). **갱신(SPIRITDEPTHS-036 — 계약 동기화 6): 후속은 SPIRITDEPTHS-033으로 끝났다.** ① 완료 — `AiActions.ApproachWild`(internal)가 `MovePolicy.ForWild` 클로저 대신 `PathBuffer`의 막힌 칸 스냅숏을 쓴다(`BeginBlockedSnapshot`·`MarkBlocked`, `ComputeForStep`의 같은 객체 빠른 길, IC-06). 실패가 정해진 경우를 BFS 전에 잘라 내는 지름길(리뷰 032 W-3)은 **넣지 않았다**. ② 완료 — `PickWanderGoal`이 지형 스냅숏(`WalkCandidateCount`/`WalkCandidateAt`, 격자 객체·`TileGrid.Version` 키)을 쓰고, 지나갈 수 없는 칸에 선 야생만 옛 BFS + 훑기(`PickWanderGoalByScan`). ③ **바꾸지 않음** — 헛돎 빈도(AD-08 버림·R-017 다시 뽑기)는 규칙 그대로. 033 뒤 모두 깨어 있는 Debug 최대 0.138~0.211 ms/걸음(부하에 따라, §11 "033 뒤" 표) — 예산 충족, 여유 5~10%. 행동 동일 근거: `AiStepEquivalenceTests`(c59a1cd 기준값 20시드 × 2000걸음 × 2구성), 리뷰 033 변이 시험(스냅숏이 표시 무시·지형 스냅숏이 Version 무시 → 실패). 이 갱신 앞의 문장은 033 전 기록이다. 측정(033 전, 4 vCPU 컨테이너, §11 표): 모두 깨어 있는 Debug 0.183~0.206 / **0.361~0.392**(시드 2) / 0.196~0.198 ms/걸음 — 예산 초과(시드 2 약 2배, 나머지 한계선). 시드 2 비용 분해(Debug / Release): `PickWanderGoal` 걸음당 1.465번 = 0.162 ms(39%) / 0.052 ms(35%), 야생 `StepToward` 걸음당 9.48번 = 0.195 ms(47%) / 0.079 ms(54%), AD-08 목표 버림 걸음당 0.988번. 한 번 부르는 비용(실제 40×30 층 4개, 따로 잰 값): Debug 0.102~0.159 ms(BFS 0.028~0.041 + 격자 2회 훑기 0.073~0.121), Release 0.029~0.032 ms; 80×40 개방 지도 Debug 0.453, Release 0.130. **원인은 다시 뽑기 헛돎이다**: 목표는 생물을 무시한 걸음 거리로 고르는데 한 칸 다가가기는 모든 생물을 벽으로 보는 야생 정책(AD-09)으로 목표에서 BFS를 퍼뜨린다 — 다른 생물이 길을 막으면 그 BFS가 연결 영역 전체를 돌고 `NoCandidate`, AD-08이 목표를 버리고, 다음 차례 다시 뽑기(BFS + 훑기 2회) + 새 목표 BFS가 또 실패한다. 후속 후보(측정 비용 순, 모두 바이트 동일이어야 함 — 검증: `Qa008AiFuzzTests` 걸음별 서명·지문 해시 동일, `verify_core`, Sim, `AiPerfSimTests` 전후 비교): ① **`StepToward`의 먼 목표 BFS**(시드 2 47%, 개방 방 71%) — 실패가 정해진 경우를 BFS 전에 알아내기(예: 이동자의 들어갈 수 있는 이웃이 없으면 바로 `NoCandidate`) 등 같은 `StepDecision`을 더 싸게 내는 방법; ② **다시 뽑기 비용**(39%) — 닿는 칸 집합은 생물과 무관하고 지형에만 달렸으므로(`ComputeWalk`는 Wall·SecretDoor만 막음) `TileGrid.Version`별 걸음 연결 영역 캐시로 후보 수·k번째 칸을 BFS·훑기 없이 얻기, 최소한 후보를 (y, x) 순 재사용 버퍼에 한 번만 모아 두 번째 훑기를 없애기(뽑기 비용의 약 1/3); ③ 헛돎 빈도 자체(AD-08 버림·R-017 다시 뽑기)는 규칙 동작이라 바이트 동일 조건에서는 줄일 수 없다 — ①②로도 예산을 넘으면 game-designer에게 AD-08/R-017 재검토를 묻는다(별도 결정). | R-017 "닿을 수 있는 바닥 칸 중 균등"은 **닿는 칸 전체 집합**이 필요하다: A*는 목표 하나까지의 경로라 쓸 데가 없고, 탐색 한도는 후보 집합과 `Progress.Below(count)`의 인자를 바꿔 규칙 변경 + 모든 시드 결과(지문) 변경이 된다. 예산 기준을 바꾸지 않는 것은 Orchestrator 결정이다(잠든 야생이 많은 구성은 `Wait`만 하는 측정에서 잠든 야생이 깨지 않아 실제보다 가볍다). 처음 판단(SPIRITDEPTHS-032 1회차, '걸음당 0.14~0.81번·많아야 23%, 후속 없음')은 뽑기를 '걸음 끝의 목표 변화'로 세어, 뽑은 뒤 첫 걸음이 실패해 목표가 다시 null이 된 뽑기(헛돎의 대부분)를 놓친 과소평가였다 — 결정적 호출 계수로 고쳤다 |
| AD-45 | **P14 화면 계약(리뷰 016 "계약 갱신 필요" 1~7, DECISIONS 2026-12-06)**: ① 새 런 확인은 스타터를 고르는 순간: "새 런"은 언제나 스타터 화면, `StartRun`은 `SaveStatus == SaveSlotStatus.Resumable`이면 확인 모달(`modal-new-run`, `PendingStarterId`)을 열고 false, 확인 → `GameHost.NewRun`(포기 기록 — ContinueRun이 재개할 저장일 때만, AD-57 — ·저장 삭제), 취소·뒤로 → 저장 유지. ② `IScreenFlow.ShowTitle()` = 진행 중인 런 `SaveNow` + `CloseRun` + 보드·재생 비움 + Log 창 닫기 + 음악 멈춤(P15 "저장하고 타이틀로"가 이것만 부름). `OnHostAttached`: 세션 없음 → 타이틀, 끝난 런 → 결과, 아니면 게임. UI가 시작·이어한 런의 첫 단계도 재생한다. ③ `WindowId.Log`는 P14 `LogWindow`(Order 400, 모달)가 등록한다 — P15는 다시 등록하지 않는다(`WindowHost.Register` 중복 → `InvalidOperationException` → Boot 실패). 타이틀 "기록"은 창이 아니라 P14 패널 `title-records`이고 `WindowId.Records`는 아무도 등록하지 않는다(예약). ④ **게이지 관례**: `IUiSkin`을 넓히지 않는다. 게이지 = `UiItems.AddMeter` — 이름 있는 `Bar`(테두리 스타일, `Fill`, **Text 없음**) + 채움 `Panel`(`UiItems.FillRect` = `UiRoot`가 채우는 안쪽 사각형: 사방 **2 px** 안쪽 × fill — 계약 상수) + 그림자 `Label`(`BarTextShadow`) + 글자 `Label`(`BarText`). `UiRoot`의 내장 초록 채움은 그 아래에 그려지고 덮인다. ⑤ 모달 창이 열려 있으면 HUD 버튼은 모두 `Enabled = false` | IMGUI는 그리기 순서상 먼저 그린 버튼에 클릭을 주므로(HUD 200 < 창 300·모달 400) 모달 아래 HUD 버튼이 반응하는 것을 막는다(리뷰 016 R-3). `UiRoot`(P12)는 `Bar`의 채움 색·글자를 스킨으로 그리지 않으므로 P12 파일을 바꾸지 않는 관례로 해결(리뷰 016 W-4). P15 보스 막대도 `AddMeter`를 쓴다 |
| AD-46 | **P08 계약 정리(리뷰 010 W-1·W-3·W-4·W-8, DECISIONS 2026-12-06)**: ① 의존 열 보강: Rules/Recruit → Ai(`Perception.BecomeHunting`, 영입 실패), Rules/Inventory → Rules/Movement(`ActionClock`·`RuleCosts`). 순환 없음. ② 가방 칸이 0..15 밖이거나 빈 칸이면 `UseItem`·`Drop`·`Throw`·`Equip` 모두 `InvalidItemTarget`. ③ `ExpGainedEvent.ExpAfter` = 더한 **직후** 값(레벨업·동료 상한 적용 전, 최대 레벨이면 0). 최종 경험치는 단계 뒤 `Creature.Exp`로 읽는다(코드 변경 없음). ④ 보이는 아이템 이름의 단일 출처 = `Session.Texts.ItemName`(로그·Runtime·P11 `ItemInfo.DisplayName`). `Rules.Inventory.Identification.DisplayName`은 IC-10f 표면으로 남기되 새 호출자를 만들지 않고, 모든 아이템 Id에서 같은 값이어야 한다(QA 010 `R023_RealRuns_ShownNameEqualsLogName…`이 지킴). ⑤ `GrowthRules.SetLevel`은 영입에 쓰지 않는다(R-015 3단계 hp%는 `SetSide` 전 야생 보정 값이어야 하므로 `RecruitRules`가 직접 계산) — 깨달음 이슬(P09) 등의 보조용, 지금 운영 호출자 없음 | Rules 모듈은 Session을 참조할 수 없고(§2.1) Session은 Rules/Inventory를 참조하지 않으므로 이름 코드를 한 곳으로 합치려면 State로 옮기는 계약 변경이 필요하다 — 값이 같음을 시험으로 지키는 쪽이 작다. `ExpAfter` 소비자는 아직 없고 Runtime 게이지는 `World`를 읽는다 |
| AD-47 | **`LightChangedEvent` 발행 시점(리뷰 011 W-3, 기획 034 R-011 "판정 시점"·"표시", F-016 AC-13)**: ① `LightPhase`(정수 시각, Order 300)는 빛이 **실제로 줄 때만** 낸다 — 빛 > 0이면 −1 하고 낸다, **빛 0에서는 내지 않는다**(값이 그대로). 주인공이 없거나 HP 0이면 감소도 사건도 없다. ② `SurvivalRules.AddLight`(빛열매)는 0..`lightMax`로 자른 뒤 **값이 같아도 언제나** 낸다(500에서 먹은 열매도 게이지를 알림). ③ `Band` = 바뀐 뒤 값의 단계(0 → `Out`, 1..`lightDim` → `Dim`, 그 밖 `Normal`), `Crossed` = 바뀌기 전 값의 단계와 다름. 빛이 0이 된 그 정수 시각에는 `LightChanged(0, Out, Crossed = true)`가 나고, 그 시각이 `lightOutHpInterval`의 배수이면 같은 시각에 빛 꺼짐 피해도 있다(R-011) | 구현이 정답(P09 코드 그대로, 코드 변경 없음). 빛 0에서 매 정수 시각 사건을 만들지 않으면 할당이 없다(AD-42 정신). 소비자(`LogWriter`·자동 행동 F-023 조건 4)는 `Crossed`만 쓰고, Runtime HUD는 `World.Light`를 읽으므로(F-024 AC-08 "빛 0 유지 표시") 빛 0 동안 사건이 없어도 표시가 바뀌지 않는다. 계약 문구("정수 시각마다")가 코드와 달랐던 것을 고침 |
| AD-48 | **Rules/Survival 의존·소유(리뷰 011 W-5)**: Survival의 의존 열에 **Map**을 넣는다(`ShrineListener`가 `w.Floor.Grid`를 읽고 샘을 `SetTile(Tile.SpringDry)`로 바꿈). **빛열매 아이템 효과(`FruitEffect`, `glow_fruit`·`small_glow_fruit`)는 Survival 소유**이고 `SurvivalInstall`이 `RuleSet.ItemEffects`에 넣는다. Survival은 Combat·Status를 `w.Rules.Combat`·`w.Rules.Status` 슬롯으로만 부른다(`using` 없음). 순환 없음(Map·State는 Survival을 참조하지 않음) | §2.1 표가 스스로 모순이었다: 열매는 Items 소유인데 빛 게이지는 Survival 소유이고 Items → Survival 의존이 없다. 구현자의 배치가 최소 변경이다. `ShrineListener`는 Map 의존을 피하려고 `var`로 `TileGrid`를 받았는데, 그것은 위반을 숨긴 것이지 피한 것이 아니다 — 표를 고쳐 정식화하고, 그 주석("Map is not a Survival dependency")은 developer 후속에서 고친다 |
| AD-49 | **비밀 문 드러냄은 공용 도우미를 만들지 않는다(리뷰 011 W-5 선택 항목)**. 드러내는 곳은 둘이다: `TrapRules.Reveal`(Search·수동 발견·발동 — 같은 칸의 숨은 함정도 드러냄)과 지도 부적 `MapCharmEffect`(층 전체의 비밀 문만, (y, x) 순 — **숨은 함정은 그대로**, CONTENT §5.3). 둘은 IC-10g의 **"비밀 문 드러냄 순서"** 하나를 따른다: `SetTile(cell, Tile.Door)` → `TileChangedEvent(cell, Door)` → `SecretDoorRevealedEvent(cell)`. 세 번째 사용처가 생기면 그때 `Rules/Movement`에 internal 도우미(예: `SecretDoors.Open(World, Pos)`)를 만들고 세 곳이 함께 쓴다(developer 작업) | 지도 부적이 `TrapRules.Reveal`을 부르지 않는 이유는 둘이다: (a) **의존 규칙** — `Rules/Items`는 `Rules/*` 중 P08까지만 참조할 수 있고 `Rules/Traps`는 P09다(§2.1, `CharmEffects.cs` `MapCharmEffect` 주석과 같은 이유). (b) `RevealReason`(`Manual`·`Search`·`Trigger`) 중 지도 부적에 맞는 값이 없다. (`Reveal`은 그 칸의 함정만 드러내고, 함정은 비밀 문 칸에 놓일 수 없으므로 — 생성기의 `TrapClearance`, `Tiles.IsFloorLike`가 SecretDoor 제외 — 비밀 문마다 `Reveal`을 불러도 함정은 드러나지 않는다. 함정이 그대로인 것은 동작 설명이지 걸림돌이 아니다.) 같은 코드는 세 문장뿐이고 도우미 자리 후보가 모두 비싸다: Map은 Events를 참조하지 않아 사건을 낼 수 없고, State는 규칙 사건 순서를 품게 되며, Items → Traps는 위 (a)에 걸린다. 표류는 계약 문장 + 양쪽 시험이 막는다(Search 시험이 TileChanged → SecretDoorRevealed 순서를 단언, 지도 부적 시험은 같은 단언을 보탤 수 있음 — 후속 제안). `Rules/Movement`는 Items·Traps가 이미 참조하고 지형 변경 + `TileChanged`(풀 밟기)를 이미 하는 가장 낮은 규칙 모듈이다 |
| AD-50 | **`TileGrid.Version` 불변식과 `DistanceField` 스냅숏 수명(리뷰 033 W-1, SPIRITDEPTHS-033)**: ① **모든 지형 변경은 `TileGrid.SetTile`을 거치고, `SetTile`은 값이 같아도 `Version`을 1 올린다.** 시야 캐시와 `DistanceField` 지형 스냅숏(돌아다님 후보·야생 걸음 BFS)이 (격자 객체, `Version`)으로 무효화를 판단한다 — `TileGrid`에 새 변경 멤버를 만들면 반드시 `Version`을 올린다. 새 격자 객체(층 생성·`Clone`·복원)는 참조가 달라 따로 무효화된다. `Version` 넘침(2^32번 `SetTile` 뒤 같은 값)은 고려하지 않는다. ② 막힌 칸 스냅숏(`BeginBlockedSnapshot`이 돌려준 함수 + `MarkBlocked` 표시)은 **다음 `BeginBlockedSnapshot`까지** 유효하고 **그 사이 아무것도 움직이면 안 된다**(표시한 뒤 곧바로 `StepPlanner.Next`에 넘김 — 사용처는 `AiActions.ApproachWild` 하나). 그 함수는 "현재 상태의 순수 함수" 규칙(CODING_CONVENTION §1.9)의 유일한 예외다. `ComputeForStep`이 그 함수(같은 객체)와 같은 격자를 받으면 함수를 부르지 않고 배열에서 **같은 답**을 읽는다 — 스냅숏이 낡았더라도 함수를 불렀을 때와 같은 결과(낡음은 함수 자체의 성질). ③ 두 스냅숏과 시험 훅은 상태가 아니다(저장·`WorldJson`·지문 밖) | 033 성능 수단(AD-44 ①②)이 이 둘에 기댄다. `TileGrid._tiles`는 private이고 쓰는 곳은 생성자와 `SetTile`뿐이라 지금은 성립한다(리뷰 033: 비밀 문·지도 부적·샘 마름·풀 밟기 모두 `SetTile`). 계약에 적지 않으면 다음 작업이 우회 변경자를 넣어 돌아다님 후보·야생 BFS 지형이 낡고 결정성(지문)이 조용히 갈라진다 |
| AD-51 | **Core 시험 API 허용 목록(W-03)에 `Assert.GreaterOrEqual`·`Assert.LessOrEqual`을 더한다**(리뷰 011 W-6) | 두 메서드는 NUnit 3.5 계열(Unity Test Framework)과 3.14(dotnet)에 모두 있다. Unity CI 선례: EditMode `QaRespawnTests`(`LessOrEqual`, SPIRITDEPTHS-009 → run 47587431517 통과), PlayMode `HudTests`(`GreaterOrEqual`·`LessOrEqual`, SPIRITDEPTHS-016 → run 47594091454 통과). `Assert.IsTrue(x >= y)`보다 실패 메시지가 낫다. 이미 쓴 곳(`CharmTests`·`Qa*`)은 그대로 둔다 |
| AD-52 | **시험 표기 `Door`·`SecretDoor`·`Spring`·`Light=n`(기획 034)과 F-024 AC-08 구성**: ① `ScenarioBuilder.Door`·`SecretDoor`·`Light`는 **이미 있다**(P04, IC-13). ② `Spring((x,y), …)`은 **아직 없다** — 새 AC 시험 작업(SPIRITDEPTHS-037)이 `public ScenarioBuilder Spring(params (int x, int y)[] cells)`(→ `Tile.Spring`, 다른 지형 표기와 같은 검증: Build 때 격자 밖이면 `InvalidOperationException`)를 `Core/Testing/`에 더한다. 그 전까지는 지금 `ShrineTests`처럼 Build 뒤 internal `SetTile`로 놓는다. ③ **F-024 AC-08 [Unity] "`Light=1`인 런"** = PlayMode에서 `var b = new ScenarioBuilder(db).RoomKnown(w, h).Light(1);` 다음에 따로 `b.Hero(…);`(`Hero`는 `PutSpec`을 돌려주므로 사슬로 잇지 않는다 — IC-13·`HudTests`와 같음) → `AppRig.Attach(app, b)`(`Build` → `GameHost.Attach(s, new MemorySaveStore())` → `GameApp.AttachHost`) → 기다리기 키(`InputFrame.Key(GameKey.Space)`)를 `app.ProcessFrame` + `app.Services.Player.FinishAll()`로 6번. 새 공개 API·시험 훅을 만들지 않는다(`GameHost.NewRun`에 빛 인자를 넣지 않음) | ①② 리뷰 034 F-1: 표기 대응표(IC-13)가 새 표기를 몰랐다. `Spring`은 시험 구성 API라 그 표기를 처음 쓰는 시험 작업이 함께 더한다(P04 폴더 — Orchestrator가 범위에 넣음). ③ PlayMode에는 internal 접근이 없지만 `ScenarioBuilder.Light`·`GameHost.Attach`·`GameApp.AttachHost`는 공개이고 같은 길을 `HudTests`(P14)가 이미 쓴다(CODING_CONVENTION §4). `Light`는 `FromNewRun` 기반에도 쓸 수 있으므로 실제 층이 필요하면 `ScenarioBuilder.FromNewRun(db, seed, starter).Light(1)`도 된다. **갱신(SPIRITDEPTHS-039)**: ②는 SPIRITDEPTHS-037이 추가했다(`ScenarioBuilder.Spring`, IC-13 "있음") |
| AD-53 | **P10 보스 공개 표면(리뷰 012 "계약 갱신 필요" 1·2)**: 공개 = `IBossScript`, `BossRules`(`IBossRules` + `IBehaviourCatalog` — `RuleSet.SubCatalogs`에도 넣어 검증기가 species.json `boss.script` Id를 확인), `BossPhaseListener`(생성자 `BossRules`), `BossPhaseStatSource`, `SummonMoveEffect`. internal = 두 스크립트, `BossSteps`, `BossRules.Find`·`ScriptOf`(스크립트 = `species.boss.script ?? species id`). 처치 순서는 IC-10h(BossDefeated → 소환물 제거(+집중 해제) → 보상 → 계단 → 경험치 → 승리 기록, `RunEnded`는 Session) | 리스너·능력치 원천·기술 효과를 공개로 두는 것은 P09 `KnotStatSource` 선례와 같다(설치 파일은 같은 어셈블리라 internal이어도 컴파일되지만, 설치 시험이 `is BossPhaseListener`처럼 타입으로 확인하고 공개 슬롯 목록의 항목 타입이 보이는 편이 낫다). `Find`·`ScriptOf`는 `Rules.Boss` 안에서만 쓰여 internal로 줄였다(fix 1) — 공개 표면을 늘리지 않는 쪽 |
| AD-54 | **세이브 불러오기는 예외 없이 `Corrupt`로 끝난다(리뷰 012 R-1·R-2·R-6·W-3, "계약 갱신 필요" 4~6)**: ① `WorldDecoder`가 월드 불변식을 검사한다(IC-14b 목록). ② 사라졌을 수 있는 생물을 가리키는 Id 중 `party.focus`·`lastHeroTarget`·대기 뒤 `learnQueue`는 **나눠 준 Id**(1 ≤ id < `nextCreatureId`)면 받아들이고, 아이템 선택 후보와 대기 중인 배우기 파티원은 **존재해야** 한다. ③ `GameHost.NewRun`·`ContinueRun`은 코덱의 모든 예외(OOM 포함)를, `ContinueRun`은 `FromWorld`·`Start` 예외도 `Failure(Corrupt)`로 바꾸고 `Session`을 그대로 둔다. `NewRun`은 디코드 실패 저장을 포기 기록 없이 지운다(SPIRITDEPTHS-040부터는 더 좁게: `TryResume`을 통과한 저장만 포기 기록 — AD-57). ④ `Probe`는 본문을 JSON으로 해석하지만 디코드하지 않는다(`saveVersion`만 봄 — JSON 아님·버전 없음 → `Incompatible`, 디코드에 실패하는 올바른 JSON v1 → `Resumable`) | 저장 파일은 사용자 디스크의 믿을 수 없는 입력이다 — 이어하기 뒤 엔진 예외나 타이틀 멈춤보다 "이어할 수 없는 저장"(삭제 가능)이 낫다(F-019 AC-07). ②: `FocusPhase`는 사라진 집중 대상을 다음 **정수 시각**에야 해제하므로 정수 시각 사이의 정상 저장에 사라진 Id가 남는다(R-6 — 엔진이 만든 월드를 Corrupt로 만들던 버그). 선택 대기 두 가지는 단계를 바로 멈추고 맞는 명령만 받으므로 사라질 수 없다. ④: 시작 때 해석한 본문을 디코드(월드 복원·불변식 검사)까지 하면 타이틀 시작이 무거워지고, 결과는 이어하기 때 어차피 다시 계산한다 — 대신 Runtime이 실패를 기억한다(AD-55) |
| AD-55 | **이어하기 실패 뒤 새 런은 포기 확인 없이 시작한다(리뷰 012 W-1) — SPIRITDEPTHS-017이 구현(`ScreenFlow.cs`, 017 범위에 추가). `ShowTitle`은 `ContinueFailed`를 지우지 않는다(리뷰 017 R-3)**: `ScreenFlow.ContinueFailed`가 true인 동안 `StartRun(starterId)`는 확인 모달을 열지 않고 곧바로 `GameHost.NewRun`(→ 이어할 수 없는 저장을 포기 기록 없이 지움 — 디코드 실패 또는 `TryResume` 거부, AD-57)으로 새 런을 시작하고 true를 돌려준다. `ContinueFailed`가 false이고 `SaveStatus == Resumable`이면 지금처럼 확인 모달(AD-45 ①). 시험 입력: **올바른 JSON인 v1 저장에 디코더 오류**(예: 모르는 아이템 Id, 벽 위의 생물) → `SaveStatus == Resumable` → 이어하기 실패 → 스타터 선택 → 모달 없음·게임 화면·`Profile.TotalRuns` 불변. 두 번째 시험 입력(선택): 디코드는 되지만 `TryResume`이 거부하는 저장(예: `run.result`를 `victory`로 편집한 끝난 런 — `W9_AFinishedRunInASaveIsCorruptAndNotRecorded`와 같은 모양) → 같은 결과. 잘린 파일(JSON 아님)은 쓰지 않는다 — `Probe`가 `Incompatible`을 주어 이어하기 버튼이 아예 나오지 않으므로 이 경로를 타지 않는다 | 확인 모달 문구는 "옛 런을 포기로 기록"인데 코어는 이어할 수 없는 저장(디코드 실패 또는 `TryResume` 거부)을 기록하지 않는다(AD-54 ③, AD-57) — 확인이 사실과 다르다. Core `Probe`가 디코드까지 하게 바꾸는 대신(AD-54 ④) 실패를 이미 기억하는 Runtime이 고친다. 바꿀 파일 `Scripts/UI/Screens/ScreenFlow.cs`는 P14 폴더이므로 Orchestrator가 P15 범위에 그 파일을 더하거나 작은 P14 후속을 연다 |
| AD-56 | **Travel 이동 정책과 매듭 착용 검사 순서(SPIRITDEPTHS-037, 기획 034·035 R-019·R-022)**: ① `MovePolicy.ForTravel(World w, Pos destination)`이 `ForTravel(World)`를 **대체**한다 — 목적지가 아닌 마르지 않은 빛샘(`Tile.Spring`)은 막힘, 마른 샘은 바닥(IC-09b). ② `ItemRules.ValidateEquip` 검사 순서 = 가방 칸 → 대상 파티원 → 같은 종류(InvalidItemTarget) → 가방 가득(BagFull)(IC-10g) | ① 기획 결정("샘터 피해 가기")을 경로 정책 하나로 구현 — 시작 검사(`NoPath`)와 걸음 사이 검사(조건 7 `NoStep`)가 같은 계획 함수를 쓰므로 따로 고칠 곳이 없다. 굴림 없음. 옛 시그니처를 남기면 샘을 무시하는 호출자가 생길 수 있어 겹쳐 쓰지 않았다. ② 가득 찬 가방에서도 같은 종류 매듭은 "같은 종류" 거부가 먼저 — 순서는 038 시험(`F013_AC29_SameKindIsCheckedBeforeBagFull`)이 고정 |
| AD-57 | **이어하기 거부 규칙과 포기 기록의 공유 검사(SPIRITDEPTHS-040, 리뷰 012 W-6·W-9, 리뷰 040 W-2)**: ① `GameHost`의 private `TryResume(World, out GameSession)` 하나를 `ContinueRun`과 `NewRun`이 함께 쓴다: internal `ResumeProblem(World)`(조회만) → `GameSession.FromWorld` + `Start`(예외 → 거부) → 시작 뒤 `Run.Ended`가 아님. ② `ResumeProblem`이 거부하는 것: `run.result` ≠ none(끝난 런 — W-9), 주인공 `NextTime` > now + `MaxResumeDelayTurns`(64)턴, 주인공의 행동 수 상태(`StatusTiming.Actions`) 중 가장 큰 남은 행동 수(0 → 1) > `MaxResumeForcedWaits`(64)(W-6). 주인공 없음은 `Start`에 맡긴다(던짐 → 거부). ③ 거부 → `ContinueRun` = `Failure(Corrupt, FoundVersion, 문구)`, `Session` 그대로, **아무것도 기록하지 않음**(끝난 런 저장의 승리·패배도). 저장은 지우지 않는다(플레이어의 "저장 삭제"나 `NewRun`이 지움). ④ `NewRun`은 `TryResume`을 통과한 저장만 `RecordAbandon`(시작된 세션의 월드)으로 기록하고, 그 밖의 Resumable 저장은 기록 없이 지운다 — AD-54 ③("디코드되는 저장은 포기 기록")을 좁힘. ⑤ 디코더는 이 값들을 거부하지 않는다(형식상 합법 — 지문·시험 월드) | 편집된 저장이 타이틀을 멈추게 하거나(먼 `next`·많은 강제 대기 — `TurnEngine`에는 걸음 한도가 없음) 거짓 기록(편집된 "승리", 시작조차 못 하는 저장의 "포기")을 남기면 안 된다. 64는 엔진이 쓰는 가장 큰 값(행동 하나 ≤ 4턴, 잠듦 4)의 16배라 정상 저장은 절대 거부되지 않는다(`W6_TheResumeLimitsThemselvesStillContinue`). 두 경로가 같은 검사를 써야 "이어할 수 있음"의 정의가 하나다 — 기록은 플레이어가 실제로 이어할 수 있던 런만 남긴다. 디코더 대신 호스트에 둔 이유: 끝난 런은 지문·시험 월드에서 합법이고, 시간 한도는 시작(규칙 실행)의 문제다 |
| AD-58 | **문 칸 시야는 바꾸지 않는다 — QA 013 O-1 수용**: 시야 차단(`World` private `DoorAwareBlocker`)은 "문은 그 위에 생물이 없을 때만 막는다"(R-003) 그대로다. 막는 칸(닫힌 문)은 `Fov` 규칙대로 칸 자신이 보이고, 생물이 서서 연 문은 막지 않는 칸이라 대칭 규칙으로만 보인다. 그래서 비스듬히 보이던 닫힌 문 칸은 파티가 못 보는 생물이 그 위에 서면 기억 칸으로 어두워지고, 플레이어는 "문 위에 무언가 있다"를 알 수 있다. 이 동작을 수용하고 IC-07 `IsPartyVisible`에 적는다. 조회(IC-15)는 시야 값을 그대로 써서 그 칸을 Remembered로 보이고 생물을 보고하지 않는다 | ① 알려 주는 것이 작다: 생물의 종류·수·Id·HP는 드러나지 않고, 그 생물은 파티 쪽 문에 서 있어 보통 한두 차례 안에 보인다. 열리는 문은 로그라이크에서 흔히 보이는 신호다. ② 드물다: QA 013 퍼즈 13,273시점 중 17(약 0.13%). ③ 고치는 비용이 크다: 문 칸을 "언제나 막는 칸처럼 보이기"로 바꾸면 문 위 생물이 지금은 안 보이는 비스듬한 각도에서도 보이게 된다. AD-14의 "보인다"는 파티원 시야로 판정하므로 그 야생이 파티를 알아채는 경우도 함께 바뀐다(AI 행동 변경). 그러면 `Fov`·시야 캐시·AI 지각(P03·P06)과 Sim 기준값(행동 바이트 동일 시험, 저장 퍼즈)을 모두 다시 맞춰야 한다. 다시 보는 조건: 플레이 시험에서 이 신호가 악용된다는 보고가 오면 game-designer가 R-004에 규칙을 정하고 Map 작업을 연다 |
| AD-59 | **§11 Sim 예산을 분류별로 나눈다(SPIRITDEPTHS-042)**: "Sim 명령 전체 ≤ 6분"을 "전체 ≤ 15분" + 분류별 예산으로 바꾼다 — 봇·밸런스 ≤ 3분(그대로), 생성 ≤ 2분, AI ≤ 1분, 저장 퍼즈 ≤ 6분, QA 퍼즈·정책 ≤ 6분, 그 밖 ≤ 1분. 분류는 시험 파일로 정하고(§11 표), 판정은 보고용(시험 실패 아님). REVIEW 전 보고는 여전히 전체 Sim 명령 | 전체가 7~12분으로 는 것은 P10·P11과 그 QA가 넣은 저장 퍼즈(원칙 1을 플레이로 확인 — DS-20)·누출 퍼즈(R-004·R-023)·봇 정책 Sim 때문이고, 누출 퍼즈는 QA 013 BUG-1을 실제 층에서 잡았고(300런 중 8런), 저장 퍼즈는 DS-20 원칙 1(합법 상태는 거부하지 않음)을 플레이로 확인하는 유일한 시험이다(리뷰 012 R-7, 040의 새 상한도 이것으로 확인). 6분에 맞추려 시드·표본을 줄이면 그 보장이 약해진다. 하나의 큰 예산은 어느 분류가 자라는지 숨기므로 분류별로 둔다. 봇 예산은 밸런스 반복(043)이 쓰는 것이라 그대로 3분. 측정은 공유 컨테이너 부하에 크게 흔들리므로(같은 50개: 10분 58초 ~ 12분 4초) 상한에 25% 여유를 둔다 |
| AD-60 | **P15 창 표면(SPIRITDEPTHS-017 그대로, 리뷰 017 "계약 갱신 필요" 1·2·4·5)**: ① 조준 커서(`CursorWindow`)는 **상시 청취자** — `IsOpen = WindowContext.AwaitingCommand`, `IsModal = Mode != None`, 고르지 않을 때는 보이지 않음. 프레임 3단계 `Windows.HandleInput`에서 다른 모달이 없으면 조준이 필요한 기술 키 1~3(`NeedsAim`)을 `InputMapper.Map`보다 먼저 먹는다 — 이것이 승인된 "매핑 전 고리"이고 `InputMapper`·`GameApp`에 새 훅을 두지 않는다. 그래서 `WindowHost.AnyOpen`은 플레이 중 늘 true(게이팅은 `AnyModalOpen`). 커서를 닫아도 IsOpen은 그대로다. `WindowHost.Close(WindowId.Cursor)` = 지금 고르기의 `Cancel()` — X 키·키 1~3·HUD 기술 버튼·`BeginAim/Throw/Ribbon/Focus` 중 무엇으로 시작했든 같고, 고르기가 없으면 아무 효과가 없다(리뷰 046 W2-1 최종 규칙, SPIRITDEPTHS-047: 고르기가 시작될 때마다 protected `WindowBase.Opened`가 켜지고 `Cancel()`이 끈다 — 입력 이력과 무관). `CursorWindow.Cancel()`·`WindowContext.CloseAll()`(창 `Close()` + 안전장치로 남긴 `Cursor?.Cancel()`)도 같은 끝이다. 선택 대기 창(`ItemChoiceWindow`·`LearnChoiceWindow`)의 `Close()`는 아무것도 하지 않는다(IsOpen = 선택 대기). ② 층 순서: 보스 막대 210, 가방·파티·정보 300, 툴팁 320, 커서 350, 행동 메뉴·Esc 메뉴(·P14 로그) 400, 설정·아이템 선택·배우기·보내기 확인 450, 알림 500 — 띠 사이 값도 계약(IC-18 표). ③ 공개 표면 = IC-18 P15 절(`WindowContext`·`WindowBase`·창 10개·층 3개·도우미 `ItemActions`·`ItemIcons`·`WindowLayout`(`SideColumn`·`Toast`·`CursorHint` 포함), `WindowPoses`는 internal). ④ UI 틱 계약은 만들지 않는다: 표시 시간은 `WindowContext.Clock`(기본 `Time.unscaledTime`, 표시 전용), 툴팁 칸은 `InfoTooltipLayer.HoverSource`(기본 `InputReader.Read(app).HoverCell` — 읽기 전용 두 번째 읽기, Input을 읽는 곳은 여전히 `InputReader`) | 커서를 상시 창으로 둔 덕에 F-022 "1 → 조준, 1 다시 → 사용"을 P12 파일 변경 없이 냈다. 호버만 있는 프레임은 입력이 아니어서 `GameApp`이 창에 넘기지 않으므로 층이 스스로 읽는 것이 가장 작은 변경. dt를 UI로 넘기는 계약은 쓸 곳이 셋뿐이라 비용 > 이득 — 필요해지면 P12 변경으로 둘(Clock·HoverSource)을 함께 바꾼다 |
| AD-61 | **알림·커서 안내는 HUD 옆 열 Panel, Label 배경 스타일은 만들지 않는다(리뷰 017 R-8·계약 8, 계약 동기화 9 결정 (b))**: `toast-guide`·`cursor-hint`는 `WindowLayout.SideColumn`의 Panel(옛 뜻: 경험치 막대 아래 ~ HUD 로그 위, `UiLayout.BoardSafeArea` 밖 — **067이 바꿈**: 지금 `SideColumn` = `UiLayout.Hud(w, h)[UiNames.HudGuide]`, P-60 가이드 열 (4, 28, 200, H − 134 − 9n) up이고 그 항목은 `ClickThrough`(`WindowLayout.cs:131-135`, IC-18 WindowLayout — 계약 동기화 14, 리뷰 086 W-9)), 보드 위에 뜨는 툴팁 `tooltip-info`는 Label 둘(그림자 + 글자). `UiStyles`에 Label 배경 스타일을 더하지 않는다. F-021 "화면 위 알림" 문구는 game-designer가 이 자리로 맞춘다(SPIRITDEPTHS-048) | 셋 다 보드 입력을 막지 않는다(F-021 "입력을 막지 않음"). Label 배경은 `IUiSkin`을 넓히지 않는 AD-45 ④와 "상자 = 클릭을 막음(Panel), 글자 = 통과(Label)"라는 IC-18 규칙을 흐린다. 플레이테스트에서 알림이 눈에 안 띄면 그때 P14 Kit 작업으로 더한다(되돌리기 쉬운 결정) |
| AD-62 | **실행 아이템 아이콘 훅 = `UiItem.Sprite`(결정 (a), 리뷰 017 R-7·계약 6)**: P12 `UiItem`에 `public Sprite Sprite;`(Icon에 바로 그릴 그림, null이면 지금처럼 `SpriteKey` → `UiRoot.IconSource`), `UiRoot`에 `public Sprite IconOf(UiItem item)`(`item.Sprite != null ? item.Sprite : IconSource(item.SpriteKey)` — Unity 가짜 null을 보도록 `??`가 아닌 `!=` 비교, 소스가 준 가짜 null은 진짜 null로 바꿔 돌려줌(`s != null ? s : null`), OnGUI 아이콘 그리기가 이것을 씀). P15 `BagWindow`는 아이콘 항목에 `BoardView.ItemSprite(world, itemId)`를 넣고 `ItemIcons.Key`는 대체 키로 남긴다. `IconResolver`는 바꾸지 않는다. 구현 SPIRITDEPTHS-047 | 가방이 보드와 같은 그림(미확인 이슬의 배정 색, 부적 종이 + 문양, 식별 뒤에도 같은 그림 — CONTENT §14)을 그리는 가장 작은 길. `IconResolver` 경유는 미확인 종류의 실제 Id를 항목 키 문자열에 싣고(IC-15 정보 누출 원칙) 리졸버가 월드·보드를 알아야 해서 버림. 그림은 `SpriteBank` 캐시가 소유하므로 프레임마다 새로 만들지 않음 |
| AD-63 | **Core 공개 `Targeting.KnownLine(World w, MoveDef move, Pos cell)` — 조준 미리보기의 파티가 아는 탄·광선 직선(결정 (c), 리뷰 017 계약 9, 리뷰 046 R-1)**: 047 전 `CursorWindow.KnownLine`의 규칙을 그대로 Core로 옮겼다 — 탄 길이 min(Chebyshev, Range), 광선 Range. 보이거나 기억된 칸의 지금 지형(벽·숨은 비밀 문·문 — 문은 파티가 보는 생물이 있으면 열림) 앞에서 멈추고, **본 적 없는 칸은 지형과 상관없이 열림**(`ThrowPath`와 같음), 탄은 파티가 보는 첫 적대에서 멈춤(포함), 보이지 않는 생물 무시. `ForMove`의 private `KnownHit`은 **바꾸지 않는다**(실제 지형 — 리뷰 013 W-7, `ForMove` 결과 바이트 그대로). 대상까지의 칸이 모두 보이거나 기억되면 둘의 판정은 같다. `CursorWindow.KnownLine`과 Runtime의 적대 판정 복제는 지웠다(`ForMove`의 `KnownHit`과 `KnownLine`은 private 걷기 `WalkLine` 하나를 나눠 쓴다 — 실제 지형 / 미지 칸 열림). `MoveShapes.Hostile`·`IsParty`는 internal 유지. 구현 SPIRITDEPTHS-047(`Core/Query/Targeting.cs`) | 같은 규칙의 두 구현(Core·Runtime)이 이미 한 번 어긋났다(리뷰 017 R2-1) — 하나를 Core에 둔다. 효과: `CursorWindow`의 화면 동작은 바이트 그대로, 복제 코드만 Core로 옮겨 감. 실제 지형으로 선을 자르면 커서를 아무 칸에나 두고 휘둘러 미지 영역의 벽을 그려 낼 수 있어(리뷰 013 R-1·QA 013 BUG-2와 같은 누출) 미지 칸은 열림으로 둔다. **수용한 어긋남**: 미지 칸에 실제 벽이 있으면 커서는 빨강(후보 아님)인데 선은 그 벽을 지나 대상까지 그려질 수 있다 — 던지기 미리보기와 같은 원칙(DECISIONS 2026-12-06 "던지기 미리보기는 파티가 보는 칸의 생물·문만 반영"). 후보 목록의 예/아니요(보이는 야생에만)는 리뷰 013 W-7로 이미 수용됨 |
| AD-64 | **HUD 기술 버튼 = 키와 같은 조준(결정 (d), 리뷰 017 W-7, F-024 마우스 열)**: `hud-move-n` 클릭은 HUD 명령 가드(AD-41·AD-45 ⑤) 뒤, Travel/Rest 중이면 멈추기만 하고, 아니면 `Player.FinishAll()` → `CursorWindow.BeginAim(n)`(커서는 `WindowHost.Get(WindowId.Cursor) as CursorWindow`)이 true면 조준만 시작, false(자신·소환·재사용 대기·빈 칸·커서 없음)면 지금처럼 `UseMove(n)`. 구현 SPIRITDEPTHS-047(`Scripts/UI/Hud/HudLayer.cs`, 공개 표면 변화 없음) | 마우스와 키보드가 다르게 동작하던 것(버튼은 대상 없이 바로 `UseMove`)을 없앤다. `BeginAim`이 이미 "조준이 필요 없으면 false"를 돌려주므로 버튼 쪽 분기는 한 줄 |
| AD-65 | **화면 버튼도 모달 아래에서 꺼진다(결정 (e), 리뷰 017 W-6 — AD-45 ⑤를 타이틀·스타터로 넓힘)**: `WindowHost.AnyModalOpen`이면 `TitleScreen`(이어하기·저장 삭제·새 런·기록·설정)과 `StarterScreen`(스타터 고르기·뒤로·새 런 확인 두 버튼)의 버튼이 모두 `Enabled = false`, 항목 캐시 키에 모달 여부를 더함. 결과 화면은 열 수 있는 창이 없어 그대로. 구현 SPIRITDEPTHS-047 | IMGUI는 먼저 그린 버튼(화면 100)에 클릭을 주므로 타이틀 설정 창(450) 아래의 "저장 삭제"가 눌릴 수 있었다 |
| AD-66 | **엔진 포화 한계(SPIRITDEPTHS-041, 편집된 저장 전용)**: internal `World.MaxNextCreatureId` = 2^30(`AddCreature`가 null — 재출현은 건너뛰고 RespawnsDone은 셈, 소환은 멈춤, 시험 훅 `Spawn`은 `InvalidOperationException`, 디코더는 Corrupt), `World.HpLimit` = 2^30(레벨업·진화·튼튼 이슬·영입의 HP, 디코더 `hp` 상한 `MaxSavedHp`), `World.MaxStatBoost` = 2^20(튼튼 이슬·단련 부적의 perm), `Deck` 계수기는 `DrawCount` int.MaxValue에서 둘 다 멈춤(동결 쌍 refills = int.MaxValue / Size). hp% 계산은 long(`Targeting.HpPct`와 AI `AiActions.HpPct`는 int.MaxValue에서 자름 — AI 쪽은 SPIRITDEPTHS-047). 한도에 닿은 저장의 보스 층은 보스 없음(수용) | DS-20 원칙 1(디코더 상한 ≥ 엔진이 만드는 값) 때문에 상한의 편집된 저장이 플레이 뒤 다시 저장되지 않던 "알려진 한계" 4줄을 닫는다. 합법 플레이는 한참 아래라 결과·Sim·BalanceReport 불변(리뷰 041 확인) |
| AD-67 | **`SoundBoard` 음량 읽기(결정 (f), 후속 목록 "SoundBoard BGM volume getter")**: P12 `SoundBoard`에 `public int BgmVolume { get; }`·`public int SfxVolume { get; }` — 마지막 `SetVolumes(bgm, sfx)` 값을 0..100으로 자른 정수(처음 80, 지금 내부 0.8f와 같음). 읽기 전용(get + private set — `SetVolumes`만 씀), 소리 동작은 그대로. 구현 SPIRITDEPTHS-047(`Scripts/Systems/SoundBoard.cs`), 시험 `Tests/PlayMode/Windows/MenuTests.cs` 설정 시험(← 배경음 −10 뒤 `Services.Sound.BgmVolume` = 프로필 값, 효과음도) | 지금 시험은 프로필 저장만 확인하고 설정 창이 실제로 `SetVolumes`를 불렀는지는 볼 수 없다. 쓰기 경로(`SetVolumes`)를 바꾸지 않고 읽기만 더하는 가장 작은 변경 |
| AD-68 | **(AD-69로 대체됨 — 아래)** **Sim 예산 초과는 표본 정규화로 맞춘다(Orchestrator 결정 2026-12-06, 045 — architect가 §11에 기록)**: AD-59 예산(전체 ≤ 15분, QA 퍼즈·정책 ≤ 6분)을 유지한다. 044 뒤 런이 길어져 넘친 몫은 045 QA 단계에서 qa-engineer가 해당 시험의 표본을 런당 결정 수 상한으로 묶어 줄인다. 런·스타터·시드 범위와 AC가 정한 표본(F-025 AC-01·AC-06·AC-08의 900런)은 줄이지 않는다. 시험 약화가 아님을 전후 표본 수로 보인다(AGENTS.md §11) | 늘어난 시간은 같은 코드 경로를 더 오래 보는 것이라 표본을 묶어도 검사 범위가 줄지 않는다. 예산을 올리면 분류별 예산이 자라는 것을 감추게 된다(AD-59의 목적). 측정·정규화 대상 결정은 시험 소유자(QA) 몫 |
| AD-69 | **Sim 시간은 검사·표본을 줄이지 않고 맞춘다(Orchestrator 결정 2026-12-07, AD-68 대체 — architect가 계약 동기화 11에서 기록)**: QA 퍼즈·정책 분류 예산 6분 → **8분(480 s)**, 전체 ≤ 15분과 다른 분류 예산(AD-59)은 그대로. 줄이는 수단은 검사·표본을 바꾸지 않는 것만 — 세계 인코딩을 표본마다 한 번, `AddHidden`의 함정 집합, 시험 어셈블리 안의 결정적·지연 생성 런 캐시로 `BotSim` 실행·정책 추적을 다른 Sim이 다시 씀(QA 045 §3 안 (b)). 같은 표본 수·같은 돌연변이 검출 집합으로 동치를 보인다. 작업 SPIRITDEPTHS-051 | 보폭 표본(AD-68)은 Query 누출 돌연변이 L5 검출을 14런 → 0~2런으로 떨어뜨렸다(QA 045 §3) — 실제 층에서 QA 013 BUG-1 같은 결함을 찾는 유일한 시험의 범위 손실. 손실 없는 줄이기만으로는 QA 분류가 360 s에 못 미칠 것으로 보여(계획 때 추정 약 455 s — 051 실측 435 s, §11), 범위를 지키는 가장 작은 예산 변경으로 480 s |
| AD-70 | **연출 층과 연출 시계(계약 동기화 12)**: Runtime에 `Scripts/Fx/`(`SpiritDepths.Runtime.Fx`)를 두고 이징·트윈·페이더·입자·흔들림·떠오르는 글자·배너를 모은다. 모든 연출·소리 시간은 `ProcessFrame`의 dt 합이고(`Time.*` 금지), 연출 무작위는 `AppServices.FxRandom`(시드 1) 하나 — 시험이 dt로 정확히 조절하고, 소리 장치·그래픽 장치 없이도 논리 값이 같다(PRESENTATION §1.10). `Fx`는 `Systems`만 참조(순환 없음) (작업: 058~068) | 시험 가능한 연출 시간(PRESENTATION §0.1 [Play]), 결정적 연출 무작위(§1.7), 작업 058~068이 같은 부품을 씀 |
| AD-71 | **클립 재생과 입력 버퍼가 "입력이 오면 FinishAll"을 대체(055)**: 한 단계 → 클립(막음·겹침·무대), 입력은 막음 클립을 자르지 않고 날 입력 한 칸 버퍼(마지막이 이김)로 입력 가능 시점에 그때의 World로 해석. `FinishAll`은 창을 여는 입력·화면 전환만. 버림 판정(①⑤⑥)은 Runtime `StepAlerts` — Core 자동 행동과 같은 뜻이지만 표시용 판정이라 Core에 새 API를 만들지 않는다(버퍼·버림은 Core 없이 끝남 — 058이 바꾼 Core 다섯 파일은 AD-81의 명령·설정 표면뿐, 리뷰 057 N-7). HUD 명령 버튼도 같은 버퍼 길(AD-64의 `FinishAll` 대체) (작업: 058) | F-027 2(055) — 재생을 끝까지 보이되 미리 누른 입력은 먹힘. 버퍼·버림은 Core 변경이 필요 없음(058의 Core 변경은 AD-81 몫만) |
| AD-72 | **055 입력 규칙의 Core 표면은 덧붙임만**: `Command.Move(d, pickup)`·`Travel(cell, thenDescend)`·`Approach(wildId)`(`CommandKind` 맨 끝), `AutoStopReason` 12·13 덧붙임. 기존 팩토리·`ToString`·봇·Sim·세이브 불변. `Approach` 대상은 private 자동 행동 상태에만(자동 행동은 저장하지 않음 — §4.5), 이어 가기 슬롯·공격 대상은 Runtime에만. 공격 대상 순서는 Core `Targeting.Wilds`(IC-19g) 하나 (작업: 058 = `Move(d, pickup)` 표면, 059 = 나머지 — AD-81) | 봇·Sim·세이브를 건드리지 않는 가장 작은 Core 변경(055 "바뀌지 않는 것") |
| AD-73 | **프로필 덧붙임 키는 `profileVersion` 1 그대로**: 새 설정(누르고 걷기·확대 조정·화면 효과·격자·키 표)과 `regionStoriesSeen`은 선택 키 — 없으면 기본값, 잘못되면 그 값만 기본값(기록을 지우지 않음). 키 표의 뜻 검사는 Runtime `KeyMap`(F-027 5 "표 전체 기본값"). 런 세이브(`saveVersion` 1)는 바뀌지 않는다. 다운그레이드 미지원 (작업: 058 — AD-81) | 옛 프로필 그대로 읽기(055 5), 기록 보존, 버전 이전(migration) 코드 불필요 |
| AD-74 | **`{키:동작}` 자리 표시는 데이터에 그대로, 채우기는 Runtime**: 키 표는 Runtime 개념(`GameKey`)이라 Core 문구·`guides.json`은 자리 표시를 그대로 두고 `KeyMap.Format`이 보일 때 채운다. Core 로그 줄에는 키 이름이 없다 (작업: 059, 067) | Core가 Runtime 키 개념을 몰라도 됨(의존 방향 §3.1), 키를 다시 정하면 모든 문구가 따라감(F-027 5) |
| AD-75 | **그림 클립 = 따로 된 그림 id**: idle = 기본 그림 `creature_<종>`(2~4장), 나머지 클립 = `<기본 id>_<run/attack/cast/faint>`(P-17의 장 수는 모두 ≤ 4이므로 `MaxFrames` 4 유지). `fps`·`seq`는 선택 필드. 큰 그림은 id 앞머리 크기 등급(`illust_*` 192×108, `title_layer_*` 480×(360의 약수), `title_logo` 240×64). 문 상인방 `door_lintel`은 16×4(P-43 "위 4 ap") (작업: 060, 064) | DS-30 한도·해석기를 거의 그대로 둠, 063 그림 작업이 단순(클립 하나 = 그림 하나) |
| AD-76 | **그림·소리 세트 규칙(전부 또는 전무)**: 구현 작업은 대체 표현으로 AC를 통과하고, 콘텐츠 작업은 세트를 한 커밋에 채운다 — 데이터 시험은 "세트가 모두 있거나 모두 없음"만 요구하므로 구현·콘텐츠가 어느 순서로 들어와도 같은 시험이 통과한다. 완성 여부는 콘텐츠 작업의 리뷰가 `MissingInSet`로 확인. 새 그림 파일 `fx.json`·`title.json`은 선택 파일(있으면 읽음) — 콘텐츠 작업이 만들고, 파일마다 주인 하나(DS-33) (작업: 060, 064, 063·065·069·070) | 병렬 콘텐츠·구현 작업의 순서 독립, 부분 콘텐츠를 시험이 잡음 |
| AD-77 | **소리 확장**: `MaxSoundSeconds` 1.5 → 3.5, `MaxLoopSeconds` 32 → 120, 층 `decay`·`lowpass`, 소리 `echo`·`pitch`, 목소리 `vibrato`·`decay`·`lowpass`, 곡 `echo`. 지역 곡 목록은 `music.json` `playlists`(id = 지역 `music`) — 콘텐츠(regions.json) 형식 불변. 필수 효과음은 "레거시 11 또는 카탈로그 78", 카탈로그 전에는 Runtime이 레거시로 대체 (작업: 060, 061) | PRESENTATION §9.3·P-66 요구(3.0초 징글, 60~90초 곡, 감쇠 꼬리), 데이터 형식 변경 최소 |
| AD-78 | **픽셀 AC는 CPU 합성, 프레임 예산은 구조 예산**: CI Unity 시험에 그래픽 장치가 없을 수 있으므로 [Play] 픽셀 AC는 그리는 코드와 같은 텍스처·층 순서로 만든 CPU 합성(`BoardView.ComposeRegion`, `NineSlice.Compose`)으로 단언하고, 장치가 있을 때만 렌더 텍스처를 쓴다(`Ignore` 금지). 프레임 예산(PRESENTATION §1.7)은 시간 단언 없이 개수·할당 예산으로(IC-21l) (작업: 060~068) | 그래픽 장치 없는 CI에서도 AC가 실제로 검사됨, 공유 기계 시간 편차 |
| AD-79 | **정수 UI 줌은 보드 줌과 따로(SPIRITDEPTHS-071 P-50)**: `UiZoom.U` = max(1, min(floor(W/480), floor(H/344))), 가상 화면 = (floor(W/U), floor(H/U)), 전체 화면 틀 480×360 up의 원점 = (floor((Vw − 480)/2), floor((Vh − 360)/2)) — 가상 높이 344~359에서 위아래 최대 8 up가 잘리고 내용은 틀 y 8~352 안. 보드 줌 Z = `CameraRig.ZoomFor`(그대로, `Mathf.RoundToInt`)와 묶지 않는다. 보드 안전 영역(P-60 (0, 28, W − 34, H − 60) up)도 `UiZoom.BoardSafeArea` 한 곳(카메라·태그 카메라·시험이 함께 씀). 한국어는 OS 글꼴을 정수 픽셀 크기로(픽셀풍 한국어 글꼴은 라이선스 확인 전 미도입). 층 순서 덧붙임: 떠오르는 낱말 150, 키 설정 460, 배너 600, 화면 번쩍임 700, 페이더 890 (작업: 058, 060, 062, 067) | 071이 정한 식(720p·1080p는 가상 640×360으로 보드 기본 줌과 같고, 그 밖의 크기에서는 다를 수 있음), 안전 영역을 UI 레이아웃과 떼어 카메라·HUD 작업이 병렬로 돌 수 있게 |
| AD-80 | **058~070 파일 소유(§14.5, 1회차 수정)**: 058은 Runtime 전체 + Core 표면 다섯 파일(AD-81), 059는 혼자 돌며 `Core/`·`Scripts/`·시험 전체(커서·정보·HUD·창 시험 포함 — R-8), 065는 `fx.json` 하나, 066은 `Scripts/Gameplay/`·Media 새 파일 둘·`GP/Board/`(입자 API는 060이 끝냄 — R-18), 067은 `Scripts/UI/`·`Systems/`·`GP/Windows/`·`GP/Systems/`·`GP/Screens/`, 068은 `Scripts/UI/Screens/`·`Gameplay/`·`Systems/`, 069는 063 뒤(README 차례), Media·데이터 시험은 060 → 064 차례. 병렬 작업 사이의 접점(`ShowGrid`·`AttackTarget`·`ResumeSlot`·`NoticeBoard`·`CameraRig.LookAt`·`KeyMap`·`UiZoom`·`UiItem` 필드·`Banner`·`HudAlpha`·`ParticlePool`)은 선행 작업이 만든다 (작업: Orchestrator가 task 파일에 반영) | 병렬 작업 사이 파일 겹침 0(Orchestrator 요구), 접점 시그니처를 선행 작업에서 고정 |
| AD-81 | **058 → 059 순서를 지키고, 058이 쓰는 Core 표면만 058로(리뷰 057 R-11 — 안 B)**: 058은 `Command.Pickup`·`Move(Dir, bool)`·그 `ToString`(세션 동작 없음)과 IC-19d 전부(`ScreenFxLevel`·새 `Settings` 값·`Profile.RegionStoriesSeen`·`MarkRegionStorySeen`·`ResetGuides`·DS-21 코덱)를 만든다. 밟아서 줍기 세션 동작·`Travel(…, descend)`·`Approach`·쉬기 거부·멈춤 사유·문구·`Targeting.Wilds`는 059. 설정 적용(IC-21k)의 음량·`Fast`·`ScreenFx`·`Keys`·`HoldToWalk` 단계도 058 (작업: 058, 059) | 059는 058의 `InputRouter`·`InputMapper`·`KeyMap`에 클릭 규칙을 더하므로 059 → 058로 바꾸면 059가 Runtime 틀까지 떠안는다. 058이 쓰는 Core 표면은 작고(파일 다섯) 봇·Sim·런 세이브를 건드리지 않는다. `KeyMap`·`HoldWalker`의 주인이 그 설정 값을 적용 |
| AD-82 | **로그 자리의 Runtime 한 줄 = `NoticeBoard`(리뷰 057 R-6)**: 거부 사유 줄, 꽁꽁 동료 자리 바꾸기 줄(Core는 일반 `Blocked`), 계단 도착 안내를 `AppServices.Notices` 한 곳이 낸다 — 로그 자리의 가장 새 항목, 다음 명령·층 도착·화면 바뀜에 지움. 판정은 `InputRouter.OnSubmitted`(Core에 명령을 내는 모든 길이 부름) (작업: 059 — 로그 그리기·줄바꿈은 067) | CONTENT §16.7 줄에 주인·트리거가 없었음(F-027 AC-11, F-028 AC-23·26). Core 이벤트·세이브 변경 없이 표시만 |
| AD-83 | **떠오르는 낱말은 IMGUI 글(리뷰 057 R-9)**: P-13의 한국어 낱말은 `FloatingWordLayer`(Order 150)가 보드 좌표를 화면으로 옮겨 `UiItem` 글(7 × Z px, 8방향 외곽선)로 그린다. 숫자·"..."는 지금처럼 `PixelFont` 그림. 시험은 `FloatingTextLayer.Items` 모델로 단언(글자 픽셀이 아님) (작업: 060) | 픽셀 글꼴에 한국어가 없고 미리 그린 낱말 그림도 없음(P-13). 동적 글꼴 텍스처는 읽을 수 없어 굽기가 불안정. 글꼴이 없는 CI에서도 모델은 같음 |
| AD-84 | **곡 합성 시점 고정(리뷰 057 R-23)**: 60~120초 곡은 `SoundBoard.Prewarm`으로 Boot(`bgm_title`)와 층 이동·이어하기 카드의 검은 동안(도착 층이 쓸 곡)에만 합성한다. 그 밖의 합성은 `LateRenders`로 세고 구조 예산 시험이 0을 단언 (작업: 062) | 보스 페이즈·곡 목록 A→B에서 메인 스레드 멈칫 방지. 검은 화면 동안의 멈칫은 보이지 않음 |
| AD-85 | **창이 아닌 겹침 연출 중 FinishAll이 지우는 것은 보스 배너 하나, 선택 창은 배너 뒤(SPIRITDEPTHS-071 P-22)**: 보스 배너는 `StepFinished`에서 대기 → 다음 프레임 0초, 선택 창은 `!Player.Blocking && !Banner.HoldsChoice`(배너가 끝난 다음 프레임). 창을 여는 입력은 `FinishAll` → `Banner.EndNow()` → 선택 창만 또는 누른 키의 창. 건너뛴 보스 클립은 그 `ClipStarted`(FinishAll 프레임)를 곡·예약·보스 바의 0초로. 런 종료 걸음부터는 창 입력을 무시(런 종료 문, §1.5). **계약 동기화 13 [본선]**: 런을 끝내는 걸음(`RunEnded`)은 보스 배너를 만들지 않고(`BossBanners.For` → null, 062 R-3) 5층 곡 예약도 만들지 않으며, 패배·승리 무대 시작이 예약을 취소한다. 패배 무대 0초에 `TransitionDirector`가 `Music.CancelScheduled()` → `Banner.EndNow()` — 앞 걸음의 보스 배너(떠 있음·사라지는 중·대기)는 사라짐 없이 그 프레임에 없어진다(0.20초 사라짐은 보스 배너끼리만, 073, PRESENTATION §14.1 30) (작업: 058 틀, 062, 073) | F-029 5·AC-07, P-22 AC-05~08, F-027 AC-24, P-03 AC-06 — 바꿀 곳을 `InputRouter` 3c·3f와 `Banner` 두 곳으로 |
| AD-86 | **P-28 보스 바는 재생된 HP를 보인다(SPIRITDEPTHS-074 기획 변경, PRESENTATION §14.1 32 — 068 구현)**: 막대·n/m = 걸음 시작 HP + 재생된 그 보스의 `HpChanged`, 바뀌는 순간 = 머리 위 HP 바(P-14)와 같은 프레임(공격·기술은 `Impact`, 그 밖은 `ClipStarted`). 격파 걸음은 0/m을 격파 클립(1.00초) 끝까지 보이고 다음 프레임에 끊어 없앰. `FinishAll`이면 그 프레임에 끝 상태. 구현은 `BossBarLayer` 안 상태 + `EventPlayer` 구독·`Player.Current` 읽기 — **새 공개 멤버·새 이벤트 없음**(필요하면 덧붙임만) (IC-21i "보스 바가 보이는 HP", 작업: 068 — `BossBarLayer.cs`를 068 범위에 더함) | 062의 "재생 시작에 규칙 상태" 표시는 격파 타격 전에 바가 사라지고 숫자가 맞기 전에 줄어 P-14와 어긋났다. 규칙 상태는 그대로(표시만) — Core 변경 없음 |
| AD-87 | **보이는 야생이 없을 때 F4 = Runtime 거부(SPIRITDEPTHS-074 기획 변경, F-028 AC-21 (g), PRESENTATION §14.1 42 — 068 구현)**: `Target.Refresh` 뒤 `Target.Id`가 없으면 마지막 대상이 있든 없든 `Notices.Show(Texts.Reject(RejectReason.NoTarget), reject: true)` + `sfx_reject` 1번. Core 명령·턴·`OnSubmitted` 없음, 이어 가기 칸 유지. 대상이 있으면 지금처럼 `Focus(Target.Id)`. `InputRouter.cs` 안의 바꿈만, 새 공개 멤버 없음 (IC-21d F4, 작업: 068) | 본선(059)의 `Target.Id ?? LastHeroTargetId`는 마지막 대상이 있으면 Core 거부(턴 없음), 없으면 무반응으로 갈라졌다. 문구는 Core `Texts`의 것을 그대로 써서 CONTENT §16.7과 한 곳 |
| AD-88 | **HUD 동적 항목은 풀에서 오고 다음 Build까지만 유효(SPIRITDEPTHS-080, 리뷰 067 W-8·080 W-6 — 계약 동기화 14)**: `HudLayer`의 동적 항목은 `Build`마다 같은 차례로 다시 쓰는 풀 항목이다(`HudLayer.ResetItem`으로 새 항목 값). 그래서 ① UI 항목 참조를 프레임 너머로 들고 있지 않고 ② `Press`와 `RunPendingPress` 사이에 `Refresh`를 부르지 않으며(지금 길: 1단계 `RunPendingPress` → 6단계 `Refresh`) ③ `UiItem`에 필드를 더하는 작업은 `ResetItem`에도 초기화를 더한다(반사 시험 `HudFollowUpTests.W8_APooledItemIsResetLikeANewItem`) (IC-18 "항목 수명", IC-21h "HUD 항목 풀") | CODING_CONVENTION §3 "프레임마다 할당하지 않는다"를 HUD에서 지키는 가장 작은 방법. 대가는 수명 가정 하나 — 문서·시험으로 고정 |
| AD-89 | **생물 덮개의 깊이는 ActorZ 한 걸음 안의 지역 z(SPIRITDEPTHS-077·081, 리뷰 077 W-A·081 W-1 — 계약 동기화 14)**: 몸 z = `ActorZ(id)`(−(id & 0x3FFF) × 0.0001), 덮개는 그 자식으로 지역 z만 다르다 — 시전 대체 외곽선(P-17 — 코드 `LiftOutlineZ`) −0.00001 < 물들임·빛·영입 외곽선(`RecruitOutlineAlpha`) −0.00002 < 얼음 −0.00004(더 가까움)(이름은 PRESENTATION을 따름 — 리뷰 086 W-7). sortingOrder는 몸과 같게 복사(`SetActorOrder`). 걷는 생물의 순서는 발이 있는 줄(`FeetRowOrder`) (IC-21g "생물 그리기 깊이와 줄") | 같은 sortingOrder의 스프라이트는 깊이로 정렬된다. 덮개가 ActorZ 한 걸음(0.0001)을 넘으면 같은 줄의 id가 큰 생물 위에 그려졌다(리뷰 077 W-A). float 해상도(약 1.2e-7 at 1.64)보다 충분히 크다 |
| AD-90 | **068이 AD-86·AD-87의 "새 공개 멤버 없음"에서 벗어난 것을 받아들임(계약 동기화 14)**: 068은 시험·프레임 규칙에 필요한 작은 표면을 더했다 — `BossBarLayer.ShownHp`, `AppServices.FrameNumber`(internal set — 보스 바 자르기 프레임), `InputRouter.SfxReject`, `ScreenFlow`의 고르기 멤버와 internal `PresetStarter`, `CameraRig`의 확대·끌기 멤버. 또 IC-21d 3단계의 "처음 맞는 것 하나만"에서 **3g(확대)는 프레임을 끝내지 않는다**(리뷰 068 R-1·N-1) (IC-21d·g·i·o) | 모두 덧붙임이고 동작은 AD-86·AD-87 그대로다. 3g 예외는 확대 입력과 같은 프레임의 방향 키 뗌을 누르고 걷기가 놓치지 않게 한다 |

## 14. 구현 작업 분해 (Orchestrator가 `task.py new`로 만든다)

`--scope` 표기: `G/` = `Games/SpiritDepths/Unity/Assets/Game/`, `GT/` = `G/Tests/EditMode/Core/`, `GP/` = `G/Tests/PlayMode/`. 폴더는 끝에 `/`. 새 파일·폴더의 `.meta`는 각 범위에 포함(`gen_meta.py`).
**중간 폴더 `.meta`(M-04)**: `check_scope.py`의 `_match`는 범위 항목 `X/`에 대해 `X/` 아래 파일, `X` 자신, `X.meta`만 허용하고 **부모 폴더의 `.meta`는 허용하지 않는다**. 아직 없는 중간 폴더 `G/Core/Rules`, `GT/Rules`, `G/Data/Resources`, `G/Art/Resources`, `G/Audio/Resources`의 `.meta`는 그 폴더를 처음 만드는 작업의 범위에 **파일 항목**(`…/Rules.meta` — `path == entry`로 맞음)으로 넣었다. 폴더 하나의 `.meta`는 정확히 한 작업에만 있다. 이미 있는 폴더(2026-12-01): `Core/`, `Scripts/{Systems,Gameplay,UI}/`, `Tests/EditMode/Core/`, `Tests/PlayMode/`, `Data/`, `Art/`, `Audio/`, `Editor/`, `Prefabs/` — 그 바로 아래 폴더(`G/Core/Util/` 등)의 `.meta`는 폴더 항목 자신으로 맞는다. 보고 전 `check_scope.py`와 `check_meta.py`를 둘 다 돌린다(CODING_CONVENTION §6).
**공통 금지**(모든 작업): asmdef, `G/Editor/`, `Unity/Packages/`, `Unity/ProjectSettings/`, `Core.Build/`, `Core.Tests/`, `Docs/`, 다른 작업의 폴더. 범위 밖 공개 표면이 바뀌어야 하면 구현하지 말고 계약 변경을 요청한다(INTERFACE_CONTRACTS 끝 절).
작업 번호 P01~P15는 계획 번호다(실제 ID는 Orchestrator가 SPIRITDEPTHS-003부터 붙인다).

### 14.1 순서 (DAG)

```
P01 → P02, P03
P02, P03 → P04
P04 → P05, P07, P12            (병렬)
P05, P07 → P06 → P08 → P09 → P10 → P11
P12 → P13
P05, P12 → P14
P11, P13, P14 → P15
```

- **병렬 가능**: P02 ∥ P03(데이터 vs 지도·상태, P03 시험은 인라인 JSON). P04 뒤: **P05 ∥ P07 ∥ P12**(Rules/Combat·Status·Moves vs Gen vs Runtime — 범위 겹침 없음, 서로의 결과 불필요). P12 뒤: **P13**, P05·P12 뒤: **P14**. P13·P14는 P06~P11(Core)과도 병렬.
- **직렬**: Core 뼈대 P01 → P03 → P04. M2~M4 Core(P06 → P08 → P09 → P10 → P11)는 앞 작업의 공개 클래스를 쓰므로 직렬. P06은 P05(전투)와 P07(실제 생성 층 — F-009 AC-11) 둘 다 끝난 뒤. P14는 결과 화면 AC(F-001 AC-11)가 런을 실제로 끝내야 하므로 P05 뒤(그을음 틱으로 주인공이 쓰러짐). P15는 Core 마지막(P11)·그림(P13)·화면(P14) 뒤.
- 마일스톤: **M1** = P01~P05, P07, P12, P14(+P06의 M1 AC) / **M2** = P06·P08 / **M3** = P09, P13 / **M4** = P10, P11, P15. GAME_DESIGN의 "각 AC는 쓰는 기능이 모두 들어온 마일스톤에서 검증" 원칙에 따라 AC를 아래처럼 작업에 나눴다(C-01 반영). **배정 규칙**: AC는 그 AC의 모든 단계(구성·명령·판정)가 그 작업과 그 작업의 의존 작업만으로 실행되는 작업에 둔다. 한 AC가 두 작업에 걸치면 앞 작업은 `_Part`(빠진 부분과 맡은 작업을 주석에), 뒤 작업이 전체를 시험한다.

### 14.2 작업표

| P | 담당 | 제목 | 의존 | file_scope | verify (권장) | 수용 기준 (작업 파일에 그대로) |
|---|---|---|---|---|---|---|
| P01 | developer | Core 기반 계약: Util·Json·Content·Commands·Events·AssemblyInfo | 002 | `G/Core/AssemblyInfo.cs`, `G/Core/Util/`, `G/Core/Json/`, `G/Core/Content/`, `G/Core/Commands/`, `G/Core/Events/`, `GT/Util/`, `GT/Json/`, `GT/Content/`, `GT/Support/` | core-tests, review | IC-01~IC-05 표면 그대로(`Tile`·`Tiles`는 IC-01 `Util`). `AssemblyInfo.cs`에 `InternalsVisibleTo("Core.Tests")`·`("SpiritDepths.Tests.EditMode")` 두 줄(AD-21) + dotnet 시험이 Core의 internal 멤버 하나를 쓰는 시험 1개. PCG32 기준값(IC-01 시험 벡터: 시드 → 첫 5개 출력)·`Below` 거절·`Seeds.Create` 고정값, `GameTime` 연산·문자열, `Deck` 즉시 재충전·`DrawCount`·`Clone`, `RngStream` 강제 값(d100·V만, 범위 검사). JSON: RFC 8259 읽기(중복 키·주석·후행 쉼표 거부, 줄·열 오류 위치), `AsDouble`(불변 문화권, NaN·Infinity 거부), 정식 쓰기 왕복, 팩토리 `MakeNull`…`MakeObject`(AD-20). `ContentLoader`가 DS-1~DS-16 15개 파일을 읽고 `ContentValidator.ValidateData`가 DS의 검증 규칙 전부를 오류로 보고(규칙마다 인라인 픽스처 시험 1개 이상). `ElementChart`가 R-007 표 25칸 + 무속성(F-004 AC-13, 픽스처 고리로). 모든 이벤트 클래스·명령 팩토리 존재(표면 시험). `TestContent`(디스크에서 `Data/Resources/Content`·`Art/Resources/Art`·`Audio/Resources/Audio` 찾기 — dotnet·Unity 경로 둘 다, 못 찾으면 시도한 경로를 담은 예외) |
| P02 | content-designer | 규칙 데이터 JSON (CONTENT §1~§13 전사) | P01 | `G/Data/Resources.meta`, `G/Data/Resources/Content/`, `GT/ContentData/` | core-tests, review | DS-1~DS-16 형식으로 15개 파일. `ContentLoader.Load` 오류 0. 전사 시험: 종 16(스타터 3·보스 2, 공통 표기 "자주 쓰는 값" 9개 = R-005 계산), 기술 31(§3 표 전 열), 상태 11, 아이템 20(`revival_lamp.hpPct` 50 — 되살림 HP의 유일한 출처, AD-29), 함정 4·지역 덱 합 8·9, 미확인 풀 8·8, 층 10행(§7), 출현 덱 8층(합 10·11·12·12·13·14·14·14), 방 덱(§7.2·§8), 아이템 덱(분류 합 15, 종류 덱 §9), 보장 묶음 2, 시작 가방, 보스 지도 2장(21×21, §10 좌표 표의 모든 칸), 경험치 표(§11 누적 Lv7 135·Lv13 450·Lv20 1045), 가이드 12. IP 원칙(이름 한국어 원문 그대로) |
| P03 | developer | 지도·상태 모델·능력치 단계 | P01 | `G/Core/Map/`, `G/Core/State/`, `G/Core/Rules.meta`, `G/Core/Rules/Stats/`, `GT/Map/`, `GT/State/`, `GT/Rules.meta`, `GT/Rules/Stats/` | core-tests, review | IC-06·IC-07(internal 생성·변경 API 목록 포함 — 시험은 이것으로 상태를 만든다, AD-21)·IC-08(인터페이스·`RuleSet` 기본값 — 성장 슬롯 `Growth`의 Null 동작 포함(AD-31)·`Freeze`·`MarkInstalled`/`InstalledModules`)·IC-09a `StatCalculator` 그대로. 시야: F-003 AC-05의 반경 칸, 닫힌 문·키 큰 풀 막힘(칸 자체는 보임), 대칭성 무작위 지도 100개 검사. `DistanceField`·걸음 거리(벽·숨은 비밀 문만 막음), `StraightLine`(F-005 AC-17 칸 목록), `StepPlanner`(공통 약속 1~4단계·도착 정의, F-010 AC-18의 A·B 선택을 순수 함수로). 능력치: R-005 예(흙강아지 Lv5 야생 40→30·11→7), 공통 표기 "자주 쓰는 값" 9개, `StatOverride`, 수정자 단계·내림 순서(가짜 소스로). `Bag` 쌓기 규칙(R-022: 20·16칸·일부 넣기), 바닥 더미 LIFO·합치기. `WorldJson.Encode`가 DS-20 "world" 본문의 모든 필드를 정해진 순서(사전 계열은 DS-20 순서 규칙, W-07)로 씀(필드마다 internal API로 값을 바꾸면 문자열이 바뀌는 시험). 시험 콘텐츠는 인라인 JSON |
| P04 | developer | 턴 엔진·세션·이동·자동 행동·호스트 골격·시험 구성 | P02, P03 | `G/Core/Session/`, `G/Core/Rules/Movement/`, `G/Core/Testing/`, `GT/Session/`, `GT/Rules/Movement/`, `GT/Testing/` | core-tests, review, qa, unity-compile, unity-editmode | IC-09b·IC-09c·IC-13·IC-14a의 `GameHost`/`ISaveStore`/`MemorySaveStore`/`IRunPersistence`/`LoadError`·`LoadResult`(AD-30) 골격 그대로. `GameHost.MarkInstalled` 중복 예외(AD-33), `RuleSetFactory.CreateSessionOnly`. 배우기 큐 처리(§4.1 4단계, §4.2)와 `SessionTestHooks.GiveExp`는 `Rules.Growth`만 부름 — 가짜 `IGrowthRules`로 호출 시점·순서·결과 이벤트 전달만 시험(R-012 결과는 P08, AD-31). 시험은 설치 결과(Null 슬롯·`InstalledModules` 전체)를 단언하지 않는다(IC-08). 턴 엔진 §4.2(같은 시각 순서, 생성 시각+1, 시작 시각 사건 없음, `ApplyAt` 순서), 거부 우선순위(R-029)·거부 시 지문 불변, `RuleSetFactory` partial 설치 선언 전부 + `InstalledModules`에 `"session"`, `FallbackFloorBuilder`, 도착 배치 R-019, 들어섬 처리 순서와 리스너 루프 중단 규칙(IC-09b, AD-26 — 가짜 리스너로 시험), `LogWriter`(모든 이벤트 종류의 한국어 줄, 100줄 보관 — F-024 AC-05). **M1**: F-002 AC-06; F-003 AC-01·02·03·05·06·07·09·10; F-023 AC-01·02·06·07. `ScenarioBuilder`가 IC-13 표의 모든 표기를 지원(각 표기 시험 1개 이상, `Respawn`·`Spawning` 기본값, `SetHp`·`Remove` 의미 포함, `Exp(파티원, n)`은 가짜 `IGrowthRules`로 위임만). Unity EditMode에서 `InternalsVisibleTo("SpiritDepths.Tests.EditMode")`가 동작함(P03 시험이 Unity에서 컴파일·실행됨) |
| P05 | developer | 전투·상태·기술 | P04 | `G/Core/Rules/Combat/`, `G/Core/Rules/Status/`, `G/Core/Rules/Moves/`, `GT/Rules/Combat/`, `GT/Rules/Status/`, `GT/Rules/Moves/` | core-tests, review, qa, unity-compile, unity-editmode | IC-10a·IC-10b·IC-10c 표면(`MoveShapes`는 Combat). 쓰러짐 처리 §4.3, `DamageListeners`/`KillRewards`/`IReviver` 호출 순서. 주인공 패배 = `w.EndInDefeat(cause, sourceSpeciesId, detailId)`만(AD-35 — 사인 문장·`RunEndedEvent`는 만들지 않음, `CreatureFaintedEvent.Cause` = `HpCause`, 기술 피해의 `detailId` = 기술 Id·부딪힘 `bump`). `LastHeroTargetId`(AD-27: 탄 조준 → 그 야생, 빗나가도 설정, 퍼짐·기본 공격·빈 칸 조준 → 불변). 설치 표시 `combat`·`status`·`moves`. **M1**: F-002 AC-02; F-004 AC-01·02·03·06·07·08·12. **M2**: F-001 AC-08; F-002 AC-03·04·07·08; F-003 AC-04·08·11(C-03: 불 아닌 종); F-004 AC-04·05·11; F-005 AC-01~14·16·17, AC-15(b); F-006 AC-01~12(C-03); F-008 AC-07. 상태 11종 `IStatusBehaviour` 등록, 기술 효과 4종 등록 + 콘텐츠의 이 ID들 `ValidateBehaviours` 통과 |
| P06 | developer | AI: 야생·동료·파티 명령·행동 선택·보스 두뇌 | P05, P07 | `G/Core/Ai/`, `GT/Ai/` | core-tests, review, qa | IC-11 표면. AD-08(C-04)·AD-09(C-05) 그대로. 설치 표시 `ai`. **M1**: F-001 AC-05(패배·사인 "흙강아지 · 기본 공격"·이후 RunEnded 부분만, `_Part` — 저장·기록은 P10); F-002 AC-01; F-004 AC-09; F-010 AC-01~04·06·08·13·18; F-023 AC-03·10. **M2**: F-009 AC-01~11·13·14, AC-12 첫 문장(드러난 함정을 돌아감, `_Part` — 숨은 함정 발동은 P09); F-010 AC-05·12·15·16·17. **M4(두뇌만)**: F-010 AC-11; F-018 AC-11·13. C-04 결정 시험 2개(1칸 복도를 막은 자는 야생: 살핌 3번 뒤 돌아다님, 돌아다님 목표 다시 고름) |
| P07 | developer | 던전 생성·런 준비·출현 덱·재출현 | P04 | `G/Core/Gen/`, `GT/Gen/` | core-tests, review, qa, unity-compile, unity-editmode | IC-12 표면(`GenPreview`는 생성 야생 포함). 방 페인터 9종 등록, 다시 생성(AD-03) 진단(시도 수). 설치 표시 `gen`. **M1**: F-001 AC-01(층 1·시각 0·주인공 Lv1·HP 20/20·ATK 7·DEF 4·AGI 6·경험치 0·기술·동료 0·입구·종료 아님 — 빛·가방·저장 제외), AC-02, AC-04; F-002 AC-05; F-010 AC-10; F-011 AC-01, AC-02(`_Part`: 두 번 생성 같음 + 1·2층을 서로 다른 이동·기다리기·걸린 시각으로 지나도 3층 같음 — 처치·드롭·아이템 사용 차이는 P09), AC-03~09(AC-09는 C-02의 세 식). **M3**: F-012 AC-01~07(AC-04·05는 `ScenarioBuilder.Spawning`); F-014 AC-01·02; F-015 AC-01~06. 생성 Sim 시간(§11)과 Sim 명령 결과 보고(AD-22) |
| P08 | developer | 성장·영입·가방 명령·식별 | P06 | `G/Core/Rules/Growth/`, `G/Core/Rules/Recruit/`, `G/Core/Rules/Inventory/`, `GT/Rules/Growth/`, `GT/Rules/Recruit/`, `GT/Rules/Inventory/` | core-tests, review, qa | IC-10d·IC-10e·IC-10f 표면(`GrowthRules`·`RecruitRules`). 배우기 큐(AD-16), `GrowthSlot`을 `RuleSet.Growth`에 설치(AD-31 — F-007 시험의 `s.Testing.GiveExp`가 실제 R-012로 동작), `KillRewards` 경험치(Order 100), 리본 `IItemEffect`. 설치 표시 `growth`·`recruit`·`inventory`. **M2**: F-007 AC-01~07·09~14(AC-14는 C-07 구성); F-008 AC-01~06·08~11. **M3**: F-013 AC-01·02·11·21·22·25 |
| P09 | developer | 아이템 효과·던지기·매듭·빛·회복·샘터·함정·드롭·등잔 | P07, P08 | `G/Core/Rules/Items/`, `G/Core/Rules/Survival/`, `G/Core/Rules/Traps/`, `GT/Rules/Items/`, `GT/Rules/Survival/`, `GT/Rules/Traps/` | core-tests, review, qa | IC-10g 표면. 빛(`HpCause.Light`, detailId null)·가시 함정(`HpCause.Trap`, detailId = 함정 Id) 피해는 `w.Rules.Combat.ApplyDamage`로만 — 런 종료·사인은 Combat·Session(AD-35). `LampReviver`는 `revival_lamp.params.hpPct`를 읽음(AD-29). 설치 표시 `items`·`survival`·`traps`. AD-26 시험: 숨은 순간이동 함정을 밟음 → 원래 칸의 샘터·수동 발견 없음, 도착 칸 주변으로 수동 발견 d100이 (y, x) 순으로 한 번씩만(`Roll` 소비 수로 확인). **M3**: F-001 AC-01(빛 500·가방 {리본 1, 작은 빛열매 1} 부분), AC-06, AC-09; F-004 AC-10; F-005 AC-15(a); F-006 AC-13; F-007 AC-08; F-009 AC-12 둘째 문장(숨은 함정은 동료가 밟으면 발동, `_Part`); F-010 AC-07·09·14; F-011 AC-02(전체: 처치·드롭·아이템 사용이 다른 플레이 — `GenPreview`·`FromNewRun` 비교, Sim 아님); F-013 AC-03~10·12~20·23·24; F-014 AC-03~08; F-015 AC-07·09; F-016 AC-01~10; F-017 AC-01~08; F-023 AC-04·05·08. 아이템·함정 행동 ID 전부 등록 |
| P10 | developer | 보스·저장·기록 | P09 | `G/Core/Rules/Boss/`, `G/Core/Save/`, `GT/Rules/Boss/`, `GT/Save/` | core-tests, review, qa, unity-editmode | IC-10h·IC-14 표면, DS-20·DS-21 형식. 설치 표시 `boss`. 승리 = `w.EndInVictory()`(AD-35 — `RunEndedEvent`는 Session이 냄). 호스트 설치 `SaveInstall`: `h.MarkInstalled("persistence")` + `RunPersistence`(AD-33 — 시험: `new GameHost(db, new MemorySaveStore()).InstalledModules`에 `persistence`, `Persistence is RunPersistence`, 기록이 든 `profile.json`을 미리 넣은 `MemorySaveStore`로 만든 호스트·`Attach` 호스트의 `Profile`에 그 기록이 있음 — W2-06 순서). `SaveCodec.Decode`는 Session의 `LoadResult`를 돌려줌(AD-30). **M4**: F-001 AC-01(중단 저장 있음), AC-05(중단 저장 없음·기록 총 런 +1·승리 불변), AC-07, AC-10; F-015 AC-08; F-018 AC-01~10·12·15; F-019 AC-01~05·08~10. `WorldDecoder` + 지문 왕복(모든 필드를 바꾼 월드 → Encode → Decode → Encode 같음) |
| P11 | developer | 정보 조회·자동 조준·상황 가이드·기준 봇·밸런스 시뮬 | P10 | `G/Core/Query/`, `G/Core/Guides/`, `G/Core/Bot/`, `GT/Query/`, `GT/Guides/`, `GT/Bot/` | core-tests, review, qa | IC-15·IC-16 표면. **M4**: F-001 AC-03; F-020 AC-01~04; F-021 AC-01~05; F-022 AC-01~05(AC-02의 직전 대상은 AD-27 규칙으로 P05가 기록); F-025 AC-01·02, AC-03은 측정 보고(`BalanceReport` 마크다운과 Sim 명령 결과를 완료 보고에, AD-22). 완전성 시험: 모든 `CommandKind`에 처리기, 콘텐츠의 모든 행동 ID 등록(`NotSupported` 거부가 나오지 않음), `InstalledModules` = 설치 이름 13개(`session` + IC-08의 12개) 전부(AD-23), 호스트 `InstalledModules` = `persistence`·`guides`(AD-33). 호스트 설치 `GuidesInstall`: `h.MarkInstalled("guides")` + `GuideTracker`(시험: 이름과 `Observers`에 `GuideTracker`). 성능 예산(§11) 측정 보고 |
| P12 | developer | Runtime 기반: 앱 루프·시험 접점·IMGUI 바탕·보드·이벤트 재생·입력·저장 파일·ShotTour·Media | P04 | `G/Scripts/Bootstrap.cs`, `G/Scripts/Systems/`, `G/Scripts/Gameplay/`, `G/Core/Media/`, `GT/Media/`, `GP/BootstrapTests.cs`, `GP/Board/`, `GP/Systems/` | core-tests, review, unity-compile, unity-editmode, unity-playmode, unity-build | IC-17·IC-18 표면. `GameApp.Boot`/`AppOptions`/`AttachHost`/`AppWiring.Install`(명시 호출, `InstalledModules`), 에디터 기본 저장 폴더(AD-24), `FileSaveStore` 쓰기 순서·복구(§8, AD-34, 임시 폴더 시험: 새로 쓰기·덮어쓰기·남은 `.tmp` 지움·대상 없이 `.bak`만 있으면 복원·둘 다 있으면 `.bak` 지움·읽기 전용 파일에 쓰기 → 예외 없이 경고). `GameApp.Current` 교체·`Shutdown`(W2-03: Boot 두 번 뒤 다음 프레임에도 `Current`가 새 앱), `Boot`·`AttachHost`·`Click` 끝 `Refresh`(W2-04), `GameKey`·`InputFrame` 팩토리(IC-18), `IUiSkin`·`UiRoot.Skin`(null → 내장 스타일, AD-32), OnGUI 버튼 누름은 다음 `ProcessFrame`에서 `Click(name)`. Resources에서 콘텐츠 로드(오류 화면 = `UiRoot` 항목), `GameHost`로 새 런(스타터 고정 임시 진입 + 경고 한 줄 — P14가 설치되면 타이틀), `UiRoot`(유일한 `OnGUI`, 항목 모델 `Find`/`Click`)·`KoreanFont`, 보드 그리기(시야·기억 음영, 대체 그림), 키·마우스 → 명령(F-024 표의 게임 화면 키), Travel 클릭·중단. `ShotTour`(`-origami-shots`, 장면 `board`) — `unity.yml` `screenshots` 작업 통과(종료 0, PNG ≥ 1). **M1**: F-023 AC-09; F-024 AC-04·06. Media: 픽셀아트 형식(DS-30) 해석·검증 오류, 합성 결정성(같은 레시피 = 같은 배열)·범위 [−1, 1] |
| P13 | content-designer | 픽셀아트·소리 데이터 (CONTENT §14) | P12 | `G/Art/Resources.meta`, `G/Art/Resources/Art/`, `G/Audio/Resources.meta`, `G/Audio/Resources/Audio/`, `GT/MediaData/` | core-tests, review | DS-30~DS-32 형식. 종 16(2프레임, 보스 32×32), 지형(지역 2 × 바닥 변형 ≥ 2 등 DS-31 목록), 아이템 아이콘 20 + 미확인 템플릿 2·무늬 8, 속성 아이콘 6, 상태 아이콘 11, 커서·표시. 효과음 11종·배경음 3곡(DS-32). `MediaValidator` 오류 0, 모든 콘텐츠 ID에 그림 있음(시험). IP 원칙·§2.2 생김새. (Unity 쪽 로드는 P12 `board` 캡처와 P15 PlayMode가 확인) |
| P14 | developer | IMGUI 화면: 스킨·배치·타이틀·스타터 선택·결과·HUD·로그 | P12, P05 | `G/Scripts/UI/Kit/`, `G/Scripts/UI/Screens/`, `G/Scripts/UI/Hud/`, `GP/Screens/` | review, unity-compile, unity-editmode, unity-playmode, unity-build | IC-18 UI 항목 이름 계약. `ScreensInstall`이 `MarkInstalled("screens")`, `s.Ui.Skin = new UiSkin()`(`UI/Kit/`, `IUiSkin` 구현 — 스타일·텍스처는 `Get`에서 처음 만들고 `Release`에서 파괴, AD-32), `services.Screens`를 넣고, 장면 `title`·`starter`·`game`·`result` 등록. 타이틀(새 런·이어하기(`SaveStatus`에 따라)·기록·설정 자리), 스타터 선택, 결과 화면 7항목, HUD(F-024 목록), 로그 4줄/전체 100줄, 거부 사유 문구. F-001 AC-11(`ScenarioBuilder`로 그을음 3 + HP 1인 불 속성 아닌 주인공(퐁당이) → `Wait` → 그을음 틱으로 패배 → `AttachHost` → 결과 7항목 → `Click("btn-retry")` → `screen-starter`); F-024 AC-02(`UiLayout.Hud` 다섯 크기, AD-25 — 1920×1080 실화면은 플레이테스트)·AC-03. 리뷰어가 CI `screenshots`의 `player/title.png`·`player/game.png`에서 한글이 □ 없이 보이는지 확인 |
| P15 | developer | 창·모달·커서·정보 패널·메뉴·설정·가이드 알림·보스 막대 | P11, P13, P14 | `G/Scripts/UI/Windows/`, `G/Scripts/UI/Cursor/`, `G/Scripts/UI/Info/`, `G/Scripts/UI/Menus/`, `GP/Windows/` | review, unity-compile, unity-editmode, unity-playmode, unity-build | `WindowsInstall`이 창 등록 + `MarkInstalled("windows")` + 장면 `bag`·`info` 등록, 시험: `InstalledModules`에 `screens`·`windows` 둘 다(AD-23). `WindowId.Log`는 등록하지 않는다(P14 `LogWindow` 소유 — 중복 등록은 Boot 실패, AD-45). "저장하고 타이틀로"는 `Services.Screens.ShowTitle()`만 부른다(저장은 그 안에서). 보스 막대는 `UiItems.AddMeter`로 `UiLayout.Hud`의 `hud-boss` 사각형에(AD-45 게이지 관례). F-026 AC-01~08; F-009 AC-15; F-018 AC-14; F-019 AC-06(순서는 AD-45 ①·FEATURE_SPECS F-019 AC-06 그대로: `btn-new-run` → `screen-starter` → `btn-starter-i` → 스타터 화면의 `modal-new-run` → `btn-new-run-ok`/`-cancel`, 실제 `WriteRun` + `Boot`)·07(`MemorySaveStore`에 다른 버전·깨진 run.json을 넣고 `Boot`); F-020 AC-05; F-021 AC-06; F-022 AC-06; F-024 AC-01·07 |

### 14.3 작업별 메모

- **P02**는 데이터만 쓴다. 표 값이 기획과 다르게 보이면 고치지 말고 보고(기획 수정은 game-designer).
- **P04**가 가장 크다. 너무 크면 Orchestrator가 **같은 범위·직렬**로 P04a(Session·Movement — 턴 엔진·명령·자동 행동·로그·호스트 골격)와 P04b(Testing — `ScenarioBuilder`·훅)로 나눌 수 있다. 단 P04a의 시험은 P04b 없이 쓰기 어렵다 — 권장: 나누지 않음.
- **미리 정한 직렬 분할안(W-10)** — 너무 크면 Orchestrator가 이대로 나눈다(폴더가 이미 나뉘어 있어 범위가 겹치지 않음). AC는 §14.1 배정 규칙으로 옮긴다.
  - **P05a** 전투·상태(`Rules/Combat/`, `Rules/Status/` + 시험 폴더) → **P05b** 기술 효과(`Rules/Moves/` + 시험 폴더, 의존 P05a). 기술 효과(`status`·`selfStatus`·`healPct`·`drain`)가 필요한 AC(F-005 대부분, F-006의 기술로 거는 상태, F-003 AC-08·11 등)는 P05b, 나머지는 P05a.
  - **P09a** 아이템(`Rules/Items/` + 시험 폴더) → **P09b** 생존·함정(`Rules/Survival/`, `Rules/Traps/` + 시험 폴더, 의존 P09a). 빛·자연 회복·샘터·함정·수동 발견·`Search`가 필요한 AC(F-016, F-017, F-001 AC-01 빛 부분, F-009 AC-12 숨은 함정, F-010 AC-09·14, F-023 AC-04·05·08, AD-26 시험, 빛·함정이 섞인 F-011 AC-02 전체)는 P09b, 나머지는 P09a.
- **AD-35 적용**(리뷰 022 W2 후속 — **완료: SPIRITDEPTHS-025, 리뷰 025 APPROVED_WITH_WARNINGS**. 리뷰 025 W-1의 `Core/State/ITimePhase.cs` 주석도 SPIRITDEPTHS-027이 고쳐 남은 것 없음. 아래는 기록용 원래 지시)(의존 P04 COMPLETED·병합, **P05 시작 전**): developer 작업 하나로 묶는다 — 바꾸는 시그니처가 서로 맞물려 한쪽만 바꾸면 컴파일되지 않는다. 범위: `G/Core/Events/CreatureEvents.cs`(P01 소유 파일), `G/Core/State/`(P03), `G/Core/Session/GameSession.cs`·`G/Core/Session/Texts.cs`(P04), `GT/Util/EventsSurfaceTests.cs`, `GT/State/`, `GT/Session/`. 내용: (1) `CreatureFaintedEvent.Cause` `string` → `HpCause`(+ 표면 시험 46행, `AutomationTests`·`LogWriterTests`의 생성 인자). (2) `ICombatRules.ApplyDamage`에 `string detailId`(source 뒤), `NullCombatRules`, `RuleSetTests` 호출. (3) 새 `State/DeathRecord.cs`·`State/PendingFaint.cs`(internal), `RunInfo.EndPending`·`PendingDeath`·`SetEnded`·`ClearEndPending`, `World.EndInDefeat`·`EndInVictory`·`PendingFaints`·`AddPendingFaint`·`TakePendingFaints`(IC-07). (4) `Texts.DeathCause(World, HpCause, string sourceSpeciesId, string detailId)`(IC-09c 표). (5) `GameSession.Finish`의 런 종료 알림(IC-09c "런 종료 알림"). 시험: State — `EndInDefeat`가 Result·FinalAllies(영입 순)·EndPending·PendingDeath를 쓰고 true, 두 번째·승리 뒤 호출은 false·변화 없음, `EndInVictory` 같음, `ClearEndPending` 뒤 `WorldJson.Encode`가 구조화 기록과 무관(같은 run.cause 문자열 → 같은 지문); 미룬 쓰러짐 목록 — `AddPendingFaint` 두 개(+ 같은 TargetId 하나 더 → 무시) → `PendingFaints`가 넣은 순서·첫 항목 값 유지, `TakePendingFaints`가 그 순서로 돌려주고 목록이 빔, 항목이 있는 상태에서 `EndInDefeat` → 목록 빔, 항목이 있어도 `WorldJson.Encode` 불변. Session — 가짜 `ITimePhase`/`ICommandHandler`가 `EndInDefeat(Attack, "clodpup", "bump")` → 결과에 `RunEnded`가 정확히 하나, 마지막 규칙 이벤트(LogLine 앞), `Cause`·`Run.DeathCause` = "흙강아지 · 기본 공격", 로그 "쓰러지고 말았다… (흙강아지 · 기본 공격)", 상태 `RunEnded`, `EndPending == false`; Light → "빛이 꺼짐", Trap(`trap_spike`) → "가시 함정", Burn → "그을음", 출처·세부 없음·모르는 Id → "알 수 없음" 부분; `EndInVictory` → `RunEnded(Victory, null)`, `DeathCause` null; 같은 단계에서 승리 뒤 패배 호출 → 승리 하나만; 이후 `Move` 거부(RunEnded)·지문 불변·`RunEnded` 다시 없음; `GameHost`가 그 결과로 저장 삭제·`RecordRunEnd`(기존 `GameHostTests`·`TurnEngineTests`의 가짜는 `Result`를 직접 쓰고 `RunEndedEvent`를 내는 대신 `EndInDefeat`를 부르도록 고침). `Texts.DeathCause` 시험(`LogWriterTests.R027_DeathCauseTexts`)은 종 Id 인자로.
- **성능 작업(완료)**: SPIRITDEPTHS-024 `World.PathBuffer`(AD-38), SPIRITDEPTHS-027 칸별 생물 색인·세대 표식 `DistanceField`·야생 이동 정책 비용 절감(AD-43), SPIRITDEPTHS-031 색인 사용 보장 시험·세대 넘침 시험·인스턴스 오프셋 배열·`OnCreatureMoved` 같은 객체 확인. 동작·지문 불변(리뷰 027 비트 동일성). SPIRITDEPTHS-033(AD-44 ①② — 리뷰 033 APPROVED_WITH_WARNINGS): 야생 걸음 막힌 칸 스냅숏(`AiActions.ApproachWild`)·돌아다님 후보 지형 스냅숏(`DistanceField.WalkCandidateCount`/`At`), 행동 바이트 동일(`AiStepEquivalenceTests`). Debug `Move`/`Wait` 예산(모두 깨어 있는 구성)은 033 뒤 충족, 여유 5~10%(§11). 남은 것: 리뷰 033 W-2(지나갈 수 없는 칸에 선 배회 야생의 대체 경로 시험 없음)·W-3(`AiStepEquivalenceTests`의 [Sim]을 `…SimTests.cs`로 분리) — Orchestrator 후속.
- **P05·P07·P12 병렬**: 셋 다 `RuleSetFactory`의 서로 다른 partial을 자기 폴더의 설치 파일로 구현한다(P12는 Core 설치 없음). 병합 충돌이 없어야 한다.
- **P06**은 의존(P05, P07)이 둘 다 COMPLETED가 된 뒤 시작한다(F-009 AC-11이 실제 생성 층을, F-001 AC-05·F-004 AC-09가 전투를 쓴다).
- **P10**의 `IRunPersistence` 구현(`RunPersistence` — 세이브·프로필 코덱·`RecordKeeper`)은 `Save/` 안의 설치 파일(`HostWiring.InstallPersistence` partial, 첫 줄 `h.MarkInstalled("persistence")`)로 끼운다. **P11**의 가이드는 `Guides/` 안의 설치 파일로 `IStepObserver`(`GuideTracker`)를 끼운다(첫 줄 `h.MarkInstalled("guides")`, AD-33).
- **P12**는 `GameApp.Boot`에서 `AppWiring.Install(services)`를 명시적으로 부른 뒤 `services.Screens == null`이면 임시 진입(새 런 바로 시작)과 경고 한 줄(`[GameApp] screens not installed — temporary entry`)을 낸다. P14가 `Scripts/UI/Screens/ScreensInstall.cs`에서 `AppWiring.InstallScreens`를 구현해 `services.Screens`를 넣으면 P12 파일 수정 없이 타이틀이 뜬다. P15는 `Scripts/UI/Windows/WindowsInstall.cs`의 `AppWiring.InstallWindows`로 창을 등록한다. 빠진 설치는 `InstalledModules` 시험(P14·P15)이 잡는다(AD-23).
- **Unity·QA 항목**: `qa`는 상태·규칙 엣지가 많은 P04~P11. Unity 항목은 Runtime 작업(P12, P14, P15)과 Core 마일스톤 마감 작업(M1: P04·P05·P07, M4 저장: P10)에만 — Core 시험은 Unity EditMode(NUnit 3.5 계열)에서도 컴파일·실행되므로 마일스톤마다 확인한다(CODING_CONVENTION §2 시험 API 허용 목록). 콘텐츠 작업(P02·P13)은 Unity 항목 없음 — Unity 쪽 로드는 Runtime 작업의 PlayMode·캡처가 확인한다.

### 14.4 계획 밖·후속 작업 기록 (계약 동기화 때 architect가 덧붙임)

§14.2 표(P01~P15) 밖에서 열린 작업과, 계획 작업의 승인 뒤 계약에 옮긴 내용을 적는다. 상태 열은 그 줄을 쓴(또는 마지막으로 고친) 계약 동기화 때의 것이다 — 최신 상태는 `task.py list`.

| ID | 담당 | 내용 | 계약 영향 | 상태(기록 때) |
|---|---|---|---|---|
| SPIRITDEPTHS-012 (P10) | developer → architect(재시도 한도 뒤 재배정, DECISIONS 2026-12-06) | 보스(페이즈·스크립트·소환·처치 순서)·세이브(코덱·디코더 불변식·프로필)·기록(`RecordKeeper`)·`GameHost` 불러오기 경로 보강 | IC-10h 전체(AD-53), IC-14a 불러오기 경로·`SaveStatus` 의미, IC-14b 시그니처·불변식 검사·`ProfileCodec`/`RecordKeeper` 규칙(AD-54), DS-20 `floor` null 조건·거부 값, DS-21. 남은 것: 리뷰 012 W-1 → AD-55(P15), W-2 스타터 순서 대조 시험(선택), W-5 동료 쓰러짐 변형 R-6 시험(선택) | COMPLETED·병합(042 기준 — QA 012 수정 BUG-1~3·리뷰 4회차 R-7·R-8 반영, Unity CI 47667182297). 남은 편집된 저장 항목(W-6~W-10)은 SPIRITDEPTHS-040 |
| SPIRITDEPTHS-037 | developer | 기획 034·035 구현: 같은 종류 매듭 착용 거부, Travel 샘터 회피(`ForTravel(World, Pos)`), `ScenarioBuilder.Spring`, 새 AC 시험(F-008·F-011·F-013·F-016·F-017·F-023), 정리 5건 | IC-09b `ForTravel` 대체, IC-10g `ValidateEquip` 순서, IC-13 `Spring` 있음(AD-52 ②, AD-56) | COMPLETED(리뷰 037 APPROVED_WITH_WARNINGS) |
| SPIRITDEPTHS-038 | developer | 리뷰 037 W-1~W-6 시험 후속: 매듭 검사 순서 고정, 영입 실패 LastSeen, F-017 AC-12 생성 기준 비교, 비밀 방 탈출 검사기 조건 ①②③ 사례, `Assert.IsInstanceOf` 제거, 가벼운 검사기 시험을 감싸지 않은 파일로 | 없음(시험 어셈블리 internal `SecretRoomEscapeCheck`만 — 리뷰 038 "계약 갱신 필요: 없음"). AD-22 Sim/가벼운 시험 분리 관례를 따름 | COMPLETED(리뷰 038 APPROVED, Unity CI 47651348966) |
| SPIRITDEPTHS-040 | developer | 편집된 저장 강화(리뷰 012 W-6~W-10, R-8c): 이어하기 거부 규칙(끝난 런·주인공 차례 64턴·강제 대기 64회·`Start` 예외·`Start` 중 종료), `NewRun`·`ContinueRun` 공유 검사 `TryResume`, 대기 아이템 후보 규칙 + `ApplyChoice` 시험, `perm`·`override` ≤ 2^20, `investigateWaits` ≤ 자기 `next`, `respawnsDone` ≤ 검사 시각 수, 스타터 순서 대조 시험 | IC-14a `NewRun`·`ContinueRun`·internal `ResumeProblem`·`MaxResume*`(AD-57), IC-14b 복원 절차 예외·대기 아이템 규칙·값 범위, DS-20 값 범위 4줄·거부 목록·"알려진 한계" 표, CONV §1.4. 공개 시그니처 변경 없음. 남은 것: 리뷰 040 W-B(`Assume` → `Assert`)와 계수기·perm·hp 포화는 SPIRITDEPTHS-041 | COMPLETED(리뷰 040 2회차 APPROVED_WITH_WARNINGS, Unity CI 47678134317) — 문서는 042 |
| SPIRITDEPTHS-013 (P11) | developer | 정보 조회(F-020)·자동 조준·던지기 미리보기(F-022)·상황 가이드(F-021)·기준 봇·밸런스 집계(F-025) | IC-15·IC-16 전체를 코드로(042), §2.1 Query·Guides·Bot 의존 열(Query → Session `Texts.ItemName`, Guides·Bot → Query internal 도우미), AD-58(QA 013 O-1 수용), §11 Sim 예산(AD-59). 결정(DECISIONS 2026-12-06): 던지기 미리보기·`ForMove`는 파티가 아는 생물·문만, `ForMove` 지형은 실제 지형(W-7 수용), 기억 칸 = 지금 지형(W-3), 봇 매듭 순서·대체 규칙 9. 남은 것: §13.2 문구(매듭·규칙 9·5번 규칙 기다림 vs 500턴)는 game-designer SPIRITDEPTHS-043, 밸런스 수치(승률 4.4%·1층 사망 84%)도 043 | COMPLETED(리뷰 013 3회차 APPROVED_WITH_WARNINGS, QA 013 재시험 PASS) |
| SPIRITDEPTHS-041 | developer | 엔진 포화(편집된 저장 전용, 낮은 우선순위): `World.AddCreature`가 `MaxNextCreatureId`에서 멈춤, `Deck` 계수기 포화, `charm_temper`·`dew_sturdy`의 perm이 `MaxStatBoost`에서 포화, hp 엔진 한계 2^30(레벨업·진화·튼튼 이슬·영입 — `SetLevel`은 1..새 최대 HP로 자름, IC-10d) + 디코더 hp ≤ 2^30, 리뷰 040 W-B | DS-20 "값 범위" 표 `nextCreatureId`·`creatures[].id`·DECK `draws`·`refills`·`perm`·`hp` 줄과 "알려진 한계" 표의 처리 열(완료), IC-01 `Deck` 포화, IC-07 `AddCreature` null·엔진 한계 상수, IC-10d·10e·10g 포화·long hp%, IC-12 `CreateWild` null, IC-13 `Spawn` 예외, IC-14b `hp` 상한·id 검사·동결 덱 쌍(AD-66 — 계약 동기화 9). 공개 시그니처 변경 없음(`Deck.MaxDrawCount`·`CountersMatch`는 internal). 남은 것: 리뷰 041 W-7(`ContentValidator` recruitMin ≤ recruitMax)·`Ai/AiActions.cs` `HpPct` int 넘침 → SPIRITDEPTHS-047 | COMPLETED(057 기준 — 리뷰 052 W-2: 남은 두 항목은 SPIRITDEPTHS-047이 닫음) |
| SPIRITDEPTHS-042 | architect | 계약 동기화 8: 040·013 표면, QA 013 O-1·O-2, 041 예정 항목, §11 Sim 예산 | 이 문서들(AD-57~AD-59) | COMPLETED(046 기준) |
| SPIRITDEPTHS-017 (P15) | developer → qa-engineer(4회차 CS0104 수정, 재시도 한도 뒤 재배정 — DECISIONS 2026-12-06) | 창·모달·조준/던지기 커서·정보 패널·툴팁·메뉴·설정·가이드 알림·보스 막대, AD-55(`ScreenFlow.cs` 범위 추가) | IC-18 P15 절 전체(`WindowContext`·`WindowBase`·창 10개·층 3개·도우미, UI 이름·층 순서 210/320/350/450, 상시 청취 커서, `Clock`·`HoverSource`, 옆 열 자리 — AD-60·AD-61), IC-15 조준 미리보기 = Core 기하, CODING_CONVENTION §3·§4 `CursorMode` 별칭 규칙(빌드 보고 017 BUG-1). 후속 설계 결정 (a)~(f)(AD-62~AD-65·AD-67) → SPIRITDEPTHS-047. 리뷰 017 W-6·W-7 → 047, W-8(`BoardInputTests` Ignore) 수용, W2-2(옆 열 높이) CI 캡처로 확인, W4-1 Orchestrator 기록, W4-3 시험 도구(가짜 UnityEngine에 CursorMode 등) 몫 | COMPLETED(Unity CI 47706830893) |
| SPIRITDEPTHS-043 | game-designer | 밸런스 1차 기획: 기준 봇 측정으로 §13.3 조정값(lightDim 150·regenPct 6·wakePct 10·둥지 야생 1·1층 야생 2 Lv 1·6~9층 sleepPct 30·시작 가방 튼튼 이슬 2·단련 부적 3 등), 봇 "희미할 때 쉬지 않음" | DS-8 예시·덱 합 규칙 설명·sleepPct, DS-10 `room_nest` 예시, DS-14 예시, DS-16 덱 행, DS-20 `perm` 근거(시작 가방), IC-05 `LightBand.Dim` 범위 문구(계약 동기화 9, 리뷰 043 W-6). `ContentValidator.NestAndVaultWilds` = 4는 유지(근거 DS-8). 데이터 = 044, 봇 규칙·lightDim 문구 파급(코드) = 045 — IC-16 봇 규칙 문구는 045가 끝난 뒤 다음 계약 동기화 | COMPLETED |
| SPIRITDEPTHS-046 | architect | 계약 동기화 9: 017·041·043 파급, 설계 결정 (a)~(f), 리뷰 046 수정(R-1~R-4·W-1~W-6) | 이 문서들(AD-60~AD-67) | COMPLETED(050 기준) |
| SPIRITDEPTHS-044 | content-designer | 밸런스 1차 데이터 반영(043 변경 목록 — balance·floors·item_decks·items·rooms·species) | 없음(DS 예시는 계약 동기화 9에서 이미 맞춤). 045 브랜치에 함께 있고 따로 리뷰됨(APPROVED_WITH_WARNINGS, 리뷰 045 1회차 기록) | COMPLETED·병합(052 기준, 045와 함께) |
| SPIRITDEPTHS-045 | developer | 밸런스 1차 봇·파급: "희미할 때 쉬지 않음"(F-025 AC-05), `lightDim` 하드코딩 제거(`BotRunResult.LightDim`·보고서 이름·`HudTexts.DefaultLightDim` 150), 시험 재고정·재측정, 수정 회차에 049 봉인 탐색 구현(F-025 AC-07 Core 시험, Qa013 오라클·AC-08 단정)·AC-06 `AllPass` 단정 | IC-16 `BotRunResult.LightDim`(새 공개 — 추가만), `BalanceReport.Aggregate` lightDim 혼합 예외, `dim_no_fruit_rate` 이름, 규칙 문단·결정성 문단(계약 동기화 10). AD-68(Sim 표본 정규화 = 045 QA). 남은 것: 리뷰 045 2회차 W-1·W-2(QA 필수 — 분수 도착 시각 τ, 9번 계단 목표 판별 시험)·W-3·W-4(QA), 1회차 W-1(AC[0] 문구)·W-3(AiStepEquivalence 재기준 재현 안 함)은 Orchestrator 기록, 얇은 여유(서리토 승률 44.3/46.7, 열매 없이 희미 28.0/≥25) | COMPLETED·병합(052 기준 — QA 045 PASS: W-1~W-4 시험 추가, §13.1 900런·2,700런 모두 목표 안, AD-68 표본 줄이기는 거부 → AD-69·SPIRITDEPTHS-051) |
| SPIRITDEPTHS-049 | game-designer | CONTENT §13.2 9번 봉인 탐색(A·B·탐욕 덮기·P = D + 3·τ = 층 도착 뒤 시각), 거부될 `Move` → `Search` → 기다리기, 보스 층 처리, 수치 한계(일반 층만), F-025 AC-07·AC-08, §13.4 049 설계 측정 | IC-16 규칙 9·봉인 탐색·"봇 결정성·상태"(계약 동기화 10). 리뷰 049 W-1~W-3(문구 — k ≤ 1의 ⌈P/2⌉, 꽁꽁 동료 자리 바꾸기 예외, §13.4 비비율 지표 문장)은 다음 기획 정리(game-designer) 몫 — 계약은 §13.2 문구를 옮기지 않고 가리킨다 | COMPLETED |
| SPIRITDEPTHS-050 | architect | 계약 동기화 10: 045 봇 표면·희미 규칙·049 봉인 탐색·AD-68 기록·lightDim 150 확인 | 이 문서들(IC-16, DS-14 메모, §11·AD-68·§14.4). 남은 리뷰 050 W2-1·W2-2 → 052 | COMPLETED(052 기준) |
| SPIRITDEPTHS-047 | developer | P14·P15 후속(설계 결정 (a)~(f)): HUD 기술 버튼 조준(AD-64), 타이틀·스타터 모달 게이팅(AD-65), 가방 아이콘 = 보드 그림(`UiItem.Sprite`·`UiRoot.IconOf`, AD-62), `SoundBoard` 음량 읽기(AD-67), Core `Targeting.KnownLine`(AD-63 — `CursorWindow.KnownLine` 삭제), 리뷰 046 W2-1 커서 닫기 규칙(`WindowBase.Opened` protected set), AI hp% 자르기(AD-66), `recruitMin <= recruitMax` 검증(리뷰 041 W-7) | IC-15 `KnownLine`, IC-18 `UiItem`·`UiRoot`·`SoundBoard`·`WindowBase`·`CursorWindow`·`WindowContext.CloseAll` 문구, DS-14·DS-16 검증 규칙, DS-20 `hp` 줄(계약 동기화 11). 남은 것: 리뷰 047 W-3(F-019 AC-11 시험을 Core로 → SPIRITDEPTHS-053) | COMPLETED(Unity CI 48948676113) |
| SPIRITDEPTHS-052 | architect | 계약 동기화 11: 047 표면·W2-1 커서 규칙, 리뷰 050 W2-1·W2-2, §11 측정 열(QA 045)·AD-69 기록, 054의 AC-08 꽁꽁 동료 제외(IC-16 요약) | 이 문서들 | COMPLETED(057 기준 — 남은 W-1·W-2는 057이 반영) |
| SPIRITDEPTHS-051 | qa-engineer | Sim 시간 줄이기(AD-69): 공유 실행 세트·누출 표본 1회 인코딩, 검사·표본 유지 | §11 측정(051 뒤), CODING_CONVENTION §2 도우미 예외 | COMPLETED(057 기준) |
| SPIRITDEPTHS-053 | developer | F-019 AC-11 시험을 Core로 옮김, `ReferenceBot` 클래스 주석 | 없음 | COMPLETED(057 기준) |
| SPIRITDEPTHS-054 | game-designer | 기획 정리 2(049 문구·F-019 AC-12 예시·R-004 문구·045 AC 기록, F-025 AC-08 꽁꽁 동료 예외) | IC-16 요약(052에서 반영). 남은 W-1 → 071 | COMPLETED(057 기준) |
| SPIRITDEPTHS-055 | game-designer | 느낌 개편 A — 입력·턴 리듬 규칙(밟아서 줍기·계단·다가가 공격·이어 가기·쉬기·버퍼·키 표) | IC-19, IC-21d·e, DS-21 | COMPLETED(057 기준) |
| SPIRITDEPTHS-056 | game-designer | 연출 명세 PRESENTATION_SPECS(P-01~P-67) | §15, IC-20·IC-21, DS-33·DS-34 | COMPLETED(057 기준 — 남은 N-1~N-13 → 071) |
| SPIRITDEPTHS-057 | architect | 계약 동기화 12: 연출 층 구조, 055 Core 변경, 058~070 작업 나눔. 1회차 수정: 리뷰 057 R-1~R-23·W-1~W-10, 071 최종(P-50 U 식·틀, P-22 배너·선택 창, 런 종료 문, P-26 예약 취소·교차, P-60 배치·로그 줄바꿈·HUD 숨김·클릭 넘김) | 이 문서들(AD-70~AD-85). 2회차 N-6·N-7·N-9 → 075 | COMPLETED(075 기준) |
| SPIRITDEPTHS-058 | developer | WP1 기반: 라우터·버퍼·누르고 걷기·클립·페이더·`UiZoom`·`KeyMap`, Core 표면 다섯 파일(AD-81) | IC-19a·d, IC-21a~e·g·h·k. 계약 동기화 13: 뗌 무시 규칙(리뷰 058 R-1), F4 = 기획대로 바로 `Focus`, 058 공개 멤버 덧붙임(IC-21b·c·d·h·n), `Settings.MinZoomOffset`·`MaxZoomOffset`·`KeySlots`(IC-19h 끝 줄 — 380560b) | COMPLETED |
| SPIRITDEPTHS-059 | developer | WP1b 입력 규칙 Core(밟아서 줍기·계단·다가가 공격·이어 가기·쉬기) + 공격 대상·이어 가기·알림 줄 | IC-19 전체·IC-19g. 계약 동기화 13: IC-19c 1(자리 바꾸기도 줍기)·2(Travel 도착 순서), IC-19h(`IsIcebound`·`RejectMaxLength`·`ToString`), `ResumeSlot` 판정(BUG-059-1 — 거부된 새 명령은 칸을 비우지 않음), F4 `Target.Id ?? LastHeroTargetId` | COMPLETED |
| SPIRITDEPTHS-060 | developer | WP2 타격감(타격 순간·번쩍임·입자·흔들림·떠오르는 글자·HP 바·기절·광역·소리 풀) | IC-20a~c, IC-21b·c·f·g. 계약 동기화 13: IC-20d 공개 멤버, 클립 나누기 규칙(자기·소환 클립은 제 사건만, 숨은 전투 클립), `PixelFont.TextWidth`(const `Width`와 CS0102), 시전 외곽선 색 = 생물 자신의 속성(기획 §14.1 33 확정), P-14 호버 대상, 계단 안내의 `RunEnded` 제외 | COMPLETED |
| SPIRITDEPTHS-061 | content-designer | 소리 데이터(효과음 78·곡 8·곡 목록 2) | DS-34. 계약 동기화 13: 꼬리 규칙·`sfx_alarm` 읽기 (a)·"계산" 음량 1.0·보스 기절 피치는 데이터가 아님(DS-34 "효과음 데이터 규칙") | COMPLETED |
| SPIRITDEPTHS-062 | developer | WP3 층 카드·도착 팬·패배·승리·보스 배너·음악 페이드·곡 미리 합성, 063 낡은 시험 4건 | IC-21b·c·f·h·i·l ⑥. 계약 동기화 13: 무대 시각 기준·P-01 예외·P-27 종료 시각·없는 곡 무음·페이드인의 이전 곡 멈춤·`TimeScale` 예외(W-10)·`ScreenId.Victory`·`KeepsStage`·062 공개 멤버(IC-21n), `AppOptions.ForTests` `MusicSynthesis = false`(CONV §4) | COMPLETED |
| SPIRITDEPTHS-063 | content-designer | 정령 클립 그림(85 스프라이트) | DS-33 `creature_clips`. 정면 그림은 보스 2종만(기획 §14.1 34) | COMPLETED |
| SPIRITDEPTHS-071 | game-designer | 기획 정리 3(PRESENTATION N-1~N-13, M-13, 055 NEW-1·NEW-2, 1회차: P-50 식·P-22·§1.5·P-26·P-60) | AD-79(P-50), AD-85(P-22·§1.5), IC-21f(P-26), IC-21h(P-60), M-13 → DS-33 아이콘 19. 남은 NEW-A~D는 074가 닫음 | COMPLETED |
| SPIRITDEPTHS-072 | developer | `AudioDataTests`를 §9.3 카탈로그·P-66 음악 계획 기준으로 교체(꼬리 구조·렌더 시험) | 없음(시험만). DS-34 꼬리 규칙이 이 시험과 같은 정의. 리뷰 072 W-1(억지 레시피가 통과)은 선택 보강 — 계약에 알려진 한계로 적음 | COMPLETED |
| SPIRITDEPTHS-073 | developer | 063 후속 시험 보강, `ShotPose.HoldsClips`(ShotTour가 멈춘 클립을 끝내던 버그), `creature_clips_all` 장면, 패배 시작의 보스 배너 지움(W-9), 보스 기절 피치 | IC-18 `ShotPose`·`ShotTour.PreparePose`, IC-21i 5, IC-21j(장면 작성 규칙), AD-85. 073 W-4(중복 시험 도우미)는 064 수락 기준 | COMPLETED |
| SPIRITDEPTHS-074 | game-designer | 기획 정리: 057~073 리뷰 후속(§14.1 30~42) + 기획 변경 2건(P-28 보스 바가 재생된 HP, F4 대상 없음 = Runtime 거부) | AD-86·AD-87, IC-21i "보스 바가 보이는 HP"·IC-21d F4 [068 예정], DS-34, IC-21j. 068 선행에 074, `BossBarLayer.cs`를 068 범위에 | COMPLETED |
| SPIRITDEPTHS-075 | architect | 계약 동기화 13: 058~063·072·073 구현 표면과 편차, 074 기획 변경, 리뷰 057 2회차 N-6·N-7·N-9 | 이 문서들(IC-18~IC-21n, DS-32·DS-34, §11·§14.4·§14.5·§15, AD-71·AD-85~AD-87, CONV §3·§4). 1회차 수정(리뷰 075 R-1~R-3·W-1~W-5): IC-09c 도착 차례, IC-21i 격파 프레임 규칙, IC-21n `SpriteBank.Squash` 등·그 밖 상수 행 | COMPLETED(086 기준) |
| SPIRITDEPTHS-064 | developer | WP4 사건 가시화(상태·감정·탄·텔레포트·성장·지형·함정·떨굼)와 효과음 연결, `ShowGrid` 속성, 선택 그림 파일 | IC-21b·c·d(수색 맥박)·f·g·o(BoardView Status·Moments·Terrain, `SfxTable`·`UiSounds`·`SpriteBank`), IC-20b(세트 상수). 계약 동기화 14: `ClipPlanner.Timing` 거리 float | COMPLETED(086 기준) |
| SPIRITDEPTHS-065 | content-designer | 효과 그림(fx 세트 14) | DS-33 `fx` | COMPLETED(086 기준) |
| SPIRITDEPTHS-066 | developer | WP5 보드 개편(층·안개·솟은 벽·물·지역 조각·장식·주변 입자·빛) | IC-20a 덧붙임(`Autotile` 해시·구운 테두리), IC-21g(보스 띠·`SpriteCenter`·`ComposeRegion` 둘째·`FloorVariant`)·o(Ambience·Layers), IC-21j `floor3`·`floor7`, DS-33 벽 장식 뜻·고르는 규칙 | COMPLETED(086 기준) |
| SPIRITDEPTHS-067 | developer | WP6 픽셀 UI(정수 줌·9-slice·픽셀 글자·도구 막대·툴팁·태그·가방 칸·"클릭하면"·키 설정·커서) | IC-18 UiRoot·UiLayout, IC-21h(실제 `LogLayout`·`NineSlice`·`UiChrome` 모양, `WindowBase.HandleWindowInput`)·o | COMPLETED(086 기준) |
| SPIRITDEPTHS-068 | developer | WP6b 타이틀·두 단계 고르기·확대·끌기, AD-86 보스 바·AD-87 F4 | IC-21d(3c 화면 키·3g 확대·끌기·F4), IC-21g `CameraRig`, IC-21i(`ShownHp`·`FrameNumber`), IC-21j, IC-21o(`ScreenFlow`·`TitleScreen`·`StarterScreen`), AD-90 | COMPLETED(086 기준) |
| SPIRITDEPTHS-069 | content-designer | 지역 조각 세트·지역 그림 | DS-33 `region_*` | COMPLETED(086 기준) |
| SPIRITDEPTHS-070 | content-designer | UI 스킨·타이틀 그림 | DS-33 `ui_chrome`·`title`. 리뷰 070 R-3(바쁨 표시 0번 장)·R-4(채움 알파, 결정 (a))·R-5(집중 표시 5U)는 087이 Runtime에서 닫음 — IC-21h(계약 동기화 15) | COMPLETED(091 기준) |
| SPIRITDEPTHS-076 | developer | 064 후속: `SessionTestHooks.StepOf`, `MediaValidator` 문서 주석 | IC-13 `StepOf` | COMPLETED(086 기준) |
| SPIRITDEPTHS-077·078·081 | developer·content-designer | 065·069 후속: 반짝·하트 입자, 가시 1번 장, 얼음 덮개 순서, 덮개 z, 반짝 장 정리 | IC-21b(`SparkleFrameAt`·그리는 크기), IC-21g(`IceOverlayShown`·`EmoTint`·`FeetRowOrder`·덮개 z·가시 장), AD-89 | COMPLETED(086 기준) |
| SPIRITDEPTHS-079·083 | developer | 066 후속: P-40 구운 테두리 데이터 검사(MediaValidator 규칙 6), 장마다 오류 하나 고정 | IC-20b 6(`BakedEdgeTileNames` 26), DS-33 | COMPLETED(086 기준) |
| SPIRITDEPTHS-080·082 | developer | 067 후속: 기술 정보 창, HUD 창 버튼, HUD 항목 풀 | IC-18 "항목 수명", IC-21h(풀·`ResetItem`·`SkillInfoWindow`·`TooltipLayer.Shown`), AD-88 | COMPLETED(086 기준) |
| SPIRITDEPTHS-084 | game-designer | 기획 정리 4(064~083 리뷰 후속) — O-1 "아래 줄 = y가 큰 쪽"·O-2 P-37 띠 | §15.5 P-37 행(이 문서가 먼저 맞춤) | COMPLETED(086 기준 — 본선 병합) |
| SPIRITDEPTHS-085 | developer | 068 후속 시험·줌 전환 중 HUD 크기·BoardView 할당 | 계약 동기화 15: IC-21g "보드 읽기의 뜻"(`StatusDisplays` 살아 있는 보기·`StatusJitterAp`·`StatusTintStrength`·`DazeDotsShown`), IC-21h P-56 비행·P-54 테두리 = `CameraRig.Scale`, IC-21o 바뀐 멤버, CONV §3 | COMPLETED(091 기준) |
| SPIRITDEPTHS-086 | architect | 계약 동기화 14: 064~083 본선 표면(위 행들), 리뷰 075 N-1·N-2, 066·068·076·077·079·080·081 "계약 갱신 필요" | 이 문서들(IC-13·IC-18·IC-20a·b·IC-21 머리·a~o, DS-31·DS-33, §14.4·§15.5, AD-88~AD-90, CONV §3). 리뷰 086 2회차 W2-1~W2-3은 091 | COMPLETED(091 기준) |
| SPIRITDEPTHS-087 | developer | 070 연동 Runtime 수정: 바쁨 표시 프레임(P-61), P-51 채움 알파 복원, 집중 표시 8U(P-50·P-54), 아트 세트 완전성 시험 | IC-21h `UiChrome.DrawnPixels` 아트 경로·"HUD 표시 덧붙임", DS-33 `ui_chrome` 채움 규칙(리뷰 087 W-1 → 092), CONV §3. 새 공개 멤버 없음 | COMPLETED(091 기준) |
| SPIRITDEPTHS-088 | developer | 보드 프레임 할당 제거 1차: `TickTerrainFx` 목록, 대기 그림 키·프레임·대체 그림·앞 잎 캐시 | CONV §3 "보드 프레임 할당 보증"(캐시와 무효화 키). AC-2는 대기 프레임 경로로 읽음(DECISIONS 2026-12-19). 새 공개 멤버 없음 | COMPLETED(091 기준) |
| SPIRITDEPTHS-089 | developer | 보드 프레임 할당 2차: 동작 클립 캐시, 입자 객체·잠 z 풀, 물방울 닫힘, 풀로 가는 생물의 캐시 놓기 | CONV §3(클립 캐시·`ParticlePool` 예비 목록·z 풀, 남은 할당 = 물 위 벽 물방울), IC-21o 비계약 중첩 형식(`ClipArt`·`Particle`). 새 공개 멤버 없음. 시험 빈틈은 094 | AWAITING_UNITY(091 기준) |
| SPIRITDEPTHS-090 | game-designer | 기획 정리 5: 084 2회차 경고·085 줌 전환 크기(P-54·P-56)·P-63 물방울 위상 | 기획 문서만. W-6(IC `SpriteCenter`의 "+2 ±1")은 091이 고침. W-1(P-54 테두리가 들어올림 없이 그려짐)은 093 | COMPLETED(091 기준) |
| SPIRITDEPTHS-091 | architect | 계약 동기화 15: 리뷰 086 2회차 W2-1~W2-3, 070·085·087·088·089·090 W-6·093 표면 | 이 문서들(IC-18 `WindowLayout`·IC-21 머리·g·h·o, DS-33 `ui_chrome`, §14.4, CONV §3) | REVIEW |
| SPIRITDEPTHS-092 | developer | P-51 채움 규칙 가드 시험(`ArtDataTests`)·`UiItem` 문서 주석 위치 | DS-33 `ui_chrome` 채움 규칙(091이 적음). 코드·공개 표면 변화 없음 | COMPLETED(091 기준) |
| SPIRITDEPTHS-093 | developer | P-54 마우스 올림 테두리를 들어 올린 그림 중심에 맞춤; `LiftOf`를 그려진 값 읽기로 | IC-21g `LiftOf`·`SpriteCenter` 메모, IC-21h P-54 테두리 중심(뛰기·찌르기 등 오프셋은 따르지 않음 — DECISIONS 2026-12-19), IC-21o 바뀐 멤버 | AWAITING_UNITY(091 기준) |
| SPIRITDEPTHS-094 | developer | 089 후속 시험: 클립 중 그림 바뀜·보스 2단계 대체 그림 색·쉬다 사라진 z 재사용 | 없음(시험만, CONV §3의 무효화 키를 시험) | ASSIGNED(091 기준) |

### 14.5 연출 개편 작업 나눔 (SPIRITDEPTHS-058~070, 계약 동기화 12 1회차 — Orchestrator가 task 파일의 `deps`·`file_scope`를 이 표로 고친다)

표기: `G/` = `Games/SpiritDepths/Unity/Assets/Game/`, `GT/` = `G/Tests/EditMode/Core/`, `GP/` = `G/Tests/PlayMode/`(§14 머리). 폴더는 끝 `/`, 파일은 그 파일과 `.meta`. **이 표가 최종이다**(선행 = task 파일 `deps` 그대로, `file_scope` = 그대로 옮김).

| 작업 | 담당 | 선행(`deps`) | `file_scope` | 계약 |
|---|---|---|---|---|
| 058 WP1 기반 | developer | 057, 071 | `G/Scripts/`, `GP/`, `G/Core/Commands/Command.cs`, `G/Core/Session/Settings.cs`, `G/Core/Session/Profile.cs`, `G/Core/Session/GameHost.cs`, `G/Core/Save/ProfileCodec.cs`, `GT/Commands/`, `GT/Save/ProfileCodecTests.cs`, `GT/Session/GameHostTests.cs`, `GT/Session/SettingsTests.cs` | IC-19 머리의 058 몫(IC-19a 일부·IC-19d), IC-21a~e·g(따라가기)·h(`UiZoom`·`UiItem`)·k·m, DS-21, AD-81 |
| 059 WP1b 입력 규칙 | developer | 058 | `G/Core/`, `GT/`, `G/Data/Resources/Content/guides.json`, `G/Scripts/`, `GP/` | IC-19(058 몫 제외)·IC-19g, IC-21d(`AttackTarget`·`ResumeSlot`·`NoticeBoard`·`CursorWindow` 선호 대상·알림 줄)·e(가이드 Format)·g(`LookAt`·표시)·m |
| 060 WP2 타격감 | developer | 058, 059 | `G/Scripts/`, `GP/`, `G/Core/Media/`, `GT/Media/`, `GT/MediaData/` | IC-20a(필드·등급·클립 세트·`FrameAt`)·b·c, IC-21b(`ScreenFlash`·`ParticlePool`·`FloatingTextLayer`·`FloatingWordLayer`·`ShakeState`)·c·f·g |
| 061 소리 | content-designer | 060 | `G/Audio/` | DS-34 |
| 062 WP3 전환·큰 순간 | developer | 060 | `G/Scripts/`, `GP/` | IC-21b(`Banner`)·c(`IStageClipHost`, 건너뛴 클립)·f(`MusicCue`·`MusicDirector`·`Prewarm`)·h(`HudAlpha`)·i·l ⑥ |
| 063 정령 클립 | content-designer | 060 | `G/Art/Resources/Art/creatures.json`, `G/Art/README.md` | DS-33 `creature_clips` |
| 064 WP4 이벤트 가시화 | developer | 062, 061 | `G/Scripts/`, `GP/`, `G/Core/Media/`, `GT/Media/`, `GT/MediaData/` | IC-20a·b(`OptionalArtFiles`), IC-21c·f·g·j(`tall_grass` — 장면 작성 규칙)·k(`Grid`) |
| 065 효과 그림 | content-designer | 064, 063 | `G/Art/Resources/Art/fx.json` | DS-33 `fx` |
| 066 WP5 보드 | developer | 064 | `G/Scripts/Gameplay/`, `G/Core/Media/Autotile.cs`, `GT/Media/AutotileTests.cs`, `GP/Board/` | IC-20a(`Autotile`), IC-21g(안개·층) |
| 067 WP6 픽셀 UI | developer | 064 | `G/Scripts/UI/`, `G/Scripts/Systems/`, `GP/Windows/`, `GP/Systems/`, `GP/Screens/` | IC-21e(화면)·h·k(창) |
| 068 WP6b 타이틀·고르기·확대 | developer | 066, 067, 074 | `G/Scripts/UI/Screens/`, `G/Scripts/Gameplay/`, `G/Scripts/Systems/`, `GP/Screens/`, `GP/Board/`, `GP/Systems/`, `G/Scripts/UI/Info/BossBarLayer.cs` | IC-21d(3g, **F4 대상 없음 — AD-87**)·g(`Pan`·확대)·i(**보스 바가 보이는 HP — AD-86**)·j(`title`·`starter`)·m |
| 069 지역 타일셋 | content-designer | 066, 063 | `G/Art/Resources/Art/tiles.json`, `G/Art/README.md` | DS-33 `region_*` |
| 070 UI 스킨·타이틀 그림 | content-designer | 068, 069 | `G/Art/Resources/Art/ui.json`, `G/Art/Resources/Art/items.json`, `G/Art/Resources/Art/title.json`, `G/Art/README.md` | DS-33 `ui_chrome`·`title` |

**058~070 사이에 끼어든 작업(071~075 — task 파일 그대로, 모두 끝났거나 이 계약 정리 자신)**:

| 작업 | 담당 | 선행(`deps`) | `file_scope` | 계약 |
|---|---|---|---|---|
| 071 기획 정리 3 | game-designer | 056 | `Docs/design/` | AD-79·AD-85, IC-21f·h(§14.4) |
| 072 소리 데이터 시험 교체 | developer | —(061 가지 위에서) | `GT/MediaData/AudioDataTests.cs` | DS-34 꼬리 규칙(시험이 정의) |
| 073 063 후속 시험 보강 | developer | 062, 063 | `GT/MediaData/`, `GP/Board/`, `G/Scripts/Gameplay/BoardPoses.cs`, `G/Scripts/Systems/ShotPose.cs`, `G/Scripts/Systems/ShotTour.cs`, `G/Scripts/UI/Screens/TransitionDirector.cs`, `GP/Screens/Wp3FixTests.cs` | IC-18 `ShotPose`·`ShotTour`, IC-21i 5, IC-21j, AD-85 |
| 074 기획 정리(057~073 후속) | game-designer | — | `Docs/design/` | AD-86·AD-87(068 몫) |
| 075 계약 동기화 13 | architect | 074 | `Docs/tech/` | 이 문서들 |

- 이 다섯은 064~070과 경로가 겹치지 않거나(문서) 이미 끝났다. 073이 고친 `BoardPoses.cs`·`ShotPose.cs`·`ShotTour.cs`·`TransitionDirector.cs`는 064·066·067·068 범위 안이며, 그 작업들은 073의 멤버를 IC-18·IC-21j·IC-21n대로 쓴다(바꾸지 않음).

**계약 동기화 13(075)에서 바뀐 것**: 068 수락 기준은 F-028 AC-21 (g1)~(g3) 모두 — (g3) = 이어 가기 칸 유지(`Router.Resume.Pending` 불변) — 를 시험한다(Orchestrator가 task 파일에 반영, 32bbc48 — 리뷰 075 W-4). 068 선행에 074, 068 범위에 `G/Scripts/UI/Info/BossBarLayer.cs`(067의 `G/Scripts/UI/`와 겹치지만 067 → 068 차례라 동시에 돌지 않음 — 067은 `BossBarLayer.cs`의 HP 규칙을 바꾸지 않고 배치·크롬만). 064·065·066·067·069·070의 선행·범위는 그대로이고 그 계약(IC-20·IC-21)은 075가 본선에 맞춰 덧붙인 것뿐이라(이름 바꿈 없음 — `DescendDuckGain`/`DescendDuckSeconds`·`PixelFont.TextWidth`는 이미 본선 이름) 작업 설명을 고칠 필요가 없다.

**처음 계획(057 생성 때)에서 바뀐 것**: 058에 Core 표면 다섯 파일과 그 시험 넷(AD-81 — `verify` 항목에 `core-tests`를 넣는다), 059는 `G/Scripts/`·`GP/` 전체(커서·정보·HUD·창 시험 — 리뷰 057 R-8, 혼자 돌므로 안전), 060 선행에 059, 069 선행에 063, 065는 `fx.json` 하나, 066은 `tiles.json` 대신 Media 새 파일 둘, 067은 `ui.json` 대신 `GP/Screens/`, 068은 `Scripts/Gameplay/`·`Systems/` 폴더, 070은 `title.json`.

**병렬 묶음 확인(겹침 없음)**:
- 058 → 059: 차례(059는 058의 라우터·매퍼·키 표·`Command.Pickup`에 더한다). 059는 혼자(다른 작업과 동시에 돌리지 않음 — 범위가 넓다).
- 061 ∥ 062 ∥ 063: `G/Audio/` / `G/Scripts/`·`GP/` / `creatures.json`·`Art/README.md` — 겹치는 경로 없음. 062는 Core·Media·데이터 시험을 고치지 않는다(그래서 061·063의 데이터 시험과 부딪히지 않음).
- 065 ∥ 066 ∥ 067: `fx.json` / `Scripts/Gameplay/`·`Core/Media/Autotile.cs`·`GT/Media/AutotileTests.cs`·`GP/Board/` / `Scripts/UI/`·`Scripts/Systems/`·`GP/Windows/`·`GP/Systems/`·`GP/Screens/` — 겹치는 경로 없음. 066과 067이 서로의 코드를 부르는 접점(`BoardView.ShowGrid`·`SetTargetMarker`, `AttackTarget`, `ResumeSlot`, `NoticeBoard`, `CameraRig`, `KeyMap`, `UiZoom`, `UiItem` 필드, `Banner`, `HudAlpha`, `ParticlePool`)은 모두 선행 작업(058·059·060·062·064)이 만든다 — 066·067은 그 시그니처를 **바꾸지 않는다**(바꿔야 하면 멈추고 보고). 067의 카메라 관련 단언(P-60 AC-05)은 `GP/Screens/`에 둔다(`GP/Board/`는 066 범위).
- 068 ∥ 069(그리고 아직 돌면 065): `Scripts/UI/Screens/`·`Scripts/Gameplay/`·`Scripts/Systems/`·`GP/…` / `tiles.json`·`Art/README.md` / `fx.json` — 겹침 없음.
- `Art/README.md`는 063 → 069 → 070 차례(069가 063에 의존). 065는 README를 쓰지 않는다(효과 그림 설명은 DS-33).
- `G/Core/Media/`·`GT/Media/`·`GT/MediaData/`는 060 → 064 차례로만 고치고, 066은 새 파일 두 개만. 그래서 065(데이터)·067(UI)과 병렬이어도 Media 시험이 흔들리지 않는다.

**작업별 메모**:
- 058: 옛 계약 대체(IC-21a)의 "058" 행을 모두 끝낸다 — 특히 프레임 순서(입력 막음 판정·런 종료 문·`SubmitRaw` 차례), `InputFrame`, `GameKey`(`Greater` → `Period`), 창·커서 키의 `KeyMap` 경유, 기술 키·버튼의 버퍼 경로(`TrySkill`), `EventPlayer` 상수, `ScreenFlow`의 페이더 경유, `UiZoom`(071 식)·`UiItem` 필드, `CameraRig`의 `UiZoom.BoardSafeArea` 전환과 T028 다시 쓰기, 선택 창 `ChoiceAllowed = !Player.Blocking`. Core는 AD-81의 표면만(봇·Sim 불변 — `verify_core.sh`). 기존 PlayMode 시험 중 "입력이 오면 FinishAll"·0.12초 이동을 단언하는 것은 055 AC(F-024 AC-04 새 문구)로 바꾼다 — 시험을 약하게 하지 않고 새 규칙을 단언한다. 필수 시험 = IC-21m.
- 059: 봇·Sim 수치가 바뀌면 안 된다(봇은 새 명령을 쓰지 않음). Sim 전체 1회 시간·결과를 완료 보고에. qa 항목 있음. 거부 줄 경로를 `NoticeBoard`로 옮기며 `HudTexts.LogText`를 바꾼다. 필수 시험 = IC-19f·IC-21m.
- 060: 소리 데이터가 레거시 11개인 동안에도 카탈로그 id를 요청하고(`Requests`에 남음) 대체 소리를 낸다 — AC의 "요청 1번"은 카탈로그 id로 단언한다. `ParticlePool`을 IC-21b대로 끝낸다(066이 `Fx/`를 고치지 못함).
- 062: 무대 클립 입력(`BlocksInput`·`HandleInput`), 보스 배너 순서와 선택 창 지연(AD-85), 건너뛴 보스 클립의 0초, 곡 예약·취소, 곡 합성 시점(AD-84), 패배 HUD 숨김(`HudAlpha`), 지역 이야기 첫 방문 기록(`MarkRegionStorySeen`).
- 064: Media 세트를 끝낸 뒤에는 066·067 병렬이 시작되므로 **Media 변경을 064 안에서 마무리**(선택 그림 파일 `OptionalArtFiles` 포함). `SfxTable` 49행 전부(§9.2). 075: 새 ShotTour 장면은 IC-21j 장면 작성 규칙(`HoldsClips`·`KeepsStage`), 시험은 `ShotTour.PreparePose`로. 리뷰 073 W-4(`FxRig`·`ShippedArt`의 중복 그림 도우미 합치기)는 064 수락 기준.
- 066: 옛 `FloorVariants`(Cosmetic 흐름)를 `Autotile.CellHash`로 바꾸며 그 시험(`BoardViewTests`)도 바꾼다. Core `Seeds`는 고치지 않는다. 안개는 IC-21g의 점 텍스처, 주변 입자는 060의 `Burst(…, sourceCell)`·`FadeCell`.
- 067: `UiRoot.Scale`·`UiLayout.Scale`·`FontSizeFor`를 지우는 커밋에서 모든 호출자·시험(`UiLayoutTests` 등 `GP/Screens/`)을 함께 바꾼다. 다섯 크기 배치 시험(F-024 AC-02)은 P-60 AC-01로 다시 쓴다. 로그 줄바꿈(`LogLayout`·`TextMeasure`), 클릭 넘김(`ClickThrough`), 층 표지 툴팁, 새 HUD 요소의 `HudAlpha`.
- 068: 확대 조정은 `Settings.ZoomOffset`(058)에 저장 — 설정 창에는 줄이 없다(PRESENTATION §1.8). 끌기 둘러보기는 059의 `Looking`·`ReturnToHero`를 쓴다(따로 만들지 않음). 075: 074 기획 변경 둘 — 보스 바가 보이는 HP(AD-86, IC-21i, P-28 AC-04·AC-05)와 F4 대상 없음의 Runtime 거부(AD-87, IC-21d, F-028 AC-21 (g1)~(g3)). 둘 다 새 공개 멤버 없이 `BossBarLayer.cs`·`InputRouter.cs` 안에서.
- 콘텐츠 작업(061·063·065·069·070): 세트를 한 커밋에 다 채우고, 리뷰가 `MediaValidator.MissingInSet`가 빈 목록인지 본다(DS-33). 큰 그림(타이틀 층 480×60~90, 지역 그림 192×108)은 DS-33 "큰 그림 쓰는 법"을 따른다.

---

## 15. 연출 층 구조 (계약 동기화 12, SPIRITDEPTHS-057)

> 입력: `Docs/design/PRESENTATION_SPECS.md`(P-01~P-67, §14.1 1~29 — SPIRITDEPTHS-071 최종, §14.1 30~42 — SPIRITDEPTHS-074, 계약 동기화 13), FEATURE_SPECS F-021·F-023·F-024·F-027·F-028·F-029와 GAME_RULES R-031(SPIRITDEPTHS-055·071), CONTENT §12·§16, 리뷰 055·056·057. 시그니처는 IC-19(Core)·IC-20(Media)·IC-21(Runtime), 자료는 DS-21·DS-33·DS-34, 작업 나눔은 §14.5. **기획 문서가 출처다** — 이 절과 기획이 다르면 기획을 따르고 architect에 보고한다.

### 15.1 원칙

- **규칙은 그대로 Core에**: 연출은 규칙 결과를 바꾸지 않는다(연출을 끄거나 빠르게 해도 지문·시각·저장이 같음). 055가 바꾼 입력 규칙(밟아서 줍기·계단 Travel·다가가 공격·쉬기)과 프로필 설정만 Core에 들어가고(IC-19), 나머지는 모두 Runtime이다.
- **연출 시계 하나**: 모든 연출·소리 시간은 `ProcessFrame`의 dt 합(AD-70). 시험은 dt로 시간을 정확히 넣고, 소리는 논리 값(PRESENTATION §1.10)으로 단언한다 — 소리 장치·그래픽 장치가 없는 CI에서도 같은 값. 예외는 음악 소스의 재생 위치를 **읽어** 다시 맞추는 것 하나(IC-21f, CODING_CONVENTION §3).
- **재생은 클립 단위**: 한 단계의 이벤트를 클립(막음 B·겹침 N·무대 S)으로 나눠 차례로 재생하고, 입력은 막음 클립을 자르지 않는다(버퍼 한 칸). 남은 연출을 즉시 끝내는 것은 창을 여는 입력과 화면 전환뿐이고, 겹침 연출 중 그것이 지우는 것은 보스 배너 하나다(AD-71·AD-85).
- **입력 판단은 한 곳**: 입력을 버릴지(페이더·무대·런 종료), 멈추기에 쓸지(자동 행동), 창을 열지, 버퍼에 넣을지는 `InputRouter`가 한 차례로 정한다. HUD 버튼·태그·창의 명령 단추도 같은 판단을 거친다(`SubmitRaw`, `OnSubmitted`).
- **보이는 것만**: 보드 연출·V 등급 소리는 재생 시작 때 보드가 보여 주던 것으로만 정한다(PRESENTATION §1.6) — 숨은 정보를 읽지 않는다.
- **콘텐츠는 대체 표현으로 먼저**: 구현 작업이 대체 표현(코드 그림·레거시 소리)으로 AC를 통과하고, 콘텐츠 작업이 세트를 통째로 채운다(세트 규칙, AD-76). 그래서 구현·콘텐츠가 어느 순서로 들어와도 같은 시험이 통과한다.

### 15.2 모듈 (새 것·바뀌는 것)

| 위치 / 네임스페이스 | 모듈 | 책임 | 작업 |
|---|---|---|---|
| `Scripts/Fx/` (`.Fx`, **새**) | `Ease`·`EaseKind`·`Tween`·`FxRandom`·`FxSettings`·`ScreenFader` | 이징·트윈, 연출 무작위, 연출 설정, 모든 화면 전환의 페이더 | 058 |
| 〃 | `ParticleSpec`·`ParticlePool`·`ShakeState`·`FloatingTextLayer`·`FloatingWordLayer`·`ScreenFlash` | 입자(상한 96 + 48, 칸별 사라짐), 흔들림, 떠오르는 글자 모델·숫자·낱말(IMGUI), 화면 번쩍임 덮개 | 060 |
| 〃 | `Banner`·`BannerSpec`·`FxColors`·`ColorSprites` | 큰 배너(보스·무대)·작은 알림, 보스 배너 대기·선택 창 지연·`EndNow`(창 키, 패배 시작 — 073), 연출 색 한 곳(060), 단색·원 스프라이트 캐시(062) | 060, 062, 073 |
| `Scripts/Gameplay/` | `ClipPlanner`·`Clip`·`ClipVisibility`·`EventPlayer`(대체) | 단계 → 클립, 재생, 타격 순간 훅, 무대 클립 위임, `Finishing` | 058 틀·이동, 060 전투, 062 무대·보스, 064 나머지 |
| 〃 | `InputRouter`·`InputBuffer`·`HoldWalker`·`StepAlerts` | 프레임 입력 판단(막음·런 종료·자동 행동·창·버퍼), 버퍼 한 칸·버림, 누르고 걷기·조합 대기, 멈춤 사건 판정 | 058, 068(F4 대상 없음 — AD-87) |
| 〃 | `ClipSounds`·`FloatTexts`·`BossBanners`·`BossMoments`·`BoardPoses` | 클립 → 효과음 큐, 사건 → 떠오르는 글자, 걸음 → 보스 배너, 보스 클립 → 곡·바·번쩍임, 보드 ShotTour 장면 | 060, 062, 073 |
| 〃 | `InputMapper`(대체)·`MapContext` | 날 입력 → Core 명령(키 표), 조용한 거부 판정 | 058, 059(클릭 규칙·새 명령) |
| 〃 | `AttackTarget`·`ResumeSlot` | 공격 대상(Q·Tab·F4·조준 선호), 이어 가기(R) | 059 |
| 〃 | `BoardLayers`·`BoardView`(확장) | 11층 그리기 순서, 방향·대기 위상, 그림 위치, 클립·번쩍임·HP 바, 공격 대상 표시, 상태·감정·투사체·아이템 더미·풀 앞 잎, 층 개편·부드러운 안개·솟은 벽·물·장식·헤일로·그림자 | 058 → 059 → 060 → 064 → 066 |
| 〃 | `CameraRig`(대체) | 그림 따라가기, 보기 덮어쓰기·돌아감, 흔들림 더하기, 도착 팬, 확대·둘러보기 | 058, 059, 060, 062, 068 |
| `Scripts/UI/Cursor/` | `CursorWindow`(바뀜) | `TrySkill`(기술 키·버튼의 한 길), 선호 대상(`BeginAim`·`BeginFocus`), 키 표 경유 | 058, 059 |
| `Scripts/Systems/` | `GameKey`(확장)·`KeySet`·`InputFrame`(대체)·`InputReader` | 묶을 수 있는 키 전부, 눌림·누르고 있음·뗌, 마우스 누름/뗌·끌기 | 058 |
| 〃 | `KeyMap`·`KeyAction` | F-024 키 표 29동작, 맞바꿈, `Pressed`, `{키:동작}` 채우기 | 058(표), 067(화면) |
| 〃 | `UiZoom`·`UiFont`·`UiItem`(필드) | 정수 UI 줌(071 식), 전체 화면 틀, 보드 안전 영역, 글자 크기, 항목 알파·색·외곽선·클릭 넘김 | 058(함수·필드), 067(전환) |
| 〃 | `NoticeBoard` | 로그 자리의 Runtime 한 줄(거부·꽁꽁 동료·계단 안내) | 059 |
| 〃 | `TextMeasure` | 글 폭 측정(떠오르는 낱말·로그 줄바꿈) | 060(만듦), 067(로그에 씀) |
| 〃 | `AppSettings` | 설정 적용 한 길 | 058, 064, 068 |
| 〃 | `SoundBoard`(확장)·`SfxTable`·`SfxCue`·`SfxGrade` | 음원 풀 8, 피치 흔들림, 클립당 한 번 + 0.04초 거름, 논리 시계·요청 기록, 레거시 대체, 이벤트 → 소리 표, 곡 미리 합성 | 060, 062, 064 |
| 〃 | `MusicCue`·`MusicDirector` | 페이드·교차·낮춤·곡 목록·예약·타이틀/승리 곡 | 062 |
| 〃 | `PixelFont`(확장) | 문장 부호·폭 | 060, 067 |
| `Scripts/UI/Kit/` | `NineSlice`·`UiChrome`·`CursorSprites`·`UiSkin`(바뀜) | 9-slice IMGUI 그리기·CPU 합성, 크롬 테두리 표·실제 조각, 픽셀 커서 | 067 |
| `Scripts/UI/Hud/`·`Windows/`·`Info/`·`Menus/` | HUD·창(바뀜), `LogLayout`(새), `KeyBindWindow`(새) | P-60 배치·로그 줄바꿈·도구 막대·툴팁·태그·바쁨·상태 아이콘·가방 칸·"클릭하면" 줄·설정 11줄·키 설정 화면, 가이드 알림의 키 채우기(059) | 059(가이드·거부 줄), 062(`HudAlpha`), 067 |
| `Scripts/UI/Screens/` | `ScreenFlow`(페이더 경유), `TransitionDirector`(새, `IStageClipHost`), 결과·승리 화면, 타이틀·정령 고르기(바뀜) | 층 이동 카드·지역 이야기·패배·승리 무대, 움직이는 타이틀, 두 단계 고르기 | 058(페이더 경유), 062, 068 |
| `Scripts/UI/Info/` | `BossBarLayer`(바뀜) | P-28 초상·이름·n/m·막대, 2페이즈 깜빡임·흔들림, 보이는 HP(AD-86) | 062, 068 |
| `Scripts/Systems/` | `ShotPose`·`ShotTour`(확장) | 장면 깃발 `KeepsStage`·`HoldsClips`, `PreparePose`(IC-21j 장면 작성 규칙) | 062, 073 |
| `Core/Commands`·`Session`·`Save` | IC-19a 일부·IC-19d | `Move(d, pickup)` 표면, 프로필 설정·지역 이야기 기록·코덱 | 058 |
| `Core/Commands`·`Events`·`Session`·`Query` | IC-19 나머지·IC-19g | 새 명령 동작·멈춤 사유·자동 행동·쉬기·문구·공격 대상 순서 공개 | 059 |
| `Core/Media` | IC-20 | 클립·크기 등급·세트·소리 확장, `Autotile` | 060, 064, 066 |
| `Art/Resources/Art/`·`Audio/Resources/Audio/` | DS-33·DS-34 | 그림·소리 콘텐츠 | 061, 063, 065, 069, 070 |

의존 방향은 그대로다(§3.1): Runtime → Core, Core는 Runtime·Media를 모른다. Runtime은 어셈블리 하나이므로 아래는 **네임스페이스 규칙**(리뷰로 확인): `Fx`는 `Systems`(`IUiLayer`·`UiItem`·`SpriteBank`)·Core만 쓰고 `Gameplay`·`UI`를 쓰지 않는다. `Systems`에서 `Fx`를 쓰는 곳은 조립 지점 `AppServices`(Fx 객체 보관)·`AppSettings`(`FxSettings`에 값)·`SoundBoard`(`FxRandom` 피치) 셋뿐이다. `Gameplay`·`UI`는 `Fx`·`Systems`를 쓴다.

### 15.3 재생과 입력 (§5 대체)

- 한 단계 → `ClipPlanner.Plan` → 클립 목록. 이동 클립은 그 단계의 모든 이동자를 0.10초에 함께 움직인다(P-02). 공격·기술 클립은 타격 순간(`ImpactAt`)에 `EventPlayer.Impact`를 내고, 소리·떠오르는 숫자·하얀 번쩍임·입자·화면 번쩍임이 모두 그 훅에서 함께 시작한다(P-08). `FloorEntered`·패배·승리는 무대 클립으로 `IStageClipHost`(062 `TransitionDirector`)에 넘긴다.
- 빠름 설정: 막음 클립만 ×0.5(최소 1/60). 겹침·무대는 그대로(PRESENTATION §1.5).
- **입력 가능 시점** = 막음·무대 클립이 없고 대기 단계도 없음(`EventPlayer.InputReady`). 그 전에 온 명령 입력(키 동작·보드 클릭·HUD 명령 버튼·기술 키)은 날 입력으로 버퍼 한 칸에 담기고(마지막이 이김), 입력 가능 시점에 **그때의 World**로 명령이 된다(F-027 2). 기술 조준도 그때 열린다. 버림: 그 걸음의 멈춤 사건 ①⑤⑥, 층 도착, 런 종료, 선택 창, 화면 전환, 창을 여는 입력. 판정은 Runtime `StepAlerts`(Core 자동 행동과 같은 뜻 — 결과에 영향 없음, AD-71).
- **입력을 받지 않는 때**(위에서부터, IC-21d 3a~3c): 입력을 막는 무대(층 카드·지역 이야기 — "계속"만, 패배·승리, 벼락종게 격파 배너), 페이더 알파 ≥ 0.5(P-01 — HUD·화면 단추도), **런 종료 걸음부터**(창 키도 무시 — FinishAll·창·버퍼 없음, §1.5).
- 자동 행동 중(자동 명령이 받아들여진 순간 ~ 그 자동 행동이 끝난 걸음의 재생 끝): 입력은 멈추기에만 쓴다(F-023 AC-09). 누르고 걷기도 멈추고 그 누름으로 다시 걷지 않는다. 창을 여는 입력은 멈춘 뒤 창도 연다.
- **창을 여는 입력**: 버퍼 버림 → `FinishAll` → 보스 배너 지움 → 선택 대기면 그 선택 창만(누른 키 버림), 아니면 누른 키의 창. 건너뛴 보스 클립은 그 프레임이 곡·예약·보스 바의 0초(P-22). 선택 창은 평소에는 그 걸음의 재생과 보스 배너가 끝난 다음 프레임에 열린다(AD-85).
- Core에 명령을 내는 모든 길은 결과를 `InputRouter.OnSubmitted`에 넘긴다 — 알림 줄(`NoticeBoard`, AD-82), 이어 가기 슬롯, 공격 대상, 카메라 돌아감이 여기서 한 번에 갱신된다.
- 단계 끝 `BoardView.SyncFromWorld`가 지금처럼 보드를 규칙과 맞춘다. 소리는 듣기만 한다(F-024 AC-06).
- 프레임 순서 전체는 IC-21d.

### 15.4 보드·UI·소리 (§9의 해당 문장 대체)

- **보드**: 11층(`BoardLayers`, PRESENTATION §1.4). 지형은 층마다 바탕 텍스처 하나 + 앞 덮개 + 물 층(32×32 이어 붙임, (−4, +2) ap/초) + 안개 텍스처(**칸마다 2×2 점, 점 = 8×8 ap, 점 중심 칸 안 4·12 ap, (2W + 2)×(2H + 2) — 가장자리 띠는 모름**, 쌍선형, 0.15초 전환 — 066, P-42). 3×3 지역 다시 그리기(바뀐 칸과 이웃). 칸 음영(`ShadeAt`)은 그대로 규칙 값. 변형·장식은 `Autotile.CellHash`(런 시드·층·칸 — 이어하기 뒤에도 같음). 옛 `FloorVariants`(Cosmetic 흐름)는 066이 바꾼다 — Core 진행 흐름은 그대로(`Cosmetic` 흐름을 더는 쓰지 않을 뿐, 시드 식은 불변).
- **대기 애니메이션**: idle 한 바퀴 = 단계 수 / fps, 그림이 2장이고 `seq`가 없으면 기본 대기 [0, 0, 0, 1]·2 fps(2.0초). 위상 = frac(id × 0.6180340) × 한 바퀴(P-06, IC-20a `CycleSeconds`).
- **카메라**: 목표 = 주인공 **그림**의 지금 위치(P-07 AC-05), 지수 따라가기(k 18, 텔레포트 6, 도착 팬 5), **지도 가장자리에서 멈추지 않음**(P-07 — SPIRITDEPTHS-028의 "가장자리 고정 뒤 안전 영역" 규칙을 대체), 보드 안전 영역 = P-60 사각형 하나 (0, 28, W − 34, H − 60) up(`UiZoom.BoardSafeArea`)의 가운데. Tab·위험 태그로 고른 대상이 안전 영역 밖이면 보기 덮어쓰기(k 6), 다음 명령이 Core로 나가면 같은 곡선으로 돌아감 — 둘러보기(068)도 같은 API(059). 흔들림은 정수 ap, 1/30초마다 다시 뽑음.
- **UI 배율**: 정수 U = max(1, min(floor(W/480), floor(H/344)))(P-50, SPIRITDEPTHS-071 — 보드 줌 Z와 따로, AD-79). 모든 UI 사각형은 정수 up × U. 전체 화면 틀 480×360 up은 가상 화면 가운데(`UiZoom.Frame`), 가상 높이 344~359에서는 위아래 최대 8 up 잘림 — 틀 안의 내용은 y 8~352. 옛 소수 배율(`UiRoot.Scale`·`UiLayout.Scale`, 기준 1280×720)은 067이 걷어 낸다.
- **HUD**: P-60 배치(파티 패널 왼쪽 아래, 로그 5줄 그 위·상자 없음·띄어쓰기 줄바꿈·통째로 들어가는 가장 새 항목만, 가이드 알림 열 왼쪽 위, 보스 바 줄 위 가운데, 기술·도구 줄 오른쪽 아래, 태그 열 오른쪽, 바쁨 표시). 가이드 알림·커서 안내 열과 바쁨 표시는 클릭을 보드로 넘긴다(`UiItem.ClickThrough`). 패배 연출 동안 HUD는 0.40~1.90초에 사라진다(`HudAlpha`), 층 카드 동안은 페이더 아래.
- **글꼴**: 숫자·짧은 라틴은 `PixelFont`(3×5), 한국어는 지금처럼 OS 글꼴(`KoreanFont`)을 **정수 픽셀 크기**(`UiZoom.FontPx`)로 — 픽셀풍 한국어 글꼴은 라이선스 확인 전에는 넣지 않는다(PRESENTATION P-52의 결정 위임, AD-79). 보드 위 떠오르는 한국어 낱말도 같은 글꼴로 IMGUI 글(AD-83).
- **소리**: 효과음 `AudioSource` 8개 풀 + 음악 2개(교차용). 효과음 이득 = 레시피 음량 × 신호 음량 × (효과음 설정/100)², 음악 출력 = f × d × (배경음 설정/100)²(f·d는 음악만). 거름은 클립당 한 번 + 같은 id 0.04초. 보임 등급 V·H·A·U(§9.1). 소리 데이터가 아직 카탈로그가 아니면 레거시 소리로 대체(`SoundBoard.Resolve`). 곡 전환은 `MusicCue`(페이드인·페이드아웃·기본 교차·끊기), 같은 프레임은 마지막 요청, 예약 하나(카드·화면 전환·다른 곡 시작이 취소), 곡 합성은 Boot와 카드의 검은 동안에만(AD-84).
- **설정**: 11줄(PRESENTATION §1.8) + 키 설정 화면. 저장은 `Profile.Settings`(IC-19d — 런 세이브와 무관), 적용은 `AppSettings.Apply` 한 길(IC-21k).

### 15.5 P-xx → 모듈 · 계약 · 작업

| P | 기능 | 모듈(주 파일) | 계약 | 작업 |
|---|---|---|---|---|
| P-01 | 화면 페이더 | `Fx/ScreenFader`, `UI/Screens/ScreenFlow`, `InputRouter.UiBlocked` | IC-21b·d·i | 058 |
| P-02 | 동시 이동 클립 | `Gameplay/ClipPlanner`·`EventPlayer` | IC-21c | 058 |
| P-03 | 입력이 재생을 자르지 않음·런 종료 걸음 | `Gameplay/InputRouter`·`InputBuffer` | IC-21d | 058(062 무대와 함께 AC-05·06 마무리) |
| P-04 | 조용한 부딪힘·밀기 | `InputMapper.IsSilentReject`, `BoardView` 몸짓 | IC-21d·g | 058 |
| P-05 | 바라보는 방향 | `BoardView.SetFacing` | IC-21g | 058 |
| P-06 | 대기 위상 | `BoardView.IdleCycle`·`IdlePhase`, `PixelSprite.FrameAt` | IC-20a, IC-21g | 058(위상·기본 대기), 060(`FrameAt` 필드) |
| P-07 | 카메라 따라가기 | `Gameplay/CameraRig`, `BoardView.SpriteCenter`, `UiZoom.BoardSafeArea` | IC-21g·h | 058 |
| P-08 | 타격 순간 | `EventPlayer.Impact`, `ClipPlanner` | IC-21c | 060 |
| P-09 | 하얀 번쩍임 | `BoardView.Flash` | IC-21g | 060 |
| P-10 | 공용 입자 | `Fx/ParticleSpec`·`ParticlePool` | IC-21b | 060 |
| P-11 | 화면 흔들림 | `Fx/ShakeState`, `CameraRig` | IC-21b·g | 060 |
| P-12 | 붉은 번쩍임·경고음 | `Fx/ScreenFlash` + `SoundBoard` | IC-21b·f | 060(피해), 062(보스), 064(성장·순간이동·부적) |
| P-13 | 떠오르는 글자 | `Fx/FloatingTextLayer`(모델·숫자)·`FloatingWordLayer`(낱말) | IC-21b | 060 |
| P-14 | HP 바 | `BoardView`(`SetMarkedIds` — 공격·조준 대상도) | IC-21g | 060 |
| P-15 | 기절 | `ClipPlanner`("faint"), `BoardView`, 생성 기절의 주저앉기 `SpriteBank.Squash`(AC-05의 대응) | IC-21c·g·n | 060 |
| P-16 | 광역 묶음 | `ClipPlanner` | IC-21c | 060 |
| P-17 | 정령 애니메이션 세트 | `BoardView.PlayCreatureClip`·`HoldCreatureClip`, Media 클립, 시전 대체 외곽선(`SpriteBank.OutlineOf` — 색 = 생물 자신의 속성, 고리·물들임·입자 = 기술 속성) | IC-20a, IC-21g·j, DS-33 | 060(재생), 063(그림), 073(`creature_clips_all`) |
| P-18 | 효과음 재생 규칙 | `SoundBoard` | IC-21f | 060 |
| P-19 | 로그 분류 색·" ×n" 합치기 | `UI/Hud`(`HudTexts.MergeLines` — 로그 줄 색 `LogCategory`, Runtime 안내 줄은 합치지 않음) | IC-21d(로그 줄 합치기)·h | 060 |
| P-20 | 층 이동 카드 | `UI/Screens/TransitionDirector` | IC-21i | 062(069 일러스트) |
| P-21 | 도착 팬 | `CameraRig`(`ArrivalPanK`) | IC-21g | 062 |
| P-22 | 배너 | `Fx/Banner`, `InputRouter` 3f, `WindowContext.ChoiceAllowed` | IC-21b·d·i | 062(058이 3f 틀·`ChoiceAllowed`) |
| P-23 | 패배 연출 | `TransitionDirector`("defeat"), `ResultScreen`, `HudAlpha` | IC-21h·i | 062 |
| P-24 | 보스 깨어남·2페이즈·격파 | 보스 클립 `ClipStarted`, `Banner`, `MusicDirector`, `ScreenFlash` | IC-21b·c·f·i | 062 |
| P-25 | 승리 화면 | `TransitionDirector`("victory"), 승리 화면 | IC-21i | 062(065 일러스트) |
| P-26 | 음악 전환 | `MusicCue`·`MusicDirector`, `SoundBoard.Prewarm` | IC-21f | 062 |
| P-27 | Esc 메뉴 나가기 | `EscMenuWindow` → `ScreenFlow`(페이더) | IC-21i | 062 |
| P-28 | 보스 바·알림 | `BossBarLayer`(끝 상태 = `Player.Finishing`; 보이는 HP = 재생된 HP — AD-86), `Banner.Notify` | IC-21b·c·i | 062, 068(보이는 HP) |
| P-29 | 상태 이상 표시 | `BoardView` 덧그림 | IC-21g | 064(065 그림) |
| P-30 | 감정 아이콘 | `BoardView`·`ClipPlanner` | IC-21c·g | 064 |
| P-31 | 투사체·빛줄기·던지기 | `ClipPlanner`("bolt"·"beam"·"throw"), `Fx` | IC-21c | 064(시간 표는 060) |
| P-32 | 텔레포트·배치·출현·소환·되살림·보내기 | `ClipPlanner`, `BoardView`, `ScreenFlash`(되살림·순간이동·지도 부적) | IC-21b·c | 064 |
| P-33 | 성장 연출 | `ClipPlanner`("recruit"·"evolve"·"levelup"), `ScreenFlash`(진화·영입), `Banner.Notify` | IC-21b·c | 064 |
| P-34 | 지형 사건 | `ClipPlanner`, `BoardView` | IC-21c·g | 064 |
| P-35 | 함정 | `BoardView` | IC-21g | 064(069 그림) |
| P-36 | 바닥 아이템 | `BoardView` | IC-21g | 064 |
| P-37 | 키 큰 풀 앞 잎 | `BoardView` — **줄마다의 Creature 띠**(`LeafOrder` = `Creature + 1 + y`, z −2): 줄 y의 잎은 줄 y와 그 위 줄(y가 작은 쪽)의 생물 앞, 아래 줄(y가 큰 쪽) 생물 뒤(판정 E-3·리뷰 066 R-9, 084 O-2 — Front 층이 아님). 걷는 생물은 `FeetRowOrder`로 줄이 바뀜(077) | IC-21g "생물 그리기 깊이와 줄" | 064(그림 대체), 066(조각·띠), 077(발 줄) |
| P-38 | 효과음 연결 | `SfxTable` | IC-21f | 064(061 소리) |
| P-39 | 보드 층 나누기 | `BoardLayers`, `BoardView` | IC-21g | 058(상수), 066 |
| P-40 | 격자선 없앰·격자 설정 | `BoardView.ShowGrid` | IC-21g·k | 064(속성), 066(그림) |
| P-41 | 벽 접촉 그림자 | `BoardView`(Decal 층) | IC-21g | 066 |
| P-42 | 부드러운 안개 | `BoardView`(Fog 층 점 텍스처, `FogAlphaAt`) | IC-21g | 066 |
| P-43 | 솟은 벽·문 | `Media/Autotile`, `BoardView` | IC-20a, DS-33 | 066(069 조각) |
| P-44 | 흐르는 물·물가·물결 | `BoardView`(Water 층) | IC-21g, DS-33 | 066 |
| P-45 | 지역 타일셋 | 데이터 + 쌍 동형 검사 | IC-20b, DS-33 | 064(검사), 069 |
| P-46 | 바닥 변형·장식 | `Autotile.CellHash`·`FloorVariant` | IC-20a | 066 |
| P-47 | 주변 입자 | `ParticlePool`(ambient, `sourceCell`·`FadeCell`·`AmbientSpawned` — 060이 만듦) | IC-21b | 066 |
| P-48 | 빛 헤일로 | `BoardView`(AboveFog 층) | IC-21g | 066 |
| P-49 | 생물 그림자·들어올림·정렬 | `BoardView`(CreatureShadow·Creature 띠 — 보스 `Item − 5`, 그림자 `Item − 6`; 덮개는 ActorZ 한 걸음 안의 지역 z, AD-89) | IC-21g | 066, 077·081(덮개 깊이) |
| P-50 | 정수 UI 줌 | `Systems/UiZoom`, `UiRoot.Zoom` | IC-21h | 058(함수), 067 |
| P-51 | 9-slice 크롬 | `UI/Kit/NineSlice`·`UiChrome`·`UiSkin` | IC-21h | 067(070 그림) |
| P-52 | 글꼴·크기 | `PixelFont`, `UiZoom.FontPx` | IC-21h | 067 |
| P-53 | 도구 막대·기술 칸·툴팁 | `UI/Hud` | IC-21h | 067 |
| P-54 | 파티 카드 | `UI/Hud` | IC-21h | 067 |
| P-55 | 상태 아이콘 | `UI/Hud` | IC-21h | 067 |
| P-56 | 가방 칸·줍기 비행 | `UI/Windows/BagWindow`, `UI/Hud` | IC-21h | 067 |
| P-57 | 태그·공격 대상 표시·태그 카메라 | 공격 대상 표시 `BoardView.SetTargetMarker`·Tab 카메라 `CameraRig.LookAt`/`ReturnToHero`(059), 태그 `UI/Hud`(067) — `Router.Target`·`Router.Resume` 읽기 | IC-21d·g·h | 059(표시·카메라·상태), 067(태그) |
| P-58 | "클릭하면" 줄 | `UI/Info/InfoPanel`·`ClickLine`(동작 글 = `InputMapper.ClickCommand`) | IC-21h·o | 067 |
| P-59 | 픽셀 커서 | `UI/Kit/CursorSprites` | IC-21h | 067(070 그림) |
| P-60 | HUD 배치·로그·무대 동안 HUD·클릭 넘김 | `UI/Hud`(P-60 표 식), `LogLayout`·`TextMeasure`, `UiItem.ClickThrough`, `HudAlpha` | IC-21h | 067(062 `HudAlpha` 값) |
| P-61 | 바쁨 표시 | `UI/Hud` — `Player.Blocking`·`Router.AutoPhase` | IC-21c·d·h | 067 |
| P-62 | UI 소리·누름 반응 | `UiRoot`(`PressSound`·`ShowPressed`)/`UiSkin` 누름 상태 + `Systems/UiSounds`(`UiItem.Sound`, 창 열림·닫힘 `PollWindows`) + `SoundBoard`(U 등급) | IC-21f·h·o | 064(소리), 067(그림) |
| P-63 | 움직이는 타이틀 | `UI/Screens/TitleScreen` | IC-21i | 068(070 그림) |
| P-64 | 두 단계 정령 고르기 | `UI/Screens/StarterScreen` | IC-21i | 068 |
| P-65 | 확대·둘러보기 | `CameraRig`(`StepZoom`·`Scale` 전환·`Pan`·`EndPan`·`Looking`·`ReturnToHero`·`CellAt`), `InputRouter` 3g(확대 — 프레임을 끝내지 않음)·3단계 앞 끌기(`DragThreshold`), `InputFrame.ClickCell` 문턱, `CursorSprites.Grabbing` | IC-21d·g | 068 |
| P-66 | 음악 계획 | 데이터 + `MusicDirector` | IC-20c, DS-34 | 060(해석), 062(재생), 061(곡) |
| P-67 | 키 설정 화면 | `UI/Menus/KeyBindWindow`, `KeyMap` | IC-21e·h | 067 |

055의 Core 항목: `Move(d, pickup)` 표면·프로필 설정 → IC-19 → 058, 밟아서 줍기·계단·다가가 공격·쉬기·멈춤 사유·문구·공격 대상 순서 → IC-19 → 059. 055의 Runtime 항목: (버퍼·창 키·런 종료 문·누르고 걷기·두 키 대각·조용한 거부·키 표·창/커서 키 경유·기술 키 버퍼) → IC-21d·e → 058, (클릭 규칙·Q·Tab·F4·조준 선호 대상·이어 가기 R·공격 대상 표시·Tab 카메라·알림 줄(거부·꽁꽁 동료·계단 안내)·가이드 키 채우기) → 059, (키 설정 화면·툴팁·태그·길게 누르기·"클릭하면" 줄) → 067, (확대·둘러보기, 074의 F4 대상 없음 거부 — AD-87) → 068, (카드·이야기·배너·선택 창 지연·패배·승리) → 062.
