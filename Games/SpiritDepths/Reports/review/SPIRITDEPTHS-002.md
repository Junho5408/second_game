# 코드 리뷰: SPIRITDEPTHS-002 (Docs/tech 4종) — 1차 리뷰

- 리뷰어: code-reviewer · 브랜치: claude/blissful-albattani-jbtdzm · base_commit: 3098ec7 · 대상: `git diff 3098ec7`(55d2560, da8dd45 + orchestrator 5f4006a의 DECISIONS)
- **결과: CHANGES_REQUESTED**

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-002` | OK |
| `git diff 3098ec7 --stat` | 구현자 커밋은 `Docs/tech/` 4개 문서와 자기 작업 파일만 수정. DECISIONS.md는 orchestrator 커밋 |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (1/1). 문서 태스크라 코드 변경 없음 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

## 총평
수용 기준 5개(모듈 구성·루프·이벤트·의존, C# 시그니처 수준 계약, JSON 스키마·세이브 형식, 코딩 규약, 작업 분해)는 형식상 모두 갖췄고 분량과 세부 수준도 높다. 그러나 체크리스트 9번(다음 작업이 추측 없이 구현·시험할 수 있는가)에서 막힌다.
(1) 계약대로 쓰면 **컴파일되지 않는** 이름 설계가 있다(`World` 네임스페이스와 타입, Events→Map).
(2) P03의 시험은 계약상 상태를 만들 수 없다.
(3) 폴더 .meta가 어느 범위에도 들어가지 않아 check_scope나 check_meta 중 하나가 반드시 실패한다.
(4) 작업에 배정된 AC 중 의존 작업이 없어서 실행할 수 없는 것이 여럿 있다.
(5) Runtime/PlayMode 쪽에 시험 접점과 감지 메커니즘이 정의되어 있지 않다.

사전 검토 결과 37건은 문서·코드·스크립트에서 하나씩 다시 확인했다. 아래에 서로 같은 문제는 묶었다. 기각한 항목은 없고, 심각도만 일부 조정했다(마지막 절).
직접 재확인한 것: IC-07 `World`가 `SpiritDepths.Core.World`에 있음(l.575·581), IC-05 l.452 `TileChangedEvent(Tile)`과 IC-06 l.503 `enum Tile`(Map, P03), IC-13 ScenarioBuilder·SessionTestHooks 전체 표면, IC-17 l.1505 `MediaValidator(…, ContentDb)`와 ARCH l.65·101 및 CONV §1.2의 Media 의존 금지, IC-18 l.1531-1535 `AppWiring`, check_scope `_match`(l.24-28), 현재 폴더 구조(`Core/Rules`, `Data/Resources`, `Art/Resources`, `Audio/Resources`가 없음), unity.yml `screenshots` 조건(l.165, ShotTour가 있는 게임만), Sandbox `ScoreView.cs` l.14의 IMGUI 선택 사유, verify_core.sh l.23(`--filter` 없음).

## 필수 수정 (CHANGES_REQUESTED 사유)

| ID | 위치 | 문제 | 영향 | 수정 |
|---|---|---|---|---|
| M-01 | CONV §1.2(네임스페이스 = 폴더, `.World`), §2(`SpiritDepths.Tests.<폴더>`); IC-07 l.581 `class World`; IC-09b l.926 `Movement`; IC-10d l.1061 `Growth`; IC-10e l.1076 `Recruit` [csharp-unity-01, studio-plan-01] | 타입 이름이 자기를 담은 네임스페이스의 마지막 마디와 같다. C# 이름 찾기는 파일 맨 위 `using`보다 둘러싼 네임스페이스의 멤버를 먼저 본다. 그래서 `SpiritDepths.Core.*`(또는 `.Rules.*`) 안에서 쓴 `World`, `Movement`, `Growth`, `Recruit`는 네임스페이스로 해석되어 CS0118/CS0234가 난다. 시험 네임스페이스 `SpiritDepths.Tests.World` 등도 같은 문제를 일으킨다 | P03 이후 거의 모든 Core 파일과 시험이 계약에 적힌 그대로(`World w`, `Growth.GiveExp`, `Movement.Teleport`) 쓰면 첫 컴파일에서 실패한다 | 폴더와 네임스페이스를 `Core/State/`(`SpiritDepths.Core.State`)로 바꾸고, 규칙 클래스를 `MovementRules`·`GrowthRules`·`RecruitRules`로 바꾼다(기존 `InventoryRules` 등과 같은 꼴). 시험 네임스페이스도 맞춘다. CONV에 "어떤 타입 이름도 `SpiritDepths.Core.*`·`SpiritDepths.Tests.*`의 네임스페이스 마디와 같으면 안 됨" 규칙을 넣는다. §2.1과 §14 범위(`G/Core/World/`, `GT/World/`)도 함께 갱신 |
| M-02 | IC-05 l.452 `TileChangedEvent(Pos Cell, Tile NewTile)`; IC-06 l.503 `enum Tile`(Map, P03); ARCH §2.1/§3.1(Events → Util·Commands만); §14.2 P01("모든 이벤트 클래스 존재") [csharp-unity-02] | P01은 `Tile`이 필요한 이벤트를 만들어야 하는데, `Tile`은 P03의 Map에 있고 Events → Map 의존은 허용되지 않는다 | P01은 자기 범위 안에서 `Events/`를 컴파일할 수 없다 | `Tile`(필요하면 `Tiles`도)을 P01 범위인 `Core/Util/` 등으로 옮기거나, 이벤트 필드를 코드 값(byte)으로 바꾼다. IC-05·IC-06·§2.1·P01 범위를 일치시킨다 |
| M-03 | IC-07(공개 생성자 없음, 변경자 internal); CONV §1.4 l.32; §14.2 P03 수용 기준; `Core.Tests`와 `SpiritDepths.Tests.EditMode`가 서로 다른 어셈블리 [csharp-unity-06, studio-plan-02] | P03은 `Bag` 쌓기, 바닥 더미, `StatOverride`·수정자 단계, "필드마다 값을 바꾸면 `WorldJson` 문자열이 바뀜"을 시험해야 한다. 그런데 시험 어셈블리에서 World를 만들거나 바꿀 공개 수단이 없고, 허용된 경로(ScenarioBuilder)는 P04에서야 생긴다. `InternalsVisibleTo`는 어디에도 계획되어 있지 않다 | P03을 명세대로 완료할 수 없다. 공개 setter를 추가하면 규약 위반이 된다 | 방법을 하나 정한다. (a) `Core/AssemblyInfo.cs`(P01 범위)에 `InternalsVisibleTo("Core.Tests")`와 `("SpiritDepths.Tests.EditMode")`를 두고, CONV §1.4에 시험의 internal 사용 예외를 적는다. P03이 제공할 최소 internal 생성 API(`internal World(...)`, `AddCreature` 등)도 명시한다. 또는 (b) 해당 AC를 P04로 옮긴다 |
| M-04 | §14 머리("새 파일·폴더의 .meta는 각 범위에 포함"); P03 `G/Core/Rules/Stats/`·`GT/Rules/Stats/`, P02 `G/Data/Resources/Content/`, P13 `G/Art/Resources/Art/`·`G/Audio/Resources/Audio/` [studio-plan-03] | 중간 폴더 `Core/Rules`, `Tests/EditMode/Core/Rules`, `Data/Resources`, `Art/Resources`, `Audio/Resources`가 아직 없다. 이들의 `.meta`는 check_scope `_match`상 어느 범위와도 맞지 않는다 | 구현자는 둘 중 하나로 실패한다. meta를 커밋하면 check_scope가 실패해 COMPLETED가 막히고, 빼면 check_meta와 CI가 실패한다 | 각 작업 범위에 정확한 부모 meta 경로를 추가한다(P03: `G/Core/Rules.meta`, `GT/Rules.meta`, P02: `G/Data/Resources.meta`, P13: `G/Art/Resources.meta`, `G/Audio/Resources.meta`). 또는 Orchestrator가 미리 만든다고 §14에 적는다 |
| M-05 | §14.2 P05 M1 l.349(F-001 AC-05 패배 부분, F-004 AC-09); §3.2 "AI 없음 → 야생은 기다리기"; IC-08 l.877(`InstallAi`는 P06) [coverage-01, studio-plan-04] | 야생이 자기 차례에 공격해야 하는 AC가 P05에 배정되어 있다. 야생 두뇌는 P06에서 들어오고, `CreateDefault()`는 동결되며, SessionTestHooks에는 행동을 강제하는 훅이 없다 | F-001 AC-05(주인공 Wait → 흙강아지 공격 → 패배·사인)는 P05에서 실행할 수 없다. F-004 AC-09는 `MoveUse.Execute`를 직접 불러 우회할 수 있지만 AC가 서술한 흐름과 다르다 | F-001 AC-05(패배 부분)와 F-004 AC-09를 P06 M1로 옮긴다. 또는 P04가 소유하는 `SessionTestHooks.ForceAction(...)`이나 시험용 두뇌를 IC-13에 추가하고 P05 행에 그것을 쓴다고 적는다 |
| M-06 | IC-13 ScenarioBuilder(`Respawn(bool)`만 있음); IC-07 FloorState(`SpawnDeck`, `InitialWildCount`, `ArrivalTime`); P07 M3 F-012 AC-04·05 [coverage-04] | 초기 4·생존 3·도착 시각 0, 도착 시각 12.5 같은 재출현 상태를 시험 API로 구성할 방법이 없다. `Room + Respawn(true)`이 어떤 덱·초기 수·도착 시각을 쓰는지도 정의되어 있지 않고, `SetHp(id, 0)`의 결과(제거되는가)도 정의되어 있지 않다 | P07 개발자가 추측하거나 작업 도중 계약 변경을 요청해야 한다(Testing은 P04 범위) | IC-13에 `ScenarioBuilder.Spawning(int initialWilds, double arrivalTime)`(덱은 `Floor(n)`·`Starter`에서)을 추가하거나, Respawn(true)의 기본값을 명시한다. 또 `SessionTestHooks.Remove(id)`를 추가하거나 `SetHp(id,0)`의 의미를 정의한다 |
| M-07 | §14.2 P06 M2 "F-009 AC-01~14"(AC-12 후반 "숨은 함정은 밟으면 발동"); §14.2 P07 M1 F-011 AC-02(처치·드롭·아이템 사용을 다르게 하는 부분); §14.2 P14 의존 "P12"인데 F-001 AC-11(결과 화면) [coverage-02, coverage-03, studio-plan-08, coverage-07, studio-plan-09] | 각 AC가 필요로 하는 기능이 의존 작업에 없다. 함정 발동은 P09 TrapTriggerListener, 처치·드롭·아이템은 P05·P08·P09, 런 종료는 P05 `ResolveFaint` 또는 P09 빛 죽음에 있다 | 해당 작업에서 AC를 정직하게 통과시킬 수 없다(AGENTS §11) | F-009 AC-12를 나눈다(드러난 함정 회피는 P06, 숨은 함정 발동은 P09 M3). F-011 AC-02를 나눈다(시각·이동 변화는 P07, 처치·드롭·아이템 변화는 P09 또는 P11에 `_Part`로). P14에 P05 의존을 추가하거나 F-001 AC-11을 P15로 옮긴다 |
| M-08 | IC-07 l.598 `LastHeroTargetId`; IC-10a `MoveUse.Execute`; IC-15 Targeting [coverage-06] | `LastHeroTargetId`를 누가 언제 쓰는지, 그리고 bolt·beam·burst·self일 때 무슨 값을 쓰는지 정의되어 있지 않다. 이 값을 읽는 P11은 Rules/Combat을 수정할 수 없다 | F-022 AC-02가 소유자 없는 동작에 의존한다. P05와 P11이 서로 다르게 추측할 수 있다 | IC-10a에 "주인공이 쓴 `MoveUse.Execute`가 설정"한다고 적고, 기술 모양별 값과 대상 생물이 사라졌을 때 지우는지를 정의한다. P05 시험 항목에도 추가한다 |
| M-09 | IC-09b l.931 `Teleport`(리스너 호출), l.937 처리 순서; IC-10g 함정·수동 발견 리스너; R-025 "순간이동이면 도착 칸에서" [coverage-08] | 순간이동 함정은 리스너 루프 안에서 Teleport를 부르고, Teleport는 리스너를 다시 실행한다. 중첩 실행이 끝난 뒤 바깥 루프(샘터·수동 발견)가 계속되는지, 수동 발견이 `to`와 `c.Pos` 중 어느 것을 기준으로 하는지 정의되어 있지 않다 | 원래 칸 주변에서 d100을 굴리거나 두 번 굴리게 된다. R-025를 어기고 진행 흐름의 굴림 순서(결정성)가 달라진다 | IC-09b에 "리스너 뒤 생물 위치가 `to`가 아니면 바깥 루프를 중단"(또는 텔레포트를 루프 뒤로 미룸)이라고 명시한다. P09 시험을 추가한다 |
| M-10 | ARCH §2.1 l.65·101, CONV §1.2 "Media는 다른 Core 모듈을 참조하지 않고" ↔ IC-17 l.1505 `MediaValidator.Validate(…, ContentDb content)` [studio-plan-06] | 문서끼리 모순된다 | P12는 어느 문서를 따르든 다른 문서를 위반하게 된다. P13의 "모든 콘텐츠 ID에 그림 있음"이 이 검증기에 걸려 있다 | `Media → Content`(읽기 전용)를 허용하거나, 인자를 ID 목록(`IReadOnlyCollection<string>` 등)으로 바꾼다 |
| M-11 | IC-18 l.1531-1535 `AppWiring`; §14.3 l.368 [csharp-unity-05, studio-plan-07] | 구현이 없는 `partial void`는 호출까지 컴파일 때 지워진다. 그래서 P12는 InstallScreens가 실행됐는지 알 수 없다. 호출 진입점(`AppWiring.Install`)도, `AppContext`에 둘 신호도 없다 | P12와 P14가 임시 진입과 타이틀 전환 메커니즘을 각자 만들어야 한다("P12 파일 수정 없이"라는 요구를 지킬 수 없다) | `internal static void Install(AppContext ctx)`를 추가하고, `AppContext.ScreensInstalled`(또는 `ref bool installed` 인자)를 둔다. GameApp은 신호가 false일 때만 임시 진입을 실행한다고 명시한다 |
| M-12 | IC-18 `GameApp`/`AppContext`; ARCH §9 세이브(`FileSaveStore`, persistentDataPath); Bootstrap `AfterSceneLoad` [csharp-unity-09, studio-plan-05] | PlayMode 시험이 저장소를 바꾸거나, 세션·호스트를 주입하거나, 앱을 초기화할 접점이 없다. P14·P15는 `Scripts/Systems/`를 수정할 수 없다 | 결과 화면, 가방, 보스 막대, 이어할 수 없는 저장(F-019 AC-06·07), 이어하기 버튼 같은 PlayMode AC를 결정적으로 구성할 수 없다. 시험끼리 실제 저장 파일을 공유하게 된다 | IC-18에 P12 소유 접점을 정의한다. 예: `GameApp.UseStore(ISaveStore)`(또는 부팅 전 팩토리), `AttachHost(GameHost)`/`LoadSession`, `ResetForTest()`. 그리고 "PlayMode 시험은 실제 저장 폴더를 건드리지 않음"을 규칙으로 둔다 |
| M-13 | CONV §4 l.101(worldBound 1920×1080·1280×720); ARCH §9 `ScaleWithScreenSize` 높이 맞춤; P14 F-024 AC-02 [csharp-unity-08, studio-plan-11] | batchmode Editor에서 두 해상도를 만드는 방법이 정의되어 있지 않다(`Screen.SetResolution`은 효과가 없다). 또 높이 맞춤 16:9에서는 두 해상도 모두 같은 1280×720 논리 배치가 된다 | P14가 시험 기법을 추측해야 하고, 결과 시험이 아무것도 증명하지 못할 수 있다 | IC-18이나 CONV §4에 방법을 정한다. `PanelSettings.targetTexture`에 지정 크기 RenderTexture를 쓰고 1프레임을 기다리는 방식, 또는 Origami처럼 순수 함수 `HudLayout.Compute(w,h)`로 시험하는 방식. 실제로 구별되는 해상도도 포함한다(예: 비 16:9 또는 최소 크기) |
| M-14 | ARCH §9 l.250(빈 `ThemeStyleSheet`, 런타임 `CreateInstance` PanelSettings, `Font → FontDefinition`, "기본 글꼴"); AD-11; unity.yml `screenshots`(ShotTour가 있는 게임만) [csharp-unity-03, csharp-unity-04] | 코드로만 만든 UI Toolkit이 Windows 플레이어에서 그려지는지 CI로 확인할 경로가 없다. SpiritDepths에는 ShotTour가 없으므로 AD-11의 탈출 조건("CI 플레이어에서 글자를 못 그리면")은 결코 발동하지 않는다. 빈 테마에서는 기본 컨트롤의 모양과 "기본 글꼴"이 정의되어 있지 않다. 스튜디오 선례(Sandbox ScoreView l.14)는 바로 이 이유로 IMGUI를 택했다 | 배포 빌드의 UI가 비어 있어도 모든 관문을 통과할 수 있다. P14는 글꼴 API와 대체 글꼴을 추측해야 한다 | P14 전에 architect 결정을 추가한다. 예: Editor 빌드 스크립트가 PanelSettings와 기본 테마(`unity-theme://default`)를 `Resources/UI/`에 생성하고 Runtime이 `Resources.Load`로 읽는다. 플레이어 실행 경로(최소 ShotTour 또는 스모크)를 소유 작업과 함께 정한다. 글꼴은 `FontAsset.CreateFontAsset(family, style)` → `FontDefinition.FromSDFFont`, 대체는 `LegacyRuntime.ttf` 같은 식으로 호출 수준까지 명시한다. 정할 수 없으면 Windows 플레이어 UI를 "검증 불가"로 표기하고 IMGUI 대체를 열어 둔다 |

