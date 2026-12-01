# 코드 리뷰: SPIRITDEPTHS-002 (Docs/tech 4종): 3차 재리뷰 (수정 2회차 후, 마지막 재시도)

- 리뷰어: code-reviewer
- 브랜치: claude/blissful-albattani-jbtdzm
- base_commit: 3098ec7
- 이번 범위: `git diff 5063c96 HEAD -- Games/SpiritDepths/Docs/tech/` (cb393f5 수정, 0cd440a, orchestrator 4ca8e0e·86f21ec)
- **결과: APPROVED_WITH_WARNINGS**: 필수 N-01~N-04가 모두 해소됐다. 남은 항목은 모두 경고이고, 아래 표에서 담당 구현 작업(P04·P10·P12·P14·P15)에 넘긴다.

## 이력
- **1차 (521fae4)**: CHANGES_REQUESTED. 필수 M-01~M-14, 경고 W-01~W-12.
- **2차 (5063c96)**: CHANGES_REQUESTED. M-01~M-14는 해소됐다(M-12는 일부). 새 필수 항목 N-01~N-04:
  - N-01: LoadResult를 Session으로 옮긴다.
  - N-02: UI 스킨 접점을 만든다.
  - N-03: RuleSet 성장 슬롯을 만든다.
  - N-04: HostWiring 설치 표시를 만든다.
  - 경고 W2-01~W2-06.
- **3차 (이번)**: N-01~N-04와 W2-01·03·04·06이 해소됐다. W2-02·W2-05는 해소됐지만 남은 빈틈이 있다(아래 경고).

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-002` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (1/1). 문서 작업이라 코드 변경은 없다 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 5063c96 HEAD --stat` | 구현자는 `Docs/tech/` 4개 문서와 자기 작업 파일만 수정했다. DECISIONS.md(AD-30~34)는 orchestrator 커밋이다 |

