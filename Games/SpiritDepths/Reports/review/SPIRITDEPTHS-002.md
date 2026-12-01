# 코드 리뷰: SPIRITDEPTHS-002 (Docs/tech 4종) — 재리뷰 (수정 1회차 후)

- 리뷰어: code-reviewer · 브랜치: claude/blissful-albattani-jbtdzm · base_commit: 3098ec7 · 이번 범위: `git diff 521fae4`(6ebb418 수정, 9a529cd, orchestrator 73fa721·e91f435)
- **결과: CHANGES_REQUESTED** (필수 4건: N-01~N-04)

## 이력
- **1차(521fae4)**: CHANGES_REQUESTED — 필수 M-01~M-14(이름 충돌 CS0118, Events→Map 의존, P03 상태 구성 수단 없음, 중간 폴더 .meta, 의존 없는 AC 배정, LastHeroTargetId 소유, 순간이동 리스너 중첩, Media 의존 모순, partial 설치 감지, PlayMode 시험 접점, 해상도 시험, UI Toolkit CI 경로), 경고 W-01~W-12.
- **2차(이번)**: M-01~M-14는 모두 해소(M-12는 일부만, 아래 W2-02). AD-11 개정(UI Toolkit → IMGUI)은 의도된 변경으로 받아들인다. 그러나 수정 과정에서 생긴 새 빈틈과 1차에서 놓친 빈틈 4건이 추측이나 컴파일 실패를 강요한다.

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-002` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (1/1, 문서 태스크라 코드 변경 없음) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 521fae4 --stat` | 구현자 커밋은 `Docs/tech/` 4개 문서와 자기 작업 파일만 수정. DECISIONS.md는 orchestrator 커밋 |

## M-01~M-14 해소 확인
| ID | 판정 | 근거 |
|---|---|---|
| M-01 | 해소 | `Core/State/`(`SpiritDepths.Core.State`), `MovementRules`·`GrowthRules`·`RecruitRules`. CONV §1.2 AD-20 규칙. `Core.World`·`GT/World`는 IC-07 l.586 설명문에만 남음 |
| M-02 | 해소 | `Tile`이 IC-01 `Util`(l.69-70), ARCH §2.1 Util 행, P01 AC |
| M-03 | 해소 | AD-21 `InternalsVisibleTo` 두 어셈블리(P01 `AssemblyInfo.cs`), IC-07 internal API 목록(`CreateBlank`·`AddCreature`…), CONV §1.4 |
| M-04 | 해소 | §14 머리말과 P02·P03·P13 범위의 파일 항목 `…/Rules.meta`·`…/Resources.meta`. check_scope `_match`에서 `path == entry`로 맞음 |
| M-05 | 해소 | F-001 AC-05(패배 부분 `_Part`)·F-004 AC-09를 P06 M1로 옮김. P06 의존 P05·P07 |
| M-06 | 해소 | `ScenarioBuilder.Spawning(n, a)`, `SetHp` 범위·의미, `SessionTestHooks.Remove` |
| M-07 | 해소 | F-009 AC-12 분할(P06/P09), F-011 AC-02 분할(P07 `_Part`/P09 전체), P14 의존에 P05 추가 |
| M-08 | 해소 | AD-27, P05 AC에 기록 규칙 시험 |
| M-09 | 해소 | AD-26 리스너 루프 중단·도착 칸 재처리, P09 시험 |
| M-10 | 해소 | AD-28 `Media → Content`(읽기 전용)가 ARCH·CONV·IC-17에서 일치 |
| M-11 | 해소 | `AppWiring.Install` 명시 호출 + `AppServices.MarkInstalled`/`InstalledModules`, `RuleSet.MarkInstalled`(AD-23). 단 Core `HostWiring`은 빠짐(N-04) |
| M-12 | 일부 | `AppOptions.ForTests`·`Boot`·`AttachHost`·`ProcessFrame`·에디터 저장 폴더(AD-24)는 정의됨. `InputFrame` 구성 수단이 없음(W2-02), 수명·Refresh 세부(W2-03·W2-04) |
| M-13 | 해소 | 순수 함수 `UiLayout.Hud(w, h)`를 다섯 크기(비 16:9 포함)에서 시험(AD-25) |
| M-14 | 해소(새 빈틈 발생) | AD-11 개정: IMGUI + `KoreanFont` + `ShotTour`(`check_shots.py --games-with-tour`가 `ShotTour.cs`로 게임을 고름 — 확인). 분할된 그리기에 스킨 접점이 없음(N-02) |