## 경고 (다음 수정 때 같이 고치길 권장)

| ID | 위치 | 문제 / 수정 |
|---|---|---|
| W-01 | IC-12 `GenPreview` l.1210-1213 [coverage-05] | 반환값이 `FloorState`뿐이라 생성 야생을 볼 수 없다. `FromNewRun` + `BuildWithoutStart`로 우회할 수 있으나(Id 순서 initial → nest → vault) 문서에 없다. 반환값에 야생 목록을 포함하거나 우회 방법을 명시한다 |
| W-02 | DS-5 l.162 `revival_lamp {hpPct:50}` ↔ DS-14 l.293 `reviveHpPct`; IC-03 l.281 "DS-15 키" [coverage-09] | 같은 값이 두 곳에 있다. 하나로 줄이거나 DS-16 동등 검사를 추가하고, LampReviver가 읽을 출처를 정한다. 주석은 DS-14로 고친다 |
| W-03 | CONV §2; Core.Tests(net8.0, NUnit 3.14) ↔ Unity(NUnit 3.5, netstandard) [csharp-unity-07] | 시험 코드 API 허용 목록(NUnit 3.5, netstandard2.1, `Assert.Multiple` 금지 등)을 명시한다. M1 마감 작업(P05·P07)에 `unity-compile`을 고려한다 |
| W-04 | IC-02 `JsonValue`(정수·tenths만); DS-32 소수 값; CONV §1.7 [csharp-unity-10] | `AsDouble`(InvariantCulture, NaN/Inf 거부)을 추가하고, §1.7에 파싱도 InvariantCulture라고 적는다 |
| W-05 | IC-18 `AppContext`; IC-06 `Grid` [csharp-unity-11] | `System.AppContext`, `UnityEngine.Grid`와 CS0104 모호성이 생긴다. 이름을 바꾸거나 별칭 규칙을 둔다 |
| W-06 | IC-02 `JsonValue.Array/String/Object…`; IC-13 `ScenarioBuilder.Bag/Floor` [csharp-unity-12] | 클래스 안에서 같은 이름의 타입이 가려진다(CS0119). 팩토리 이름을 `FromArray` 등으로 바꾸거나 완전 한정 이름 규칙을 둔다 |
| W-07 | IC-07 l.701 `DeckDraws`, `RoomDecks`/`TrapDecks`, `Profile.WinsByStarter`; DS-20 l.370·382 [csharp-unity-13] | 사전 계열 직렬화 순서를 명시한다(키 서수 정렬 또는 정의 순서) |
| W-08 | ARCH §8 l.238 `FileSaveStore` 바꿔치기 [csharp-unity-16] | netstandard2.1에는 `File.Move(…, overwrite)`가 없다. tmp → `File.Replace`(대상이 있을 때) 또는 `File.Move` 순서와 남은 `.tmp` 처리를 명시한다 |
| W-09 | ARCH §10·§11, CONV §2 [Sim]; verify_core.sh l.23(필터 없음) [studio-plan-10] | Sim이 평소 검증에 섞여 최대 8분이 걸린다. `[Explicit]`이나 환경 변수로 분리하고, REVIEW 전에 돌릴 명령을 명시한다 |
| W-10 | §14.2 P09(약 58 AC)·P05(약 50 AC) [studio-plan-12] | 직렬 분할안을 미리 적는다(P09a Items / P09b Survival+Traps 등. 폴더가 이미 나뉘어 있어 범위가 겹치지 않는다) |
| W-11 | §14.3 l.366 P06 메모 ↔ P06 의존 "P05, P07" [studio-plan-13] | 의존 관계상 P06은 P07이 끝나기 전에 시작될 수 없다. 메모를 지우거나 의존을 조정한다 |
| W-12 | §14.2 P13 verify `unity-editmode` ↔ §14.3 l.369 규칙 [studio-plan-15] | P13은 Runtime 작업도 마감 작업도 아니다. 항목을 빼거나 PlayMode 로드 시험으로 대체한다 |

