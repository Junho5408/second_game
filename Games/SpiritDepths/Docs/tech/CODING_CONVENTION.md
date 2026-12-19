# SpiritDepths 코딩 규칙

> 담당: architect · 기준 태스크: SPIRITDEPTHS-002. 구조는 `ARCHITECTURE.md`, 시그니처는 `INTERFACE_CONTRACTS.md`(IC-xx), 자료 형식은 `DATA_STRUCTURE.md`(DS-xx).
> 리뷰(code-reviewer)는 이 문서를 체크리스트로 쓴다.
> **계약 동기화 5(SPIRITDEPTHS-032)**: §1.4 정적 배열·시험 전용 훅·위치 변경 규칙(리뷰 027 W-03·W-04·W-06, 리뷰 031), §1.9 칸별 색인, §3 `GameHost` 공개 메서드 목록·UI 관례(게이지·모달 아래 HUD·창 소유, AD-45)를 코드에 맞췄다. fix 1(리뷰 032 F-3·F-4): §3 가이드 메서드 추가, §1.4 훅 주석 알려진 위반 표시.
> **계약 동기화 6(SPIRITDEPTHS-036)**: §1.4 알려진 위반 삭제(SPIRITDEPTHS-033이 고침)·033 시험 훅·지형 변경 규칙(AD-50), §1.9 막힌 칸 스냅숏 예외(AD-50), §2 W-03에 `Assert.GreaterOrEqual`·`LessOrEqual`(AD-51).
> **계약 동기화 7(SPIRITDEPTHS-039)**: §1.4 믿을 수 없는 입력(저장 파일) 처리 규칙(P10, AD-54), §2 W-03 "목록에 없는 것은 금지"와 `Assert.IsInstanceOf` 대체(리뷰 037 W-5 — SPIRITDEPTHS-038이 고침).
> **계약 동기화 8(SPIRITDEPTHS-042)**: §1.4 믿을 수 없는 입력 규칙에 "디코드된 저장도 바로 시작하지 않는다"(AD-57)와 "복원 중 규칙 실행 금지의 유일한 예외"를, §2에 Sim 시험의 분류별 시간 예산(AD-59)을 더했다.
> **계약 동기화 9(SPIRITDEPTHS-046)**: §3 이미 있는 Runtime 이름이 `UnityEngine` 이름과 부딪힐 때의 별칭 규칙(`CursorMode`, 빌드 보고 017 BUG-1, CI 47705269419)과 금지 이름 목록 확장, UI 관례에 화면 버튼의 모달 게이팅(AD-65)·아이콘 그림(`UiItem.Sprite`, AD-62), Unity 객체에 `??`·`?.` 금지(리뷰 046 W-6), §4 PlayMode 시험의 선제 별칭(리뷰 017 W4-2).
> **계약 동기화 12(SPIRITDEPTHS-057)**: §2에 dotnet 전용 Sim 실행 세트 도우미 예외(SPIRITDEPTHS-051, DECISIONS 2026-12-12), §3에 연출 층 규칙(연출 시계·연출 무작위·`Fx` 네임스페이스·풀·설정 적용 한 길·키 표·조용한 거부), §4에 픽셀 단언 규칙(CPU 합성 — 그래픽 장치 없는 CI), §5에 세트 규칙·파일 소유(DS-33). **1회차 수정(리뷰 057)**: §3에 음악 다시 맞춤 예외(W-10), 입력 판정·`OnSubmitted`·창 키·알림 줄·곡 합성·`UiZoom` 규칙, §4에 P-60 배치 시험.
> **계약 동기화 15(SPIRITDEPTHS-091)**: §3에 보드 프레임 할당 보증과 그 캐시·풀·무효화 키(085·088·089), 남은 알려진 할당(물 위 벽 물방울).

## 1. Core (`Assets/Game/Core/`)

### 1.1 언어·API

- C# 9, **netstandard2.1 범위만**(`Core.Build/`가 이 기준으로 컴파일한다). 금지: `record`, `init`, `Random.Shared`, `System.Text.Json`, `Span` 기반 새 API, `System.Threading`(Thread·Task·async·lock·Parallel), `unsafe`.
- `using UnityEngine` 금지(asmdef `noEngineReferences`). 파일 입출력(`System.IO.File` 등) 금지 — Core는 문자열만 받고 돌려준다(`IContentSource`, `ISaveStore`).
- `Nullable` 비활성. null을 돌려주거나 받는 멤버는 XML 문서 주석에 "없으면 null"을 적는다.
- 파일 하나에 public 타입 하나, 파일명 = 타입명. 예외: (1) `Events/`는 주제별로 이벤트 클래스를 묶은 파일 허용(`CombatEvents.cs` 등), (2) 한 타입에만 쓰는 작은 enum은 그 타입 파일에 둘 수 있다, (3) 설치 파일(§1.3).

### 1.2 네임스페이스와 의존

