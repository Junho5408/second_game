# SpiritDepths 코딩 규칙

> 담당: architect · 기준 태스크: SPIRITDEPTHS-002. 구조는 `ARCHITECTURE.md`, 시그니처는 `INTERFACE_CONTRACTS.md`(IC-xx), 자료 형식은 `DATA_STRUCTURE.md`(DS-xx).
> 리뷰(code-reviewer)는 이 문서를 체크리스트로 쓴다.

## 1. Core (`Assets/Game/Core/`)

### 1.1 언어·API

- C# 9, **netstandard2.1 범위만**(`Core.Build/`가 이 기준으로 컴파일한다). 금지: `record`, `init`, `Random.Shared`, `System.Text.Json`, `Span` 기반 새 API, `System.Threading`(Thread·Task·async·lock·Parallel), `unsafe`.
- `using UnityEngine` 금지(asmdef `noEngineReferences`). 파일 입출력(`System.IO.File` 등) 금지 — Core는 문자열만 받고 돌려준다(`IContentSource`, `ISaveStore`).
- `Nullable` 비활성. null을 돌려주거나 받는 멤버는 XML 문서 주석에 "없으면 null"을 적는다.
- 파일 하나에 public 타입 하나, 파일명 = 타입명. 예외: (1) `Events/`는 주제별로 이벤트 클래스를 묶은 파일 허용(`CombatEvents.cs` 등), (2) 한 타입에만 쓰는 작은 enum은 그 타입 파일에 둘 수 있다, (3) 설치 파일(§1.3).

### 1.2 네임스페이스와 의존

- 네임스페이스 = 폴더: `SpiritDepths.Core.Util`, `.Json`, `.Content`, `.Commands`, `.Events`, `.Map`, `.World`, `.Rules.Stats`, `.Rules.Movement`, `.Session`, `.Testing`, `.Rules.Combat`, `.Rules.Status`, `.Rules.Moves`, `.Ai`, `.Gen`, `.Rules.Growth`, `.Rules.Recruit`, `.Rules.Inventory`, `.Rules.Items`, `.Rules.Survival`, `.Rules.Traps`, `.Rules.Boss`, `.Save`, `.Query`, `.Guides`, `.Bot`, `.Media`. 루트 `SpiritDepths.Core`는 `GameInfo`만.
- `using`은 ARCHITECTURE §2.1 "의존" 열에 있는 것만. 역방향·순환 금지. 앞 작업 모듈이 뒤 작업 모듈을 부를 때는 `RuleSet`(IC-08)만 쓴다.
- `Media`는 다른 Core 모듈을 참조하지 않고, 다른 Core 모듈도 `Media`를 참조하지 않는다(Runtime만 씀).
- `Testing`은 시험 전용이지만 Core 어셈블리에 들어간다(내부 상태를 만들어야 하므로). 규칙 코드가 `Testing`을 참조하면 안 된다.

### 1.3 설치 파일 (유일한 네임스페이스 예외)

- 모듈은 자기 폴더의 `<모듈>Install.cs` 하나에서 `RuleSetFactory`(또는 `HostWiring`)의 partial 메서드를 구현해 자기를 끼운다(IC-08, IC-14). 이 파일만 `namespace SpiritDepths.Core.Session`을 쓴다.
- 설치 파일에는 그 메서드 하나만 있고, 본문은 자기 모듈 객체를 만들어 넣는 것뿐(로직 금지).
- Runtime도 같은 방식: `AppWiring`의 partial을 P14·P15가 각자 폴더의 설치 파일에서 구현(`namespace SpiritDepths.Runtime.Systems`).

### 1.4 상태와 변경