사전 검토의 scratch 컴파일(netstandard2.1/C# 9, UnityEngine 스텁)은 오류 0건이다. 확인한 모양:
- `LoadResult`(Session)와 Save의 반환 타입
- `IGrowthRules`, `GrowthSlot`, `GrowthInstall`
- `GameHost.MarkInstalled`와 `HostWiring` partial
- `GameKey`(44개, ulong에 들어감)와 `InputFrame`
- `IUiSkin`

이 결과는 문서 원문과 대조해 다시 확인했다.

## 필수 항목 해소 확인
| ID | 판정 | 근거 |
|---|---|---|
| N-01 | 해소 | IC-14a에 `LoadError`·`LoadResult`가 정의됐다(`Success`/`Failure` 팩토리 포함, `SpiritDepths.Core.Session`, P04). IC-14b의 정의는 지우고 `using SpiritDepths.Core.Session;`으로 바꿨다. ARCH §2.1 Session·Save 행, §3.1 `Save ─▶ Session`, AD-30, P04·P10 행, DS가 모두 일치한다. Session → Save 참조는 없다 |
| N-02 | 해소 | `IUiSkin`(P12, Systems)과 `UiRoot.Skin`이 정의됐다(null이면 내장 box/label/button에 Font를 입힌다. 교체할 때와 OnDestroy에서 `Release()`). `InstallScreens`가 `s.Ui.Skin = new UiSkin()`을 넣고, P14 `UI/Kit/`가 구현한다. CONV §3에 수명 규칙이 있다. 남은 빈틈은 fontSize의 출처다(W3-02) |
| N-03 | 해소 | `RuleSet.Growth`(`IGrowthRules`, P03)의 Null 동작은 GiveExp에서 `InvalidOperationException`을 던지고 큐 처리는 아무것도 하지 않는다. `GrowthSlot`(P08)은 위임만 한다. §4.1·§4.2의 턴 엔진과 `SessionTestHooks.GiveExp`는 이 슬롯만 부른다. 시험 배분은 P04가 가짜로 위임만 보고 P08이 실제 R-012를 본다. `CreateSessionOnly()`가 IC-08, CONV, AD-31, P04에서 일치한다 |
| N-04 | 해소 | `GameHost.InstalledModules`/`MarkInstalled`(중복이면 예외)가 생겼다. HostWiring 본문은 `h.MarkInstalled("persistence"/"guides")`다. CONV §1.3은 `h.Rules.MarkInstalled`를 금지한다. P10·P11의 구체 시험과 P11 완전성 시험(호스트 2개)이 있다 |
| W2-01 | 해소 | CONV §1.2, IC-13, IC-09c, ARCH §2.1·§3.1이 "`GameSession.Testing` 반환 타입 하나만 예외"로 일치한다. 문구 다듬기는 W3-07 |
| W2-02 | 해소 (빈틈 1) | `GameKey`와 `InputFrame` 생성자·팩토리가 생겼다. CONV §4와 IC-18 PlayMode 규칙이 이것을 쓴다. 숫자 줄이 Alpha4에서 끝난다(W3-01) |
| W2-03 | 해소 | `OnDestroy`는 `Current == this`일 때만 null로 만든다. Boot 순서는 비활성 → 새 Current → 옛 앱 Destroy이고, `GameApp.Shutdown()`이 생겼다. CONV §3에 `UnityEngine.Object.Destroy` 규칙이 있다. P12에 Boot 두 번 시험이 있다 |
| W2-04 | 해소 | Boot·AttachHost·Click은 끝에 `Ui.Refresh()`를 부른다. 다른 경로는 `ProcessFrame(InputFrame.Empty, 0f)`를 쓴다. IC-18, ARCH §9, CONV §4가 일치한다 |
| W2-05 | 해소 (빈틈 2) | 대상을 `.bak`으로 옮긴 뒤 교체하고, 생성자에서 복구한다. 예외 정책은 경고 한 번이다. ARCH, IC, DS, CONV가 일치한다. 남은 빈틈은 실패 경로 롤백(W3-04)과 CI에서 재현되지 않는 시험(W3-05)이다 |
| W2-06 | 해소 (빈틈 1) | 순서는 Install → DecodeProfile → Probe이고, `Attach`도 같다. Probe(null)의 결과가 정해져 있지 않다(W3-06) |

## 사전 검토 결과 처리
- 23건을 모두 문서 원문에서 다시 확인했다. 기각한 항목은 없다.
- A-N01~A-N04, A-W2-01~06, A-X01·A-X02, B-00은 "해소/일치" 확인이다. 위 표에 반영했다.
- 같은 문제는 합쳤다:
  - A-D1 = B-01 → W3-01
  - A-D2 = B-05 → W3-02
  - A-D4 = B-04 → W3-04
- 필수로 올리지 않은 이유: 남은 7건은 모두 컴파일 문제가 아니다. 또 각 수정이 한 줄로 정해져 있고 담당 작업이 자기 범위 안에서 할 수 있다(W3-01·W3-02는 정의 소유자 P12가 소비자 P14·P15보다 먼저 한다). 그래서 이 경고를 담당 작업의 수용 기준에 붙이면 구현자가 추측할 필요가 없다.
- F-026 확인: FEATURE_SPECS l.545 "번호 1~n, 숫자 키"이고, 이슬 메뉴는 인접 동료 2마리일 때 5항목이다. 그래서 W3-01은 사실이다.
- CI 확인: unity.yml l.119-125가 `unityci/editor:ubuntu-…` 컨테이너다. 그래서 W3-05는 사실이다.

## 넘기는 경고 (Orchestrator: 담당 작업의 수용 기준·메모에 붙일 것)

| ID | 담당 | 위치 | 문제 | 영향 | 수정 |
|---|---|---|---|---|---|
| W3-01 (medium) | **P12** (P15가 소비) | IC-18 `enum GameKey` `Alpha1..Alpha4` | F-026 행동 메뉴는 숫자 키 1~n으로 고르고, n은 5 이상일 수 있다(이슬과 인접 동료 2마리 → 5항목. 감정 선택 창은 미확인 종류 수만큼). `GameKey`는 P12 소유라 P15가 추가할 수 없다 | 계약 그대로면 P15는 5번 이상 항목의 숫자 선택을 구현할 수 없다 | P12가 `Alpha5..Alpha9`를 추가한다(총 49개, ulong 안). 주석은 "숫자 줄 = 메뉴·선택 창 번호 1~9"로 쓴다. 그래도 10번 이상 항목은 방향키+Enter·클릭으로만 고른다 |
| W3-02 (medium) | **P12** (P14 맞춤) | IC-18 `IUiSkin.Get(…, int fontSize)`, `UiItem`(크기 필드 없음), `UiLayout.Scale`(P14), ARCH §9 "글자 크기 = round(기준 × 배율)", `KoreanFont.TryCreate(int size)` | `UiRoot`(P12)가 넘길 fontSize의 출처가 없다. "기준" 크기 값이 정의되지 않았고, 배율 함수는 P14 소유다 | P12와 P14가 서로 다른 크기를 추측한다. 화면 모양만 달라지는 문제다 | P12가 `UiRoot`에 기준 크기 상수(예: 16)를 두고 `round(16 × max(0.75, min(w/1280, h/720)))`를 `ScreenSize`로 직접 계산해 넘긴다(Systems는 UI를 참조하지 않으므로 식을 복제한다). P14 `UiSkin`은 그 값을 기준으로 스타일마다 배수만 적용한다. 같은 값을 `KoreanFont.TryCreate`에도 쓴다 |
| W3-03 (medium) | **P12** (P14·P15는 따르기만) | CONV §1.3·AD-33 "앞 작업의 시험은 설치 결과를 단언하지 않는다"가 Core에만 적혀 있음. P12 행: `UiRoot.Skin`(null → 내장), 임시 진입 | P12 PlayMode 시험이 `Ui.Skin == null`, "Boot → 임시 진입(`screen-game`)", `AppServices.InstalledModules` 전체를 단언하면 P14의 `ScreensInstall`이 들어오는 순간 깨진다. P14·P15는 `GP/BootstrapTests.cs`·`GP/Systems/`를 고칠 수 없다 | 다른 작업 범위에 깨진 시험이 남는다 | P12 시험은 AppWiring 설치 결과를 단언하지 않는다. null 스킨 경로는 `Skin = null`을 명시로 넣은 UiRoot로 시험한다. 임시 진입은 `!Services.InstalledModules.Contains("screens")`일 때만 단언한다(아니면 `Assert.Ignore`). Runtime 전체 목록 단언은 P15만 한다 |
| W3-04 (low) | **P12** | ARCH §8 ③ "쓰기는 포기(이전 파일 그대로)", IC-18 FileSaveStore, `ISaveStore.DeleteRun` | ③에서 `Move(대상→bak)`이 성공하고 `Move(tmp→대상)`이 실패하면 이전 저장은 `.bak`에만 남는다. 그 세션 동안 `ReadRun`은 null이고 `HasRun`은 false다. 그래서 새 런이 포기 기록을 건너뛴다. 또 `DeleteRun`이 `.bak`을 지우지 않으면 다음 시작 때 지운 저장이 되살아난다 | 드문 입출력 실패 경로에서 저장이 잠깐 사라지거나 되살아난다 | ③ 뒤쪽 단계가 실패하면 경고 전에 `Move(bak→대상)`로 되돌린다. `DeleteRun`/`DeleteProfile`은 `<이름>.json.bak`도 지운다. 두 경우를 임시 폴더 시험에 넣는다 |
| W3-05 (medium) | **P12** | P12 행 AC "읽기 전용 파일에 쓰기 → 예외 없이 경고" | CI는 Linux 컨테이너(root)다. 거기서는 `File.Replace`/`File.Move`(rename)가 대상의 읽기 전용 속성을 무시하므로 실패가 일어나지 않는다(사전 검토 scratch에서 재현) | 경고를 기대하는 시험은 CI에서 실패하고, 기대하지 않는 시험은 아무것도 확인하지 않는다 | 실패는 모든 플랫폼과 root에서 재현되게 만든다. 대상 경로(`<root>/run.json`)에 **폴더**를 만들어 두면 쓰기(`File.Move` → IOException)와 읽기(UnauthorizedAccessException)가 모두 실패한다. 또는 FileSaveStore 안에 internal 파일 연산 접점을 둔다. 읽기 전용 파일 경우는 버리거나 Windows 전용으로 둔다 |
| W3-06 (low) | **P10** (P04는 순서만) | IC-14a `IRunPersistence.Probe` ("Null: 언제나 None"만 있음), `GameHost` 생성자 `Probe(store.ReadRun())` | 저장이 없거나 FileSaveStore가 읽기 오류를 흡수하면 `ReadRun()`은 null이다. 그런데 `RunPersistence.Probe(null)`의 결과가 정해져 있지 않다 | P10이 null에서 예외를 던지거나 Incompatible을 돌려주면, 저장이 없는 호스트가 "이어할 수 없는 저장"으로 보인다 | 모든 구현에서 `Probe(null 또는 빈 문자열)`은 `SaveSlotStatus.None`이다. P10 시험에 넣는다(빈 `MemorySaveStore`로 만든 호스트의 `SaveStatus == None`) |
| W3-07 (low) | **P04** | CONV §1.2 l.22, IC-13 "Session 코드는 그 밖의 `Testing` 타입·멤버를 쓰지 않는다" | `GameSession`은 훅 객체를 만들어야 한다(`new SessionTestHooks(this)`). 글자 그대로 읽으면 금지된 멤버 사용이다 | 문구 문제다. 구현에는 영향이 없다 | 예외에 "생성자 `internal SessionTestHooks(GameSession)` 호출 포함"이 들어간 것으로 보고 구현한다 |
| W3-08 (medium) | **P12** (P14·P15가 이름을 붙임) | IC-18 `UiRoot.Click` 주석 "OnGUI의 GUI.Button은 이름만 기억 → 다음 ProcessFrame에서 Click(name)", `UiItem.Name` "장식이면 null" | 실제 마우스 클릭은 이름으로만 실행된다. 그래서 Name이 null인 Button은 동작하지 않는다. 보이는 Button 이름이 겹치면 위 레이어 것만 실행된다. 이름 표에는 메뉴 항목·선택 후보·[보내기]/[취소] 같은 선택지 버튼 이름이 없다. 배치 모드 CI는 OnGUI를 부르지 않으므로 시험으로 잡히지 않는다 | 이름 없는 버튼이나 겹치는 버튼의 마우스 클릭이 조용히 깨진 채 출시될 수 있다 | P12가 OnGUI에서 이름 대신 눌린 `UiItem` 참조를 기억하고, 다음 ProcessFrame에서 그 항목이 아직 `Items`에 있으면 OnClick을 실행한다(`Click(name)`은 시험 입구로 남긴다). 이름 방식을 유지한다면 `Refresh`가 Button의 null 이름이나 보이는 항목 사이의 중복 이름을 경고하고, P14·P15는 모든 Button에 고유 이름(`<창>-opt-<i>`)을 붙인다 |

## 결론
P04·P10·P12·P14·P15는 위 경고를 수용 기준에 넣고 시작하면 추측 없이 진행할 수 있다. 이 문서 작업(verification: review만)은 COMPLETED로 넘긴다.