## 사전 검토 결과 처리
- 37건 모두 다시 확인했고 사실이다. 같은 문제끼리 병합했다: csharp-unity-01 = studio-plan-01 → M-01, csharp-unity-06 = studio-plan-02 → M-03, coverage-01 = studio-plan-04 → M-05, coverage-02·03·07 + studio-plan-08·09 → M-07, csharp-unity-05 = studio-plan-07 → M-11, csharp-unity-09 = studio-plan-05 → M-12, csharp-unity-08 = studio-plan-11 → M-13, csharp-unity-03·04 → M-14.
- 심각도 조정: coverage-05는 low(우회 경로가 있음) → 경고. csharp-unity-04(글꼴)는 단독으로는 medium이지만 M-14와 같은 결정에 속해 필수에 묶었다. coverage-02·03, studio-plan-08·09(medium)는 "AC를 의존 작업 없이 통과시킬 수 없음"이 추측과 미완료 보고를 강요하므로 필수(M-07)로 올렸다. csharp-unity-10은 low로 유지했다.
- 추가 발견 없음. 참고: CONV §1.2의 "Testing은 Core 어셈블리에 들어간다(내부 상태를 만들어야 하므로)"는 P04에는 해결책이 되지만 P03(M-03)에는 적용되지 않는다.

## 재리뷰 시 확인할 것
M-01~M-14의 해소. 특히 다음을 본다. M-01은 바뀐 이름이 IC 전체·§2.1·§14 범위·CONV 목록에 일관되게 반영됐는가. M-04는 범위 문자열이 check_scope `_match` 규칙으로 실제 통과하는가. M-05·M-07은 옮긴 AC가 받는 작업의 의존 관계와 맞는가.