- **정적 가변 상태 금지**: `static` 필드는 `const` 또는 `static readonly` + 불변 값(읽기 전용 컬렉션)만. 캐시가 필요하면 `World` 인스턴스 필드(재사용 버퍼 포함).
- 모든 게임 상태는 `World`에 있다. 행동 클래스(`IAiBrain`, `IMoveEffect`, `IItemEffect`, `IStatusBehaviour`, `IRoomPainter`, `IBossScript`, 리스너, 명령 처리기)는 **상태 없음** — 필드는 생성자에서 받은 불변 값만.
- `World` 계열 타입의 공개 setter 금지(`{ get; internal set; }`). Runtime·시험은 읽기만 한다. 시험의 상태 설정은 `ScenarioBuilder`·`SessionTestHooks`로만.
- 새 상태 필드가 필요하면 계약 변경(IC-07 + DS-20 + `WorldJson` + `WorldDecoder`를 함께). 모듈이 자기만의 숨은 상태를 만들지 않는다(세이브에서 빠지므로).
- 명령: `Validate`는 상태를 바꾸지 않는다. 모든 검사를 통과한 뒤에만 `Execute`. 거부 시 지문(`Fingerprint`)·시각이 그대로여야 한다(R-029). 규칙 위반을 예외로 알리지 않는다.
- 프로그래머 오류(잘못된 인자, 설치 안 된 모듈, 시험 굴림 범위 밖)는 `ArgumentException`/`ArgumentOutOfRangeException`/`InvalidOperationException`.

### 1.5 결정성 (R-001, ARCHITECTURE §6)

- 굴림은 `World.Progress`(진행), 층 생성 시 받은 `RngStream`(생성), 런 준비 흐름에서만. 규칙 코드에서 `System.Random`·`DateTime`·`Stopwatch`·`Environment.TickCount`·`Guid` 금지.
- 굴림을 **어느 흐름에서, 어떤 순서로** 쓰는지는 규칙 문서 그대로(R-008 굴림 소비 규칙, R-017, R-025 (y, x) 순). 판정에 쓰지 않는 굴림을 추가하지 않는다(시험의 `Roll` 순서가 깨짐).
- `Dictionary`/`HashSet`의 열거 순서에 결과를 기대지 않는다. 순서가 필요한 목록은 Id 순·(y, x) 순·정의 순서로 만든다. 정렬은 안정 정렬(LINQ `OrderBy`/`ThenBy` 또는 보조 키를 넣은 `Sort`).
- 균등 선택은 결정적 순서의 후보 목록을 만든 뒤 `Pick`/`Below`. 동률 처리 규칙(방향 고정 순서, d², 파티 순서, 생성 순)을 코드 주석에 규칙 ID와 함께 적는다.

### 1.6 수치

- 규칙 계산은 **정수만**(AD-15). `float`·`double` 금지. 예외: `GameTime.FromDouble`·`AsDouble`(시험·표시), `Media`(합성은 `float` 허용).
- 내림은 음이 아닌 정수 나눗셈 또는 `IntMath`. 곱셈 먼저, 나눗셈 나중(`v * pct / 100`). 피해 분자는 `long`.
- 시각은 `GameTime`(0.25 단위 정수)만. 비용은 `RuleCosts`(Session의 상수: Move/Attack/UseMove/Wait/PickUp/UseItem/Throw/Drop/Equip 4, Search 8, 시각 0 명령 0).
- 밸런스·공식 상수는 `db.Balance.Get("…")`(DS-14)·콘텐츠 정의에서 읽는다. 규칙 코드에 숫자 리터럴 금지(0·1, 배열 인덱스, `RuleCosts`·`RuleOrder` 상수 제외).

### 1.7 문자열·문구

- 한국어 문구는 `Session/Texts`(로그·거부 사유·사인 형식)와 콘텐츠 JSON(이름·설명·가이드)에만. IP 원칙: 상성 문구는 "상성 유리!"·"상성 불리…"만.
- 비교는 `StringComparison.Ordinal`, 숫자 서식은 `CultureInfo.InvariantCulture`.

### 1.8 이벤트

- 상태를 바꾼 **뒤** 이벤트를 낸다. 값 필드는 "그 뒤 값"(`HpAfter` 등). 상태 변화 없이 내는 이벤트는 `CommandRejected`·`LogLine`·`AutoStopped`·`VisionChanged`뿐.
- 이벤트 클래스·필드 순서는 계약(IC-05). 새 사건 종류가 필요하면 계약 변경 요청.
- Runtime이 필요로 하는 연출 정보(범위 칸, 비행 경로)는 이벤트에 실어 보낸다 — Runtime이 규칙을 다시 계산하지 않게.

### 1.9 성능 (ARCHITECTURE §11)