## 필수 수정 (CHANGES_REQUESTED 사유)

| ID | 위치 | 문제 | 영향 | 수정 |
|---|---|---|---|---|
| N-01 (high) [regression-05] | IC-14a l.1392 `IRunPersistence.DecodeRun` → `LoadResult`, l.1430 `GameHost.ContinueRun()` → `LoadResult`; IC-14b l.1453-1454 `LoadError`/`LoadResult`(`SpiritDepths.Core.Save`, P10); ARCH §2.1 Save → Session | Session(P04)의 공개 시그니처가 Save(P10, 여섯 작업 뒤)의 타입을 쓴다. Session → Save 의존은 금지이고 순환이다. 1차부터 있던 문제로 1차 리뷰가 놓쳤다 | P04는 자기 범위(`G/Core/Session/`) 안에서 계약대로 컴파일할 수 없다 | `LoadError`·`LoadResult`를 IC-14a(`SpiritDepths.Core.Session`, P04, `SaveSlotStatus` 옆)로 옮긴다. IC-14b `SaveCodec.Decode`는 그대로 그 타입을 돌려준다(Save → Session 허용). ARCH §8 l.246, DS l.405의 표기는 그대로 둬도 된다 |
| N-02 (medium) [resolution-01 = regression-03] | IC-18 l.1655 `UiItem.Style` "UiSkin 스타일 번호(P14)"; `UiRoot` l.1663-1676; `AppServices` l.1602-1617; ARCH §2.2 l.77(`UiSkin`은 P14 `UI/Kit/`) | 그리기가 두 작업으로 나뉘었는데 둘 사이에 계약이 없다. 유일한 `OnGUI`인 `UiRoot`(P12)는 `Style` 번호를 `GUIStyle`로 바꿔야 한다. 스타일 표 `UiSkin`은 P14 타입이다. 그런데 `UiRoot.Skin`도, `AppServices` 스킨 칸도, `AppWiring`의 스킨 단계도 없다. `GUI.skin`은 `OnGUI` 안에서만 바꿀 수 있다 | P12는 아직 없는 P14 타입을 참조할 수 없고, P14는 `Scripts/Systems/`를 수정할 수 없다. 누군가 접점을 만들어 내거나 계약 변경 요청으로 작업이 멈춘다 | IC-18에 P12 소유 접점을 정의한다. 예: `public interface IUiSkin { GUIStyle Get(UiItemKind kind, int style, Font font); }`와 `UiRoot.Skin { get; set; }`(null → 내장 `GUI.skin` 스타일, P12 기본). `ScreensInstall`(P14)이 `s.Ui.Skin = new UiSkin(...)`을 넣는다. GUIStyle·텍스처는 `OnGUI` 안에서 처음 만들거나 읽는다는 것과, 텍스처 파괴 책임(CONV §3)을 적는다. §14.2 P12·P14 행에도 반영한다 |
| N-03 (medium) [regression-06] | IC-13 l.1338 `SessionTestHooks.GiveExp`(P04, "R-012 규칙(동료 상한 포함)"); ARCH §4.1 l.135, §4.2 l.159·169(P04 턴 엔진의 "배우기 대기 큐 처리"); IC-10d l.1098-1100 `GrowthRules.GiveExp`·`ProcessLearnQueue`(P08); IC-08 l.783-801(성장 슬롯 없음) | P04의 두 동작이 P08의 성장 로직을 필요로 한다. 하나는 시험 훅 `Exp(파티원, n)`(레벨업·동료 상한·진화·배우기 큐)이고, 다른 하나는 매 행동 뒤 턴 엔진이 큐를 처리하는 단계다. 그런데 RuleSet에 성장 슬롯이 없다. CONV §1.2에 따라 앞 작업은 뒤 작업을 RuleSet으로만 부를 수 있다. P04 AC에는 "IC-13 표의 모든 표기 지원(각 표기 시험 1개 이상)"이 들어 있다 | P04는 R-012와 큐 처리를 Session에 다시 구현해 P08과 중복시키거나 슬롯을 지어내야 한다. `s.Testing.GiveExp`를 쓰는 P08의 F-007 시험은 P04가 어느 쪽을 골랐는지에 따라 달라진다 | IC-08에 `IGrowthRules Growth { get; set; }`(State, P03)를 추가한다. 멤버는 `GiveExp(World, Creature, int)`와 `ProcessLearnQueue(World)`이고, Null 기본값은 GiveExp가 `InvalidOperationException("growth not installed")`, 큐는 비어 있음/처리 안 함으로 정한다. P08 `GrowthInstall`이 이 슬롯을 채운다. `SessionTestHooks.GiveExp`와 턴 엔진은 `w.Rules.Growth`를 부른다고 적는다. P04 AC에는 "Exp 표기는 가짜 IGrowthRules로 호출 위임만 시험, R-012 결과는 P08"을 넣는다 |
| N-04 (medium) [regression-02] | CONV §1.3 l.26-27; IC-14a l.1442-1446 `HostWiring`; IC-08 l.807(Frozen 뒤 `MarkInstalled` → 예외), l.900 `CreateDefault` … → Freeze | AD-23 규칙은 `HostWiring` 설치에도 "첫 줄 `r.MarkInstalled`"를 요구한다. 하지만 `InstallPersistence(GameHost h)`·`InstallGuides(GameHost h)`에는 `RuleSet r`이 없고, `GameHost`에는 `MarkInstalled`·`InstalledModules`가 없다. `h.Rules.MarkInstalled`는 이미 동결된 RuleSet에 대해 예외를 던진다 | P10·P11은 규칙을 글자대로 따르면 실행 중 예외가 나고, 따르지 않으면 M-11과 같은 조용히 사라지는 partial이 남는다 | `GameHost`(IC-14a, P04)에 `IReadOnlyList<string> InstalledModules`와 `MarkInstalled(string)`을 추가하고, 이름(`persistence` P10, `guides` P11)과 각 작업의 시험을 정한다. 또는 CONV §1.3의 첫 줄 규칙을 RuleSetFactory·AppWiring으로 좁히고 HostWiring의 확인 방법(예: `new GameHost(...).Persistence is RunPersistence`)을 P10·P11 AC에 넣는다 |