- 네임스페이스 = 폴더: `SpiritDepths.Core.Util`, `.Json`, `.Content`, `.Commands`, `.Events`, `.Map`, `.State`, `.Rules.Stats`, `.Rules.Movement`, `.Session`, `.Testing`, `.Rules.Combat`, `.Rules.Status`, `.Rules.Moves`, `.Ai`, `.Gen`, `.Rules.Growth`, `.Rules.Recruit`, `.Rules.Inventory`, `.Rules.Items`, `.Rules.Survival`, `.Rules.Traps`, `.Rules.Boss`, `.Save`, `.Query`, `.Guides`, `.Bot`, `.Media`. 루트 `SpiritDepths.Core`는 `GameInfo`만.
- `using`은 ARCHITECTURE §2.1 "의존" 열에 있는 것만. 역방향·순환 금지. 앞 작업 모듈이 뒤 작업 모듈을 부를 때는 `RuleSet`(IC-08)만 쓴다.
- **이름 충돌 금지(AD-20)**: 어떤 타입 이름도 `SpiritDepths.Core.*`·`SpiritDepths.Tests.*`·`SpiritDepths.Runtime.*`의 네임스페이스 마디(ARCHITECTURE §2.1 목록 — 예: `State`, `Movement`, `Growth`, `Recruit`, `Status`, `Items`, `Testing`)와 같으면 안 된다(C#은 맨 위 `using`보다 둘러싼 네임스페이스의 하위 네임스페이스를 먼저 찾음 → CS0118/CS0234). 규칙 정적 클래스는 `…Rules`로 끝낸다. 새 폴더를 만들 때도 그 이름의 타입이 없는지 확인한다.
- 클래스 멤버 이름이 같은 이름의 타입을 가리면(예: `ScenarioBuilder.Bag(…)` 안에서 상태 타입 `Bag`) 그 파일은 `using BagState = SpiritDepths.Core.State.Bag;` 같은 별칭을 쓴다. `System.Array`·`String`·`Object`를 가리는 멤버 이름은 만들지 않는다(`JsonValue.MakeArray`…, CS0119).
- `Media`는 Util·Json·Content(읽기 전용)만 참조하고, 어떤 Core 모듈도 `Media`를 참조하지 않는다(Runtime만 씀, AD-28).
- `Testing`은 시험 전용이지만 Core 어셈블리에 들어간다(내부 상태를 만들어야 하므로). Core의 다른 모듈은 `Testing`을 참조하면 안 된다. **유일한 예외**: `GameSession.Testing` 속성의 반환 타입 `SessionTestHooks`(IC-09c·IC-13, W2-01) — Session 코드는 그 밖의 `Testing` 타입·멤버를 쓰지 않고, 훅 자료는 Testing 밖(`RngStream`·`GameSession` internal)에 둔다. Runtime에서는 `ShotTour` 장면 구성(설치 파일의 `ShotPose.Prepare`)에서만 쓸 수 있다(결과 화면 장면을 고정 구성으로 만들기 위해, IC-18).

### 1.3 설치 파일 (유일한 네임스페이스 예외)

- 모듈은 자기 폴더의 `<모듈>Install.cs` 하나에서 `RuleSetFactory`(또는 `HostWiring`)의 partial 메서드를 구현해 자기를 끼운다(IC-08, IC-14). 이 파일만 `namespace SpiritDepths.Core.Session`을 쓴다.
- 설치 파일에는 그 메서드 하나만 있고, 본문은 **첫 줄 설치 표시** + 자기 모듈 객체를 만들어 넣는 것뿐(로직 금지). 설치 표시는 그 partial이 받는 객체에 한다(AD-23·AD-33 — 구현 없는 partial은 조용히 사라지므로):
  - `RuleSetFactory.InstallX(RuleSet r)` → `r.MarkInstalled("<모듈>")`(IC-08 이름 표). 시험: `RuleSetFactory.CreateDefault().InstalledModules`에 자기 이름.
  - `HostWiring.InstallX(GameHost h)` → `h.MarkInstalled("persistence"|"guides")`(IC-14a — `h.Rules`는 이미 동결돼 있으므로 `h.Rules.MarkInstalled`는 쓰지 않는다). 시험: `new GameHost(db, new MemorySaveStore()).InstalledModules`에 자기 이름.
- 앞 작업의 시험은 설치 결과(슬롯이 Null인지, `InstalledModules` 전체)를 단언하지 않는다 — 뒤 작업이 설치하면 바뀐다. 가짜 구현이 필요하면 `RuleSet.CreateBare()`·`RuleSetFactory.CreateSessionOnly()`에 넣고 `Freeze()`(IC-08).
- Runtime도 같은 방식: `AppWiring`의 partial을 P14·P15가 각자 폴더의 설치 파일에서 구현(`namespace SpiritDepths.Runtime.Systems`), 첫 줄 `s.MarkInstalled("screens"|"windows")`. 호출은 `GameApp.Boot`의 `AppWiring.Install(services)` 한 곳(IC-18).

### 1.4 상태와 변경

- **정적 가변 상태 금지**: `static` 필드는 `const` 또는 `static readonly` + 불변 값(읽기 전용 컬렉션)만. 캐시가 필요하면 `World` 인스턴스 필드(재사용 버퍼 포함).
  - **`static readonly` 배열 금지**(리뷰 027 W-03 → SPIRITDEPTHS-031): 배열은 `readonly`여도 원소를 바꿀 수 있다. 표는 `IReadOnlyList<T>`(`Array.AsReadOnly`·`ReadOnlyCollection`)로 공개하거나, 뜨거운 경로에서 배열 인덱싱이 필요하면 **인스턴스** `private readonly T[]`를 생성자에서 한 번 만든다(`DistanceField`의 방향 오프셋). `static ReadOnlySpan<int> X => new int[] {…}`는 쓰지 않는다 — netstandard2.1/Mono에서는 byte·sbyte·bool 리터럴만 할당 없이 최적화되고 int는 읽을 때마다 할당한다.
- **시험 전용 internal 훅**(SPIRITDEPTHS-031): 이름은 `…ForTests`로 끝내고(`World.CreatureIndexActiveForTests`·`CreatureIndexHitsForTests`, `DistanceField.GenerationForTests`·`JumpGenerationKeepingMarksForTests`·`TerrainSnapshotCurrentForTests`·`BlockedSnapshotGenerationForTests`), 상태가 아니다 — 저장·`WorldJson`·지문에 넣지 않고 규칙 코드는 읽지 않는다. 운영 경로 비용은 정수 증가 하나 정도까지(넘침은 `unchecked`, 시험은 증분만 비교). 훅 문서 주석은 실제 거부 조건과 같게 쓴다.
- **지형은 `TileGrid.SetTile`로만 바꾼다**(AD-50): `SetTile`이 `Version`을 올리고, 시야 캐시와 `DistanceField` 지형 스냅숏(돌아다님 후보·야생 걸음 BFS)이 (격자 객체, `Version`)으로 무효화를 판단한다. `TileGrid`에 새 변경 멤버를 만들면 반드시 `Version`을 올린다. 층 전체를 바꿀 때는 새 `TileGrid` 객체를 만든다(참조가 달라 따로 무효화됨).
- **위치는 `Creature.Pos` setter로만 바꾼다**(AD-43): setter가 `World.OnCreatureMoved`로 칸별 생물 색인·시야를 고친다. 생물은 `AddCreature`로만 넣고 `RemoveCreature`로만 뺀다. `Creature`의 위치 필드를 직접 쓰거나 생성 뒤 목록을 우회하는 코드는 색인을 깨뜨린다(P07·P08·P09 순간이동·P10 복원 포함).
- 모든 게임 상태는 `World`에 있다. 행동 클래스(`IAiBrain`, `IMoveEffect`, `IItemEffect`, `IStatusBehaviour`, `IRoomPainter`, `IBossScript`, 리스너, 명령 처리기)는 **상태 없음** — 필드는 생성자에서 받은 불변 값만.
- `World` 계열 타입의 공개 setter 금지(`{ get; internal set; }`). Runtime은 읽기만 한다.
- **시험의 상태 설정(AD-21)**: 기본은 `ScenarioBuilder`·`SessionTestHooks`(공개). 예외: `Core/AssemblyInfo.cs`의 `InternalsVisibleTo("Core.Tests")`·`("SpiritDepths.Tests.EditMode")` 덕분에 **이 두 시험 어셈블리**는 internal 생성·변경 API(IC-07 목록: `World.CreateBlank`, `SetFloor`, `AddCreature`, `internal set` 등)를 쓸 수 있다. 쓰는 곳은 `ScenarioBuilder`보다 먼저 오는 작업(P01·P03)의 시험과, 공개 구성 API로 만들 수 없는 상태를 시험하는 경우뿐이다(이유를 주석에). PlayMode 시험·Runtime에는 internal 접근이 없다. 시험을 위해 공개 setter를 추가하지 않는다.
- 새 상태 필드가 필요하면 계약 변경(IC-07 + DS-20 + `WorldJson` + `WorldDecoder`를 함께). 모듈이 자기만의 숨은 상태를 만들지 않는다(세이브에서 빠지므로).
- 명령: `Validate`는 상태를 바꾸지 않는다. 모든 검사를 통과한 뒤에만 `Execute`. 거부 시 지문(`Fingerprint`)·시각이 그대로여야 한다(R-029). 규칙 위반을 예외로 알리지 않는다.
- 프로그래머 오류(잘못된 인자, 설치 안 된 모듈, 시험 굴림 범위 밖)는 `ArgumentException`/`ArgumentOutOfRangeException`/`InvalidOperationException`.
- **믿을 수 없는 입력(저장 파일)은 예외가 아니라 결과로 끝낸다(AD-54, P10)**: 디코더는 모양·ID·월드 불변식 오류를 모두 `FormatException`으로 모아 `LoadResult.Failure(Corrupt)`로 돌리고, 프로필 디코더는 실패하지 않고 새 `Profile`을 돌린다. 크기를 선언하는 값은 **할당 전에** 상한·일관성을 확인한다(큰 선언으로 메모리를 다 쓰지 않게). 호스트(`GameHost`)는 불러오기 경로의 남은 예외를 모두 잡아 `Corrupt`로 바꾼다 — 이 `catch (Exception)`은 불러오기 경로에만 허용되고, 규칙·턴 코드에서 예외를 삼키지 않는다.
  - **디코드된 저장도 곧바로 시작하지 않는다(AD-57, SPIRITDEPTHS-040)**: 형식상 합법이어도 엔진이 쓰지 않는 상태(끝난 런, 아주 먼 주인공 차례, 아주 많은 강제 대기)는 `GameHost`의 한 검사(`ResumeProblem` → `TryResume`)가 시작 전에 거부한다. 이어하기와 새 런의 포기 기록은 **같은 검사**를 쓴다 — 두 경로가 서로 다른 기준으로 "이어할 수 있는 저장"을 판단하면 안 된다.
  - **복원 중에는 규칙을 돌리지 않는다 — 예외는 하나뿐**: 대기 아이템 선택의 `ApplyChoice` 시험(작업용 디코드 월드, IC-14b). 새 예외를 만들지 말고, 필요하면 계약 변경 요청을 한다. 규칙을 돌리는 검사는 반드시 비용을 묶는다(후보 수 ≤ 파티 크기·`Bag.Slots`를 먼저 선형으로 확인 — 리뷰 040 R-1).

### 1.5 결정성 (R-001, ARCHITECTURE §6)

- 굴림은 `World.Progress`(진행), 층 생성 시 받은 `RngStream`(생성), 런 준비 흐름에서만. 규칙 코드에서 `System.Random`·`DateTime`·`Stopwatch`·`Environment.TickCount`·`Guid` 금지.
- 굴림을 **어느 흐름에서, 어떤 순서로** 쓰는지는 규칙 문서 그대로(R-008 굴림 소비 규칙, R-017, R-025 (y, x) 순). 판정에 쓰지 않는 굴림을 추가하지 않는다(시험의 `Roll` 순서가 깨짐).
- `Dictionary`/`HashSet`의 열거 순서에 결과를 기대지 않는다. 순서가 필요한 목록은 Id 순·(y, x) 순·정의 순서로 만든다. 정렬은 안정 정렬(LINQ `OrderBy`/`ThenBy` 또는 보조 키를 넣은 `Sort`).
- 균등 선택은 결정적 순서의 후보 목록을 만든 뒤 `Pick`/`Below`. 동률 처리 규칙(방향 고정 순서, d², 파티 순서, 생성 순)을 코드 주석에 규칙 ID와 함께 적는다.

### 1.6 수치

- 규칙 계산은 **정수만**(AD-15). `float`·`double` 금지. 예외: `GameTime.FromDouble`·`AsDouble`(시험·표시), `Media`(합성은 `float` 허용).
- 내림은 음이 아닌 정수 나눗셈 또는 `IntMath`. 곱셈 먼저, 나눗셈 나중(`v * pct / 100`). 피해 분자는 `long`.
- 시각은 `GameTime`(0.25 단위 정수)만. 비용은 `SpiritDepths.Core.Rules.Movement.RuleCosts`의 상수(IC-09b): Move/Attack/UseMove/Wait/PickUp/UseItem/Throw/Drop/Equip 4, Search 8, `Free` 0(시각 0 명령), R-002 속도 `FastMovePercent` 50·`PercentBase` 100. Session이 아니라 Rules/Movement에 두는 이유: P05 이후 규칙 모듈은 Rules/Movement는 참조할 수 있지만 Session은 참조할 수 없다(ARCHITECTURE §2.1). 행동 시각은 `ActionClock.Spend(w, c, RuleCosts.X, kind)`로 쓴다(IC-09b).
- 밸런스·공식 상수는 `db.Balance.Get("…")`(DS-14)·콘텐츠 정의에서 읽는다. 규칙 코드에 숫자 리터럴 금지(0·1, 배열 인덱스, `RuleCosts`·`RuleOrder` 상수 제외).

### 1.7 문자열·문구

- 한국어 문구는 `Session/Texts`(로그·거부 사유·사인 형식)와 콘텐츠 JSON(이름·설명·가이드)에만. 규칙 모듈(`Rules/*`·`Ai`·`Gen`)은 문장을 만들지 않고 원자료(Id·`HpCause` 등)를 이벤트·상태에 남긴다 — 사인은 `World.EndInDefeat`의 구조화 기록을 Session이 문장으로 바꾼다(AD-35). IP 원칙: 상성 문구는 "상성 유리!"·"상성 불리…"만.
- 비교는 `StringComparison.Ordinal`, 숫자 서식과 **숫자 해석**(`JsonReader`, `JsonValue.AsDouble`, `int.Parse` 등)은 `CultureInfo.InvariantCulture`.

### 1.8 이벤트

- 상태를 바꾼 **뒤** 이벤트를 낸다. 값 필드는 "그 뒤 값"(`HpAfter` 등). 상태 변화 없이 내는 이벤트는 `CommandRejected`·`LogLine`·`AutoStopped`·`VisionChanged`뿐.
  - **유일한 순서 예외 — `AttackResolved`(AD-36, 리뷰 007 D-1 승인)**: 명중한 피해의 `AttackResolved`는 그 피해의 `HpChanged` **바로 앞**에 낸다(그래야 피해 줄·"상성" 문구가 리스너 결과 — "꾸벅잠이 풀렸다"·AI "!"·보스 페이즈 전환 — 보다 먼저 기록·재생된다, ARCHITECTURE §5). 값 필드는 그래도 "그 뒤 값"이다: `HpAfter` = 그 피해 뒤 HP(= max(0, 앞 HP − Damage), `ApplyDamage`가 min(amount, HP)만 빼므로 언제나 실제 값). 빗나감·위력 0은 HP가 바뀌지 않으므로 예외가 아니다. 다른 이벤트에 이 예외를 넓히려면 계약 변경.
- 이벤트 클래스·필드 순서는 계약(IC-05). 새 사건 종류가 필요하면 계약 변경 요청.
- Runtime이 필요로 하는 연출 정보(범위 칸, 비행 경로)는 이벤트에 실어 보낸다 — Runtime이 규칙을 다시 계산하지 않게.

### 1.9 성능 (ARCHITECTURE §11)

- 턴 루프·AI·시야·경로 같은 뜨거운 경로에서 LINQ·람다 캡처 할당·박싱·문자열 결합 금지. 재사용 버퍼는 `World`가 가진다 — BFS는 `World.PathBuffer`(IC-07, AD-38: 재진입 불가, 계산 도중의 정책 콜백에서 쓰지 않음). `DistanceField`의 통과·막힘 콜백은 현재 상태의 순수 함수로 쓴다(칸마다 많아야 한 번 불리고 횟수·순서는 계약이 아님, IC-06). **유일한 예외**: `DistanceField.BeginBlockedSnapshot`이 돌려준 막힌 칸 스냅숏 함수(AD-50) — 표시는 다음 `BeginBlockedSnapshot`까지 유효하므로 `MarkBlocked`로 표시한 뒤 아무것도 움직이기 전에 곧바로 `StepPlanner.Next`에 넘긴다(사용처 `AiActions.ApproachWild`). 다른 곳에서 쓰려면 계약 변경.
- 칸의 생물은 `World.CreatureAt`으로 읽는다(현재 층 격자 안 O(1), AD-43). 뜨거운 경로에서 `World.Creatures`를 칸마다 훑지 않는다.
- 시각 단계(`ITimePhase.Run`)는 소수 시각에도 불린다: 정수 턴 작업은 `t.IsWhole`을 먼저 보고, 할 일이 없는 시각에는 할당 없이 돌아간다(IC-08 호출 규칙, AD-42).
- 시야는 캐시(위치·`TileGrid.Version`이 바뀔 때만 다시 계산). 야생의 "보인다"는 파티원 시야로 판정(AD-14).

## 2. Core 시험 (`Assets/Game/Tests/EditMode/Core/`)

- NUnit, `UnityEngine` 금지(dotnet과 Unity EditMode 양쪽에서 컴파일·실행). 네임스페이스 `SpiritDepths.Tests.<폴더>`(예: `SpiritDepths.Tests.State`, `SpiritDepths.Tests.Rules.Combat`). 시험 클래스 이름도 네임스페이스 마디와 같으면 안 된다(§1.2 — `…Tests`로 끝냄).
- **시험 API 허용 목록(W-03)** — dotnet은 NUnit 3.14(net8.0), Unity는 Test Framework의 NUnit 3.5 계열(netstandard)이라 **둘 다에 있는 것만** 쓴다: `[Test]`, `[TestCase]`(`ExpectedResult` 포함), `[TestCaseSource]`, `[SetUp]`/`[TearDown]`, `[OneTimeSetUp]`/`[OneTimeTearDown]`, `[Category]`, `[Explicit]`, `Assert.AreEqual/AreNotEqual/AreSame/IsTrue/IsFalse/IsNull/IsNotNull/IsEmpty/IsNotEmpty/Greater/Less/GreaterOrEqual/LessOrEqual/Throws<T>/DoesNotThrow/Fail/Pass/Ignore`(`GreaterOrEqual`·`LessOrEqual`은 AD-51 — Unity CI EditMode·PlayMode 통과 선례), `Assert.That` + `Is.EqualTo/Is.True/Is.Null/Is.Empty/Is.EquivalentTo/Is.InRange`·`Has.Count.EqualTo`·`Does.Contain`, `CollectionAssert.*`, `StringAssert.Contains/StartsWith`, `TestContext.WriteLine`, `TestContext.CurrentContext.TestDirectory`. 금지(목록에 없는 것은 모두 금지 — 예 `Assert.IsInstanceOf`는 `as T` + `Assert.IsNotNull`로, 리뷰 037 W-5): `Assert.Multiple`, `Assert.ThrowsAsync`·async 시험, `ClassicAssert`(NUnit 4), `[Order]`, `[Parallelizable]`·`[NonParallelizable]`, `Assert.Warn`, C# 10 이상 문법, netstandard2.1에 없는 BCL API(`Random.Shared`, `File.Move(…, overwrite)` 등). Unity 컴파일은 Core 마일스톤 마감 작업의 `unity-editmode` 항목이 확인한다(ARCHITECTURE §14.3).
- 폴더 = 작업 소유(ARCHITECTURE §14): `GT/<Core 모듈 경로>/`, 데이터 전사 `GT/ContentData/`(P02)·`GT/MediaData/`(P13), 공용 도우미 `GT/Support/`(P01), QA `GT/Qa/`.
- **이름에 명세 ID**: `F004_AC01_BumpHitsClodpupForSix`, `R020_RetryRestoresGenState`, `IC01_Pcg32Vector`. AC 하나 = 시험 하나(값 표는 `[TestCase]`). AC 문장 일부만 검증하면 이름에 `_Part`를 붙이고 주석에 빠진 부분과 맡은 작업을 적는다(C-01).
- 구성은 `ScenarioBuilder`(IC-13 표기 대응표 그대로), 콘텐츠는 `TestContent.Db`. 시험 안에서 콘텐츠를 고치지 않는다(필요하면 인라인 JSON으로 별도 `ContentDb`).
- **굴림 고정**: AC가 의존하는 모든 진행 흐름 d100·V는 `Roll(...)`로 지정한다. 지정하지 않은 굴림 결과에 기대는 단언 금지(시드 기반 [Sim]·`NewRun` AC 제외).
- **거부 시험**: 거부 사유 + 명령 전후 `Fingerprint()` 같음 + 시각 같음.
- 기대값은 명세의 숫자를 리터럴로 쓴다(코드로 다시 계산해 비교하지 않는다). 명세에 없는 세부값을 쓸 때는 계산 근거를 주석에.
- C-03: 그을음 시험 대상은 불 속성이 아닌 종. C-07: F-007 AC-14 셋째 문장은 리뷰 구성 그대로.
- **[Sim] 시험(AD-22)**: 파일 이름 `…SimTests.cs`, 파일 전체를 `#if !UNITY_5_3_OR_NEWER … #endif`로 감싸고 클래스에 `[Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]`. `verify_core.sh`(필터 없음)는 이 시험을 실행하지 않고, `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim`이 실행한다(NUnit3TestAdapter 4.6 동작, scratch로 확인). Sim이 있는 작업은 REVIEW 전에 이 명령을 돌려 결과 줄을 완료 보고에 적는다(리뷰·QA도 다시 돌림). 같은 기능의 1~3 시드짜리 가벼운 시험은 감싸지도 `Explicit`도 붙이지 않은 파일에 둔다(평소 검증에 포함). 시드 범위는 AC 그대로. 병렬(`Parallel.For`)은 [Sim] 시험 코드에서만 허용하고 결과는 **시드 순서**로 모아 집계. 측정값은 `TestContext.WriteLine`으로 남긴다.
  - **시간 예산(AD-59, ARCHITECTURE §11 "Sim 분류별 예산")**: 새 Sim 파일은 분류(봇·밸런스, 생성, AI, 저장 퍼즈, QA 퍼즈·정책, 그 밖) 하나에 든다. 완료 보고에 전체 Sim 시간과 함께 바뀐 분류의 시간을 적고, 예산을 넘으면 Orchestrator에 알린다. Sim 안에서 시간을 단언하지 않는다(공유 기계 편차). 개발 중 한 분류만 돌릴 때는 `--filter "TestCategory=Sim&(FullyQualifiedName~<클래스>|…)"`.
  - **Sim 실행 세트 도우미 예외(SPIRITDEPTHS-051, 리뷰 051 W-2, DECISIONS 2026-12-12)**: 여러 Sim 시험이 같은 런 묶음을 나눠 쓰게 하는 dotnet 전용 도우미 `SimRunCache`·`BotSimRuns`·`Qa013SimRuns`와 그 단위 시험 `SimRunCacheTests`는 파일 이름이 `…SimTests.cs`가 아니어도 된다. 대신 파일 전체를 `#if !UNITY_5_3_OR_NEWER … #endif`로 감싸고(Unity 컴파일에서 빠짐), 런 묶음을 만들 때 `System.Threading.Tasks.Parallel`을 써도 된다(Core 규칙 코드·Unity에서 도는 시험은 여전히 단일 스레드). 결과는 실행 순서와 무관해야 한다(시드별로 결과를 모아 시드 순으로 돌려줌 — 전후 바이트 동일, 051). 같은 성질의 새 도우미도 이 규칙을 따르고 이름을 이 목록에 더한다.
- 실패하는 시험을 `[Ignore]`·조건 완화로 숨기지 않는다(AGENTS §11). 아직 없는 모듈에 기대는 AC는 그 모듈 작업이 쓴다(ARCHITECTURE §14 배정표).
- 시험 도우미는 각 폴더 안의 `internal static` 클래스. `GT/Support/`의 공용 도우미는 P01 소유(다른 작업은 추가 요청).
- 파일 입출력은 `TestContent`(디스크의 콘텐츠·아트·소리 JSON 읽기)에서만.

## 3. Runtime (`Assets/Game/Scripts/`)

- 네임스페이스 = 폴더: `SpiritDepths.Runtime`(Bootstrap), `.Systems`, `.Gameplay`, `.UI`(`UI/*` 하위 폴더 모두 `SpiritDepths.Runtime.UI`). asmdef는 `Scripts/SpiritDepths.Runtime.asmdef` 하나(추가 금지).
- **규칙은 Core에만.** Runtime은 입력 읽기, 명령 만들기(`InputMapper`), 이벤트 재생, 그리기, 소리. Core 상태를 바꾸는 길은 `GameHost`의 공개 메서드(`NewRun`·`ContinueRun`·`Submit`·`Continue`·`StopAuto`·`SaveNow`·`CloseRun`·`DeleteSave`·설정 `UpdateSettings`·가이드 `SetGuidesEnabled`·`ResetGuides`)뿐. 화면 전환에 따른 저장·닫기는 P14 `ScreenFlow`가 맡는다(`ShowTitle`·`ShowStarter` = 진행 중인 런 `SaveNow` + `CloseRun`, AD-45) — `SaveNow`를 부르는 Runtime 코드는 `ScreenFlow`와 `GameApp`의 창 닫기(`Application.wantsToQuit`) 둘뿐이다(P15 "저장하고 타이틀로"는 `ShowTitle()`만).
- 연출 시간·트윈·애니메이션 콜백에서 Core를 부르지 않는다(자동 행동의 `Continue`는 `GameApp`이 재생이 끝난 뒤 다음 프레임에 부름). 연출이 어떻게 되든 규칙 결과는 같다.
- **`Update`는 `GameApp` 하나.** 다른 컴포넌트는 `Tick(float dt)`/`Refresh()`를 공개하고 `GameApp`이 정한 순서로 부른다. `Time.deltaTime`을 읽는 곳은 `GameApp.Update` 한 곳.
- 정적 상태: `GameApp.Current`(시험 접근점)만 허용. 그 밖 static 가변 필드 금지(글꼴도 정적 캐시 없이 `UiRoot`가 가짐).
- **`UnityEngine`·`System`과 겹치는 타입 이름 금지(AD-20)**: Runtime 파일은 보통 `using System; using UnityEngine;`와 Core 네임스페이스를 함께 쓰므로 `Grid`·`AppContext`·`Event`·`Light`·`Time`·`Random`·`Object`·`Cursor`·`Debug` 같은 이름의 타입을 Core·Runtime에 만들지 않는다(CS0104). 이미 있는 Core 이름과 Unity 이름이 부딪히면 그 파일에서 별칭을 쓴다. 새 타입은 그 밖의 흔한 `UnityEngine` 이름(`CursorMode`·`Screen`·`Input`·`Camera`·`Sprite`·`Texture`·`Color`·`Rect`·`Vector2`·`GUI`·`GUIStyle`·`Font`·`Application`·`Resources`·`Mathf`·`AudioClip`·`Material`·`Gradient`·`Animation` 등)도 피한다 — 이름을 짓기 전에 `UnityEngine.<이름>`이 있는지 확인한다.
  - **이미 있는 Runtime 이름이 `UnityEngine` 이름과 겹칠 때(빌드 보고 017 BUG-1, CI 47705269419)**: 지금 하나 — P15 `SpiritDepths.Runtime.UI.CursorMode`(↔ `UnityEngine.CursorMode`). `SpiritDepths.Runtime.UI` 네임스페이스 **밖**에서 `using UnityEngine;`과 `using SpiritDepths.Runtime.UI;`를 함께 쓰는 파일(시험·다른 Runtime 폴더)은 맨 `CursorMode`를 쓰기 전에 파일 머리에 `using CursorMode = SpiritDepths.Runtime.UI.CursorMode;`를 둔다(선례 `Tests/PlayMode/Windows/InfoTests.cs`). 별칭이 없으면 dotnet에서는 보이지 않고 Unity 컴파일만 CS0104로 실패한다. `SpiritDepths.Runtime.UI` 안의 파일은 둘러싼 네임스페이스가 먼저 찾아지므로 별칭이 필요 없다. 이름 자체는 바꾸지 않는다(공개 표면 IC-18 P15 — 바꾸려면 계약 작업). 같은 종류의 충돌을 새로 만들지 않는다(위 목록).
- 파괴는 `MonoBehaviour` 안에서 상속된 `Destroy(…)`, 그 밖(시험·정적 메서드·일반 클래스)에서는 `UnityEngine.Object.Destroy(…)`로 쓴다(맨 `Object`는 `System.Object`와 CS0104, W2-03).
- 씬·프리팹 YAML 금지. 오브젝트는 코드로 만든다. `Bootstrap.cs`는 템플릿에 `GameApp.Boot(AppOptions.Default())` 한 줄만 추가(P12). 앱을 만드는 길은 `GameApp.Boot` 하나(IC-18).
- 입력: 레거시 Input Manager만, 읽는 곳은 `InputReader` 하나(`InputFrame`으로 넘김). `com.unity.inputsystem` 쓰지 않음. 런이 끝나면(`SessionState.RunEnded`) 게임 키·클릭·창 키를 Core에 보내지 않는다(`InputMapper.AcceptsGameInput`, AD-41).
- UI: **IMGUI, 코드로 구성**(AD-11 개정). `OnGUI`는 `UiRoot` 하나뿐이고 `UiItem` 목록을 그리기만 한다. 화면·HUD·창은 `IUiLayer.Build`에서(= `OnGUI` 밖, `UiRoot.Refresh` 때) 항목을 만든다. `GUILayout` 금지 — 사각형은 `UiLayout`(P14) 순수 함수에서. 버튼 동작은 `UiItem.OnClick` 하나다. OnGUI의 `GUI.Button`은 눌린 **항목을 기억만** 하고(`UiRoot.Press`) 다음 `ProcessFrame` 처음에 `UiRoot.RunPendingPress()`가 실행한다(W3-08 — 항목이 다시 만들어졌으면 이름·종류·사각형·글자가 같은 항목, 그래서 이름 없는 버튼도 동작). 시험은 `UiRoot.Click(name)`(이름 있는 버튼)이나 `Press` + 프레임으로 같은 길을 쓴다. `OnGUI` 안에서 항목 목록을 바꾸지 않는다(IC-18). 스타일은 `UiItem.Style` 번호 + `UiRoot.Skin`(`IUiSkin`, AD-32). 항목 `Name`은 IC-18 표(시험이 찾음, P14 상수 `UiNames`). 문자열은 상태가 바뀔 때만 다시 만든다. UI Toolkit(`UIDocument`·`PanelSettings`·UXML·USS)은 쓰지 않는다.
- UI 관례(AD-45): **게이지**는 `UiItems.AddMeter`(Bar + `FillRect` 채움 Panel + 그림자·글자 Label — `Bar.Text`를 쓰지 않음). **모달 창이 열려 있으면 그 아래 레이어의 버튼은 `Enabled = false`**(IMGUI는 먼저 그린 버튼에 클릭을 줌) — HUD뿐 아니라 화면(타이틀·스타터)도(AD-65, 게이트 = `WindowHost.AnyModalOpen`, 항목 캐시 키에 모달 여부를 넣음). 게이트는 `AnyOpen`이 아니라 `AnyModalOpen`이다(조준 커서는 플레이 중 늘 열린 비모달 창, AD-60). 아이콘 항목의 그림은 `UiItem.SpriteKey`(`UiRoot.IconSource` 키) 또는 이미 만들어진 그림 `UiItem.Sprite`(AD-62 — 보드와 같은 아이템 그림 `BoardView.ItemSprite`; 그림은 `SpriteBank`가 소유하고 UI는 빌려 쓸 뿐 `Destroy`하지 않음). 모달 창은 열려 있는 동안 모든 입력을 먹는다(`IWindow.IsModal`). 창 Id는 한 작업만 등록한다(`WindowId.Log` = P14, 나머지 = P15, `Records` = 예약 — IC-18). 하위 사각형은 이름 있는 부모 사각형 안에서 `UiLayout.Px`로 계산한다.
- `Physics`·`Physics2D`·Collider·Rigidbody 금지. 칸 ↔ 화면 변환은 `BoardView` 한 곳.
- `Resources.Load`는 `ContentBoot`·`SpriteBank`·`SoundBoard`에서만. 만든 `Texture2D`·`Sprite`·`AudioClip`·`Font`(KoreanFont)는 만든 컴포넌트가 `OnDestroy`에서 `Destroy`. 스킨 텍스처·`GUIStyle`은 `IUiSkin` 구현이 `OnGUI` 안에서 처음 만들고 `Release()`에서 놓는다 — `Release()`는 `UiRoot`가 `OnDestroy`와 스킨 교체 때 부른다(AD-32).
- 소리: `AudioSource`는 `SoundBoard`만 만든다. 소리 실패(장치 없음·합성 예외)는 조용히 무음으로(경고 한 번).
- 로그: 정상 경로에서 `Debug.LogError`/`LogException` 금지(PlayMode 시험이 실패함). 대체 경로(글꼴·그림 없음, 화면 미설치 임시 진입)는 경고 한 번. `ShotTour`는 `[ShotTour]` 접두 로그 한 줄씩(디버그 도구 예외).
- 저장: `FileSaveStore`만 파일을 쓴다(쓰기 순서·`.bak` 복구 ARCHITECTURE §8, AD-34). 입출력 예외는 `FileSaveStore` 안에서 경고 한 번으로 끝내고 위로 던지지 않는다. 에디터 기본 루트는 `temporaryCachePath/EditorSave`(AD-24).
- Unity 객체 null 검사는 `!= null`(가짜 null). public 프로퍼티는 진짜 null로 정규화. 새 코드는 `UnityEngine.Object`(Sprite·Texture2D·GameObject·컴포넌트 등)에 `??`·`?.`·`is null`을 쓰지 않는다(리뷰 046 W-6) — 이 연산자는 Unity의 `==` 재정의를 거치지 않아 파괴된 객체를 살아 있는 것으로 본다. `a != null ? a : b`로 쓴다(예: `UiRoot.IconOf`, AD-62).

- **연출 층(계약 동기화 12, ARCHITECTURE §15, IC-21)**:
  - 네임스페이스 `SpiritDepths.Runtime.Fx`(폴더 `Scripts/Fx/`) — 보드·화면 어디서나 쓰는 연출 부품(이징·트윈·페이더·입자 풀·흔들림·떠오르는 글자·배너). 타입 이름 `Fx`는 금지(네임스페이스 조각, AD-20).
  - **연출 시간 = `ProcessFrame`의 dt의 합**. `Time.time`·`Time.unscaledTime`·`Time.realtimeSinceStartup`·`AudioSettings.dspTime`·`AudioSource.time`을 연출·소리 판정에 쓰지 않는다(시험이 dt로 조절 — PRESENTATION §1.10). 예외는 지금처럼 `ShotTour`와 `WindowContext.Clock` 기본값(그 시계도 058부터 연출 시계를 넣는다), 그리고 **`MusicDirector`의 다시 맞춤 하나**: 음악 소스의 실제 재생 위치(`timeSamples`)를 읽어 논리 위치와 0.10초 넘게 어긋나면 소스를 논리 위치로 옮긴다 — 논리 값(`Position`·f·d)은 이 읽기로 바뀌지 않는다(IC-21f, 리뷰 057 W-10).
  - **연출 무작위는 `FxRandom`(AppServices 하나, 시드 1)만** — `UnityEngine.Random`·`System.Random`·Core 진행 흐름(`Seeds`) 금지(PRESENTATION §1.7). 타일 변형·장식은 `Autotile.CellHash`(같은 층·칸이면 언제나 같음).
  - 프레임마다 할당하지 않는다: 입자·떠오르는 글자·AudioSource는 풀, 문자열은 바뀔 때만, 텍스처는 층·화면 크기가 바뀔 때만 만든다(IC-21l 구조 예산).
  - **보드 프레임 할당 보증(계약 동기화 15 — 085·088·089, DECISIONS 2026-12-19)**: 데워진 뒤의 **조용한 보드 프레임**(`BoardView.Tick` — 대기 생물·어지럼 점·키 큰 풀 앞 잎·등불 빛·2단계 보스, 그림 없는 대체 그림 포함)은 **할당 0**이다 — `BoardTickAllocTests`(`A088_ASteadyBoardTickAllocatesNothing(false/true)`·`A088_APhaseTwoBossTickAllocatesNothing`). 089가 동작 클립 프레임·주변 입자·잠 "z"도 0으로 만들었다 — `BoardFrameAllocTests`(`A089_AClipFrameAllocatesNothing`·`A089_AmbientParticlesAllocateNothing`·`A089_SleepZIconsAllocateNothing` 등). GC.Alloc 기록기가 아무것도 기록하지 못하는 플레이어에서는 `Assert.Ignore` — CI에서 **Passed여야 하고 Ignored는 통과가 아니다**. 이 보증을 지키는 캐시·풀과 무효화 키(모두 private — **공개 멤버를 더하지 않았다**):
    - 대기 그림 키 `Actor.ArtKey`(`BoardView.BaseKey`, `BoardView.cs:213-221`): 생물마다, **종 Id**나 **2단계 선택**(`Boss && Phase ≥ 2`)이 바뀔 때만 다시 만든다(`creature_<id>_p2`가 있으면 그것). 다시 만들면 `ArtFrames`를 비운다.
    - 대기 프레임(`IdlePicture`, `:226-252`): 그림 키 → 장마다 한 칸인 `Sprite[]`(`_artFrames`, 그 키로 그린 생물들이 같이 씀, 크기 = `SpriteBank.FrameCount`, 칸은 처음 쓸 때 채움). 파괴된 스프라이트(Unity null)는 다시 가져온다. 그림이 없는 키는 캐시하지 않고 매번 `SpriteBank.Get`(빠진 키 기록이 그대로 남음).
    - 대체 그림(`PlaceholderOf`, `:259-278`): 생물마다, **World(참조)·Boss·Party·SpeciesId·ElementId**가 그대로인 동안 유지(보스 2단계 속성 바뀜도 ElementId로 잡힘). 풀로 돌아가는 생물(`Release`, `:806-809`)은 대체 그림·그 World·클립 캐시를 놓는다(089 — 지난 런의 World를 붙잡지 않음).
    - 키 큰 풀 앞 잎(`CachedLeafSprite`, `BoardView.Terrain.cs:649-664`): 지금 팔레트의 (풀 변형 0/1 × 흔들림 장 0/1) 네 칸. **팔레트가 바뀌면** 비우고, 0..1 밖의 값은 캐시하지 않는다. `TickTerrainFx`의 칸 목록은 `_doorsDone`·`_fxCells`(`:708`)를 비우고 다시 쓴다.
    - 동작 클립 그림(089, `ClipArtOf`·`ClipFrame`, `BoardView.Effects.cs:335-385`): 그림 키 → 클립 이름 → `ClipArt`(클립 키·그림·장 칸) 표(`_clipArt`)를 쌍마다 한 번 만들고, 생물은 마지막 답을 **(ArtKey 참조, ClipName)**과 함께 들고 있다가 둘 중 하나가 바뀔 때만 표를 다시 찾는다. `HasClip`·`ClipSprite`가 프레임마다 키 문자열을 만들지 않는다.
    - 입자 객체(089, `ParticlePool._spare`, `ParticlePool.cs:400-445`): 지운 `Particle`은 렌더러·스펙을 놓고 예비 목록으로, `NewParticle`이 모든 필드를 시작 값으로 다시 쓴다(렌더러는 원래대로 `_free` 풀).
    - 잠 "z" 아이콘(089, `BoardView.Status.cs:717-751`): 사라진 z(수명 끝·사라짐·지움)는 숨겨 `_zPool`에 두고 `TakeZ`가 다시 보인다(모든 생물이 같이 씀 — 꺼낸 쪽이 모든 필드를 다시 쓴다). z 그림(`emo_z` 또는 코드 글리프)도 한 번 가져와 둔다.
    - 이 캐시들은 **보드의 `SpriteBank`가 BoardView 수명 동안 바뀌지 않는다**(`readonly _sprites`, 생성자 — `BoardView.cs:52`)는 데 기댄다: 한 키의 `Has`·`FrameCount`가 바뀌지 않는다. 뱅크를 바꿀 수 있게 하는 작업은 이 캐시들을 함께 비워야 한다.
    - **남은 알려진 할당**: 물 위에 떨어지는 벽 물방울 — `RippleAfterDrip`(`BoardView.Ambience.cs:455-458`)의 `AddFx("drip_fall", …)`와 `OnEnd` 닫힘·`Ripple`(물 위로 떨어지는 방울마다 한 번, 089 리뷰 메모). 089가 닫힘을 이 메서드로 옮겨 물 위가 아닌 방울·포자는 할당하지 않는다. 고치는 작업은 후속(Orchestrator).
    - HUD 쪽의 같은 규칙: 바쁨 표시 아트 프레임은 뱅크마다 한 번 푼다(087 `BusyFrame`, IC-21h "HUD 표시 덧붙임"); UI 조각 채움 알파는 `UiSkin`이 조각·모양마다 한 번 만드는 텍스처 안에서만 계산한다(087).
  - 재생은 Core를 부르지 않는다(지금 규칙). 명령은 `InputRouter` 한 길(HUD 명령 버튼·태그·기술 키 포함 — `SubmitRaw`·버퍼 규칙), 창 버튼은 `WindowContext.Submit`. Core에 명령을 낸 모든 길은 결과를 `InputRouter.OnSubmitted`에 넘긴다(알림 줄·이어 가기·공격 대상·카메라가 한 곳에서 갱신 — IC-21d).
  - 입력을 버릴지 정하는 판정은 `InputRouter.UiBlocked`·`RunEndLocked` 둘뿐이다(페이더·무대·런 종료). 창·HUD·화면이 따로 페이더 알파나 세션 상태를 보고 입력을 거르지 않는다.
  - 창·커서의 키는 `Services.Keys.Pressed(frame, KeyAction.…)`로 찾는다. 고정 키(Esc·Enter·숫자패드 Enter·숫자패드 1~9·Backspace·Delete·마우스)만 `GameKey`로 직접 본다(F-027 5).
  - 로그 자리의 Runtime 줄(거부·꽁꽁 동료·계단 안내)은 `Services.Notices` 하나로 낸다 — HUD가 따로 거부 줄을 만들지 않는다(AD-82).
  - 설정 적용은 `AppSettings.Apply` 한 길(IC-21k). 설정 창이 `SoundBoard`·`EventPlayer`를 직접 만지지 않는다.
  - 키 이름을 보이는 문구는 반드시 `Services.Keys.Format`/`KeyLabel`을 거친다(고정 문자열 "Z 키" 금지 — F-027 5). 새 동작 이름은 `KeyMap.DisplayName`과 CONTENT §16 표기가 같아야 한다.
  - 조용한 거부(F-027 4)는 `InputMapper.IsSilentReject` 하나로 판정한다(로그·소리·태그가 같은 판정을 씀).
  - 보이는 것만 연출(PRESENTATION §1.6): 보드 연출·V 등급 소리는 재생 시작 때의 `ClipVisibility`로만 정한다 — `World`의 숨은 정보(미확인 종류, 시야 밖 생물)를 보고 그림·소리를 고르지 않는다.
  - `Cursor.SetCursor`를 부르는 곳은 `CursorSprites` 하나(067). `UnityEngine.Cursor`와 이름이 겹치는 Runtime 타입을 만들지 않는다.
  - 곡 합성(`Synth.RenderLoop`)은 `SoundBoard.Prewarm`의 정해진 시점에서만 부른다(AD-84). 시험은 짧은 `AudioLibrary`를 `SoundBoard` 생성자에 넣어 합성 시간을 줄인다.
  - 보드 안전 영역·UI 배율은 `UiZoom` 함수만 쓴다(`UiLayout`에 같은 식을 다시 쓰지 않음, AD-79).
  - **ShotTour 장면 작성(계약 동기화 13 — 062 `KeepsStage`, 073 `HoldsClips`, IC-21j)**: `ShotPoses`에 장면을 더하는 작업은 그 장면이 **찍힐 때까지 상태를 유지**하게 깃발을 고른다. 무대(카드·패배·승리)의 중간 시각을 찍으면 `KeepsStage = true`. 생물 클립을 `BoardView.HoldCreatureClip`으로 멈춰 두면 `HoldsClips = true`이고, 그 `Prepare`는 클립을 멈추기 **전에** `app.Services.Player.FinishAll()`을 스스로 부른다(투어는 `HoldsClips` 장면에서 `FinishAll`을 하지 않으며, 하면 멈춘 클립이 대기 그림으로 돌아감 — 073이 고친 버그). 그 밖 장면은 깃발 없이(투어가 페이드를 기다리고 `FinishAll`로 끝 상태를 만듦). 장면 시험은 투어와 같은 준비 길 `ShotTour.PreparePose(app, pose)`로 찍힐 상태를 단언한다. `Prepare`는 Core `Testing`을 써도 되는 유일한 Runtime 자리다(§1.2).
  - **HUD 항목 풀(계약 동기화 14 — AD-88, IC-21h)**: `UiItem`에 필드·속성을 더하면 같은 작업에서 `HudLayer.ResetItem`에도 새 항목의 값으로 되돌리는 줄을 더한다(반사 시험 `HudFollowUpTests.W8_APooledItemIsResetLikeANewItem`이 잡음). 그래서 `UiItem`을 바꾸는 작업의 `file_scope`에는 **`Unity/Assets/Game/Scripts/UI/Hud/HudLayer.Pool.cs`**(`ResetItem`이 있는 파일)를 함께 넣는다(리뷰 086 W-15). `UiItem` 참조를 프레임 너머로 들고 있지 않는다(풀 항목은 다음 `Build`까지만 유효). `UiRoot.Press`와 `RunPendingPress` 사이에 `UiRoot.Refresh`를 부르지 않는다.
  - **생물 덮개의 깊이(계약 동기화 14 — AD-89, IC-21g)**: 생물 그림 위에 덮는 스프라이트(물들임·빛·얼음, 시전 대체 외곽선(P-17)·영입 외곽선 … — 이름은 PRESENTATION을 따름)는 생물 GameObject의 자식으로 만들고 지역 z를 그 생물의 `ActorZ` 한 걸음(0.0001) **안**에 둔다(지금 시전 대체 외곽선 −0.00001, 물들임·빛·영입 외곽선 −0.00002, 얼음 −0.00004). sortingOrder는 `SetActorOrder`로 몸과 같게 한다. 새 덮개를 더하면 IC-21g의 순서 표를 함께 고친다.
  - **창 입력(067 — IC-21h)**: 새 창은 `WindowBase.HandleWindowInput`을 구현한다(`HandleInput`은 비가상 — 바깥 클릭 = Esc 처리가 그 안에 있음). 바깥 클릭을 Esc로 보지 않는 창은 `OutsideClickIsEsc`를 false로.
  - **시간 배율과 연출 시계(리뷰 062 W-10)**: `FxSettings.TimeScale`(시험 전용)은 `EventPlayer`·무대 시계(`Transitions.Advance`)·`FxTime`에만 곱한다. `ScreenFader`·`ScreenFlash`·`Banner`·`BoardView.Tick`·`SoundBoard.Tick`은 원시 dt — 새 연출 부품은 어느 쪽인지 IC-21 머리 목록에 적고 그 목록을 따른다.

## 4. PlayMode 시험 (`Assets/Game/Tests/PlayMode/`)

- 네임스페이스 `SpiritDepths.Tests.PlayMode.<폴더>`. 앱은 `GameApp.Boot(AppOptions.ForTests(store))`(MemorySaveStore, 자동 Update 끔)로 만들고 `TearDown`에서 `GameApp.Shutdown()`. 입력은 `GameApp.Current.ProcessFrame(frame, dt)`(`InputFrame.Key(GameKey…)`·`Click(cell)`·`Empty`, IC-18)로 넣고, 연출은 `EventPlayer.FinishAll()`로 건너뛴다(실시간 대기 최소화). 런 상태는 `ScenarioBuilder` → `GameHost.Attach` → `GameApp.AttachHost`(IC-18). `Boot`·`AttachHost`·`Ui.Click`은 끝에 `Ui.Refresh()`를 부르므로 바로 `Find`한다. 다른 경로로 상태를 바꿨으면 `ProcessFrame(InputFrame.Empty, 0f)` 한 번 뒤 단언.
- **실제 저장 폴더(`persistentDataPath`)를 읽거나 쓰지 않는다.** `FileSaveStore` 시험은 임시 폴더를 만들고 `TearDown`에서 지운다.
- 화면 상태는 `Services.Ui.Find(name)`·`Click(name)`·`UiItem.Text`로 단언한다. 배치 모드 에디터는 `OnGUI`를 부르지 않으므로 `OnGuiPasses`나 화면 픽셀에 기대지 않는다.
- 화면 배치 시험(F-024 AC-02)은 `UiLayout.Hud(w, h)`를 1920×1080·1280×720·1024×720·1280×800·1024×768에서 불러 화면 안·최상위 겹침 없음·자식 ⊂ 부모를 검사한다(`Screen.SetResolution`은 배치 모드에서 효과가 없으므로 쓰지 않음, AD-25). **067부터는 P-60 AC-01**(P-60 표의 사각형끼리 겹치지 않고 화면 안 — 로그·파티 패널과 보드 안전 영역의 겹침은 허용)으로 바뀐다.
- 게임 상태 단언은 Core `World`에서 읽는다(화면 픽셀로 규칙을 확인하지 않음). 실제 그림·한글 확인은 ShotTour 캡처를 리뷰어가 본다.
- **`CursorMode`를 쓰는 시험(리뷰 017 W4-2)**: §3 별칭 규칙을 따른다. 지금 `using UnityEngine;` 없이 `CursorMode`를 쓰는 `Windows/CursorTests.cs`·`KeyTests.cs`·`BagWindowTests.cs`·`PartyWindowTests.cs`는 그대로 컴파일되지만, `using UnityEngine;`을 더하는 작업은 같은 커밋에 `using CursorMode = SpiritDepths.Runtime.UI.CursorMode;`를 더한다(미리 더해 두어도 된다). dotnet은 PlayMode 시험을 컴파일하지 않으므로 이 실수는 Unity CI에서만 드러난다.

- **픽셀 단언(계약 동기화 12, PRESENTATION §0.1 [Play], AD-78)**: CI의 Unity 시험은 그래픽 장치가 없을 수 있다. 그래서 그림 픽셀을 보는 [Play] AC는 **CPU 합성**으로 확인한다 — 그리는 코드가 쓰는 것과 같은 텍스처 픽셀·층 순서·위치로 그 영역을 `Color32[]`로 합치는 시험용 공개 함수(예 `BoardView.ComposeRegion(RectInt cellsOrAp)`, `NineSlice.Compose(…)`, `UiRoot`는 사각형·색만). `Camera.Render`/`ReadPixels`를 쓰려면 `SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null`일 때만이고, 장치가 없으면 같은 시험이 CPU 합성으로 단언한다(`Assert.Ignore`로 넘기지 않는다). 소리·음악 시간은 `SoundBoard.Clock`·`Requests`·`MusicDirector`의 논리 값으로 단언한다(§1.10).
- **연출 시간 단언**: `ProcessFrame(InputFrame.None, dt)`를 고정 dt(보통 1/60)로 돌려 그 시각의 상태를 본다. 허용 오차는 ±1/60초(PRESENTATION §0.1). 시간 배율이 필요하면 `FxSettings.TimeScale`(시험 전용)을 쓴다. 단, `TimeScale`은 페이더·화면 번쩍임·배너·보드 시계·소리 시계를 빠르게 하지 않는다(§3 "시간 배율과 연출 시계") — 페이드를 지나야 하는 시험은 그 길이만큼 원시 dt로 프레임을 돌린다.
- **곡 합성은 시험에서 기본으로 꺼져 있다(062, 계약 동기화 13)**: `AppOptions.ForTests(store)`는 `MusicSynthesis = false`다(`SoundBoard.SynthesizeMusic` — 60~120초 곡 하나의 합성이 0.1~0.4초라 모든 시험이 Boot·층 이동마다 기다리지 않게). 음악의 **논리 값**(`MusicDirector`의 곡·f·d·예약, `SoundBoard.Requests`)은 합성 여부와 상관없이 같으므로 음악 시점·페이드 시험은 그대로 단언한다. 실제 합성·`Prewarm`·`LateRenders`·`PrewarmStalled`·`AudioClip` 재생을 보는 시험만 `MusicSynthesis = true`로 켠다(선례 `Screens/Wp3Rig.cs`의 `synthesize` 인자). 합성을 켤 때는 `AppOptions.Audio`에 짧은 `AudioLibrary`를 넣어 시간을 줄인다(§3 곡 합성 규칙).
- **ShotTour 장면 시험**: 새 장면은 §3 "ShotTour 장면 작성"대로 깃발을 고르고, 시험은 `ShotTour.PreparePose(app, pose)`(투어와 같은 준비 길 — 073 공개)를 부른 뒤 찍힐 상태(예: 멈춘 클립의 `BoardView.CurrentClip`, 카드의 `Transitions.CardTime`)를 단언한다. `Prepare`만 불러서 단언하지 않는다(투어의 `FinishAll`을 빼먹어 073 버그를 놓침).
- **연출이 규칙을 바꾸지 않음**: 연출 관련 PlayMode 시험은 끝에 `Session.Fingerprint()`(또는 시각·위치)를 연출 없는 같은 명령열의 결과와 비교하는 단언을 하나 둔다(F-024 AC-06 원칙).

## 5. 콘텐츠 자료 (content-designer)

- 형식은 DS-0~DS-16(규칙 데이터), DS-30~DS-32(그림·소리). 숫자는 CONTENT_SPECS 그대로 — 다르게 보이면 고치지 말고 보고(기획 수정은 game-designer).
- 바이너리 그림·소리 파일 커밋 금지(코드 생성 원칙). 외부 에셋·외부 음원 금지. 다른 작품과 닮은 이름·디자인 금지(GAME_DESIGN IP 원칙).
- 새 파일·폴더는 `python3 studio/scripts/gen_meta.py <경로>`. 기존 `.meta`의 GUID를 고치거나 복사하지 않는다.

- **연출 그림·소리 세트(계약 동기화 12, DS-33·DS-34)**: 세트는 한 커밋에 모두 채운다(일부만 있으면 데이터 시험 실패). 자기 작업의 파일(DS-33 "파일과 주인" 표)만 고친다 — 병렬 콘텐츠 작업이 같은 파일을 만지지 않게 하는 규칙이다. 새 선택 파일(`fx.json`·`title.json`)은 처음 만드는 작업이 `.meta`도 만든다. 클립 fps·장 수·크기는 DS-33 표, 소리 길이 ≤ 3.5초·곡 ≤ 120초는 DS-34.

## 6. 공통

- 커밋: 구현 `<ID>: …`, 리뷰 `review(<ID>): …`, QA `qa(<ID>): …`, Orchestrator `orchestrator: …`(AGENTS §7). 보고 전에 `python3 studio/scripts/check_scope.py SpiritDepths <ID>`, Core 변경은 `bash studio/scripts/verify_core.sh SpiritDepths`(+ Sim이 있으면 `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim`), Unity 파일 변경은 `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity`. 새 중간 폴더의 `.meta`가 범위에 있는지는 ARCHITECTURE §14 머리말.
- 공개 표면(IC-xx)을 바꿔야 하면 구현하지 말고 계약 변경을 요청한다(INTERFACE_CONTRACTS 끝 절).
- `GameInfo.Version`은 세이브의 `gameVersion`에 들어간다(형식 버전과 별개, 바꿔도 세이브 호환에 영향 없음).