- 턴 루프·AI·시야·경로 같은 뜨거운 경로에서 LINQ·람다 캡처 할당·박싱·문자열 결합 금지. 재사용 버퍼는 `World`가 가진다.
- 시야는 캐시(위치·`Grid.Version`이 바뀔 때만 다시 계산). 야생의 "보인다"는 파티원 시야로 판정(AD-14).

## 2. Core 시험 (`Assets/Game/Tests/EditMode/Core/`)

- NUnit, `UnityEngine` 금지(dotnet과 Unity EditMode 양쪽에서 컴파일·실행). 네임스페이스 `SpiritDepths.Tests.<폴더>`(예: `SpiritDepths.Tests.Rules.Combat`).
- 폴더 = 작업 소유(ARCHITECTURE §14): `GT/<Core 모듈 경로>/`, 데이터 전사 `GT/ContentData/`(P02)·`GT/MediaData/`(P13), 공용 도우미 `GT/Support/`(P01), QA `GT/Qa/`.
- **이름에 명세 ID**: `F004_AC01_BumpHitsClodpupForSix`, `R020_RetryRestoresGenState`, `IC01_Pcg32Vector`. AC 하나 = 시험 하나(값 표는 `[TestCase]`). AC 문장 일부만 검증하면 이름에 `_Part`를 붙이고 주석에 빠진 부분과 맡은 작업을 적는다(C-01).
- 구성은 `ScenarioBuilder`(IC-13 표기 대응표 그대로), 콘텐츠는 `TestContent.Db`. 시험 안에서 콘텐츠를 고치지 않는다(필요하면 인라인 JSON으로 별도 `ContentDb`).
- **굴림 고정**: AC가 의존하는 모든 진행 흐름 d100·V는 `Roll(...)`로 지정한다. 지정하지 않은 굴림 결과에 기대는 단언 금지(시드 기반 [Sim]·`NewRun` AC 제외).
- **거부 시험**: 거부 사유 + 명령 전후 `Fingerprint()` 같음 + 시각 같음.
- 기대값은 명세의 숫자를 리터럴로 쓴다(코드로 다시 계산해 비교하지 않는다). 명세에 없는 세부값을 쓸 때는 계산 근거를 주석에.
- C-03: 그을음 시험 대상은 불 속성이 아닌 종. C-07: F-007 AC-14 셋째 문장은 리뷰 구성 그대로.
- **[Sim] 시험**: 파일 이름 `…SimTests.cs`, 파일 전체를 `#if !UNITY_5_3_OR_NEWER … #endif`로 감싸고 `[Category("Sim")]`. 같은 기능의 1~3 시드짜리 가벼운 시험은 감싸지 않은 파일에 둔다. 시드 범위는 AC 그대로. 병렬(`Parallel.For`)은 [Sim] 시험 코드에서만 허용하고 결과는 **시드 순서**로 모아 집계. 측정값은 `TestContext.WriteLine`으로 남긴다.
- 실패하는 시험을 `[Ignore]`·조건 완화로 숨기지 않는다(AGENTS §11). 아직 없는 모듈에 기대는 AC는 그 모듈 작업이 쓴다(ARCHITECTURE §14 배정표).
- 시험 도우미는 각 폴더 안의 `internal static` 클래스. `GT/Support/`의 공용 도우미는 P01 소유(다른 작업은 추가 요청).
- 파일 입출력은 `TestContent`(디스크의 콘텐츠·아트·소리 JSON 읽기)에서만.

## 3. Runtime (`Assets/Game/Scripts/`)