## 경고 (같은 수정 회차에 함께 고치길 권장. 남기면 괄호 안 작업에 넘긴다)

| ID | 위치 | 문제 / 수정 |
|---|---|---|
| W2-01 (low, P04) [regression-01] | CONV §1.2 l.22 "Core의 다른 모듈은 `Testing`을 참조하면 안 된다" ↔ IC-09c l.996 `GameSession.Testing` → `SessionTestHooks`(IC-13 `SpiritDepths.Core.Testing`); ARCH §2.1 l.50, §3.1 l.94(Testing → Session) | 수정 회차에서 문장이 더 엄격해지면서 P04 자기 표면과 모순이 생겼다(Session → Testing, 순환). 같은 어셈블리라 컴파일은 된다. `SessionTestHooks`를 `SpiritDepths.Core.Session`(`Core/Session/`)에 두고 IC-13 머리를 고치거나, CONV §1.2·ARCH §2.1에 "Session은 `SessionTestHooks`만 참조" 예외를 적는다 |
| W2-02 (low, P12) [resolution-03] | IC-18 l.1639 `InputFrame { /* … GameKey … */ }` | 생성자·팩토리가 없고 `GameKey`가 정의되어 있지 않다. P15의 PlayMode 입력 AC(F-024 AC-01·07, F-022 AC-06, F-009 AC-15)는 P12가 만든 것에 기대게 된다. P14·P15는 P12 뒤에 직렬로 오므로 영향은 작다. F-024 키 표를 반영한 `enum GameKey`와 `InputFrame.Empty`·`Key(GameKey)`·`Click(Pos, bool right = false)`·`Wheel(int)`을 IC-18에 추가한다 |
| W2-03 (low, P12) [compile-unity-01 + resolution-04] | IC-18 l.1587-1588 `Current`("파괴되면 null"), l.1711 TearDown `Object.Destroy(GameApp.Current.gameObject)`; CONV §3 l.93 | (a) `Destroy`는 프레임 끝까지 미뤄진다. 그래서 TearDown 뒤 다음 시험의 `Boot`, 또는 Bootstrap 앱을 교체한 직후에 옛 앱의 `OnDestroy`가 새 `Current`를 null로 만들 수 있다. `OnDestroy`는 `if (Current == this) Current = null;`로 정하고, Boot는 새 앱을 `Current`에 넣은 뒤 옛 앱을 파괴한다고 적는다. (b) `using System; using UnityEngine;`가 함께 있으면 `Object`가 CS0104다(CONV §3이 직접 든 이름). `UnityEngine.Object.DestroyImmediate(...)`로 쓰거나 `GameApp.Shutdown()` 시험 도우미를 둔다 |
| W2-04 (low, P12) [compile-unity-02] | IC-18 l.1667 `UiRoot.Refresh`("ProcessFrame 끝에서"), `Boot`·`AttachHost` 설명 | `ForTests`는 자동 Update를 끈다. 그래서 `Boot`나 `AttachHost` 직후 `Find("btn-continue")`나 결과 7항목을 찾으면 Refresh 전이라 null이 나온다. `Boot`·`AttachHost`·`Click`이 끝에 `Ui.Refresh()`를 부른다고 적거나, PlayMode 규칙에 "Boot/AttachHost/Click 뒤 `ProcessFrame(default, 0f)`"를 넣는다 |
| W2-05 (low, P12) [compile-unity-03] | ARCH §8 l.243 ③; IC-18 l.1634; DS l.329 | 대비 경로 ③은 대상 파일을 지운 뒤 `.tmp`를 옮긴다. 그 사이에 멈추면 완전한 사본은 `.tmp` 하나뿐인데, 생성자가 그것을 무조건 지운다. 대상 파일을 지우지 말고 `.bak`으로 바꾼 뒤 옮기고, 생성자에서 대상이 없고 `.bak`이 있으면 복원한다. `UnauthorizedAccessException`을 잡을지 위로 올려 보낼지도 정한다(`File.Replace(tmp, dst, null)`의 netstandard2.1 컴파일은 사전 검토 scratch에서 확인됨) |
| W2-06 (low, P04/P10, 추가 발견) | IC-14a l.1419 `GameHost(…)` "프로필 읽기 + HostWiring 설치", `GameHost.Attach` | 순서가 정해져 있지 않다. 프로필 해석은 `Persistence.DecodeProfile`인데, HostWiring보다 먼저 읽으면 Null 영속성이 새 Profile을 돌려주고 저장된 기록이 무시된다. 또 `Attach`가 HostWiring을 설치하는지도 적혀 있지 않다. "HostWiring.Install → 프로필 읽기" 순서로 정하고, `Attach`도 설치하는지(PlayMode 결과 화면 시험이 기록을 쓰므로) 명시한다 |