- 네임스페이스 = 폴더: `SpiritDepths.Runtime`(Bootstrap), `.Systems`, `.Gameplay`, `.UI`(`UI/*` 하위 폴더 모두 `SpiritDepths.Runtime.UI`). asmdef는 `Scripts/SpiritDepths.Runtime.asmdef` 하나(추가 금지).
- **규칙은 Core에만.** Runtime은 입력 읽기, 명령 만들기(`InputMapper`), 이벤트 재생, 그리기, 소리. Core 상태를 바꾸는 길은 `GameHost`의 공개 메서드(`NewRun`·`ContinueRun`·`Submit`·`Continue`·`StopAuto`·`SaveNow`·설정)뿐.
- 연출 시간·트윈·애니메이션 콜백에서 Core를 부르지 않는다(자동 행동의 `Continue`는 `GameApp`이 재생이 끝난 뒤 다음 프레임에 부름). 연출이 어떻게 되든 규칙 결과는 같다.
- **`Update`는 `GameApp` 하나.** 다른 컴포넌트는 `Tick(float dt)`/`Refresh()`를 공개하고 `GameApp`이 정한 순서로 부른다. `Time.deltaTime`을 읽는 곳은 `GameApp.Update` 한 곳.
- 정적 상태: `GameApp.Current`(시험 접근점)만 허용. 그 밖 static 가변 필드 금지.
- 씬·프리팹 YAML 금지. 오브젝트는 코드로 만든다. `Bootstrap.cs`는 템플릿에 `GameApp` 붙이는 한 줄만 추가(P12).
- 입력: 레거시 Input Manager만, 읽는 곳은 `InputReader` 하나(`InputFrame`으로 넘김). `com.unity.inputsystem` 쓰지 않음.
- UI: **UI Toolkit, 코드로 구성**. 요소 `name`은 IC-18 표(시험이 찾음). 문자열은 이벤트 재생·`Refresh` 때 갱신하고 매 프레임 다시 만들지 않는다. IMGUI(`OnGUI`) 금지.
- `Physics`·`Physics2D`·Collider·Rigidbody 금지. 칸 ↔ 화면 변환은 `BoardView` 한 곳.
- `Resources.Load`는 `ContentBoot`·`SpriteBank`·`SoundBoard`에서만. 만든 `Texture2D`·`Sprite`·`AudioClip`·`PanelSettings`는 만든 컴포넌트가 `OnDestroy`에서 `Destroy`.
- 소리: `AudioSource`는 `SoundBoard`만 만든다. 소리 실패(장치 없음·합성 예외)는 조용히 무음으로(경고 한 번).
- 로그: 정상 경로에서 `Debug.LogError`/`LogException` 금지(PlayMode 시험이 실패함). 대체 경로(글꼴·그림 없음)는 경고 한 번.
- Unity 객체 null 검사는 `!= null`(가짜 null). public 프로퍼티는 진짜 null로 정규화.

## 4. PlayMode 시험 (`Assets/Game/Tests/PlayMode/`)

- 네임스페이스 `SpiritDepths.Tests.PlayMode.<폴더>`. 입력은 `GameApp.Current.ProcessFrame(InputFrame)`로 넣고, 연출은 `EventPlayer.FinishAll()`로 건너뛴다(실시간 대기 최소화).
- 화면 배치 시험(F-024 AC-02)은 요소의 `worldBound`가 화면 안이고 서로 겹치지 않음을 검사한다(1920×1080, 1280×720).
- 게임 상태 단언은 Core `World`에서 읽는다(화면 픽셀로 규칙을 확인하지 않음).

## 5. 콘텐츠 자료 (content-designer)

- 형식은 DS-0~DS-16(규칙 데이터), DS-30~DS-32(그림·소리). 숫자는 CONTENT_SPECS 그대로 — 다르게 보이면 고치지 말고 보고(기획 수정은 game-designer).
- 바이너리 그림·소리 파일 커밋 금지(코드 생성 원칙). 외부 에셋·외부 음원 금지. 다른 작품과 닮은 이름·디자인 금지(GAME_DESIGN IP 원칙).
- 새 파일·폴더는 `python3 studio/scripts/gen_meta.py <경로>`. 기존 `.meta`의 GUID를 고치거나 복사하지 않는다.

## 6. 공통

- 커밋: 구현 `<ID>: …`, 리뷰 `review(<ID>): …`, QA `qa(<ID>): …`, Orchestrator `orchestrator: …`(AGENTS §7). 보고 전에 `python3 studio/scripts/check_scope.py SpiritDepths <ID>`, Core 변경은 `bash studio/scripts/verify_core.sh SpiritDepths`, Unity 파일 변경은 `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity`.
- 공개 표면(IC-xx)을 바꿔야 하면 구현하지 말고 계약 변경을 요청한다(INTERFACE_CONTRACTS 끝 절).
- `GameInfo.Version`은 세이브의 `gameVersion`에 들어간다(형식 버전과 별개, 바꿔도 세이브 호환에 영향 없음).