1차 경고 W-01~W-12는 모두 반영됐다(W-02→AD-29, W-03→CONV §2 허용 목록, W-05·W-06→AD-20, W-08→§8 쓰기 순서(W2-05 참고), W-09→AD-22, W-10→§14.3 분할안, W-11·W-12→§14 표).

## 사전 검토 결과 처리
- 10건 모두 문서에서 다시 확인했고 사실이다. 기각한 항목은 없다.
- 병합: resolution-01 = regression-03 → N-02. compile-unity-01 + resolution-04 → W2-03.
- 심각도: regression-05(high, 컴파일 불가)는 필수 N-01. regression-02·03·06(medium, 다음 작업이 추측하거나 따를 수 없는 규칙)은 필수 N-02~N-04. 나머지 low는 경고로 두었다.
- 추가 발견: W2-06.

## 재리뷰 시 확인할 것
N-01~N-04 해소. 특히 다음을 본다.
- N-01: `LoadResult`를 옮긴 뒤 IC-14a·IC-14b·ARCH §2.1·P04/P10 행이 일치하는가.
- N-02: 스킨 접점이 P12 범위(`Scripts/Systems/`)에 있고, P14는 설치 파일에서만 넣는가.
- N-03: Null 성장 슬롯의 기본 동작과 P04/P08의 시험 배정.
- N-04: HostWiring 설치 확인 방법이 P10·P11 AC에 있는가.
경고 W2-01~W2-06은 이 회차에 함께 고치는 것을 권장한다(모두 한두 줄 수정).
