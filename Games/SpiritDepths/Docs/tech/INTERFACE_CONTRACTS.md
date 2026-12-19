# SpiritDepths 인터페이스 계약

> 담당: architect · 기준 태스크: SPIRITDEPTHS-002. 구현자는 변경이 필요하면 Orchestrator에 변경 요청(끝 절).
> 계약 ID = IC-xx. 각 계약: 위치(폴더·네임스페이스), 시그니처, 동작, 소유 작업(ARCHITECTURE §14의 P번호).
> 표기: 아래 시그니처는 **공개 표면**이다. 여기 없는 공개 멤버를 추가해도 되지만(문서 갱신 요청과 함께), 여기 있는 것을 바꾸거나 빼면 계약 변경이다.
> C# 9 / netstandard2.1: `record`·`init` 금지 → 불변 클래스는 생성자 + 읽기 전용 프로퍼티. `IReadOnlyList<T>`는 내부 복사본을 감싼 것.
> **AD-35 계약 변경(SPIRITDEPTHS-023)은 코드에 적용됐다**(SPIRITDEPTHS-025 "AD-35 적용", P05 SPIRITDEPTHS-007이 사인 기록을 사용) — 사인 경로: IC-05 `CreatureFaintedEvent.Cause` 타입·`RunEndedEvent` 발행자, IC-07 `World.EndInDefeat`/`EndInVictory`·`RunInfo` 런 종료 인계·`DeathRecord`·미룬 쓰러짐 목록(`World.AddPendingFaint`/`TakePendingFaints`·`PendingFaint`), IC-08 `ITimePhase.Run` 주석, IC-09c `Texts.DeathCause` 출처 인자·"런 종료 알림", IC-10a `ApplyDamage`의 `detailId`·사인 기록, IC-10g·IC-10h 호출 규칙(P09·P10이 따름), IC-14b 복원(`EndPending` false). 리뷰 025 W-1의 `Core/State/ITimePhase.cs` 주석("(hero fainted)")은 SPIRITDEPTHS-027이 IC-08 문구(패배·승리, AD-35)로 고쳤다 — 남은 것 없음.
> **계약 동기화 4(SPIRITDEPTHS-026)**: P05(리뷰 007 D-1~D-5, AD-36·AD-37), P07(리뷰 009, AD-39·AD-40), P12(리뷰 014 1·2회차, AD-41), `World.PathBuffer`(리뷰 024, AD-38), QA 006 OBS-2(AD-42), 리뷰 021 W-01·W-02를 승인된 코드에서 옮겼다.
> **계약 동기화 5(SPIRITDEPTHS-032)**: P14(리뷰 016 "계약 갱신 필요" 1~8 + fix 1 추가분, AD-45), SPIRITDEPTHS-028(`CameraRig.SafeArea`·`UiLayout.BoardSafeArea` 등), P08(리뷰 010·QA 010, AD-46), 성능 SPIRITDEPTHS-027·031(리뷰 027 W-06·리뷰 031, AD-43), `PickWanderGoal` 결정(AD-44)을 승인된 코드에서 옮겼다. 바뀐 곳: IC-05 `ExpGainedEvent`, IC-06 `DistanceField`, IC-07 `CreatureAt`·`OnCreatureMoved`·`Creature.Pos`·internal 표, IC-10d·IC-10e·IC-10f·IC-10g, IC-17(`MediaException.SpriteId` 이름 유지 — 미결 문구 정리), IC-18(앱 `AttachHost` 문구, `IScreenFlow` 의미, `WindowId` 소유, 게이지 관례, `CameraRig`, P14 UI 표면·이름 표). fix 1(리뷰 032 M-1): IC-10f 주인공·층 없음 문장 정정.
> **계약 동기화 6(SPIRITDEPTHS-036)**: 병합된 P09(SPIRITDEPTHS-011, 리뷰·QA 011)와 성능 SPIRITDEPTHS-033(리뷰 033), 기획 보완 034(리뷰 034 F-1)를 코드에서 옮겼다. 바뀐 곳: IC-05 `LightChangedEvent` 발행 시점(AD-47), IC-06 `TileGrid.Version` 불변식·`DistanceField` 스냅숏 internal 멤버·시험 훅(AD-50), IC-07 `PathBuffer` 사용자, IC-10g 코드 대조(공개 표면 일치 — 빛열매 효과·`AddLight` 의미·비밀 문 드러냄 순서·internal 목록 보충, AD-48·AD-49), IC-11 `AiActions.ApproachWild`, IC-13 `Door`·`SecretDoor`·`Spring`(037 예정)·`Light=n` 표기와 F-024 AC-08 구성(AD-52).
> **계약 동기화 7(SPIRITDEPTHS-039)**: 병합된 SPIRITDEPTHS-037·038과 승인된 P10(SPIRITDEPTHS-012, 리뷰 012 3회차, 아직 병합 전 — 브랜치 코드와 대조)에서 옮겼다. 바뀐 곳: IC-09b `MovePolicy.ForTravel(World, Pos destination)` 대체·샘 막힘(AD-56), IC-10g `ValidateEquip` 검사 순서(AD-56), IC-10h 전체(공개 표면·페이즈 전환·소환·처치 순서, AD-53), IC-13 `Spring` 있음, IC-14a 불러오기 경로(예외 없음)·`SaveStatus`는 JSON 해석 + `saveVersion`만 본 값(디코드 안 함), IC-14b 시그니처·디코더 불변식 검사·`ProfileCodec`·`RecordKeeper` 규칙(AD-54), IC-18 `ScreenFlow.StartRun`의 이어하기 실패 뒤 동작(AD-55 — **아직 구현 안 됨**, P15).
> **SPIRITDEPTHS-012 QA 수정(BUG-1~3)**: IC-14b "월드 불변식 검사"에 값 범위 검사(DS-20 "값 범위" 표)와 시간 사건 시계 검사를 더하고, 상태 `at` ≤ now를 "검사하지 않는 것"에서 뺐다. 공개 시그니처는 바뀌지 않았다.
> **SPIRITDEPTHS-012 리뷰 4회차 수정(R-7·R-8)**: IC-14b 값 범위에서 `investigateWaits` 상한을 뺐고(R-7), 상한 미검사 목록에 `now`·DECK `weight`·`draws`·`refills`를 더했고(R-8a), 원칙 (3)을 이름 붙인 필드로 좁혔다(R-8b).
> **계약 동기화 8(SPIRITDEPTHS-042)**: 병합된 SPIRITDEPTHS-040(편집된 저장 강화, 리뷰 040 "계약 갱신 필요"·W-A)과 P11(SPIRITDEPTHS-013, 리뷰 013 3회차 "계약 갱신 필요" 1~5·QA 013 O-1·O-2)을 코드에서 옮겼다. 바뀐 곳: IC-07 `IsPartyVisible`의 문 칸 시야(QA 013 O-1 수용, AD-58), IC-14a `NewRun`·`ContinueRun` 이어하기 거부 규칙과 공유 검사 `TryResume`(AD-57), IC-14b 복원 절차의 유일한 규칙 실행 예외(대기 아이템 시험)·대기 아이템 후보 규칙·새 값 범위(`perm`·`override` ≤ 2^20, `investigateWaits` ≤ 자기 `next`, `respawnsDone` ≤ 검사 시각 수), IC-15 전체(공개 표면 = 코드: `StatusInfo`·`MoveInfo`·`TrapInfo`·`ItemInfo` 멤버, `InfoQuery` 문구·자리 표시 값, `ForMove`·`ThrowPath`의 "파티가 아는 직선", `GuideTracker` 동작), IC-16 전체(`BotRunResult.RejectedCommands`·`Fingerprints` 요약값, `BalanceSummary`·`BalanceMetric` 멤버와 지표 Id, 봇 규칙 9), IC-18 P15 정보 패널 메모(O-2). 공개 시그니처 변경은 없다(IC-15·IC-16은 계획 문구를 코드로 바꿈).
> **계약 동기화 9(SPIRITDEPTHS-046)**: 승인·병합된 P15(SPIRITDEPTHS-017, 리뷰 017 "계약 갱신 필요" 1~9·W-6~W-8·4회차 W4-2, Unity CI 빌드 보고 017)와 엔진 포화 SPIRITDEPTHS-041(리뷰 041 "계약 갱신 필요" 1~8), 밸런스 기획 SPIRITDEPTHS-043(리뷰 043 W-6, 후속 3의 architect 몫)을 코드·기획에서 옮겼다. 바뀐 곳: IC-01 `Deck` 계수기 포화, IC-05 `LightBand.Dim` 범위 문구(`lightDim` 150), IC-07 `AddCreature`의 한도 null·호출자 처리·엔진 한계 상수(AD-66), IC-10d·IC-10e·IC-10g HP·perm 포화와 hp% long 계산, IC-12 `CreateWild` null, IC-13 `SessionTestHooks.Spawn` 한도 예외, IC-14b 값 범위(`hp` ≤ 2^30, 생물 `id` < `nextCreatureId`, 동결 덱 쌍), IC-15 **새 공개 `Targeting.KnownLine`**(AD-63 — 047이 구현)·조준 미리보기 = Core 기하, IC-18 P15 공개 표면 전체(커서 상시 청취자·층 순서·호버·시계·이름 — AD-60), 알림·커서 안내 자리(AD-61), **설계 결정 (a)~(f)** — 실행 아이템 아이콘 `UiItem.Sprite`(AD-62), Label 배경 스타일 없음(AD-61), HUD 기술 버튼 조준(AD-64), 타이틀·스타터 모달 게이팅(AD-65), `SoundBoard` 음량 읽기 — 그리고 `StartRun`의 AD-55 "아직 구현 안 됨" 삭제(017이 구현). 그때 047 몫으로 표시한 멤버는 SPIRITDEPTHS-047이 이 시그니처 그대로 구현했다 — 표시는 계약 동기화 11에서 지웠다. 리뷰 046 수정: `KnownLine`은 본 적 없는 칸을 열림으로 본다(커서 화면 동작 그대로, `KnownHit`·`ForMove` 불변 — AD-63), 커서·선택 대기 창의 `Close()` 의미(AD-60 ①), IC-14b `SaveStatus`의 AD-55 구현됨, `HpLimit` 목록에서 `SetLevel` 뺌, `IconOf`의 `!= null` 비교, `SoundBoard` 음량 읽기 = AD-67.
> **계약 동기화 10(SPIRITDEPTHS-050)**: 밸런스 1차 SPIRITDEPTHS-045(리뷰 045 1·2회차 "계약 갱신 필요" 1~7 — 045 브랜치 코드, QA 중·미병합)와 기획 SPIRITDEPTHS-049(리뷰 049 "계약 갱신 필요" 1~4 + 재검토 추가분)를 옮겼다. 바뀐 곳은 IC-16뿐이다: **새 공개 `BotRunResult.LightDim`**(internal 생성자 마지막 인자 `int lightDim`), `BalanceReport.Aggregate`의 lightDim 혼합 `ArgumentException`, `dim_no_fruit_rate` 이름 형식, `Decide` 주석·Validate 예외(규칙 9의 거부될 `Move` → `Search` → `Wait`), "봇 결정성·상태"(현재 시각 + 층 도착 시각, 결정마다 다시 계산, 작업 공간 `DistanceField` 셋), 규칙 문단(희미 규칙, 9번 봉인 탐색 ①~⑥, 보스 층, 일반 층만의 수치 한계), F-025 AC-06~AC-08 시험 자리. 기준은 CONTENT §13.2다. IC-05 `LightChangedEvent`·`LightBand`의 `lightDim` 150 문구는 계약 동기화 9에서 이미 고쳐져 있어 확인만 했다(Docs/tech에 `lightDim` 100 없음). 공개 시그니처 변경은 `LightDim` 추가 하나(추가만 — 기존 호출자 영향 없음, 생성자는 internal), 새 internal은 `ReferenceBot.CoverSpots`(시험 훅). 리뷰 050 수정: internal 목록에 `CoverSpots`, 규칙 1 점수 800의 조건(위력 0·Self·Ally), 매듭 이름(단단·날쌘·공명), `BotRunner` 예외(db null, `count` < 0), AC-08 범위 규칙은 F-025 AC-08이 기준.
> **계약 동기화 11(SPIRITDEPTHS-052)**: 병합된 SPIRITDEPTHS-047(리뷰 047 "계약 갱신 필요" 1~7)과 리뷰 050 W2-1·W2-2를 코드에서 옮겼다. 바뀐 곳: IC-18 `CursorWindow` 닫기 규칙(리뷰 046 W2-1의 최종 규칙 — `Close(WindowId.Cursor)` = 어떻게 시작했든 지금 고르기를 끝냄, 고르기가 없으면 아무 일도 없음, `IsOpen` 불변 — AD-60 ①)과 그것을 적은 `IWindow`·`WindowContext.CloseAll`·P15 계약 메모 문구, `WindowBase.Opened`(protected get/set)를 시그니처에 더함, `CursorWindow.KnownLine` 줄 삭제(047이 지움 — `Targeting.KnownLine`이 대신함), IC-15 `Targeting.KnownLine`·IC-18 `UiItem.Sprite`·`UiRoot.IconOf`·`SoundBoard.BgmVolume`/`SfxVolume`의 "047 몫" 표시를 지우고 확정 문구로(`IconOf`는 소스의 가짜 null을 진짜 null로, 음량은 get + private set), IC-16 AC-08 (b) 끊김 조건(목표가 있는 9번 명령도 끊음 — 리뷰 050 W2-1), `CoverSpots` 훑는 순서(주어진 순서 — 리뷰 050 W2-2), 같은 요약의 수치 한계 제외 목록에 꽁꽁인 동료와의 자리 바꾸기 거부로 낸 `Search`(기획 SPIRITDEPTHS-054 — F-025 AC-08 (a)(b)·CONTENT §13.2 9번, 리뷰 049 W-2; 054 미병합 브랜치 문구 기준). 공개 시그니처 변경 없음(`Opened`는 이미 코드에 있던 protected 멤버를 적은 것, `CursorWindow.KnownLine`은 047이 이미 지움).
> 이름 규칙(AD-20): 타입 이름은 네임스페이스 마디와 같으면 안 되고(ARCHITECTURE §2.1 목록), Runtime에서 `UnityEngine`·`System` 타입과 겹치면 안 된다. 위험한 모양은 scratch 컴파일(netstandard2.1, C# 9)로 확인했다: `State` 네임스페이스 + `World` 타입, `…Rules` 클래스, `InternalsVisibleTo`(dotnet `Core.Tests`), `MarkInstalled` + 구현 없는 partial, `using` 별칭으로 가려진 타입 쓰기, `[Explicit]` Sim 필터.

## 목차

| ID | 계약 | 위치 | 작업 |
|---|---|---|---|
| IC-01 | 시각·좌표·방향·난수·덱·지형 종류(`Tile`) | `Core/Util/` | P01 |
| IC-02 | JSON | `Core/Json/` | P01 |
| IC-03 | 콘텐츠 정의·로더·검증기 | `Core/Content/` | P01 |
| IC-04 | 명령·거부 사유 | `Core/Commands/` | P01 |
| IC-05 | 이벤트 | `Core/Events/` | P01 |
| IC-06 | 지도·시야·경로·직선·한 칸 다가가기 | `Core/Map/` | P03 |
| IC-07 | 월드 상태 모델(+ internal 생성·변경 API) | `Core/State/` | P03 |
| IC-08 | `RuleSet`·확장 지점·설치 partial·설치 표시 | `Core/State/`, `Core/Session/` | P03, P04 |
| IC-09 | 세션·턴 엔진·이동·능력치 | `Core/Session/`, `Core/Rules/Movement/`, `Core/Rules/Stats/` | P03, P04 |
| IC-10 | 규칙 모듈 공개 API | `Core/Rules/*` | P05, P08, P09, P10 |
| IC-11 | AI | `Core/Ai/` | P06 |
| IC-12 | 생성 | `Core/Gen/` | P07 |
| IC-13 | 시험 구성 API (FEATURE_SPECS 공통 표기, 재출현·제거 훅) | `Core/Testing/` | P04 |
| IC-14 | 호스트·세이브·기록 | `Core/Session/`, `Core/Save/` | P04, P10 |
| IC-15 | 정보 조회·자동 조준·가이드 | `Core/Query/`, `Core/Guides/` | P11 |
| IC-16 | 기준 봇·밸런스 | `Core/Bot/` | P11 |
| IC-17 | 미디어(픽셀아트·합성) | `Core/Media/` | P12 |
| IC-18 | Runtime 계약(앱·시험 접점·설치·IMGUI 항목 모델·배치·ShotTour) | `Scripts/` | P12, P14, P15 |
| IC-19 | 입력 규칙 Core 변경(밟아서 줍기·계단 Travel·`Approach`·쉬기·프로필 설정·문구·공격 대상 순서) — 계약 동기화 12 | `Core/Commands/`, `Core/Events/`, `Core/Session/`, `Core/Save/ProfileCodec`, `Core/Query/Targeting` | 058(`Move(d, pickup)` 표면·IC-19d), 059(나머지) |
| IC-20 | 미디어 확장(클립·크기 등급·세트 규칙·지역 조각·소리 감쇠/필터/에코·곡 목록) — 계약 동기화 12 | `Core/Media/` | 060, 064, 066 |
| IC-21 | 연출 층 Runtime(Fx·클립 재생·입력 버퍼·키 표·공격 대상·이어 가기·알림 줄·소리·보드 층·픽셀 UI·화면 전환·설정 적용) — 계약 동기화 12 | `Scripts/` | 058~068 |

---

## IC-01 시각·좌표·방향·난수·덱 (`SpiritDepths.Core.Util`, P01)

```csharp
public readonly struct GameTime : IEquatable<GameTime>, IComparable<GameTime>
{
    public const int QuartersPerTurn = 4;
    public GameTime(int quarters);
    public int Quarters { get; }
    public static readonly GameTime Zero;
    public static GameTime FromTurns(int turns);                 // 정수 턴
    public static GameTime FromDouble(double turns);             // 0.25의 정수배가 아니면 ArgumentException (시험 편의용)
    public double AsDouble { get; }
    public bool IsWhole { get; }                                 // Quarters % 4 == 0
    public int FloorTurns { get; }                               // 내림
    public GameTime CeilWhole();                                 // 정수면 자기, 아니면 다음 정수 (R-021 a = 도착 시각 올림)
    public static GameTime operator +(GameTime a, GameTime b);
    public static GameTime operator -(GameTime a, GameTime b);
    // == != < > <= >= , Equals, GetHashCode, CompareTo
    public override string ToString();                           // "37.5", "2", "0.25" (InvariantCulture, 불필요한 0 없음)
}

public readonly struct Pos : IEquatable<Pos>
{
    public Pos(int x, int y);
    public int X { get; }
    public int Y { get; }
    public Pos Step(Dir d);
    public static int Chebyshev(Pos a, Pos b);                   // 거리 (공통 약속)
    public static int DistSq(Pos a, Pos b);                      // dx² + dy²
    public static int CompareYX(Pos a, Pos b);                   // (y, x) 오름차순 비교 — 굴림 순서·후보 정렬
    public static bool operator ==(Pos a, Pos b);                // X·Y가 같음 (리뷰 003에서 승인된 추가분)
    public static bool operator !=(Pos a, Pos b);
    // Equals(Pos), Equals(object), GetHashCode
    public override string ToString();                           // "(3,2)" (InvariantCulture)
}

public enum Dir { N = 0, NE = 1, E = 2, SE = 3, S = 4, SW = 5, W = 6, NW = 7 }   // = 방향 고정 순서

/// 지형 종류. Util에 둔다 — 이벤트(TileChangedEvent, P01)와 지도(P03)가 함께 쓰므로 (리뷰 002 M-02).
public enum Tile : byte
{
    Wall, Floor, Door, TallGrass, ShortGrass, Water, StairsUp, StairsDown, SecretDoor, Spring, SpringDry, Ash
}
// Pillar(P)는 Wall. Ash = 잿더미 장식(규칙상 Floor와 같음). SecretDoor = 숨은 비밀 문(드러나면 Door로 바뀜).
// 문 열림은 상태가 아니라 "그 칸에 생물이 있음"에서 나온다(R-003).

public static class Tiles
{
    public static bool Passable(Tile t);          // Wall, SecretDoor → false
    public static bool IsFloorLike(Tile t);       // Floor, ShortGrass, TallGrass, Water, Ash, Spring, SpringDry (아이템·생물·함정 배치 후보 판단용)
    public static bool BlocksSightBase(Tile t);   // Wall, SecretDoor, TallGrass, Door(닫힘일 때 — 호출자가 점유로 판단)
    public static bool BlocksLineBase(Tile t);    // Wall, SecretDoor, Door(닫힘일 때)
}

public static class Dirs
{
    public static IReadOnlyList<Dir> All { get; }                // N, NE, E, SE, S, SW, W, NW
    public static int Dx(Dir d);                                 // 동 +1
    public static int Dy(Dir d);                                 // 남 +1 (북 = y − 1)
    public static bool TryBetween(Pos from, Pos to, out Dir d);  // 인접(거리 1)일 때만 true
}

public static class IntMath
{
    public static int FloorDiv(long a, long b);                  // 음수 없음 가정, b > 0
    public static int Clamp(int v, int lo, int hi);
    public static int Pct(int v, int pct);                       // floor(v × pct / 100)
}

/// PCG32 XSH-RR (O'Neill). 정수 연산만, 플랫폼 독립.
public sealed class Pcg32
{
    public Pcg32(ulong state, ulong inc);                        // 복원용 (inc는 홀수)
    public static Pcg32 Seed(ulong initState, ulong initSeq);    // pcg32_srandom_r: state=0; inc=(initSeq<<1)|1; Next(); state+=initState; Next();
    public ulong State { get; }
    public ulong Inc { get; }
    public uint NextUInt();   // old=state; state=old*6364136223846793005+inc; x=(uint)(((old>>18)^old)>>27); r=(int)(old>>59); return (x>>r)|(x<<((-r)&31));
    public int NextBelow(int n);  // n ≤ 0 → ArgumentOutOfRangeException. threshold=(0u-(uint)n)%(uint)n; do r=NextUInt() while r<threshold; return (int)(r%(uint)n)
    public Pcg32 Clone();
}

public enum StreamKind { Gen = 1, Progress = 2, Setup = 3, Cosmetic = 4 }

public static class Seeds
{
    /// x = ((ulong)runSeed << 32) ^ ((ulong)(uint)kind << 16)
    ///     ^ unchecked((ulong)(uint)a * 0x9E3779B97F4A7C15UL) ^ unchecked((ulong)(uint)b * 0xC2B2AE3D27D4EB4FUL);
    /// initState = SplitMix64(x); initSeq = SplitMix64(x + 1);
    /// SplitMix64(s): z = s + 0x9E3779B97F4A7C15; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9; z = (z ^ (z >> 27)) * 0x94D049BB133111EB; return z ^ (z >> 31);
    public static Pcg32 Create(uint runSeed, StreamKind kind, int a = 0, int b = 0);
}

/// 굴림 흐름 하나. 시험용 강제 값은 Progress 흐름에서만.
public sealed class RngStream
{
    public RngStream(StreamKind kind, Pcg32 core);
    public StreamKind Kind { get; }
    public Pcg32 Core { get; }                                   // 저장용 상태 접근
    public int D100();               // 강제 값 우선(1..100 아니면 InvalidOperationException), 없으면 1 + Core.NextBelow(100)
    public int Variance();           // 강제 값 우선(90..110 검사), 없으면 90 + Core.NextBelow(21)
    public bool Chance(int pct);     // D100() <= pct (pct 100이어도 굴림을 소비)
    public int Below(int n);         // 균등. 강제 값을 쓰지 않음
    public T Pick<T>(IReadOnlyList<T> list);                     // list[Below(list.Count)], 빈 목록 → ArgumentException
    public void Force(params int[] values);                      // Kind != Progress → InvalidOperationException. 뒤에 이어 붙임
    public int ForcedRemaining { get; }
    public void ClearForced();
}

public sealed class DeckCard
{
    public DeckCard(string id, int weight);                      // id null → ArgumentNullException, weight < 1 → ArgumentOutOfRangeException
    public string Id { get; }
    public int Weight { get; }
    public int Remaining { get; }                                // 공개 읽기 전용 (setter는 internal — Deck만 바꿈)
}

/// 덱(R-021·R-024·R-025·§7.2·§8·§9). 카드 순서 = 정의 순서.
public sealed class Deck
{
    public Deck(IEnumerable<DeckCard> cards);                    // weight 합 > 0
    public IReadOnlyList<DeckCard> Cards { get; }
    public int Size { get; }                                     // weight 합
    public int Remaining { get; }
    public int DrawCount { get; }                                // 지금까지 뽑은 장 수 (C-02 진단, 저장됨). int.MaxValue(internal MaxDrawCount)에서 멈춤(041)
    public int RefillCount { get; }                              // DrawCount가 멈춘 뒤로는 함께 멈춤(동결 중 다시 채워도 세지 않음, 041)
    public string Draw(RngStream rng);                           // r = rng.Below(Remaining) → 정의 순서 누적 → 1장 감소 → Remaining==0이면 즉시 다시 채움(AD-04)
    public Deck Clone();
    public void Restore(IReadOnlyList<int> remaining, int drawCount, int refillCount);   // 세이브 복원
}
```

- **덱 계수기 포화(SPIRITDEPTHS-041, 리뷰 041 계약 3 — 편집된 저장 전용)**: `DrawCount`가 `int.MaxValue`에 닿으면 그 뒤 `Draw`는 카드를 뽑고 비면 다시 채우지만 두 계수기는 더 바뀌지 않는다 — `RefillCount`는 그때 값 `int.MaxValue / Size`에 머문다. 합법 플레이는 한참 아래다(뽑기는 층 생성·재출현·드롭마다, 게임 시각에 묶임). 저장 규칙은 internal `Deck.CountersMatch(draws, refills)`(디코더 4단계): 보통은 draws = refills × Size + (Size − Remaining), **동결 쌍**은 draws = int.MaxValue ⇒ refills = int.MaxValue / Size(남은 수 무관). `MaxDrawCount`·`CountersMatch`는 internal(계약 표면 아님 — DS-20 규칙으로만 기재).
- 시험 벡터(P01이 고정): `Seeds.Create(1, StreamKind.Progress)`의 첫 5개 `NextUInt()`를 P01이 계산해 `GT/Util/Pcg32Tests`에 리터럴로 넣는다. 이후 이 값이 바뀌면 모든 시드 결과가 바뀌므로 **계약 변경**이다.

## IC-02 JSON (`SpiritDepths.Core.Json`, P01)

```csharp
public enum JsonKind { Null, Bool, Number, String, Array, Object }

public sealed class JsonValue
{
    public JsonKind Kind { get; }
    public bool AsBool { get; }                                  // 종류가 다르면 JsonException(Path 포함)
    public string AsString { get; }
    public string NumberText { get; }                            // 원문 그대로 ("4.5", "-3")
    public long AsLong { get; }                                  // 정수가 아니면 JsonException
    public int AsInt { get; }
    public int AsTenths { get; }                                 // "4.5" → 45, "4" → 40. 소수 2자리 이상 → JsonException (성장률 전용)
    public double AsDouble { get; }                              // double.Parse(NumberText, NumberStyles.Float, InvariantCulture). NaN·Infinity·범위 밖 → JsonException. Media(DS-30~32)와 시험 표시용 — 규칙 수치에 쓰지 않음(AD-15)
    public IReadOnlyList<JsonValue> Items { get; }               // Array
    public IReadOnlyList<KeyValuePair<string, JsonValue>> Members { get; }   // Object, 원문 순서 유지
    public JsonValue this[string key] { get; }                   // 없으면 null
    public bool Has(string key);
    public string Path { get; }                                  // "species[3].growth.hp" (오류 메시지용)

    // 팩토리 이름에 Make를 붙인다 — `Array`·`String`·`Object`라는 멤버는 클래스 안에서 System.Array 등을 가린다(CS0119, AD-20)
    public static JsonValue MakeNull();
    public static JsonValue MakeBool(bool b);
    public static JsonValue MakeNumber(long v);
    public static JsonValue MakeString(string s);                // s null → ArgumentNullException (JSON null은 MakeNull)
    public static JsonValue MakeArray(IEnumerable<JsonValue> items);   // items null → ArgumentNullException, null 항목 → ArgumentException (MakeNull 사용)
    public static JsonValue MakeObject(IEnumerable<KeyValuePair<string, JsonValue>> members);   // 중복 키·null 키·null 값 → ArgumentException, members null → ArgumentNullException
}

public static class JsonReader
{
    public static JsonValue Parse(string text);                  // RFC 8259. 중복 키·주석·후행 쉼표·NaN → JsonException. 숫자 해석은 InvariantCulture
}

public sealed class JsonException : Exception
{
    public JsonException(string message, int line, int column);  // 해석(문법) 오류. Message = "line L, column C: …", JsonPath = ""
    public JsonException(string message, string jsonPath);       // 값 접근 오류(종류 다름·정수 아님 등). Message = "<path 또는 (root)>: …", Line = Column = 0
    public int Line { get; }                                     // 1부터, 해석 오류일 때 (접근 오류면 0)
    public int Column { get; }                                   // 1부터(UTF-16 코드 단위), 접근 오류면 0
    public string JsonPath { get; }                              // 접근 오류의 값 경로, 해석 오류·루트면 ""
}

public static class JsonWriter
{
    public static string Write(JsonValue v, bool pretty = false); // 정식: 멤버 순서 그대로, 공백 없음, 문자열 이스케이프 \" \\ \n \r \t \uXXXX(제어 문자만), 한글은 그대로
}

/// 정식 JSON을 만드는 도우미 (세이브·프로필). 멤버는 Add 순서 그대로.
/// 모든 Add 오버로드: 중복 키(서수 비교) → ArgumentException, key null → ArgumentNullException (MakeObject와 같은 키 규칙)
public sealed class JsonObjectBuilder
{
    public JsonObjectBuilder();                                  // (암시적 기본 생성자)
    public JsonObjectBuilder Add(string key, long v);
    public JsonObjectBuilder Add(string key, bool v);
    public JsonObjectBuilder Add(string key, string v);          // null → JSON null
    public JsonObjectBuilder Add(string key, JsonValue v);       // null → JSON null
    public JsonValue Build();
}
```

## IC-03 콘텐츠 (`SpiritDepths.Core.Content`, P01)

모든 정의 클래스는 불변(생성자 + 읽기 전용 프로퍼티). 필드 의미·JSON 키는 DATA_STRUCTURE DS-1~DS-16과 1:1이다. 아래는 요약 시그니처.

생성자 규칙(리뷰 003 승인, 구현 기준):
- 정의 클래스(`ElementDef`, `StatBlock`, `GrowthBlock`, `LearnEntry`, `BossPhaseDef`, `SpeciesDef`, `MoveEffectDef`, `MoveDef`, `StatusDef`, `ItemDef`, `TrapDef`, `NamePoolEntry`, `NamePools`, `WeightedId`, `FloorDef`, `RegionDef`, `RoomTypeDef`, `LayoutDef`, `ItemCount`, `KindDeckDef`, `GuaranteeBundleDef`, `ItemDecksDef`, `BossDef`, `ProgressionDef`, `GuideDef`)는 **공개 생성자 하나**를 가지며 **인자 순서 = 아래 필드 순서**, 인자 이름 = 필드 이름의 camelCase(C# 키워드는 `@base`, `@params`). 계산 프로퍼티 `ElementDef.IsPlain`·`MoveDef.IsBump`는 인자가 아니다. 예: `new SpeciesDef(id, name, elementId, stage, evolvesToId, evolvesFromId, @base, growth, fast, fleeThresholdPct, recruitable, learnset, isStarter, starterOrder, bossPhases, bossDisplayLevel, bossScriptId)`.
- 생성자는 값을 검증하지 않는다(검증은 `ContentValidator`). 목록·사전 인자는 읽기 전용 복사본으로 보관한다(null → 빈 목록/사전).
- `ContentDb` 생성자는 `internal`(로더만 만든다). `ContentError(file, path, message)`, `ContentException(errors)`, `BalanceDef(values)`, `ElementChart(ring, strong, normal, weak)`는 공개(아래).

```csharp
public enum StatKind { Hp, Atk, Def, Agi }
public enum SpeciesStage { First, Second, Single, Boss }
public enum MoveShape { Melee, Bolt, Beam, Burst, Self, Ally, Summon }   // 근접·탄·줄기·퍼짐·자신·아군·소환
public enum ItemCategory { Dew, Charm, Fruit, Ribbon, Knot, Special }
public enum StatusTiming { Turns, Actions }
public enum FloorKind { Normal, Boss }

public sealed class ElementDef { string Id; string Name; string ColorHex; string ImmuneStatusId /* null 가능 */; bool IsPlain /* 계산: Id == PlainId */;
                                 public const string PlainId = "plain"; }
public sealed class ElementChart
{
    public ElementChart(IEnumerable<string> ring, int strong, int normal, int weak);   // elements.json ring·multipliers (F-004 AC-13 시험용 고리도 이것으로)
    public IReadOnlyList<string> Ring { get; }                           // water, fire, ice, earth, electric
    public int Strong { get; }                                           // 150
    public int Normal { get; }                                           // 100
    public int Weak { get; }                                             // 67
    public int Multiplier(string attackElement, string defendElement);   // ring[i] → ring[(i+1)%n] = Strong, 반대 방향 = Weak, 나머지 Normal.
                                                                         // plain 공격(또는 plain 방어)은 항상 Normal. ring에도 plain에도 없는 인자(null 포함) → ArgumentException
}

public sealed class StatBlock { int Hp; int Atk; int Def; int Agi; int Get(StatKind k); }
public sealed class GrowthBlock { int HpTenths; int AtkTenths; int DefTenths; int AgiTenths; int GetTenths(StatKind k);
                                  public static readonly GrowthBlock Zero; /* (0,0,0,0) — 보스 성장 */ }
public sealed class LearnEntry { int Level; string MoveId; }
public sealed class BossPhaseDef { string ElementId; IReadOnlyList<string> Moves; int AtkPct; /* 100 또는 120 */ }
public sealed class SpeciesDef
{
    string Id; string Name; string ElementId; SpeciesStage Stage;
    string EvolvesToId /* null */; string EvolvesFromId /* 로더가 채움, null */;
    StatBlock Base; GrowthBlock Growth /* 보스는 0 */; bool Fast; int? FleeThresholdPct; bool Recruitable;
    IReadOnlyList<LearnEntry> Learnset; bool IsStarter; int StarterOrder /* 스타터면 0..2, 아니면 −1 */;
    IReadOnlyList<BossPhaseDef> BossPhases /* 보스만, [1페이즈, 2페이즈] */; int BossDisplayLevel; string BossScriptId;
}

public sealed class MoveEffectDef { string Type; string StatusId; int Turns; int? ChancePct; int Pct; string SpeciesId; int Level; int Max; int Cap; }
public sealed class MoveDef
{
    string Id; string Name; string ElementId; MoveShape Shape; int Range; int Power; int? Accuracy /* null = 항상 성공 */;
    int Cooldown; bool BossOnly; IReadOnlyList<MoveEffectDef> Effects; bool IsBump /* 계산: Id == BumpId */;
    public const string BumpId = "bump";
}

public sealed class StatusDef
{
    string Id; string Name; bool IsBad; StatusTiming Timing; string ImmuneElementId /* null */; bool BossImmune;
    bool BossHalvedDuration; bool WildOnly; string IconColorHex; IReadOnlyDictionary<string,int> Params;  // tickPct, bossTickPct, agiDelta, atkPct, defPct, costPct, immuneTurns
}

public sealed class ItemDef { string Id; string Name; ItemCategory Category; bool Unidentified; int StackMax; string Description; IReadOnlyDictionary<string,int> Params; }
public sealed class TrapDef { string Id; string Name; string Description; IReadOnlyDictionary<string,int> Params; }
public sealed class NamePoolEntry { string Id; string Name; string ColorHex /* 무늬는 null */; }
public sealed class NamePools { IReadOnlyList<NamePoolEntry> DewColors; IReadOnlyList<NamePoolEntry> CharmGlyphs; }

public sealed class WeightedId { string Id; int Weight; }
public sealed class FloorDef
{
    int Floor; string RegionId; FloorKind Kind; int NormalRooms; int InitialWilds; int LevelMin; int LevelMax; int Traps;
    int RandomItemsMin; int RandomItemsMax; int SpecialRooms; int SecretRoomPct; int SleepPct;
    IReadOnlyList<WeightedId> SpawnDeck;   // Id = 종 ID 또는 "@unchosen1" / "@unchosen2"
    string BossSpeciesId;                  // 보스 층만
    public const string Unchosen1 = "@unchosen1";
    public const string Unchosen2 = "@unchosen2";
}
public sealed class RegionDef { string Id; string Name; IReadOnlyList<int> Floors; IReadOnlyList<WeightedId> RoomDeck; IReadOnlyList<WeightedId> TrapDeck; string PaletteId; string MusicId; }
public sealed class RoomTypeDef { string Id; string Name; string Kind /* normal | special | secret | end */; IReadOnlyDictionary<string,int> Params; }
public sealed class LayoutDef { int MapWidth; int MapHeight; int RoomMin; int RoomMax; int EndRoomMin; int EndRoomMax; int MinStairsWalk; int MinWildWalk; int TrapClearance; int MaxAttempts; }
public sealed class ItemCount { string ItemId; int Count; }
public sealed class KindDeckDef { ItemCategory Category; IReadOnlyList<WeightedId> Kinds; }
public sealed class GuaranteeBundleDef { IReadOnlyList<int> Floors; IReadOnlyList<ItemCount> Items; }
public sealed class ItemDecksDef
{
    IReadOnlyList<WeightedId> CategoryDeck;   // Id = "dew" | "charm" | …
    IReadOnlyList<KindDeckDef> KindDecks;
    IReadOnlyList<GuaranteeBundleDef> Bundles; string FloorFruitItemId; string LampItemId; IReadOnlyList<int> LampFloors;
    IReadOnlyList<ItemCount> StartBag; int DropChancePct;
}
public sealed class BossDef
{
    string SpeciesId; int Floor; IReadOnlyList<string> MapRows; Pos BossCell; Pos ArrivalCell; Pos? StairsCell /* 처치 후 계단, 없으면 null */;
    int Phase2HpPct; IReadOnlyList<ItemCount> Reward; int KillExp; bool Victory; string Phase2SelfStatusId; int Phase2SelfStatusTurns;
    string Phase2ForcedMoveId; bool Phase2ClearStatuses; IReadOnlyList<Pos> ExpectedAllyCells;
}
public sealed class ProgressionDef { int MaxLevel; int EvolveLevel; int NeedMul; int NeedAdd; int KillExpBase; IReadOnlyList<(int? maxDiff, int pct)> Decay; /* 마지막 행 maxDiff null */ }
public sealed class BalanceDef
{
    public BalanceDef(IEnumerable<KeyValuePair<string, int>> values);   // 읽기 전용 복사 (null → 빈 사전)
    public IReadOnlyDictionary<string, int> All { get; }
    public int Get(string key);                                  // DS-14 키 (없는 키·null → KeyNotFoundException)
}
public sealed class GuideDef { string Id; string Text; }

public sealed class ContentDb
{
    public ElementChart Elements { get; }
    public IReadOnlyList<ElementDef> ElementList { get; }
    public IReadOnlyList<SpeciesDef> SpeciesList { get; }        // 파일 순서
    public IReadOnlyList<MoveDef> MoveList { get; }
    public IReadOnlyList<StatusDef> StatusList { get; }
    public IReadOnlyList<ItemDef> ItemList { get; }
    public IReadOnlyList<TrapDef> TrapList { get; }
    public NamePools Names { get; }
    public IReadOnlyList<FloorDef> Floors { get; }               // 1..10
    public IReadOnlyList<RegionDef> Regions { get; }
    public string BossMusicId { get; }                           // regions.json `bossMusic` (DS-9)
    public IReadOnlyList<RoomTypeDef> RoomTypes { get; }
    public IReadOnlyList<WeightedId> SpecialRoomDeck { get; }
    public LayoutDef Layout { get; }
    public ItemDecksDef ItemDecks { get; }
    public IReadOnlyList<BossDef> Bosses { get; }
    public ProgressionDef Progression { get; }
    public BalanceDef Balance { get; }
    public IReadOnlyList<GuideDef> Guides { get; }
    public IReadOnlyList<SpeciesDef> Starters { get; }           // StarterOrder 순 (= 파일 순서)
    public SpeciesDef Species(string id);                        // 없으면(null 포함) KeyNotFoundException — 아래 조회 전부 같음
    public MoveDef Move(string id);
    public StatusDef Status(string id);
    public ItemDef Item(string id);
    public TrapDef Trap(string id);
    public FloorDef Floor(int number);
    public RegionDef Region(string id);
    public RoomTypeDef RoomType(string id);
    public BossDef BossForFloor(int floor);                      // 없으면 null
    public bool TryGetElement(string id, out ElementDef d);      // 없으면(null 포함) false, d = null
    public bool TryGetSpecies(string id, out SpeciesDef d);
    public bool TryGetMove(string id, out MoveDef d);
    public bool TryGetStatus(string id, out StatusDef d);
    public bool TryGetItem(string id, out ItemDef d);
    public bool TryGetTrap(string id, out TrapDef d);
    public bool TryGetRegion(string id, out RegionDef d);
    public bool TryGetRoomType(string id, out RoomTypeDef d);
    public int NeedExp(int level);                               // NeedMul × (level + NeedAdd) = 5 × (L + 1)
}
// ID 조회는 같은 ID의 첫 정의를 쓴다(중복은 검증기가 보고).

public interface IContentSource
{
    string Read(string fileName);                                // "species" → JSON 문자열. 없으면 null
}

public static class ContentFiles
{
    public static IReadOnlyList<string> All { get; }             // elements, species, moves, statuses, items, traps, names, floors,
                                                                 // regions, rooms, item_decks, bosses, progression, balance, guides
}

public sealed class ContentError
{
    public ContentError(string file, string path, string message);   // null 인자 → ""
    public string File { get; }                                  // 확장자 포함 "species.json"
    public string Path { get; }                                  // "species[3].growth.hp", 파일 전체 오류면 ""
    public string Message { get; }
    public override string ToString();                           // "species.json species[3].growth.hp: …" (Path가 ""이면 "species.json: …")
}

public sealed class ContentException : Exception
{
    public ContentException(IReadOnlyList<ContentError> errors); // 읽기 전용 복사 (null → 빈 목록)
    public IReadOnlyList<ContentError> Errors { get; }
}

public static class ContentLoader
{
    public static ContentDb Load(IContentSource source);         // 해석 + 모양 + ValidateData. 오류 ≥ 1 → ContentException
    public static ContentDb LoadUnchecked(IContentSource source, out IReadOnlyList<ContentError> errors);  // 시험·도구용
}

public enum BehaviourKind { MoveEffect, ItemEffect, StatusBehaviour, TrapEffect, RoomPainter, BossScript }

public interface IBehaviourCatalog
{
    bool Has(BehaviourKind kind, string id);
}

public static class ContentValidator
{
    public static IReadOnlyList<ContentError> ValidateData(ContentDb db);                         // DS의 "검증 규칙" 전부
    public static IReadOnlyList<ContentError> ValidateBehaviours(ContentDb db, IBehaviourCatalog catalog,
                                                                 params BehaviourKind[] kinds);  // kinds 비면 전부
}
```

## IC-04 명령 (`SpiritDepths.Core.Commands`, P01)

> **계약 동기화 12(SPIRITDEPTHS-057)**: `CommandKind.Approach`(맨 끝), `Command.Move(d, pickup)`·`Travel(cell, thenDescend)`·`Approach(wildId)`, `Pickup`·`ThenDescend` 속성, `ToString` 형식 셋을 더한다 — **IC-19a**. 아래 기존 내용은 바뀌지 않는다.

GAME_RULES "명령 목록"과 1:1.

```csharp
public enum CommandKind
{
    Move, UseMove, Wait, Rest, Search, PickUp, UseItem, ChooseItemTarget, Throw, Drop,
    Equip, Unequip, Descend, Travel, SetPartyMode, Focus, Release, LearnChoice
}

public enum PartyMode { Follow, Fight, Hold }                    // 따라와 / 싸워 / 기다려

public enum TargetKind { None, Creature, Cell }
public readonly struct TargetRef
{
    public TargetKind Kind { get; }
    public int CreatureId { get; }                               // Kind != Creature면 0
    public Pos Cell { get; }                                     // Kind != Cell이면 (0,0)
    public static TargetRef None { get; }                        // = default(TargetRef)
    public static TargetRef Creature(int id);
    public static TargetRef At(Pos cell);
    public override string ToString();                           // Creature "#5", Cell "(4,2)", None "none"
}

public enum ChoiceKind { Creature, ItemKind }
public readonly struct ChoiceRef : IEquatable<ChoiceRef>
{
    public ChoiceKind Kind { get; }
    public int CreatureId { get; }                               // Kind != Creature면 0
    public string ItemId { get; }                                // Kind != ItemKind면 null
    public static ChoiceRef Creature(int id);                    // 단련 부적 후보
    public static ChoiceRef ItemKind(string itemId);             // 감정 부적 후보. itemId null → ArgumentNullException
    public static bool operator ==(ChoiceRef a, ChoiceRef b);    // Kind·CreatureId·ItemId(Ordinal) 비교
    public static bool operator !=(ChoiceRef a, ChoiceRef b);
    // Equals(ChoiceRef), Equals(object), GetHashCode
    public override string ToString();                           // Creature "#2", ItemKind는 ItemId 그대로 ("spark_dew")
}

public sealed class Command
{
    public CommandKind Kind { get; }
    public Dir Dir { get; }                 // Move
    public int Slot { get; }                // UseMove 1..3, LearnChoice 1..3 또는 LearnSkip
    public Pos? Cell { get; }               // UseMove 대상 칸, Throw, Travel
    public int BagSlot { get; }             // UseItem, Throw, Drop, Equip (0..15)
    public TargetRef Target { get; }        // UseItem
    public int CreatureId { get; }          // Equip·Unequip(파티원), Focus(야생), Release(동료), LearnChoice(파티원)
    public PartyMode Mode { get; }          // SetPartyMode
    public ChoiceRef Choice { get; }        // ChooseItemTarget

    public const int LearnSkip = 0;
    public static Command Move(Dir d);
    public static Command UseMove(int slot, Pos? target = null);
    public static Command Wait();
    public static Command Rest();
    public static Command Search();
    public static Command PickUp();
    public static Command UseItem(int bagSlot, TargetRef target = default);
    public static Command ChooseItemTarget(ChoiceRef choice);
    public static Command Throw(int bagSlot, Pos cell);
    public static Command Drop(int bagSlot);
    public static Command Equip(int bagSlot, int memberId);
    public static Command Unequip(int memberId);
    public static Command Descend();
    public static Command Travel(Pos cell);
    public static Command SetPartyMode(PartyMode m);
    public static Command Focus(int wildId);
    public static Command Release(int allyId);
    public static Command LearnChoice(int memberId, int slotOrSkip);
    public override string ToString();      // 로그·실패 메시지용 (아래 형식 표)
}

/// R-029 + 개발 중 전용 NotSupported (처리기가 아직 설치되지 않은 명령. P11 완전성 시험 뒤에는 나오면 안 됨)
public enum RejectReason
{
    None = 0, Blocked, Icebound, NoTarget, OnCooldown, NoMove, NotRecruitable, PartyFull, BagFull, NothingHere,
    NotOnStairs, NoPath, EnemyInSight, LearnPending, ItemChoicePending, RunEnded, InvalidItemTarget,
    NoChoicePending, InvalidChoice, NotSupported
}
```

`Command` 세부(리뷰 003 승인, 구현 기준):
- 생성자는 private — 팩토리로만 만든다. 팩토리는 규칙 범위(슬롯 1..3, 가방 0..15 등)를 검사하지 않는다. 잘못된 명령은 세션이 거부한다(R-029).
- **그 종류가 쓰지 않는 필드의 값**: `Slot`·`BagSlot`·`CreatureId` = **−1**, `Cell` = `null`, `Target` = `TargetRef.None`, `Dir` = `Dir.N`, `Mode` = `PartyMode.Follow`, `Choice` = `default(ChoiceRef)`. (`LearnChoice`의 `Slot` 0은 `LearnSkip`이지 미사용이 아니다.)
- `UseMove(slot)`처럼 대상 칸이 없으면 `Cell` = `null`. `UseItem(bagSlot)`의 기본 대상은 `TargetRef.None`.
- `ToString()` 형식(정수는 InvariantCulture, 칸은 `Pos.ToString()`, 생물은 `#id`):

| 종류 | 형식 | 예 |
|---|---|---|
| Move | `Move(<Dir>)` | `Move(E)` |
| UseMove | `UseMove(<slot>)` / 대상 칸이 있으면 `UseMove(<slot>,<cell>)` | `UseMove(1)`, `UseMove(1,(4,2))` |
| UseItem | `UseItem(<bagSlot>)` / 대상이 있으면 `UseItem(<bagSlot>,<TargetRef>)` | `UseItem(3)`, `UseItem(3,#5)`, `UseItem(3,(4,2))` |
| ChooseItemTarget | `ChooseItemTarget(<ChoiceRef>)` | `ChooseItemTarget(#2)`, `ChooseItemTarget(spark_dew)` |
| Throw | `Throw(<bagSlot>,<cell>)` | `Throw(3,(4,2))` |
| Drop | `Drop(<bagSlot>)` | `Drop(3)` |
| Equip | `Equip(<bagSlot>,#<memberId>)` | `Equip(3,#1)` |
| Unequip·Focus·Release | `<Kind>(#<id>)` | `Unequip(#1)`, `Focus(#7)`, `Release(#2)` |
| Travel | `Travel(<cell>)` | `Travel((4,2))` |
| SetPartyMode | `SetPartyMode(<PartyMode>)` | `SetPartyMode(Fight)` |
| LearnChoice | `LearnChoice(#<memberId>,<slot>)` | `LearnChoice(#1,0)`, `LearnChoice(#1,2)` |
| Wait·Rest·Search·PickUp·Descend | `<Kind>()` | `Wait()` |

## IC-05 이벤트 (`SpiritDepths.Core.Events`, P01)

> **계약 동기화 12(SPIRITDEPTHS-057)**: `AutoStopReason`에 `TargetLost = 12`·`AwakeWild = 13`을 덧붙인다 — **IC-19b**. 이벤트 클래스·필드는 그대로.

```csharp
public abstract class GameEvent
{
    protected GameEvent(GameTime time);
    public GameTime Time { get; }
    public abstract EventKind Kind { get; }
}
public enum EventKind { /* 아래 표의 클래스 이름에서 "Event" 접미사를 뺀 것, 표 순서 */ }
```

모든 이벤트는 `sealed class <이름>Event : GameEvent`, 생성자 인자 = 표의 필드 순서, 필드는 읽기 전용 프로퍼티. 생물은 `int` Id로 가리키고, 사라진 뒤에도 Runtime이 그릴 수 있도록 필요한 값(종·칸·HpAfter)을 함께 싣는다.

생성자 규칙(리뷰 003 승인, 구현 기준):
- 각 이벤트 클래스는 **공개 생성자를 정확히 하나** 가진다: `(GameTime time, <표의 필드를 표 순서대로>)`. 인자 이름 = 필드 이름의 camelCase(예: `new HpChangedEvent(time, id, delta, hpAfter, maxHp, cause)`). 필드가 없는 이벤트(`VisionChanged`, `MapRevealed`)는 `(GameTime time)`.
- `Kind`는 같은 이름의 `EventKind` 값을 돌려준다(`EventKind` = 아래 표 순서: `RunStarted, FloorEntered, …, GuideTriggered, LogLine`).
- 목록 필드(`IReadOnlyList<…>`: `MoveUsed.Area`, `ItemThrown.Path`, `ItemShattered.AffectedIds`, `ItemChoiceRequired.Candidates`, `AlarmRaised.AffectedIds`)는 생성 시 **읽기 전용 복사본**으로 보관한다(null → 빈 목록). 그 밖의 인자는 검사하지 않고 그대로 싣는다(문자열 null 허용 — 예: `MoveLearned.ReplacedMoveId`).

| 클래스 | 필드 | 언제 |
|---|---|---|
| `RunStartedEvent` | `uint Seed, string StarterId` | 새 런 |
| `FloorEnteredEvent` | `int Floor, string RegionId, bool IsBoss, Pos Arrival` | 층 도착(그 단계의 마지막 규칙 이벤트) |
| `CreatureSpawnedEvent` | `int Id, string SpeciesId, Side Side, Pos Cell, SpawnReason Reason` | 재출현·소환 (층 생성 생물은 `FloorEntered` 뒤 `World`에서 읽음) |
| `CreatureMovedEvent` | `int Id, Pos From, Pos To, MoveKind How` | `Step`/`Swap`/`Teleport`/`Place`(도착 배치) |
| `DoorChangedEvent` | `Pos Cell, bool Open` | 문 열림·닫힘 |
| `TileChangedEvent` | `Pos Cell, Tile NewTile` | 풀 밟힘, 샘 마름, 비밀 문 드러남, 계단 생김 |
| `VisionChangedEvent` | — | 파티 시야·기억이 바뀐 걸음 뒤 (Runtime이 `World`에서 다시 읽음) |
| `MoveUsedEvent` | `int UserId, string MoveId, Pos? TargetCell, IReadOnlyList<Pos> Area` | 기술·기본 공격 시작 (연출용 범위·경로) |
| `AttackResolvedEvent` | `int UserId, int TargetId, string MoveId, bool Hit, bool AlwaysHit, int Damage, int Effectiveness, int HpAfter` | **공격 모양(근접·탄·줄기·퍼짐, 기본 공격 포함)의 적대 대상마다 하나**(빗나감 포함). 자신·아군·소환 모양 기술은 내지 않는다(AD-36). **순서 예외(CODING_CONVENTION §1.8, AD-36)**: 명중해 피해가 있으면 그 피해의 `HpChanged` **바로 앞**에 내고, `HpAfter` = 그 피해 **뒤** HP(= max(0, 앞 HP − Damage) — `ApplyDamage`가 min(amount, HP)만 빼므로 언제나 실제 값과 같다). 빗나감 → `Hit` false·`Damage` 0·`HpAfter` = 지금 HP. 위력 0 기술의 명중 → `Damage` 0·`HpAfter` = 지금 HP·`Effectiveness` = 100(보통 — R-007 공식을 쓰지 않으므로 "상성" 문구 없음). Effectiveness = 150/100/67(빗나감도 위력 > 0이면 상성표 값) |
| `HpChangedEvent` | `int Id, int Delta, int HpAfter, int MaxHp, HpCause Cause` | 모든 HP 변화(공격·그을음·재생·함정·빛·회복·흡수·레벨업·진화·부활·샘터·이슬·영입) |
| `StatusAppliedEvent` | `int Id, string StatusId, int Amount, bool Restarted` | Amount = 턴 또는 행동 수 |
| `StatusResistedEvent` | `int Id, string StatusId, ResistReason Reason` | `Immune`(속성·보스), `DazeImmune`(멍함 면역 구간) — 로그 "면역". 다시 적용 무시(`Weaker`)는 로그 없음 |
| `StatusRemovedEvent` | `int Id, string StatusId, RemoveReason Reason` | `Expired`/`Water`/`Soaked`/`Damage`/`Item`/`Shrine`/`Revive`/`Recruit`/`Phase` |
| `StatusTickedEvent` | `int Id, string StatusId` | 그을음·재생 틱 (HP는 `HpChanged`) |
| `CreatureFaintedEvent` | `int Id, string SpeciesId, Side Side, Pos Cell, HpCause Cause` | 쓰러짐. Cause = 그 HP를 0으로 만든 피해의 원인(AD-35 — 규칙은 문장을 만들 수 없다. 주인공 패배의 사인 문장은 `RunEnded.Cause`·`Run.DeathCause`) |
| `CreatureRevivedEvent` | `int Id, int HpAfter` | 되살림 등잔 |
| `CreatureRemovedEvent` | `int Id, RemovalReason Reason` | `Fainted`/`Released`/`SummonDispelled` |
| `AiStateChangedEvent` | `int Id, WildAiState From, WildAiState To` | 야생·보스 AI 전환("!" 표시) |
| `ExpGainedEvent` | `int Id, int Amount, int ExpAfter` | `ExpAfter` = 경험치를 더한 **직후** 값 — 이어지는 레벨업(need 차감)·동료 상한(need − 1로 자름) **적용 전**, 최대 레벨이면 0(AD-46, 리뷰 010 W-8). 최종 값은 단계 뒤 `Creature.Exp`. 동료 상한으로 잘린 것은 따로 이벤트가 없다 |
| `LeveledUpEvent` | `int Id, int Level, int MaxHpDelta` | |
| `MoveLearnedEvent` | `int Id, string MoveId, int Slot, string ReplacedMoveId` | Replaced = null이면 빈 칸에 |
| `LearnChoiceRequiredEvent` | `int Id, string MoveId` | 선택 대기 시작 |
| `LearnSkippedEvent` | `int Id, string MoveId, bool AlreadyKnown` | |
| `EvolvedEvent` | `int Id, string FromSpeciesId, string ToSpeciesId` | |
| `RecruitAttemptedEvent` | `int TargetId, int ChancePct, bool Success, int NewLevel` | 성공이면 `NewLevel` = 영입 뒤 레벨, 실패면 그 야생의 레벨. 이벤트 순서는 IC-10e |
| `AllyReleasedEvent` | `int Id` | 바로 뒤 `CreatureRemoved(Released)` → `VisionChanged` → (매듭이 가방에 안 들어가면) `ItemPlaced(BagOverflow)` (IC-10e) |
| `PartyModeChangedEvent` | `PartyMode Mode` | |
| `FocusChangedEvent` | `int? TargetId` | 지정·해제 |
| `ItemPickedUpEvent` | `string ItemId, int Count, int LeftOnFloor` | |
| `ItemPlacedEvent` | `Pos Cell, string ItemId, int Count, PlaceReason Reason` | `Drop`/`Loot`/`KnotFall`/`Reward`/`Thrown`/`BagOverflow` |
| `ItemUsedEvent` | `int UserId, string ItemId, int? TargetId` | 마시기·먹이기·먹기·읽기·건네기 |
| `ItemThrownEvent` | `string ItemId, Pos From, IReadOnlyList<Pos> Path, Pos Landing` | |
| `ItemShatteredEvent` | `Pos Center, string ItemId, IReadOnlyList<int> AffectedIds` | 던진 이슬 |
| `ItemIdentifiedEvent` | `string ItemId, bool ByElimination` | |
| `ItemChoiceRequiredEvent` | `string ItemId, IReadOnlyList<ChoiceRef> Candidates` | |
| `KnotChangedEvent` | `int MemberId, string NewKnotId, string OldKnotId` | Equip·Unequip |
| `LightChangedEvent` | `int Value, LightBand Band, bool Crossed` | **값이 바뀐 정수 시각**(`LightPhase`의 −1 — 빛 > 0일 때만, **빛 0에서는 내지 않음**, 주인공이 없거나 HP 0이면 감소도 없음)과 **열매**(`SurvivalRules.AddLight` — 값이 같아도 언제나, 예 500에서 먹음). Value = 바뀐 뒤 값, Band = 그 값의 단계 `Normal`/`Dim`(1~`balance.lightDim` — 데이터 값, SPIRITDEPTHS-043 뒤 150)/`Out`(0), Crossed = 바뀌기 전 값의 단계와 다름(AD-47) |
| `TrapTriggeredEvent` | `Pos Cell, string TrapId, int CreatureId` | |
| `TrapRevealedEvent` | `Pos Cell, string TrapId, RevealReason Reason` | `Manual`/`Search`/`Trigger` |
| `SecretDoorRevealedEvent` | `Pos Cell` | |
| `MapRevealedEvent` | — | 지도 부적 |
| `AlarmRaisedEvent` | `Pos Cell, IReadOnlyList<int> AffectedIds` | 경보 함정·부름 부적 |
| `BossPhaseChangedEvent` | `int BossId, int Phase, string ElementId` | |
| `BossDefeatedEvent` | `int BossId, string SpeciesId` | |
| `RunEndedEvent` | `RunResult Result, string Cause` | `Victory`/`Defeat` (`Abandon`은 호스트 기록만). **Session만** 낸다 — 런이 끝난 단계의 끝에 한 번, 그 단계의 마지막 규칙 이벤트(IC-09c "런 종료 알림", AD-35). Cause = 패배의 사인 문장(`Texts.DeathCause`, = `Run.DeathCause`), 승리 null |
| `CommandRejectedEvent` | `Command Command, RejectReason Reason` | 거부 (로그용) |
| `AutoStoppedEvent` | `AutoStopReason Reason` | Travel/Rest 멈춤. `AutoStopReason { NewWildSeen = 1, WildAdjacent = 2, PartyHurt = 3, LightBand = 4, GrowthOrChoice = 5, TrapEvent = 6, NoStep = 7, Arrived, RestFull, RestLimit, Interrupted }`(1~7 = F-023 조건 번호) |
| `GuideTriggeredEvent` | `string GuideId` | 호스트 관찰자(P11)가 덧붙임 |
| `LogLineEvent` | `string Text, LogCategory Category` | `LogWriter`가 단계 끝에 덧붙임. 줄을 내지 않는 종류·조건(`LogWriter.SilentKinds` 등)은 IC-09c "로그 침묵 규칙" |

보조 열거형(같은 네임스페이스, 전체 멤버·순서 = 코드. 값은 선언 순서의 기본값 0, 1, …이며 `AutoStopReason`만 명시 값):

```csharp
public enum Side { Hero, Ally, Wild }
public enum WildAiState { Sleeping, Wandering, Hunting, Investigating, Fleeing }
public enum SpawnReason { Respawn, Summon }                                   // 재출현·소환
public enum MoveKind { Step, Swap, Teleport, Place }                          // 걸음·자리 바꿈·순간이동·도착 배치(R-019)
public enum HpCause { Attack, Burn, Regrowth, Trap, Light, NaturalRegen, Heal, Drain, LevelUp, Evolve, Revive, Shrine, Dew, Recruit }
                                                                              // Recruit = R-015 성공 3단계(영입 시 최대·현재 HP 변경). 맨 끝에 덧붙임(이벤트는 저장되지 않음)
public enum ResistReason { Immune, DazeImmune, Weaker }                       // Immune(속성·보스)·DazeImmune → 로그 "면역", Weaker → 로그 없음
public enum RemoveReason { Expired, Water, Soaked, Damage, Item, Shrine, Revive, Recruit, Phase }   // 상태 끝남
public enum RemovalReason { Fainted, Released, SummonDispelled }              // 생물이 층에서 빠짐
public enum PlaceReason { Drop, Loot, KnotFall, Reward, Thrown, BagOverflow }
public enum LightBand { Normal, Dim, Out }                                    // Dim = 1..balance.lightDim(SurvivalRules가 데이터에서 읽음 — 043 뒤 150), Out = 0
public enum RevealReason { Manual, Search, Trigger }
public enum RunResult { None, Victory, Defeat, Abandon }                      // Abandon은 호스트 기록만
public enum AutoStopReason
{
    NewWildSeen = 1, WildAdjacent = 2, PartyHurt = 3, LightBand = 4, GrowthOrChoice = 5, TrapEvent = 6, NoStep = 7,   // F-023 조건 번호
    Arrived, RestFull, RestLimit, Interrupted                                 // = 8, 9, 10, 11
}
public enum LogCategory { Combat, Status, Growth, Party, Item, Trap, Floor, Boss, System, Reject }
```

(`Tile`은 IC-01 `Util`.)
`Side`와 `WildAiState`를 Events에 두는 이유: State가 Events를 참조하므로 순환을 피한다. 이벤트 필드 타입은 `Util`·`Commands`·`Events`의 것만 쓴다(Events → Util, Commands — P01 범위 안에서 컴파일됨).

## IC-06 지도 (`SpiritDepths.Core.Map`, P03)

```csharp
// Tile·Tiles는 IC-01(Util)에 있다.

/// 이름이 Grid가 아닌 이유: Runtime에서 UnityEngine.Grid와 CS0104 모호성 (AD-20, 리뷰 002 W-05)
public sealed class TileGrid
{
    public TileGrid(int width, int height, Tile fill);
    public int Width { get; }
    public int Height { get; }
    public int Version { get; private set; }      // SetTile마다 +1 (값이 같아도). Clone은 같은 Version의 새 객체
    //   **불변식(AD-50, SPIRITDEPTHS-033)**: 모든 지형 변경은 SetTile을 거치고 Version을 올린다. 시야 캐시와 DistanceField 지형 스냅숏
    //   (돌아다님 후보 WalkCandidate*, 야생 걸음 BFS의 스냅숏 길)이 (격자 객체, Version)으로 무효화를 판단한다 — TileGrid에 새 변경 멤버를 만들면
    //   반드시 Version을 올린다. 새 격자 객체(층 생성·Clone·복원)는 참조가 달라 따로 무효화된다. Version 넘침(2^32번 SetTile)은 고려하지 않는다
    public bool InBounds(Pos p);
    public int Index(Pos p);                      // y * Width + x. 격자 밖 → ArgumentOutOfRangeException (인덱서·SetTile도 같음)
    public Pos PosOf(int index);
    public Tile this[Pos p] { get; }
    public void SetTile(Pos p, Tile t);
    public TileGrid Clone();
}

public interface ISightBlocker { bool BlocksSight(Pos p); }       // 월드가 문 점유까지 반영해 구현(internal World.SightBlocker). 격자 안 칸에만 호출됨

/// 대칭 섀도캐스팅(Albert Ford의 공개 설명을 다시 구현). 결과: 원점 포함, d² ≤ radiusSq인 칸 중 보이는 칸.
public static class Fov
{
    public static void Compute(TileGrid grid, ISightBlocker blocker, Pos origin, int radiusSq, bool[] visibleOut);   // visibleOut 길이 = W×H, 먼저 false로 지움
}

/// 8방향 BFS 거리(대각 비용 1). 재사용 버퍼 — 계산마다 앞 결과를 덮어쓴다.
/// 세대 표식(SPIRITDEPTHS-027·031, ARCHITECTURE §11): 계산은 버퍼 전체를 지우지 않고 본 칸에만 그 계산의 세대를 찍는다. 표식이 지금 세대가 아닌 칸은
/// Unreachable로 읽힌다 — 그래서 생성 직후와 모든 계산 뒤에 그 계산이 닿지 않은 칸은 Unreachable이다. 세대가 int.MaxValue를 넘으면 표식을 모두
/// 지우고 1로 돌아간다. 방향 오프셋 표는 인스턴스 필드(정적 배열 아님, CODING_CONVENTION §1.4). 호출마다 할당 없음.
/// 스냅숏 작업 공간 둘(SPIRITDEPTHS-033, AD-44 ①②·AD-50): 지형 스냅숏(격자 객체·Version별 걸음 연결 성분과 성분별 바닥류 칸 (y, x) 목록 — 처음 쓸 때·
/// 격자나 Version이 바뀔 때만 다시 만듦)과 막힌 칸 스냅숏(BeginBlockedSnapshot). 둘 다 보통 계산과 **같은 답**을 더 싸게 낼 뿐이고 상태가 아니다
/// (저장·WorldJson·지문 밖). 배열·대리자는 버퍼마다 처음 한 번 할당, 그 뒤 호출마다 할당 없음.
public sealed class DistanceField
{
    public const int Unreachable = int.MaxValue;
    public DistanceField(int width, int height);                 // width·height ≤ 0 → ArgumentOutOfRangeException
    public int Width { get; }
    public int Height { get; }
    public void Compute(Pos goal, Func<Pos, bool> passable, Pos? stopWhenReached = null); // goal은 passable과 무관하게 시작점. stopWhenReached의 거리 + 1 층까지 퍼뜨린 뒤 멈춤.
    //   passable null → ArgumentNullException. **passable은 현재 상태의 순수 함수**여야 한다: 계산 한 번에 칸마다 많아야 한 번 불리고,
    //   호출 횟수·순서는 계약이 아니다(리뷰 027 계약 1). 거리 값은 보통 BFS와 정확히 같다
    public int this[Pos p] { get; }                              // 닿지 못한 칸·격자 밖 → Unreachable
    // ---- internal (Core 안 사용자) ----
    internal void ComputeForStep(TileGrid grid, Pos goal, Func<Pos, bool> blocked, Pos mover);   // StepPlanner 형태(클로저 할당 없음): passable(p) = p == mover || (지형 통과 && !blocked(p)), d(mover) + 1 층에서 멈춤
    //   **같은 객체 빠른 길(SPIRITDEPTHS-033)**: blocked가 이 버퍼의 BeginBlockedSnapshot이 돌려준 함수(ReferenceEquals)이고 grid가 그 Begin의 격자와 같은 객체면
    //   blocked를 부르지 않고 지형 스냅숏(먼저 현재 Version으로 맞춤)과 표시 배열에서 **같은 답**을 읽는다 — 거리 값은 함수를 칸마다 부른 것과 같다.
    //   다른 함수·다른 격자 → 보통 길(함수를 부름)
    internal void ComputeWalk(TileGrid grid, Pos goal, Pos? stopWhenReached);   // "걸음 거리": Wall·SecretDoor만 막음 (WalkDistance·PlaceArrivals·AllyBrain·Gen·ItemRules.BlinkDestination·WildBrain 대체 경로)
    //   두 형태 모두 grid 크기가 버퍼와 다르면 ArgumentException, grid·blocked null → ArgumentNullException. blocked도 순수 함수(위와 같음 —
    //   유일한 예외는 아래 막힌 칸 스냅숏 함수, AD-50)
    internal Func<Pos, bool> BeginBlockedSnapshot(TileGrid grid);   // "한 칸 다가가기"용 막힌 칸 스냅숏을 새로 시작하고 그 함수를 돌려준다(AD-44 ①, 사용처 AiActions.ApproachWild):
    //   blocked(p) = p가 격자 밖 || !Tiles.Passable(grid[p])(지형은 그때그때 읽음) || 이 Begin 뒤 MarkBlocked(p)됨. 함수 객체는 버퍼마다 하나(호출마다 할당 없음).
    //   **수명**: 표시는 다음 BeginBlockedSnapshot까지 유효하고, 그 사이 아무것도 움직이면 안 된다(표시 → 곧바로 StepPlanner.Next). grid null → ArgumentNullException,
    //   크기 다름 → ArgumentException. 표시 세대가 int.MaxValue를 넘으면 표시를 모두 지우고 1로
    internal void MarkBlocked(Pos p);                            // 지금 스냅숏에 p를 막힘으로 표시. 격자 밖은 무시(어차피 막힘). 이 버퍼에서 Begin을 한 번도 부르지 않았으면 InvalidOperationException
    internal int WalkCandidateCount(TileGrid grid, Pos from);    // R-017 돌아다님 후보 수(AD-44 ②): ComputeWalk(grid, from, null)이 닿는 칸 중 Tiles.IsFloorLike이고 ≠ from인 칸의 수.
    //   격자 밖 from → 0. **지나갈 수 없는 칸(벽·숨은 비밀 문)의 from → −1**(여기서 답하지 않음 — 호출자가 BFS + 훑기로 대체, WildBrain.PickWanderGoalByScan).
    //   지형 스냅숏을 쓴다. grid null → ArgumentNullException, 크기 다름 → ArgumentException
    internal Pos WalkCandidateAt(TileGrid grid, Pos from, int k); // 그 후보의 k번째(0부터, (y, x) 순). k < 0 또는 k ≥ WalkCandidateCount(grid, from) → ArgumentOutOfRangeException
    //   (count가 0·−1이면 언제나 예외). 같은 count·같은 Progress.Below(count)·같은 k번째 칸 = BFS + 훑기 두 번과 바이트 동일
    // ---- 시험 전용 internal 훅(저장·지문과 무관 — 버퍼는 상태가 아님) ----
    internal int GenerationForTests { get; set; }                // 지금 세대. set은 표식을 모두 지운다. 1 미만 → ArgumentOutOfRangeException
    internal void JumpGenerationKeepingMarksForTests(int value); // 표식을 남긴 채 세대만 뛰기(넘침 시험). 지금 세대보다 작은 값 → ArgumentOutOfRangeException
    internal bool TerrainSnapshotCurrentForTests(TileGrid grid); // 지형 스냅숏이 이 격자 객체·지금 Version으로 만들어져 있음(grid null → false)
    internal int BlockedSnapshotGenerationForTests { get; set; } // 막힌 칸 스냅숏의 표시 세대(넘침 시험). set은 표시를 모두 지운다(배열이 없으면 만듦). 1 미만 → ArgumentOutOfRangeException
}

public static class WalkDistance
{
    public static int Between(TileGrid grid, Pos a, Pos b);          // "걸음 거리": Wall·SecretDoor만 막음. 경로 없음 → DistanceField.Unreachable
}

public static class StraightLine
{
    /// 공통 약속 "직선": k = 1..length 칸 (k번째 칸 거리 = k). round는 0.5를 0에서 먼 쪽으로.
    public static IReadOnlyList<Pos> Cells(Pos start, Pos target, int length);
}

public enum StepKind { Step, Arrived, NoCandidate }
public readonly struct StepDecision
{
    internal StepDecision(StepKind kind, Dir dir, Pos to);       // 생성자는 internal — StepPlanner만 만든다
    public StepKind Kind { get; }
    public Dir Dir { get; }                                      // Arrived·NoCandidate면 의미 없음(N)
    public Pos To { get; }                                       // Arrived·NoCandidate면 mover 자기 칸
}

public static class StepPlanner
{
    /// 공통 약속 "한 칸 다가가기" + "도착".
    /// blocked(p) = 1단계의 막힌 칸(벽·숨은 비밀 문·정책에 따른 생물·함정). goal 칸 자체는 경로 계산에서 막힌 칸이 아니다.
    /// goalHasBlockingCreature = goal에 1단계 기준으로 막는 다른 생물이 있음.
    /// Arrived: mover == goal, 또는 goalHasBlockingCreature && Chebyshev(mover, goal) == 1.
    /// Step: 후보 = 인접 8칸 중 !blocked && (칸 ≠ goal || !goalHasBlockingCreature) && dist(칸) == dist(mover) − 1,
    ///       d²(칸, goal) 최소 → 방향 고정 순서. NoCandidate: 후보 없음(호출자가 기다리기 1.0).
    public static StepDecision Next(TileGrid grid, Pos mover, Pos goal, Func<Pos, bool> blocked,
                                    bool goalHasBlockingCreature, DistanceField buffer);
}
```

## IC-07 월드 상태 모델 (`SpiritDepths.Core.State`, P03)

공개 getter는 읽기 전용(`{ get; internal set; }`·`{ get; private set; }` 또는 읽기 전용 컬렉션). **변경은 Core 안에서만**(시험 어셈블리 두 개는 `InternalsVisibleTo`로 internal API를 쓸 수 있다 — AD-21, CODING_CONVENTION §1.4). 필드 전체 목록과 저장 키는 DS-20.
폴더·네임스페이스가 `World`가 아닌 이유: `SpiritDepths.Core.World` 네임스페이스 안의 `World` 타입은 다른 Core 파일에서 CS0118을 낸다(리뷰 002 M-01, AD-20).
아래 시그니처는 승인된 P03 구현(SPIRITDEPTHS-005, 리뷰 005 2차)에서 그대로 옮겼다. 상태 클래스의 **생성자는 모두 `internal`**이다(Runtime은 상태 객체를 만들지 않는다). 이 절에 적힌 `internal` 멤버는 공개 표면은 아니지만 P04 `ScenarioBuilder`·P05~P09 규칙·P07 생성기·P10 `WorldDecoder`가 그 위에 짓는다 — 이름·의미를 바꾸면 계약 변경 절차를 따른다. 여기 없는 internal 멤버는 구현 재량.

```csharp
public sealed class World
{
    public ContentDb Content { get; }
    public RuleSet Rules { get; }
    public RunInfo Run { get; }
    public GameTime Now { get; private set; }                    // SetNow
    public GameTime TimeEventsDoneAt { get; private set; }       // R-002 ① 사건을 이 시각까지(포함) 처리함. SetTimeEventsDoneAt
    public RngStream Progress { get; internal set; }             // 진행 굴림 흐름(R-001)
    public FloorState Floor { get; private set; }                // 빈 월드에서 null. SetFloor
    public Party Party { get; }
    public Bag Bag { get; }
    public int Light { get; private set; }                       // SetLight
    public IdentifyState Identify { get; }
    public GenState Gen { get; internal set; }
    public ItemDeckState DropDecks { get; internal set; }
    public PendingState Pending { get; }
    public MessageLog Log { get; }
    public int? LastHeroTargetId { get; internal set; }          // F-022 직전 대상. 쓰는 곳은 MoveUse.Execute 하나(IC-10a, AD-27). 생물이 사라져도 지우지 않음
    public IReadOnlyList<Creature> Creatures { get; }            // 현재 층의 살아 있는 생물, Id 오름차순 (= 생성 순)
    public Creature Hero { get; }                                // Party.HeroId == 0 → null
    public Creature Get(int id);                                 // 없으면 null
    public Creature CreatureAt(Pos p);                           // 없으면 null (자리 바꾸기 도중 두 생물이 한 칸이면 Id가 작은 쪽).
    //   현재 층 격자 안 칸은 O(1)(칸별 색인, AD-43), 격자 밖 좌표·층 없음은 생물 목록 선형 탐색 — 결과는 같은 정의
    public IReadOnlyList<Creature> Allies { get; }               // 영입 순 = Party.AllyIds 순. Party.Version이 바뀌었으면 읽을 때 다시 만든다
    public IReadOnlyList<Creature> PartyOrder { get; }           // 주인공 → 동료 영입 순 (같은 방식으로 다시 만듦)
    public bool IsPartyVisible(Pos p);                           // 파티 시야 = 파티원 시야의 합 (캐시). 층 없음·격자 밖 → false
    //   문 칸(AD-58, QA 013 O-1 수용): 시야 차단은 private DoorAwareBlocker — 문은 그 칸에 생물이 없을 때만 막는다(R-003).
    //   막는 칸(닫힌 문)은 Fov의 규칙대로 칸 자신이 보이고, 생물이 서서 연 문은 막지 않는 칸이라 대칭 규칙으로만 보인다.
    //   그래서 비스듬히 보이던 닫힌 문 칸은, 파티가 못 보는 생물이 그 위에 서면 "안 보임"(기억 칸)으로 바뀔 수 있다 — 수용한 동작
    //   (규칙 변경 없음). 조회(IC-15)는 이 값을 그대로 쓴다: 그 칸은 Remembered이고 생물은 보고하지 않는다.
    public bool SeesFromMember(Creature member, Pos p);          // 그 생물(파티원이 아니어도 됨)의 시야. member null → ArgumentNullException, 층 없음·격자 밖 → false
    public bool Sees(Creature a, Creature b);                    // AD-14: 한쪽이 파티원이면 그 파티원의 시야로, 아니면 a의 시야로 판정. null → ArgumentNullException
    public bool IsRemembered(Pos p);                             // = Floor.IsRemembered(p), 층 없음 → false

    // ---- Core 내부 전용 (internal, AD-21) ----
    internal const int FirstCreatureId = 1;                      // 생물 Id는 1부터 (0 = "없음", 예: Party.HeroId)
    internal static World CreateBlank(ContentDb content, RuleSet rules, uint seed, string starterId);
    //   빈 월드: Run(seed, starter, None), Now = 0, TimeEventsDoneAt = 0, Progress = Seeds.Create(seed, Progress),
    //   Floor = null, 생물 없음, Bag 빈 16칸, Light = balance.lightStart, Identify·Gen·DropDecks·Pending 빈 상태, Log 비어 있음.
    //   content·rules·starterId null → ArgumentNullException, 없는 스타터 종 → KeyNotFoundException
    internal void SetFloor(FloorState floor);                    // 현재 층 교체(시야 캐시 무효화 + 칸별 생물 색인을 생물 목록에서 다시 만듦, AD-43). 생물은 건드리지 않음
    internal void Emit(GameEvent e);                             // 현재 단계 이벤트 버퍼에 추가. null → ArgumentNullException
    internal IReadOnlyList<GameEvent> PendingEvents { get; }     // 마지막 TakeEvents 뒤 쌓인 이벤트 (버퍼 그대로, 복사 아님)
    internal List<GameEvent> TakeEvents();                       // 버퍼를 (시각 순) 새 목록으로 돌려주고 비움
    internal Creature AddCreature(CreatureInit init);            // Id = NextCreatureIdPeek(그 뒤 +1). Hp = init.Hp ?? MaxHp.
    //   Side Hero → Party.HeroId, Ally → Party.AddAlly(영입 순 끝). 주인공이 이미 있는데 Hero → InvalidOperationException.
    //   **계수기가 MaxNextCreatureId(2^30)이면 아무것도 넣지 않고 null**(SPIRITDEPTHS-041, AD-66 — 편집된 저장만 닿음). 호출자:
    //   RespawnPhase는 그 생물을 건너뜀(뽑기·굴림은 이미 했고 RespawnsDone은 그대로 셈), SummonMoveEffect는 남은 소환을 멈춤(기술은 쓴 것),
    //   SessionTestHooks.Spawn은 InvalidOperationException, WorldDecoder는 7단계에서 id ≥ nextCreatureId를 먼저 Corrupt로 거부하고 null도 Corrupt,
    //   DungeonGenerator·BossFloors·FloorTransition은 결과를 쓰지 않음(한도에 닿은 저장의 보스 층은 보스 없음 — DECISIONS 2026-12-06 수용), ScenarioBuilder는 새 월드만
    // ---- 엔진 한계 (SPIRITDEPTHS-041, AD-66) — internal 상수, 저장 디코더 상한과 같은 값 ----
    internal const int MaxNextCreatureId = 1 << 30;              // 생물 Id 계수기 한계(마지막 Id 2^30 − 1) = WorldDecoder.MaxNextCreatureId
    internal const int HpLimit = 1 << 30;                        // 현재 HP 한계: HP를 올리는 규칙(레벨업·진화·튼튼 이슬·영입)이 여기서 멈춤 = WorldDecoder.MaxSavedHp (SetLevel은 1..새 최대 HP로 자름 — IC-10d)
    internal const int MaxStatBoost = 1 << 20;                   // perm·override 한계: 튼튼 이슬·단련 부적이 여기서 멈춤 = WorldDecoder.MaxStatBoost
    internal static int SaturatingAdd(int value, long add, int limit);   // min(limit, value + add) — long 합이라 넘치지 않음
    internal void RemoveCreature(Creature c, RemovalReason reason);   // 목록·파티에서 뺌(이벤트·집중 대상 정리는 호출자가). 이미 없는 생물 → 아무것도 안 함
    internal void SetSide(Creature c, Side side);                // Creature.Side를 바꾸는 유일한 길 — 파티 목록·시야를 함께 맞춘다.
    //   Wild → Ally = 동료 목록 끝에 추가(영입), Ally → Wild = 목록에서 뺌(놓아주기). 같은 Side → 아무것도 안 함.
    //   주인공이 이미 있는데 Hero → InvalidOperationException. P08 영입·놓아주기는 반드시 이것을 쓴다
    internal void RestoreParty(int heroId, IReadOnlyList<int> allyIds);   // 세이브 복원(P10) 전용: 주인공과 동료 영입 순(Id 순과 다를 수 있음)을 그대로 놓는다.
    //   heroId = 주인공 진영 생물의 Id(없으면 0), allyIds = 동료 진영 생물 전부를 정확히 한 번씩.
    //   어기면(주인공 불일치·없는 Id·동료 진영 아님·중복·빠짐) ArgumentException, allyIds null → ArgumentNullException. 목록·파티 시야를 다시 만든다
    internal void SetNow(GameTime t);
    internal void SetTimeEventsDoneAt(GameTime t);
    internal void SetLight(int value);
    internal bool EndInDefeat(HpCause cause, string sourceSpeciesId, string detailId);   // AD-35: 주인공 패배(R-027). 부르는 곳은 P05 쓰러짐 처리 하나.
    //   이미 끝남(Run.Ended) → false, 아무것도 안 바꿈(먼저 끝난 쪽이 이김). 아니면 Run.SetEnded(Defeat, new DeathRecord(cause, sourceSpeciesId, detailId)),
    //   Run.SetFinalAllies(지금 Allies의 종 Id, 영입 순), 미룬 쓰러짐 목록을 비움 → true. 인자는 검사하지 않는다(null = 모름 → 문장에서 Texts.Unknown)
    internal bool EndInVictory();                                // AD-35: 승리(R-027). 부르는 곳은 P10 보스 스크립트 하나. 이미 끝남 → false. 아니면 SetEnded(Victory, null)·SetFinalAllies·미룬 쓰러짐 목록 비움 → true
    // ---- 미룬 쓰러짐 목록 (AD-35, ARCHITECTURE §4.3 3단계): 공격 행동 하나 안에서만 산다. 저장·지문에 넣지 않는다(DS-20 — 단계 사이에는 언제나 비어 있음) ----
    internal IReadOnlyList<PendingFaint> PendingFaints { get; }   // 넣은 순서(= 대상 굴림 순서). 버퍼 그대로(복사 아님)
    internal void AddPendingFaint(PendingFaint f);               // 끝에 추가. 같은 TargetId가 이미 있으면 무시(HP를 처음 0으로 만든 피해가 사인). null → ArgumentNullException
    internal List<PendingFaint> TakePendingFaints();             // 목록을 (넣은 순서) 새 List로 돌려주고 비움 — ResolvePendingFaints가 처리 전에 부른다
    //   (처리 도중 EndInDefeat가 목록을 비워도 받아 둔 사본으로 안전하게 멈출 수 있다). 빈 목록 → 빈 List
    internal int NextCreatureIdPeek { get; }                     // 다음 AddCreature가 쓸 Id (DS-20 nextCreatureId)
    internal void SetNextCreatureId(int next);                   // 세이브 복원용. next가 기존 생물 Id 이하이거나 1 미만 → ArgumentOutOfRangeException
    internal void UpdateMemory();                                // R-004 기억: 파티 시야의 모든 칸을 기억하고 그 칸의 현재 맨 위 아이템(없으면 null)을 기록.
    //   이벤트 없음(VisionChanged는 호출자가). 층 없음 → 아무것도 안 함
    internal void OnCreatureMoved(Creature c, Pos from, Pos to); // Creature.Pos setter가 부르는 훅: 칸별 색인 갱신(from에서 빼고 to에 넣음) + 시야 무효화(파티원 이동·문 점유 변화).
    //   목록에 있는 **같은 객체**일 때만(`_byId[c.Id]`와 ReferenceEquals — 제거된 생물의 Id가 SetNextCreatureId로 다시 쓰인 뒤 옛 객체에 쓴 위치는 무시, 리뷰 027 W-04).
    //   직접 부를 일 없음. **불변식(AD-43)**: 생물은 AddCreature로만 들어오고(색인에 넣음) RemoveCreature로만 나가며(색인에서 뺌), 위치는 Creature.Pos setter로만 바뀐다.
    //   P07 Gen·P08 Recruit·P10 WorldDecoder도 이것을 지킨다(SetSide는 위치를 바꾸지 않으므로 색인과 무관)
    internal ISightBlocker SightBlocker { get; }                 // 월드의 시야 차단: 벽·숨은 비밀 문·키 큰 풀, 문은 아무도 서 있지 않을 때만 막음(R-003)
    internal DistanceField PathBuffer { get; }                   // 재사용 BFS 버퍼(ARCHITECTURE §11, AD-38, SPIRITDEPTHS-024). 현재 층 격자 크기.
    //   처음 쓸 때 만들고, 격자의 너비·높이가 버퍼와 다를 때만 다시 할당(같은 크기 층은 같은 인스턴스). 층 없음 → InvalidOperationException.
    //   상태가 아니라 작업 공간: 저장·WorldJson·지문에 넣지 않고, 호출 사이의 내용은 의미 없다.
    //   **재진입 불가**: 쓰는 쪽은 계산한 뒤 결과를 다 읽고 나서 다른 사용자를 부른다(MovementRules.Approach·PlaceArrivals).
    //   계산 도중 불리는 정책·막힘 콜백은 이 버퍼를 쓰면 안 된다(Approach를 부르는 정책 금지). 뜨거운 경로(행동·턴마다)의 BFS는 new DistanceField 대신
    //   이것을 쓴다(P06 AI 포함). RespawnPhase 후보 계산(재출현 간격마다 한 번)은 자체 DistanceField를 할당한다(허용)
    //   SPIRITDEPTHS-033(AD-44 ①②·AD-50): 이 버퍼의 스냅숏도 같은 규칙이다 — AiActions.ApproachWild가 BeginBlockedSnapshot → MarkBlocked → StepPlanner.Next를
    //   끊김 없이 부르고(그 사이 다른 사용자·이동 없음), WildBrain.PickWanderGoal이 WalkCandidateCount/At을 쓴다. 지형 스냅숏은 층이 바뀌어도(새 격자 객체) 맞다
    // ---- 시험 전용 internal 훅 (리뷰 027 W-01 → SPIRITDEPTHS-031). 상태가 아님: 저장·WorldJson·지문에 없고 규칙 코드는 읽지 않는다 ----
    internal bool CreatureIndexActiveForTests { get; }           // Floor != null이고 칸별 색인이 현재 층용으로 만들어져 있음
    internal int CreatureIndexHitsForTests { get; }              // CreatureAt이 색인으로 답한 횟수(격자 안 질의만, unchecked로 넘침 — 시험은 증분만 비교)
    // 각 상태 클래스의 프로퍼티는 { get; internal set; }(또는 위처럼 private set + internal Set 메서드), 컬렉션은 아래의 internal 변경 메서드를 가진다.
}

internal sealed class CreatureInit                               // internal 생성 인자 (AddCreature)
{
    internal CreatureInit(string speciesId, int level, Side side, Pos pos, GameTime nextTime);
    internal string SpeciesId { get; }
    internal int Level { get; }
    internal Side Side { get; }
    internal Pos Pos { get; }
    internal GameTime NextTime { get; }
    internal int? Hp { get; set; }                               // null = 최대 HP
    internal IReadOnlyList<string> MoveSlots { get; set; }       // null = R-021 기본(비보스: 계통 기술 중 Lv 이하 마지막 3개, 보스: 현재 페이즈 기술)
    internal WildAiState Ai { get; set; }                        // 기본 Wandering
    internal bool? IsBoss { get; set; }                          // null = 종 단계가 Boss이면 true
    internal bool IsSummon { get; set; }
    internal string ElementId { get; set; }                      // null = 종 속성(보스: 현재 페이즈 속성)
    internal int Exp { get; set; }
    internal int BossPhase { get; set; }                         // 0 = 기본(보스 1, 아니면 0)
    internal string KnotId { get; set; }
    internal int PermHp { get; set; }
    internal int PermAtk { get; set; }
    internal int PermDef { get; set; }
    internal StatOverride Override { get; set; }
    // BrainId 인자는 없다(리뷰 005 R1에서 제거) — Creature.BrainId는 Side·IsBoss에서 계산된다
}

public sealed class RunInfo
{
    internal RunInfo(uint seed, string starterId);               // Result = None
    public uint Seed { get; internal set; }
    public string StarterId { get; internal set; }
    public RunResult Result { get; internal set; }               // 규칙은 직접 쓰지 않는다 — World.EndInDefeat/EndInVictory(AD-35). internal set은 WorldDecoder(P10)·시험 구성용
    public string DeathCause { get; internal set; }              // "흙강아지 · 기본 공격". 살아 있거나 승리면 null. 쓰는 곳: Session 런 종료 알림(IC-09c, AD-35)·WorldDecoder
    public int MaxFloorReached { get; internal set; }
    public IReadOnlyList<string> FinalAllySpeciesIds { get; }    // 런 종료 순간 파티에 있던 동료(영입 순), 없으면 빈 목록 = "없음" (F-001 AC-08). World.EndIn…이 채움
    public bool Ended { get; }                                   // Result != RunResult.None
    internal void SetFinalAllies(IEnumerable<string> speciesIds);   // 목록 교체. null → ArgumentNullException

    // ---- 런 종료 인계 (AD-35): 규칙 → Session, 한 단계 안에서만 산다. 저장·지문에 넣지 않는다(DS-20 — 단계 사이에는 언제나 EndPending == false) ----
    internal bool EndPending { get; private set; }               // SetEnded가 세우고 Session이 ClearEndPending으로 지움
    internal DeathRecord PendingDeath { get; private set; }      // 패배의 구조화 사인. 승리·없음 → null
    internal void SetEnded(RunResult result, DeathRecord death); // World.EndIn…만 부름: Result = result, PendingDeath = death, EndPending = true.
                                                                 // result가 Victory·Defeat가 아님 → ArgumentOutOfRangeException
    internal void ClearEndPending();                             // EndPending = false, PendingDeath = null (Result·DeathCause·FinalAllies는 그대로)
}

internal sealed class DeathRecord                                // AD-35: R-027 사인의 원자료 (State/DeathRecord.cs). 불변
{
    internal DeathRecord(HpCause cause, string sourceSpeciesId, string detailId);
    internal HpCause Cause { get; }                              // 그 HP를 0으로 만든 피해의 원인 (Attack·Burn·Trap·Light …)
    internal string SourceSpeciesId { get; }                     // 피해를 준 생물의 그때 종 Id(Attack). 없음 → null
    internal string DetailId { get; }                            // Attack: 기술 Id(기본 공격 "bump"), Trap: 함정 Id, 그 밖 null
}

internal sealed class PendingFaint                               // AD-35: 미룬 쓰러짐 항목 (State/PendingFaint.cs). 불변. P05 ApplyDamage(deferFaint = true)가 HP 0일 때 만든다
{
    internal PendingFaint(int targetId, HpCause cause, string sourceSpeciesId, string detailId);
    internal int TargetId { get; }                               // HP가 0이 된 생물
    internal HpCause Cause { get; }                              // 그 HP를 0으로 만든 피해의 원인
    internal string SourceSpeciesId { get; }                     // 그때 source?.SpeciesId
    internal string DetailId { get; }                            // 기술 Id (DeathRecord와 같은 뜻)
}

public sealed class Creature
{
    // 생성자 internal Creature(World, int id, CreatureInit) — World.AddCreature만 부른다. 없는 종 → KeyNotFoundException
    public int Id { get; }
    public string SpeciesId { get; internal set; }               // 진화하면 바뀜. 없는 종 → KeyNotFoundException
    public SpeciesDef Species { get; }                           // = Content.Species(SpeciesId)
    public Side Side { get; private set; }                       // 바꾸기는 internal World.SetSide만(파티 목록·시야 동기화)
    public bool IsBoss { get; internal set; }
    public bool IsSummon { get; internal set; }
    public string ElementId { get; internal set; }               // 현재 속성(벼락종게 2페이즈 → fire)
    public int Level { get; internal set; }
    public int Exp { get; internal set; }
    public int Hp { get; internal set; }
    public int MaxHp { get; }                                    // = R-005 1~7단계 HP — 캐시 아님, 항상 계산값
    public Pos Pos { get; internal set; }                        // **위치를 바꾸는 유일한 길**: setter가 World.OnCreatureMoved로 칸별 색인을 고치고 시야를 무효화(AD-43)
    public GameTime NextTime { get; internal set; }
    public int PermHp { get; internal set; }                     // 튼튼 이슬
    public int PermAtk { get; internal set; }                    // 단련 부적
    public int PermDef { get; internal set; }                    // 단련 부적
    public string KnotId { get; internal set; }                  // null = 없음
    public IReadOnlyList<string> MoveSlots { get; }              // 비보스: 길이 3, 빈 칸 null. 보스: 현재 페이즈 기술 전부
    public GameTime CooldownReadyAt(string moveId);              // 없으면 GameTime.Zero
    public IReadOnlyList<StatusInstance> Statuses { get; }       // 적용 순
    public bool HasStatus(string statusId);
    public StatusInstance FindStatus(string statusId);           // 그 상태의 인스턴스, 없으면 null
    public GameTime? DazeImmuneFrom { get; internal set; }       // S: [S, S+5) 동안 멍함 무시. null = 없음
    public StatOverride Override { get; internal set; }          // null = 없음 (시험 Stats(...))
    public int BossPhase { get; internal set; }                  // 1 / 2 (보스 아니면 0)
    public string ForcedMoveId { get; internal set; }            // 다음 행동 강제 기술(둔덕어미 2페이즈), null
    public WildAiState Ai { get; internal set; }
    public Pos? AiGoal { get; internal set; }                    // 돌아다님 목표 / 살핌 목표
    public Pos? LastSeen { get; internal set; }                  // 쫓음 마지막 본 칸
    public int InvestigateWaits { get; internal set; }           // 살핌 도착 기다리기 수 (AD-08 포함)
    public GameTime? FleeUntil { get; internal set; }            // 특성 도망 끝 시각
    public bool TraitFleeUsed { get; internal set; }
    public string BrainId { get; }                               // 계산 속성(setter 없음, 저장 키 없음 — DS-20):
    //   Side Hero → "hero", Ally → "ally", Wild → IsBoss ? "boss" : "wild". Side·IsBoss가 바뀌면 바로 따라 바뀐다

    internal void SetMoveSlots(IReadOnlyList<string> moves);     // 전부 교체. 비보스: 최대 3개(넘으면 ArgumentException), null로 3칸까지 채움. null → ArgumentNullException
    internal void SetMoveSlot(int slot, string moveId);          // null = 빈 칸. 범위 밖 → ArgumentOutOfRangeException
    internal void SetCooldown(string moveId, GameTime readyAt);
    internal void ClearCooldowns();
    internal List<KeyValuePair<string, GameTime>> CooldownsSorted();   // 모든 항목(이미 지난 것 포함), 기술 ID 서수 순
    internal void AddStatus(StatusInstance s);                   // 적용 순 끝에 추가. "상태당 인스턴스 하나"는 호출자가 지킨다
    internal bool RemoveStatus(string statusId);                 // 그 상태의 인스턴스 전부 제거, 지웠으면 true
    internal void ClearStatuses();
}

public sealed class StatusInstance                               // R-009. Turns 상태는 Duration(t0+1 … t0+d에 틱, t0+d 틱으로 끝), Actions 상태(멍함·잠)는 ActionsLeft, Duration 0
{
    internal StatusInstance(string statusId, GameTime appliedAt, int duration, int actionsLeft);   // statusId null → ArgumentNullException, duration·actionsLeft < 0 → ArgumentOutOfRangeException
    public string StatusId { get; internal set; }
    public GameTime AppliedAt { get; internal set; }             // t0
    public int Duration { get; internal set; }                   // 턴 (Timing = Turns)
    public int ActionsLeft { get; internal set; }                // 남은 행동 수 (Timing = Actions)
    public GameTime EndsAt { get; }                              // AppliedAt + Duration턴
    public GameTime NextTickAt(GameTime after);                  // after보다 뒤인 첫 t0 + k (k ≥ 1). EndsAt을 넘을 수 있다(호출자가 ≤ EndsAt 확인)
}

public sealed class StatOverride                                 // R-005 1~3단계 결과를 대신함 (4~7단계는 그대로 적용)
{
    internal StatOverride(int? hp, int? atk, int? def, int? agi);
    public int? Hp { get; }
    public int? Atk { get; }
    public int? Def { get; }
    public int? Agi { get; }
    public int? Get(StatKind stat);                              // 그 능력치의 대체값, null = 대체 안 함
}

/// 구성원 변경은 World.AddCreature/RemoveCreature/SetSide/RestoreParty로 한다(생물의 Side도 함께 맞춤).
/// 아래 internal 변경자(HeroId set·AddAlly·RemoveAlly·ClearAllies)는 모두 Version을 올리므로 직접 불러도 World.Allies·PartyOrder·파티 시야가
/// 낡지 않는다(World가 다음 읽기 때 다시 만듦) — 다만 생물의 Side와는 어긋날 수 있다.
public sealed class Party
{
    internal Party();                                            // Mode = Follow
    public int HeroId { get; internal set; }                     // 0 = 주인공 없음. 값이 바뀔 때만 Version +1
    public IReadOnlyList<int> AllyIds { get; }                   // 영입 순
    public PartyMode Mode { get; internal set; }
    public int? FocusId { get; internal set; }                   // 집중 대상, null = 없음
    public int FocusUnseenTurns { get; internal set; }
    internal int Version { get; private set; }                   // 구성원(주인공·동료)이 바뀔 때마다 +1
    internal void AddAlly(int id);                               // 끝에 추가. 이미 있으면 아무것도 안 함
    internal bool RemoveAlly(int id);                            // 뺐으면 true
    internal void ClearAllies();
}

public sealed class ItemStack
{
    internal ItemStack(string itemId, int count);                // itemId null → ArgumentNullException, count < 1 → ArgumentOutOfRangeException
    public string ItemId { get; internal set; }
    public int Count { get; internal set; }
}
public sealed class Bag
{
    public const int Slots = 16;                                 // 값은 balance.json bagSlots와 같아야 함(검증)
    internal Bag();
    public ItemStack this[int slot] { get; }                     // 빈 칸 null. 0..15 밖 → ArgumentOutOfRangeException
    public int Count(string itemId);                             // 모든 칸의 합
    public int FreeSlots { get; }
    public int CanAccept(string itemId, int count, int stackMax); // 넣을 수 있는 개수 (R-022: 같은 종류 칸부터 stackMax까지, 남으면 빈 칸)
    internal int Add(string itemId, int count, int stackMax);   // 같은 종류 칸(칸 순) → 빈 칸(칸 순). 실제 넣은 개수
    internal void RemoveAt(int slot, int count);                 // 0이 되면 빈 칸. 빈 칸 → InvalidOperationException, count가 1..칸 개수 밖 → ArgumentOutOfRangeException
    internal void SetSlot(int slot, string itemId, int count);   // 칸 덮어쓰기(itemId null = 빈 칸). 복원·자리 바꾸기용, 쌓기 규칙 없음
}

public sealed class FloorState                                   // 함정·더미는 칸 (y,x) 순, 더미 안 스택은 아래 → 위
{
    internal FloorState(int number, string regionId, FloorKind kind, TileGrid grid);   // 기억 없음, 함정·더미 없음, Diagnostics = 빈 것. grid null → ArgumentNullException
    public int Number { get; internal set; }
    public string RegionId { get; internal set; }
    public FloorKind Kind { get; internal set; }
    public bool IsTestRoom { get; internal set; }
    public TileGrid Grid { get; }
    public IReadOnlyList<bool> Remembered { get; }               // 칸 인덱스(TileGrid.Index) → 기억함(R-004). 길이 = W×H (.Count)
    public IReadOnlyList<string> RememberedTopItem { get; }      // 칸 인덱스 → 마지막으로 본 맨 위 아이템, null = 없음 (.Count = W×H)
    public IReadOnlyList<TrapState> Traps { get; }               // 칸 (y,x) 순
    public IReadOnlyList<ItemPile> Piles { get; }                // 칸 (y,x) 순
    public Pos Arrival { get; internal set; }                    // 입구(도착 칸)
    public Pos? StairsDown { get; internal set; }                // 일반 층, null = 없음
    public Pos? BossStairsCell { get; internal set; }            // 보스 층: 승리 뒤 계단이 나타날 칸, null = 없음
    public bool ShrineUsed { get; }                              // = SpringDry 칸이 있음(따로 저장 안 함, Grid.Version마다 캐시)
    public Deck SpawnDeck { get; internal set; }                 // null = 없음(보스 층, 재출현 없는 시험 방)
    public int InitialWildCount { get; internal set; }
    public GameTime ArrivalTime { get; internal set; }
    public bool RespawnEnabled { get; internal set; }
    public int RespawnsDone { get; internal set; }
    public FloorDiagnostics Diagnostics { get; internal set; }
    public TrapState TrapAt(Pos p);                              // 없으면 null
    public ItemPile PileAt(Pos p);                               // 없으면 null
    public bool IsRemembered(Pos p);                             // 격자 밖 → false

    internal void SetRemembered(Pos p, bool value);              // 격자 밖 → ArgumentOutOfRangeException (TileGrid.Index)
    internal void SetRememberedTopItem(Pos p, string itemId);    // null = 없음. 격자 밖 → ArgumentOutOfRangeException
    internal TrapState AddTrap(Pos cell, string trapId, bool hidden);   // (y,x) 순 삽입. 격자 밖 → ArgumentOutOfRangeException, 그 칸에 이미 함정 → InvalidOperationException
    internal bool RemoveTrap(Pos cell);                          // 지웠으면 true
    internal ItemPile PutItem(Pos cell, string itemId, int count);   // 그 칸 더미 맨 위에 놓음(R-022 LIFO, 맨 위가 같은 종류면 그 스택에 합침). 더미가 없으면 (y,x) 순 자리에 만듦.
    //   검사(격자 밖 → ArgumentOutOfRangeException, itemId null → ArgumentNullException, count < 1 → ArgumentOutOfRangeException)는 더미를 만들기 전
    internal void TakeTopItem(Pos cell, int count);              // 맨 위 스택에서 count개 뺌(0이면 스택 제거), 더미가 비면 더미 제거. 더미 없음 → InvalidOperationException
}
public sealed class TrapState
{
    internal TrapState(Pos cell, string trapId, bool hidden);
    public Pos Cell { get; }
    public string TrapId { get; internal set; }
    public bool Hidden { get; internal set; }
}
public sealed class ItemPile
{
    internal ItemPile(Pos cell);
    public Pos Cell { get; }
    public IReadOnlyList<ItemStack> Stacks { get; }              // [0] = 맨 아래, 마지막 = 맨 위. 바닥에 있는 동안 비지 않음
    public ItemStack Top { get; }                                // 맨 위 스택, 빈 더미 → null
    // internal Push/TakeTop은 FloorState.PutItem/TakeTopItem이 부른다(직접 쓰지 않음 — 빈 더미가 남을 수 있음)
}
public sealed class FloorDiagnostics                             // C-02. 생성기(P07)가 쓴다
{
    internal FloorDiagnostics();
    public int Attempts { get; internal set; }                   // 생성 시도 수 (AD-03)
    public IReadOnlyList<RoomInfo> Rooms { get; }                // 방 사각형·종류·입구/출구/특수/비밀
    public IReadOnlyDictionary<string, int> DeckDraws { get; }   // 이 층(채택된 시도)이 뽑은 수 (C-02). 직렬화는 키 서수(Ordinal) 정렬 (W-07).
    //   키(생성기 internal Core/Gen/DeckKeys — P10 저장·P11 Sim 보고가 이 문자열을 읽는다): "roomDeck"(그 층 지역의 방 덱), "specialDeck",
    //   "trapDeck"(그 층 지역의 함정 덱), "genCategory"(생성 분류 덱), "genKind:<category>"(item_decks.json categoryDeck의 분류 Id마다,
    //   예 "genKind:dew" — categoryDeck 순서로 모두 씀, 0 포함). 보스 층(덱을 뽑지 않음 — Attempts = 1)·FallbackFloorBuilder 층은 비어 있음
    public int SecretExtraKnots { get; internal set; }
    public IReadOnlyList<ItemPlacement> Placements { get; }      // 아이템 출처(무작위/보장/열매/등잔/특수/비밀)
    internal void AddRoom(RoomInfo room);                        // null → ArgumentNullException
    internal void SetDeckDraws(string key, int draws);           // key null → ArgumentNullException
    internal void AddPlacement(ItemPlacement p);                 // null → ArgumentNullException
}
public sealed class RoomInfo
{
    internal RoomInfo(int x, int y, int w, int h, string roomTypeId, RoomRole role);
    public int X { get; }  public int Y { get; }  public int W { get; }  public int H { get; }
    public string RoomTypeId { get; }                            // rooms.json ID. 생성기(P07)는 null을 쓰지 않는다(AD-39): 입구·출구 = "room_empty",
                                                                 // 일반 = 지역 방 덱, 특수 = 특수 방 덱에서 뽑은 Id, 비밀 = "room_secret".
                                                                 // internal 생성자는 null을 막지 않는다(디코더·시험) — DS-20 `type`은 id|null
    public RoomRole Role { get; }
}
public enum RoomRole { Entrance, Exit, Normal, Special, Secret }
public sealed class ItemPlacement
{
    internal ItemPlacement(Pos cell, string itemId, PlacementSource source);
    public Pos Cell { get; }
    public string ItemId { get; }
    public PlacementSource Source { get; }
}
public enum PlacementSource { Random, Guarantee, Fruit, Lamp, Special, Secret }

public sealed class IdentifyState                                // R-023
{
    internal IdentifyState(ContentDb content);
    public IReadOnlyDictionary<string, string> AssignedName { get; }   // 이슬·부적 ItemId → 색/무늬 ID (직렬화 = 아이템 정의 순서)
    public bool IsIdentified(string itemId);                     // 미확인 대상이 아니면(없는 ID 포함) 항상 true. null → false
    public IReadOnlyList<string> IdentifiedIds { get; }          // 식별된 미확인 대상, 아이템 정의 순서 (다음 실제 Identify까지 같은 인스턴스)
    internal void Assign(string itemId, string nameId);          // null → ArgumentNullException
    internal void Identify(string itemId);                       // 미확인 대상이 아니면 무시. null → ArgumentNullException
}

public sealed class GenState
{
    // 사전 계열 직렬화 순서(W-07, DS-20): RoomDecks·TrapDecks = regions.json 정의 순서, GuaranteeRemaining = 묶음·아이템 정의 순서
    internal GenState();                                         // 덱 없음, SpecialRoomDeck null, GenDecks = 빈 ItemDeckState, LampFloor 0
    public IReadOnlyDictionary<string, Deck> RoomDecks { get; }  // 지역 ID → 일반 방 종류 덱
    public Deck SpecialRoomDeck { get; internal set; }           // null = 아직 준비 안 됨
    public IReadOnlyDictionary<string, Deck> TrapDecks { get; }  // 지역 ID → 함정 덱
    public ItemDeckState GenDecks { get; internal set; }         // 생성용 분류·종류 덱
    public IReadOnlyDictionary<string, int> GuaranteeRemaining { get; }   // "<묶음>:<아이템 ID>" → 남은 수. 묶음 = item_decks.json bundles의 0부터 인덱스
    public int LampFloor { get; internal set; }
    public bool LampPlaced { get; internal set; }
    public GenState Clone();                                     // 깊은 복사(덱 포함) — 다시 생성 복원용(AD-03)
    internal void SetRoomDeck(string regionId, Deck deck);       // deck null = 그 지역 덱 제거. regionId null → ArgumentNullException
    internal void SetTrapDeck(string regionId, Deck deck);       // 같음
    internal void SetGuarantee(int bundle, string itemId, int remaining);   // 키 "<bundle>:<itemId>"(bundle 0부터). bundle < 0 → ArgumentOutOfRangeException, itemId null → ArgumentNullException
}
public sealed class ItemDeckState
{
    internal ItemDeckState();                                    // Category null, 종류 덱 없음
    public Deck Category { get; internal set; }                  // null = 아직 준비 안 됨
    public IReadOnlyDictionary<ItemCategory, Deck> Kinds { get; }   // 직렬화 = categoryDeck 순서
    public ItemDeckState Clone();                                // 깊은 복사
    internal void SetKind(ItemCategory category, Deck deck);     // deck null = 제거
}

public sealed class LearnRequest { internal LearnRequest(int memberId, string moveId); public int MemberId { get; } public string MoveId { get; } }
public sealed class ItemChoice                                   // R-022 단련·감정 부적의 대상 선택 대기
{
    internal ItemChoice(string itemId, IEnumerable<ChoiceRef> candidates, GameTime readAt);   // null → ArgumentNullException
    public string ItemId { get; }
    public IReadOnlyList<ChoiceRef> Candidates { get; }          // 파티 순(단련) 또는 가방 칸 순(감정)
    public GameTime ReadAt { get; }                              // 부적을 읽은 시각
}
public sealed class PendingState                                 // R-013·R-022·AD-16
{
    internal PendingState();
    public IReadOnlyList<LearnRequest> LearnQueue { get; }       // [0]이 다음에 처리할 것
    public bool LearnWaiting { get; internal set; }              // 배우기 선택 대기 중 (DS-20 learnWaiting). P08(배우기 처리·LearnChoice)이 세우고 지운다
    public LearnRequest CurrentLearn { get; }                    // LearnWaiting && 큐가 비지 않음 → [0], 아니면 null
    public ItemChoice Item { get; internal set; }                // null = 없음
    public bool Any { get; }                                     // CurrentLearn != null || Item != null
    internal void EnqueueLearn(LearnRequest r);                  // 끝에 추가. null → ArgumentNullException
    internal LearnRequest DequeueLearn();                        // [0]을 빼서 돌려줌(LearnWaiting은 그대로). 빈 큐 → InvalidOperationException
    internal void ClearLearnQueue();                             // 큐를 비우고 LearnWaiting = false
}

public sealed class LogLine { internal LogLine(GameTime time, string text, LogCategory category); public GameTime Time { get; } public string Text { get; } public LogCategory Category { get; } }
public sealed class MessageLog
{
    public const int Capacity = 100;
    internal MessageLog();
    public IReadOnlyList<LogLine> Lines { get; }                 // 오래된 것 → 새 것
    internal void Add(LogLine line);                             // 끝에 추가, Capacity를 넘으면 가장 오래된 줄을 버림. null → ArgumentNullException
    internal void Clear();
}

/// 월드 전체 상태의 정식 JSON (DS-20의 "world" 본문). P03이 만든다 — 모든 필드를 정의한 모듈이 직렬화도 맡는다.
/// 같은 상태 ⇔ 같은 문자열. 모든 작업의 시험이 "상태 불변"·결정성 비교에 쓴다(GameSession.Fingerprint).
public static class WorldJson
{
    public static JsonValue ToJson(World w);                     // w null → ArgumentNullException. 층 없는 월드 → "floor": null
    public static string Encode(World w);                        // JsonWriter.Write(ToJson(w))
    internal static char TileChar(Tile t);                       // DS-20 타일 글자 (디코더가 역표를 만들 때 기준)
}
```
(역방향 `World` 복원은 `Save/WorldDecoder`(P10, 절차는 IC-14b). P10의 왕복 시험이 두 쪽이 맞는지 지킨다.)

**internal API 목록 (리뷰 005 §9)** — 위 블록에 시그니처가 있는 것 중 뒤 작업이 그 위에 짓는 것. 이름·의미를 바꾸면 계약 변경이다.

| 타입 | 멤버 | 주로 쓰는 작업 |
|---|---|---|
| `World` | `CreateBlank`, `SetFloor`, `Emit`, `PendingEvents`, `TakeEvents`, `AddCreature`, `RemoveCreature`, `SetSide`, `RestoreParty(heroId, allyIds)`, `SetNow`, `SetTimeEventsDoneAt`, `SetLight`, `NextCreatureIdPeek`, `SetNextCreatureId`, `UpdateMemory`, `OnCreatureMoved`(`Creature.Pos` setter 경유), `SightBlocker`, `Progress`·`Gen`·`DropDecks`·`LastHeroTargetId`의 internal set | P04 세션·ScenarioBuilder, P07, P08(`SetSide`), P10 |
| `Party` | `Version`(internal get), `HeroId` internal set, `AddAlly`, `RemoveAlly`, `ClearAllies` — 모두 `Version`을 올려 World가 다음 읽기에 목록을 다시 만든다 | World, P10 |
| `FloorState` | `SetRemembered`, `SetRememberedTopItem`, `AddTrap`, `RemoveTrap`, `PutItem`, `TakeTopItem` | P04, P07, P08, P09, P10 |
| `Bag` | `Add`, `RemoveAt`, `SetSlot` | P08, P09, P10 |
| `Creature` | `SetMoveSlots`, `SetMoveSlot`, `SetCooldown`, `ClearCooldowns`, `CooldownsSorted`, `AddStatus`, `RemoveStatus`, `ClearStatuses` (+ 프로퍼티 internal set, `Side`만 예외 → `World.SetSide`) | P05, P08, P10 |
| `PendingState` | `EnqueueLearn`, `DequeueLearn`, `ClearLearnQueue`, `LearnWaiting` internal set | P08, P10 |
| `GenState` / `ItemDeckState` | `SetRoomDeck`, `SetTrapDeck`, `SetGuarantee` / `SetKind` | P07, P10 |
| `IdentifyState` | `Assign`, `Identify` | P07, P08, P09, P10 |
| `RunInfo` | `SetFinalAllies`, `Result`·`DeathCause` internal set, `EndPending`, `PendingDeath`, `SetEnded`, `ClearEndPending` (AD-35) | World(`EndIn…`), P04 Session 런 종료 알림, P10 |
| `World`(AD-35) | `EndInDefeat(cause, sourceSpeciesId, detailId)`, `EndInVictory()` | P05(패배 — 유일), P10(승리 — 유일) |
| `DeathRecord` | 생성자·세 속성 (internal) | World, P04 Session |
| `World`·`PendingFaint`(AD-35) | `PendingFaints`, `AddPendingFaint`, `TakePendingFaints`, `PendingFaint` 생성자·네 속성 (internal) | P05(유일 — `ApplyDamage(deferFaint)`가 넣고 `ResolvePendingFaints`가 꺼냄). World `EndIn…`이 비움 |
| `World`(AD-38) | `PathBuffer` — 재사용 BFS 작업 공간(저장 안 함, 재진입 불가) | P04 `MovementRules.Approach`·`PlaceArrivals`(SPIRITDEPTHS-024), P06 AI(033: `AiActions.ApproachWild` 막힌 칸 스냅숏·`WildBrain.PickWanderGoal` 지형 스냅숏, AD-50), P09 `ItemRules.BlinkDestination`, P11 이후 BFS 사용자 |
| `World`(AD-43) | 칸별 생물 색인(private 필드 — 멤버는 `CreatureAt`·`SetFloor`·`AddCreature`·`RemoveCreature`·`OnCreatureMoved`가 유지), 시험 훅 `CreatureIndexActiveForTests`·`CreatureIndexHitsForTests` | SPIRITDEPTHS-027·031. 위치를 바꾸는 모든 작업(P04 이동·P07·P08·P09 순간이동·P10 복원)은 `Creature.Pos` setter만 쓴다 |
| `MessageLog` | `Add`, `Clear` | P04, P10 |
| `FloorDiagnostics` | `AddRoom`, `SetDeckDraws`, `AddPlacement` | P07, P10 |
| 생성자 | `CreatureInit`, `FloorState`, `StatusInstance`, `StatOverride`, `ItemStack`, `TrapState`, `RoomInfo`, `ItemPlacement`, `LearnRequest`, `ItemChoice`, `LogLine`, `GenState`, `ItemDeckState`, `FloorDiagnostics` (모두 internal) | P04, P07, P10 |

## IC-08 `RuleSet`·확장 지점·설치 partial (`SpiritDepths.Core.State` P03, 설치 선언 `SpiritDepths.Core.Session` P04)

이 절의 모든 인터페이스와 `ICombatRules`(IC-10a)·`IStatusRules`(IC-10b)·`IFloorBuilder`(IC-12)·`RuleOrder`·`ActionKind`·`StatusApplyResult`는 **파일이 `Core/State/`에 있다(P03)**. 구현만 각 모듈 작업이 한다.

```csharp
public sealed class RuleSet : IBehaviourCatalog
{
    public static RuleSet CreateBare();                          // 모든 슬롯 Null 기본값, 목록 비어 있음
    public bool Frozen { get; private set; }
    public void Freeze();                                        // 목록을 Order로 안정 정렬 후 잠금. 이후 변경 → InvalidOperationException

    // 단일 슬롯 (기본값 = Null 구현 — 모두 internal sealed, Core/State/: NullCombatRules·NullStatusRules·NullFloorBuilder·
    //            NullGrowthRules·NullReviver·NullBossRules). null 대입 → ArgumentNullException, Frozen 뒤 대입 → InvalidOperationException
    public ICombatRules Combat { get; set; }                     // P05. Null: Bump → InvalidOperationException("combat not installed"), ApplyDamage는 HP만 줄임(쓰러짐 처리 없음)
    public IStatusRules Status { get; set; }                     // P05. Null: 강제 기다리기 없음, 비용 100, Apply는 인스턴스만 추가
    public IFloorBuilder Floors { get; set; }                    // P07. CreateBare 기본 = NullFloorBuilder: SetupRun은 아무것도 안 함, Build → InvalidOperationException("floor builder not installed").
                                                                 //      P04 InstallSession이 FallbackFloorBuilder를 넣고(CreateDefault·CreateSessionOnly), P07이 생성기로 바꾼다
    public IGrowthRules Growth { get; set; }                     // P08 (AD-31). Null: GiveExp → InvalidOperationException("growth not installed"), ProcessLearnQueue는 아무것도 안 함
    public IReviver Reviver { get; set; }                        // P09. Null: false
    public IBossRules Boss { get; set; }                         // P10. Null: 스크립트 행동 없음, OnDefeated는 아무것도 안 함

    // 순서 있는 목록 (Order 오름차순)
    public IList<ITimePhase> TimePhases { get; }
    public IList<IStatModifierSource> StatSources { get; }
    public IList<IMovementListener> MovementListeners { get; }
    public IList<IDamageListener> DamageListeners { get; }
    public IList<IKillReward> KillRewards { get; }

    // ID 등록표
    public IDictionary<CommandKind, ICommandHandler> CommandHandlers { get; }
    public IDictionary<string, IAiBrain> Brains { get; }         // "ally", "wild", "boss"
    public IDictionary<string, IMoveEffect> MoveEffects { get; } // MoveEffectDef.Type → 행동
    public IDictionary<string, IItemEffect> ItemEffects { get; } // ItemId → 행동
    public IList<IBehaviourCatalog> SubCatalogs { get; }         // 모듈 내부 등록표(상태·함정·페인터·보스 스크립트)
    public bool Has(BehaviourKind kind, string id);              // IBehaviourCatalog

    // 설치 표시 (AD-23, 리뷰 002 M-11): 구현 없는 partial void는 조용히 사라지므로 설치 여부를 눈에 보이게 한다
    public IReadOnlyList<string> InstalledModules { get; }       // 설치 순서
    public void MarkInstalled(string module);                    // 같은 이름 두 번 또는 Frozen 뒤 → InvalidOperationException
}

// ---- Order 상수 (RuleOrder 정적 클래스, const int) ----
// TimePhases:        StatusTicks = 100 (P05), Regen = 200 (P09), Light = 300 (P09), Respawn = 400 (P07)       — R-002 ① (a)~(d)
//                    FocusCount = 450 (P06, 집중 대상 시야 밖 정수 시각 세기 — 규칙 결과에 순서 영향 없음)
// StatSources:       Knot = 400 (P09), Terrain = 500 (P03), StatusAdd = 600 (P05), StatusMul = 700 (P05), BossPhaseMul = 710 (P10)  — R-005 4~7단계
// MovementListeners: Trap = 100 (P09), Shrine = 200 (P09), ManualDiscovery = 300 (P09)
// DamageListeners:   StatusOnDamage = 100 (P05), AiOnDamage = 200 (P06), BossPhase = 300 (P10)
// KillRewards:       Exp = 100 (P08), Drop = 200 (P09)

public interface ICommandHandler
{
    RejectReason Validate(World w, Command c);                   // None이면 통과. 상태를 바꾸지 않는다
    void Execute(World w, Command c);                            // Validate 통과 후에만 호출. 시각 소비는 처리기 책임(ActionClock)
}

public interface ITimePhase
{
    int Order { get; }
    GameTime? NextTime(World w, GameTime after);                 // 정수 시각 외의 사건 시각(상태 틱). 없으면 null
    void Run(World w, GameTime t);                               // t의 사건 처리. 런이 끝나면(w.Run.Ended — 주인공 패배·승리) 즉시 return
}
// ITimePhase.Run 호출 규칙(QA 006 OBS-2, AD-42): 턴 엔진은 **모든 사건 시각**에 모든 단계의 Run(t)를 Order 순으로 부른다 — 정수 시각뿐 아니라
// 어느 단계든 NextTime으로 알린 소수 시각(상태 틱 1.5 등)과 시험 훅 ApplyAt 시각에도(ARCHITECTURE §4.2, QaTurnEngineEdgeTests C06 "ph@1.5").
// 그래서 정수 턴 작업(자연 회복·빛·재출현·집중 카운트 등)은 반드시 t.IsWhole(GameTime, IC-01)을 먼저 확인하고 아니면 아무것도 하지 않는다
// (예: RespawnPhase.IsCheckTime). 자기 시각만 처리하는 단계(StatusTickPhase — 인스턴스의 틱·끝 시각 == t)는 그 검사로 충분하다.
// 할 일이 없는 시각에는 할당 없이 바로 돌아간다(성능, 리뷰 007 W-4).

public enum StatStage { Knot = 4, Terrain = 5, StatusAdd = 6, StatusMul = 7 }
public interface IStatModifierSource
{
    int Order { get; }
    StatStage Stage { get; }
    int AddFor(World w, Creature c, StatKind stat);              // Knot·Terrain·StatusAdd 단계: 더할 값(0 = 변화 없음)
    int PercentFor(World w, Creature c, StatKind stat);          // StatusMul 단계: 백분율(100 = 변화 없음)
}
// StatCalculator(계산은 internal State.StatPipeline, IC-09a): 4·5·6단계는 단계마다 AddFor 합을 더하고(6단계 뒤 최소 0),
// 7단계는 PercentFor를 모두 곱한 뒤 한 번 내림(AD-18). PercentFor < 0 → InvalidOperationException

/// 행동 종류 (비용 배율·로그). State에 둔다 — IStatusRules가 쓰므로(순환 방지).
public enum ActionKind { Move, Attack, Item, Wait, Search, Other }
public enum StatusApplyResult { Applied, Restarted, IgnoredWeaker, Immune, DazeImmune }

public interface IMovementListener
{
    int Order { get; }
    void OnEntered(World w, Creature c, Pos from, Pos to, MoveKind how);   // 걸음·자리 바꾸기·Travel 걸음·순간이동 도착
}

public interface IDamageListener
{
    int Order { get; }
    void OnDamaged(World w, Creature target, int amount, Creature source /* null 가능 */, HpCause cause);   // amount ≥ 1
}

public interface IKillReward
{
    int Order { get; }
    void OnWildFainted(World w, Creature wild, Creature killer /* null 가능 */);   // 보스·소환물에는 호출 안 됨
}

public interface IAiBrain
{
    void TakeTurn(World w, Creature self);                       // 반드시 시각을 쓴다(행동 또는 기다리기)
}

/// 성장 슬롯 (AD-31, 리뷰 002 N-03). 턴 엔진(P04)과 SessionTestHooks.GiveExp(P04)가 P08의 R-012·R-013을 부르는 유일한 길.
/// 구현 GrowthSlot(P08, IC-10d)은 GrowthRules의 같은 이름 정적 메서드에 위임만 한다. P08 이후 모듈은 GrowthRules를 직접 불러도 된다.
public interface IGrowthRules
{
    void GiveExp(World w, Creature member, int amount);         // R-012: 레벨업 끝까지·동료 상한·Lv20·진화·배우기 큐 적재 (그 하나에게만)
    void ProcessLearnQueue(World w);                             // R-013/AD-16: 큐 앞에서부터 처리, 가득이면 Pending 대기를 만들고 멈춤
}

public interface IReviver
{
    bool TryRevive(World w, Creature hero);                      // true면 쓰러짐 취소(HP·상태 처리 포함)
}

public interface IBossRules
{
    bool TryScriptedAction(World w, Creature boss);              // 보스 두뇌가 R-018 전에 부름. 행동했으면 true
    void OnDefeated(World w, Creature boss, Creature killer);    // 소환물 정리·보상·계단·경험치·승리
}

public interface IMoveEffect
{
    /// 명중한 대상마다(또는 자신·아군 기술의 대상에) 호출. 확률이 있는 효과의 굴림은 Combat이 ③에서 이미 했다(rolledSuccess).
    void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess);
    bool CanUse(World w, Creature user, MoveDef move, MoveEffectDef effect);   // 소환 가능 여부 등. 기본 true
}

public interface IItemEffect
{
    RejectReason ValidateTarget(World w, ItemDef item, TargetRef target);      // R-022 표
    void Apply(World w, ItemDef item, TargetRef target);                        // 소비·식별 뒤 호출. 선택 대기가 필요하면 Pending.Item을 만든다
    void ApplyChoice(World w, ItemDef item, ChoiceRef choice);                  // 선택 대기의 답 (단련·감정만)
}
```

```csharp
// P04: Core/Session/RuleSetFactory.cs
namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        public static RuleSet CreateDefault();   // CreateBare → InstallSession(기본 명령·FallbackFloorBuilder·Terrain 소스, MarkInstalled("session")) → 아래 partial 순서대로 → Freeze
        public static RuleSet CreateSessionOnly();   // 시험용(리뷰 002 N-03): CreateBare → InstallSession만, Freeze 안 함. 시험이 가짜 구현·리스너를 넣고 Freeze()한 뒤 넘긴다
        static partial void InstallCombat(RuleSet r);     // P05  Core/Rules/Combat/CombatInstall.cs
        static partial void InstallStatus(RuleSet r);     // P05  Core/Rules/Status/StatusInstall.cs
        static partial void InstallMoves(RuleSet r);      // P05  Core/Rules/Moves/MovesInstall.cs
        static partial void InstallAi(RuleSet r);         // P06  Core/Ai/AiInstall.cs
        static partial void InstallGen(RuleSet r);        // P07  Core/Gen/GenInstall.cs
        static partial void InstallGrowth(RuleSet r);     // P08  Core/Rules/Growth/GrowthInstall.cs
        static partial void InstallRecruit(RuleSet r);    // P08  Core/Rules/Recruit/RecruitInstall.cs
        static partial void InstallInventory(RuleSet r);  // P08  Core/Rules/Inventory/InventoryInstall.cs
        static partial void InstallItems(RuleSet r);      // P09  Core/Rules/Items/ItemsInstall.cs
        static partial void InstallSurvival(RuleSet r);   // P09  Core/Rules/Survival/SurvivalInstall.cs
        static partial void InstallTraps(RuleSet r);      // P09  Core/Rules/Traps/TrapsInstall.cs
        static partial void InstallBoss(RuleSet r);       // P10  Core/Rules/Boss/BossInstall.cs
    }
}
```

- 설치 파일은 `namespace SpiritDepths.Core.Session { public static partial class RuleSetFactory { static partial void InstallX(RuleSet r) { r.MarkInstalled("x"); … } } }` 한 개 메서드만 담는다. 본문은 첫 줄 `MarkInstalled` + 자기 모듈의 공개/internal 클래스를 만들어 `r`에 넣는 것뿐.
- 설치 이름(= `MarkInstalled` 인자, 소문자): `session`(P04), `combat`·`status`·`moves`(P05), `ai`(P06), `gen`(P07), `growth`·`recruit`·`inventory`(P08), `items`·`survival`·`traps`(P09), `boss`(P10). 각 작업은 `RuleSetFactory.CreateDefault().InstalledModules`에 자기 이름이 있음을 시험하고, P11이 13개 전부를 단언한다. 호스트 설치(`HostWiring`)는 `RuleSet`이 아니라 `GameHost`에 표시한다(IC-14a, AD-33).
- **앞 작업의 시험은 설치 결과를 단언하지 않는다**: `CreateDefault()`의 슬롯이 Null인지, `InstalledModules` 전체가 무엇인지는 뒤 작업이 설치하면 바뀐다. Null 동작·가짜 구현 시험은 `RuleSet.CreateBare()`(P03) 또는 `RuleSetFactory.CreateSessionOnly()`(P04 — 세션 설치만, 동결 전)에 가짜를 넣고 `Freeze()`한 `RuleSet`으로 한다(예: P04의 가짜 `IMovementListener`·가짜 `IGrowthRules`). 각 작업은 "자기 이름이 있다"만 단언한다(전체 목록은 P11).
- 성장 슬롯: `GrowthInstall`(P08)이 `r.Growth = new GrowthSlot();`을 넣는다. `AwardKill`(`IKillReward`)은 P08 안에서 `GrowthRules.GiveExp`를 직접 부른다.
- 명령 처리기 소유: P04 `Move`·`Wait`·`Rest`·`Descend`·`Travel` / P05 `UseMove` / P06 `SetPartyMode`·`Focus` / P08 `PickUp`·`Drop`·`UseItem`·`ChooseItemTarget`·`Release`·`LearnChoice` / P09 `Throw`·`Equip`·`Unequip`·`Search`. 처리기가 없는 명령 → `NotSupported`.
- 기술 효과 소유: P05 `status`·`selfStatus`·`healPct`·`drain` / P10 `summon`. 아이템 효과: P08 `bond_ribbon` / P09 나머지 전부.

## IC-09 세션·턴 엔진·이동·능력치

### IC-09a 능력치 (`SpiritDepths.Core.Rules.Stats`, P03)

공개 표면은 `StatCalculator`·`TerrainStatSource` 그대로다. R-005 계산 자체는 **`internal static class StatPipeline`(`Core/State/StatPipeline.cs`)**에 있다 — `Creature.MaxHp`가 항상 계산값이어야 하는데 State는 Rules/Stats를 참조할 수 없으므로(ARCHITECTURE §3.1 의존 방향). `StatCalculator`의 세 메서드는 같은 이름의 `StatPipeline` 메서드에 그대로 위임한다. 다른 모듈은 `StatCalculator`를 쓴다.

```csharp
public static class StatCalculator
{
    public static int Get(World w, Creature c, StatKind stat);   // R-005 1~7단계. Hp = 최대 HP
    public static int LevelValue(SpeciesDef s, StatKind stat, int level);   // floor((base×10 + growth10×(L−1))/10), 보스는 base. s null → ArgumentNullException, 비보스 level < 1 → ArgumentOutOfRangeException
    public static int BaseBeforeModifiers(World w, Creature c, StatKind stat);  // 1~3단계 (Override가 있으면 그 값). w·c null → ArgumentNullException
}
public sealed class TerrainStatSource : IStatModifierSource      // 상태 없음. 세션(P04)이 설치
{
    public int Order { get; }                                    // RuleOrder.Terrain (500)
    public StatStage Stage { get; }                              // StatStage.Terrain
    public int AddFor(World w, Creature c, StatKind stat);       // Agi이고 층이 있고 c.ElementId == "water"이고 c.Pos 칸이 Water → balance.waterAgiBonus(3), 아니면 0. w·c null → ArgumentNullException
    public int PercentFor(World w, Creature c, StatKind stat);   // 항상 100
}
```

### IC-09b 이동 (`SpiritDepths.Core.Rules.Movement`, P04)

시그니처·동작은 승인된 P04 구현(SPIRITDEPTHS-006, 리뷰 006 "계약 갱신 필요" 1~7)에서 옮겼다(SPIRITDEPTHS-022).

```csharp
// ActionKind는 State(IC-08)에 있다.
public static class RuleCosts                                   // 명령 기본 비용(0.25 단위)과 R-002 속도 상수. CODING_CONVENTION §1.6
{                                                               // Session이 아니라 여기 있는 이유: P05 이후 규칙 모듈은 Rules/Movement는 볼 수 있지만
                                                                // Session은 볼 수 없다(ARCHITECTURE §2.1) — 모두 ActionClock으로 같은 비용을 쓴다 (리뷰 006 contract-07)
    public const int Move = 4;                                   // 이동·자리 바꿈 1.0
    public const int Attack = 4;                                 // Move 명령의 기본 공격 1.0
    public const int UseMove = 4;
    public const int Wait = 4;
    public const int PickUp = 4;
    public const int UseItem = 4;
    public const int Throw = 4;
    public const int Drop = 4;
    public const int Equip = 4;
    public const int Search = 8;                                 // 2.0
    public const int Free = 0;                                   // 시각 0 명령(Descend·파티 명령·Release·LearnChoice·ChooseItemTarget)
    public const int FastMovePercent = 50;                       // R-002: 빠른 종의 ActionKind.Move만 50%
    public const int PercentBase = 100;                          // 100% = 비용 그대로
}

public static class ActionClock
{
    /// NextTime += baseQuarters × speed% × status% / (PercentBase × PercentBase).
    ///   speed% = (c.Species.Fast && kind == ActionKind.Move) ? RuleCosts.FastMovePercent : RuleCosts.PercentBase
    ///   status% = w.Rules.Status.CostPercent(w, c, kind)
    /// 정수만(분자 long). 나누어떨어지지 않으면(0.25 단위가 아님) InvalidOperationException(콘텐츠·규칙 버그 — AD-02).
    /// w·c null → ArgumentNullException, baseQuarters < 0 → ArgumentOutOfRangeException, status% < 0 → InvalidOperationException
    public static void Spend(World w, Creature c, int baseQuarters, ActionKind kind);
    public static void Wait(World w, Creature c);                // = Spend(w, c, RuleCosts.Wait, ActionKind.Wait)
}

public static class MovePolicy                                  // C-05 / AD-09
{
    public static Func<Pos, bool> ForWild(World w, Creature mover);          // 벽·숨은 비밀 문·모든 생물
    public static Func<Pos, bool> ForPartyMember(World w, Creature mover);   // 벽·숨은 비밀 문·파티 시야에 보이는 생물·드러난 함정
    public static Func<Pos, bool> ForTravel(World w, Pos destination);       // 벽·숨은 비밀 문·보이는 야생·드러난 함정·기억/시야 밖 칸·목적지가 아닌
                                                                             // 마르지 않은 빛샘(Tile.Spring) (동료는 통과, 마른 샘 Tile.SpringDry는 바닥) — 037
}

public static class MovementRules                               // 이름이 Movement가 아닌 이유: 네임스페이스 Rules.Movement (AD-20)
{
    public static RejectReason ValidateHeroMove(World w, Dir d); // Blocked / Icebound (R-003)
    public static void HeroMove(World w, Dir d);                 // 빈 칸 → Step, 동료 → Swap, 야생 → w.Rules.Combat.Bump
    public static bool Step(World w, Creature c, Dir d);         // AI용 한 걸음(검사 포함). 문·풀·물·리스너 처리, 시각은 호출자가 ActionClock
    public static void Teleport(World w, Creature c, Pos to);    // 순간이동: 도착 칸에서 들어섬 처리 전체(아래 순서, MoveKind.Teleport)
    public static StepDecision Approach(World w, Creature c, Pos goal, Func<Pos, bool> policy);   // StepPlanner 감싸기.
                                                                 // goalHasBlockingCreature = goal에 c가 아닌 생물이 있고 policy(goal)가 true
    public static void PlaceArrivals(World w);                   // R-019: 주인공 = 입구, 동료 영입 순으로 후보 칸
}
```

- 칸에 들어설 때 처리 순서(`Step`/`Swap`/`Teleport` 공통): 위치 변경 → 문 열림·닫힘(이전 칸 문이 비면 닫힘) → 키 큰 풀 → 짧은 풀 → 얕은 물(그을음 제거: `w.Rules.Status.Remove(w, c, "burn", RemoveReason.Water)`) → 파티 시야 갱신 → `MovementListeners`(함정 → 샘터 → 수동 발견).
- **`ForTravel(World w, Pos destination)` (SPIRITDEPTHS-037, R-019 "샘터 피해 가기", F-023 AC-14)**: 예전 `ForTravel(World)`를 **대체**했다(겹쳐 쓰기 아님 — 옛 시그니처는 없다). 막힘 판정 순서: `TerrainBlocked`(지도 밖·벽·숨은 비밀 문) → 기억도 시야도 아닌 칸 → 드러난 함정 → `p != destination`이고 `Tile.Spring`(마르지 않은 빛샘) → 보이는 야생. 마른 샘(`Tile.SpringDry`)은 바닥이라 막지 않는다. w null → ArgumentNullException. 굴림 없음(칸 하나 더 읽기). 유일한 사용자: `SessionCommandHandlers`의 Travel 계획(private `AutoRules.Plan` — internal `ValidateTravel`·`CanTravelStep`·`TravelStep`이 모두 이 경로) — 시작 시 길 없음 → `NoPath` 거부, 걸음 사이 길 없음 → `AutoStopped(NoStep)`(조건 7).
- **BFS 버퍼(리뷰 006 contract-09 — SPIRITDEPTHS-024로 해소, AD-38)**: `Approach`와 `PlaceArrivals`는 `World.PathBuffer`(IC-07 internal)에 계산하므로 호출마다 `DistanceField`를 할당하지 않는다(공개 시그니처 변화 없음, 결과·굴림 순서 동일 — `PathBufferTests`). `policy`는 계산 도중 불리므로 `Approach`를 다시 부르면 안 된다(버퍼 재진입 불가). 먼 목표 BFS 비용(80×40 개방 지도 약 0.9 ms, 리뷰 024)은 P06·P11 Sim에서 ARCHITECTURE §11 예산과 다시 견준다.
- **리스너 루프 중단 규칙(AD-26, 리뷰 002 M-09)**: 리스너 하나가 끝날 때마다 `c`가 아직 살아 있고, `c.Pos == to`이고, 런이 끝나지 않았는지 본다. 하나라도 아니면 남은 리스너를 부르지 않는다. 순간이동 함정이 리스너 안에서 `Teleport`를 부르면 도착 칸에서 들어섬 처리 전체(리스너 포함)가 **중첩으로 한 번** 돌고, 바깥 루프는 그 뒤 위치가 `to`가 아니므로 멈춘다. 그래서 샘터·수동 발견은 도착 칸에서만, 각각 한 번만 일어난다(R-025 "순간이동이면 도착 칸에서"). 리스너는 기준 칸으로 언제나 `c.Pos`(= 그 호출의 `to`)를 쓴다.

### IC-09c 세션 (`SpiritDepths.Core.Session`, P04)

> **계약 동기화 12(SPIRITDEPTHS-057)**: 밟아서 줍기·`Travel(cell, thenDescend)` 도착 처리·`Approach` 자동 행동·`Rest` 거부와 `AwakeWild` — **IC-19c**. 새 문구 — IC-19e.

시그니처·동작은 승인된 P04 구현(SPIRITDEPTHS-006, 리뷰 006 "계약 갱신 필요" 1~7)에서 옮겼다(SPIRITDEPTHS-022). `Texts.DeathCause`의 출처 인자(종 Id)와 "런 종료 알림"은 AD-35(SPIRITDEPTHS-023)의 계약이고 SPIRITDEPTHS-025가 코드에 적용했다.

```csharp
public enum SessionState { AwaitingCommand, AwaitingLearnChoice, AwaitingItemChoice, AutoActive, RunEnded }

public sealed class StepResult                                   // 생성자는 internal (세션·호스트만 만든다)
{
    public bool Accepted { get; }
    public RejectReason Reject { get; }                          // 받아들여지면 None
    public IReadOnlyList<GameEvent> Events { get; }              // 시간순. 구성은 아래 "StepResult.Events 구성"
    public SessionState State { get; }                           // 이 결과 뒤 세션 상태. 호스트는 자동 행동 진행 여부를 이것(AutoActive)으로 판단한다
    public AutoStopReason? AutoStop { get; }                     // 이 결과에서 멈춘 Travel/Rest의 이유. 멈춘 것이 없으면 null (아래)
    internal void Append(GameEvent e);                           // 호스트 관찰자 전용(Guide·Log). null → ArgumentNullException
    internal static StepResult Combine(IReadOnlyList<StepResult> parts);   // 여러 단계를 하나로(RunAuto·시험 훅): 이벤트 이어 붙임,
                                                                 // Accepted = 모두 받아들여짐, Reject = 첫 거부, State·AutoStop = 마지막 단계의 것
}

public sealed class GameSession
{
    public static GameSession NewRun(ContentDb db, uint seed, string starterId, RuleSet rules = null);   // 1층 생성·도착까지 (Start 포함, 결과 = LastResult).
                                                                 // rules null → RuleSetFactory.CreateDefault(). 스타터가 아닌 종 → ArgumentException
    public static GameSession FromWorld(World w);                // 세이브 복원·시험 구성용 (시작하지 않음). w null → ArgumentNullException
    public World World { get; }
    public SessionState State { get; }
    public StepResult LastResult { get; }                        // 가장 최근 Start/Submit/Continue(그리고 StopAuto·시험 훅)의 결과. Start 전 null
    public StepResult Start();                                   // 첫 진행(주인공 입력까지). 두 번 부르면 InvalidOperationException
    public StepResult Submit(Command c);                         // AutoActive 중이면 먼저 자동 행동을 멈춘다(아래). Start 전 → InvalidOperationException, c null → ArgumentNullException
    public StepResult Continue();                                // 다음 Travel/Rest 한 단계. AutoActive가 아니면 InvalidOperationException.
                                                                 // Travel 다음 걸음이 없으면 AutoStopped(NoStep)으로 멈춘다(시각 흐름 없음)
    public StepResult RunAuto(int maxSteps = 10000);             // AutoActive인 동안 Continue 반복(최대 maxSteps). 결과 = 그 단계들의 Combine.
                                                                 // 한 번도 안 돌면 LastResult. maxSteps < 0 → ArgumentOutOfRangeException
    public void StopAuto();                                      // 자동 행동 취소: World 변화 없음, State = AwaitingCommand,
                                                                 // LastResult = [AutoStopped(Interrupted), LogLine] (Accepted, AutoStop = Interrupted). 자동 행동이 없으면 아무 일도 없음
    public string Fingerprint();                                 // = WorldJson.Encode(World) (P03) — 시험 상태 비교용
    public SessionTestHooks Testing { get; }                     // IC-13, 처음 쓸 때 만든다 (Session → Testing의 유일한 예외, CODING_CONVENTION §1.2)
}

public sealed class FallbackFloorBuilder : IFloorBuilder         // P04: 생성 모듈 전 임시. 상태 없음
{
    public const int RoomSize = 9;                               // 방 내부 크기 (격자 11×11 = 방 + 둘레 벽 1칸)
    public void SetupRun(World w);                               // 아무것도 안 함 (w null → ArgumentNullException)
    public FloorState Build(World w, int floor);                 // 9×9 방, 입구(올라가는 계단) (1,1). 내려가는 계단 (9,9)은 floor < floors.json 최대 층일 때만
                                                                 // (마지막 층에는 없음 — R-019 "10층은 없음"). 야생·아이템·함정 없음, 재출현 꺼짐, ArrivalTime = w.Now.
                                                                 // 지역·종류 = floors.json의 그 층(없는 층 → 첫 지역, Normal). floor < 1 → ArgumentOutOfRangeException
}

public static class LogWriter
{
    public static readonly IReadOnlyList<EventKind> SilentKinds; // 줄을 만들지 않는 종류: CreatureMoved, DoorChanged, TileChanged, VisionChanged,
                                                                 // StatusTicked, GuideTriggered, LogLine
    public static IReadOnlyList<LogLineEvent> Describe(World w, IReadOnlyList<GameEvent> stepEvents);   // 이벤트 → 한국어 줄 (R-030, IP 문구).
                                                                 // 이벤트 순서대로, 줄의 시각 = 그 이벤트의 시각. w·stepEvents null → ArgumentNullException.
                                                                 // 규칙이 없는 EventKind → ArgumentOutOfRangeException
    internal static IReadOnlyList<LogLineEvent> Describe(World w, IReadOnlyList<GameEvent> stepEvents, CreatureNames atStepStart);   // 세션용 (아래 "생물 이름")
}

internal sealed class CreatureNames                              // 단계 시작 시점 생물 Id → (종, 편). 세션 전용, 저장하지 않음 (리뷰 006 F2)
{
    internal static CreatureNames Take(World w);                 // 지금 World의 모든 생물
    internal CreatureNames Copy();
    internal bool TryGet(int id, out string speciesId, out Side side);
    internal void After(GameEvent e);                            // 그 이벤트의 줄을 쓴 뒤 신원 변화 반영: Evolved → 새 종, 성공한 RecruitAttempted → Ally,
                                                                 // CreatureSpawned·CreatureFainted → 그 이벤트의 종·편
}

public static class Texts                                       // 한국어 고정 문구 (로그·거부 사유·사인, CODING_CONVENTION §1.7)
{
    public const string Strong = "상성 유리!";
    public const string Weak = "상성 불리…";
    public const string Immune = "면역";
    public const string LightOut = "빛이 꺼짐";                  // 빛이 다해 쓰러진 사인 (R-011, R-027)
    public const string Unknown = "알 수 없음";                  // 알 수 없는 공격자·원인
    public static string Reject(RejectReason r);                 // 거부 사유 한 줄 (F-024 AC-03). None → 빈 문자열, 정의 밖 값 → ArgumentOutOfRangeException
    public static string DeathCause(World w, HpCause cause, string sourceSpeciesId, string detailId);   // R-027 마지막 피해의 사인 (아래 표). w null → ArgumentNullException.
                                                                 // 출처는 종 Id(AD-35 — 단계 끝에는 공격자가 World에 없을 수 있음). 부르는 곳: Session 런 종료 알림(아래)
    public static string ItemName(World w, string itemId);       // 보이는 아이템 이름(R-023): 미확인이면 배정된 색·문양 + "이슬"/"부적"("붉은 이슬", "별 부적"),
                                                                 // 배정 전이면 "이슬"/"부적", 확인됐거나 미확인 종류가 아니면 진짜 이름. 모르는 Id → 그대로(null → Unknown)
    // internal: 조사 IGa(이/가)·EulReul(을/를)·EunNeun(은/는)·EuroRo(으로/로), HasFinal(받침 판정) — Session 안에서만
}
```

**`Texts.DeathCause` 인자 뜻** (리뷰 006 contract-08a, AD-35 — 인자는 `DeathRecord`의 세 값. 규칙 모듈은 같은 값을 `ApplyDamage(…, source, detailId, …)`·`World.EndInDefeat`로 넘긴다):

| `cause` | `sourceSpeciesId` | `detailId` | 결과 |
|---|---|---|---|
| `Attack`, `Drain` | 공격한 생물의 종 Id(null 가능) | 쓴 기술 Id(기본 공격 `bump` 포함, null 가능) | `"<종 이름> · <기술 이름>"` 예 "흙강아지 · 기본 공격". 종 null·모르는 Id → 앞쪽 `Unknown`, 기술 null·모르는 Id → 뒤쪽 `Unknown` |
| `Burn` | 쓰지 않음 | 쓰지 않음 | `burn` 상태 이름("그을음"), 콘텐츠에 없으면 `Unknown` |
| `Light` | 쓰지 않음 | 쓰지 않음 | `LightOut` ("빛이 꺼짐") |
| `Trap` | 쓰지 않음 | 함정 Id | 함정 이름("가시 함정"), null·모르는 Id → `Unknown` |
| 그 밖 | 있으면 그 종 이름 | 쓰지 않음 | 종 이름, null·모르는 Id → `Unknown` |

**런 종료 알림** (AD-35, 리뷰 022 W2 — 사인 문장을 만드는 유일한 경로). 규칙 모듈(Combat·Survival·Traps·Boss)은 Session을 참조할 수 없으므로(ARCHITECTURE §2.1) 문장을 만들지 않고, 런을 끝낼 때 `World.EndInDefeat`/`EndInVictory`(IC-07)로 구조화 기록만 남긴다.
- **언제**: `GameSession`이 한 단계의 결과를 만드는 단일 지점(`Finish` — Start·Submit·Continue·`RunOutsideCommand`가 모두 거침)에서, `World.TakeEvents()`와 `LogWriter` **전에**: `w.Run.EndPending`이면
  1. `Result == Defeat` → `w.Run.DeathCause = Texts.DeathCause(w, d.Cause, d.SourceSpeciesId, d.DetailId)` (`d = w.Run.PendingDeath`, null이면 `Texts.Unknown`). 승리 → `DeathCause`는 null 그대로.
  2. `w.Emit(new RunEndedEvent(w.Now, w.Run.Result, w.Run.DeathCause))` — 그래서 `RunEnded`는 그 단계의 **마지막 규칙 이벤트**이고, 같은 단계의 로그 줄 "쓰러지고 말았다… (사인)"이 이 이벤트에서 나온다.
  3. `w.Run.ClearEndPending()`.
- 런은 한 번만 끝난다(`EndIn…`이 두 번째부터 false). 끝난 뒤 턴 엔진은 바로 멈추고(ARCHITECTURE §4.2 `if Run.Ended`), 이후 명령은 `RunEnded` 거부(지문 불변, `RunEnded` 이벤트 다시 없음).
- 거부 경로(`Rejected`)는 알림을 하지 않는다(상태 불변 — R-029). 규칙은 단계 안에서만 런을 끝낸다: 단계 밖에서 규칙을 직접 부르는 시험은 `Run.Result`·`PendingDeath`를 직접 단언한다.
- `GameHost`는 지금처럼 결과의 `RunEnded` 이벤트를 보고 저장 삭제·`IRunPersistence.RecordRunEnd`를 한다 — 그 시점에 `Run.DeathCause`·`FinalAllySpeciesIds`가 이미 채워져 있다.

**`StepResult.Events` 구성** (리뷰 006 X-02·contract-10):

| 경우 | `Events` | `Accepted` | `State` | `AutoStop` |
|---|---|---|---|---|
| 거부 | `[CommandRejected, LogLine]` | false | 그대로 | null |
| 자동 행동 중 Submit, 거부 | `[AutoStopped(Interrupted), CommandRejected, LogLine(중단 줄), LogLine(거부 줄)]` | false | `AwaitingCommand` | `Interrupted` |
| 받아들여짐 | `[단계 이벤트…, LogLine(단계 줄)…]` | true | 진행 후 상태 | 이번 단계에서 멈춘 자동 행동의 이유, 없으면 null |
| 자동 행동 중 Submit, 받아들여짐 | `[AutoStopped(Interrupted), 단계 이벤트…, LogLine(중단 줄), LogLine(단계 줄)…]` — 중단 줄은 단계 이벤트 뒤, 단계 줄 앞 | true | 진행 후 상태 | 새 명령이 이번 단계에서 멈춘 자동 행동의 이유, 없으면 `Interrupted` |
| `StopAuto()` (`LastResult`) | `[AutoStopped(Interrupted), LogLine]` | true | `AwaitingCommand` | `Interrupted` |

- `AutoStop` = **이번 결과에서 멈춘** 자동 행동의 이유다. Submit이 새 Travel/Rest를 시작해 그 단계 뒤에도 계속되면 `AutoStop = Interrupted`(앞의 것이 멈췄으므로)이고 `State = AutoActive`다. 그래서 호스트·Runtime은 자동 행동이 진행 중인지를 `AutoStop`이 아니라 **`State == AutoActive`**로 판단한다.
- 자동 행동 걸음의 `TurnEngine.Advance`가 런을 끝내면 **도착 여부와 상관없이** 자동 행동은 조용히 버려진다: `AutoStopped` 이벤트 없음, `AutoStop` null, `State = RunEnded`(멈춤 조건 판정 — `Arrived` 포함 — 은 Advance가 주인공 차례로 돌아왔을 때만 한다. 예: Travel이 목표에 닿은 뒤 같은 Advance에서 야생이 주인공을 쓰러뜨림 → `AutoStopped(Arrived)` 없음. 현재 코드 — 기획 문서에 명시 없음, QA 025 O-1). **`AutoStopped(Arrived)` 뒤에 `RunEnded`가 오는 경우(059 차례 — 계약 동기화 13 1회차에서 바로잡음, IC-19c 2)**: Travel의 멈춤 판정이 `Arrived`이면 `GameSession.EvaluateAutomation`이 ① `StopAutomation(Arrived)` — `AutoStopped(Arrived)`를 **먼저** 내고 → ② `AutoPickUp()`(그 칸에 아이템이 있으면 `PickUp` 처리기 + 자체 `TurnEngine.Advance`) → ③ `ThenDescend`이고 ②가 주인공 차례로 끝났으면 `ArrivalDescend()`(조건이 맞으면 `Descend` 처리기 + 자체 `TurnEngine.Advance`)를 부른다. 그래서 그런 경로는 둘이다 — **도착 줍기**(②)의 Advance가 런을 끝내거나, **도착 내려가기**(③)의 Advance가 런을 끝내면 — 어느 쪽이든 `AutoStopped(Arrived)`는 이미 앞에 있고 `Finish`가 `RunEnded`를 그 뒤에 덧붙인다(여전히 그 걸음의 마지막 규칙 이벤트, `StepResult.AutoStop = Arrived`, `State = RunEnded`). ②의 Advance가 런을 끝내면 ③은 없다. 059 전의 차례(줍기의 Advance 뒤에 `AutoStopped(Arrived)`)는 더 이상 맞지 않는다.
- **World.Log에 넣지 않는 줄**: 거부 줄, `StopAuto` 줄, Submit 중단 줄은 결과(`Events`)에만 있고 `World.Log`에는 넣지 않는다(지문 불변 — R-029). 받아들여진 단계의 줄만 `World.Log`에 쌓인다.
- 호스트 관찰자(`IStepObserver`)는 그 뒤에 `GuideTriggered`·`LogLine`을 `Append`로 덧붙일 수 있다.

**로그 침묵 규칙** (리뷰 006 contract-08b, `LogWriter`): 모든 R-030 판정은 줄을 하나 이상 낸다. 줄을 내지 않는 것은 다음뿐이다.
- `SilentKinds`의 종류 전부(연출 전용이거나 같은 단계의 다른 이벤트가 이미 기록함).
- 조건부: `HpChanged`의 `Cause == Attack`(피해는 `AttackResolved` 줄에 있음) 또는 `Delta == 0`; `StatusResisted`의 `Weaker`(IC-05 "로그 없음"); `CreatureRemoved`의 `SummonDispelled`가 아닌 것(`Fainted`·`Released`는 `CreatureFainted`·`AllyReleased`가 기록); `AiStateChanged`의 `To`가 `Hunting`·`Fleeing`이 아닌 것; `LightChanged`의 `Crossed == false`.

**생물 이름** (`LogWriter`): 생물은 종 이름(야생은 앞에 "야생 "), 아이템은 `Texts.ItemName`으로 쓴다.
- 세션은 각 단계(Start·Submit·Continue) 시작에 `CreatureNames.Take(World)`로 스냅숏을 찍어 internal `Describe(w, events, names)`에 넘긴다. 그 사본을 이벤트를 따라 갱신하므로, 줄은 **그 시점의** 이름을 쓴다(이번 단계에 떠나보낸 동료·사라진 소환물, 진화 전 종, 영입 성공 전 "야생").
- 공개 `Describe(w, events)`는 스냅숏이 없다: 현재 World의 생물, 그다음 같은 단계의 `CreatureFainted`·`CreatureSpawned` 이벤트로만 이름을 짓는다. 어디에도 없으면 "누군가".

## IC-10 규칙 모듈 공개 API

### IC-10a 전투 (`SpiritDepths.Core.Rules.Combat`, P05)

시그니처·동작은 승인된 P05 구현(SPIRITDEPTHS-007, 리뷰 007 2차 "계약 갱신 필요" 1~4 — D-1~D-5는 DECISIONS 2026-12-06에서 승인, AD-36·AD-37)에서 옮겼다(SPIRITDEPTHS-026).

```csharp
public interface ICombatRules                                   // State/RuleSet 옆에 정의 (P03), 구현 CombatRules (P05)
{
    void Bump(World w, Creature attacker, Creature target);      // 기본 공격(이동 명령에서): 기본 공격 기술(MoveDef.BumpId "bump")로 아래 "Execute 순서" 2~4단계,
                                                                 // 대상 = [target], 시각 RuleCosts.Attack(1.0, ActionKind.Attack). LastHeroTargetId는 바꾸지 않음(AD-27). null 인자 → ArgumentNullException
    void ApplyDamage(World w, Creature target, int amount, HpCause cause, Creature source, string detailId, bool deferFaint);
                                                                 // 피해의 단일 입구(ARCHITECTURE §4.3). detailId = 기술 Id(Attack — 기본 공격 "bump")·함정 Id(Trap)·그 밖 null (AD-35).
                                                                 // amount ≤ 0 또는 대상 HP가 이미 0 → 아무것도 안 함. 1) HP −= min(amount, HP), HpChanged(cause)
                                                                 // 2) DamageListeners를 Order 순으로(받은 양 = 실제로 줄어든 HP; 런이 끝나면 남은 리스너 생략)
                                                                 // 3) HP 0: deferFaint → w.AddPendingFaint(new PendingFaint(target.Id, cause, source?.SpeciesId, detailId)),
                                                                 //    아니면 즉시 쓰러짐 처리(아래, killer = source)
    void Heal(World w, Creature target, int amount, HpCause cause);   // 최대 HP에서 멈춤. amount ≤ 0·HP 0인 대상 → 아무것도 안 함. HP가 실제로 바뀔 때만 HpChanged(+delta, cause)
    void ResolvePendingFaints(World w);                          // 행동 끝(대상 순서대로) — §4.3. w.TakePendingFaints()로 꺼내(목록은 비워짐) 넣은 순서대로, 아직 World에 있고 HP 0인 항목만 처리.
                                                                 // 런이 끝나면 남은 항목은 버린다. 이 공개 오버로드는 killer = null
}

public sealed class CombatRules : ICombatRules                  // 상태 없음(미룬 쓰러짐 목록은 World — AD-35). CombatInstall: r.Combat = new CombatRules(),
{                                                               //   r.CommandHandlers[UseMove] = (internal) UseMoveHandler(Validate = MoveUse.Validate(w, w.Hero, c.Slot, c.Cell), Execute = MoveUse.Execute)
    public void Bump(World w, Creature attacker, Creature target);
    public void ApplyDamage(World w, Creature target, int amount, HpCause cause, Creature source, string detailId, bool deferFaint);
    public void Heal(World w, Creature target, int amount, HpCause cause);
    public void ResolvePendingFaints(World w);                   // = ResolvePendingFaints(w, null)
    internal void ResolvePendingFaints(World w, Creature killer);   // MoveUse가 행동한 생물을 killer로 넘긴다(IKillReward·IBossRules.OnDefeated의 killer)
}

public static class HitRules
{
    public static int HitChance(int moveAccuracy, int attackerAgi, int defenderAgi);   // clamp(acc + 3×(a−d), 20, 100) — R-006 **기본 수치 고정**.
                                                                 // 규칙의 실제 굴림은 balance.json(hitMin·hitMax·hitAgiFactor)을 쓰는 internal 오버로드 HitChance(BalanceDef, …)이고
                                                                 // 시험이 두 값이 같음을 확인한다. 바뀐 balance와 맞아야 하는 호출자는 굴림 결과(AttackResolved)를 본다.
                                                                 // 상수 HitMin·HitMax·AgiFactor는 internal — 공개 표면이 아니다(리뷰 007 W-2)
    public static bool IsAlwaysHit(World w, MoveDef move, Creature target);            // 명중 판정 없음(R-006): 기술 명중 "—"(Accuracy null), 대상이 꾸벅잠(asleep)·멍함(dazed),
                                                                 // 또는 AI "자는 중"인 **야생**(Side.Wild && Ai == Sleeping — 자는 중 영입된 동료는 Ai 값이 남아도 아님, 리뷰 007 B-1).
                                                                 // 상태 Id는 Combat이 직접 확인한다(Rules/Status를 참조할 수 없음 — AD-37). move·target null → ArgumentNullException
    public static int Damage(int power, int atk, int def, int variance, int effectiveness, int stab); // R-007: max(1, floor((P+ATK)×10×V×E×S / ((10+DEF)×100³))), long 분자·한 번 내림.
                                                                 // power ≤ 0 → 0(최소 없음). DEF < 0은 0으로
    public static int Stab(World w, Creature user, MoveDef move);                      // 무속성 기술 100, 기술 속성 ≠ 사용자 현재 속성 100,
                                                                 // 같으면 사용자 매듭의 "stab" 파라미터(공명 매듭 150) 또는 balance stabPct(125)
}

public static class MoveUse
{
    public static RejectReason Validate(World w, Creature user, int slot, Pos? target);      // 주인공 UseMove(R-008): slot이 1..MoveSlots.Count 밖이거나 빈 칸 → NoMove, 그 뒤 ValidateMove. 상태 불변
    public static RejectReason ValidateMove(World w, Creature user, string moveId, Pos? target); // AI·보스용(기술 ID로). 상태 불변. 모르는 moveId → KeyNotFoundException(프로그래머 오류). 검사 순서:
                                                                 //  1) Now < 재사용 준비 시각 → OnCooldown
                                                                 //  2) 효과마다(기술 정의 순): RuleSet.MoveEffects에 없는 Type → NotSupported, IMoveEffect.CanUse == false → NoTarget (리뷰 007 D-2, AD-37)
                                                                 //  3) 모양: 근접 = 이웃한 조준 칸에 적대 생물 없음, 탄·줄기 = 조준 칸이 1..R 밖이거나 맞을 적대 없음, 아군 = 유효한 파티원 없음 → NoTarget.
                                                                 //     퍼짐·자신·소환은 대상이 필요 없다(주변에 아무도 없는 퍼짐도 None)
                                                                 // **호출자(P06 두뇌·P10 보스 스크립트)는 None이 아닌 모든 값을 "이 기술은 지금 못 씀"으로 다룬다**
    public static IReadOnlyList<Creature> Targets(World w, Creature user, MoveDef move, Pos? target); // 굴림 순서(R-008): 사용자와의 체비쇼프 거리 오름차순 → 같으면
                                                                 // 야생은 생성 순(Id), 파티원은 파티 순서(주인공 → 영입 순). 안정. 읽기 전용 새 목록. move null → ArgumentNullException
    public static void Execute(World w, Creature user, string moveId, Pos? target);          // 검증을 통과한 뒤에만. 아래 "Execute 순서"
    // internal Perform(w, user, move, target, targets, baseCost) — Execute(RuleCosts.UseMove)와 Bump(RuleCosts.Attack, 조준 기록 없음)가 공유
}

/// 기술 모양별 범위·대상 칸 (리뷰 002 정리: Moves가 Combat을 참조하므로 모양 계산은 Combat에 둔다 — AD-29)
/// 거리는 체비쇼프, 직선은 공통 약속 "직선"(StraightLine). 직선은 벽·숨은 비밀 문·닫힌 문(아무도 서 있지 않은 문) 앞에서 멈추고 풀은 통과한다.
/// 파티(주인공·동료)와 야생이 서로 적대다.
public static class MoveShapes
{
    public static IReadOnlyList<Pos> Area(World w, Creature user, MoveDef move, Pos? target);     // 연출용 칸(MoveUsedEvent.Area): 근접 → [조준 칸]; 탄 → 첫 적대(포함) 또는 막힘 앞까지,
                                                                 // 최대 조준 칸까지; 줄기 → 사거리까지(막힘 앞); 퍼짐 → 반경 안의 보이는 칸(사용자 칸 제외, (y, x) 순); 자신 → [사용자];
                                                                 // 아군 → [조준 칸 또는 사용자]; 소환 → []. 조준 없는 근접·탄·줄기 → []
    public static bool InRange(World w, Creature user, MoveDef move, Pos target);            // 거리만(대상 검사 없음): 근접 1, 탄·줄기 1..R, 아군 ≤ R, 퍼짐 ≤ 반경, 자신 → 사용자 칸, 소환 → true
    // internal IsParty, Hostile, RawTargets(정렬 전 대상), AllyTarget(아군(R): 야생 사용자 → 자신, 파티 사용자 → 조준 칸의 파티원(조준 없음 → 자신), 거리 ≤ R·사용자 시야 안, 아니면 null)
}
```

**Execute 순서** (`MoveUse.Execute`; `Bump`은 2~4단계만):
1. AD-27 직전 조준 기록(아래).
2. `MoveUsed(user, move, target, Area)`.
3. 공격 모양(근접·탄·줄기·퍼짐 — 기본 공격 포함)은 `Targets` 순서로 대상마다(이미 World에 없는 대상은 건너뜀) — R-008 굴림 소비 규칙:
   ① 명중: `IsAlwaysHit`면 굴리지 않음, 아니면 d100 ≤ `HitChance`(balance). 빗나감 → `AttackResolved(Hit false)`, 다음 대상.
   ② 명중이고 위력 > 0 → V 굴림 → 피해 계산 → **`AttackResolved` → `ApplyDamage(Attack, user, move.Id, deferFaint: true)`**(→ `HpChanged` → 리스너, AD-36). 위력 0 → V 없이 `AttackResolved(Damage 0, Effectiveness 100)`.
   ③ 효과(기술 정의 순, 등록 안 된 Type은 건너뜀, 런이 끝나면 중단): 확률 있는 효과는 대상이 아직 살아 있고 World에 있을 때만 d100 ≤ 확률(100이어도 굴림)을 굴려 `rolledSuccess`로 넘긴다 — 쓰러진(미룬) 대상은 굴리지 않는다. 확률 없는 효과(selfStatus·healPct·drain·summon)는 굴림 없이 적용. `damageDealt` = 그 대상이 실제로 잃은 HP.
   자신·아군 모양은 대상마다 효과만(굴림 없음, `rolledSuccess` true, **`AttackResolved` 없음**). 소환 모양은 대상 반복 전에 `target = user`로 효과를 한 번 적용(굴림 없음, `AttackResolved` 없음).
4. 재사용 대기 준비 시각 = Now + 재사용(빗나가도), 미룬 쓰러짐 처리(대상 순서, killer = user; 가짜 전투 슬롯이면 공개 `ResolvePendingFaints(w)`), 행동 시각 `ActionClock.Spend(w, user, baseCost, ActionKind.Attack)`.

**쓰러짐 처리** (`ResolveFaint`, R-010·R-027 — 리뷰 007 D-4, DECISIONS 2026-12-06, AD-37). 런이 이미 끝났거나 그 생물이 이미 World에 없으면 아무것도 안 한다.
- 주인공: `w.Rules.Reviver.TryRevive(w, hero)`가 true면 쓰러짐 취소(이벤트는 Reviver가 냄, `CreatureFainted` 없음). false면 `w.EndInDefeat(…)`(아래 사인 기록)이 true일 때만 `CreatureFainted(Hero, cause)` — **주인공은 World에 남는다**(`CreatureRemoved` 없음).
- 동료: `RemoveCreature(Fainted)` → `CreatureFainted` → `CreatureRemoved(Fainted)` → 매듭이 있으면 그 칸에 놓고 `ItemPlaced(KnotFall)`(매듭 칸 비움).
- 야생: `RemoveCreature(Fainted)` → `CreatureFainted` → `CreatureRemoved(Fainted)` → 집중 대상이었으면 `Party.FocusId = null`·`FocusUnseenTurns = 0`·`FocusChanged(null)`(R-016) → 보스면 `IBossRules.OnDefeated(w, boss, killer)`, 소환물이면 끝, 그 밖은 `KillRewards`를 Order 순(경험치 100 → 드롭 200, 런이 끝나면 중단). killer = 즉시 처리면 `ApplyDamage`의 `source`, 미룬 쓰러짐이면 행동한 생물(공개 `ResolvePendingFaints(w)` → null).

- **사인 기록(AD-35, R-027)**: 런을 패배로 끝내는 곳은 Combat의 쓰러짐 처리 하나다. 주인공의 HP가 0이 되고 `w.Rules.Reviver.TryRevive(w, hero)`가 false면 `w.EndInDefeat(cause, sourceSpeciesId, detailId)`를 부른다 — 세 값은 **그 HP를 0으로 만든 피해**의 `ApplyDamage` 인자(`sourceSpeciesId` = 그때 `source?.SpeciesId`). 즉시 처리 피해(그을음 틱·함정·빛)는 그 호출 안에서, 미룬 쓰러짐(`deferFaint`)은 `ApplyDamage`가 HP 0일 때 `w.AddPendingFaint(new PendingFaint(target.Id, cause, source?.SpeciesId, detailId))`로 넣고, 행동 끝 `ResolvePendingFaints`가 `w.TakePendingFaints()`로 꺼내 넣은 순서대로 처리하며 주인공 항목에서 그 세 값으로 `EndInDefeat`를 부른다. 목록은 State(`World`, IC-07)에 있다 — `CombatRules`는 상태가 없다(ARCHITECTURE §3.2). 공격 행동은 끝나기 전에 반드시 `ResolvePendingFaints`를 부르므로 단계 사이에 목록은 비어 있다. Combat은 사인 문장(`Texts`)·`RunEndedEvent`를 만들지 않고 `Run.Result`·`DeathCause`를 직접 쓰지 않는다(Session이 그 단계 끝에 만든다 — IC-09c "런 종료 알림"). `CreatureFaintedEvent.Cause`(모든 쓰러짐)는 그 피해의 `HpCause`. `EndInDefeat`가 false(이미 승리로 끝남)면 아무것도 하지 않는다.
- **`World.LastHeroTargetId`(AD-27, 리뷰 002 M-08)**: `MoveUse.Execute`만 쓴다. `user`가 주인공이고 기술 모양이 근접·탄·줄기이며 명령의 조준 칸(`target`)에 Execute 시작 시점에 야생이 있으면 그 야생의 Id로 바꾼다(명중·빗나감·처치 여부와 무관 — "노린" 대상). 퍼짐·자신·아군·소환, 조준 칸에 야생이 없음, 기본 공격(`Move`로 부딪힘)은 값을 바꾸지 않는다. 생물이 사라지거나 층이 바뀌어도 지우지 않는다(Id는 재사용되지 않고, `Targeting.ForMove`는 현재 후보가 아닌 Id를 없는 것으로 본다). P05가 이 규칙을 시험하고 P11 `Targeting`(F-022 AC-02)이 읽는다.

### IC-10b 상태 (`SpiritDepths.Core.Rules.Status`, P05)

```csharp
public interface IStatusRules                                   // State/RuleSet 옆에 정의 (P03), 구현 StatusRules (P05)
{
    StatusApplyResult Apply(World w, Creature target, string statusId, int amount, Creature source); // R-009. amount = 턴(턴 상태) 또는 행동 수(멍함·꾸벅잠), < 1 → ArgumentOutOfRangeException.
                                                                 // 순서: 면역(현재 속성·보스·야생 전용) → 멍함 면역 구간 [S, S + immuneTurns) → 보스 절반(floor(d/2), 최소 1)
                                                                 // → 다시 적용(턴: 새 길이 > 남은 길이일 때만 다시 시작, 행동: 큰 쪽 유지) 또는 Now에 새 인스턴스. source null 가능
    void Remove(World w, Creature target, string statusId, RemoveReason reason);   // 있으면 지우고 StatusRemoved. 멍함을 지우면(이유 무관) Now부터 멍함 면역 구간 시작
    void RemoveAllBad(World w, Creature target, RemoveReason reason);              // 나쁜 상태 전부(적용 순)
    void RemoveAll(World w, Creature target, RemoveReason reason);                 // 모든 상태(적용 순)
    bool ConsumeForcedWait(World w, Creature c);                 // 차례 시작: 강제 기다리기 상태(멍함·꾸벅잠)가 있으면 **각각** 행동 1 감소(0이면 Expired로 제거 — 멍함은 면역 시작),
                                                                 // 그 차례는 기다리기(1.0 × 비용 배율), true. 없으면 false·변화 없음
    int CostPercent(World w, Creature c, ActionKind kind);       // 상태 비용 백분율의 곱을 한 번 내림(신속 50 × 둔화 200 / 100 = 100, AD-18)
    bool IsImmune(World w, Creature c, string statusId);         // 속성·보스·야생 전용 면역, 또는 멍함 면역 구간 안의 멍함
}
// StatusApplyResult는 State(IC-08)에 있다. 이벤트는 상태를 바꾼 뒤: StatusApplied / StatusResisted(Immune·DazeImmune·Weaker) / StatusRemoved.

public interface IStatusBehaviour                               // 상태 ID별 (StatusRules 등록표). 상태 없음 — 값은 World(statuses.json params)·인스턴스에서
{                                                               // 시그니처는 승인된 편차(리뷰 007 D-3, AD-37): 수치가 statuses.json params이므로 World를 받는다(CODING_CONVENTION §1.6)
    string Id { get; }                                           // statuses.json ID
    void OnApplied(World w, Creature c, StatusInstance s);       // 적용·다시 시작 직후 (젖음 → 그을음 제거)
    void OnTick(World w, Creature c, StatusInstance s);          // t0 + k 틱 한 번 (그을음 피해, 재생 회복). 틱 상태에만 불림
    int AddModifier(World w, Creature c, StatKind stat);         // R-005 6단계 더할 값 (젖음 AGI agiDelta −4; 최소 0은 계산기가), 0 = 없음
    int PercentModifier(World w, Creature c, StatKind stat);     // R-005 7단계 백분율 (강화 ATK atkPct 130, 단단함 DEF defPct 150), 100 = 없음
    int CostPercent(World w, Creature c, ActionKind kind);       // R-002 행동 비용 백분율 (신속 50, 둔화 200 — costPct), 100 = 없음
    bool BlocksMove { get; }                                     // 꽁꽁. **설명용**(리뷰 007 W-1): Rules/Movement가 "icebound" Id를 직접 확인한다(Rules/Status 참조 불가)
    bool ForcesWait { get; }                                     // 멍함·꾸벅잠 — StatusRules.ConsumeForcedWait가 읽음
    bool RemovedByDamage { get; }                                // 꾸벅잠(피해 ≥ 1이면 Damage로 제거) — StatusDamageListener가 읽음
    bool MakesTargetAlwaysHit { get; }                           // 꾸벅잠·멍함. **설명용**: HitRules가 "asleep"/"dazed" Id를 직접 확인한다(Combat은 Rules/Status 참조 불가)
}

public sealed class StatusRules : IStatusRules, IBehaviourCatalog   // RuleSet.Status 슬롯 + 11종 행동 등록표. 상태 없음(등록표는 생성 때 고정)
{
    public StatusRules();                                        // R-009 11종 행동(internal 클래스)
    public StatusRules(IEnumerable<IStatusBehaviour> behaviours);   // 사용자 등록표(시험). null → ArgumentNullException, null 원소·같은 Id 두 번 → ArgumentException
    public IStatusBehaviour Behaviour(string statusId);          // 그 Id의 행동, 없으면(null 포함) null
    public bool Has(BehaviourKind kind, string id);              // IBehaviourCatalog: BehaviourKind.StatusBehaviour의 등록 Id만 true
    // + IStatusRules 멤버
}
```

- **설치**(`StatusInstall`): `r.Status = rules`, `r.SubCatalogs.Add(rules)`(검증기가 상태 Id 등록을 확인), `TimePhases` ← internal `StatusTickPhase`(Order 100), `StatSources` ← internal `StatusStatSource`(StatusAdd 600·StatusMul 700), `DamageListeners` ← internal `StatusDamageListener`(Order 100 — 피해 ≥ 1이면 `RemovedByDamage` 상태를 `RemoveReason.Damage`로 제거).
- **틱 단계**(`StatusTickPhase`, R-002 ① (a)): 파티 순서 → 야생 생성 순, 한 생물 안에서 틱 상태를 statuses.json 순서(그을음 → 재생)로 틱한 뒤 만료(적용 순, `StatusRemoved(Expired)`). 틱은 t0 + k(k = 1..d), t0 + d 틱으로 끝난다. 피해는 `ApplyDamage`(즉시 쓰러짐), 주인공이 쓰러져 런이 끝나면 나머지는 처리하지 않는다. 소수 시각에도 불리며(IC-08 호출 규칙) 그 시각이 틱·끝 시각인 인스턴스만 처리하고, 할 일이 없으면 할당 없이 돌아간다. 등록표 밖 행동(시험용 `IStatusBehaviour`)은 턴 상태면 매 t0 + k에 `OnTick`이 불린다.
- **경계 선택(리뷰 007 D-5, 승인)**: 젖음의 `Weaker` 다시 적용은 적용이 아니므로 그을음을 지우지 않는다. 겁먹음(야생 전용)을 야생이 아닌 생물에 걸면 `StatusResisted(Immune)`("면역" 줄). 같은 길이 다시 적용은 `Weaker`(AppliedAt 그대로). 강제 기다리기 상태 둘은 한 번의 기다리기에 둘 다 줄어든다.

### IC-10c 기술 효과 (`SpiritDepths.Core.Rules.Moves`, P05)

```csharp
// MoveShapes는 IC-10a(Rules.Combat)에 있다. 이 모듈은 IMoveEffect 구현(internal, 상태 없음)과 등록(MovesInstall → RuleSet.MoveEffects[Type])만 가진다.
// 모양·대상·확률 굴림은 Combat(MoveUse)이 한다 — 효과는 결과만 적용한다. P05 효과는 모두 CanUse = true.
// "status"     : rolledSuccess이고 대상이 살아 있고 World에 있으면 w.Rules.Status.Apply(target, effect.StatusId, effect.Turns, user) (면역 → "면역")
// "selfStatus" : 굴림 없음. 사용자가 살아 있으면 Status.Apply(user, effect.StatusId, effect.Turns, user)
// "healPct"    : 대상이 max(1, floor(대상 최대 HP × pct / 100)) 회복, HpCause.Heal
// "drain"      : 사용자가 floor(대상이 실제로 잃은 HP × pct / 100) 회복, HpCause.Drain. 최소 없음(0이면 회복 없음), 대상이 쓰러져도 적용
// null 인자(w·user·target·effect) → ArgumentNullException
```

### IC-10d 성장 (`SpiritDepths.Core.Rules.Growth`, P08)

```csharp
public static class GrowthRules                                 // 이름이 Growth가 아닌 이유: 네임스페이스 Rules.Growth (AD-20)
{
    public static int KillExp(int receiverLevel, int wildLevel, ProgressionDef p);  // floor((2+Lv)×감쇠/100)
    public static void GiveExp(World w, Creature member, int amount);              // 레벨업 끝까지·동료 상한(주인공 현재 Lv)·Lv20·진화·배우기 큐 적재.
    //   순서: Exp += amount(최대 레벨이면 0) → ExpGained(amount, 그 직후 값 — 상한·레벨업 전, AD-46) → need 이상인 동안: 동료가 주인공 현재 Lv 이상이면
    //   Exp = need − 1로 자르고 멈춤(이벤트 없음), 아니면 LeveledUp → HpChanged(LevelUp, 최대 HP가 늘었을 때) → 그 레벨 배울 기술 큐 → (한 번만) 진화(Evolved,
    //   HpChanged(Evolve)) + 새 종의 같은 레벨 기술 큐. amount 0 → 아무것도 안 함, 음수 → ArgumentOutOfRangeException, 야생 → ArgumentException
    public static void AwardKill(World w, Creature wild);                          // 파티 순서로 GiveExp (IKillReward Order 100)
    public static void ProcessLearnQueue(World w);                                 // 큐 앞에서부터: 앎→건너뜀, 빈 칸→배움, 가득→대기(멈춤)
    public static RejectReason ValidateLearnChoice(World w, int memberId, int slotOrSkip);   // InvalidChoice
    public static void ResolveLearnChoice(World w, int memberId, int slotOrSkip);
    public static void SetLevel(World w, Creature c, int level, bool keepHpRatio);  // 레벨 직접 설정 보조(이벤트 없음, 경험치·기술 그대로). keepHpRatio: HP = max(1, floor(새 최대 × hp% / 100)),
    //   hp% = floor(HP × 100 / 지금 최대) — 아니면 HP += 최대 HP 변화(1..최대). 레벨 1..maxLevel 밖 → ArgumentOutOfRangeException.
    //   **영입은 쓰지 않는다**(AD-46 ⑤ — R-015 3단계 hp%는 SetSide 전 야생 보정 값이라 RecruitRules가 직접 계산). 지금 운영 호출자 없음(깨달음 이슬 P09가 쓸 수 있음).
    //   hp%와 새 HP는 long으로 계산하고 결과는 1..새 최대 HP(041 — 편집된 HP가 World.HpLimit까지여도 넘치지 않음, 합법 HP에서는 int 식과 같은 값)
}
// **HP 포화(SPIRITDEPTHS-041, AD-66)**: 레벨업·진화는 최대 HP 증가분을 현재 HP에 더하되 World.HpLimit(2^30)에서 멈추고(private GainHp = SaturatingAdd),
//   HpChanged(LevelUp/Evolve)의 Delta는 **실제로 늘어난 양**(합법 HP에서는 = 최대 HP 증가분). LeveledUp의 최대 HP 증가 값은 그대로.
public sealed class GrowthSlot : IGrowthRules                   // RuleSet.Growth 구현(AD-31). GrowthRules.GiveExp·ProcessLearnQueue에 위임만. GrowthInstall이 넣음
{ }
```

### IC-10e 영입 (`SpiritDepths.Core.Rules.Recruit`, P08)

```csharp
public static class RecruitRules                                // 이름이 Recruit가 아닌 이유: 네임스페이스 Rules.Recruit (AD-20)
{
    public static int Chance(World w, Creature wild);            // R-015 확률 (정보 보기도 같은 값, F-020 AC-03)
    public static bool IsRecruitable(Creature wild);             // 보스·소환물·Recruitable=false → false
    public static RejectReason Validate(World w, TargetRef target);   // NoTarget / NotRecruitable / PartyFull
    public static void Attempt(World w, Creature wild);          // d100 → 성공 처리 1~5 / 실패(꾸벅잠 제거·쫓음)
    public static void Release(World w, Creature ally);          // 매듭 → 가방(가득이면 주인공 칸). 동료가 아님 → ArgumentException
}
```

- **hp% 계산(SPIRITDEPTHS-041, 리뷰 041 W-5)**: `Chance`의 hp%(R-015 1단계)와 성공 3단계의 hp%는 long으로 계산하고(편집된 HP가 `World.HpLimit`까지여도 넘치지 않음 — 합법 값에서는 int 식과 같은 결과), 영입 뒤 HP = max(1, min(`World.HpLimit`, floor(새 최대 × hp% / 100))). 확률의 범위 자르기는 `Math.Max(recruitMin, Math.Min(recruitMax, raw))`라 recruitMin > recruitMax인 잘못된 콘텐츠에서 예외 대신 recruitMin을 준다(리뷰 041 W-7 — `ContentValidator`의 recruitMin ≤ recruitMax 검사는 047).
- 의존(AD-46): `RecruitRules`는 실패 경로에서 `Ai.Perception.BecomeHunting`을, 상태 확인·제거에 `Rules.Status.StatusIds`·`w.Rules.Status`를 쓴다.
- `Validate` 순서(R-029): 주인공과 거리 1인 야생이 아님(`TargetRef` 칸이면 그 칸의 생물) → `NoTarget` → 보스·소환물·`Recruitable == false` → `NotRecruitable` → 동료 2 → `PartyFull`. 보내기 검사(internal `ValidateRelease`): 층에 있는 동료가 아니면 `NoTarget`.
- **이벤트 순서(리뷰 010 승인)** — 리본 사용이면 앞에 `ItemUsed`(IC-10f):
  - 성공: 새 Lv = min(대상 Lv, 주인공 Lv) → `World.SetSide(c, Ally)`(영입 순 끝, 지금 파티 모드) → Lv·경험치 0·야생 AI 필드 초기화 → `RecruitAttempted(성공, 새 Lv)` → HP = max(1, floor(새 최대 × hp% / 100))(hp%는 영입 **전** 야생 보정 값) → `HpChanged(Recruit)` → 모든 상태 제거(`StatusRemoved(Recruit)` 적용 순, 멍함이면 R-009 면역 시작) → 기억 갱신 → `VisionChanged`. 기술·재사용 대기·다음 행동 시각은 그대로. 그 생물에 걸린 집중은 AI 집중 단계가 뒤에 `FocusChanged(null)`로 푼다(이제 야생이 아님).
  - 실패: `RecruitAttempted(실패, 그 레벨)` → (꾸벅잠이면) `StatusRemoved(Recruit)` → `Perception.BecomeHunting`(바뀌었으면 `AiStateChanged`). 다른 상태는 그대로.
  - 보내기(시각 0): `AllyReleased` → `CreatureRemoved(Released)` → `VisionChanged` → 매듭이 가방에 안 들어가면 주인공 칸에 놓고 `ItemPlaced(BagOverflow)`(들어가면 이벤트 없음).
- **야생 AI 필드 초기화(`ResetWildAi`, BUG-SPIRITDEPTHS-010-1 수정 뒤)**: `WildBrain`이 쓰는 야생 전용 필드 6개 — `Ai` = Wandering, `AiGoal` = null, `LastSeen` = null, `InvestigateWaits` = 0, `FleeUntil` = null, `TraitFleeUsed` = false. 그래서 영입한 동료의 AI 필드는 처음부터 동료로 만든 생물과 같다(QA 010 `W5_…`·`R015_ARecruitHasTheWildAiFieldsOfAPutAlly`). 그대로 두는 것: `BossPhase`·`ForcedMoveId`(보스 전용, 영입 불가), `BrainId`(Side에서 계산), `Cooldowns`·`NextTime`(R-015 5단계·R-002), `DazeImmuneFrom`(상태 제거 경유 — R-015 5단계).

### IC-10f 가방 명령·식별 (`SpiritDepths.Core.Rules.Inventory`, P08)

```csharp
public static class Identification
{
    public static string DisplayName(World w, string itemId);    // "붉은 이슬" / "회복 이슬" (R-023). **보이는 이름의 단일 출처는 Session `Texts.ItemName`**(AD-46 ④) —
                                                                 // 이 메서드는 모든 아이템 Id에서 그것과 같은 값이어야 하고(QA 010 시험), 새 호출자는 Texts.ItemName을 쓴다.
                                                                 // 차이: null itemId → ArgumentNullException(Texts.ItemName은 Texts.Unknown), 모르는 Id → Id 그대로(같음)
    public static void Identify(World w, string itemId);         // ItemIdentified(false) + 같은 계열 마지막 하나 자동 식별(ItemIdentified(true), ByElimination). 미확인 종류가 아니거나 이미 식별 → 아무것도 안 함
}
public static class InventoryRules
{
    public static RejectReason ValidatePickUp(World w);          // NothingHere / BagFull
    public static void PickUp(World w);                          // 맨 위 더미, 일부 넣기 (R-022)
    public static void Drop(World w, int bagSlot);
    public static RejectReason ValidateUse(World w, int bagSlot, TargetRef target);   // 공통 + IItemEffect.ValidateTarget
    public static void Use(World w, int bagSlot, TargetRef target);                   // 1개 소비 → 식별(이슬·부적) → Apply → 시각 1.0
    public static void ResolveItemChoice(World w, ChoiceRef choice);                  // 대기 해소(시각 0)
}
```

- **가방 칸 공통 규칙(AD-46 ②, DECISIONS 2026-12-06, 리뷰 010 W-3)**: `bagSlot`이 0..15 밖이거나 빈 칸이면 `UseItem`·`Drop`·(P09) `Throw`·`Equip` 모두 `InvalidItemTarget`(R-029에 전용 코드가 없음. `Bag` 인덱서는 범위 밖에서 예외이므로 검사가 먼저). 주인공이 없을 때도 같은 코드다: `ValidateUse`는 `w.Hero == null`만 보고(층은 보지 않음 — 주인공이 있고 층이 없으면 아래 순서대로 효과의 `ValidateTarget`까지 간다), `Drop`(internal `ValidateDrop`)은 층이나 주인공 어느 하나라도 없으면 `InvalidItemTarget`(리뷰 032 M-1).
- `ValidateUse` 순서: 위 가방 칸 규칙 → 매듭·되살림 등잔(쓸 수 없는 분류) `InvalidItemTarget` → 효과 미등록 `NotSupported` → `IItemEffect.ValidateTarget`(리본은 IC-10e 코드). `ValidatePickUp`: 더미 없음 `NothingHere` → 맨 위 더미가 한 개도 안 들어감 `BagFull`. `ChooseItemTarget`(internal `ValidateItemChoice`): 대기 없음 `NoChoicePending` → 후보 아님 `InvalidItemTarget`(대기 유지) → 효과 미등록 `NotSupported`.
- 비용(AD-46 ① — Rules/Movement 의존): `PickUp`·`Drop`·`UseItem`은 효과 처리 **뒤** `ActionClock.Spend(w, hero, RuleCosts.X, ActionKind.Item)`(design 029 R-002 "배율을 정하는 때"). `UseItem` 순서: 1개 소비 → `ItemUsed(주인공, 아이템, 대상 생물 Id 또는 null)` → 이슬·부적이면 식별 → `Apply`(대기를 만들 수 있음) → 시각.

### IC-10g 아이템·생존·함정 (`Rules.Items`, `Rules.Survival`, `Rules.Traps`, P09)

**코드 대조(SPIRITDEPTHS-036, 병합된 P09 = SPIRITDEPTHS-011)**: 아래 공개 표면은 코드와 같다(리뷰 011 "계약 준수" — 계약 밖 공개 추가 없음). 그 밖은 모두 internal이다:
`ItemRules.ValidateUnequip`·`PartyMember`·`Drinker`·`CategoryOf`, `TrapRules.ValidateSearch`·`HasHidden`, 효과 클래스(이슬 `DewEffect` 계열·부적 `CharmEffect` 계열·`FruitEffect`·함정 `ITrapEffect`/`TrapEffectCatalog`),
리스너·시각 단계(`RegenPhase`·`LightPhase`·`ShrineListener`·`TrapTriggerListener`·`ManualDiscoveryListener`), 처리기(`ThrowHandler`·`EquipHandler`·`UnequipHandler`·`SearchHandler`), `DropReward`.
설치(`*Install.cs`): **items** = `KnotStatSource`·`Reviver = LampReviver`·`KillRewards` `DropReward`(200)·처리기 Throw/Equip/Unequip·이슬 7·부적 6; **survival** = `RegenPhase`(200)·`LightPhase`(300)·`ShrineListener`(200)·**빛열매 효과 `glow_fruit`·`small_glow_fruit`(`FruitEffect`, Survival 소유 — AD-48)**; **traps** = `TrapEffectCatalog`(SubCatalog)·`TrapTriggerListener`(100)·`ManualDiscoveryListener`(300)·처리기 Search. 리본은 Inventory(IC-10f).

```csharp
public static class ItemRules        // Rules.Items
{
    public static RejectReason ValidateThrow(World w, int bagSlot, Pos cell);   // 시야·거리 1~5 (InvalidItemTarget). 빈·범위 밖 가방 칸 → InvalidItemTarget(IC-10f 공통 규칙)
    public static void Throw(World w, int bagSlot, Pos cell);
    public static RejectReason ValidateEquip(World w, int bagSlot, int memberId);   // 검사 순서(R-022, 037): ① 가방 칸 — 빈·범위 밖·매듭이 아님 → InvalidItemTarget(IC-10f 공통 규칙)
                                                                 // ② 대상 — 파티원이 아님 → InvalidItemTarget ③ 같은 종류 — 이미 그 매듭을 맴(ItemId 같음, Ordinal) → InvalidItemTarget
                                                                 // ④ 가방 가득 — 다른 매듭을 매고 있고 칸의 수가 2 이상이며 옛 매듭이 들어갈 자리 없음 → BagFull. 그 밖 None
                                                                 // (③이 ④보다 먼저: 가득 찬 가방에서 같은 종류도 InvalidItemTarget — KnotTests.F013_AC29_SameKindIsCheckedBeforeBagFull)
    public static void Equip(World w, int bagSlot, int memberId);
    public static void Unequip(World w, int memberId);
    public static void RollDrop(World w, Creature wild);         // IKillReward Order 200: d100 ≤ 10 → 드롭 덱
    public static Pos BlinkDestination(World w);                 // 순간이동 부적 칸(대체 규칙 포함, F-013 AC-24)
}
public sealed class KnotStatSource : IStatModifierSource { }    // Order 400
public sealed class LampReviver : IReviver { }                  // HP = max(1, 최대 HP × items.json revival_lamp.params.hpPct / 100) (AD-29)

public static class SurvivalRules    // Rules.Survival
{
    public static void AddLight(World w, int amount);            // light += amount를 0..balance.lightMax(500)로 자름 → LightChanged를 **언제나**(값이 같아도) 냄(AD-47). w null → ArgumentNullException
}
// TimePhases: RegenPhase(200), LightPhase(300). MovementListener: ShrineListener(200).
//   LightPhase(정수 시각만, AD-42): 주인공이 없거나 HP 0 → 아무것도 안 함. 빛 > 0이면 −1 + LightChanged(빛 0에서는 사건 없음, AD-47). 그 뒤 빛이 0이고
//     시각이 balance.lightOutHpInterval(5)의 배수면 빛 꺼짐 피해 — 빛이 방금 0이 된 그 시각도 포함(R-011 "판정 시점", F-016 AC-12).
//   RegenPhase(정수 시각, regenInterval(10)의 배수만): 파티 순서로 살아 있고 최대 HP 미만인 파티원마다 max(1, floor(최대 × regenPct / 100)) 회복(HpCause.NaturalRegen).
//     빛 0이면 주인공만 건너뜀. 야생은 회복하지 않음. 같은 시각에 RegenPhase(200)가 LightPhase(300)보다 먼저(R-002 ① (b) → (c)).
//   ShrineListener: **주인공만**, Tile.Spring 칸에 들어서면 SetTile(SpringDry) → TileChanged(SpringDry) → 파티 순서로 파티원마다(어디 있든) 차례로 — 쓰러진 파티원(Hp ≤ 0)은 건너뜀 — 최대 HP까지 회복
//     (HpCause.Shrine, 이미 최대면 회복 사건 없음) → 그 파티원의 나쁜 상태 모두 해제(RemoveReason.Shrine), 그다음 파티원(전원 회복 뒤 전원 해제가 아님). 시각을 쓰지 않음(R-010 "샘터 빛샘", CONTENT §8).
//   FruitEffect(ItemEffects "glow_fruit"·"small_glow_fruit"): 대상 없음 또는 주인공(Id·칸)만, 그 밖 → InvalidItemTarget. Apply = AddLight(item.params.light).
// AD-35: 빛이 꺼진 피해 = w.Rules.Combat.ApplyDamage(w, hero, 1, HpCause.Light, null, null, false).
//        가시 함정 피해 = ApplyDamage(w, c, dmg, HpCause.Trap, null, trapId, false). 쓰러짐·패배·사인은 Combat과 Session이 한다 —
//        Survival·Traps는 EndInDefeat·RunEndedEvent·Run.Result를 직접 쓰지 않는다. 런이 끝나면(w.Run.Ended) LightPhase·리스너는 즉시 return.

public static class TrapRules        // Rules.Traps
{
    public static void Search(World w);                          // 거리 ≤ balance.searchRadius(3)의 숨은 함정·비밀 문을 (y, x) 순으로 Reveal(Search), 굴림 없음, 그 뒤 시각 2.0(RuleCosts.Search).
                                                                 // 주인공·층 없음 → InvalidOperationException (명령 거부는 SearchHandler의 ValidateSearch → NotSupported)
    public static void Reveal(World w, Pos cell, RevealReason r); // 그 칸의 숨은 함정 → 보이게 + TrapRevealed(r); 그 칸이 비밀 문 → **비밀 문 드러냄 순서**(아래). 숨긴 것 없음·격자 밖·층 없음 → 아무것도 안 함
}
// **비밀 문 드러냄 순서(AD-49)** — 비밀 문을 여는 모든 곳이 따른다(지금 TrapRules.Reveal과 지도 부적 둘):
//   grid.SetTile(cell, Tile.Door) → TileChangedEvent(cell, Door) → SecretDoorRevealedEvent(cell). 지도 부적은 층의 모든 비밀 문을 (y, x) 순으로 이렇게 열고
//   숨은 함정은 드러내지 않는다(동작 설명). Reveal을 부르지 않는 이유: Items는 Rules/Traps(P09)를 참조할 수 없고(ARCHITECTURE §2.1), 맞는 RevealReason이 없다. 세 번째 사용처가 생기면 Rules/Movement의 internal 도우미로 합친다(AD-49).
// MovementListeners: TrapTriggerListener(100, 파티원만), ManualDiscoveryListener(300, 주인공만, c.Pos 기준 (y,x) 순 d100 ≤ 25)
// 순간이동 함정: TrapTriggerListener가 MovementRules.Teleport를 부른다 → 도착 칸에서 리스너 전체가 중첩으로 돌고 바깥 루프는 멈춘다(IC-09b 중단 규칙, AD-26)
// **영구 강화 포화(SPIRITDEPTHS-041, AD-66 — 편집된 저장 전용)**: "dew_sturdy"(SturdyDewEffect)는 PermHp를 World.MaxStatBoost(2^20)에서, 현재 HP를 World.HpLimit(2^30)에서 멈추고
//   (최대 HP가 실제로 늘지 않았으면 이벤트 없음), HpChanged(Dew)의 Delta = 실제로 늘어난 HP. "charm_temper"(TemperCharmEffect)는 PermAtk·PermDef를 MaxStatBoost에서 멈춘다.
//   합법 플레이의 perm은 한 런에 HP 30·ATK 6·DEF 6 이하(DS-20)라 결과가 바뀌지 않는다.
```

### IC-10h 보스 (`SpiritDepths.Core.Rules.Boss`, P10)

**코드 대조(SPIRITDEPTHS-039)**: 아래는 승인된 P10 구현(SPIRITDEPTHS-012, 리뷰 012 3회차 APPROVED_WITH_WARNINGS, "계약 갱신 필요" 1~3)에서 옮겼다. 공개 클래스 셋(`BossPhaseListener`·`BossPhaseStatSource`·`SummonMoveEffect`)은 P09 `KnotStatSource` 선례를 따른 공개 표면이다(AD-53). 그 밖은 internal이다: 스크립트 `MoundmotherScript`·`BellcrabScript`, 공용 단계 `BossSteps`(`DefOf`·`AliveSummons`·`FreeNeighbours`·`CanUse`·`Knows`·`ApplyPhase2Data`·`Defeat`), `BossRules.Find`·`ScriptOf`.
설치(`Rules/Boss/BossInstall.cs`, `RuleSetFactory.InstallBoss`): `MarkInstalled("boss")` → `r.Boss = bosses` → `r.SubCatalogs.Add(bosses)`(검증기가 `boss.script` Id 등록을 확인) → `r.DamageListeners.Add(new BossPhaseListener(bosses))` → `r.StatSources.Add(new BossPhaseStatSource())` → `r.MoveEffects["summon"] = new SummonMoveEffect()`.

```csharp
public interface IBossScript                                     // 보스 하나의 스크립트(R-026). 상태 없음 — 상태는 모두 World에
{
    string SpeciesId { get; }                                    // 등록 Id = species.json boss.script (콘텐츠에서는 종 Id와 같음)
    void OnPhase2(World w, Creature boss);                       // BossPhaseListener가 공통 페이즈 전환 직후 부름: 보스별 부분(상태·강제 기술·재사용 대기)
    bool TryAction(World w, Creature boss);                      // R-018 전 보스 차례(강제·우선 기술). true = 행동함(시각 씀)
    void OnDefeated(World w, Creature boss);                     // 보스가 쓰러져 제거된 뒤(boss.Pos = 쓰러진 칸): 보상·계단·경험치·승리. 런이 끝나지 않았을 때만 불림
}

public sealed class BossRules : IBossRules, IBehaviourCatalog    // RuleSet.Boss 슬롯 + BehaviourKind.BossScript 등록표. 상태 없음(생성 때 고정)
{
    public BossRules();                                          // "moundmother"·"bellcrab" 등록
    public bool Has(BehaviourKind kind, string id);              // kind == BossScript이고 등록된 Id만 true (id null → false)
    public bool TryScriptedAction(World w, Creature boss);       // 그 보스 스크립트의 TryAction, 스크립트 없음 → false. w·boss null → ArgumentNullException
    public void OnDefeated(World w, Creature boss, Creature killer);   // BossDefeated(boss.Id, boss.SpeciesId) → 스크립트의 OnDefeated(없으면 그것뿐). killer는 쓰지 않음.
                                                                 // w·boss null → ArgumentNullException
    internal IBossScript Find(string scriptId);                  // 없음·null → null
    internal IBossScript ScriptOf(Creature boss);                // Find(boss.Species.BossScriptId ?? boss.SpeciesId). null·보스 아님 → null
}

public sealed class BossPhaseListener : IDamageListener          // Order RuleOrder.BossPhase(300). 상태 없음
{
    public BossPhaseListener(BossRules bosses);                  // null → ArgumentNullException
    public int Order { get; }
    public void OnDamaged(World w, Creature target, int amount, Creature source, HpCause cause);   // 아래 "페이즈 전환". w null → ArgumentNullException
}

public sealed class BossPhaseStatSource : IStatModifierSource    // Order RuleOrder.BossPhaseMul(710), Stage StatStage.StatusMul (R-005 7단계). 상태 없음
{
    public int Order { get; }
    public StatStage Stage { get; }
    public int AddFor(World w, Creature c, StatKind stat);       // 언제나 0
    public int PercentFor(World w, Creature c, StatKind stat);   // 보스의 ATK만 species.json boss.phases[BossPhase − 1].atkPct(벼락종게 2페이즈 120).
                                                                 // 다른 능력치·보스 아님·BossPhase < 1·목록 밖 페이즈 → 100
}

public sealed class SummonMoveEffect : IMoveEffect               // MoveEffects["summon"] (moves.json effect {species, level, max, cap}, R-026 burrow_call). 상태 없음
{
    public bool CanUse(World w, Creature user, MoveDef move, MoveEffectDef effect);   // 살아 있는 소환물 < effect.Cap이고 빈 이웃 칸이 하나 이상. false면 기술을 못 씀(재사용 대기 시작 안 함)
    public void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess);
                                                                 // min(effect.Max, effect.Cap − 살아 있는 소환물)마리를 빈 이웃 칸에 고정 방향 순서로(아래)
    // w·user·effect null → ArgumentNullException (둘 다)
}
```

- **페이즈 전환(R-026, `BossPhaseListener.OnDamaged`)**: 대상이 보스이고, HP > 0이고, `BossPhase == 1`이고, `HP × 100 ≤ 최대 HP × bosses.json phase2HpPct`일 때 **한 번만**: `BossPhase = 2` → 원소 = species.json 2페이즈 `ElementId`(null이면 종 원소) → `SetMoveSlots`(2페이즈 기술) → `BossPhaseChanged(boss, 2, 원소)` → 스크립트의 `OnPhase2`. HP를 0으로 만든 피해는 아무것도 바꾸지 않는다(1페이즈로 쓰러짐). bosses.json 항목이 없거나 페이즈가 둘 미만이면 아무것도 안 함.
  - `OnPhase2`의 공통 부분(internal `BossSteps.ApplyPhase2Data`, bosses.json `phase2` DS-12): `clearStatuses` → `w.Rules.Status.RemoveAll(w, boss, RemoveReason.Phase)` → `selfStatus`가 있고 `selfStatusTurns > 0`이면 `w.Rules.Status.Apply(w, boss, selfStatus, turns, boss)` → `forcedMove`가 있으면 `boss.ForcedMoveId = forcedMove`.
  - **"moundmother"**(흙더미어미, CONTENT §10.1): 공통 부분만(단단함 10 + 강제 `burrow_call`). `TryAction`: ① 강제 기술이 있으면 **먼저 지운다**(쓰든 못 쓰든 소비) — `MoveUse.ValidateMove(w, boss, id, null) == None`이면 `MoveUse.Execute(w, boss, id, null)` → true, 아니면 취소(재사용 대기 없음, false → R-018, F-018 AC-10). ② 강제 기술이 없고 2페이즈이면 `phase2.forcedMove`(소환)를 **알고 쓸 수 있을 때마다** 우선 사용 → true. 그 밖 false.
  - **"bellcrab"**(벼락종게, CONTENT §10.2): 공통 부분(상태 모두 해제) 뒤 `boss.ClearCooldowns()`("재사용 대기 없이 시작"). ATK ×1.2는 `BossPhaseStatSource`. `TryAction`은 언제나 false(R-018만).
- **소환(`SummonMoveEffect.Apply`)**: 칸 = 사용자의 8이웃을 **고정 방향 순서 `Dirs.All`(N → NE → … → NW)**로 보아 격자 안·지나갈 수 있는 지형·생물 없음인 칸. 마리마다 `SpawnRules.CreateWild(w, effect.SpeciesId, effect.Level, 칸, WildAiState.Hunting, w.Now, summon: true)`(다음 행동 = 지금 + 1.0) → `Perception.BecomeHunting(w, c, null)`(이미 쫓음이므로 마지막 본 칸만 — R-017 ①/③, 사건 없음) → `CreatureSpawned(c, Summon)`. "살아 있는 소환물" = World의 `IsSummon` 생물 수(층 전체). 의존: Boss → Gen(`SpawnRules`)·Ai(`Perception`) — ARCHITECTURE §2.1 Boss 행.
- **처치 순서(R-026, 리뷰 012 R-4가 시험으로 고정)** — 보스가 쓰러지는 단계에서 일어나는 사건 순서 전체:
  1. Combat 쓰러짐 처리(IC-10a): `CreatureFainted(boss)` → `CreatureRemoved(Fainted)` → (보스가 집중 대상이었으면) `FocusChanged(null)` → `IBossRules.OnDefeated(w, boss, killer)`. 런이 이미 끝났으면 부르지 않는다.
  2. `BossRules.OnDefeated`: `BossDefeated(boss.Id, boss.SpeciesId)` → 스크립트 `OnDefeated` = internal `BossSteps.Defeat`(bosses.json 항목 없음 → 아무것도 안 함):
  3. **남은 소환물 제거** — World 순서로 소환물마다 `RemoveCreature(SummonDispelled)` → `CreatureRemoved(SummonDispelled)`(경험치·드롭 없음) → 그 소환물이 집중 대상이었으면 `Party.FocusId = null`·`FocusUnseenTurns = 0`·`FocusChanged(null)`(R-016 — 층을 떠난 집중 대상 해제).
  4. **보상** — bosses.json `reward` 목록 순으로 쓰러진 칸에 `FloorState.PutItem` → `ItemPlaced(Reward)`(마지막 것이 맨 위). 층 없음·칸이 격자 밖 → 건너뜀.
  5. **계단** — `FloorState.BossStairsCell`이 있으면 `SetTile(StairsDown)`·`StairsDown = 그 칸` → `TileChanged(StairsDown)`.
  6. **경험치** — bosses.json `killExp`(> 0)를 파티 순서로 살아 있는(HP > 0, World에 있는) 파티원마다 `w.Rules.Growth.GiveExp`(R-012). 런이 끝나면 그 자리에서 멈춘다.
  7. **승리** — bosses.json `victory`가 true이고 런이 끝나지 않았으면 `w.EndInVictory()`만 부른다(AD-35). `RunEndedEvent(Victory)`는 **Session이 그 단계 끝에** 낸다(IC-09c "런 종료 알림") — 10층(벼락종게)의 마지막 사건.

## IC-11 AI (`SpiritDepths.Core.Ai`, P06)

```csharp
public sealed class WildBrain : IAiBrain { }      // "wild": R-017 표 + AD-08 + 특성 도망·겁먹음
public sealed class AllyBrain : IAiBrain { }      // "ally": R-016 1~5단계
public sealed class BossBrain : IAiBrain { }      // "boss": 자는 중/쫓음만, w.Rules.Boss.TryScriptedAction 먼저

public static class ActionScoring                // R-018
{
    public static int ScoreX100(World w, Creature user, MoveDef move, Creature target);   // 점수 × 100 정수 (P×E×S/10000 ×100, 상태 800, 흡수 ×1.2, 퍼짐·줄기 × 맞는 수)
    public static ActionChoice Choose(World w, Creature user, Creature target);           // 점수 0 제외, 동점 = 슬롯 작은 것 → 기본 공격
}
public readonly struct ActionChoice { public bool HasAction { get; } public string MoveId { get; } public Pos? TargetCell { get; } }

public static class Perception
{
    public static IReadOnlyList<Creature> VisiblePartyMembers(World w, Creature wild);     // AD-14
    public static Creature ChaseTarget(World w, Creature wild);                             // 거리 최소 → 파티 순서
    public static void BecomeHunting(World w, Creature wild, Creature damageSource);       // 마지막 본 칸 ①②③ (R-017)
}

public static class PartyCommands
{
    public static void SetMode(World w, PartyMode mode);         // 시각 0
    public static RejectReason ValidateFocus(World w, int wildId);   // 보이는 야생이 아니면 NoTarget
    public static void SetFocus(World w, int wildId);
}

public static class AlarmRules
{
    public static void Raise(World w, Pos cell, Pos goal);       // 보스 아닌 자는 중·돌아다님·살핌 → 살핌(목표 goal, 센 수 0). 경보 함정·부름 부적이 부름
    public static void Scare(World w, Creature wild, int turns); // 위협 부적 (보스 면역 → StatusResisted)
}
```

- `AiOnDamageListener`(Order 200): 자는 중·돌아다님·살핌 야생이 피해 → 즉시 쫓음(`BecomeHunting`, 다음 행동 시각 불변). 특성 도망 임계 첫 도달 → 도망 8턴.
- 집중 해제 카운트(정수 시각 5번 연속 파티 시야 밖)는 동료 차례가 아니라 **정수 시각**마다 세야 하므로 `FocusPhase : ITimePhase`(Order 450 `FocusCount`, P06)로 등록한다.
- **야생 걸음·돌아다님 목표의 성능 길(SPIRITDEPTHS-033, AD-44 ①②, internal — 구현 재량이지만 동작 동일이 계약)**: `AiActions.StepToward`는 야생이면 `AiActions.ApproachWild(w, c, goal)`을 쓴다 = `MovementRules.Approach(w, c, goal, MovePolicy.ForWild(w, c))`와 **같은 `StepDecision`**(층 없음 → 같은 `InvalidOperationException`). 막힌 칸 = `PathBuffer.BeginBlockedSnapshot` + 이동자 아닌 `w.Creatures` 모두의 칸 `MarkBlocked`(IC-06, AD-50). 얼음(icebound) 야생의 도착 확인은 그대로 `MovePolicy.ForWild`. `WildBrain.PickWanderGoal`(R-017 돌아다님 목표)은 `PathBuffer.WalkCandidateCount`/`WalkCandidateAt`으로 후보 수·k번째를 얻고(진행 흐름 `Below(count)` 한 번, 후보 0 → null·굴림 없음), −1(지나갈 수 없는 칸에 선 야생)이면 옛 BFS + 훑기(`PickWanderGoalByScan`). 행동 동일 시험: `AiStepEquivalenceTests`·`ApproachWildEquivalenceTests`.

## IC-12 생성 (`SpiritDepths.Core.Gen`, P07)

시그니처·동작은 승인된 P07 구현(SPIRITDEPTHS-009, 리뷰 009 "계약 갱신 필요" 1~6)에서 옮겼다(SPIRITDEPTHS-026, AD-39·AD-40).

```csharp
public interface IFloorBuilder                                  // State/RuleSet 옆에 정의 (P03)
{
    void SetupRun(World w);                                      // 런 준비: GenState 덱·보장 남은 수·등잔 층·드롭 덱·미확인 배정(Setup 흐름). 시작 가방·빛은 NewRun(P04)이 콘텐츠에서 넣음
    FloorState Build(World w, int floor);                        // 층 생성 흐름 (시도 반복 포함). 생성 야생은 World에 추가, NextTime = 도착 시각 + 1
}

public sealed class DungeonGenerator : IFloorBuilder            // GenInstall: r.Floors = generator, r.SubCatalogs.Add(generator.Painters), r.TimePhases.Add(new RespawnPhase())
{
    public DungeonGenerator();                                   // 방 페인터 9종 등록표(internal RoomPainterCatalog — IBehaviourCatalog, BehaviourKind.RoomPainter)를 만든다
    public void SetupRun(World w);                               // w null → ArgumentNullException
    public FloorState Build(World w, int floor);                 // floors.json에 없는 층 → ArgumentOutOfRangeException, SetupRun 전의 일반 층 → InvalidOperationException.
                                                                 // 보스 층 = bosses.json 그대로(굴림 없음, Diagnostics.Attempts = 1). 일반 층 N = 시도 k = 0, 1, …마다
                                                                 // 새 Gen 흐름 Seeds.Create(runSeed, Gen, N, k) + 런 생성 상태 복제 + 새 출현 덱(AD-03). R-020 위반 없는 첫 시도를 채택:
                                                                 // 그 복제가 World.Gen, 야생을 World에 추가, Diagnostics.Attempts = k + 1. 실패한 시도는 아무것도 남기지 않는다.
                                                                 // rooms.json layout.maxAttempts번 실패 → GenerationFailedException
}

/// R-020 제약을 시도 상한 안에 통과하지 못함(AD-03). 버그 신호 — Sim 시험이 실제 콘텐츠에서 일어나지 않음을 확인한다.
public sealed class GenerationFailedException : InvalidOperationException
{
    public GenerationFailedException(int floor, int attempts, string lastViolation);   // 메시지 "floor <N> failed the generation constraints <k> times; last: <위반 또는 (none)>"
    public int Floor { get; }
    public int Attempts { get; }
}

/// 방 페인터(R-020 ③). rooms.json 방 종류 Id(= 행동 Id, DS-10)로 등록. 상태 없음, 굴림은 ctx.Rng(Gen 흐름)에서만.
/// 방 내부의 Floor 칸만 바꾼다(계단·문은 그대로). 등록 9종(internal): room_empty·room_nest·room_vault·room_secret(PlainRoomPainter),
/// room_pillars, room_grass, room_pond, room_shrine, room_ash
public interface IRoomPainter
{
    string RoomTypeId { get; }
    void Paint(PaintContext ctx, RoomInfo room);
}

/// 페인터가 쓰는 것(한 시도마다 생성기가 만든다 — 페인터는 참조를 남기지 않는다)
public sealed class PaintContext
{
    internal PaintContext(TileGrid grid, RngStream rng, ContentDb content, FloorDef floor);   // null 인자 → ArgumentNullException
    public TileGrid Grid { get; }
    public RngStream Rng { get; }                                // 이 시도의 층 생성 흐름(R-001)
    public ContentDb Content { get; }
    public FloorDef Floor { get; }
    public int Param(string roomTypeId, string key);             // rooms.json 그 방 종류의 params 값(DS-10). 키 없음 → KeyNotFoundException
    public List<Pos> FloorCells(RoomInfo room);                  // 방 내부에서 타일이 Tile.Floor인 칸, (y, x) 순, 새 목록. room null → ArgumentNullException
    public bool IsNextToDoor(Pos p);                             // 8방향 이웃 중 문 또는 비밀 문이 있으면 true(격자 밖 이웃은 무시)
    public bool IsInteriorConnected(RoomInfo room);              // 방 내부의 지나갈 수 있는 칸이 8방향(R-003 대각)으로 한 덩어리(지나갈 칸 없음 → true). room null → ArgumentNullException
    // internal static TakeRandom(RngStream, List<Pos>) — Below 한 번으로 균등하게 꺼냄
}

public static class FloorConstraints
{
    public static IReadOnlyList<string> Check(World w, FloorState f);   // R-020 제약 위반 목록 (빈 목록 = 통과, 영어 진단 문장). Sim 시험도 이것을 씀.
                                                                 // 생성 직후의 층용. 생성 야생 = World의 소환물이 아닌 야생. 시험 방은 생성 층이 아님(위반 하나).
                                                                 // 보스 층 = bosses.json의 타일·도착·계단 칸과 같음. w·f null → ArgumentNullException
}

public static class SpawnRules                                  // 생성·재출현·(P10) 소환이 함께 쓴다 (R-021)
{
    public static string ResolveDeckId(World w, string deckId);  // "@unchosen1/2" → 고르지 않은 스타터(스타터 순서), 그 밖 Id는 그대로. null → ArgumentNullException
    public static int WildLevel(RngStream rng, FloorDef f, int bonus);   // [LevelMin, LevelMax] 균등(Below 한 번) + bonus. 둥지·보물방 야생은 굴리지 않음(LevelMax + levelBonus, CONTENT §8)
    public static Creature CreateWild(World w, string speciesId, int level, Pos cell, WildAiState ai, GameTime bornAt, bool summon);
                                                                 // 야생 추가(R-021): 1단계 종이 Lv ≥ progression.evolveLevel이면 진화형으로, 기술 = R-021 기본(계통 기술 중 Lv 이하 마지막 3개),
                                                                 // HP 가득, NextTime = bornAt + 1.0(R-002), Ai는 받은 대로(Hunting이면 LastSeen은 호출자가), 보스 종 → 보스(1페이즈).
                                                                 // 이벤트를 내지 않는다(호출자가 CreatureSpawned 등).
                                                                 // **null 가능(SPIRITDEPTHS-041)**: 생물 Id 계수기가 World.MaxNextCreatureId이면 아무것도 넣지 않고 null(IC-07 AddCreature) —
                                                                 // 호출자(RespawnPhase·SummonMoveEffect·생성기)는 null을 건너뛴다(편집된 저장만 닿음)
    // internal CreateSpawnDeck(World, FloorDef) — 층의 새 출현 덱(카드 = floors.json 순서, "@unchosen" 해석). 덱 없음(보스 층) → null
}

public sealed class RespawnPhase : ITimePhase                   // Order 400 (R-002 ① (d), R-021). 상태 없음
{
    public int Order { get; }                                    // RuleOrder.Respawn
    public GameTime? NextTime(World w, GameTime after);          // 언제나 null (재출현 확인은 정수 시각 — 턴 엔진이 어차피 방문)
    public void Run(World w, GameTime t);                        // a = 층 도착 시각 올림일 때 **정수** t = a + k·respawnInterval(k ≥ 1)에서만(소수 t는 무시 — IC-08 호출 규칙, AD-42).
                                                                 // 층 재출현 켜짐·살아 있는 야생(소환물 제외) < 층 초기 수일 때: 후보 = 생물·함정 없는 바닥류 칸, 파티 시야 밖,
                                                                 // 주인공에게서 걸음 거리 ≥ respawnMinWalk — **닿을 수 없는 칸(걸음 거리 ∞)도 후보**(R-021 문언대로, AD-40), (y, x) 순.
                                                                 // 후보 없음 → 아무 일도 없음(덱도 뽑지 않음). 있으면 진행 흐름에서 이 순서로: 종 = 층 출현 덱 뽑기, Lv = WildLevel, 칸 = 균등 선택.
                                                                 // "돌아다님", NextTime = t + 1.0, CreatureSpawned(Respawn), FloorState.RespawnsDone + 1. 런이 끝났거나 주인공 없음 → 아무것도 안 함
}

public static class GenPreview                                 // Sim·시험용: 플레이 없이 층 1..N 연속 생성
{
    public static IReadOnlyList<PreviewFloor> Generate(ContentDb db, RuleSet rules, uint seed, string starterId, int upToFloor);
                                                                 // 빈 월드 → rules.Floors.SetupRun → 층마다 이전 층 야생을 내보내고 Build. 같은 시드·스타터로 플레이한 런과 같은 층(R-001).
                                                                 // db·rules·starterId null → ArgumentNullException, upToFloor가 1..마지막 층 밖 → ArgumentOutOfRangeException
}
public sealed class PreviewFloor                               // 리뷰 002 W-01: 생성 야생도 함께 돌려준다
{
    public FloorState Floor { get; }
    public IReadOnlyList<Creature> Wilds { get; }              // 그 층 생성 직후의 야생, Id 순 = 초기 → 둥지 → 보물방 순
}
```

- **진단 기록(C-02, AD-39)**: 채택된 시도는 `FloorState.Diagnostics`에 방(`RoomInfo` — 입구·출구는 `room_empty`, 비밀 방은 `room_secret`, null 없음), 아이템 배치, 비밀 방 추가 매듭 수, `DeckDraws`(키는 IC-07 `FloorDiagnostics.DeckDraws` — internal `Core/Gen/DeckKeys`)를 쓴다.
- **문 배치(생성기의 선택, R-020 제약 아님 — 리뷰 009 item 6)**: 문(비밀 문 포함)은 다른 문과 8방향으로 닿지 않는다. 방 모서리에서 두 문이 대각으로 닿으면 R-003 대각 이동으로 방에 들어가지 않고 한 복도에서 다른 복도로 건너가 복도가 합쳐지기 때문이다(그러면 "특수 방은 입구 방과 복도 하나로 직접 연결되지 않는다" 판정이 어긋난다). 자리가 없으면 그 시도를 버린다. `FloorConstraints`의 연결 판정은 복도·문을 8방향으로 이어 이 경우를 잡는다.

## IC-13 시험 구성 API (`SpiritDepths.Core.Testing`, P04)

시그니처·동작은 승인된 P04 구현(SPIRITDEPTHS-006, 리뷰 006 "계약 갱신 필요" 1~7)에서 옮겼다(SPIRITDEPTHS-022).

FEATURE_SPECS "공통 표기"를 그대로 옮긴다. 시험은 `using SpiritDepths.Core.Testing;`.
`Session → Testing` 참조는 `GameSession.Testing` 속성의 반환 타입 `SessionTestHooks` **하나만** 허용된 예외다(CODING_CONVENTION §1.2, 리뷰 002 W2-01). 훅이 쓰는 자료는 Testing 밖에 있다 — 강제 굴림은 진행 흐름 `RngStream`(IC-01), `ApplyAt` 목록은 `GameSession`의 internal 필드(세이브·지문에 넣지 않음, DS-20 "저장하지 않는 것") — 그리고 `SessionTestHooks`는 그것을 채우는 얇은 창구다 — Session 코드는 그 밖의 `Testing` 타입·멤버를 쓰지 않는다.
`ScenarioBuilder`는 상태를 IC-07의 internal API로 만든다(같은 어셈블리). 메서드 `Bag(…)`이 클래스 안에서 상태 타입 `Bag`을 가리므로 `ScenarioBuilder.cs`는 `using BagState = SpiritDepths.Core.State.Bag;` 별칭으로 그 타입을 쓴다(AD-20, scratch 컴파일 확인).

```csharp
public sealed class ScenarioBuilder
{
    public ScenarioBuilder(ContentDb db, RuleSet rules = null);  // rules null → RuleSetFactory.CreateDefault()
    // Build는 먼저 rules.Floors.SetupRun(시드)을 거친다 → 미확인 배정·덱이 Seed(…)로 정해진다. 그 뒤 층을 Room으로 바꾼다.

    // ---- 지형 ----
    public ScenarioBuilder Room(int w, int h);                   // 내부 w×h 바닥 + 둘레 벽, 내부 (1,1)~(w,h). 함정·아이템 없음, 재출현 꺼짐, 기억 없음
    public ScenarioBuilder RoomKnown(int w, int h);              // Room*: 모든 칸 기억
    public ScenarioBuilder Wall(params (int x, int y)[] cells);
    public ScenarioBuilder Grass(params (int x, int y)[] cells); // 키 큰 풀
    public ScenarioBuilder Water(params (int x, int y)[] cells);
    public ScenarioBuilder Door(params (int x, int y)[] cells);   // 문(아무도 없으면 닫힘, R-003)
    public ScenarioBuilder SecretDoor(params (int x, int y)[] cells);   // 숨은 비밀 문
    public ScenarioBuilder Spring(params (int x, int y)[] cells); // 마르지 않은 빛샘(Tile.Spring, CONTENT §8, AD-52 — SPIRITDEPTHS-037이 추가). 다른 지형 표기와 같은 검증
                                                                 // (Build 때 격자 밖 → InvalidOperationException). 생물을 샘 칸에 놓는 것은 들어섬이 아니다(샘터가 발동하지 않음)
    public ScenarioBuilder Stairs(int x, int y);                 // 내려가는 계단
    public ScenarioBuilder Trap(string trapId, int x, int y, bool hidden);   // Trap(종류, (x,y), 숨김|드러남)
    public ScenarioBuilder Item(int x, int y, string itemId, int count = 1);  // 바닥 더미 맨 위에 쌓음

    // ---- 런 상태 ----
    public ScenarioBuilder Seed(uint seed);                      // 기본 1 (미확인 배정·진행 흐름 시드)
    public ScenarioBuilder Starter(string speciesId);            // 런의 스타터(출현 덱 @unchosen 해석). 기본 = 주인공 종이 스타터면 그 종, 아니면 sparknut
    public ScenarioBuilder Floor(int number);                    // 기본 1 (지역·다음 층 생성 번호). number < 1 또는 floors.json 최대 층 초과 → ArgumentOutOfRangeException
    public ScenarioBuilder Time(double t);                       // 시작 시각, 기본 0
    public ScenarioBuilder Light(int value);                     // 시작 빛. 기본 balance.lightStart(500). n < 0 → 즉시 ArgumentOutOfRangeException. FromNewRun 기반에도 쓸 수 있다
    public ScenarioBuilder Bag(string itemId, int count);        // 가방 칸 순서 = 호출 순서
    public ScenarioBuilder FillBag(string fillerItemId = "dew_heal"); // 남은 빈 칸마다 fillerItemId를 stackMax(20)개씩 채움 → 16칸 가득
    public ScenarioBuilder Identified(params string[] itemIds);
    public ScenarioBuilder Mode(PartyMode mode);
    public ScenarioBuilder Respawn(bool on);
    //   기본 꺼짐(Room). on이면 FloorState: RespawnEnabled = true, RespawnsDone = 0,
    //   SpawnDeck = Floor(n)의 floors.json spawnDeck으로 새로 만든 덱(Starter로 @unchosen 해석; 보스 층·덱 없음 → ArgumentException),
    //   InitialWildCount = Build 시점의 야생 Put 수(소환물 제외), ArrivalTime = 시작 시각 Time(t).
    public ScenarioBuilder Spawning(int initialWilds, double arrivalTime);
    //   리뷰 002 M-06: Respawn(true) + InitialWildCount·ArrivalTime을 직접 지정(살아 있는 야생 수는 Put으로 따로 정함).
    //   예 F-012 AC-04: .Spawning(4, 0) + 야생 Put 3 → 시각 60 출현. AC-05: .Spawning(n, 12.5) → 검사 시각 73, 133, …
    public ScenarioBuilder Roll(params int[] values);            // Roll(a, b, …): 진행 흐름 d100·V 강제 (AD-17)
    public ScenarioBuilder ApplyAt(double t, PutSpec who, string statusId, int amount);   // C-06: 시각 t의 ① 앞에 R-009 적용. t ≤ 시작 시각 → Start에서 적용

    // ---- 생물 ----
    public PutSpec Put(string speciesId, int level, Side side, int x, int y);   // Put(종, Lv, 편, (x,y)), Id = 호출 순서.
                                                                 // 기본: NextTime = 시작 시각 Time(t)(Next 미지정 시 — FEATURE_SPECS "따로 말하지 않으면 0"과는
                                                                 // Time 미지정일 때 같음), HP = 최대, R-021 기본 기술, AI 돌아다님
    public PutSpec Hero(string speciesId, int level, int x, int y);              // = Put(…, Side.Hero, …)

    // ---- 실제 런 기반 ----
    public static ScenarioBuilder FromNewRun(ContentDb db, uint seed, string starterId, int floor = 1, RuleSet rules = null);
    //   NewRun(seed, 스타터) 후 floor까지 rules.Floors.Build로 차례로 내려간 상태(플레이 없음, 도착 배치 R-019). 이후 Put·Modify·MoveHero 사용 가능.
    //   floor < 1 또는 floors.json 최대 층 초과 → ArgumentOutOfRangeException.
    //   이 기반에서 Room·RoomKnown·Seed·Starter·Floor·Time·Respawn·Spawning을 부르면 InvalidOperationException(런·층이 이미 정해져 있음)
    public PutSpec Modify(int creatureId);                       // 기존 생물 변경 (HP=, Phase 등)
    public PutSpec FindFirst(string speciesId);                  // 그 종의 첫 생물
    public ScenarioBuilder MoveHero(int x, int y);
    public ScenarioBuilder MoveCreature(int id, int x, int y);

    public GameSession Build();                                  // 구성 → 검증(아래) → Start(). 시작 이벤트는 session.LastResult
    public GameSession BuildWithoutStart();                      // Start 전 상태 (턴 엔진 시험용). 검증은 Build와 같다
}

public sealed class PutSpec
{
    public int Id { get; }                                       // 만들어질 생물 Id
    public PutSpec Hp(int hp);                                   // HP=n
    public PutSpec Moves(params string[] moveIds);               // Moves[...]: 빈 배열 = 기본 공격만. 지정 안 하면 R-021 기본 기술
    public PutSpec Ai(WildAiState state);                        // AI=상태. Hunting이면 마지막 본 칸 = 모든 Put 뒤 R-017 ①·③
    public PutSpec Hunting(int lastSeenX, int lastSeenY);        // AI=쫓음(마지막 본 칸 (x,y))
    public PutSpec Investigating(int goalX, int goalY);          // AI=살핌(목표 (x,y))
    public PutSpec Wandering(int goalX, int goalY);              // 목표 지정 돌아다님(선택)
    public PutSpec Stats(int? hp, int? atk, int? def, int? agi); // Stats(HP,ATK,DEF,AGI), "·" = null. 최종값(1~3단계 대신, AD-10 주석)
    public PutSpec Next(double t);                               // Next=t
    public PutSpec Exp(int exp);                                 // 시작 경험치 값 (Exp(파티원, n) 명령과 다름)
    public PutSpec Status(string statusId, int amount);          // C-06 시작 상태: t0 = 시작 시각, 행동 수 상태는 amount = 행동 수
    public PutSpec Knot(string itemId);
    public PutSpec Perm(int hp, int atk, int def);               // 영구 보너스
    public PutSpec Cooldown(string moveId, double readyAt);
    public PutSpec Phase(int phase);                             // 보스 페이즈로 시작: 그 페이즈의 속성·기술만 바꾼다. 전환 스크립트 효과(guarded,
                                                                 // 강제 burrow_call 등)는 넣지 않는다 — 시험에 필요하면 .Status(…)로 넣거나 P10 훅으로(리뷰 006 contract-05).
                                                                 // 보스가 아닌 생물 → InvalidOperationException, 페이즈 수 초과 → ArgumentOutOfRangeException (빌더의 Put·Modify: Build 시,
                                                                 // s.Testing.Spawn이 돌려준 PutSpec: 이 호출 시 — 아래 검증 규칙)
    public PutSpec Summon();                                     // 소환물 표시
    public PutSpec DazeImmuneFrom(double s);
}

public sealed class SessionTestHooks                             // session.Testing
{
    public StepResult GiveExp(int memberId, int amount);         // Exp(파티원, n): w.Rules.Growth.GiveExp(그 하나) → w.Rules.Growth.ProcessLearnQueue → LogWriter.
                                                                 // 결과 = 그 사이 이벤트(LeveledUp·Evolved·MoveLearned·LearnChoiceRequired…)와 상태(대기면 AwaitingLearnChoice). 시각은 흐르지 않음.
                                                                 // R-012 규칙(동료 상한 등)은 P08 GrowthSlot이 한다(AD-31). Growth 미설치 → InvalidOperationException.
                                                                 // P04는 가짜 IGrowthRules로 위임·호출 순서만 시험하고, R-012 결과 시험은 P08
    public void Roll(params int[] values);                       // 진행 중 추가 강제 굴림
    public void ApplyAt(double t, int creatureId, string statusId, int amount);   // 시각 t의 ① 앞에 R-009 적용. Start 뒤 t ≤ Now → 즉시 적용
                                                                 // (그 이벤트는 다음 단계 결과에 들어감). 세이브·지문에 넣지 않음
    public StepResult WaitUntil(double t);                       // 주인공 Wait 반복 (시각 ≥ t인 주인공 차례까지)
    public StepResult Repeat(Command c, int times);
    public PutSpec Spawn(string speciesId, int level, Side side, int x, int y);   // 진행 중 추가 (다음 Submit 전에 반영). 생물 Id 계수기가 한도(World.MaxNextCreatureId)면
                                                                                   //   InvalidOperationException("Spawn: creature Id limit reached …", SPIRITDEPTHS-041 리뷰 W-3)
    public void SetHp(int creatureId, int hp);                   // 1 ≤ hp ≤ MaxHp만(그 밖 → ArgumentOutOfRangeException). 이벤트·리스너·쓰러짐 없음
    public void Remove(int creatureId);                          // 생물을 조용히 없앰(이벤트·경험치·드롭·매듭 떨굼 없음, 주인공 → InvalidOperationException).
                                                                 // "살아 있는 야생 3" 같은 상태 구성용 (리뷰 002 M-06)
    public static StepResult StepOf(SessionState state, params GameEvent[] events);
                                                                 // **시험 전용**(076 — 리뷰 064 R2-W1, 계약 동기화 14): 세션 없이 만든 걸음 결과. Accepted = true, Reject = None,
                                                                 //   AutoStop = null, State = state, Events = events의 **사본**(준 순서 그대로 — 뒤에 배열을 바꿔도 결과는 그대로).
                                                                 //   규칙 검사 없음(시험이 필요한 사건을 그대로 넣음). 검사 차례(`SessionTestHooks.cs:36-41`): ① events null → ArgumentNullException
                                                                 //   ② 정의되지 않은 state → ArgumentOutOfRangeException ③ 첫 null 원소 → ArgumentException("event <i> is null").
                                                                 //   PlayMode 연출 시험이 internal `StepResult` 생성자를 리플렉션으로 부르지 않게 하는 길(AD-21) — 제품 코드는 부르지 않는다.
                                                                 //   거부·자동 멈춤 결과는 만들 수 없다(필요하면 계약 작업)
}
```

**`ScenarioBuilder` 검증 규칙** (리뷰 006 contract-10 — 구현 기준). 빌더는 한 번만 만든다(두 번째 Build → `InvalidOperationException`).
- Build/BuildWithoutStart에서 `InvalidOperationException`: Room·RoomKnown·FromNewRun 어느 기반도 없음; 지형·함정·아이템·Put·MoveHero/MoveCreature 칸이 격자 밖; **함정이 바닥류 칸(`Tiles.IsFloorLike`)이 아님**(벽·문·계단·비밀 문 위 금지, R-020); **아이템이 지나갈 수 없는 칸(`!Tiles.Passable`)**; Put이 지나갈 수 없는 칸이거나 다른 생물과 겹침; MoveHero/MoveCreature가 다른 생물 칸으로 감; 모든 단계(기반·이동·지형·Put·Modify) 뒤 생물마다 격자 안·지나갈 수 있는 칸·혼자인지 다시 검사; 주인공이 정확히 1이 아님; `Hp`/`Stats` 뒤 HP가 1..최대 HP 밖; `Phase`를 보스가 아닌 생물에; `Next`가 시작 시각보다 앞; `Bag`이 가방에 다 들어가지 않음.
- Build/BuildWithoutStart에서 `ArgumentOutOfRangeException`: `Phase(n)`의 n이 그 보스의 페이즈 수(`Species.BossPhases.Count`)보다 큼 (리뷰 022 W1).
- Build/BuildWithoutStart에서 `ArgumentException`: `Respawn(true)`/`Spawning`인데 그 층에 출현 덱이 없음(보스 층).
- 즉시 예외(그 메서드를 부를 때 — `Assert.Throws`는 Build가 아니라 그 호출을 감싼다, 리뷰 022 W1): `Modify(id)`·`MoveCreature(id, …)`의 대상 없음(이 빌더의 Put도, FromNewRun 기반의 생물도 아님) → `InvalidOperationException`; `FindFirst(종)`에 그 종이 없음 → `InvalidOperationException`; `MoveHero`인데 주인공 Put도 기반 주인공도 없음 → `InvalidOperationException`; `Floor(n)`·`FromNewRun(floor)`이 floors.json 최대 층을 넘거나 1보다 작음 → `ArgumentOutOfRangeException`; `Room`/`RoomKnown`의 w·h < 1, `Time(t)`의 t < 0, `Light(n)`의 n < 0, `Item`/`Bag`의 count < 1, `Phase(n)`의 n < 1 → `ArgumentOutOfRangeException`; `Starter`가 스타터 종이 아님 → `ArgumentException`.
- **진행 중 `PutSpec`**(`s.Testing.Spawn`이 돌려준 것, 리뷰 023 W3): 생물이 이미 World에 있으므로 각 메서드가 **그 호출 시** 바로 적용·검사한다(같은 예외 종류) — `Hp`/`Stats` 뒤 HP가 1..최대 HP 밖 → `InvalidOperationException`, `Next(t)`가 지금 시각보다 앞 → `InvalidOperationException`, `Phase`를 보스가 아닌 생물에 → `InvalidOperationException`, 페이즈 수 초과 → `ArgumentOutOfRangeException`.
- `Starter` 기본값 = 주인공 Put의 종이 스타터면 그 종, 아니면 `db.Starters[0]`(현재 `sparknut`).

**FEATURE_SPECS 표기 ↔ API 대응** (시험 작성자는 이 표대로 쓴다)

| 공통 표기 | API |
|---|---|
| `Room(w, h)` / `Room*(w, h)` | `b.Room(w, h)` / `b.RoomKnown(w, h)` |
| `Wall((x,y), …)`, `Grass(…)` | `b.Wall((x,y), …)`, `b.Grass(…)` |
| `Door((x,y), …)`, `SecretDoor((x,y), …)` (기획 034) | `b.Door((x,y), …)`, `b.SecretDoor((x,y), …)` — 있음 |
| `Spring((x,y), …)` (기획 034) | `b.Spring((x,y), …)` — 있음(SPIRITDEPTHS-037, AD-52). Build 검증은 다른 지형 표기와 같다 |
| `Light=n` (기획 034) | `b.Light(n)` — 있음 |
| `Trap(종류, (x,y), 숨김|드러남)` | `b.Trap("trap_spike", x, y, hidden: true)` |
| `Put(종, Lv, 편, (x,y))` | `b.Put("clodpup", 1, Side.Wild, x, y)` (편: 주인공 `Hero`, 동료 `Ally`, 야생 `Wild`) |
| `HP=n`, `Moves[...]`, `Moves[]` | `.Hp(n)`, `.Moves("spark_flick", …)`, `.Moves()` |
| `AI=자는 중/돌아다님/쫓음/살핌/도망` | `.Ai(WildAiState.Sleeping/Wandering/Hunting/Investigating/Fleeing)` |
| `AI=쫓음(마지막 본 칸 (x,y))`, `AI=살핌(목표 (x,y))` | `.Hunting(x, y)`, `.Investigating(x, y)` |
| `Stats(HP,ATK,DEF,AGI)`, `Stats(·,20,·,·)` | `.Stats(20, 1, 4, 6)`, `.Stats(null, 20, null, null)` |
| `Next=t` | `.Next(t)` |
| 시작 상태 "둔화 4 상태", "멍함 1" (C-06) | `.Status("slowed", 4)`, `.Status("dazed", 1)` |
| "시각 t에 그을음 3" (C-06) | `b.ApplyAt(t, spec, "burn", 3)` 또는 `s.Testing.ApplyAt(t, id, "burn", 3)` |
| `Exp(파티원, n)` | `s.Testing.GiveExp(id, n)` |
| `Roll(a, b, …)` | `b.Roll(a, b, …)` / `s.Testing.Roll(…)` |
| `NewRun(seed, 스타터)` | `GameSession.NewRun(db, seed, "sparknut")` 또는 `GameHost.NewRun`(저장·기록이 필요한 AC) |
| 가방·빛·시각·식별 | `b.Bag(…)`, `b.Light(n)`, `b.Time(t)`, `b.Identified(…)` |
| "도착 시각 a, 초기 n" (재출현, F-012) | `b.Floor(k).Spawning(n, a)` (+ 야생 `Put`으로 살아 있는 수) |
| "야생 하나가 이미 쓰러져 없음" | `s.Testing.Remove(id)` |
| "10층에서 벼락종게…" | `ScenarioBuilder.FromNewRun(db, 1, "sparknut", floor: 10).FindFirst("bellcrab").Hp(1).Phase(2)` |
| "거부(사유)" | `Assert.AreEqual(RejectReason.X, r.Reject)` + 명령 전후 `Fingerprint()` 같음 |
| [Unity] "`Light=1`인 런에서 …" (F-024 AC-08, AD-52) | PlayMode: `var b = new ScenarioBuilder(db).RoomKnown(w, h).Light(1);` + 따로 `b.Hero(…);`(`PutSpec`을 돌려줌) → `AppRig.Attach(app, b)`(= `Build` → `GameHost.Attach(s, new MemorySaveStore())` → `GameApp.AttachHost`) → 기다리기마다 `app.ProcessFrame(InputFrame.Key(GameKey.Space), dt)` + `app.Services.Player.FinishAll()`. 새 API·훅 없음 |

## IC-14 호스트·세이브·기록

### IC-14a 호스트 골격 (`SpiritDepths.Core.Session`, P04)

> **계약 동기화 12(SPIRITDEPTHS-057)**: `Settings`의 새 값(누르고 걷기·확대 조정·화면 효과·격자·키 표)과 `With…`, `Profile.RegionStoriesSeen`, `GameHost.MarkRegionStorySeen`, `ResetGuides`가 지역 이야기 기록도 비움 — **IC-19d**(058), 코덱은 DS-21.

시그니처·동작은 승인된 P04 구현(SPIRITDEPTHS-006, 리뷰 006 "계약 갱신 필요" 1~7)에서 옮겼다(SPIRITDEPTHS-022).

```csharp
public interface ISaveStore
{
    string ReadRun();  void WriteRun(string json);  void DeleteRun();  bool HasRun { get; }
    string ReadProfile();  void WriteProfile(string json);
}
public sealed class MemorySaveStore : ISaveStore { public int RunWrites { get; } }   // 시험용

public enum SaveSlotStatus { None, Resumable, Incompatible }

/// 불러오기 결과 (AD-30, 리뷰 002 N-01): Session(P04)이 정의하고 Save(P10)가 만든다(Save → Session 허용, 반대는 금지).
public enum LoadError { None, Version, Corrupt }
public sealed class LoadResult
{
    public bool Ok { get; }                                      // Error == None && World != null
    public LoadError Error { get; }
    public int FoundVersion { get; }                             // 머리에서 읽은 saveVersion, 못 읽으면 0 (호스트 DecodeSafely가 코덱 예외·null 결과를 바꾼 실패도 0 — IC-14a 불러오기 경로)
    public World World { get; }                                  // Ok일 때만, 아니면 null
    public string Message { get; }                               // 진단 문구(영문, 로그·시험용). 없으면 null
    public static LoadResult Success(World w, int foundVersion);              // w null → ArgumentNullException
    public static LoadResult Failure(LoadError error, int foundVersion, string message);   // error == None → ArgumentException
}

public interface IRunPersistence                                // 기본 NullRunPersistence(저장 안 함, 기록 안 함). P10이 RunPersistence 설치
{
    SaveSlotStatus Probe(string runJson);                        // Null: 언제나 None
    string EncodeRun(World w);                                   // Null: null (호스트는 null이면 쓰지 않음)
    LoadResult DecodeRun(string runJson, ContentDb db, RuleSet rules);   // Null: Failure(Corrupt, 0, "persistence not installed")
    Profile DecodeProfile(string json);                          // null·오류 → 새 Profile
    string EncodeProfile(Profile p);
    void RecordRunEnd(Profile p, World w);                       // 승리·패배 (R-027)
    void RecordAbandon(Profile p, World savedWorld);             // 포기 (R-028)
}

public interface IStepObserver
{
    void OnStep(GameHost host, GameSession s, StepResult r);     // 결과에 GuideTriggered·LogLine을 덧붙일 수 있다
}

public sealed class Profile                                      // 변경은 internal API(호스트·P10 기록 담당)로만
{
    public const int RecentCapacity = 10;                        // DS-21: 최근 기록 최대 수
    public Profile();                                            // 새 프로필: 기록 없음, 가이드 켜짐, Settings.Default
    public int TotalRuns { get; internal set; }  public int Wins { get; internal set; }
    public IReadOnlyDictionary<string,int> WinsByStarter { get; }   // 설정된 스타터만 담는다(없으면 0)
    public int BestFloor { get; internal set; }                  // WinsByStarter 직렬화 = 스타터 순서, 세 종 항상 (W-07, DS-21 — 코덱의 일)
    public IReadOnlyList<RunRecord> Recent { get; }              // 최근 RecentCapacity개, 새 것 먼저
    public IReadOnlyList<string> GuidesSeen { get; }             // G01~ 순서
    public bool GuidesEnabled { get; internal set; }
    public Settings Settings { get; internal set; }
    public int WinsOf(string starterId);                         // 그 스타터의 승리 수, 없음·null → 0
}
public sealed class RunRecord                                    // 불변 (R-027, R-028, DS-21 "recent")
{
    public RunRecord(RunResult result, int floor, string starterId, string heroSpeciesId, int heroLevel, string time,
                     IEnumerable<string> allySpeciesIds, string cause, uint seed);   // time = GameTime 문자열("2981.5"), allySpeciesIds null → 빈 목록, cause 승리·포기면 null
    public RunResult Result { get; }  public int Floor { get; }  public string StarterId { get; }  public string HeroSpeciesId { get; }
    public int HeroLevel { get; }  public string Time { get; }  public IReadOnlyList<string> AllySpeciesIds { get; }
    public string Cause { get; }                                 // 없으면 null
    public uint Seed { get; }
}
public sealed class Settings                                     // 불변. 바꿀 때는 새 객체를 GameHost.UpdateSettings로
{
    public const int DefaultVolume = 80;                         // 새 프로필의 음량 (DS-21 예)
    public const int MaxVolume = 100;
    public Settings(int bgmVolume, int sfxVolume, bool fastMoves, bool fullscreen);   // 음량 0..MaxVolume 밖 → ArgumentOutOfRangeException
    public static Settings Default { get; }                      // 80 / 80 / 보통 속도 / 창 모드 (부를 때마다 새 객체)
    public int BgmVolume { get; }  public int SfxVolume { get; }  public bool FastMoves { get; }  public bool Fullscreen { get; }
}

public sealed partial class GameHost
{
    /// 순서(리뷰 002 W2-06): rules null → RuleSetFactory.CreateDefault() → Persistence = NullRunPersistence, Observers 비움
    ///   → HostWiring.Install(this) → Profile = Persistence.DecodeProfile(store.ReadProfile()) → SaveStatus = Persistence.Probe(store.ReadRun()).
    /// (설치가 먼저여야 P10의 RunPersistence가 저장된 기록을 읽는다.)
    public GameHost(ContentDb content, ISaveStore store, RuleSet rules = null);
    /// 시험·ShotTour: 기존 세션에 호스트를 붙인다. Content·Rules = s.World의 것. 생성자와 같은 순서로 HostWiring.Install을 하고,
    /// profile이 null이면 store에서 읽고(Persistence.DecodeProfile), 아니면 그 Profile을 쓴다. Session = s. 저장 상태는 store에서 Probe.
    public static GameHost Attach(GameSession s, ISaveStore store, Profile profile = null);
    public ContentDb Content { get; }
    public RuleSet Rules { get; }
    public ISaveStore Store { get; }
    public Profile Profile { get; }
    public IRunPersistence Persistence { get; set; }             // null 대입 → ArgumentNullException
    public IList<IStepObserver> Observers { get; }
    public SaveSlotStatus SaveStatus { get; }
    public GameSession Session { get; }                          // 진행 중인 런, 없으면 null
    public StepResult NewRun(uint seed, string starterId);       // 저장 Resumable → **ContinueRun이 재개할 저장일 때만**(디코드 Ok + TryResume 통과, AD-57)
                                                                 // RecordAbandon(재개한 월드) + 프로필 저장, 그다음 삭제. 그 밖의 저장(디코드 실패·TryResume 거부)은
                                                                 // **포기 기록 없이** 삭제만(P10 W-3, 리뷰 040 W-2). Incompatible → 삭제만. 도착 후 저장 (아래 "불러오기 경로")
    public LoadResult ContinueRun();                             // 저장을 지우지 않는다. 디코드 Ok + TryResume 통과면 Session = 시작된 세션, 결과 = 디코드 결과.
                                                                 // 저장 없음(!Store.HasRun) → Failure(LoadError.Corrupt, 0, "no saved run") (Persistence를 부르지 않음).
                                                                 // 디코드 실패 → Persistence.DecodeRun의 결과 그대로. TryResume 거부 → Failure(Corrupt, r.FoundVersion, 거부 문구),
                                                                 // Session 그대로·기록 없음. **예외를 던지지 않는다**(아래 "불러오기 경로", "이어하기 거부 규칙")
    public void DeleteSave();                                    // 이어할 수 없는 저장 삭제(기록 없음)
    public void SaveNow();                                       // 자동 행동 멈춤 후 저장 (런 진행 중일 때만)
    public void CloseRun();                                      // 타이틀로 (세션 버림)
    public StepResult Submit(Command c);                         // 세션 → 관찰자 → FloorEntered면 저장, RunEnded면 삭제·기록·프로필 저장
    public StepResult Continue();                                // Submit·Continue: Session 없음 → InvalidOperationException
    public void StopAuto();                                      // Session?.StopAuto() (없으면 아무 일도 없음)
    public void UpdateSettings(Settings s);                      // null → ArgumentNullException. 프로필 저장
    public void SetGuidesEnabled(bool on);
    public void ResetGuides();

    // 호스트 설치 표시 (AD-33, 리뷰 002 N-04): RuleSet은 이미 동결돼 있으므로 HostWiring 설치는 호스트 자신에 표시한다
    public IReadOnlyList<string> InstalledModules { get; }       // 설치 순서
    public void MarkInstalled(string module);                    // 같은 이름 두 번 → InvalidOperationException

    // ---- Core 내부 (SPIRITDEPTHS-040, AD-57 — 공개 표면 아님) ----
    internal const int MaxResumeDelayTurns = 64;                 // 주인공 다음 행동 ≤ now + 64턴 (W-6)
    internal const int MaxResumeForcedWaits = 64;                // 주인공 강제 대기(행동 수로 재는 상태) ≤ 64 (W-6)
    internal static string ResumeProblem(World w);               // 조회만. 재개 거부 이유 또는 null. w null → ArgumentNullException
    private static string TryResume(World w, out GameSession session);   // NewRun·ContinueRun 공유 검사. null = 통과(session = 시작된 세션)
    internal void RefreshSaveStatus();                           // SaveStatus = Persistence.Probe(Store.ReadRun()) (시험이 가짜 코덱을 나중에 넣을 때)
}

public static partial class HostWiring
{
    internal static void Install(GameHost h);                    // 아래 partial 순서대로. GameHost 생성자·Attach만 부름
    static partial void InstallPersistence(GameHost h);          // P10 Core/Save/SaveInstall.cs: h.MarkInstalled("persistence"); h.Persistence = new RunPersistence();
    static partial void InstallGuides(GameHost h);               // P11 Core/Guides/GuidesInstall.cs: h.MarkInstalled("guides"); h.Observers.Add(new GuideTracker());
}
```

- **불러오기 경로는 예외를 던지지 않는다(P10, 리뷰 012 W-3·"계약 갱신 필요" 6)**: 저장 파일은 믿을 수 없는 입력이다. `NewRun`·`ContinueRun`은 `Persistence.DecodeRun`을 private `DecodeSafely`로 부른다 — 코덱이 던지는 **모든** 예외(큰 크기 선언의 `OutOfMemoryException` 포함)와 null 결과는 `Failure(Corrupt, 0, …)`가 된다. 디코드 성공 뒤 두 메서드는 **같은 private 검사 `TryResume`**(SPIRITDEPTHS-040, 리뷰 040 W-2)을 쓴다: `ResumeProblem` → `GameSession.FromWorld(w)` + `Start()`(try/catch) → 시작 뒤 `Run.Ended`가 아님. 실패 → `ContinueRun`은 `Failure(Corrupt, r.FoundVersion, "saved run cannot be resumed: …"|"saved world cannot start: …")`이고 **`Session`은 그대로**(바꾸지 않음), `NewRun`은 포기 기록 없이 저장을 지우고 새 런을 시작한다. 그래서 타이틀은 나쁜 파일 때문에 멈추지 않고, 플레이어는 "저장 삭제"를 쓸 수 있다.
- **이어하기 거부 규칙(SPIRITDEPTHS-040, 리뷰 012 W-6·W-9, AD-57)** — 디코드는 Ok지만 재개하지 않는 저장. 모두 `Corrupt`이고 **아무것도 기록하지 않는다**(승리·패배·포기 모두). 저장은 지우지 않는다(지우는 것은 플레이어의 "저장 삭제"나 `NewRun`).
  - **이미 끝난 런**(`run.result` = victory·defeat, W-9): 엔진은 끝난 런을 저장하지 않는다(R-028 — 끝나면 삭제). 그래서 이런 파일은 편집된 것이고, 거부하면 편집된 "승리"가 기록에 들어가지 않는다. 디코더는 이 값을 거부하지 않는다(DS-20 형식상 합법 — 시험·지문용 월드). 거부는 호스트의 일이다.
  - **주인공 차례가 너무 멂**(W-6): 주인공 `next` > `now` + `MaxResumeDelayTurns`(64)턴. `Start`는 주인공의 첫 차례까지 모든 생물·시간 사건을 돌리고 `TurnEngine`에는 걸음 한도가 없으므로, 먼 `next`는 타이틀을 몇 분~몇 시간 멈추게 한다. 엔진이 쓴 저장은 주인공 차례(= now)이거나, 배우기·아이템 선택이 단계를 멈췄을 때 행동 하나 앞(≤ 4턴: Search 2.0 × 느려짐 200%)이다 — 64턴은 그 16배.
  - **강제 대기가 너무 많음**(W-6): 주인공의 행동 수로 재는 상태(`StatusTiming.Actions` — 현혹·잠듦, R-009) 중 가장 큰 남은 행동 수(0이면 1로 셈)가 `MaxResumeForcedWaits`(64) 초과. 엔진이 쓴 저장은 콘텐츠의 가장 큰 값(잠듦 4)을 넘지 않는다.
  - **`Start` 중 예외**: "saved world cannot start: …"(주인공 없는 월드 등 — `ResumeProblem`은 주인공 없음을 `Start`에 맡긴다).
  - **`Start` 중 런이 끝남**(W-9): 엔진이 쓴 저장의 `Start`는 곧바로 돌아오므로 이 일은 편집된 파일에서만 생긴다.
  - 한계(알려진 것): `Start`의 따라잡기 자체가 새 강제 대기를 걸면 64턴 + 64회보다 길어질 수 있다 — `TurnEngine` 걸음 한도는 없다(DS-20 "알려진 한계").
- **포기 기록(R-028)은 `ContinueRun`이 재개할 저장에만**: `NewRun`의 `RecordAbandon`이 받는 월드는 `TryResume`이 시작한 세션의 월드다(`FromWorld`가 감싼 디코드 월드와 같은 객체 — 엔진이 쓴 저장은 `Start`가 바꾸지 않음). 디코드에 실패하거나 `TryResume`이 거부한 저장은 기록 없이 지워진다(`Profile.TotalRuns` 불변 — 040 시험 `EditedSaveHardeningTests.W2_NewRunDoesNotRecordASaveWhoseStartThrows`·`W6_NewRunDoesNotRecordAnAbandonOfASaveThatCannotBeResumed`·`W9_AFinishedRunInASaveIsCorruptAndNotRecorded`).
- **`SaveStatus`는 디코드하지 않은 값이다**: `RunPersistence.Probe`는 파일 전체를 JSON으로 해석하고 `saveVersion`만 본다(`WorldDecoder`는 돌리지 않음, IC-14b). JSON이 아니거나(예: 잘린 파일) `saveVersion`이 없으면 `Incompatible`(이어하기가 아예 안 보임), **올바른 JSON인 v1 저장이 디코드에 실패하면**(모양·ID·월드 불변식 오류) `Resumable`로 보이고 `ContinueRun`에서야 `Corrupt`가 된다. 디코드는 되지만 `TryResume`이 거부하는 저장(AD-57 — 끝난 런 등)도 같다. 따라서 `ContinueRun`이 실패한 뒤에도 `SaveStatus`는 `Resumable`이다 — Runtime은 실패를 스스로 기억해야 한다(IC-18 `ScreenFlow.ContinueFailed`; 실패 뒤 새 런은 포기 확인 없이 — `ScreenFlow.StartRun`, AD-55 — SPIRITDEPTHS-017이 구현. `ShowTitle`은 `ContinueFailed`를 지우지 않고, 지우는 곳은 호스트 연결·이어하기 성공·저장 삭제).
- 호스트 설치 이름: `persistence`(P10), `guides`(P11). P10은 `new GameHost(db, new MemorySaveStore()).InstalledModules`에 `persistence`가 있고 `Persistence is RunPersistence`임을, P11은 `guides`가 있고 `Observers`에 `GuideTracker`가 있음을 시험한다. P11 완전성 시험은 호스트 이름 2개 전부도 단언한다. P04는 `MarkInstalled` 중복 예외만 시험한다(설치 결과는 단언하지 않음, IC-08).

### IC-14b 세이브 (`SpiritDepths.Core.Save`, P10)

`LoadError`·`LoadResult`는 IC-14a(`SpiritDepths.Core.Session`)의 것이다. `Save`는 `using SpiritDepths.Core.Session;`으로 쓴다.

```csharp
public static class SaveCodec
{
    public const int Version = 1;
    public static string Encode(World w);                        // {"saveVersion":1,"gameVersion":GameInfo.Version,"world":WorldJson.ToJson(w)} (DS-20, 정식 압축 JSON). w null → ArgumentNullException
    public static LoadResult Decode(string json, ContentDb db, RuleSet rules);   // db·rules null → ArgumentNullException. Ok(world, 1) |
                                                                 // saveVersion ≠ 1 → Failure(Version, 찾은 값), 월드를 만들지 않음 |
                                                                 // 빈 글·JSON 아님·saveVersion 없음/정수 아님 → Failure(Corrupt, 0) | world 없음·WorldDecoder의 FormatException → Failure(Corrupt, 1)
    public static int? PeekVersion(string json);                 // 글 전체를 JSON으로 해석해(JsonReader.Parse) 맨 위 saveVersion만 읽는다(world는 보지 않음). null·빈 글·JSON 아님·객체 아님·정수 아님 → null
}
public static class ProfileCodec                                 // DS-21 profile.json. 상태 없음
{
    public const int Version = 1;
    public static string Encode(Profile p);                      // 정식 압축 JSON. p null → ArgumentNullException (아래 "ProfileCodec 규칙")
    public static Profile Decode(string json);                   // **실패하지 않는다**: null·빈 글·JSON 아님·profileVersion ≠ 1·모양/범위 오류 → new Profile()
}
public static class WorldDecoder
{
    public static World Decode(JsonValue world, ContentDb db, RuleSet rules);   // db·rules null → ArgumentNullException. world null·모양·ID·불변식 오류 → FormatException(→ Corrupt)
}
public sealed class RunPersistence : IRunPersistence             // GameHost.Persistence 구현(SaveInstall). 상태 없음. 메서드는 SaveCodec·ProfileCodec·RecordKeeper에 위임
{
    public SaveSlotStatus Probe(string runJson);                 // null·빈 글 → None, PeekVersion == SaveCodec.Version → Resumable, 그 밖(다른 버전·머리를 못 읽음) → Incompatible.
                                                                 // JSON 전체를 해석하고 saveVersion만 본다 — WorldDecoder는 돌리지 않음. JSON 아님(잘린 파일 등)·버전 없음 → Incompatible.
                                                                 // 디코드에 실패하는 올바른 JSON v1 저장 → Resumable, ContinueRun에서 Corrupt(리뷰 012 W-1)
    // EncodeRun = SaveCodec.Encode, DecodeRun = SaveCodec.Decode, DecodeProfile/EncodeProfile = ProfileCodec, RecordRunEnd = RecordKeeper.OnRunEnd, RecordAbandon = RecordKeeper.OnAbandon
}
public static class RecordKeeper                                 // R-027·R-028·DS-21. 상태 없음 (아래 "RecordKeeper 규칙")
{
    public static void OnRunEnd(Profile p, World w);             // 승리·패배. p·w null → ArgumentNullException, Run.Result가 Victory·Defeat가 아님 → InvalidOperationException
    public static void OnAbandon(Profile p, World saved);        // 포기(R-028): 이어할 수 있던 저장의 월드(GameHost.NewRun이 TryResume으로 시작한 월드, AD-57). p·saved null → ArgumentNullException
}
```

**`WorldDecoder` 복원 절차 (리뷰 005 §10)** — DS-20의 키를 IC-07의 internal API로 되돌린다. 복원 중에는 규칙을 돌리지 않는다(`Emit`·`UpdateMemory`·리스너 호출 없음, 기억·시야 값은 저장된 것 그대로).
**유일한 예외 — 대기 아이템 시험(SPIRITDEPTHS-040, 리뷰 012 W-7)**: `pending.item`이 있으면 디코드 마지막(시계 검사 뒤)에 후보마다 **같은 JSON을 새로 디코드한 작업용 월드**(시험 없이 — `trial: false`)에 `Pending.Item = null`을 두고 그 아이템의 `IItemEffect.ApplyChoice(scratch, def, candidate)`를 돌린다(`ResolveItemChoice`와 같은 호출). 예외(OOM 제외) → `FormatException`("pending.item: '…' cannot take the candidate …"). 돌려주는 월드는 건드리지 않는다. 이유: 효과는 규칙 코드이고 저장 층이 다시 구현하지 않는다 — 그래서 불러온 뒤 `ChooseItemTarget`이 절대 던지지 않는다. 비용은 후보 수만큼의 디코드이고, 아래 후보 규칙이 그 수를 파티 크기 또는 `Bag.Slots`(16) 이하로 묶는다(리뷰 040 R-1: 묶지 않으면 O(N²)).
`ArgumentException`(파생 포함)·`KeyNotFoundException`·`InvalidOperationException`·`JsonException`·`OverflowException`은 모두 `FormatException`으로 감싸 `Corrupt`가 된다(P10 코드 — 그 밖의 예외는 호스트의 `DecodeSafely`가 잡는다, IC-14a).
이 목록은 **catch 필터의 전부가 아니고**, internal API가 내용을 검사한다는 뜻도 아니다(리뷰 021 W-02):
- **모양 검사는 디코더가 직접 한다**: 필수 키 없음(`JsonValue[key]`가 null), null이면 안 되는 값의 null, 종류가 다른 값, hex·숫자 해석 오류(`OverflowException` 포함)는 디코더가 그 자리에서 `FormatException`을 던진다 — `NullReferenceException`·`OverflowException`이 밖으로 새면 안 된다.
- **ID 검사도 디코더가 `ContentDb`로 한다**: 아이템·기술·상태·함정·지역·방 종류 Id. internal API는 **종 Id만** 확인한다(`CreateBlank`·`AddCreature` → `KeyNotFoundException`) — `Bag.SetSlot`, `FloorState.PutItem`·`AddTrap`, `Creature.SetCooldown`·`AddStatus`·`SetMoveSlots`, `PendingState.EnqueueLearn`, `FloorState` 지역은 모르는 Id를 받아들이고 `IdentifyState.Identify`는 조용히 무시한다. 그래서 모르는 Id가 `Ok`로 읽히지 않으려면(F-019 AC-07) 디코더 검사가 필요하다. P10 시험은 모르는 아이템 Id 하나와 빠진 키 하나를 `Corrupt`로 확인한다.

- **월드 불변식 검사도 디코더가 한다(P10 리뷰 012 R-1·R-2·R-6, "계약 갱신 필요" 5)**: 엔진이 null 검사 없이 믿는 불변식을 깨는 저장은 `Ok`로 읽히면 안 된다(이어하기 뒤 예외). 아래는 모두 `FormatException`(→ `Corrupt`)이다.
  - **층 크기(할당 전)**: `width`·`height` ≥ 1이고 콘텐츠가 만드는 가장 큰 층 이하(`layout.json` 지도 크기와 bosses.json 보스 지도의 행 수·가장 긴 행 중 큰 값). `tiles`·`remembered`의 행 수 = height, 행마다 글자 수 = width — **`TileGrid`를 만들기 전에** 모두 본다(R-1, 큰 크기 선언으로 메모리를 다 쓰지 않게).
  - **층 번호**: 1 ≤ `floor.number` ≤ floors.json 층 수, `run.maxFloor` ≥ `floor.number`.
  - **런 결과**: `run.result`가 `abandon`이면 오류(포기는 월드에 쓰이지 않는다 — 기록에만).
  - **생물**: 층이 있을 때만 있을 수 있다. 각 생물은 격자 안·지나갈 수 있는 칸·**자기만의 칸**(같은 칸에 둘 → 오류), `next` ≥ `now`(아무도 과거에 행동하지 않음), `aiGoal`·`lastSeen`은 격자 안. Id는 1 이상 오름차순.
  - **주인공**: 층이 있고 런이 진행 중(`run.result` = none)이면 `party.hero`가 있어야 한다.
  - **존재해야 하는 참조**: 아이템 선택 대기(`pending.item`)의 생물 후보는 World에 있어야 한다(선택 대기는 단계를 바로 멈추고 `ChooseItemTarget`만 받으므로 그 사이에 사라질 수 없음 — 040부터 더 좁게: 아래 "대기 아이템 규칙"). 배우기 선택 대기(`learnWaiting`)는 큐가 비어 있지 않고, 큐 맨 앞이 World에 있는 **파티원**(야생 아님)이어야 한다.
  - **나눠 준 Id면 되는 참조**(1 ≤ id < `nextCreatureId`, 그 생물이 지금 없어도 됨): `learnQueue`의 대기 뒤 요청들(GrowthRules가 사라진 파티원을 건너뜀), `lastHeroTarget`(지우지 않음, IC-10a), **`party.focus`**(R-6: `FocusPhase`가 사라졌거나 영입된 집중 대상을 **다음 정수 시각에** 해제하고, `Release`·동료 쓰러짐은 지우지 않으므로 정수 시각 사이의 저장에는 사라진 Id가 남을 수 있다).
  - **대기 아이템 규칙(`pending.item`, SPIRITDEPTHS-040 W-7·리뷰 040 R-1)** — 대기 선택을 만드는 곳은 internal 추상 클래스 `CharmEffect`(Rules/Items)의 protected static `Choose` 하나(후보 0 → 아무 일 없음, 1 → 바로 적용, 2 이상 → 대기)이고 `ApplyChoice`를 구현한 효과(`charm_temper` = 파티원, `charm_identify` = 가방 종류)만 대기를 만든다. 디코더는 이 순서로 본다:
    1. 그 아이템 Id에 `RuleSet.ItemEffects` 등록 효과가 있다.
    2. 후보가 2개 이상이다.
    3. 후보 집합 검사(private `CheckCandidateSet`, 선형 시간, 시험 전에) — 코드 순서: 먼저 `{"item"}` 후보 수 ≤ `Bag.Slots`(전체를 한 번 셈), 그다음 후보마다 차례로 ① 같은 후보 두 번 없음(`ChoiceRef`는 값 같음, `HashSet`) ② `{"creature"}` 후보는 주인공 또는 동료(`Party.HeroId`·`Party.AllyIds` — 단련 부적은 `PartyOrder`만 내놓음) ③ `{"item"}` 후보 종류가 가방에 있음(감정 부적은 가방 종류를 한 번씩만 내놓고, 부적 자신은 먼저 꺼냄). 어느 것이든 `FormatException` → `Corrupt`.
    4. 후보마다 위 "대기 아이템 시험"을 통과한다.
    엔진이 만든 대기 선택은 모두 통과한다(Sim 저장 퍼즈 — 리뷰 040 2회차 35/35).
  - 생물 Id 오름차순이 아님 → 오류(7단계). 더 검사하지 않는 것(선택): 진행 중 런 생물의 HP ≥ 1 — 엔진이 만든 월드에서는 언제나 참이고 깨져도 예외가 나지 않는다.
  - **값 범위(SPIRITDEPTHS-012 QA BUG-1~3)**: 숫자 필드는 모두 **DS-20 "값 범위" 표**의 범위로 검사한다. 표가 필드마다 근거 코드와 "검사 안 함"의 이유를 적는다. 원칙은 세 가지다. (1) 엔진이 만들 수 있는 상태는 거부하지 않는다(R-6의 교훈). (2) 증명할 수 없는 상한은 검사하지 않는다. (3) 시험 도구 값은 이름을 붙인 필드(`override`, 재사용 대기 길이, 상태 지속·행동 수, `initialWilds`)에서만 봐준다. 이 필드는 콘텐츠 상한 대신 엔진 산술 한계만 본다. 예외 하나: `perm`도 엔진 한계(`MaxStatBoost`)만 본다 — 시험 도구 필드는 아니지만 규칙 범위가 아이템 효과 등록에서 나오고 디코더는 그것에 기대지 않는다(DS-20 원칙 3, 040·R-8c). 그 밖의 필드는 저장을 거치는 시험 월드도 규칙 범위 안에 두어야 한다(R-8b). 원칙 (1)은 플레이로 확인한다: `SaveRangeFuzzTests`·`SaveRangeFuzzSimTests`가 실제 층의 무작위 플레이에서 걸음마다 `Decode(Encode(w))`가 Ok인지 본다(R-7). 디코더가 보는 범위는 다음과 같다.
    - 시각: `now` ≥ 0. `timeEventsDoneAt`·`floor.arrivalTime`·`pending.item.readAt`·`log[].t`·상태 `at`·`dazeImmuneFrom` ∈ 0..now. `fleeUntil` ∈ 0..now + traitFleeTurns턴. 재사용 대기 readyAt > now. 상태 `at` + `dur`턴이 int 안.
    - **시간 사건 시계**: 진행 중 런(층·주인공 있음, result none)이면 `timeEventsDoneAt` 뒤 첫 시간 사건(다음 정수 턴과 `rules.TimePhases`의 `NextTime(w, timeEventsDoneAt)` 중 이른 것)이 now 이후다. TurnEngine의 "time event before now" 단언과 같은 조건이다. `NextTime`은 조회만 하며 규칙을 돌리지 않는다. 디코드 마지막(10단계 뒤)에 본다.
    - 생물: `level` 1..레벨 상한. 레벨 상한 = max(progression.maxLevel, 층 levelMax + 방 levelBonus, 보스 displayLevel, 소환 level)이다. `exp` 0..need(level)−1. `bossPhase`는 보스면 1..종의 페이즈 수, 아니면 0. `perm[]` 0..2^20(`WorldDecoder.MaxStatBoost`, 엔진 한계 — SPIRITDEPTHS-040 R-8c). `override[]`(null이 아닌 값) ≤ 2^20(하한 없음 — 6단계가 음수를 0으로 자름). `investigateWaits` 0..그 생물 `next`의 Quarters 값(리뷰 012 W-10). `hp` 0..2^30(`WorldDecoder.MaxSavedHp` = `World.HpLimit`, SPIRITDEPTHS-041). `id`는 오름차순이고 < `nextCreatureId`(7단계에서 생물을 만들기 **전에** 검사 — 리뷰 041 R-1, `AddCreature`의 null도 Corrupt로 바꾸는 이중 가드, 리뷰 041 W-6).
    - 그 밖: `nextCreatureId` 1..2^30(`WorldDecoder.MaxNextCreatureId`), `light` 0..max(lightMax, lightStart), `run.maxFloor` ≤ 층 수, `party.focusUnseen` 0..focusUnseenTurns−1, 가방 `count` 1..stackMax, `gen.guarantees[].remaining` 0..묶음의 그 아이템 수, `gen.lampFloor` 0 또는 lamp.floors 중 하나, DECK `draws`·`refills`는 internal `Deck.CountersMatch`(보통 draws = refills × 크기 + (크기 − 남은 카드), **동결 쌍** draws = int.MaxValue ⇒ refills = int.MaxValue / 크기 — 남은 수 무관, SPIRITDEPTHS-041), `floor.respawnsDone` 0..(도착 시각 올림 a 뒤 `timeEventsDoneAt`까지의 재출현 검사 시각 a + k·respawnInterval 수, 리뷰 012 W-8).
    - 상한을 검사하지 않는 필드(이유는 DS-20): `now`, `next`, 재사용 대기 readyAt, 상태 `actions`, 바닥 더미 `count`, DECK `weight`, `initialWilds`, `diagnostics`. (`perm`·`override`·`investigateWaits`·`respawnsDone`은 040부터, `hp`는 041부터 상한 검사 — 위. DECK `draws`·`refills`는 int 끝이 곧 엔진의 동결 값이라 따로 상한이 없다.) 디코더 상한에 있는 저장은 플레이 뒤에도 다시 저장된다: `investigateWaits`·`respawnsDone`은 상한이 플레이와 함께 자라고(040 시험), `nextCreatureId`·DECK 계수·`perm`·`hp`는 엔진이 그 상한에서 멈춘다(SPIRITDEPTHS-041 엔진 포화, AD-66 — `EditedSaveHardeningTests`의 `S041_…`).

1. `World.CreateBlank(db, rules, run.seed, run.starter)`. `run`: `Result`·`DeathCause`·`MaxFloorReached` internal set, `SetFinalAllies(finalAllies)`. `EndPending`은 false 그대로(구조화 사인은 저장되지 않음 — AD-35, DS-20).
2. `SetNow(now)`, `SetTimeEventsDoneAt(timeEventsDoneAt)`, `Progress = new RngStream(StreamKind.Progress, new Pcg32(state, inc))`(16자리 hex), `SetLight(light)`, `LastHeroTargetId`.
3. `bag`: 칸마다 `Bag.SetSlot(i, item, count)`(null = 빈 칸). `identify`: `Identify.Assign(itemId, nameId)`, `Identify.Identify(itemId)`.
4. DECK: `new Deck(cards의 (id, weight))` → `Deck.Restore(remaining 목록, draws, refills)`. `gen`: `SetRoomDeck`·`SetTrapDeck`·`SpecialRoomDeck`·`GenDecks`(ITEMDECKS: `Category` + `SetKind`)·`SetGuarantee(bundle, item, remaining)`(bundle 0부터)·`LampFloor`·`LampPlaced`. `dropDecks`도 ITEMDECKS로.
5. `pending`: `EnqueueLearn(new LearnRequest(member, move))`를 저장 순서대로, 그 뒤 `LearnWaiting`, `Item = new ItemChoice(item, candidates, readAt)`(`ChoiceRef.Creature(id)`·`ChoiceRef.ItemKind(id)`).
6. `floor`(null이면 건너뜀): `new TileGrid(width, height, …)` + `SetTile`(DS-20 타일 글자) → `new FloorState(number, region, kind, grid)` → `IsTestRoom`, `SetRemembered`, `SetRememberedTopItem`, `AddTrap`, 더미마다 스택을 아래 → 위로 `PutItem`, `Arrival`·`StairsDown`·`BossStairsCell`·`SpawnDeck`·`InitialWildCount`·`ArrivalTime`·`RespawnEnabled`·`RespawnsDone`, `Diagnostics`(`Attempts`·`AddRoom`·`SetDeckDraws`·`SecretExtraKnots`·`AddPlacement`) → `SetFloor(floor)`. (`ShrineUsed`는 타일에서 계산 — 키 없음.)
7. `creatures`: **Id 오름차순으로, 각 생물마다 `SetNextCreatureId(id)`를 부른 다음 `AddCreature(init)`**. `CreatureInit`에 species·level·side·x,y·next와 `Hp`·`MoveSlots`·`Ai`·`IsBoss`·`IsSummon`·`ElementId`·`Exp`·`BossPhase`·`KnotId`·`Perm*`·`Override`를 모두 명시한다(기본값에 기대지 않음). 그 뒤 `DazeImmuneFrom`·`ForcedMoveId`·`AiGoal`·`LastSeen`·`InvestigateWaits`·`FleeUntil`·`TraitFleeUsed` internal set, `SetCooldown`, `AddStatus(new StatusInstance(id, at, dur, actions))`(적용 순). Id가 1 이상 오름차순이 아니면 디코더가 먼저 `FormatException`(P10 — 그 뒤 `SetNextCreatureId`의 `ArgumentOutOfRangeException`에 기대지 않음). 칸·시각 불변식은 `AddCreature` **전에** 검사한다(위 "월드 불변식 검사"). `BrainId`는 저장하지 않는다(Side·IsBoss에서 계산).
8. `party`: **생물을 모두 넣은 뒤 `RestoreParty(hero ?? 0, allies)`** — 저장된 영입 순 그대로(`AddCreature`가 만든 Id 순 목록을 바꾼다). `hero`가 주인공 진영 생물이 아니거나, 동료 진영 생물이 정확히 한 번씩 나열되지 않으면 예외. 그 뒤 `Mode`·`FocusId`·`FocusUnseenTurns` → 참조 검사(주인공·선택 대기·나눠 준 Id — 위 "월드 불변식 검사", `nextCreatureId` 저장값 기준).
9. `log`: 줄마다 `Log.Add(new LogLine(t, text, category))`.
10. **마지막으로 `SetNextCreatureId(nextCreatureId)`** (7단계가 마지막 생물 Id + 1로 옮겨 둔 값을 저장값으로 덮는다).

**`ProfileCodec` 규칙(리뷰 012 "계약 갱신 필요" 4, W-2)**:
- 인코딩: 키 순서 = DS-21 순서. `winsByStarter` = **세 스타터를 DS-21 순서(sparknut, puddlit, frostbun — 0도 씀)** 다음 `Profile.WinsByStarter`의 그 밖의 Id 전부(0 포함 — 디코드가 남긴 0도 다시 씀)를 Ordinal 순. `recent` 새 것 먼저, `guidesSeen`은 `Profile.GuidesSeen` 순서 그대로(G01~ 순), `seed`는 부호 없는 32비트 정수.
- 디코딩: `recent`가 `Profile.RecentCapacity`(10)보다 많으면 **앞(새 것) 10개만** 남긴다. `winsByStarter`의 세 스타터는 0이면 넣지 않고(`WinsOf` = 0), 그 밖의 Id는 0이어도 남긴다. 같은 스타터 두 번·음수 승리·음수 횟수·음량 0..100 밖·`result`가 없거나 none·`level` < 1·`seed` 범위 밖·키 없음·종류가 다름 → 새 `Profile`(DS-21 "읽기 실패 → 새 프로필" — 호스트가 다음 프로필 쓰기에서 덮어씀).
- **스타터 순서는 코덱 안의 상수다(W-2)**: 코덱은 `ContentDb`를 받지 않으므로 species.json `starterOrder`를 읽지 못한다. species.json의 스타터·순서가 바뀌면 이 상수도 함께 바꿔야 한다 — 둘이 같다는 시험은 있다(`EditedSaveHardeningTests.W2_ProfileCodecStarterOrderIsTheContentStarterOrder`, SPIRITDEPTHS-040). 다른 순서여도 기록이 깨지지는 않는다(목록에 없는 스타터는 뒤에 Ordinal 순으로 남음).

**`RecordKeeper` 규칙(R-027·R-028, 리뷰 012 "계약 갱신 필요" 4)**:
- 기록마다: `TotalRuns` +1 → `BestFloor = max(BestFloor, 도달 층)` → `recent` 맨 앞에 `RunRecord` 하나(용량 10). 도달 층 = `max(Run.MaxFloorReached, Floor?.Number ?? 0)`.
- 주인공 종·레벨 = 지금 주인공(진화한 종 그대로, 리뷰 012 R-3). 주인공이 없으면(없어야 하지만) 스타터 종·Lv 1. `time` = `w.Now.ToString()`, `seed` = `Run.Seed`.
- `OnRunEnd`: 동료 = `Run.FinalAllySpeciesIds`(런이 끝난 순간의 파티, R-027), 사인 = 패배면 `Run.DeathCause`, 승리면 null. 승리면 `Wins` +1, 그 스타터 승리 +1. 패배는 승리 불변.
- `OnAbandon`: 결과 `Abandon`, 동료 = 저장된 월드의 동료를 **영입 순**(`World.Allies`), 사인 null, 승리 불변.

**왕복 시험(P10)**: `Encode(Decode(Encode(w))) == Encode(w)`로 비교한다 — 이미 지난 재사용 대기는 저장하지 않으므로 메모리 객체끼리가 아니라 `Encode` 출력끼리 비교한다. 그와 함께 **리뷰 005 W7의 리프 값을 직접 단언**한다(위치 y·함정/더미/배치 y·`progress.inc`·`override` 칸 순서·`identified`/`finalAllies` ID·후보 creature Id): 상수를 쓰는 인코더와 상수를 읽는 디코더는 `Encode`만 비교하는 왕복을 통과하기 때문이다.

## IC-15 정보 조회·자동 조준·가이드

시그니처·동작은 승인된 P11 구현(SPIRITDEPTHS-013, 리뷰 013 3회차 "계약 갱신 필요" 4·5, QA 013)에서 옮겼다(SPIRITDEPTHS-042). 조회 결과 클래스는 모두 불변 스냅숏이고 생성자는 internal이다(시험은 `InfoQuery`·`Targeting`으로 만든다).
**의존(리뷰 013 "계약 갱신 필요" 1, ARCHITECTURE §2.1)**: Query → State, Map(`StraightLine`), Content, Events(`WildAiState`), Util, Rules/Combat(`MoveShapes`), Rules/Recruit(`RecruitRules`), **Session**(`Texts.ItemName` 하나 — 보이는 아이템 이름의 유일한 출처, AD-46 ④. Session은 Query를 참조하지 않으므로 순환 없음). Guides → Query·Session·State·Content·Events. Guides·Bot은 Query의 internal 도우미(`Targeting.VisibleWilds`·`SortWilds`·`HpPct`, `InfoQuery.Describe`)를 같은 어셈블리 안에서 쓴다.

```csharp
namespace SpiritDepths.Core.Query    // P11
public enum CellVisibility { Unknown, Remembered, Visible }     // 본 적 없음 / 기억만 / 지금 파티 시야
public enum Matchup { Strong, Normal, Weak }                     // 유리 / 보통 / 불리 (R-007 배율 > 보통 / 같음 / < 보통)
public sealed class CellInfo
{
    public Pos Cell { get; }  public CellVisibility Visibility { get; }
    public Tile Tile { get; }                                    // 파티가 보는 지형: 숨은 비밀 문 → Wall, Unknown → Wall(자리 표시 — 실제 지형을 드러내지 않음)
    public string TerrainName { get; }                           // Unknown → "아직 가 보지 않은 곳"
    public string TerrainEffect { get; }                         // 규칙 효과 문구, 없으면 "". Remembered → "지금은 보이지 않는다". Unknown → ""
    public CreatureInfo Creature { get; }                        // Visible 칸의 생물만, 아니면 null (F-020 AC-04)
    public IReadOnlyList<ItemInfo> Items { get; }                // 맨 위 먼저. Remembered → 기억된 맨 위 하나(Count 0). Unknown → 빈 목록. null 아님
    public TrapInfo Trap { get; }                                // Visible·Remembered 칸의 드러난 함정만, 아니면 null
}
public sealed class CreatureInfo
{
    public int Id { get; }  public string SpeciesId { get; }  public string Name { get; }   // Name = 종 이름(콘텐츠)
    public string ElementId { get; }                             // 지금 속성(2페이즈 보스는 바뀌었을 수 있음)
    public int Level { get; }  public int Hp { get; }  public int MaxHp { get; }  public bool IsBoss { get; }
    public int DisplayLevel { get; }                             // 보스 = 종 BossDisplayLevel(> 0일 때), 그 밖 = Level
    public IReadOnlyList<StatusInfo> Statuses { get; }           // 적용 순
    public WildAiState? Ai { get; }                              // 야생만, 주인공·동료 null
    public IReadOnlyList<MoveInfo> Moves { get; }                // 슬롯 순, 빈 슬롯 뺌
    public string KnotId { get; }                                // 없으면 null
    public IReadOnlyList<Matchup> HeroMoveMatchups { get; }      // 주인공의 빈칸 아닌 기술 슬롯마다 하나, 슬롯 순. 주인공 없음 → 빈 목록
    public int? RecruitChance { get; }                           // 영입 가능 야생만 = RecruitRules.Chance(리본이 굴리는 값과 같음, F-020 AC-03). 그 밖 null
    public bool CanRecruit { get; }                              // 야생 && RecruitRules.IsRecruitable(보스·소환물·영입 불가 종 → false)
    public int? EvolveLevel { get; }                             // 1단계 종이고 진화형이 있으면 progression evolveLevel, 아니면 null
}
public sealed class StatusInfo
{
    public string StatusId { get; }  public string Name { get; }   // Name = 콘텐츠 이름
    public int Remaining { get; }                                // CountsActions면 남은 행동 수, 아니면 남은 턴(올림, ≥ 0)
    public bool CountsActions { get; }                           // StatusTiming.Actions(현혹·잠듦)
}
public sealed class MoveInfo
{
    public int Slot { get; }                                     // 1..3 (UseMove 번호)
    public string MoveId { get; }  public string Name { get; }  public string ElementId { get; }
    public bool Ready { get; }                                   // World.Now ≥ 준비 시각
    public int CooldownTurnsLeft { get; }                        // 준비까지 남은 턴(올림), Ready면 0
}
public sealed class TrapInfo { public string TrapId { get; }  public string Name { get; }  public string Description { get; } }   // 콘텐츠 이름·설명(traps.json), 없는 Id면 Id·""
public sealed class ItemInfo
{
    public string ItemId { get; }                                // **실제 콘텐츠 Id — 미확인 종류도**(아래 "정보 누출"). UI는 표시하지 않는다
    public string DisplayName { get; }                           // Session Texts.ItemName(미확인 → 배정 색·무늬 이름 "붉은 이슬", AD-46 ④)
    public string Description { get; }                           // 확인됨 → 콘텐츠 설명, 미확인 → "아직 무엇인지 모른다"만. 콘텐츠에 없는 Id → ""
    public int Count { get; }                                    // 더미 개수. 기억 칸(Remembered)은 0 = "개수는 기억하지 않음"
    public bool Identified { get; }                              // false = 미확인 이슬·부적 종류(R-023)
}
public static class InfoQuery
{
    public static CellInfo Inspect(World w, Pos cell);           // 시각·상태·지문 불변(시야 캐시만 채울 수 있음 — 상태 아님, F-020 AC-01). w null → ArgumentNullException.
                                                                 // 층 없음·격자 밖·본 적 없는 칸 → Unknown
    // internal: UnexploredName, NotVisibleNote, UnidentifiedDescription (문구 상수), Describe(World, Creature) — 보이든 말든 생물 패널 값
    //   (호출자가 보일 때만 쓸 것 — Guides G04), Matchups, Item(World, string, int), TerrainNameOf(Tile), TerrainEffectOf(Tile)
}

public sealed class TargetCandidate { public int CreatureId { get; }  public Pos Cell { get; }  public int Distance { get; } /* 주인공에게서 체비셰프 */  public int HpPct { get; } /* floor(HP×100/MaxHP) */ }
public sealed class TargetList
{
    public IReadOnlyList<TargetCandidate> Ordered { get; }       // Tab 순서, [0] = 기본 대상. null 아님
    public Pos? Fallback { get; }                                // 후보가 없을 때 커서 칸(빨강 — 확정하면 규칙이 NoTarget 거부). 후보가 있거나 주인공·층 없음 → null
    public bool AreaOnly { get; }                                // 퍼짐 기술: 고를 대상 없음(범위 미리보기 후 확정)
}
public static class Targeting
{
    public static TargetList ForMove(World w, int slot);         // F-022 (아래). slot 1..주인공 슬롯 수 밖 → ArgumentOutOfRangeException. 주인공·층 없음 → 빈 목록, Fallback null
    public static TargetList ForThrow(World w);                  // 파티 시야의 야생 중 거리 1..balance.throwRange, 야생 순서. 없으면 Fallback = 주인공 칸
    public static TargetList ForRibbon(World w);                 // 주인공과 인접한 파티 시야의 영입 가능 야생(보스·소환물 아님), 야생 순서. 없으면 Fallback = 주인공 칸. 파티 가득은 보지 않음(규칙이 PartyFull 거부)
    public static IReadOnlyList<Pos> ThrowPath(World w, Pos cell, out Pos landing);   // 던지기 미리보기(아래). 주인공·층 없음 → InvalidOperationException
    /// (AD-63, 계약 동기화 9 결정 (c), 구현 SPIRITDEPTHS-047) — 주인공의 탄·광선 기술 `move`를 `cell`로 노렸을 때 **파티가 아는 직선**(아래 "`KnownLine`").
    /// 조준 커서 미리보기(`CursorWindow.Path`)가 쓰는 걷기 — Runtime 복제(옛 `CursorWindow.KnownLine`)를 Core로 옮긴 것(본 적 없는 칸 = 열림, `ThrowPath`와 같음).
    /// `ForMove`의 private KnownHit은 같은 private 걷기(`WalkLine`)를 실제 지형으로 쓴다(본 적 없는 칸도 막힘 판정). 읽기 전용(시각·지문·상태 불변).
    /// w·move null → ArgumentNullException, 주인공·층 없음 → InvalidOperationException. 탄·광선이 아닌 모양 → 빈 목록, cell = 주인공 칸 → 빈 목록
    public static IReadOnlyList<Pos> KnownLine(World w, MoveDef move, Pos cell);
    // internal: HpPct(Creature) — floor(HP × 100 / 최대 HP)를 long으로 계산하고 int.MaxValue에서 자름(리뷰 041 W-5, 최대 HP ≤ 0 → 0. 합법 값은 int 식과 같음),
    //   VisibleWilds(World) — 파티 시야의 HP > 0 야생(보스·소환물 포함) 생성 순, SortWilds(Creature hero, List<Creature>) — 야생 순서
}

namespace SpiritDepths.Core.Guides   // P11
public sealed class GuideTracker : IStepObserver { public void OnStep(GameHost host, GameSession s, StepResult r); }   // 아래. host·r null → ArgumentNullException
public static class GuideConditions
{
    public static IReadOnlyList<string> Evaluate(GameHost h, GameSession s, StepResult r);   // 지금 조건이 참인 가이드 Id, 오름차순(G01 먼저). 순수(아무것도 안 바꿈).
                                                                 // h는 쓰지 않음(null 가능). s·r null → ArgumentNullException
}
```

- **야생 순서(F-022 AC-04)**: 주인공에게서 거리(체비셰프) 오름차순 → hp% 오름차순 → Id(생성 순). 세 키가 함께 유일하므로 전순서다.
- **`ForMove`(F-022)**:
  - 근접·탄·광선: 파티 시야의 야생 중, 주인공 칸에서 그 야생 칸을 노렸을 때 **파티가 아는 직선으로** 맞는 것(QA 013 BUG-1, DECISIONS 2026-12-06). 직선(R-008)은 벽·숨은 비밀 문·닫힌 문 앞에서 멈추고, 문은 **파티가 보는 생물이 서 있을 때만** 열린 것으로 본다. 탄은 직선에서 파티가 보는 첫 적대 생물에서 멈춘다(AC-03). **파티 시야 밖 생물은 목록을 절대 바꾸지 않는다.** 재사용 대기는 무시한다(키는 규칙이 OnCooldown으로 거부, UI는 `MoveInfo.CooldownTurnsLeft`를 보여 줌). 기본 대상 = 주인공이 직전에 노린 야생(`World.LastHeroTargetId`, AD-27)이 지금 후보면 맨 앞(AC-02), 아니면 야생 순서의 첫째(AC-01).
  - **지형은 실제 지형이다 — 한 번도 못 본 칸 포함(리뷰 013 W-7 수용, DECISIONS 2026-12-06)**. 그래서 미지 칸의 벽이 후보를 바꿀 수 있다. 수용 이유: 막힌 기술은 `NoTarget`으로 시간 소모 없이 거부되므로 플레이어가 같은 사실을 키 한 번으로 공짜로 얻는다(실질 누출 없음). **`ThrowPath`와 다르다**(그쪽은 미지 칸 = 열림).
  - 실제 기술(`UseMove` → `MoveUse`)은 실제 위치로 맞는다. 그래서 보이지 않는 야생이 직선에 있으면 다른 생물이 맞을 수 있다 — 조준 후보는 미리보기일 뿐이다(R-1·BUG-1 결정).
  - 아군 기술(`spring_mend`): `MoveShapes.AllyTarget`이 그 파티원을 고르는 파티원(사거리 안·주인공 시야 안, 주인공 자신 포함, HP > 0), hp% 오름차순 → 같으면 파티 순서(AC-05).
  - 퍼짐: `AreaOnly`, 후보 없음, Fallback = 주인공 칸. 자신·소환·빈 슬롯: 후보 없음, Fallback = 주인공 칸.
  - 후보 없음(근접·탄·광선): Fallback = 파티 시야에서 야생 순서로 가장 가까운 야생 칸, 없으면 주인공 칸.
- **`KnownLine`(AD-63 — 047이 `CursorWindow.KnownLine`을 Core로 옮기고 Runtime 복제를 지웠다)**: 주인공 칸 o에서 `StraightLine.Cells(o, cell, 길이)`, 길이 = 탄 min(Chebyshev(o, cell), `move.Range`), 광선 `move.Range`. 칸 k = 1..길이를 차례로: 격자 밖이거나 **파티가 아는 막힘**이면 그 칸 **앞**에서 멈춤 → 칸을 넣음 → 탄이면 그 칸이 파티 시야 안이고 주인공에게 적대인 생물(R-008 — 야생, 동료는 지나감)이 서 있으면 그 칸 **포함** 멈춤. **파티가 아는 막힘** = 칸이 파티 시야 안이거나 기억된 칸이고, 그 칸의 지금 지형이 벽·숨은 비밀 문·문이며, 문이면 파티가 보는 생물이 서 있지 않을 때. **본 적 없는 칸(보이지도 기억되지도 않음)은 지형과 상관없이 열림**이다 — `ThrowPath`와 같은 정보 원칙(리뷰 013 R-1·QA 013 BUG-2). 파티 시야 밖 생물은 아무것도 바꾸지 않는다. 그래서:
  - **`ForMove`와의 관계**: private `KnownHit`은 그대로 실제 지형을 걷는다 — `KnownLine`과 같은 private 걷기 `WalkLine(…, unseenOpen: false, …)`이고 `KnownLine`은 `unseenOpen: true`다(위 `ForMove` 지형 규칙·리뷰 013 W-7 — `ForMove` 결과는 바이트 그대로). 대상까지의 직선 칸이 **모두 보이거나 기억된** 경우에만 둘이 같다: 그때 파티 시야의 야생 c에 대해 `KnownHit(c)` = `MoveShapes.InRange(w, hero, move, c.Pos)` && (근접이거나 `KnownLine(w, move, c.Pos)`가 c.Pos를 담음). 선에 본 적 없는 칸이 있으면 다를 수 있다.
  - **수용한 어긋남(AD-63)**: 본 적 없는 칸에 실제 벽이 있으면 커서는 빨강(그 야생은 후보가 아님 — `KnownHit`)인데 선은 그 벽을 지나 대상까지 그려질 수 있다. 던지기 미리보기와 같은 원칙(DECISIONS 2026-12-06 "던지기 미리보기는 파티가 보는 칸의 생물·문만 반영")이다: 미리보기는 커서를 아무 칸에나 둘 수 있고(`CursorWindow.MoveTo`는 격자로만 자름) `CursorMarks`가 선의 모든 칸을 그리므로, 실제 지형으로 선을 자르면 커서를 휘둘러 미지 영역의 벽을 그려 낼 수 있다. 후보 목록의 예/아니요 한 비트(보이는 야생에만)는 수용된 것이고(리뷰 013 W-7), 선 모양은 그보다 훨씬 많은 정보라 막는다.
  - **`MoveShapes`와 같음**: 경로의 모든 칸이 보이거나 기억되고 모든 생물이 파티 시야 안이면, 사거리 안 cell에 대해 `KnownLine(w, move, cell)` = `MoveShapes.Area(w, hero, move, cell)`(탄·광선) — 실제 기술의 표시 칸. 퍼짐 미리보기는 `MoveShapes.Area(w, hero, burst, null)` 그대로(`CursorWindow.BurstArea`).
  - **화면 동작은 바이트 그대로**: 조준 중(탄·광선) `CursorWindow.Path` = `Targeting.KnownLine(w, move, Cell)`(`MoveTo`가 부름) — 047 전 `CursorWindow.KnownLine`과 같은 칸 목록(복제가 Core로 옮겨 갔을 뿐). 기존 `CursorTests`는 그대로 통과한다.
  - **시험(SPIRITDEPTHS-047, `Tests/EditMode/Core/Query/TargetingTests.cs`)**: ① 동치 — 대상까지의 직선 칸이 모두 보이거나 기억된 장면 여럿(동료가 선 위, 보이지 않는 야생이 선 위, 생물 있는/없는 문, 기억 칸 벽, 지도 가장자리)에서 탄·광선 기술마다 `ForMove(w, slot).Ordered`의 Id 집합 = 위 식으로 고른 야생 Id 집합. ② 모두 아는 방에서 사거리 안 모든 cell에 대해 = `MoveShapes.Area`(탄·광선). ③ 단언 값: 탄이 동료를 지나 야생에서 멈춤(포함), 보이지 않는 야생은 선을 줄이지 않음, 광선은 생물을 지나 사거리까지, 생물 없는 문 앞에서 멈춤·보이는 생물이 선 문은 지나감, 기억 칸의 벽 앞에서 멈춤, **본 적 없는 칸의 벽은 선을 줄이지 않음**, 1칸 떨어진 빈 칸 탄 = [그 칸], 사거리 밖 cell의 탄 길이 = Range, cell = 주인공 칸 → 빈 목록, 근접·퍼짐·자신 → 빈 목록, null 인자 → ArgumentNullException, 주인공 없음 → InvalidOperationException. ④ 부른 앞뒤 `Fingerprint()`·`Now` 같음. ⑤ PlayMode(`Tests/PlayMode/Windows/CursorTests.cs`): 기존 시험 그대로 + 조준 중 `cursor.Path`가 `Targeting.KnownLine(w, move, cursor.Cell)`과 같음.
- **조준 미리보기 = Core 기하(리뷰 017 "계약 갱신 필요" 9)**: P15 조준 커서의 탄·광선 선은 위 `KnownLine`(047 전에는 같은 규칙을 Runtime이 복제한 `CursorWindow.KnownLine`이었고 047이 지웠다), 퍼짐 범위는 `MoveShapes.Area`(주인공 시야, 벽 칸 포함 — 리뷰 017 W3-1, 칠할 때만 거를 수 있음), 던지기는 `ThrowPath`다. Runtime은 적대 판정(R-008)을 따로 만들지 않는다 — `MoveShapes.Hostile`·`IsParty`는 internal 그대로 둔다(Runtime에 복제가 없다).
- **`ThrowPath`(R-022 비행, 파티가 아는 대로)**: 주인공 칸에서 `cell`까지 길이 = 거리의 직선을 따라 날아간 칸들. **파티가 보는 생물**이 있는 첫 칸에서 멈추거나(그 칸 포함), 벽·숨은 비밀 문·닫힌 문(파티가 보는 생물이 없는 문) **앞**에서 멈춘다. `landing` = 마지막으로 날아간 칸, 첫 칸부터 막히면 주인공 칸. 주인공 칸 자신 → 빈 경로, landing = 주인공 칸. **정보 누출 없음(리뷰 013 R-1, QA 013 BUG-2)**: 파티 시야 밖 생물은 미리보기를 줄이지 않고, **본 적 없는 칸(보이지도 기억되지도 않음)은 지형과 상관없이 열린 칸**이다. 기억 칸은 지금 지형을 쓴다(DECISIONS 2026-12-06, 리뷰 013 W-3). 그래서 실제 던지기는 미리보기보다 짧을 수 있다(DECISIONS 2026-12-06 "던지기 미리보기는 파티가 보는 칸의 생물·문만 반영").
- **`InfoQuery.Inspect`**: 칸이 Visible이면 지형·그 위 생물(`CreatureInfo`)·더미 전체(맨 위 먼저)·드러난 함정, Remembered면 지형·"지금은 보이지 않는다"·기억된 맨 위 아이템 하나(Count 0)·드러난 함정(생물은 없음, F-020 AC-04), Unknown이면 자리 표시 값만. 숨은 비밀 문은 `Tile.Wall`·"벽"(R-003 "숨김 상태는 벽처럼"). 기억 칸의 지형은 **지금 지형**이다(기억 지형 배열 없음 — DECISIONS 2026-12-06, 리뷰 013 W-3). 문 칸의 Visible/Remembered는 `World.IsPartyVisible` 그대로다(IC-07, AD-58). 지형 이름·효과 문구는 `InfoQuery` 안의 한국어 표(`TerrainNameOf`·`TerrainEffectOf`, internal)다 — 콘텐츠 JSON에 지형 표가 없고 Session `Texts`는 P11 범위 밖이었다. 문구를 콘텐츠로 옮기는 일은 필요해지면 별도 작업.
- **정보 누출(R-004·R-023, CONTENT §14, QA 013 O-2)**: 미확인 종류의 `ItemInfo`는 이름 = 배정 색·무늬 이름, 설명 = "아직 무엇인지 모른다"뿐이다. **`ItemInfo.ItemId`는 미확인 종류에도 실제 Id(`dew_heal` 등)를 담는다** — 계약대로이고(가방 상태 `Bag`도 같은 Id를 공개), Runtime은 그림 틀을 고르는 데만 쓴다. **UI(P15 정보 패널·가방 창·커서)는 `ItemId`나 거기서 만든 문자열을 절대 화면에 내지 않는다.** 미확인 아이콘은 R-023대로 배정 색·무늬로만 정한다(IC-18 "정보 패널").
- **`GuideConditions`(CONTENT §12, F-021)**: 한 단계의 이벤트와 단계 끝 월드로 판정한다. G01 파티 시야에 야생(보스·소환물 포함) · G02 파티 시야 칸에 아이템 더미 · G03 이 단계에 아직 미확인인 종류를 주움(`ItemPickedUp`) · G04 가방에 `bond_ribbon` + 파티 시야에 hp% ≤ 50인 영입 가능 야생 · G05 영입 성공(`RecruitAttempted.Success`) · G06 빛 ≤ balance.lightDim · G07 `LearnChoiceRequired` · G08 `Evolved` · G09 `TrapRevealed`·`TrapTriggered` · G10 명중한 `AttackResolved`의 `Effectiveness` ≠ 보통 · G11 `FloorEntered.IsBoss` · G12 주인공 hp% ≤ 30.
- **`GuideTracker`(F-021, `GuidesInstall`이 `guides`로 설치 — IC-14a)**: 호스트 단계마다, 조건이 참이고 프로필이 아직 보지 않은 가이드를 Id 순으로 표시(`Profile.MarkGuideSeen`, internal)하고 `GuideTriggeredEvent`를 결과에 덧붙인다(`StepResult.Append`). 하나라도 표시했으면 **그 자리에서 프로필을 쓴다** — `host.Persistence.EncodeProfile(p)` → null이 아니면 `host.Store.WriteProfile`(본 가이드는 런·호스트를 넘어 남음, AC-01). 가이드 꺼짐(`Profile.GuidesEnabled` false) → 아무것도 안 함(이벤트·기록 없음, AC-02). 세션 없음 → 아무것도 안 함. **런을 끝낸 단계(`Run.Ended`)나 주인공이 없거나 HP 0인 단계에는 내지 않는다**(결과 화면이 나오는 단계 — 리뷰 013 W-2). 로그 줄은 더하지 않는다(UI가 이벤트의 가이드 Id와 guides.json으로 "도움말" 탭을 만듦). 월드·시각·지문을 바꾸지 않는다(AC-05). 상태 없음.

## IC-16 기준 봇·밸런스 (`SpiritDepths.Core.Bot`, P11)

시그니처·동작은 승인된 P11 구현(SPIRITDEPTHS-013, 리뷰 013 "계약 갱신 필요" 2·3·5)에서 옮겼다(SPIRITDEPTHS-042). 의존: Session, Query(internal 도우미), State, Map, Content, Commands, Events, Util, Rules/Movement(`MovePolicy.ForTravel`·`MovementRules.Approach`), Rules/Recruit, Ai(`ActionScoring.Choose`).

```csharp
public sealed class ReferenceBot
{
    public Command Decide(GameSession s);                        // CONTENT §13.2 규칙 0~8 + 대체 규칙 9(봉인 탐색 포함, 아래 "규칙"). s null → ArgumentNullException,
                                                                 // 런이 끝남·주인공 없음 → InvalidOperationException. 세션을 바꾸지 않는다.
                                                                 // 규칙 2~9가 돌려주는 명령은 결정 시점에 그 처리기의 Validate를 통과한다(거부될 규칙은 건너뜀 —
                                                                 // 2·6의 쉬기는 "희미 규칙"으로도 건너뜀). 규칙 9 뒤에는 넘어갈 규칙이 없으므로 거부될 Move는
                                                                 // "첫 걸음 없음"으로 보고 Search를 낸다(목표 있음·봉인 탐색 모두, 049).
                                                                 // 예외(Validate 없이 내는 명령): 규칙 0·1은 대기 선택에 바로 답한다(ChooseItemTarget(첫 후보)·배우기 결정),
                                                                 // 층 없음(규칙 6 뒤) → 그냥 Wait, 규칙 9의 Search가 거부되면(목표 있음·봉인 탐색 모두) → 그냥 Wait
    // internal static BotScoreX100(World, Creature learner, string moveId), KnotRank(World, string itemId),
    //   CoverSpots(IReadOnlyList<Pos> area, IReadOnlyList<Pos> toCover, int radius) → List<Pos> — 봉인 탐색 ③ 탐욕 덮기(049): area를 주어진 순서로 훑어(호출자 SealedSearch는 (y, x) 순으로 만든다)
    //   덮이지 않은 toCover 칸이 Chebyshev ≤ radius 안에 가장 많은 칸을 고르고(동률은 먼저 본 칸), 그 반경을 덮기를 반복. 결과는 (y, x) 순 정렬,
    //   toCover가 비면 빈 목록(k = 0). 어떤 칸도 남은 toCover를 덮지 못하면 거기서 멈춤(B는 모두 A와 거리 1이라 생기지 않음 — 무한 반복 방지)
}
public sealed class BotRunResult                                 // 생성자 internal (시험은 internal 생성자로 만들 수 있음 — 마지막 인자 int lightDim, 045)
{
    public uint Seed { get; }  public string StarterId { get; }
    public RunResult Result { get; }                             // Victory·Defeat. None = 시각·명령 한도에 닿음(F-025 AC-01 실패)
    public int FloorReached { get; }                             // Run.MaxFloorReached
    public GameTime EndTime { get; }  public int CommandCount { get; }   // CommandCount: Travel/Rest 이어 가기는 명령이 아님, 거부된 명령 + 대신한 Wait = 2
    public int? Boss1EntryLevel { get; }  public int? Boss2EntryLevel { get; }   // 보스 층(5·10)에 들어간 순간 주인공 Lv, 못 감 → null
    public int Boss1EntryAllies { get; }  public int Boss2EntryAllies { get; }   // 그 순간 동료 수, 못 감 → 0
    public bool ReachedBoss1 { get; }  public bool Boss1Won { get; }            // Boss1Won = 5층에서 BossDefeated
    public bool LightHitZero { get; }                            // 값 0인 LightChanged가 있었음
    public bool DimWithoutFruit { get; }                         // 빛 ≤ balance.lightDim이고 가방에 열매(glow_fruit·small_glow_fruit)가 없는 주인공 차례가 있었음
    public int LightDim { get; }                                 // DimWithoutFruit를 잰 기준 = 런의 balance.lightDim(BotRunner가 데이터에서 읽음, 045).
                                                                 // 보고서 dim_no_fruit_rate 이름이 이 값을 보인다(하드코딩 100 제거)
    public int? Boss2EntryLight { get; }
    public IReadOnlyList<GameTime> FloorDurations { get; }       // 계단으로 떠난 일반 층마다 (도착 → 다음 도착), 층 순. null 아님
    public int? DeathFloor { get; }                              // 패배 층, 패배 아님 → null
    public IReadOnlyList<string> Fingerprints { get; }           // F-025 AC-02 비교 재료: 마지막 월드 지문(GameSession.Fingerprint())의 **FNV-1a 64 요약값 하나**
                                                                 // (16자리 소문자 hex, UTF-16 코드 단위) — 900런을 작게 두려고 지문 전체가 아님. 이름은 유지(리뷰 013 2)
    public int RejectedCommands { get; }                         // 봇이 고른 명령 중 세션이 거부한 수(각각 Wait로 대신). 진단값, 기대 0
}
public static class BotRunner
{
    public static BotRunResult Run(ContentDb db, RuleSet rules, uint seed, string starterId, int maxTime = 15000, int maxCommands = 60000);
    //   db null → ArgumentNullException, rules null → RuleSetFactory.CreateDefault(). 음수 한도(maxTime·maxCommands) → ArgumentOutOfRangeException. 단일 스레드·결정적(같은 입력 = 같은 결과).
    //   Travel/Rest는 멈출 때까지 한 걸음씩 이어 감(각 걸음은 주인공 차례, 명령 아님). 거부된 명령 뒤에는 Wait를 내므로 시간 없이 돌 수 없다
    public static IReadOnlyList<Command> RecordCommands(ContentDb db, RuleSet rules, uint seed, string starterId, int count);  // F-001 AC-03:
    //   봇이 낸 처음 count개 명령(거부 뒤 Wait 포함, Travel/Rest는 RunAuto로 끝까지). db null → ArgumentNullException, count < 0 → ArgumentOutOfRangeException, rules null → 기본 규칙. 같은 방식으로 새 런에 다시 내면 같은 런. 런이 먼저 끝나면 더 적음
    // internal: Replay(GameSession, IReadOnlyList<Command>), Digest(string) — FNV-1a 64. private sealed class Recorder(§13.1 재료 수집)
}
public sealed class BalanceSummary                               // 생성자 internal. BalanceReport.Aggregate가 만든다
{
    public int Runs { get; }
    public int Finished { get; }                                 // 한도 안에 끝난 런(승리·패배) — F-025 AC-01은 전부를 요구
    public int RejectedCommands { get; }                         // BotRunResult.RejectedCommands 합(진단)
    public IReadOnlyList<string> Starters { get; }               // 런에 처음 나온 순서
    public IReadOnlyList<BalanceMetric> Metrics { get; }         // §13.1 표 순서
    public bool AllPass { get; }                                 // Finished == Runs && 모든 지표 Pass
    public BalanceMetric Find(string id);                        // 없으면 null (Ordinal)
    public string ToMarkdown();                                  // 머리 줄 + 지표 표(값·목표·판정·표본) + 스타터별·사망 층 표
}
public sealed class BalanceMetric                                // 생성자 internal. 값은 **10분의 1 단위 정수**(AD-15 — Core에 float 없음): 비율 = ‰(25.3% = 253),
{                                                                // 시각 = 0.1턴, Lv·마리 = 0.1
    public string Id { get; }                                    // 안정된 키(아래 "지표 Id")
    public string Name { get; }                                  // 한국어 표 이름(§13.1 줄)
    public string Unit { get; }                                  // "%", "%p", "턴" 또는 ""
    public int? ValueTenths { get; }                             // 측정값 × 10, 표본 없음 → null
    public int? MinTenths { get; }  public int? MaxTenths { get; }   // null = 열린 쪽
    public int Samples { get; }                                  // 표본 수: 지표에 따라 런·층·사망 수(death_share:* = 사망 수), floor1_death_gap = 스타터 수
    public bool Pass { get; }                                    // 측정됐고 범위 안. 측정 불가 → false
    public string ValueText { get; }                             // "25.3%" / "—"
    public string TargetText { get; }                            // "20.0% ~ 40.0%", "≥ 75.0%", "≤ 15.0%", "—"
}
public static class BalanceReport
{
    public static BalanceSummary Aggregate(IReadOnlyList<BotRunResult> runs);   // null → ArgumentNullException, 빈 목록·null 원소 → ArgumentException,
                                                                 // LightDim이 다른 런이 섞임 → ArgumentException("runs measured with different lightDim values", 045 —
                                                                 // 기준이 다르면 dim_no_fruit 깃발의 뜻이 달라짐). 순서는 스타터 순서에만 영향
}
```

- **봇 결정성·상태(리뷰 013 R-2, 049 — CONTENT §13.2 "기억 없음")**: `Decide`는 **저장된 월드만의 함수**다. 쓰는 시각은 현재 시각 `World.Now`와 층 도착 시각 `FloorState.ArrivalTime` 둘뿐이고(8번 "층 도착 후 500턴", 9번 봉인 탐색의 단계 τ) 둘 다 저장된다. 메시지 기록·직전 명령·"찾은 칸"은 결정 재료가 아니다. 봉인 탐색의 A·B·찾기 지점·D·P·τ·m은 **결정할 때마다 월드에서 다시 계산**하고 결정 사이에 아무것도 남기지 않는다. 그래서 불러온 런도, 결정마다 새로 만든 봇도 같은 명령을 낸다. `ReferenceBot` 인스턴스의 필드는 BFS 작업 공간(`DistanceField` 셋 — Travel 거리, 9번 걸음 거리, 봉인 탐색 D용 지점별 거리)뿐이고, 쓰기 전에 매번 다시 계산하므로 결정 상태가 아니다. 다만 **한 인스턴스를 두 스레드가 함께 쓰면 안 된다**(`BotRunner`는 런마다 새 봇을 만들므로 병렬 Sim 안전). 봉인 탐색 분기는 호출마다 O(W·H) 배열·목록을 할당하고 덮기가 O(|A|·|B|·k)다 — 9번에 목표가 없을 때만 돌므로 비용은 무시할 수준이다(보스 투기장 최악 A 223·k 8, 리뷰 045 2회차).
- **규칙(CONTENT §13.2가 기준 — 어긋나면 §13.2, 049 "계약 동기화")**: 처음 해당하는 규칙이 명령을 준다. 0 아이템 선택 대기 → 첫 후보. 1 배우기 대기 → 봇 점수 비교(피해 기술 = 위력 × S(같은 속성이면 balance.stabPct, 아니면 100), 위력 0인 기술과 자신(Self)·아군(Ally) 기술 = 800 — 위력과 상관없이, ×100 정수). 파티 모드는 동료가 있으면 언제나 싸워(`SetPartyMode(Fight)`, 시간 0). 2 hp% ≤ 35 → 확인된 회복 이슬, 없고 야생이 안 보이면 쉬기(샘 규칙·희미 규칙). 3 빛 ≤ balance.lightDim → 작은 빛열매, 없으면 빛열매. 4 확인된 튼튼 이슬·단련 부적. **매듭**(DECISIONS 2026-12-06 "기준 봇 매듭 규칙"): 안 달았으면 가방의 가장 선호하는 매듭, 달았으면 더 선호하는 다른 종류만 교체(선호 = 단단 → 날쌘 → 공명, `sturdy_knot` → `nimble_knot` → `resonance_knot` — items.json 순서 = CONTENT §5.1 표 순서, `KnotRank`), 같은 종류 금지. 5 야생이 보임 → 리본(가방에 있음·동료 < 2·인접 영입 가능 hp% ≤ 40, hp% 낮은 것 먼저) 아니면 가장 가까운 보이는 야생(야생 순서)에 R-018 선택(`ActionScoring.Choose`, 기본 공격 = 그쪽 `Move`)·Travel 정책으로 한 걸음·기다리기. 6 야생 안 보임 → hp% > 60이면 미확인 이슬·부적(가방 순), hp% < 70이면 쉬기(샘 규칙·희미 규칙). 7 보이는 더미의 맨 위 종류가 가방에 들어가면 줍기/그리로 Travel. 8 기억 칸 중 미기억 칸에 닿은 가장 가까운 칸(주인공 칸 제외)으로 Travel, 없거나 층 도착 후 500턴(`Now − ArrivalTime ≥ 500턴`) → 기억된 내려가는 계단으로 Travel·그 위면 Descend(계단으로 못 가면 탐험 경계 Travel). 규칙 0·1은 `Validate`를 거치지 않고 대기 선택에 바로 답한다. 층이 없으면 규칙 7~9 대신 `Wait`.
  - **9 대체(§13.2 9번, DECISIONS 2026-12-06 "기준 봇 대체 규칙"·2026-12-07 049)**: 1~8이 아무것도 못 하면 **9번 걸음**(지나갈 수 있는 지형·기억되었거나 보임·보이는 야생 없음 — 드러난 함정과 쓰지 않은 샘도 지남, 주인공 칸은 출발점)으로 목표를 고른다: 9번 걸음 거리로 가장 가까운 탐험 경계(8번과 같은 뜻, 주인공 칸 제외, 동률 (y, x)), 없으면 9번 걸음으로 닿는 기억된 내려가는 계단(주인공이 그 위에 서 있으면 목표 아님 — 그때는 8번이 이미 `Descend`를 냄: 9번 걸음 칸 ⊇ Travel 칸이라 9번에 탐험 경계가 없으면 8번에도 없고, `Descend`는 계단 칸이면 항상 유효). 목표가 있으면 그쪽 `Move` 한 걸음(`MovementRules.Approach` — "한 칸 다가가기"의 후보·동률, 막힌 칸 = 9번 걸음이 아닌 칸). **첫 걸음이 없거나 그 `Move`가 거부될 것이면**(꽁꽁 Icebound, 꽁꽁인 동료와 자리 바꾸기 거부 등) `Search`, 그것도 거부되면 `Wait`.
  - **봉인 탐색(목표가 없을 때 — 예: 순간이동으로 봉인된 비밀 방, F-025 AC-07)**: ① A = 주인공 칸 + 9번 걸음으로 닿는 칸 전부. ② B = A 밖이면서 A의 어떤 칸과 Chebyshev 1이고, 기억되었거나 보이며 지형이 `Wall` 또는 `SecretDoor`(숨은 비밀 문 — 드러나면 `Door`라 빠짐)인 칸, 지도 가장자리 포함. ③ 찾기 지점 = 탐욕 덮기: 덮이지 않은 B가 남는 동안 A의 칸((y, x) 순) 중 Chebyshev ≤ balance.searchRadius 안의 덮이지 않은 B 수가 가장 큰 칸(동률이면 (y, x) 순 첫 칸)을 고르고 그 반경을 덮는다. 고른 지점을 (y, x) 순으로 S_0…S_{k−1}, B가 비면 k = 0. ④ D = A의 칸과 지점 사이 9번 걸음 거리(A 안 BFS)의 최댓값, P = D + 3턴. ⑤ τ = `(World.Now − FloorState.ArrivalTime).FloorTurns`(**차이**의 내림 — 각 시각을 내림한 뒤 빼지 않음), m = floor(τ / P) mod k, 목표 = S_m. ⑥ k = 0이거나 목표에 서 있으면 `Search`. 아니면 S_m 쪽 `Move` 한 걸음, 첫 걸음·거부 처리는 위와 같다(→ `Search` → `Wait`). 같은 지점으로 가는 연속 `Move`는 거리가 1씩 준다.
  - **보스 층(5·10층, 처치 전 — 내려가는 계단 없음, R-019·R-026)**: 따로 처리하지 않는다. 투기장을 다 기억했고 보스가 안 보이면 같은 봉인 탐색으로 투기장을 돌고(A = 투기장, 비밀 문 없음 — 예: A 223, k 8, D 16, P 19), 보스가 보이면 그 결정부터 5번이 해당한다. 봉인 탐색의 **수치 한계는 일반 층(1~4·6~9층)에만** 있다 — 연속 `Search` ≤ 5(신속 ≤ 10, 주인공 꽁꽁 또는 꽁꽁인 동료와의 자리 바꾸기가 거부될 것이라 `Move` 대신 `Search`를 낸 결정이 있으면 제외), 봉인 구간 ≤ 52턴(주인공 둔화·꽁꽁·꾸벅잠·멍함 또는 같은 꽁꽁 동료 `Search` 결정이 있으면 제외, 순간이동이면 새로 셈), 같은 목표로 가는 `Move`의 재방문 0(목표가 바뀌거나 순간이동하면 새로 셈). 이 값들은 코드 상수가 아니라 §13.2 9번 "수치 한계"·F-025 AC-08의 QA 단정값이고, **정확한 범위·제외·끊김 규칙은 F-025 AC-08이 기준**이다(꽁꽁 동료 제외는 SPIRITDEPTHS-054 — 리뷰 049 W-2) — 연속·구간은 층을 넘지 않는다, (a) 연속 `Search`는 봉인 탐색만이 아니라 일반 층의 모든 연속 `Search`(목표가 있는 9번 `Search` 포함), (b) 구간은 봉인 탐색이 아닌 명령(다른 규칙 또는 목표가 있는 9번)이 끼면 끊기고 구간 뒤 첫 결정 시각(런이 끝나면 끝난 시각)까지 잰다.
  - **샘 규칙**: 2·6이 쉴 때 층에 기억된 쓰지 않은 샘(`Tile.Spring`)이 있으면 그리로 Travel(F-025 AC-04 — 일반 층에 샘은 많아야 하나(특수 방 1개), 코드는 기억된 샘을 (y, x) 순으로 시도. 거부 → 아래 희미 규칙 → 쉬기). **희미 규칙(§13.2 "희미할 때 쉬지 않음", F-025 AC-05, 045)**: 2·6이 쉴 때 샘 Travel이 없고 빛 ≤ balance.lightDim이며 가방에 열매(`small_glow_fruit`·`glow_fruit`)가 없으면 쉬지 않고 다음 규칙으로 간다(2 → 3…, 6 → 7…). 열매가 있으면 쉬기 유지(AC-05 (f)). 샘이 먼저다(AC-05 (e)). "Travel 거리" = Travel이 쓸 수 있는 칸(지나갈 수 있음·기억/시야·드러난 함정 없음·쓰지 않은 샘 없음·보이는 야생 없음) 위 걸음 수, 동률 (y, x).
- **지표 Id(리뷰 013 3)** — `BalanceSummary.Find`와 Sim 보고가 쓰는 안정된 키, `Metrics` 순서 그대로: `win_rate`, `win_rate:<starter>`(스타터마다, 전체 ±10%p), `boss1_reach`, `boss1_win`, `win_time_median`, `floor_time_median`, `boss1_level_median`, `boss2_level_median`, `boss1_allies_mean`, `boss2_allies_mean`, `light_zero_rate`, `dim_no_fruit_rate`, `boss2_light_median`, `death_share:<n>`(일반 층 n = 1~4·6~9, 전체 사망 대비), `death_share:<starter>:<n>`, `floor1_death_gap`. `dim_no_fruit_rate`의 `Name` = `"빛 ≤ 희미함 기준(<lightDim>) + 열매 없음 차례가 있었던 런 비율"`(<lightDim> = 런들의 `BotRunResult.LightDim`, 045 — `Id`는 그대로). 계산: 비율 = floor(수 × 1000 / 전체), 짝수 개 중앙값 = 가운데 두 값 평균의 내림, 평균 = floor(합 × 10 / n), 시각 = Quarters × 10 / 4 내림.
- **목표 범위는 `BalanceReport` 안의 상수다**(CONTENT §13.1 전사, 10분의 1 단위). §13.1 목표가 바뀌면(밸런스 작업 SPIRITDEPTHS-043) 이 상수도 함께 바꾼다 — balance.json에는 없다.
- **F-025 시험 자리(045)**: AC-06은 `Bot/BotSimTests`가 `BalanceSummary.AllPass`를 단정한다(§13.1이 완료 기준, 벗어난 지표 Id·값·목표를 메시지에). AC-07 (a)(b)(c)는 `Bot/ReferenceBotTests`의 명령@시각 열. AC-08 (a)(b)(c)는 QA 오라클(시험 어셈블리 internal `Qa013` — `Trace.Ac08Violations`)이 `Qa/Qa013BotPolicySimTests`에서 단정한다 — 예전 "no Search loop"(연속 `Search` ≤ 2)는 AC-08 (a)로 바뀌었다(049가 정한 값, 약화 아님 — DECISIONS 2026-12-06). 연속 `Search`·봉인 구간 같은 봇 진단값은 **공개 표면이 아니다**(`BotRunResult`·`BalanceSummary`에 없음).

## IC-17 미디어 (`SpiritDepths.Core.Media`, P12) — Runtime 전용 자료 해석기

> **계약 동기화 12(SPIRITDEPTHS-057)**: 클립 필드(`fps`·`seq`)·크기 등급·세트 규칙·새 `SpriteKeys`·`Autotile`, 소리 `decay`·`lowpass`·`echo`·`pitch`, 목소리 비브라토, 곡 목록, `MaxSoundSeconds` 3.5·`MaxLoopSeconds` 120, 소리 목록(레거시 또는 카탈로그 78) — **IC-20**. 아래 값 중 바뀌는 것은 IC-20이 우선한다.

의존: Util, Json, Content(읽기 전용 — 필수 그림 ID를 `ContentDb`에서 얻음). 어떤 Core 모듈도 `Media`를 참조하지 않는다(AD-28, 리뷰 002 M-10).
시그니처는 승인된 P12 구현(SPIRITDEPTHS-014, 리뷰 014 1·2회차 "계약 갱신 필요")에서 옮겼다(SPIRITDEPTHS-026). 생성자가 `internal`인 타입은 해석기만 만든다.

```csharp
public sealed class PixelSprite                                 // 불변. internal 생성자(PixelArtLibrary만 만든다)
{
    public string Id { get; }  public int Width { get; }  public int Height { get; }
    public IReadOnlyList<int[]> Frames { get; }                  // 팔레트 인덱스, −1 투명, 행 우선 위→아래
    public IReadOnlyList<uint> Palette { get; }                  // 0xRRGGBBAA
    public IReadOnlyList<char> PaletteKeys { get; }              // Palette[i]의 문자(DS-30)
    public IReadOnlyList<char> RecolorKeys { get; }              // 바꿈 색 문자('1'·'2' — 미확인 이슬 등)
}
public sealed class PixelArtLibrary
{
    public const int MaxSize = 64;                               // 가장 긴 변 상한(보스 32 — 오타로 큰 텍스처 방지)
    public const int MaxFrames = 4;                              // DS-30: 1..4 프레임, 같은 크기
    public static PixelArtLibrary Parse(params string[] jsonFiles);   // DS-30. 이름 없는 파일은 오류에서 "file[i]". 배열 null → ArgumentNullException, null 원소 → MediaException
    public static PixelArtLibrary ParseNamed(IEnumerable<KeyValuePair<string, string>> files);   // (파일 이름, JSON) 쌍, 오류 → 그 이름의 MediaException
    public IReadOnlyList<PixelSprite> Sprites { get; }           // 파일 순 → 스프라이트 순
    public bool TryGet(string id, out PixelSprite s);            // 모르는 Id → false(s null)
    public uint[] Render(PixelSprite s, int frame, IReadOnlyDictionary<char, uint> recolor = null);   // RGBA(투명 0), Width×Height, 위 행부터. recolor는 RecolorKeys만 바꾼다
    public static uint ParseColor(string hex);                   // "#RRGGBB"(대소문자 무관) → 0xRRGGBBFF, 다른 모양 → FormatException
    public static uint Shade(uint rgba, int percent);            // 색 채널 × percent / 100(내림), 알파 유지 (DS-30 "2 = 어둡게 ×0.6" → 60)
}
public sealed class MediaException : Exception                  // 메시지 = DS-0 형식 "<file> <path> (<id>) row <n>: <detail>"
{
    public MediaException(string file, string itemId, int row, string path, string detail);
    public string File { get; }                                  // "tiles.json" 또는 이름 없는 입력이면 "file[i]"
    public string SpriteId { get; }                              // 읽던 스프라이트·**소리·곡** Id(이름과 달리 소리 오류에도 씀), 한 항목 밖의 오류(루트·팔레트)면 null
    public int Row { get; }                                      // 프레임 안의 픽셀 행(0 = 위), 행과 무관하면 −1
    public string Detail { get; }
}
public static class SpriteKeys
{
    public const string DewTemplate = "item_dew_template";
    public const string CharmTemplate = "item_charm_template";
    public static readonly IReadOnlyList<string> TileNames;      // DS-31 지역 팔레트마다의 타일 이름: floor_0, floor_1(장식 변형), wall, door_closed, door_open, grass_tall,
                                                                 // grass_short, water, stairs_up, stairs_down, spring, spring_dry, ash
    public static readonly IReadOnlyList<string> UiNames;        // DS-31 ui.json 16×16("ui_" 없이): cursor, target, target_bad, alert, focus, stairs_hint
    public static string Creature(string speciesId);             // "creature_<종>"
    public static string CreaturePhase2(string speciesId);       // "creature_<종>_p2" (속성이 바뀌는 보스의 2페이즈 그림)
    public static string Tile(string regionPalette, string name);   // "tile_<팔레트>_<이름>". **첫 인자는 지역 Id가 아니라 RegionDef.PaletteId**("moss"·"kiln" — 지금은 값이 같음)
    public static string Trap(string trapId);                    // "trap_spike" → "tile_trap_spike" (앞의 "trap_"을 뗀다)
    public static string Item(string itemId);                    // "item_<아이템>"
    public static string ElementIcon(string elementId);          // "icon_element_<속성>"
    public static string StatusIcon(string statusId);            // "icon_status_<상태>"
    public static string Glyph(string glyphId);                  // "glyph_<문양>" (names.json charmGlyphs, 8×8, 부적 템플릿 위에)
    public static string Ui(string name);                        // "ui_<이름>"
    // 모든 인자 null → ArgumentNullException
}

public enum Waveform { Square, Triangle, Saw, Sine, Noise }      // DS-32 "wave"
public sealed class SoundLayer                                  // DS-32 한 층. 시간은 초, 주파수 Hz(잡음 0). 불변, internal 생성자
{
    public Waveform Wave { get; }  public double FreqStart { get; }  public double FreqEnd { get; }   // FreqStart → FreqEnd 선형 활강
    public double Duty { get; }                                  // Square만(기본 0.5)
    public double Start { get; }  public double Length { get; }  public double Attack { get; }  public double Release { get; }  public double Gain { get; }
}
public sealed class SoundRecipe { public string Id { get; } public double Volume { get; } public IReadOnlyList<SoundLayer> Layers { get; } public double Duration { get; } /* 가장 늦은 층 끝(≤ 1.5초) */ }
public readonly struct MusicNote { public MusicNote(int midi, int quarters); public int Midi { get; } public int Quarters { get; } public bool IsRest { get; } /* Midi < 0 */ }
public sealed class MusicVoice { public Waveform Wave { get; } public double Duty { get; } public double Gain { get; } public IReadOnlyList<MusicNote> Notes { get; } }   // internal 생성자
public sealed class MusicTrack                                  // internal 생성자
{
    public string Id { get; }  public double Bpm { get; }  public int BeatsPerBar { get; }  public int Bars { get; }  public double Volume { get; }
    public IReadOnlyList<MusicVoice> Voices { get; }
    public int TotalBeats { get; }                               // Bars × BeatsPerBar
    public double LoopSeconds { get; }                           // TotalBeats × 60 / Bpm
}
public sealed class AudioLibrary
{
    public const string SfxFile = "sfx.json", MusicFile = "music.json";
    public const double MaxSoundSeconds = 1.5, MaxLoopSeconds = 32.0, MinFreq = 20.0, MaxFreq = 8000.0;
    public static AudioLibrary Parse(string sfxJson, string musicJson);   // DS-32. 어느 쪽이든 null이면 그 목록은 빈 것(Runtime은 없는 자료를 무음으로). 오류 → MediaException.
                                                                 // 음표 길이 합은 long으로 세고 정수로 바꾸기 전에 상한을 검사한다(리뷰 014 L2)
    public IReadOnlyList<SoundRecipe> Sounds { get; }
    public IReadOnlyList<MusicTrack> Tracks { get; }
    public bool TryGetSound(string id, out SoundRecipe r);       // 모름·null → false(r null)
    public bool TryGetTrack(string id, out MusicTrack t);
}
public static class Synth
{
    public const int SampleRate = 22050;
    public const double NoteAttack = 0.005, NoteRelease = 0.03;  // 곡 음표마다의 어택·릴리스(곡 형식에는 음표별 엔벨로프가 없음)
    public static float[] Render(SoundRecipe r);                 // 결정적(잡음 = Pcg32 고정 시드), 값 범위 [−1, 1], 길이 = ceil(가장 늦은 층 끝 × SampleRate)
    public static float[] RenderLoop(MusicTrack t);              // 한 바퀴 round(TotalBeats × 60 / Bpm × SampleRate) 샘플 (음표가 무음에서 시작·끝 — 이음새 클릭 없음)
}
public static class MediaValidator
{
    public const int TileSize = 16, BossSize = 32, IconSize = 8;
    public const int CreatureFrames = 2;
    public static readonly IReadOnlyList<string> RequiredSounds; // DS-32 필수 효과음 = IC-18 이벤트 → 효과음 표의 11개
    public static IReadOnlyList<string> Validate(PixelArtLibrary art, AudioLibrary audio, ContentDb content);   // DS-31·DS-32 필수 목록 위반(빈 목록 = 통과).
                                                                 // content null → ArgumentNullException, art·audio null → 오류 줄("art: library missing" 등)
    public static IReadOnlyList<string> RequiredSpriteIds(ContentDb content);   // DS-31 표 순서(생물, 타일, 아이템, ui). null → ArgumentNullException
    public static IReadOnlyList<string> RequiredMusic(ContentDb content);       // 지역 음악 Id(정의 순, 중복 없음) → 보스 음악 Id. null → ArgumentNullException
}
```

- `MediaException.SpriteId`는 소리·곡 Id도 담는다(이름은 역사적 — 뜻은 "문제가 된 자료 Id"). 리뷰 014가 권고한 `ItemId`로의 이름 바꾸기는 **하지 않기로 했다**(SPIRITDEPTHS-032): P12 시험(`GT/Media/`)이 이 이름을 쓰고 P13 자료도 끝났으며, 동작 차이가 없는 공개 이름 변경은 비용만 든다.

## IC-18 Runtime 계약 (`SpiritDepths.Runtime.*`)

> **계약 동기화 12(SPIRITDEPTHS-057)**: 연출 개편(058~068)이 이 절의 프레임 순서 2·3단계, `EventPlayer` 시간 상수, `InputMapper` 고정 키, `InputFrame`, `SoundBoard` 거름·음악, `UiRoot.Scale`, `BoardView` 순서 상수, `CameraRig.Follow`, 설정 적용, 설정 창 7줄을 대체한다 — 대체 표는 **IC-21a**, 새 계약은 IC-21. 대체되지 않은 것(설치·`WindowHost`·`UiItem`·층 순서 표·P15 창 표면 등)은 아래 그대로다.

UI는 IMGUI다(AD-11 개정). 이 절은 P12가 만드는 앱·시험 접점·설치·IMGUI 바탕, P14가 만드는 배치 함수, P15가 쓰는 창 등록과 P15 공개 표면을 정한다.
P12 시그니처는 승인된 구현(SPIRITDEPTHS-014, 리뷰 014 1·2회차 "계약 갱신 필요" 표)에서 옮겼다(SPIRITDEPTHS-026). P14 표면(`SpiritDepths.Runtime.UI`)은 승인된 구현(SPIRITDEPTHS-016 fix 1, 리뷰 016 "계약 갱신 필요" 1~8)과 SPIRITDEPTHS-028(HUD 안전 영역·게이지 글자·한 줄 버튼)에서 옮겼다(SPIRITDEPTHS-032, AD-45). P15 표면(아래 `namespace SpiritDepths.Runtime.UI // P15`)은 승인·병합된 구현(SPIRITDEPTHS-017 4회차, 리뷰 017 "계약 갱신 필요" 1~9)에서 옮겼다(SPIRITDEPTHS-046, AD-60~AD-65·AD-67). **굵게** 쓴 것은 P13·P14·P15가 기대는 약속이다. AD-62·AD-64·AD-65·AD-67의 멤버·동작은 SPIRITDEPTHS-047이 이 시그니처로 구현했다(계약 동기화 11에서 확인).

```csharp
namespace SpiritDepths.Runtime.Systems   // P12

/// 앱 구성 (리뷰 002 M-12). Bootstrap은 Default(), PlayMode 시험은 ForTests(…)를 쓴다.
public sealed class AppOptions
{
    public ISaveStore Store;                     // null → FileSaveStore.Default() (Boot가 만듦)
    public IContentSource Content;               // null → Resources "Content/<이름>" (ContentBoot.FromResources)
    public AudioLibrary Audio;                   // 소리 자료. null → Resources "Audio/sfx"·"Audio/music"(SoundBoard.FromResources). 시험은 인라인 DS-32 레시피를 넣어 실제 합성·재생을 확인(F-024 AC-06)
    public PixelArtLibrary Art;                  // 그림 자료. null → Resources(SpriteBank). 시험은 대체 표현·클립 없는 라이브러리를 넣는다
    public bool MusicSynthesis = true;           // 062: 곡 AudioClip 합성(SoundBoard.SynthesizeMusic). 논리 음악(§1.10)은 이 값과 무관
    public bool AutoUpdate = true;               // false → Update()는 아무것도 안 함. 시험이 ProcessFrame(frame, dt)로 진행
    public uint? Seed;                           // 새 런 시드 고정. null → Runtime이 시각에서 만듦(Core 결정성과 무관)
    public string TemporaryStarterId = "sparknut";   // 화면 설치(P14) 전 임시 진입 스타터
    public string ShotDirectory;                 // null이 아니면 Boot 뒤 ShotTour 시작
    public static AppOptions Default();          // ShotDirectory = ShotTour.ParseArgument(명령줄)
    public static AppOptions ForTests(ISaveStore store = null);   // store null → new MemorySaveStore(); AutoUpdate = false; Seed = 1; ShotDirectory = null;
                                                 //   **MusicSynthesis = false**(062 — 곡 하나 합성 0.1~0.4초). 합성·`Prewarm`·`LateRenders`를 보는 시험은
                                                 //   ForTests 뒤 `MusicSynthesis = true`로 켠다(CODING_CONVENTION §4, 계약 동기화 13)
}

public sealed class GameApp : MonoBehaviour
{
    public const string ObjectName = "[GameApp]";
    public const string TemporaryEntryWarning = "[GameApp] screens not installed — temporary entry";   // 임시 진입 경고 한 줄(정확히 이 문자열)
    public const string BoardPose = "board";     // P12가 등록하는 ShotTour 장면 이름
    public static GameApp Current { get; }       // 마지막으로 Boot된 앱, Shutdown·파괴 뒤 null. Runtime의 유일한 정적 가변 상태
                                                 // OnDestroy는 `if (Current == this) Current = null;` — Destroy는 프레임 끝까지 미뤄지므로 옛 앱이 새 Current를 지우지 않게(W2-03)
    /// 유일한 생성 경로. 이미 Current(옛 앱)가 있으면: 옛 GameObject를 즉시 SetActive(false) → 새 앱을 만들고 Current = 새 앱 → 옛 GameObject를 Destroy
    /// (Bootstrap이 만든 앱도 교체됨).
    /// 순서: ObjectName GameObject(DontDestroyOnLoad) + GameApp + UiRoot → 오류 화면 레이어 → 콘텐츠 로드(오류면 Services.ContentErrors, 경고 한 줄)
    ///       → Store(options.Store ?? FileSaveStore.Default()) → GameHost(콘텐츠가 있을 때) → SpriteBank·SoundBoard(options.Audio ?? Resources)·WindowHost·BoardView·EventPlayer·CameraRig
    ///       → 임시 진입 레이어 + ShotPose BoardPose → AppWiring.Install(Services)
    ///       → (호스트가 있으면) 설정 적용(아래) → Services.Screens != null ? Screens.ShowTitle() : 경고 TemporaryEntryWarning 한 줄 + StartTemporaryRun()
    ///       → Application.wantsToQuit 연결 → ShotDirectory면 ShotTour.Begin → 마지막에 Ui.Refresh()(W2-04).
    /// options null → ArgumentNullException.
    public static GameApp Boot(AppOptions options);
    /// 시험 TearDown용(W2-03): Current가 있으면 그 GameObject를 SetActive(false), Current = null, UnityEngine.Object.Destroy. 없으면 아무것도 안 함.
    public static void Shutdown();
    public AppServices Services { get; }
    public CameraRig CameraRig { get; }          // 보드 카메라(IC-18 Gameplay)
    public int FramesProcessed { get; }          // 처리한 프레임 수(Update·시험)
    public bool IsPlaying { get; }               // 이벤트 재생 중 (= Services.Player.Blocking — 058부터 Busy와 같음, 겹침 클립만 남으면 false. 계약 동기화 13)
    public void ProcessFrame(InputFrame frame, float dt);   // Update가 부르는 것과 같은 한 프레임(아래 "프레임 순서"). 시험의 입력·시간 주입점
    /// 호스트를 붙인다: 시험·ShotTour는 ScenarioBuilder 세션을 GameHost.Attach로 감싼 호스트, **P14 ScreenFlow는 새 런·이어하기 뒤의 같은 호스트**(ShowHostRun —
    /// 리뷰 016 계약 2). Services.Host = host → 재생 큐를 비우고(Player.Clear) 설정 적용 → 보드 동기화·음악 → Screens?.OnHostAttached(host)(세션 없음 → 타이틀,
    /// 끝난 런 → 결과 화면, 아니면 게임 화면) → 카메라 → 마지막에 Ui.Refresh(). 첫 단계 재생은 부른 쪽 몫(ScreenFlow는 이 뒤에 Enqueue). host null → ArgumentNullException.
    public void AttachHost(GameHost host);
    /// **임시 진입(화면 미설치)과 "board" 장면**: Options.Seed(없으면 시각 시드)·TemporaryStarterId(스타터가 아니면 첫 스타터 + 경고 한 줄)로 새 런, 재생 큐 비움, 보드 표시.
    /// 콘텐츠·호스트 없음 → null. P14가 화면을 설치하면 이 경로는 Boot에서 쓰이지 않는다.
    public StepResult StartTemporaryRun();
    public string DescribeState();               // 한 줄 상태 요약(ShotTour 보고·시험 메시지)
    // 설정 적용(private ApplySettings): Host.Profile.Settings → Sound.SetVolumes(BgmVolume, SfxVolume), Player.MoveSeconds = FastMoves ? FastMoveSeconds : NormalMoveSeconds.
    //   Boot·AttachHost에서만 불린다 — **공개 다시 적용 경로는 없다**(리뷰 014 contract-06). 아래 "설정 적용" 참조
}

/// 프레임 순서 (ProcessFrame, Update도 같음):
///  1. Ui.RunPendingPress() (OnGUI에서 눌린 버튼 실행)
///  2. frame.AnyInput이고 세션이 AutoActive → Player.FinishAll, Host.StopAuto, 그 결과 재생 — 그 입력은 다른 일을 하지 않는다(F-023 AC-09)
///  3. 아니고 AnyInput → 재생 중이면 FinishAll(F-024 AC-04) → Windows.HandleInput(frame)(열린 창이 먹으면 끝) — **P15 커서는 여기서 조준이 필요한 기술 키 1~3을
///     먼저 먹는다(InputMapper.Map 전, AD-60 ①). 이것이 승인된 "매핑 전 고리"다 — 새 훅을 만들지 않는다**
///  4. 아직 안 먹었고 **InputMapper.AcceptsGameInput(session.State)**이면: TryWindow → Windows.Open, 아니면 Map → Host.Submit → Player.Enqueue
///  5. Player.Tick(dt) → 입력이 없던 프레임이고 AutoActive이며 재생이 끝났으면 Host.Continue() 재생(다음 걸음)
///  6. Board.Tick(dt) → Sound.Tick(dt) → 카메라 → Ui.Refresh()
/// 재생 훅: 단계 시작 → Sound.BeginStep + Services.StepPlayed, 이벤트 시작 → Sound.OnEvent, 단계 끝 → Board.SyncFromWorld + RunEnded가 있으면 Screens?.OnRunEnded(r).

public sealed class AppServices                  // 이름이 AppContext가 아닌 이유: System.AppContext와 CS0104 (AD-20, W-05). internal 생성자(Boot만)
{
    public AppOptions Options { get; }
    public ContentDb Content { get; }            // 로드 실패면 null
    public IReadOnlyList<ContentError> ContentErrors { get; }   // 비어 있으면 정상
    public GameHost Host { get; }                // 콘텐츠 로드 실패면 null. AttachHost가 바꿈
    public ISaveStore Store { get; }             // **쓰는 저장소**(options.Store 또는 기본 FileSaveStore) — P14 이어하기·삭제 버튼, P15가 같은 저장소를 쓴다
    public SpriteBank Sprites { get; }  public SoundBoard Sound { get; }  public WindowHost Windows { get; }
    public EventPlayer Player { get; }  public BoardView Board { get; }  public UiRoot Ui { get; }
    public IScreenFlow Screens { get; set; }     // P14 설치가 넣음. null = 화면 미설치(임시 진입)
    public IList<ShotPose> ShotPoses { get; }    // 설치 파일들이 장면을 더함(P12 "board", P14, P15)
    public IReadOnlyList<string> InstalledModules { get; }      // AD-23, 설치 순서
    public void MarkInstalled(string module);    // 같은 이름 두 번 → InvalidOperationException, null → ArgumentNullException
    public event Action<StepResult> StepPlayed;  // 재생 시작 시 알림 (HUD 갱신)
}

public interface IScreenFlow                     // P12 정의, P14 구현(ScreenFlow). 의미는 AD-45 ② — P15가 기댐
{
    void ShowTitle();                            // Boot 직후, 결과 "타이틀로", 스타터 화면 "뒤로", **P15 "저장하고 타이틀로"**(따로 저장하지 않음).
                                                 // 진행 중인 런이면 GameHost.SaveNow(끝난 런은 저장 없음) → CloseRun → 재생 큐 비움·보드 비움 → Log 창 닫기 → 음악 멈춤 → 타이틀
    void OnHostAttached(GameHost host);          // AttachHost 뒤: 세션 없음 → ShowTitle, 끝난 런 → 결과 화면, 아니면 게임 화면 (확인 모달·이어하기 실패 표시는 지움)
    void OnRunEnded(StepResult r);               // RunEnded 이벤트가 든 단계의 재생이 끝난 뒤 → 결과 화면
}
// 게임 화면 입력 여부(리뷰 014 contract-03, AD-41): IScreenFlow에 멤버를 두지 않는다. 런이 끝나면(SessionState.RunEnded) Runtime이 InputMapper.AcceptsGameInput으로
// 게임 키·클릭·창 키를 Core에 보내지 않는다. 이미 열린 창(Windows.HandleInput)과 Travel 중단·재생 빨리 감기는 그대로. Core는 여전히 RunEnded로 거부한다(R-029 불변).

/// 설치 진입점 (리뷰 002 M-11). Install은 GameApp.Boot만 부른다. 구현 없는 partial은 사라지므로 설치 여부는 InstalledModules로 시험한다.
public static partial class AppWiring
{
    internal static void Install(AppServices s);                 // InstallScreens(s); InstallWindows(s);  (P12)
    static partial void InstallScreens(AppServices s);           // P14 Scripts/UI/Screens/ScreensInstall.cs: s.MarkInstalled("screens"); s.Ui.Skin = new UiSkin(); s.Screens = new ScreenFlow(s);
                                                                 //   레이어 TitleScreen·StarterScreen·GameScreen·ResultScreen(100)·HudLayer(200); s.Windows.Register(new LogWindow(s)) — **WindowId.Log는 P14 소유**;
                                                                 //   s.Ui.IconSource = IconResolver.Resolve(그림 없으면 대체 그림); 장면 title·starter·game·result
    static partial void InstallWindows(AppServices s);           // P15 Scripts/UI/Windows/WindowsInstall.cs: s.MarkInstalled("windows"); s.Windows.Register(…); 장면 등록
}

/// ISaveStore on files (ARCHITECTURE §8, AD-34): run.json·profile.json
public sealed class FileSaveStore : ISaveStore
{
    public const string RunName = "run", ProfileName = "profile", EditorFolder = "EditorSave";
    /// 폴더가 없으면 만들고, 이름(run·profile)마다 복구한다(ARCHITECTURE §8, W2-05): 대상 없음 + .bak 있음 → .bak을 대상으로 옮김,
    /// 대상 있음 + .bak 있음 → .bak 지움, 그 뒤 남은 .tmp 지움(내용을 믿지 않음).
    public FileSaveStore(string rootDirectory);                  // = FileSaveStore(rootDirectory, new DiskSaveFileSystem())
    public FileSaveStore(string rootDirectory, ISaveFileSystem fileSystem);   // 시험 접점(W3-05): 실패하는 파일 연산을 주입
    public static FileSaveStore Default();       // = new FileSaveStore(DefaultRoot())
    public static string DefaultRoot();          // 에디터(Application.isEditor — PlayMode 시험 포함): temporaryCachePath/EditorFolder, 플레이어: persistentDataPath (AD-24)
    public string RootDirectory { get; }
    public string PathOf(string name);           // RootDirectory/<name>.json
    public int WarningCount { get; }             // 남긴 경고 수(종류별 최대 한 번: 만들기 create·복구 recover·읽기 read·쓰기 write·지우기 delete·정리 cleanup·되돌리기 rollback)
    public int FailureCount { get; }             // 삼킨 입출력 실패 전부(다시 경고하지 않은 것 포함)
    // ISaveStore: HasRun, ReadRun, WriteRun, DeleteRun, ReadProfile, WriteProfile, DeleteProfile
    // 쓰기: ① <이름>.json.tmp → ② 대상 있으면 Replace, 없으면 Move → ③ **대상이 있었고** ②의 Replace가 IOException·PlatformNotSupportedException
    //   (UnauthorizedAccessException 제외)이면 .bak 경유(남은 .bak 지움, Move(대상 → .bak), Move(tmp → 대상), .bak 지움 — 대상을 먼저 지우지 않음).
    //   그 밖의 ①·② 실패(대상이 없던 Move 실패, UnauthorizedAccessException 등)는 .tmp를 지우려 한 뒤 포기("write" 경고).
    //   ③의 뒤 단계가 실패하면 .bak을 대상으로 되돌리고(실패하면 "rollback" 경고 — .bak은 다음 시작의 복구가 되돌림) .tmp를 지우려 한 뒤 포기(W3-04).
    //   ③ 마지막 .bak 지우기 실패는 "cleanup" 경고뿐(대상은 완전함).
    // Delete*: **.bak → .tmp → 대상** 순서로 각각 따로(.bak이 남으면 다음 시작의 복구가 지운 저장을 되살리므로 함께 지움, W3-04). .bak을 못 지우면 대상을 남기고 끝낸다(리뷰 014 L1).
    // 입출력 실패(IOException·UnauthorizedAccessException): 공개 메서드는 던지지 않는다. Debug.LogWarning 한 번(종류별) 후
    // 쓰기는 .tmp를 지우려 한 뒤 포기(이전 파일 그대로), 읽기는 null(= 저장 없음/프로필 없음). 규칙 결과에는 영향 없음
}
public interface ISaveFileSystem                 // FileSaveStore가 쓰는 파일 연산(시험 접점). 구현은 System.IO.File과 같은 예외를 던진다
{
    bool FileExists(string path);
    string ReadAllText(string path);             // UTF-8 BOM 없음
    void WriteAllText(string path, string text); // UTF-8 BOM 없음
    void Replace(string source, string destination);   // = File.Replace(source, destination, null)
    void Move(string source, string destination);      // = File.Move (대상이 없어야 함)
    void Delete(string path);                    // 없어도 오류 없음
    void CreateDirectory(string path);
}
public sealed class DiskSaveFileSystem : ISaveFileSystem { }    // 실제 디스크(System.IO)

/// 논리 키 (F-024 표 + F-022·F-026 창 키, W2-02). InputReader가 Input.GetKeyDown을 이것으로 바꾼다(WASD·방향키를 합치지 않음 — 매핑은 InputMapper).
/// 값 49개(0..48) — InputFrame.KeyBits의 비트 i = (GameKey)i. 값 순서는 메모리에서만 쓰므로 바뀌어도 저장에 영향 없음.
public enum GameKey
{
    None = 0,
    Up, Down, Left, Right,                       // 방향키
    W, A, S, D, Q, E, Z, C,                      // 직교·대각 이동 (가방 칸 이동에도 W·A·S·D)
    Num1, Num2, Num3, Num4, Num5, Num6, Num7, Num8, Num9,   // 숫자패드 (Num5 = 기다리기)
    Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,   // 숫자 줄: 기술 1~3, 메뉴·선택 창 번호 1..9(W3-01 — 10번째 항목은 방향키+Enter·마우스), 배우기 창 4 = 배우지 않기
    Space, Enter, Escape, Tab, Greater,          // Enter = Return·KeypadEnter, Greater = '>' 문자 입력(Shift+.)
    R, G, I, P, F, X, L, N, Y,                   // 쉬기·줍기·가방·파티·찾기·정보 커서·로그·아니오·예
    F1, F2, F3, F4                               // 파티 모드 3종·집중
}

/// 한 프레임의 입력 (W2-02). 보드 마우스는 칸 좌표(068부터 `CameraRig.CellAt(gui)` 결과 — 카메라 장치가 없을 때만 BoardView.ScreenToCell, `InputReader.cs:58-64`, 계약 동기화 14)이고, 마우스가 보이는 Label이 아닌 UiItem 위면(UiRoot.HitTest)
/// InputReader가 칸 값을 넣지 않는다(UI 버튼은 OnGUI / 시험의 Ui.Click·Press로만 누른다). **Label은 클릭을 통과시킨다** — 클릭을 막아야 하는 HUD 글자는 Panel 안에 둔다(P14).
public readonly struct InputFrame
{
    public InputFrame(ulong keyBits, Pos? hoverCell, Pos? clickCell, bool rightClick, int wheel);                  // anyPress = false
    public InputFrame(ulong keyBits, Pos? hoverCell, Pos? clickCell, bool rightClick, int wheel, bool anyPress);
    public static InputFrame Empty { get; }      // = default: 키·클릭 없음, dt만 흐르는 프레임
    public static InputFrame Key(GameKey key);   // 그 키 하나가 이번 프레임에 눌림 (GameKey.None·범위 밖 → ArgumentException)
    public static InputFrame Click(Pos cell, bool right = false);   // 보드 칸 왼/오른 클릭 (그 칸에 올려 둔 상태 포함)
    public static InputFrame Hover(Pos cell);    // 올려 두기만(정보 보기 F-020). AnyInput 아님
    public static InputFrame Wheel(int delta);
    public static InputFrame AnyKey();           // 게임 뜻이 없는 키·마우스 버튼(매핑 없는 키, 지도 밖·UI 위 클릭): 명령은 없지만 입력이다(Travel 중단·재생 빨리 감기, 리뷰 014 F2)
    public InputFrame With(GameKey key);         // 키 하나 더 (같은 프레임에 여러 키). AnyPress 표시 유지
    public bool Pressed(GameKey key);            // None → false
    public ulong KeyBits { get; }                // 비트 i = (GameKey)i
    public Pos? HoverCell { get; }  public Pos? ClickCell { get; }  public bool RightClick { get; }  public int WheelDelta { get; }
    public bool AnyPress { get; }                // 이번 프레임에 어떤 키·마우스 버튼이든 눌림(InputReader: Input.anyKeyDown), 매핑 여부 무관
    public bool AnyInput { get; }                // KeyBits ≠ 0 || ClickCell || WheelDelta ≠ 0 || AnyPress — 자동 행동 중단(F-023 AC-09 "아무 키/클릭")·연출 빨리 감기(F-024 AC-04) 판정
}
public static class InputReader { public static InputFrame Read(GameApp app); }   // 레거시 Input Manager의 유일한 독자. app null → Empty

public enum WindowId { Bag, ItemMenu, Party, ItemChoice, LearnChoice, ReleaseConfirm, EscMenu, Settings, Info, Cursor, Log, Records }
// **소유(AD-45 ③)**: Log = P14 LogWindow(ScreensInstall이 등록 — P15가 다시 등록하면 Register 예외로 Boot 실패). Records = 예약, 아무도 등록하지 않음
// (타이틀 "기록"은 P14 패널 title-records). 그 밖(Bag·ItemMenu·Party·ItemChoice·LearnChoice·ReleaseConfirm·EscMenu·Settings·Info·Cursor) = P15 WindowsInstall.
// P14는 등록 여부를 보고 버튼을 켠다: HUD 가방·메뉴·초상화(Bag·EscMenu·Party), 타이틀 설정(Settings — 세션 없이도 열린다)
public interface IWindow : IUiLayer { WindowId Id { get; } bool IsOpen { get; } void Open(object arg); void Close(); bool HandleInput(InputFrame f); /* 먹었으면 true */ bool IsModal { get; } /* 열린 모달은 모든 입력을 먹음 */ }
// IsOpen은 "입력 차례를 받는가"다(그려지는지는 Visible). 그래서 창이 스스로 IsOpen을 계산할 수 있다 — P15 CursorWindow(IsOpen = 명령 대기, AD-60 ①),
// ItemChoiceWindow·LearnChoiceWindow(IsOpen = 그 선택 대기가 있음). 그런 창에서 Close()는 열림 표시(P15 WindowBase의 Opened)만 보고 IsOpen은 바꾸지 않는다 —
//   ItemChoice·LearnChoice는 CanOpen이 늘 false라 Close()가 아무것도 하지 않고(IsOpen은 선택 대기를 따름, 선택은 창의 버튼·키로만 끝남),
//   CursorWindow는 고르기가 시작될 때마다(X 키·키 1~3·HUD 기술 버튼·Begin…) Opened가 켜지므로 Close()가 지금 고르기를 무엇으로 시작했든 끝낸다(고르기 없음 → 아무 일 없음, AD-60 ①)
public sealed class WindowHost                   // P15가 창을 등록한다. GameApp이 프레임 입력을 여기에 먼저 준다
{
    public WindowHost(UiRoot ui);
    public void Register(IWindow w);             // UiRoot 레이어로도 등록. **같은 Id 두 번 → InvalidOperationException**
    public IWindow Get(WindowId id);             // 없으면 null
    public bool IsRegistered(WindowId id);
    public void Open(WindowId id, object arg = null);   // 등록 안 된 창 → 무시(Id마다 경고 한 번)
    public void Close(WindowId id);              // 등록 안 됨 → 아무것도 안 함
    public bool AnyOpen { get; }                 // P15 설치 뒤에는 플레이 중(명령 대기) **언제나 true** — 커서가 상시 청취자라서(AD-60 ①). "무언가 그려짐"으로 쓰지 말 것
    public bool AnyModalOpen { get; }            // 입력·버튼 게이팅은 이것으로(AD-45 ⑤, AD-65)
    public bool HandleInput(InputFrame f);       // 열린 창을 Order 높은 것부터: 먼저 먹은 창이 이김, 열린 모달은 모두 먹음. true면 보드는 이 입력을 보지 않는다
}

// ---- IMGUI 바탕 (P12) ----
public enum UiItemKind { Panel, Label, Button, Bar, Icon }
public sealed class UiItem
{
    public string Name;                          // 아래 이름 표(시험이 찾음). 장식이면 null. 이름 없는 버튼도 OnGUI로 눌린다(W3-08) — Ui.Click은 이름 있는 것만
    public UiItemKind Kind;
    public Rect Rect;                            // 화면 픽셀, 왼쪽 위 원점 (GUI 좌표)
    public string Text;                          // 표시 문자열(한국어). Bar·Icon은 선택
    public bool Visible = true, Enabled = true;
    public float Fill;                           // Bar: 0..1. UiRoot는 Bar를 (스킨 스타일 테두리) + 내장 초록 채움(사방 2 px 안쪽 × Fill) + 내장 label 글자로 그린다 —
                                                 // 스킨 색·글자가 필요한 게이지는 P14 UiItems.AddMeter 관례를 쓴다(아래 UI 절, AD-45 ④)
    public string SpriteKey;                     // Icon: SpriteKeys(IC-17) Id — UiRoot.IconSource로 그림
    public Sprite Sprite;                        // AD-62(결정 (a), 구현 047): Icon에 바로 그릴 그림(런마다 달라지는 그림 — 가방의 미확인 이슬 배정 색·부적 종이).
                                                 // null이 아니면 UiRoot가 SpriteKey 대신 이것을 그린다. 만든 쪽(SpriteBank 캐시)이 소유 — UiItem은 파괴하지 않는다
    public int Style;                            // 스킨 스타일 번호 — 뜻은 IUiSkin 구현(P14 UiSkin)이 정함. 0 = 그 종류의 기본
    public Action OnClick;                       // Button
}
public interface IUiLayer
{
    int Order { get; }                           // 그리기 순서: 화면 100, HUD 200, 창 300, 모달 400, 알림 500, 오류 900 (높을수록 위). 띠 사이 값은 구현이 고른다 —
                                                 // P15가 쓰는 값은 아래 "층 순서" 표(210·320·350·450, AD-60)
    bool Visible { get; }
    void Build(int screenWidth, int screenHeight, IList<UiItem> into);   // Refresh 때(OnGUI 밖) 항목을 추가. 문자열은 상태가 바뀔 때만 다시 만든다
}
/// 스킨 접점 (AD-32, 리뷰 002 N-02): P12가 정의하고 UiRoot.OnGUI가 부른다. 구현 UiSkin은 P14(UI/Kit/)가 만들고 ScreensInstall이 s.Ui.Skin에 넣는다.
public interface IUiSkin
{
    /// OnGUI 안에서만 불린다(GUI.skin·GUIStyle 복사는 OnGUI 밖에서 쓸 수 없음). 처음 불릴 때 GUIStyle·텍스처를 만들고 인스턴스 필드에 캐시한다
    /// (키 = kind, style, fontSize). font = UiRoot.Font(null이면 기본 글꼴). **fontSize = UiRoot.FontSize — 이미 화면 배율을 적용한 값**이고(W3-02)
    /// 스킨은 스타일별 배수만 곱한다. null을 돌려주면 UiRoot가 기본 스타일을 쓴다.
    GUIStyle Get(UiItemKind kind, int style, Font font, int fontSize);
    /// 만든 텍스처를 UnityEngine.Object.Destroy로 파괴하고 스타일 캐시를 비운다. UiRoot.OnDestroy와 Skin 교체 때 UiRoot가 부른다(CODING_CONVENTION §3).
    void Release();
}
public sealed class UiRoot : MonoBehaviour      // 게임의 유일한 OnGUI. 항목을 Order 순서로 그리기만 한다(GUILayout 금지)
{
    // [067이 지움 — IC-21a 대체 행, 계약 동기화 14] BaseFontSize·RefWidth/RefHeight·MinScale·Scale(w, h)·FontSizeFor(w, h). 글 크기는 IC-21h `UiZoom.FontPx`
    public void Register(IUiLayer layer);        // Order로 안정 정렬. null → ArgumentNullException, 두 번 → 무시
    public void Unregister(IUiLayer layer);
    public IReadOnlyList<IUiLayer> Layers { get; }
    public void Refresh();                       // ScreenSize로 보이는 레이어 Build → Items 교체. GameApp.ProcessFrame·Boot·AttachHost·Click 끝에서 부름.
                                                 // 보이는 버튼 둘이 이름이 같으면 그 이름마다 경고 한 번
    public IReadOnlyList<UiItem> Items { get; }
    public UiItem Find(string name);             // 보이는 항목 중 그 이름(위 레이어 우선), 없으면 null
    public bool Click(string name);              // 보이고 Enabled인 Button의 OnClick 실행 뒤 Refresh(). 없으면 false
    /// OnGUI 버튼 누름(W3-08, AD-32): OnGUI는 눌린 **항목 자체**를 기억만 하고(Press) 다음 ProcessFrame 처음에 RunPendingPress가 실행한다 —
    /// OnGUI 안에서 Items를 바꾸지 않으므로 실제 클릭과 시험의 Click이 같은 길. 레이어가 항목을 다시 만들었으면 이름·종류·사각형·글자가 같은 항목으로 찾는다(이름 없는 버튼도 동작).
    public void Press(UiItem item);              // 시험도 같은 길로 부를 수 있다. null → 지움
    public bool HasPendingPress { get; }
    public bool RunPendingPress();               // 눌린 항목(또는 같은 항목)이 아직 보이고 Enabled인 Button이면 OnClick + Refresh, 실행했으면 true
    /// **항목 수명(080 — 리뷰 080 W-6, 계약 동기화 14)**: `HudLayer`의 동적 항목은 풀에서 다시 쓰인다(IC-21h "HUD 항목 풀") — 그 항목 객체는
    /// **다음 Build(= 다음 `Refresh`)까지만** 그 내용이다. 그래서 ① 레이어 밖에서 `UiItem` 참조를 프레임 너머로 들고 있지 않는다(값이 필요하면 그 프레임에 복사)
    /// ② OnGUI의 `Press(item)`과 다음 프레임 첫 `RunPendingPress` 사이에 `Refresh`를 넣지 않는다 — `RunPendingPress`는 먼저 참조로 맞추므로, 그 사이의
    /// `Refresh`가 풀 항목의 내용을 바꾸면 다른 버튼의 `OnClick`이 돈다. 지금 `Refresh`를 부르는 곳(ProcessFrame 끝·Boot·AttachHost·`Click`·`RunPendingPress`·
    /// ShotTour 장면 준비)은 이 규칙을 지킨다. 새 호출 자리(창 크기 바뀜 즉시 갱신 등)를 더하는 작업은 이 규칙을 확인한다
    public bool HitTest(Vector2 guiPoint);       // 그 점(왼쪽 위 원점)이 보이는 Label 아닌 항목 위인가 — true면 InputReader가 보드 칸을 넣지 않음
    /// 스킨(AD-32). null(P12 기본) → OnGUI가 내장 GUI.skin의 box(Panel·Bar 바탕)·label(Label)·button(Button) 스타일에 Font·FontSize만 입혀 그림.
    /// 다른 값을 넣으면 이전 스킨의 Release()를 부른다. 설치(AppWiring.Install) 안에서 한 번 넣는 것이 정상 경로.
    public IUiSkin Skin { get; set; }
    public Vector2Int ScreenSize { get; set; }   // 기본 (Screen.width, Screen.height). 시험이 지정 가능((0, 0) 이하 → 기본으로)
    public Font Font { get; }                    // KoreanFont.TryCreate 결과(처음 읽을 때), 실패면 null(기본 글꼴)
    public int FontSize { get; }                 // 067부터 UiZoom.FontPx(Body, Zoom) = 8 up × U(P-52) — 스킨이 여기서 U를 얻음(IC-21h)
    public Func<string, Sprite> IconSource { get; set; }   // Icon 항목의 SpriteKey → Sprite (GameApp이 SpriteBank.Get으로 넣음). null → 아이콘 안 그림
    /// AD-62(구현 047): Icon 항목이 그려질 그림 = item.Sprite가 있으면(`item.Sprite != null` — Unity 가짜 null을 보는 비교, `??` 아님) 그것, 아니면 IconSource(item.SpriteKey)
    /// (IconSource·키가 null이면 IconSource를 부르지 않고 null). 소스가 가짜 null(파괴된 Sprite)을 주면 진짜 null로 바꿔 돌려준다(`s != null ? s : null`) —
    /// 그림이 없으면 언제나 진짜 null이다. item null → null. OnGUI의 아이콘 그리기는 이것 하나를 쓴다(배치 모드는 OnGUI가 없으므로 시험이 이 함수로 확인)
    public Sprite IconOf(UiItem item);
    public int OnGuiPasses { get; }              // OnGUI가 실제로 그린 횟수(배치 모드 에디터는 0 — 시험은 이것에 기대지 않음)
}
internal static class KoreanFont                 // 정적 캐시 없음: UiRoot가 한 번 만들고 OnDestroy에서 Destroy
{
    public static Font TryCreate(int size);      // 후보 Malgun Gothic → Apple SD Gothic Neo → Noto Sans CJK KR → NanumGothic → Arial 중 설치된 것만
                                                 // Font.CreateDynamicFontFromOSFont, 실패·예외 → null, 로그 없음 (Origami KoreanFont와 같음)
}
public static class PixelFont { public const int Width = 3, Height = 5; public static bool[] Glyph(char c); /* 15칸, 모르는 글자 → '?' */ public static bool Has(char c); }   // 대체 그림 글자·피해 숫자

public sealed class SpriteBank                   // 픽셀아트 → Sprite(점 필터, PPU 16). 만든 텍스처·스프라이트를 소유(Destroy)
{
    public const int PixelsPerUnit = 16;
    public const string ResourcesFolder = "Art/";
    public static readonly IReadOnlyList<string> ArtFiles;       // "creatures", "tiles", "items", "ui"
    public SpriteBank(PixelArtLibrary library);  // 이미 해석한 라이브러리(시험)
    public static SpriteBank FromResources();    // 있는 파일만 읽음. MediaException → 경고 한 번, 빈 은행
    public PixelArtLibrary Library { get; }
    public int LoadedFiles { get; }              // Resources에서 찾은 그림 파일 수(P13 전 0)
    public string LoadError { get; }             // 해석 실패 메시지, 없으면 null
    public IReadOnlyCollection<string> MissingKeys { get; }   // 요청됐지만 없는 Id(대체 그림을 그림). 은행 전체에서 경고 한 번
    public int TextureCount { get; }
    public bool Has(string key);
    public int FrameCount(string key);           // 없음 → 0
    public Sprite Get(string key, int frame = 0);   // 프레임은 순환. 없음 → null(MissingKeys에 기록)
    public Sprite GetRecolored(string key, int frame, IReadOnlyDictionary<char, uint> recolor, string variant);   // 바꿈 색(미확인 이슬). variant = 캐시 키 이름
    public Sprite GetComposite(string baseKey, string overlayKey);   // 바탕 + 가운데 덧그림(부적 종이 + 문양). 바탕 없음 → null, 덧그림 없음 → 바탕만
    public uint[] RenderPixels(string key, int frame, out int width, out int height);   // 없음 → null
    public Sprite Placeholder(int size, Color32 fill, char letter, Color32? outline = null);   // 대체 그림: 채운 사각형 + 1px 테두리 + 3×5 글자('\0' = 없음)
    public Sprite GlyphSprite(char c);           // 흰 3×5 글자(피해 숫자, SpriteRenderer.color로 물들임)
    public static Color32 ColorOf(string hex);   // "#RRGGBB" → Color32, 잘못됨·null → 밝은 회색
    public static uint Pack(Color32 c);  public static Color32 Unpack(uint rgba);
    public void Destroy();
}
public static class ContentBoot                  // DS-17: Resources "Content/<이름>" → ContentLoader. 나쁜 자료에도 던지지 않음
{
    public const string ResourcesFolder = "Content/";
    public static ContentDb Load(IContentSource source, out IReadOnlyList<ContentError> errors);   // 성공 → db·빈 목록, 실패 → null·오류(≥ 1)
    public static IContentSource FromResources();
}
public sealed class SoundBoard                   // AudioSource를 만드는 유일한 곳. 듣기만 한다: 음량 0·장치 없음·자료 없음·합성 실패는 규칙에 영향 없음(F-024 AC-06, 경고 한 번)
{
    public const string ResourcesFolder = "Audio/";
    public SoundBoard(GameObject host, AudioLibrary library);    // host에 AudioSource 둘(host null → 소스 없음: 무음)
    public static SoundBoard FromResources(GameObject host);     // "Audio/sfx"·"Audio/music"(없음 → 빈 목록, 잘못됨 → 경고 한 번·빈 목록)
    public AudioLibrary Library { get; }
    public bool Unavailable { get; }             // ForceUnavailable 뒤 true
    public string CurrentMusic { get; }          // 요청된 곡 Id(없음 null)
    public void ForceUnavailable();              // 장치 없음처럼: 더는 합성·재생하지 않음(F-024 AC-06 시험). 장치를 스스로 감지하지는 않는다
    public void SetVolumes(int bgm, int sfx);    // 각 0..100 (Profile 설정)
    public int BgmVolume { get; }                // AD-67(계약 동기화 9 (f), 구현 047): 마지막 SetVolumes 값을 0..100으로 자른 것(SetVolumes 전 80). get + private set — 쓰는 길은 SetVolumes 하나. 시험이 설정 창의 적용을 확인
    public int SfxVolume { get; }                // 같음(효과음)
    public int PlayCount(string sfxId);          // 한 단계 한 번 거름을 지난 요청 수(들렸는지와 무관)
    public int ClipCount { get; }                // 지금까지 합성한 AudioClip 수(효과음·곡)
    public int OneShots { get; }                 // 실제 PlayOneShot 호출 수(음량 > 0·장치 있음·클립 합성됨)
    public void BeginStep();                     // 새 단계 재생 시작: 효과음마다 다시 한 번 울릴 수 있음(F-024 AC-07)
    public static string SfxFor(GameEvent e, World world);   // **아래 "이벤트 → 효과음" 표 하나**(P15 AC-07이 단언). 없음 → null. world로 주인공을 가림
    public void OnEvent(GameEvent e, World world);   // 효과음(단계당 한 번) 재생, FloorEntered면 음악도 바꿈(MusicFor가 null이면 그대로)
    public static string MusicFor(World world, bool boss, string regionId);   // 보스 층 → Content.BossMusicId, 아니면 지역 MusicId, 없음 → null(호출자는 지금 음악 유지)
    public void PlayMusic(string trackId);       // 반복 재생. 같은 Id → 계속. **null은 명시적 멈춤**(이벤트 경로는 null을 넘기지 않음)
    public void Tick(float dt);
    public void Destroy();                       // 재생 멈춤·합성한 클립 파괴
}

// ---- 플레이어 캡처 (P12, AD-25) ----
public sealed class ShotPose { public string Name; public Action<GameApp> Prepare; public ShotPose(); public ShotPose(string name, Action<GameApp> prepare);
                               public bool KeepsStage;   // 062: 진행 중인 무대(층 카드)를 찍는 장면 — 페이더를 기다리지 않고 FinishAll도 없고, 찍을 때까지 앱 시계를 멈춤(AutoUpdate 끔)
                               public bool HoldsClips; } // 073: 생물 클립을 멈춰 둔 장면(BoardView.HoldCreatureClip) — Prepare 뒤 FinishAll 없음(FinishAll은 생물 클립을 끝냄).
                                                         //   페이더는 기다리고 앱 시계는 돈다(멈춘 클립은 움직이지 않음). **장면 작성 규칙**: 이런 Prepare는 클립을 멈추기 **전에**
                                                         //   스스로 `Player.FinishAll()`로 재생을 끝낸다(CODING_CONVENTION §3, IC-21j)
                                                 // Prepare가 상태를 만들고(AttachHost·화면 전환), ShotTour가 프레임을 기다린 뒤 찍음
public sealed class ShotTour : MonoBehaviour     // 디버그 도구(CODING_CONVENTION 예외: 자체 코루틴, Time.realtimeSinceStartup, 접두 로그)
{
    public const string Argument = "-origami-shots";             // unity.yml screenshots 작업이 넘기는 고정 인자
    public const string ReportFile = "shots.json";
    public const string LogPrefix = "[ShotTour]";
    public const int FirstPoseFrames = 10, PoseFrames = 5;        // 렌더된 프레임 수
    public const float TimeLimitSeconds = 180f;
    public enum ExitCode { Ok = 0, Error = 2, Timeout = 3 }
    [Serializable] public sealed class Entry { public string name, file; public int frames; public string state; }   // 보고서의 장면 한 줄(JsonUtility)
    [Serializable] public sealed class Report { /* status, exitCode, error, unity, platform, device, screenWidth, screenHeight, captureScreen, koreanFont, seconds, shots */ }
    public bool IsDone { get; }
    public Report Result { get; }
    public string OutputDirectory { get; }
    public static string ParseArgument(string[] args);            // 인자 뒤 폴더, 없거나 다음이 다른 옵션이면 null
    public static ShotTour Begin(GameApp app, string outputDir, bool quitWhenDone);   // Services.ShotPoses 차례로: PreparePose → 대기(KeepsStage면 그동안 AutoUpdate 끔) → ScreenCapture "<Name>.png"
                                                                                       // (플레이어에서만 — 에디터는 파일 없이 목록만) → shots.json → quitWhenDone면 Application.Quit(ExitCode). LogPrefix 로그 한 줄씩
    public const int SettleFrames = 180;                          // 062: 장면이 화면 페이드를 끝내는 데 쓸 수 있는 1/60초 프레임 수
    public static string PreparePose(GameApp app, ShotPose pose); // 073(공개 — 시험이 찍힐 상태를 단언). 순서: pose.Prepare(app) → KeepsStage가 아니면 페이더가 끝날 때까지
                                                                  //   ProcessFrame(None, 1/60)을 최대 SettleFrames번 → ProcessFrame(InputFrame.Empty, 0) 한 번 → KeepsStage도 HoldsClips도 아니면
                                                                  //   Player.FinishAll() → Ui.Refresh() → DescribeState()를 돌려줌. app·Services null → InvalidOperationException, pose null → ArgumentNullException
}

namespace SpiritDepths.Runtime.Gameplay  // P12
public static class InputMapper                  // 순수(상태·Unity 호출 없음) — 게임 화면 키·마우스 → Core 명령 하나 (F-024 표)
{
    public static bool AcceptsGameInput(SessionState state);   // state != RunEnded (AD-41, 리뷰 014 contract-03)
    public static Dir? DirectionOf(InputFrame f);              // 첫 이동 키(방향키·WASD·QEZC·숫자패드 1~9의 5 제외), 없음 → null
    public static bool TryWindow(InputFrame f, out WindowId id, out object arg);   // **창 키 고정: I = Bag, P = Party, L = Log, Esc = EscMenu, X = Cursor, 오른쪽 클릭 = Info(arg = 그 칸 Pos)** — P15가 의존
    public static Command Map(InputFrame f, World w);          // 한 프레임 우선순위: 방향 → 기다리기(Space·Num5) → 쉬기(R) → 줍기(G) → 찾기(F) → 기술 1~3(Alpha1~3)
                                                                // → 내려가기('>', 계단 위 Enter) → 파티 모드(F1~F3) → 집중(F4, LastHeroTargetId 있을 때) → 왼쪽 클릭. 없음·주인공 없음 → null
    public static Command ClickCommand(World w, Pos hero, Pos cell);   // 자기 칸 → 계단이면 Descend, 아이템 있으면 PickUp(아니면 null); 이웃 → Move; 더 멀면 Travel. 지도 밖 → null
    public static bool OnStairs(World w, Pos p);
}
public sealed class EventPlayer                  // 재생만(Core를 부르지 않음). 단계 끝의 BoardView.SyncFromWorld가 보드를 규칙과 같게 만든다
{
    public const float NormalMoveSeconds = 0.12f, FastMoveSeconds = 0.06f;
    public const float AttackSeconds = 0.2f, HitPoint = 0.6f, HpSeconds = 0.1f, FaintSeconds = 0.15f;   // 공격 0.2초·피해 숫자 60% 지점, 공격 아닌 HP 변화 0.1초, 쓰러짐 0.15초, 그 밖 0초
    public EventPlayer(BoardView board);
    public Func<World> WorldSource { get; set; } // 보여 주는 월드(주인공 판별, null 가능)
    public float MoveSeconds { get; set; }       // 한 칸 이동 초(기본 NormalMoveSeconds)
    public event Action<StepResult> StepStarted; // 소리 단계 초기화·HUD
    public event Action<GameEvent> EventStarted; // 이벤트 클립 시작마다(소리)
    public event Action<StepResult> StepFinished;   // 단계 재생 끝(보드 동기화, RunEnded → 결과 화면)
    public bool Busy { get; }                    // 재생 중이거나 대기 중인 단계가 있음
    public int StepsFinished { get; }
    public void Enqueue(StepResult r);           // null 무시
    public void Tick(float dt);                  // 길이 0 클립은 그 호출 안에서 끝남. 연속된 비주인공 이동(서로 다른 생물)·주인공 자리 바꿈의 상대는 함께 재생
    public void FinishAll();                     // 대기 중인 모든 단계를 즉시 끝까지(모든 이벤트가 EventStarted를 거침, F-024 AC-04)
    public void Clear();                         // 큐·현재 단계를 재생 없이 버림(AttachHost·새 런)
}
public sealed class BoardView                    // 1칸 = 1 월드 단위, 칸 (x, y) = 월드 x ∈ [x, x+1], y ∈ [−y−1, −y]. 그림 없음 → 대체 그림(예외 없음)
{
    public const int CellPixels = 16;
    // [지움 — IC-21a 대체 행] Order* 상수 6개·AnimFrameSeconds·NumberSeconds/NumberRise(058), RememberedPercent·FloorVariantCount(066). 층 = IC-21g `BoardLayers`
    public BoardView(Transform parent, SpriteBank sprites);
    public World World { get; }                  // 마지막 SyncFromWorld의 월드(null = 그린 것 없음)
    public Camera ViewCamera { get; set; }       // ScreenToCell이 씀(GameApp이 넣음)
    public Transform Root { get; }
    public Texture2D TerrainTexture { get; }     // 현재 층 지형 텍스처(첫 층 전 null)
    public int CellsPainted { get; }             // 생성 뒤 다시 그린 지형 칸 수(바뀐 칸만 다시 그림 — 시험)
    public int ShownCreatureCount { get; }  public int ShownItemCount { get; }  public int FloatingNumberCount { get; }
    public int MapWidth { get; }  public int MapHeight { get; }
    public static Vector3 CellCenter(Pos p);     // (x + 0.5, −y − 0.5, 0)
    public Vector2Int ScreenToCell(Vector3 screenPos);   // 화면 픽셀(왼쪽 아래 원점) → 칸. 카메라 없음 → (−1, −1). 지도 밖일 수 있음
    public CellShade ShadeAt(Pos p);             // 그려진 음영(R-004): 범위 밖·층 없음 → Unknown
    public bool IsCreatureShown(int id);
    public Sprite CreatureSprite(int id);        // 안 보이면 null
    public Vector3? CreaturePosition(int id);    // 지금(움직이는 중일 수 있는) 위치, 안 보이면 null
    public Vector2 FocusPoint();                 // 카메라 목표: 주인공 그림 → 주인공 칸 → 원점
    public void SyncFromWorld(World w);          // 월드대로 다시 그림: 지형(바뀐 칸만), 시야 안 생물(파티는 언제나), 시야 안·기억 속 아이템(어둡게). null → 모두 숨김
    public void Tick(float dt);
    public void BeginMove(int id, Pos from, Pos to);   // 이미 보이는 생물만(그 밖은 단계 끝 동기화에 나타남 — 재생이 보이지 않는 것을 드러내지 않음, 리뷰 014 F3)
    public void SetMoveProgress(float t);  public void EndMoves();
    public void Lunge(int userId, Pos target, float t);   // 공격자가 대상 쪽으로 기울었다 돌아옴(t 1 = 제자리)
    public void HideCreature(int id);            // 재생 중 쓰러짐·제거
    // [066이 지움] ShowNumber — 떠오르는 글자는 IC-21b `FloatingTextLayer`(BoardView.ShowText)
    public Sprite ItemSprite(World w, string itemId);   // CONTENT §14: 미확인 종류는 분류 템플릿 + 그 런의 배정 색(이슬)·문양(부적)만 — 진짜 종류와 무관
    // [066이 지움] FloorVariants(runSeed, floor, w, h)(Cosmetic 흐름) — 변형은 IC-20a `Autotile.CellHash`
    public int FloorVariant(Pos p);              // 066부터(계약 동기화 14): 지금 층의 그 칸이 **바닥(Tile.Floor)**이면 P-46 값 0..3
                                                 //   = Autotile.FloorVariant(Autotile.CellHash(런 시드, 층 번호, x, y))(3 = 변형 0 + 장식), 그 밖 지형·범위 밖·층 없음 → 0. 규칙은 읽지 않음.
                                                 //   **해시 변형 값이지 그려진 조각이 아니다**: 아는 샘·마른 샘이 체비셰프 거리 1 안에 있는 바닥 칸은 이 값과 무관하게
                                                 //   `spring_stone`(없으면 floor_0)을 변형·장식 없이 그린다(DS-33 "고르는 규칙" ①, `BoardView.Layers.cs` `case Tile.Floor` :589·샘돌 분기 :591-596·변형 :597-601, `SpringNear` :704-715)
    public void Destroy();
}
public sealed class CameraRig                    // 정사영, 정수 배율(1칸 = 16 × Zoom 화면 픽셀), 지도 가장자리에서 멈춤, 작은 지도는 가운데 + HUD 안전 영역(SPIRITDEPTHS-028)
{
    public const int PixelsPerZoomStep = 360;    // 720 → ×2, 1080 → ×3
    public CameraRig(Camera camera);             // camera가 있으면 orthographic·검은 단색 배경으로 맞춤
    public Camera Camera { get; }                // 없으면 null(아무 일도 없음)
    public int Zoom { get; }
    public static int ZoomFor(int screenHeight); // max(1, round(h / 360))
    public Rect SafeArea { get; }                // 마지막 Follow가 쓴 HUD 없는 화면 사각형(픽셀, 왼쪽 위 원점) = UiLayout.BoardSafeArea(w, h). 첫 Follow 전 빈 사각형
    /// focus(월드 단위, 칸 (x, y) 중심 = (x + 0.5, −y − 0.5))를 가운데에 두고 지도 가장자리로 자른 뒤, **focus 칸이 SafeArea 안에 오도록 축마다 필요한 만큼만** 더 움직인다
    /// (안전 영역이 한 칸보다 좁으면 그 축의 가운데). 그래서 맵 가장자리·모서리 근처에서는 카메라가 맵 밖을 보여 HUD 아래가 검은 여백일 수 있다(ARCHITECTURE §9).
    /// 연속이라 튀지 않음, 끝에 화면 픽셀 단위로 맞춤. 안전 영역은 화면 크기마다 캐시(프레임마다 할당 없음). Camera null·화면 크기 ≤ 0 → 아무것도 안 함.
    /// Gameplay → UI(UiLayout) 참조는 같은 Runtime 어셈블리 안이라 순환이 아니다
    public void Follow(Vector2 focus, int mapWidth, int mapHeight, int screenWidth, int screenHeight);
}
public enum CellShade { Unknown, Remembered, Visible }   // 본 적 없음(검정)·기억(어둡게)·시야 안(원래 색)

namespace SpiritDepths.Runtime.UI        // P14 (UI/Kit·UI/Screens·UI/Hud — 하위 폴더 모두 이 네임스페이스)
public static class UiLayout                     // 순수 함수(프레임·화면 불필요) — F-024 AC-02 시험 대상 (AD-25). 모든 길이 = 1280×720 기준 길이 × Scale, 정수 픽셀로 반올림(≥ 1),
{                                                // 자식은 부모의 반올림 값에서 계산하므로 언제나 부모 안. 화면 가장자리에 붙여 16:10·4:3에서 아래·오른쪽 무리가 실제로 움직인다
    // **067이 바꿈(계약 동기화 14 — 코드 UI/Kit/UiLayout.cs 대조)**: RefWidth/RefHeight·MinScale·BarButtonWidth·SafeAreaGap·Scale(w, h)를 지웠다(IC-21a).
    //   HudLogLines 4 → **5**, 새 HudLogLinesFor(w, h)(가상 높이 < 300 up → 3), LogLineUp 9, HudTagOrder(P-57 태그 아래→위: resume·stairs·loot·attack·danger),
    //   HudUp(w, h)(P-60 표 사각형, up)·Hud = HudUp × U(P-50 AC-02), TagSlotUp(w, h, k)(아래에서 k번째 태그 (W − 30, H − 54 − 24k, 26, 22) up), ToScreen(RectInt, u)·Up(x, y, w, h, u),
    //   HudFootprint(w, h)(P-60 불투명 크롬 면적 비). LogLineHeight = 12 × U, Px(ref, w, h) = max(1, round(ref / 2)) × U(옛 1280×720 기준 길이 → 정수 up × U).
    //   Title·Starter는 옛 연속 배율(private LegacyUnits)로 남아 있고, 068 화면은 P-63/P-64 틀(480×360 up) 배치를 스스로 하며 이 둘에서는
    //   기록 패널(title-records)과 새 런 확인 모달(modal-new-run·btn-new-run-ok/cancel) 사각형만 읽는다. 아래 옛 줄은 기록으로 둔다
    public static readonly IReadOnlyList<string> HudButtons;                           // 아래 바 버튼, 왼쪽부터: hud-btn-wait, -rest, -search, -bag, -menu (hud-bar의 자식)
    public const int LogBodyPadding = 4;                                               // 전체 로그 본문 스타일(UiStyles.LogBody)의 위·아래 안쪽 여백(픽셀)
    public static IReadOnlyDictionary<string, Rect> Hud(int width, int height);        // HUD 이름 → 사각형: 아래 이름 표의 hud-* 전부(P15 hud-boss 자리, hud-btn-* 다섯 포함).
                                                                                       // [067부터 P-60 배치 — 아래 두 줄은 옛 P14 배치]
                                                                                       // 왼쪽 위 파티(멤버 카드 3) + 그 아래 빛·경험치, 오른쪽 위 층·시각, 위 가운데 보스 막대 자리,
                                                                                       // 아래 가운데 바(기준 높이 66: [기술 1~3][모드][버튼 5]), 바 위 왼쪽 로그 4줄
    public static string ParentOf(string name);                                        // hud-member-* → hud-party, hud-move-* → hud-moves, hud-moves·hud-mode·**hud-btn-*** → hud-bar, 그 밖(최상위)·null → null
    public static Rect BoardSafeArea(int width, int height);                           // SPIRITDEPTHS-028: 어떤 HUD 패널도 덮지 않는 보드 사각형 하나(Hud와 같은 픽셀 좌표) — 왼쪽 무리
                                                                                       // (파티·빛·경험치) 오른쪽, 오른쪽 무리(층·시각) 왼쪽, 보스 자리 아래, 로그·바 위, 각각 Px(SafeAreaGap) 간격.
                                                                                       // 보수적(무리 옆 빈 곳은 쓰지 않음). 지원 크기에서는 화면 가운데를 포함, 너무 작은 화면에서는 폭·높이 0(음수 아님). CameraRig가 씀
    public static IReadOnlyDictionary<string, Rect> Title(int width, int height);      // screen-title, title-logo, title-sub, title-message, btn-continue·btn-delete-save(같은 첫 칸 — 함께 보이지 않음),
                                                                                       // btn-new-run, btn-records, btn-settings, title-records(오른쪽 패널), title-footer
    public static IReadOnlyDictionary<string, Rect> Starter(int width, int height);    // screen-starter, starter-heading, starter-card-0..2·btn-starter-0..2(카드 아래쪽), btn-starter-back(왼쪽 아래),
                                                                                       // **새 런 확인 모달 modal-new-run·btn-new-run-ok·btn-new-run-cancel**(가운데 — 리뷰 016 R-1. Title에는 없음)
    public static IReadOnlyDictionary<string, Rect> Result(int width, int height);     // screen-result, result-panel(가운데 카드), result-outcome·floor·hero·time·ally·cause·seed, btn-retry, btn-title
    public static IReadOnlyDictionary<string, Rect> LogFull(int width, int height);    // 전체 로그 창: log-full(가운데 패널), btn-log-close(오른쪽 아래)
    public static int LogLineHeight(int width, int height);                            // 전체 로그의 보수적 줄 높이 = Px(24)(기준 글자 16 × 1.5 — 맑은 고딕 약 1.34em보다 큼, 리뷰 016 R-4)
    public static int Px(int reference, int width, int height);                        // 기준 길이 → 그 크기의 화면 픽셀(반올림, ≥ 1) — 이름 있는 사각형 안의 하위 항목용
}

public static class UiNames { /* … */ }          // UiItem.Name 상수(아래 "UI 항목 이름" 표와 같음). 번호 이름 함수 StarterCard/StarterName/StarterInfo/BtnStarter(i), HudMember(i),
                                                 //   HudMove(slot). 접두 상수 HudMemberPrefix "hud-member-", HudMovePrefix "hud-move-", HudButtonPrefix "hud-btn-"

public static class UiStyles                     // UiItem.Style 번호(UiSkin이 해석). 0 = 그 종류의 기본, 종류에 맞지 않는 번호 → 그 종류의 기본. **번호는 계약**(P15가 씀)
{
    public const int Default = 0;
    // Panel: Backdrop 1(불투명 전체 화면), Veil 2(보드 위 반투명), Card 3, CardEmpty 4, Modal 5(금색 테두리), Info 6(가운데 글자), Sheet 7(왼쪽 위 글자),
    //        게이지 채움 FillHp 40, FillLight 41, FillLightDim 42, FillExp 43, FillDanger 44, FillHpLow 45
    // Label: Heading 10, SubHeading 11, Subtle 12, Centered 13, BarText 14(막대 위 흰 글자), Body 15, Warning 16, Small 17,
    //        LogBody 18(전체 로그 본문: 왼쪽 아래 기준, 줄바꿈 없음, 위·아래 여백 UiLayout.LogBodyPadding — 넘치면 위의 오래된 줄이 잘림, 리뷰 016 R-4),
    //        BarTextShadow 19(BarText의 1 px 그림자 — 같은 사각형, 어두운 글자가 오른쪽·아래로 1 px, SPIRITDEPTHS-028)
    // Button: Primary 20, Move 21(기술 칸), Portrait 22, Log 23(HUD 로그), BarButton 24(아래 바 버튼: 가운데·한 줄·좌우 여백 BarButtonPadding, SPIRITDEPTHS-028)
    public const int BarButtonPadding = 4;       // BarButton 좌우 여백(픽셀)
    // Bar: BarFrame 30(어두운 바탕), BarFrameDanger 31(빛 0 — 빨간 바탕)
}

public static class UiItems                      // UiItem 생성 도우미(IUiLayer.Build 안, OnGUI 밖)
{
    public static UiItem Panel(string name, Rect r, string text, int style);
    public static UiItem Label(string name, Rect r, string text, int style);
    public static UiItem Button(string name, Rect r, string text, int style, Action onClick, bool enabled = true);
    public static UiItem Icon(string name, Rect r, string spriteKey);
    /// **게이지 관례(AD-45 ④, 리뷰 016 W-4)**: 이름 있는 Bar(frameStyle, Fill = clamp01(fill), Text 없음) → fill > 0이고 fillStyle ≠ 0이면 FillRect 위 채움 Panel(fillStyle)
    /// → text가 있으면 이름 없는 Label 둘(BarTextShadow, BarText — 이 순서). Bar를 돌려준다. 막대 글자는 흰색이고 모든 채움·바탕 색과 WCAG 대비 ≥ 4.5:1(SPIRITDEPTHS-028)
    public static UiItem AddMeter(IList<UiItem> into, string name, Rect r, float fill, int frameStyle, int fillStyle, string text);
    public static Rect FillRect(Rect r, float fill);   // **UiRoot가 채우는 안쪽 사각형** = (x + 2, y + 2, max(0, (w − 4) × clamp01(fill)), max(0, h − 4)) — 2 px는 계약 상수(UiRoot.DrawBar와 같음)
    public static void AddAll(IList<UiItem> into, List<UiItem> items);
}

public enum ScreenId { None, Title, Starter, Game, Result }   // None = 첫 ShowTitle 전(콘텐츠 오류면 계속 None — 오류 화면)

public sealed class ScreenFlow : IScreenFlow     // 화면 흐름(F-001, F-019 타이틀 부분, AD-45). Core 상태는 GameHost 공개 메서드로만(NewRun·ContinueRun·DeleteSave·SaveNow·CloseRun)
{
    public const string IncompatibleNotice, ContinueFailedNotice;   // 타이틀 안내 줄(title-message) 문구
    public ScreenFlow(AppServices services);     // null → ArgumentNullException
    public ScreenId Current { get; }
    public int Version { get; }                  // 흐름이 바뀔 때마다(화면·모달·기록 패널·안내) +1 — 레이어는 이것이 바뀔 때만 문자열을 다시 만든다
    public bool ConfirmingNewRun { get; }        // 스타터 화면의 새 런 확인 모달이 열림
    public string PendingStarterId { get; }      // 확인을 기다리는 스타터, 모달이 없으면 null
    public bool RecordsOpen { get; }             // 타이틀 기록 패널(title-records)이 열림
    public bool ContinueFailed { get; }          // 마지막 이어하기가 불러오기에 실패함(타이틀이 삭제 버튼을 보여 줌). **ShowTitle은 지우지 않는다**(스타터 화면에서 "뒤로"가
                                                 // 이어하기·포기 확인을 되살리지 않게 — 리뷰 017 R-3). 지우는 곳: OnHostAttached(런 시작·이어하기), 성공한 ContinueRun, DeleteSave
    public event Action<ScreenId> Changed;       // Current가 바뀐 뒤
    public string Notice { get; }                // 이어하기 실패 → ContinueFailedNotice, 이어할 수 없는 저장(SaveStatus == SaveSlotStatus.Incompatible) → IncompatibleNotice, 그 밖 null
    public bool CanContinue { get; }             // SaveStatus == SaveSlotStatus.Resumable && !ContinueFailed → "이어하기"
    public bool CanDeleteSave { get; }           // 저장 파일이 있고 (Incompatible || ContinueFailed) → "저장 삭제"(F-019 AC-07)
    // IScreenFlow: ShowTitle, OnHostAttached, OnRunEnded (의미는 위 IScreenFlow 주석)
    public void RequestNewRun();                 // 타이틀 "새 런" = ShowStarter() — **언제나 스타터 화면**(확인은 스타터를 고를 때)
    public bool StartRun(string starterId);      // 스타터 아님·호스트 없음 → false, 바뀌는 것 없음. SaveStatus == SaveSlotStatus.Resumable → 확인 모달(PendingStarterId) 열고 **false**.
                                                 // 그 밖 → 새 런(시드 = AppOptions.Seed ?? 시각) → AttachHost → 도착 단계 재생 → true
                                                 // **AD-55(리뷰 012 W-1, SPIRITDEPTHS-017이 구현)**: ContinueFailed가 true이면 SaveStatus가 Resumable이어도 확인 모달을
                                                 // 열지 않고 바로 새 런 → true (GameHost.NewRun이 이어할 수 없는 저장 — 디코드 실패 또는 TryResume 거부, AD-57 — 을
                                                 // 포기 기록 없이 지움, IC-14a)
    public void ConfirmNewRun(bool ok);          // ok → 고른 스타터로 GameHost.NewRun(ContinueRun이 재개할 저장 — 디코드 Ok + TryResume 통과, AD-57 — 일 때만 옛 런 포기 기록, 그다음 저장 삭제 — R-028, IC-14a) → 게임 화면. 취소 → 스타터 화면에 머묾, 저장 유지
    public void ShowStarter();                   // 스타터 화면(타이틀 "새 런"·결과 "다시 하기"). 런을 ShowTitle처럼 떠난다(SaveNow·CloseRun)
    public void ShowResult();                    // 붙은 런의 결과 화면(런 없으면 아무것도 안 함)
    public bool ContinueRun();                   // 타이틀 "이어하기": GameHost.ContinueRun → 게임 화면 + Session.Start 결과 재생 → true. 불러오기 실패 → 타이틀에 안내·삭제 버튼, false
    public void DeleteSave();                    // 타이틀 "저장 삭제": 기록 없이 지움(F-019 AC-07)
    public void ToggleRecords();                 // 타이틀 "기록": title-records 패널 열기/닫기(창이 아님 — WindowId.Records 쓰지 않음)
    public void OpenSettings();                  // 타이틀 "설정": WindowId.Settings가 등록돼 있으면 연다(P15), 아니면 아무것도 안 함
}

public sealed class LogWindow : IWindow          // 전체 로그(F-024 "L로 전체 100줄", log-full) — WindowId.Log, Order 400, IsModal true(열려 있으면 모든 입력을 먹음 — 시각이 흐르지 않음)
{                                                // 열기: L(InputMapper → WindowHost) 또는 hud-log 클릭. 닫기: Esc·L·Enter·btn-log-close. ↑W·Num8 / ↓S·Num2 한 줄, 휠 3줄
    public const string TitleText, CloseText, HintText;
    public LogWindow(AppServices services);
    public int Scroll { get; }                   // 아래로 숨긴 줄 수(0 = 최신이 맨 아래)
    public int PageLines { get; }                // 본문에 들어가는 줄 수(보수적 줄 높이 UiLayout.LogLineHeight)
    public int ShownLines { get; }
    public void ScrollBy(int lines);             // + 오래된 쪽, − 최신 쪽, 로그 범위로 자름
    // Visible = IsOpen && 세션 있음. 본문은 UiStyles.LogBody Label 하나(최신 줄이 잘리지 않음, 리뷰 016 R-4). 긴 줄은 오른쪽이 잘린다(리뷰 016 W-8 — 받아들인 절충)
}

public sealed class IconResolver                 // UiRoot.IconSource 구현: SpriteBank 그림, 없으면 SpriteBank.Placeholder(16, 색, 첫 글자) — 생물은 속성 색, 속성 아이콘은 그 속성,
{                                                //   상태 아이콘은 IconColorHex, 그 밖 회색. 특정 그림 데이터에 기대지 않음
    public const string CreaturePrefix = "creature_", ElementPrefix = "icon_element_", StatusPrefix = "icon_status_", ItemPrefix = "item_";
    public const int PlaceholderSize = 16;
    public IconResolver(SpriteBank bank, Func<ContentDb> content);   // bank null → ArgumentNullException
    public Sprite Resolve(string key);           // null → null, 모르는 Id에도 던지지 않음
    public void PlaceholderLook(string key, out Color32 fill, out char letter);   // 순수(시험)
}
// 그 밖의 P14 공개 타입은 구현 재량(계약 아님 — 이름·문구가 바뀔 수 있음): 레이어 TitleScreen·StarterScreen·GameScreen·ResultScreen·HudLayer, 문구·계산 HudTexts·ScreenTexts,
// 색 UiPalette, 스킨 UiSkin(IUiSkin 구현 — TextureCount·StyleCount·Releases·TextureNamed는 시험용). ScreenPoses는 internal(ShotPose.Prepare 전용, CODING_CONVENTION §1.2).
// **P14 동작(계약, SPIRITDEPTHS-047)**: HUD 기술 버튼 = 조준 시작 또는 사용(AD-64), 타이틀·스타터 버튼은 모달 창 아래에서 꺼짐(AD-65) — 아래 메모.

namespace SpiritDepths.Runtime.UI        // P15 (UI/Windows·UI/Cursor·UI/Info·UI/Menus) — SPIRITDEPTHS-017 코드에서 옮김(계약 동기화 9, AD-60)
// 설치 Scripts/UI/Windows/WindowsInstall.cs AppWiring.InstallWindows: MarkInstalled("windows") → new WindowContext(s) → 창 10개 Register(Bag, ItemMenu, Party,
//   ReleaseConfirm, ItemChoice, LearnChoice, EscMenu, Settings, Info, Cursor — Log는 P14) → 층 3개 Ui.Register(InfoTooltipLayer, GuideToastLayer, BossBarLayer)
//   → ScreenFlow.Changed마다 ctx.CloseAll() + Toast.Clear() → internal WindowPoses.Register(s, ctx)(장면 "bag"·"info", 시드 1, 장면마다 먼저 CloseAll)
//   → AppOptions.AutoUpdate면 Settings.ApplySavedFullscreen()(시험은 스스로 프레임을 돌리므로 하지 않음)

public sealed class WindowContext                // P15 창·층이 나눠 쓰는 것. 만드는 곳은 InstallWindows 하나(시험은 창의 Context로 얻음)
{
    public WindowContext(AppServices services);  // null → ArgumentNullException. Clock 기본 = () => Time.unscaledTime
    public AppServices S { get; }
    public ScreenFlow Flow { get; }              // S.Screens as ScreenFlow. 화면 미설치 → null(그때는 세션이 있으면 게임 화면으로 봄)
    public Func<float> Clock { get; set; }       // UI 타이머 초(알림 6초·보스 페이즈 깜빡임·툴팁 0.5초) — 표시 전용, 규칙 입력 아님. 시험이 가짜 시계를 넣는다(AD-60 ④)
    public float Now { get; }                    // Clock(), Clock null → 0
    public GameHost Host { get; }  public GameSession Session { get; }  public World World { get; }   // 없으면 null
    public bool OnGameScreen { get; }            // 콘텐츠 오류 없음 && 세션 있음 && (Flow null || Flow.Current == Game)
    public bool CanCommand { get; }              // OnGameScreen && InputMapper.AcceptsGameInput(Session.State)
    public bool AwaitingCommand { get; }         // CanCommand && Session.State == AwaitingCommand
    public BagWindow Bag { get; }  public ItemMenuWindow ItemMenu { get; }  public PartyWindow Party { get; }  public ReleaseConfirmWindow Release { get; }
    public EscMenuWindow EscMenu { get; }  public SettingsWindow Settings { get; }  public InfoPanel Info { get; }  public CursorWindow Cursor { get; }
    public ItemChoiceWindow ItemChoice { get; }  public LearnChoiceWindow LearnChoice { get; }                         // 창 참조 — setter는 internal(설치만)
    public InfoTooltipLayer Tooltip { get; }  public GuideToastLayer Toast { get; }  public BossBarLayer BossBar { get; }
    public IReadOnlyList<IWindow> Windows { get; }   // P15 창, 등록 순
    public StepResult Submit(Command c);         // 창 버튼·키의 유일한 명령 길(HUD와 같음): Player.FinishAll → AutoActive면 StopAuto + 그 결과 재생 후 null
                                                 // → 아니면 GameHost.Submit → 재생 → 그 단계(거부도). c null·!CanCommand → null(보내지 않음)
    public bool CoveredAbove(IWindow me);        // me보다 Order가 높은 열린·보이는 P15 창 또는 열린 Log 창이 있음 → me의 버튼은 모두 Enabled = false(리뷰 016 R-3)
    public void CloseAll();                      // 모든 P15 창 Close() + Cursor?.Cancel(). 커서 고르기는 Close()가 이미 끝내므로(AD-60 ①) Cancel()은 안전장치로 남긴 것. 화면 전환·"저장하고 타이틀로"
}
public abstract class WindowBase : IWindow       // P15 창 공통: 열림 표시, 바뀐 것만 다시 만드는 항목 캐시, CoveredAbove 게이팅. IsModal 기본 true, Visible 기본 IsOpen && 콘텐츠 정상
{
    public WindowContext Context { get; }
    public int Rebuilds { get; }                 // 항목을 다시 만든 횟수(시험 — "문자열은 상태가 바뀔 때만")
    protected bool Opened { get; set; }          // 열림 표시: Open()이 켜고(CanOpen일 때), Close()는 켜져 있을 때만 끄고 OnClose()를 부름(꺼져 있으면 아무 일 없음).
                                                 //   IsOpen 기본값 = Opened. setter도 protected — 하위 클래스가 Open/Close 밖에서 열림 상태를 시작·끝낼 때 쓴다(지금은 CursorWindow만)
}

// ---- 창 (WindowId → 클래스). Order·모달 여부는 계약(아래 "층 순서") ----
public sealed class BagWindow : WindowBase       // Bag, 300, 모달. win-bag, bag-slot-0..15(버튼), bag-detail, bag-hint. 아이콘 = 이름 없는 Icon — AD-62
{ public const string PanelName, DetailName, HintName;  public static string SlotName(int i);  public int Selected { get; }  public void OpenMenu(int slot); }
public sealed class ItemMenuWindow : WindowBase  // ItemMenu, 400, 모달. win-item-menu, item-menu-1..n, item-menu-hint. 매듭은 같은 창의 "달기" 쪽(WearPage)
{ public const string PanelName, HintName;  public static string RowName(int number);  public int Slot { get; }  public bool WearPage { get; }
  public IReadOnlyList<ItemAction> Entries { get; }  public IReadOnlyList<string> Labels { get; }  public void Back();  public void Choose(int number); }
public sealed class PartyWindow : WindowBase     // Party, 300, 모달. win-party, party-member-0..2, btn-party-follow·-fight·-hold·-focus·-info·-unequip·-release, party-hint
{ public const string PanelName, BtnFollow, BtnFight, BtnHold, BtnFocus, BtnInfo, BtnUnequip, BtnRelease, HintName;  public static string MemberName(int i);
  public int MemberId { get; }  public void SetMode(PartyMode mode);  public void StartFocus();  public void SelectMember(int index);  public void ShowList();
  public void InfoOfMember();  public void Unequip();  public void AskRelease(); }
public sealed class ReleaseConfirmWindow : WindowBase   // ReleaseConfirm, 450, 모달. modal-release, btn-release-ok, btn-release-cancel
{ public const string PanelName, BtnOk, BtnCancel;  public int AllyId { get; }  public bool FocusOnOk { get; }  public void Confirm();  public void Cancel(); }
public sealed class ItemChoiceWindow : WindowBase       // ItemChoice, 450, 모달. **IsOpen = Pending != null**(세션의 AwaitingItemChoice를 따름). modal-item-choice, choice-1..n, choice-hint
{ public const string PanelName, HintName;  public static string RowName(int number);  public ItemChoice Pending { get; }  public bool MustChooseShown { get; }
  public void Choose(int number);  public static string CandidateText(World w, ChoiceRef c);  public static string TitleOf(World w, ItemChoice p); }
public sealed class LearnChoiceWindow : WindowBase      // LearnChoice, 450, 모달. **IsOpen = Pending != null**(AwaitingLearnChoice). modal-learn, learn-1..3, learn-skip, learn-hint
{ public const string PanelName, BtnSkip, HintName;  public static string RowName(int slot);  public LearnRequest Pending { get; }  public bool MustChooseShown { get; }
  public void Choose(int slotOrSkip);  public static string MoveLine(ContentDb db, string moveId); }
public sealed class EscMenuWindow : WindowBase   // EscMenu, 400, 모달. menu-esc, btn-esc-continue·-settings·-title·-quit. 선택 대기 중에는 열리지 않음(F-026)
{ public const string PanelName, BtnContinue, BtnSettings, BtnTitle, BtnQuit;  public Action QuitAction { get; set; } /* 기본 Application.Quit, 시험이 바꿈 */
  public static IReadOnlyList<string> Labels { get; }  public void Choose(int number); }   // "저장하고 타이틀로" = Screens.ShowTitle()만(AD-45 ②)
public sealed class SettingsWindow : WindowBase  // Settings, 450, 모달, 세션 없이도 열림(타이틀). win-settings, btn-set-bgm-down·-up, -sfx-down·-up, -speed, -fullscreen,
{                                                //   -guides, -guides-reset, -close, settings-hint
    public const string PanelName, BtnBgmDown, BtnBgmUp, BtnSfxDown, BtnSfxUp, BtnSpeed, BtnFullscreen, BtnGuides, BtnGuidesReset, BtnClose, HintName;
    public const int VolumeStep = 10, RowCount = 7;
    public Action<bool> FullscreenApplier { get; set; }   // 기본 Screen.fullScreen = value. 시험이 바꿈. null 아님
    public int Selected { get; }                 // 0..6
    public void Adjust(int row, int dir);        // ←/→: 음량 ∓/± 10, 토글은 Press와 같음(초기화·닫기는 하지 않음)
    public void Press(int row);                  // Enter·클릭
    public void Apply(Settings next);            // GameHost.UpdateSettings(저장) → Sound.SetVolumes·Player.MoveSeconds 즉시 적용 → 전체 화면은 값이 바뀌었을 때만 FullscreenApplier
    public bool ApplySavedFullscreen();          // 저장된 프로필이 있을 때만 그 전체 화면 값을 한 번 적용(첫 실행은 Unity 값 유지). 적용했으면 true. 설치가 AutoUpdate일 때 부름
}
public sealed class InfoPanel : WindowBase       // Info, 300, **모달 아님**. panel-info. 열기: 오른쪽 클릭(arg = 칸 Pos)·X 커서 Enter. InfoQuery.Inspect 결과만 그림
{
    public const string PanelName;
    public const string CountUnknown = "개수 모름";   // 기억 칸 더미 Count 0의 표시(IC-15). (계획의 UnknownCell 상수는 없음 — Unknown 칸은 Inspect의 TerrainName만)
    public Pos Cell { get; }  public CellInfo Shown { get; }  public string Text { get; }
    public static string Describe(World w, CellInfo info);   // F-020 줄(순수)
    public static string AiName(WildAiState s);  public static string MatchupName(Matchup m);
}
public enum CursorMode { None, Aim, Throw, Ribbon, Info, Focus }   // **UnityEngine.CursorMode와 이름이 같다** — UnityEngine을 쓰는 다른 네임스페이스 파일은 별칭 필수(CODING_CONVENTION §3)
public sealed class CursorWindow : WindowBase    // Cursor, 350. cursor-hint(Panel, 옆 열 — AD-61). **상시 청취자(AD-60 ①)**
{
    public const string HintName = "cursor-hint";
    public CursorMode Mode { get; }
    // IsOpen => Ctx.AwaitingCommand(명령 대기면 언제나 — 그래서 WindowHost.AnyOpen은 플레이 중 늘 true), IsModal => Mode != None, Visible => Mode != None && AwaitingCommand.
    // Open(WindowId.Cursor) = X 키 정보 커서(Info 모드). **고르기 시작(X·키 1~3·HUD 기술 버튼·BeginAim·BeginThrow·BeginRibbon·BeginFocus)마다 Opened = true,
    //   Cancel()이 Opened = false**(리뷰 046 W2-1 최종 규칙, 047). 그래서 Close()(= WindowHost.Close(WindowId.Cursor)) = 지금 고르기의 Cancel() — 무엇으로 시작했든,
    //   앞의 입력 이력과 상관없이 같다. 고르기가 없으면(Mode None) 아무 일도 없다. Cancel()·WindowContext.CloseAll()도 같은 끝. 어느 쪽이든 IsOpen은 그대로(= 명령 대기, 상시 청취자)
    public int Slot { get; }                     // Aim: 기술 칸 1..3, Throw·Ribbon: 가방 칸, 그 밖 −1
    public Pos Cell { get; }  public bool Valid { get; }  public IReadOnlyList<Pos> Candidates { get; }   // Tab 순서([0] = 기본)
    public IReadOnlyList<Pos> Path { get; }      // Aim 탄·광선: 파티가 아는 직선(IC-15 KnownLine), Throw: ThrowPath, 그 밖 빈 목록
    public Pos Landing { get; }                  // Throw 떨어지는 칸
    public IReadOnlyList<Pos> Area { get; }      // Aim 퍼짐: MoveShapes.Area(주인공, null), Throw 이슬: 떨어지는 칸 둘레 3×3(종류 무관 — 누출 없음)
    public string Message { get; }               // 빨간 줄(거부 사유·"맞힐 수 있는 대상이 없어요"), 없으면 null
    public int MarksShown { get; }               // 보드 표시 수(시험)
    public bool BeginAim(int slot);              // 조준이 필요한 기술(NeedsAim)이고 명령 대기면 Aim 시작 → true, 아니면 아무것도 안 바뀌고 false. **HUD 기술 버튼도 이것을 부른다(AD-64)**
    public void BeginThrow(int bagSlot);  public void BeginRibbon(int bagSlot);  public void BeginFocus();   // 행동 메뉴·파티 창이 부름. 빈 칸·명령 대기 아님 → 아무것도 안 함
    public static bool NeedsAim(World w, int slot);   // 주인공의 그 칸 기술이 있고, 재사용 대기 중이 아니고, 모양이 Self·Summon이 아님(근접·탄·광선·아군·퍼짐)
    public void Cancel();                        // 명령 없이 끝(시각 불변), Opened = false. 고르기 없음 → 아무 일 없음
    public void NextCandidate();                 // Tab(순환)
    public void MoveTo(Pos cell);                // 지도 안으로 자르고 유효·미리보기 다시 계산
    public void Confirm();                       // Enter·같은 숫자 키·왼쪽 클릭: Aim → UseMove(slot, cell)(퍼짐은 UseMove(slot)), Throw → Throw(slot, cell), Ribbon → UseItem(slot, 그 칸 야생),
                                                 //   Info → 정보 패널, Focus → Focus(야생). 받아들여지면 끝, 거부되면 사유와 함께 남음
    public string HintText(World w);
    public static List<Pos> BurstArea(World w, Creature hero, MoveDef burst);   // = MoveShapes.Area(w, hero, burst, null) 복사
}
public sealed class CursorMarks { /* 보드 위 커서·경로·범위 표시(SpriteRenderer) — 구현 재량, CursorWindow만 씀 */ }

// ---- 층(IUiLayer) ----
public sealed class InfoTooltipLayer : IUiLayer  // 320. tooltip-info(Label 둘 — 글자 + 그림자, 보드 입력을 막지 않음). 게임 화면 && 모달 없음일 때
{
    public const string Name = "tooltip-info";  public const float Delay = 0.5f;   // 같은 칸에 0.5초 → "이름  HP n/m"(파티가 보는 생물만, F-020 AC-05)
    public Func<Pos?> HoverSource { get; set; }  // 이번 프레임 마우스 아래 보드 칸. 기본 = AutoUpdate일 때 InputReader.Read(app).HoverCell(읽기 전용 두 번째 읽기), 아니면 null.
                                                 //   시험이 넣는다(AD-60 ④). null을 넣지 않는다
    public string Shown { get; }                 // 보이는 툴팁 글자, 없으면 null
}
public sealed class GuideToastLayer : IUiLayer   // 500. toast-guide(Panel, 옆 열 — AD-61). 게임 화면 && 대기열 있음. 입력을 받지 않음
{
    public const string Name = "toast-guide";  public const float Seconds = 6f;
    public IReadOnlyList<string> Queue { get; }  public string Current { get; }   // 가이드 Id, 보이는 것이 먼저
    public void OnStepPlayed(StepResult r);      // AppServices.StepPlayed에 연결: 단계의 GuideTriggered를 Id 순으로 대기열에(중복 없음)
    public void Clear();                         // 런을 떠날 때(화면 전환)
    public string TextOf(string id);             // guides.json 문구, 없으면 id
}
public sealed class BossBarLayer : IUiLayer      // 210. hud-boss(UiItems.AddMeter, UiLayout.Hud의 hud-boss 사각형). 062가 P-28 몸체로 바꿈 — 페이즈 글 라벨 `hud-boss-phase`·`PhaseName`은
{                                                //   없어졌다(P-22 2페이즈 배너가 대신). 062 표면은 IC-21n, 보이는 HP 규칙(068)은 IC-21i "보스 바"
    public const string Name = "hud-boss";  public const float FlashSeconds = 1.2f;   // + BlinkSeconds·RevealSeconds·ShakeSeconds·ShakeStep(062)
    public bool Flashing { get; }
    public static Creature Boss(World w);        // 지금 층의 살아 있는 깬 보스(생성 순 첫째), 없으면 null
}

// ---- 도우미 (공개, 시험이 씀) ----
public enum ItemActionKind { Command, ThrowCursor, RibbonCursor, WearList }
public sealed class ItemAction { public string Label { get; }  public ItemActionKind Kind { get; }  public Command Command { get; }  public bool Enabled { get; }  public string Reason { get; }  public int MemberId { get; } }
public static class ItemActions                  // F-026 행동 메뉴 표(순수)
{ public static IReadOnlyList<ItemAction> For(World w, int slot);  public static IReadOnlyList<ItemAction> WearOptions(World w, int slot);  public static string Note(World w, int slot); }
public static class ItemIcons { public static string Key(World w, string itemId); }   // 가방 아이콘 SpriteKey(CONTENT §14 — 실제 종류에 기대지 않음). AD-62 뒤에는 UiItem.Sprite를 못 얻을 때의 대체 키
public static class WindowLayout                 // 순수 배치(UiLayout 위): List(w, h, rows, descLines, refWidth = 560) → ListRects, Bag(w, h) → BagRects(BagColumns 4),
{                                                //   Info, SideColumn, Toast, CursorHint, BossPhase(w, h) → Rect, SplitTwo(row, gapPx, out left, out right), Px
    public static Rect SideColumn(int width, int height);   // [067이 뜻을 바꿈 — 계약 동기화 14] = UiLayout.Hud(w, h)[UiNames.HudGuide]: P-60 가이드 알림·커서 안내 열 (4, 28, 200, H − 134 − 9n) up(n = 로그 줄 수),
                                                     //   클릭 넘김(F-021 AC-07)(`WindowLayout.cs:131-135`). 옛 뜻(경험치 막대 아래 ~ HUD 로그 위, 파티 패널 폭 — AD-61)은 기록
    public static Rect Toast(int width, int height);        // [067부터, 계약 동기화 15 — 리뷰 086 W2-1] col = UiLayout.HudUp(w, h)[HudGuide](up 단위)일 때
                                                     //   (col.x, col.y, col.w, min(60, col.h / 2)) up × U — 열 위쪽, 높이 ≤ 60 up이고 열의 절반 이하(`WindowLayout.cs:137-143`)
    public static Rect CursorHint(int width, int height);   // [067부터, 계약 동기화 15] 알림 칸 아래: top = col.y + min(60, col.h / 2) + 4 up,
                                                     //   높이 = min(60, max(0, col.y + col.h − top)) up, 폭 = col.w(`WindowLayout.cs:145-152`). 옛 "≤ Px(150)"·"≤ Px(130)"은 기록
}
public static class WindowTexts { /* 창 문구 상수·조사 도우미(ItemName = Session Texts.ItemName) — 구현 재량 */ }
```

- **설정 적용(리뷰 014 contract-06)**: `GameApp`의 설정 적용은 private이고 Boot·`AttachHost`에서만 돈다. P15 설정 창은 `GameHost.UpdateSettings(new Settings(…))`로 저장한 뒤 **스스로** 적용한다: `Services.Sound.SetVolumes(bgm, sfx)`, `Services.Player.MoveSeconds = fast ? EventPlayer.FastMoveSeconds : EventPlayer.NormalMoveSeconds`, 전체 화면 `Screen.fullScreen = full`. **P15 구현(SPIRITDEPTHS-017)**: `SettingsWindow.Apply`가 저장 뒤 음량·이동 연출을 바로 적용하고 전체 화면은 값이 바뀌었을 때만 `FullscreenApplier`(기본 `Screen.fullScreen`)로, 시작 때 저장된 전체 화면 값은 `SettingsWindow.ApplySavedFullscreen()`이 한 번(설치, `AutoUpdate`일 때만 — 저장된 프로필이 없으면 Unity 값 유지). 공개 `GameApp.ApplySettings()`는 만들지 않았다(P12 변경 없음).
- **정보 패널·커서(P15, IC-15 — QA 013 O-2, 리뷰 013 W-7)**: 패널은 `InfoQuery.Inspect` 결과만 그린다(Core 상태를 직접 읽어 더 보여 주지 않음 — 정보 누출 방지가 Query 안에 있음). **`ItemInfo.ItemId`는 미확인 종류에도 실제 Id이므로 화면 글자로 내지 않는다** — 이름은 `DisplayName`, 설명은 `Description`, 미확인 아이콘은 배정 색·무늬(R-023). 기억 칸의 `ItemInfo.Count` 0은 "개수 모름"으로 그리고(0개가 아님), Unknown 칸의 `Tile`(Wall)은 자리 표시이므로 지형 그림에 쓰지 않는다. 조준 커서는 `Targeting.ForMove`·`ForThrow`·`ForRibbon`의 `Ordered`/`Fallback`/`AreaOnly`를, 던지기 미리보기는 `ThrowPath`를 그대로 쓴다 — 미리보기·후보는 실제 결과와 다를 수 있다(IC-15, 보이지 않는 생물·본 적 없는 칸).
- **화면 미설치 임시 레이어**(P12, internal): `screen-game`(층·지역·시각·HP·빛 한 줄 + 로그 4줄 + 키 안내, Order 100 — `Screens == null`이고 런이 있을 때만), `screen-error`(Order 900 — 콘텐츠 오류 첫 12개). P14 화면이 들어오면 `screen-game`은 P14가 만든다(같은 이름).
- **PlayMode 시험 규칙(리뷰 002 M-12)**: 앱은 `GameApp.Boot(AppOptions.ForTests(store))`로 만들고 `TearDown`에서 `GameApp.Shutdown()`(W2-03 — `using System; using UnityEngine;` 파일에서 맨 `Object`는 CS0104이므로 직접 파괴하지 않음). 진행은 `ProcessFrame(frame, dt)`(키 없는 프레임은 `InputFrame.Empty`)·`EventPlayer.FinishAll()`. `Boot`·`AttachHost`·`Ui.Click` 뒤에는 이미 `Ui.Refresh()`가 불렸으므로 바로 `Find`할 수 있다(W2-04). 그 밖의 경로(직접 `Host.Submit` 등)로 상태를 바꿨으면 `ProcessFrame(InputFrame.Empty, 0f)` 한 번 뒤에 단언한다. 저장 상태가 필요한 AC(이어하기 버튼, 이어할 수 없는 저장 F-019 AC-06·07)는 `MemorySaveStore`에 `WriteRun(…)`으로 미리 넣고 `Boot`. 런 상태가 필요한 AC(결과 화면, 가방, 보스 막대)는 `ScenarioBuilder`(Core `Testing`, 공개) → `GameHost.Attach(session, store)` → `AttachHost`. 화면 상태 단언은 `Services.Ui.Find(name)`·`Click(name)`·`Text`, 규칙 상태 단언은 `World`. 실제 `persistentDataPath`를 쓰는 시험 금지(`FileSaveStore` 시험은 임시 폴더).
- **HUD 배치 시험(F-024 AC-02, M-13)**: `UiLayout.Hud(w, h)`를 (1920, 1080), (1280, 720), (1024, 720), (1280, 800), (1024, 768)에서 불러 ① 모든 사각형이 `[0, w] × [0, h]` 안, ② `ParentOf`가 null인 항목끼리 겹침 없음, ③ 자식은 부모 안. `UiRoot`의 HUD 레이어는 반드시 이 함수의 사각형을 그대로 쓴다(리뷰가 코드로 확인).
- **이벤트 → 효과음 ID**(P12 `SoundBoard.SfxFor` — 이 표의 유일한 구현, P13 데이터 = `MediaValidator.RequiredSounds`): 주인공 `CreatureMoved(Step)` → `sfx_move`, `AttackResolved` 명중 → `sfx_hit`(Effectiveness ≥ 150 → `sfx_hit_strong`), 빗나감 → `sfx_miss`, `CommandRejected` → `sfx_reject`, `LeveledUp` → `sfx_level_up`, `Evolved` → `sfx_evolve`, `RecruitAttempted` 성공/실패 → `sfx_recruit_ok`/`sfx_recruit_fail`, `ItemPickedUp`·`ItemUsed` → `sfx_item`, `FloorEntered` → `sfx_stairs`. 배경음: 지역 `MusicId`(`bgm_moss`·`bgm_kiln`), 보스 층 `bgm_boss`. 한 단계에서 같은 효과음은 한 번(F-024 AC-07).
- **UI 항목 이름**(`UiItem.Name`, PlayMode 시험이 `Services.Ui.Find(name)`으로 찾음 — P14 상수는 `UiNames`):
  - 화면: `screen-title`, `screen-starter`, `screen-game`(P14 게임 화면에서는 클릭을 통과시키는 빈 전체 화면 Label), `screen-result`, `screen-error`(P12).
  - 타이틀(P14): `title-logo`, `title-sub`, `title-message`(이어할 수 없는 저장·이어하기 실패 안내 한 줄), 버튼 `btn-continue`(이어할 수 있는 저장) 또는 `btn-delete-save`(같은 칸), `btn-new-run`, `btn-records`(기록 패널 열기/닫기), `btn-settings`(설정 창이 등록됐을 때만 켜짐), 패널 `title-records`(프로필 요약 + 최근 10런 — 창이 아님), `title-footer`.
  - 스타터 선택(P14): `starter-heading`, `starter-card-0..2`, `starter-name-0..2`, `starter-info-0..2`, `btn-starter-0..2`(`ContentDb.Starters` 순), `btn-starter-back`; **새 런 확인 모달은 스타터 화면 소유**: `modal-new-run`, `btn-new-run-ok`, `btn-new-run-cancel`(모달이 열려 있으면 그 아래 버튼은 꺼짐). 흐름은 AD-45 ①: `btn-new-run` → `screen-starter`(모달 없음) → `btn-starter-i` → (`SaveStatus == SaveSlotStatus.Resumable`이면) `modal-new-run`.
  - HUD: `hud-party`, `hud-member-0..2`, `hud-light`, `hud-exp`, `hud-floor`, `hud-time`, `hud-bar`(아래 줄: `hud-moves`·`hud-mode`·`hud-btn-*`를 담음), `hud-moves`, `hud-move-1..3`, `hud-mode`, `hud-btn-wait`·`hud-btn-rest`·`hud-btn-search`(Core 명령)·`hud-btn-bag`·`hud-btn-menu`(P15 창 — 등록 전에는 꺼짐), `hud-log`(클릭 → 전체 로그), `hud-boss`(P15가 그림 — P14는 사각형만 예약).
  - 결과: `screen-result` 위 `result-panel`(카드), `result-outcome`, `result-floor`, `result-hero`, `result-time`, `result-ally`, `result-cause`, `result-seed`, `btn-retry`, `btn-title`.
  - 전체 로그(P14 `LogWindow`): `log-full`, `btn-log-close`.
  - 창(P15): `win-bag`, `bag-slot-0..15`, `bag-detail`, `bag-hint`, `win-item-menu`, `item-menu-1..n`, `item-menu-hint`, `win-party`, `party-member-0..2`, `btn-party-follow`·`-fight`·`-hold`·`-focus`·`-info`·`-unequip`·`-release`, `party-hint`, `modal-item-choice`, `choice-1..n`, `choice-hint`, `modal-learn`, `learn-1..3`, `learn-skip`, `learn-hint`, `modal-release`, `btn-release-ok`, `btn-release-cancel`, `menu-esc`, `btn-esc-continue`·`-settings`·`-title`·`-quit`, `win-settings`, `btn-set-bgm-down`·`-bgm-up`·`-sfx-down`·`-sfx-up`·`-speed`·`-fullscreen`·`-guides`·`-guides-reset`·`-close`, `settings-hint`, `panel-info`, `cursor-hint`, `tooltip-info`, `toast-guide`, `hud-boss`(막대 — P14 예약 사각형), `hud-boss-phase`(리뷰 017 계약 3 — 017이 계획 밖에 더한 이름도 이제 계약. 상수는 각 창 클래스의 `const`).
- **모달 아래 HUD(리뷰 016 R-3, AD-45 ⑤)**: `WindowHost.AnyModalOpen`이면 HUD 버튼(기술·아래 바·초상화·`hud-log`)은 모두 `Enabled = false`이고 HUD 명령도 보내지 않는다 — IMGUI는 그리기 순서상 먼저 그린 버튼(HUD 200)에 클릭을 주기 때문. P15 모달도 이 규칙에 기댄다. 런이 끝났거나 게임 화면이 아니면 HUD 명령은 무시(AD-41). **같은 규칙을 타이틀·스타터 화면 버튼에도 적용한다(AD-65, 047)**, HUD 기술 버튼은 조준이 필요하면 커서를 연다(AD-64, 047) — 아래 "P15 계약 메모".
- **게이지(AD-45 ④)**: HUD 빛·경험치·HP와 P15 보스 막대는 `UiItems.AddMeter`로 만든다(`Bar.Text`를 쓰지 않음 — `UiRoot`는 그것을 스킨 없이 그림). `IUiSkin`은 넓히지 않는다.
- **가짜 저장(리뷰 016 계약 8)**: P10 전에는 붙인 호스트에 가짜 `IRunPersistence`를 쓴 PlayMode 시험을 받아들였다. P10 뒤 F-019 시험(P15)은 실제 `MemorySaveStore.WriteRun` + `Boot`를 쓴다.
- **ShotTour 장면 이름**: `board`(P12 임시 진입 1층), `title`·`starter`·`game`·`result`(P14), `bag`·`info`(P15). 결과 장면은 `ScenarioBuilder`로 끝낸 런을 `AttachHost`로 붙인다(시드·구성 고정).
- 키 표는 F-024 그대로(`InputMapper`, 키 이름은 `GameKey`). Enter는 게임 화면에서 계단 위면 `Descend`, 창·커서가 열려 있으면 그 창이 먼저 먹는다. PlayMode 입력 시험(F-024 AC-01·07, F-022 AC-06, F-009 AC-15)은 `ProcessFrame(InputFrame.Key(GameKey.X), dt)`·`InputFrame.Click(cell)`로 넣는다.
- **`BoardInputTests.F024_WindowKeysAreNotCommands`(P14, 리뷰 017 W-8)**: P15가 설치되면(언제나) `Assert.Ignore`로 끝난다 — 같은 동작을 P15 `KeyTests`가 시험하므로 받아들인다. CI 보고의 Ignored 1건은 실패가 아니다.

#### P15 계약 메모 (계약 동기화 9, SPIRITDEPTHS-046)

- **층 순서(AD-60 ②)** — 띠(100·200·300·400·500·900) 사이 값도 계약이다(겹쳐 그리는 순서와 `CoveredAbove` 게이팅이 이것에 기댐):

  | Order | 층 | 모달 | 비고 |
  |---|---|---|---|
  | 100 | P14 화면(타이틀·스타터·게임·결과) | — | |
  | 150 | `FloatingWordLayer`(060, 계약 동기화 12) | — | 보드 위 떠오르는 낱말(IMGUI, P-13) — 화면 위, HUD 아래 |
  | 200 | P14 `HudLayer` | — | |
  | 210 | P15 `BossBarLayer` | — | HUD 위, 창 아래(`hud-boss` 사각형은 P14 예약) |
  | 300 | `BagWindow`·`PartyWindow`·`InfoPanel` | 정보 패널만 아님 | |
  | 320 | `InfoTooltipLayer` | — | 모달이 열리면 숨음 |
  | 350 | `CursorWindow` | 고르는 중만 | 창 위·메뉴 아래 |
  | 360 | `SkillInfoWindow`(067, 계약 동기화 14) | 아님 | 정보 패널·상시 커서(350) 위 — 3e에서 명령보다 먼저 입력을 받음(IC-21h) |
  | 400 | `ItemMenuWindow`·`EscMenuWindow`·P14 `LogWindow` | 예 | |
  | 450 | `SettingsWindow`·`ItemChoiceWindow`·`LearnChoiceWindow`·`ReleaseConfirmWindow` | 예 | Esc 메뉴 위의 설정, 행동 메뉴 위의 확인 |
  | 460 | `KeyBindWindow`(067, 계약 동기화 12) | 예 | 설정 위 |
  | 500 | `GuideToastLayer` | — | 입력을 받지 않음 |
  | 600 | `Banner`(062, 계약 동기화 12) | — | 무대 배너(`BlocksInput`)는 IC-21d 3a |
  | 700 | `ScreenFlash`(060, 계약 동기화 12) | — | P-12 화면 번쩍임 덮개 |
  | 890 | `ScreenFader`(058, 계약 동기화 12) | — | 모든 화면 전환(P-01) |
  | 895 | `TransitionDirector`(062 — `LayerOrder`, 계약 동기화 14) | — | 층 카드·패배·승리 무대 덮개(페이더 위 — IC-21i) |
  | 900 | P12 오류 화면 | — | |
  | 950 | `TooltipLayer`(067 — P-53, 계약 동기화 14) | — | 모든 층 위. 그 프레임에 아래 층들이 만든 항목에서 위부터 마우스 아래의 첫 항목을 고른다(`TooltipLayer.TargetAt`). 오류 화면(900)은 툴팁 없는 화면 전체 Panel 하나라 그것이 대상이 되어 **오류 화면 위에는 툴팁이 나오지 않는다**(`ErrorScreenLayer.cs:30-39`, `TooltipLayer.cs:154-165`). 900 위에 툴팁이 있는 항목을 내는 층은 없다 |

- **커서 = 상시 청취자(AD-60 ①, 리뷰 017 계약 1)**: `CursorWindow.IsOpen`은 `WindowContext.AwaitingCommand`(게임 화면 + 명령 대기)이고, 고르지 않을 때는 모달도 아니고 보이지도 않는다. 프레임 순서 3단계(`Windows.HandleInput`)에서 다른 모달이 없으면 **조준이 필요한 기술 키 1~3**(`NeedsAim`)을 먹어 조준을 시작한다 — `InputMapper.Map`보다 먼저(F-022 "1 → 조준, 1 다시 → 사용"). 자신·소환 기술, 빈 칸, 재사용 대기 중인 기술 키는 먹지 않으므로 매퍼가 `UseMove(slot)`을 보낸다(자신 → 바로 사용, 나머지 → 사유와 함께 거부). 결과: ① `WindowHost.AnyOpen`은 플레이 중 늘 true — 게이팅에는 `AnyModalOpen`을 쓴다. ② `WindowHost.Close(WindowId.Cursor)`는 지금 고르기의 `Cancel()`이다 — X 키·키 1~3·HUD 기술 버튼·`BeginAim/Throw/Ribbon/Focus` 중 무엇으로 시작했든 같다(고르기가 시작될 때마다 `WindowBase.Opened`가 켜지고 `Cancel()`이 끈다 — 리뷰 046 W2-1, 047). 고르기가 없으면 아무 효과가 없다. `CursorWindow.Cancel()`·`WindowContext.CloseAll()`(창 `Close()` + 안전장치 `Cursor?.Cancel()`)도 같은 끝이다. 어느 것도 IsOpen은 바꾸지 않는다(상시 청취자). ③ 이것이 "매핑 전 고리"의 승인된 모양이다 — `InputMapper`·`GameApp`에 새 훅을 만들지 않는다. 런 끝·선택 대기·Travel/Rest 중에는 IsOpen이 false라 커서는 입력 순서에서 빠진다.
- **호버·시계(AD-60 ④, 리뷰 017 계약 5)**: UI 틱 계약을 새로 만들지 않는다. 시간이 필요한 P15 표시(알림 6초, 보스 페이즈 깜빡임 1.2초, 툴팁 0.5초)는 `WindowContext.Clock`(기본 `Time.unscaledTime`, 표시 전용 — 규칙 입력이 아님)을 읽고, 툴팁의 마우스 칸은 `InfoTooltipLayer.HoverSource`(기본: 앱이 스스로 돌 때 `InputReader.Read(app).HoverCell` — Input을 읽는 곳은 여전히 `InputReader` 하나이고 같은 프레임 두 번째 읽기는 상태를 바꾸지 않음)를 읽는다. 호버만 있는 프레임은 입력이 아니므로(`InputFrame.AnyInput` false) `GameApp`이 창에 넘기지 않는 것이 이유다. 시험은 두 속성에 가짜를 넣는다. `GameApp`이 UI에 dt를 넘기는 계약이 필요해지면 P12 변경 요청으로 둘을 함께 바꾼다.
- **알림·커서 안내 자리와 Label 배경(AD-61, 리뷰 017 계약 8, 결정 (b))**: `toast-guide`와 `cursor-hint`는 **Panel**이고 HUD 왼쪽 옆 열(`WindowLayout.SideColumn` — 옛 뜻: 경험치 막대 아래 ~ HUD 로그 위, `UiLayout.BoardSafeArea` 밖. **067부터 P-60 가이드 열 `UiLayout.Hud[HudGuide]`이고 그 항목은 `ClickThrough`** — IC-18 `WindowLayout` 줄, 계약 동기화 14)에 그린다. 그래서 둘 다 보드의 클릭·호버를 막지 않는다(F-021 "입력을 막지 않음" — 카메라가 주인공을 안전 영역 안에 두므로 옆 열 아래의 칸은 HUD 패널 아래 칸과 같은 대우). 툴팁 `tooltip-info`는 보드 위에 뜨므로 **Label 둘**(그림자 `BarTextShadow` + 글자 `BarText`)이다. **Label 배경 스타일은 만들지 않는다**: `IUiSkin`을 넓히지 않고(AD-45 ④) "상자로 보이는 것은 클릭을 막는다"(Panel)·"글자만은 통과"(Label)라는 IC-18 `InputFrame` 규칙을 흐리지 않기 위해서다. F-021의 "화면 위 알림" 문구는 game-designer가 옆 열 자리로 맞춘다(SPIRITDEPTHS-048). 플레이테스트에서 알림이 눈에 안 띈다고 나오면 그때 P14 Kit 작업으로 Label 배경 스타일(다음 빈 번호)을 더하고 알림을 위로 옮긴다. 작은·특이한 화면비에서 옆 열 높이(`Mathf.Max(0, …)`)가 줄어드는지는 CI 캡처로 본다(리뷰 017 W2-2).
- **실행 아이템 아이콘 훅(AD-62, 결정 (a), 리뷰 017 R-7·계약 6) — 047**: 가방은 보드와 **같은 그림**을 보여 준다 — 미확인 이슬은 분류 템플릿 + 그 런의 배정 색, 부적은 부적 종이 + 배정 문양, 처음부터 확인된 아이템은 `item_<id>`(CONTENT §14, 식별 뒤에도 같은 그림). 방법: `UiItem.Sprite`(새 필드)에 `BoardView.ItemSprite(world, itemId)`를 넣는다. `IconResolver` 경유(키 문자열에 아이템 Id를 싣는 방식)는 쓰지 않는다 — 미확인 종류의 실제 Id가 항목 키에 실리고(IC-15 "정보 누출" 원칙), `IconResolver`가 월드·보드를 알아야 하기 때문.
  - 구현 파일(047): `Scripts/Systems/UiItem.cs`(`public Sprite Sprite;`), `Scripts/Systems/UiRoot.cs`(`public Sprite IconOf(UiItem item)` + OnGUI 아이콘 그리기가 그것을 씀), `Scripts/UI/Windows/BagWindow.cs`(아이콘 항목에 `Sprite = Ctx.S.Board?.ItemSprite(world, s.ItemId)`, `SpriteKey = ItemIcons.Key(world, s.ItemId)`는 그대로 — 대체), `Scripts/UI/Windows/ItemIcons.cs`(대체 키 역할 — 문서 주석).
  - 시험(047): `Tests/PlayMode/Windows/BagWindowTests.cs` — 미확인 이슬 두 종류·미확인 부적(배정 문양 있음)·확인된 아이템이 든 가방에서 칸마다 아이콘 항목의 `Sprite`가 null이 아니고 `ReferenceEquals(icon.Sprite, app.Services.Board.ItemSprite(w, id))`(SpriteBank 캐시라 같은 객체), 두 이슬의 그림이 서로 다름, 한 이슬을 식별한 뒤 다시 그려도 같은 그림 객체, 아이콘 항목의 `Text`는 null(문자열 누출 없음), `SpriteKey`는 지금처럼 `ItemIcons.Key`. `Tests/PlayMode/Systems/UiRootTests.cs` — `IconOf`: Sprite가 있으면 그것(IconSource를 부르지 않음), 없으면 `IconSource(SpriteKey)`, IconSource null → null, 항목 null → null.
- **HUD 기술 버튼 = 키와 같은 조준(AD-64, 결정 (d), 리뷰 017 W-7, F-024 마우스 열 "하단 기술 버튼 → 대상 클릭") — 047**: `hud-move-1..3`의 `OnClick`은 `HudLayer.Submit`의 가드(세션·게임 화면·`AcceptsGameInput`·`!AnyModalOpen`)를 똑같이 거친 뒤 ① AutoActive면 지금처럼 Travel/Rest만 멈춘다(F-023 AC-09) ② 아니면 `Player.FinishAll()` → `(_s.Windows?.Get(WindowId.Cursor) as CursorWindow)?.BeginAim(slot) == true`면 끝(조준 시작 — 대상은 보드 클릭·Enter·같은 숫자 키) ③ 아니면(자신·소환·재사용 대기·빈 칸, 커서 미등록) 지금처럼 `GameHost.Submit(Command.UseMove(slot))` → 재생. 버튼의 `Enabled` 규칙은 그대로(모달 아래 꺼짐, 빈 칸 꺼짐). 조준 중에는 커서가 모달이라 HUD 버튼이 꺼진다 — 다른 기술로 바꾸기는 키(1~3)나 Esc 뒤 다시 클릭. 의존: `UI/Hud` → `UI/Cursor`(`CursorWindow.BeginAim`만, 같은 어셈블리·네임스페이스 — ARCHITECTURE §2.2).
  - 구현 파일(047): `Scripts/UI/Hud/HudLayer.cs`(private 도우미 하나, 공개 표면 변화 없음).
  - 시험(047, `Tests/PlayMode/Windows/CursorTests.cs`): ① 탄 기술 + 사거리 안의 보이는 야생 → `Ui.Click("hud-move-1")` 뒤 `cursor.Mode == Aim`, `Slot == 1`, `cursor.Cell` = 기본 대상, `World.Now` 불변, `MoveUsed` 0건 → `ProcessFrame(InputFrame.Click(야생 칸))` → `MoveUsed` 1건·시각 +1·`Mode == None`. ② 자신 기술 버튼(예 불씨톨의 칸 3 `hearth_glow`, Self) → 조준 없이 바로 사용(시각 +1). ③ 재사용 대기 중인 탄 기술 버튼 → 조준 없음, `CommandRejected(OnCooldown)`·시각 불변(키 경로와 같음). ④ 조준 중 `hud-move-*`·`hud-btn-wait`의 `Enabled == false`. 각 시험은 047 전 코드(직접 `UseMove(n)`)에서 실패해야 한다(①).
- **타이틀·스타터 모달 게이팅(AD-65, 결정 (e), 리뷰 017 W-6, AD-45 ⑤를 화면으로 넓힘) — 047**: `WindowHost.AnyModalOpen`이면 `TitleScreen`의 모든 버튼(`btn-continue`·`btn-delete-save`·`btn-new-run`·`btn-records`·`btn-settings`)과 `StarterScreen`의 모든 버튼(`btn-starter-0..2`·`btn-starter-back`·`btn-new-run-ok`·`btn-new-run-cancel`)이 `Enabled = false`다(스타터는 지금의 `ConfirmingNewRun` 게이팅과 OR). 두 층의 항목 캐시 키에 모달 여부를 더해 모달이 열리고 닫힐 때 다시 만든다. 결과 화면은 열릴 수 있는 창이 없어(런 끝 — AD-41) 바꾸지 않는다.
  - 구현 파일(047): `Scripts/UI/Screens/TitleScreen.cs`, `Scripts/UI/Screens/StarterScreen.cs`.
  - 시험(047, `Tests/PlayMode/Windows/MenuTests.cs`): ① 타이틀에서 `Click("btn-settings")` → `win-settings` 열림 → 위 타이틀 버튼이 모두 `Enabled == false`, `Click("btn-new-run")`·`Click("btn-delete-save")`(이어할 수 없는 저장으로 그 버튼이 보이는 구성)가 false를 돌려주고 화면·저장이 그대로(`Flow.Current == Title`, `Store.HasRun` 불변) → `btn-set-close` → 다시 `Enabled == true`. ② 스타터 화면에서 `Windows.Open(WindowId.Settings)` → `btn-starter-0`·`btn-starter-back`이 꺼지고 `Click`이 false, 닫으면 켜짐. ①은 047 전 코드에서 실패해야 한다.
- **설정 창 음량 읽기(결정 (f), AD-67, 후속 목록 "SoundBoard BGM volume getter") — 047**: `SoundBoard.BgmVolume`·`SfxVolume`(위 시그니처). 구현 파일 `Scripts/Systems/SoundBoard.cs`. 시험 `Tests/PlayMode/Windows/MenuTests.cs`의 설정 시험에 ←(배경음 −10) 뒤 `Services.Sound.BgmVolume == 프로필 BgmVolume`, 효과음도 같음 — 프로필 저장만이 아니라 실제 적용을 확인.
- **UnityEngine 이름과 겹치는 Runtime 타입(빌드 보고 017 BUG-1, 리뷰 017 W4-2)**: `CursorMode`는 `UnityEngine.CursorMode`와 이름이 같다. `SpiritDepths.Runtime.UI` 안의 파일은 둘러싼 네임스페이스가 먼저라 괜찮지만, **그 밖의 네임스페이스에서 `using UnityEngine;`과 함께 쓰는 파일(PlayMode 시험 등)은 `using CursorMode = SpiritDepths.Runtime.UI.CursorMode;` 별칭이 필수**다(CS0104 — CI 47705269419). 이름을 바꾸지 않는 이유: 공개 계약 변경 비용(시험 7곳 이상) > 별칭 한 줄. 새 타입은 UnityEngine 이름을 쓰지 않는다(CODING_CONVENTION §3).

---

## IC-19 입력 규칙 Core 변경 (`Commands`·`Events`·`Session`, SPIRITDEPTHS-059 — 계약 동기화 12)

> 출처: GAME_RULES 명령표·R-010·R-031 ①~④, FEATURE_SPECS F-023·F-027·F-028·"architect가 정할 것" 1~6, CONTENT §12·§16.7 (모두 SPIRITDEPTHS-055).
> **바뀌지 않는 것**: 기준 봇(`Move(dir)`·`Travel(cell)`만 씀)·Sim·**런 세이브 형식(`saveVersion` 1)**·`RejectReason` 값·기존 명령의 동작과 `ToString`. 자동 행동은 지금처럼 저장하지 않는다(ARCHITECTURE §4.5) — 그래서 `Approach`의 대상 Id는 세션의 private 자동 행동 상태에만 둔다(세이브 영향 없음, AD-72).
> 구현·시험: SPIRITDEPTHS-059 (Core + `InputMapper` 연결). 059의 Core 시험은 `Tests/EditMode/Core/Session/`·`Commands/`에 둔다.
> **058이 먼저 만드는 Core 표면(AD-81, 리뷰 057 R-11)**: 058의 Runtime이 컴파일되려면 필요한 것만 — IC-19a의 `Command.Pickup`·`Move(Dir, bool)`·`ToString` "Move + Pickup" 행(세션 동작은 바뀌지 않음: 058 동안 `Move(d, true)`는 `Move(d)`와 같은 결과), IC-19d 전부(`ScreenFxLevel`·새 `Settings` 값·`Profile.RegionStoriesSeen`·`GameHost.MarkRegionStorySeen`/`ResetGuides`·DS-21 코덱). 058의 Core 시험은 `Tests/EditMode/Core/Commands/`(새)·`Save/ProfileCodecTests.cs`·`Session/GameHostTests.cs`·`Session/SettingsTests.cs`(새). 나머지(IC-19a의 `Travel(cell, thenDescend)`·`Approach`, IC-19b·c·e·g)는 059.

### IC-19a 명령 (IC-04에 더함)

```csharp
public enum CommandKind
{
    Move, UseMove, Wait, Rest, Search, PickUp, UseItem, ChooseItemTarget, Throw, Drop,
    Equip, Unequip, Descend, Travel, SetPartyMode, Focus, Release, LearnChoice,
    Approach                                  // 맨 끝에 덧붙임(기존 값 불변). 다가가 공격(R-031 ③)
}
public sealed class Command
{
    // 기존 멤버 그대로(IC-04). 더하는 것:
    public bool Pickup { get; }               // 058. Move만 의미: 들어선 칸 줍기(R-031 ① — 세션 동작은 059). 다른 종류·Move(d) → false
    public bool ThenDescend { get; }          // Travel만 의미: 도착하면 내려가기(R-031 ②). 다른 종류·Travel(cell) → false
    public static Command Move(Dir d);                        // = Move(d, false). 봇·시험·창이 쓰던 의미 그대로
    public static Command Move(Dir d, bool pickup);           // 058. 플레이어의 이동 입력(키·클릭·버퍼·누르고 걷기)은 언제나 pickup = true(InputMapper)
    public static Command Travel(Pos cell);                   // = Travel(cell, false)
    public static Command Travel(Pos cell, bool thenDescend); // 계단 클릭(F-028 4)
    public static Command Approach(int wildId);               // CreatureId = wildId. 쓰지 않는 필드는 IC-04 규칙(−1·null·None)
}
```

`ToString` 더함(값이 false면 기존 형식 그대로 — 기존 시험 문자열 불변):

| 종류 | 형식 | 예 |
|---|---|---|
| Move + Pickup | `Move(<Dir>,pickup)` | `Move(E,pickup)` |
| Travel + ThenDescend | `Travel(<cell>,descend)` | `Travel((4,2),descend)` |
| Approach | `Approach(#<id>)` | `Approach(#7)` |

### IC-19b 멈춤 사유 (IC-05에 더함)

```csharp
public enum AutoStopReason
{
    NewWildSeen = 1, WildAdjacent = 2, PartyHurt = 3, LightBand = 4, GrowthOrChoice = 5, TrapEvent = 6, NoStep = 7,
    Arrived, RestFull, RestLimit, Interrupted,        // = 8, 9, 10, 11 (그대로)
    TargetLost = 12,                                   // Approach 조건 A: 대상을 잃음(CONTENT §16.7 로그 줄 하나)
    AwakeWild = 13                                     // Rest: 보이는 깬 야생(CONTENT §16.7 로그 줄 하나)
}
```
- 이벤트는 저장되지 않으므로 세이브 영향 없음. `LogWriter`의 private `AutoStopText`(기존 사유 문구가 있는 곳)에 두 사유를 더해 각각 CONTENT §16.7 "로그 줄"의 문구를 한 줄 낸다. `AutoStopText`의 정의 밖 값 처리는 지금 그대로.

### IC-19c 세션 동작 (IC-09c에 더함)

1. **`Move(dir, pickup: true)`** — 이동 자체는 `Move(dir)`와 같다(공격·자리 바꾸기·거부 사유·시각 모두 같음). 주인공이 그 걸음으로 **칸에 들어섰으면** 세션이 private `pendingStepPickup`(그 칸)을 적어 두고, 턴 엔진이 **주인공의 다음 명령을 요청하는 시점**(같은 `Submit` 안, `Finish` 전)에 R-031 ①의 조건 (a)~(d)를 판정한다. 모두 참이면 그 자리에서 `PickUp` 처리기를 그대로 실행하고(시각 1.0, 이어서 엔진 진행 — 이벤트는 같은 `StepResult`에 이어 붙음), 하나라도 거짓이면 **아무 일도 없다**(거부 이벤트·로그 없음). `pendingStepPickup`은 그 `Submit`이 끝나면 지운다(저장하지 않음 — 걸음 하나 안에서만 산다). **들어선 칸** = 주인공 칸 + dir에 야생이 없는 칸 — 빈 칸 걸음과 **동료와 자리 바꾸기**(주인공이 그 칸에 들어선다 → 조건 (a)~(d)대로 줍는다, R-031 ①·F-028 AC-05 — 계약 동기화 13에서 바로잡음, 리뷰 059 계약 1). 기본 공격(그 칸에 야생)은 들어선 칸이 없어 줍기가 없고, 거부된 걸음은 (a)가 거짓이라 줍기가 없다. `Travel`의 중간 칸은 줍지 않는다(지금 그대로).
2. **`Travel(cell, thenDescend)`** — 시작 검사·걸음·멈춤은 `Travel(cell)`과 같다. 더하는 것:
   - 주인공이 이미 그 칸(내려가는 계단) 위면 → 자동 행동 없이 바로 `Descend` 처리(= `Command.Descend()`와 같은 결과·이벤트).
   - **도착 처리 순서(R-031 ②)**: 걸음 뒤 멈춤 판정이 `Arrived`이면 ① `AutoStopped(Arrived)` → ② 그 칸에 아이템이 있으면 도착 `PickUp`(R-031 ②의 조건 — 가방이 차면 BagFull 거부 이벤트·줄, 거부여도 ③으로 감) → ③ `ThenDescend`이고 **보이는 야생 없음 · 런이 끝나지 않음 · 선택 대기 없음**(세션 상태 `AwaitingCommand`)이고 그 칸이 내려가는 계단이면 `Descend`. ②·③은 **그 `Arrived` 걸음을 낸 호출의 결과**에 이어 붙는다 — 첫 걸음에 도착하면(인접한 계단 클릭, F-028 규칙 4 — 리뷰 057 R-15) `Submit`의 결과, 그 뒤 걸음이면 `Continue()`의 결과. 다른 사유로 멈추면 줍기·내려가기 없음(이어 가기는 Runtime `ResumeSlot`, IC-21d).
   - `ThenDescend`인데 목적지가 내려가는 계단이 아니면 `Travel(cell)`과 같다(③ 없음).
   - **①·②의 차례는 그냥 `Travel(cell)`에도 적용된다**(059 구현 — 리뷰 059 계약 2): 059 전에는 도착 줍기(R-019)의 이벤트가 `AutoStopped(Arrived)`보다 앞이었고, 지금은 모든 Travel에서 `AutoStopped(Arrived)` → 도착 `PickUp`이다(`GameSession.EvaluateAutomation`). 바뀐 것은 같은 `StepResult` 안의 **이벤트 차례뿐**이다 — 상태·시각·로그 줄 수·봇·Sim 결과는 같다(QA 059 Sim 50/50·밸런스 표 변화 0). IC-09c의 "도착하면 줍는다"를 읽는 시험·Runtime은 이 차례를 따른다.
3. **`Approach(wildId)`** — 새 자동 행동 종류(Travel·Rest와 같은 `AutoActive` 상태, `Continue`·`StopAuto`·`RunAuto` 그대로).
   - 시작 검사 순서: 대상이 **파티가 지금 보는 살아 있는 야생**이 아님 → `NoTarget` → 대상이 이미 인접(체비쇼프 1, 대각 이동 규칙 R-002 포함) → 자동 행동 없이 **기본 공격 한 번** — `Move(그 방향)`의 공격 경로를 그대로 탄다(같은 이벤트·시각 1.0·거부 사유). **꽁꽁(Icebound)은 이 공격을 막지 않는다**(R-003·R-031 ③·F-028 AC-18(e) — `MovementRules`도 꽁꽁인 주인공의 기본 공격을 허용, 리뷰 057 R-1) → 주인공 꽁꽁이고 첫 걸음이 필요 → `Icebound`(꽁꽁은 **걷는 첫 걸음만** 거부) → 대상 칸까지 경로 없음(기억 지도 + 대상 칸을 목표로) → `NoPath` → 첫 걸음 실행, 멈출 조건이 없으면 `AutoActive`.
   - 걸음마다(`Continue`) 판정 순서: F-023 조건 1~6(**조건 2 "야생 인접"은 대상을 뺀다**) → **A 대상 잃음**(대상이 보이지 않음·층에 없음·쓰러짐·동료가 됨 → `AutoStopped(TargetLost)` + 로그 한 줄) → 대상 인접이면 기본 공격 한 번을 실행하고 자동 행동 끝(**`AutoStopped` 이벤트 없음**, `StepResult.AutoStop` = null) → 7(다음 걸음 없음 → `NoStep`) → 대상의 **지금 칸**을 목표로 한 걸음.
   - 대상 Id는 private 자동 행동 상태(`Automation`)에만 있다. 저장 직전 `StopAuto()`(ARCHITECTURE §4.5)라 세이브에 나타나지 않는다.
4. **`Rest`** — 시작 거부 `EnemyInSight`: (a) 보이는 야생 중 AI 상태가 `Sleeping`이 아닌 것이 있거나 (b) 보이는 야생이 주인공에 인접(잠들어 있어도 — 주인공 옆 여덟 칸은 늘 보인다, R-004). 진행 중 끝 사유 판정 순서: F-023 조건 1~6 → **`AwakeWild`**(보이는 야생 중 `Sleeping`이 아닌 것이 생김 — 로그 한 줄) → `RestFull` → `RestLimit`(200턴). 문구 `Texts.Reject(EnemyInSight)` = CONTENT §16.7 "적이 깨어 있거나 바로 옆에 있어서 쉴 수 없다."(SPIRITDEPTHS-071 — F-016 AC-17, 059가 `Texts.cs`를 바꿈).
5. **`StepResult` 표**(IC-09c "StepResult.Events 구성")는 그대로다. `Approach`가 공격으로 끝난 결과는 "받아들여짐" 행이고 `AutoStop` = null, `State` = 진행 후 상태.

### IC-19d 프로필·설정 (IC-14a·DS-21에 더함 — **058**, AD-81)

```csharp
public enum ScreenFxLevel { Normal, Weak, Off }                  // PRESENTATION §1.8 "화면 효과" (Core는 해석하지 않음 — 저장만)
public sealed class Settings                                     // 불변 (IC-14a)
{
    public Settings(int bgmVolume, int sfxVolume, bool fastMoves, bool fullscreen);   // 기존 — 새 값은 아래 기본값
    public bool HoldToWalk { get; }                              // "누르고 있으면 계속 걷기", 기본 true (F-027 3)
    public int ZoomOffset { get; }                               // 보드 확대 조정 −1..+1, 기본 0 (P-65, F-027 8)
    public ScreenFxLevel ScreenFx { get; }                       // 기본 Normal (P-11·P-12 배수는 Runtime)
    public bool Grid { get; }                                    // 격자 덮개 "희미" = true, 기본 false (P-40)
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Keys { get; }   // 동작 Id → 칸 2개의 키 이름(null = 빈 칸). null = 기본 키 표.
                                                                 // Core는 모양만 본다(값 뜻·충돌 검사는 Runtime KeyMap, IC-21e)
    public Settings WithHoldToWalk(bool on);  public Settings WithZoomOffset(int offset);   // −1..1 밖 → ArgumentOutOfRangeException
    public Settings WithScreenFx(ScreenFxLevel level);  public Settings WithGrid(bool on);
    public Settings WithKeys(IReadOnlyDictionary<string, IReadOnlyList<string>> keys);       // 복사해서 보관. 값 목록 길이 ≠ 2 → ArgumentException
    public Settings WithBasics(int bgmVolume, int sfxVolume, bool fastMoves, bool fullscreen); // 설정 창이 음량 등만 바꿀 때(새 값 유지)
}
public sealed class Profile
{
    public IReadOnlyList<string> RegionStoriesSeen { get; }      // 지역 이야기 카드를 본 지역 Id, 처음 본 순서(F-029 4)
}
public sealed partial class GameHost
{
    public bool MarkRegionStorySeen(string regionId);            // 처음이면 넣고 프로필 저장 → true. null·이미 있음 → false(저장 없음)
    public void ResetGuides();                                   // 기존 동작 + RegionStoriesSeen도 비움(055 "가이드 초기화") → 프로필 저장
}
```
- `UpdateSettings(Settings)`(기존)이 새 값도 저장한다. 설정 창은 `Profile.Settings.WithBasics(…)`/`With…`로 새 객체를 만든다 — 기존 4인자 생성자로 만들면 새 값이 기본값으로 돌아가므로 **설정 창·키 설정 화면은 4인자 생성자를 쓰지 않는다**.
- 코덱 규칙은 DS-21(계약 동기화 12). `profileVersion`은 1 그대로(덧붙인 키는 선택, AD-73).

### IC-19e 문구와 키 자리 표시

- 새·바뀐 Core 문구(`Texts`): 멈춤 사유 `TargetLost`·`AwakeWild` 줄, `EnemyInSight` 거부 줄 — CONTENT §16.7 "로그 줄" 그대로.
- **거부 사유 줄은 27자 이하**(CONTENT §16 "길이", 071): 059가 `Texts.Reject`의 모든 `RejectReason` 값과 Runtime의 꽁꽁 동료 줄(IC-21d 알림 줄 규칙)을 시험한다(Core 쪽은 dotnet, Runtime 줄은 PlayMode). 글자 수 = `string.Length`(한글 한 글자 = 1, 띄어쓰기·문장 부호 포함).
- 가이드 문구 G01·G02·G05·G09·G12(CONTENT §12)는 **데이터(`guides.json`)에 `{키:동작}` 자리 표시를 그대로 둔다**. Core(`GuideTracker`·`ContentLoader`)는 자리 표시를 해석하지 않는다. 화면에 낼 때 Runtime `KeyMap.Format`(IC-21e)이 지금 묶인 키 이름으로 바꾼다 — 키 표는 Runtime이 알고 Core는 몰라도 되기 때문(AD-74). `guides.json` 갱신은 059 범위(데이터 한 파일, 문구 = CONTENT §12).
- Core 로그 줄에는 키 이름이 없다(CONTENT §16.7 "로그 줄"은 키를 쓰지 않음). 키 이름이 든 안내 줄(이어 가기 태그·툴팁·팁)은 모두 Runtime 문구다.

### IC-19f 059 시험 (Core, dotnet)

- 위 1~4의 각 분기(조건 (a)~(d) 각각 거짓, 도착 줍기 BagFull 뒤 내려가기, 보이는 야생이 있어 내려가지 않음, 이미 계단 위, Approach 시작 거부 3종·인접 즉시 공격·대상 잃음·조건 2 제외·공격으로 끝남(AutoStopped 없음), Rest 거부 (a)·(b), AwakeWild 순서) — FEATURE_SPECS F-023·F-027·F-028의 [Core] AC 이름을 시험 이름에 쓴다.
- `ToString` 표(위)와 기존 형식 불변, `Command.Move(d)`의 `Pickup == false`.
- `ProfileCodec`: 옛 프로필(새 키 없음) → 기본값 + 기록 보존, 새 키 왕복, 잘못된 새 키 → 그 값만 기본(기록 보존), `keys` 모양 오류 → `Keys == null`.
- 리뷰 057 수정으로 더한 059 시험: **꽁꽁인 주인공의 `Approach`가 인접 야생을 공격**(거부 없음, 시각 1.0 — R-1), **인접한 계단 `Travel(cell, descend)`가 `Submit` 결과 안에서 도착 → 줍기 → `Descend`**(R-15), `Targeting.Wilds`의 같은 거리·다른 hp% 동률 순서(R-3), 거부 줄 27자(IC-19e).
- 058 시험(IC-19 머리의 058 몫): `Command.Move(d, true).ToString() == "Move(E,pickup)"` 형식, `Move(d).Pickup == false`, `ProfileCodec`(아래 줄), `MarkRegionStorySeen`·`ResetGuides`.
- 봇·Sim 불변 확인: `verify_core.sh` + Sim 전체 1회(시간을 완료 보고에, ARCHITECTURE §11).

### IC-19g 공격 대상 순서 공개 (059 — `Core/Query/Targeting`, IC-15에 더함)

```csharp
public static class Targeting
{
    public static IReadOnlyList<TargetCandidate> Wilds(World w);   // 파티 시야의 살아 있는 야생(보스·소환물 포함)을 F-022 야생 순서(거리 → hp% 오름차순 → Id)로.
                                                                   // 기존 internal VisibleWilds + SortWilds를 그대로 씀(새 순서 규칙 없음). 주인공·층 없음 → 빈 목록. 읽기 전용
}
```
- Runtime `AttackTarget`(IC-21d)이 이 목록 하나로 기본 대상·Tab 순서를 정한다 — 순서 규칙이 Core와 Runtime에 두 번 있지 않다.

### IC-19h 059가 더한 Core 공개 멤버 (계약 동기화 13 — 리뷰 059 계약 5, 코드 대조)

```csharp
public static class MovementRules { public static bool IsIcebound(Creature c); }   // c != null && c.HasStatus(IceboundId). Runtime 꽁꽁 동료 줄(IC-21d 알림 줄 1)이 쓴다
public static class Texts { public const int RejectMaxLength = 27; }               // CONTENT §16 "길이"·F-016 AC-17 — 모든 `Reject(RejectReason)` 문구의 길이 한도(" ×n" 없이, P-19)
```
- `Command.ToString`의 새 형식 `"Travel((x,y),descend)"`(ThenDescend일 때만)·`"Approach(#n)"`은 IC-19a 표 그대로 구현됐다(`Command.cs`).
- 이 둘 밖에 059가 Core(Media 밖)에 더한 공개 멤버는 없다(`Targeting.Wilds`는 IC-19g, `Automation`은 internal). 058이 IC-19d에 더한 상수: `Settings.MinZoomOffset = -1`·`MaxZoomOffset = 1`·`KeySlots = 2`. Media(060)의 계약 밖 공개 멤버는 IC-20d.

---

## IC-20 미디어 확장 (`SpiritDepths.Core.Media`, SPIRITDEPTHS-060·064·066 — 계약 동기화 12)

> IC-17에 더한다(지운 멤버 없음 — 바뀐 상수·목록은 아래 "바뀌는 IC-17 값"). Media는 여전히 Runtime 전용 해석기·합성기이고 Core 규칙 모듈은 Media를 참조하지 않는다(AD-28).
> 파일 형식은 DS-30·DS-32의 "계약 동기화 12 확장", 필수 목록과 세트 규칙은 DS-31·DS-33. **누가 무엇을**: 060 = 클립 필드·크기 등급·세트 규칙 틀·생물 클립 세트·소리/음악 확장·소리 목록, 064 = 나머지 그림 세트(효과·지역 타일·UI·타이틀)와 `SpriteKeys` 도우미 전부, 066 = 새 파일 `Autotile.cs`(조각 고르기 순수 함수)만. 066·067 병렬 동안 다른 Media 파일은 아무도 고치지 않는다(ARCHITECTURE §14.5).

### IC-20a 그림 (060: 필드·등급·세트 틀, 064: 세트·키)

```csharp
public sealed class PixelSprite
{
    // 기존 멤버 그대로. 더하는 것:
    public int Fps { get; }                          // JSON "fps"(1..30), 없으면 0 = 쓰는 쪽 기본값
    public IReadOnlyList<int> Sequence { get; }      // JSON "seq"(1..8개, 각 0..프레임 수−1), 없으면 null = 0, 1, …, n−1
    public int FrameAt(double seconds, double phaseSeconds = 0);   // 반복 재생의 그 순간 프레임 번호(Sequence·Fps 적용, Fps 0 → 2). 음수 시간 → 0번.
                                                     //   **Sequence가 null이면**: 장 수 2 → 기본 대기 [0, 0, 0, 1](P-06 — 2 fps에서 한 바퀴 2.0초, 프레임 1은 0.5초), 그 밖 → 0, 1, …, n−1 (리뷰 057 R-20)
    public double CycleSeconds { get; }              // 한 바퀴 = (Sequence 또는 위 기본 단계 수) / (Fps 0이면 2). 기본 대기 2장 → 2.0 — BoardView.IdleCycle이 이 값
}
public sealed class PixelArtLibrary
{
    public const int MaxSize = 64;                   // 기본 등급(그대로)
    public const int MaxFrames = 4;                  // 그대로(클립은 따로 그림이라 4장 안에 듦 — AD-75)
    public static SizeClass ClassOf(string id);      // id 앞머리로 정함(아래 표). 해석기가 크기 한도로 쓴다
    public IEnumerable<string> Ids { get; }          // 정의 순(파일 순서 → 파일 안 순서). 세트 검사·시험용
}
public enum SizeClass { Default, Illustration, TitleLayer, TitleLogo }
public static class SpriteKeys
{
    // 기존 그대로. 더하는 것(064 — 060은 클립 두 개만):
    public static readonly IReadOnlyList<string> ClipNames;          // "idle", "run", "attack", "cast", "faint" (P-17 표 순)
    public static string CreatureClip(string baseKey, string clip);  // 060. idle → baseKey 그대로, 그 밖 → baseKey + "_" + clip ("creature_sparknut_run", "creature_bellcrab_p2_faint")
    public static readonly IReadOnlyList<string> TileNames3D;        // DS-33 표의 지역 조각 이름 61개(표 순)
    public static string WaterSheet(string palette);                 // "water_" + palette
    public static string RegionIllust(string regionId);              // "illust_" + regionId
    public static readonly IReadOnlyList<string> FxIds;              // DS-33 효과 세트 14개
    public static string FxOrb(string elementId);                    // "fx_orb_" + elementId (plain 제외 5속성)
    public static readonly IReadOnlyList<string> UiChromeIds;        // DS-33 UI 세트 37개
    public static readonly IReadOnlyList<string> TitleIds;           // DS-33 타이틀 세트 6개
    public const string Busy = "ui_busy", CursorPoint = "cursor_point", CursorAim = "cursor_aim", CursorAttack = "cursor_attack", CursorGrab = "cursor_grab";
}
public static class Autotile                         // 066 새 파일. 순수 함수 — 지형 판정만 받는다(Map 참조 없음: 호출자가 이웃 정보를 넘김)
{
    public static string WallPiece(bool wallBelow, bool faceLeft, bool faceRight, int topMask, bool alt);   // 면: face_single/left/right/mid(alt → face_mid_alt),
                                                                    // 윗면: top_<mask>(mask 0 & alt → top_0_alt). topMask 비트 N=1, E=2, S=4, W=8("윗면 아닌 칸" 쪽)
    public static string EavePiece(bool eaveLeft, bool eaveRight);  // eave_single/left/right/mid
    public static string ShorePiece(int landMask);                  // shore_<0..15>, 비트 N=1, E=2, S=4, W=8 (물 아닌 이웃)
    public static string DoorPiece(bool wallsLeftRight, bool wallsUpDown, int state);   // state 0 닫힘, 1 반쯤, 2 열림 → door_front_* / door_side_*(그 밖 모양 → front)
    public static uint CellHash(uint runSeed, int floor, int x, int y);   // §1.7 칸 해시(FNV-1a 32 of (seed, floor, x, y) 리틀엔디언) — 변형·장식·벽 장식 고르기
    public static int FloorVariant(uint hash);                      // 0..99 → 0(40%)·1(40%)·2(15%)·3 = 장식(5%) (P-46)
}
```

```csharp
public sealed class SpriteBank   // Runtime Systems — IC-17에 더함(064, 리뷰 057 W-3)
{
    public static readonly IReadOnlyList<string> ArtFiles;           // 그대로: "creatures", "tiles", "items", "ui" — 반드시 읽음
    public static readonly IReadOnlyList<string> OptionalArtFiles;   // 064: "fx", "title" — Resources에 있으면 읽고(같은 해석·검증), 없으면 건너뜀(오류 아님)
}
```
- 데이터 시험 도우미 `Tests/EditMode/Core/MediaData/MediaDataFiles`(064)도 같은 두 목록을 쓴다: 선택 파일이 있으면 `ReadArt`로 읽어 `Validate`에 넣는다. 시험(064): 임시 `fx.json`(세트 일부만)을 넣은 파일 목록 → 세트 규칙 오류가 난다(선택 파일이 실제로 검증됨), 파일 없음 → 오류 없음.

**크기 등급(`ClassOf`, 해석기 한도 — DS-30)**: `illust_*` → Illustration(w ≤ 192, h ≤ 108), `title_layer_*` → TitleLayer(w = 480, 60 ≤ h ≤ 360, 360 % h == 0 — **권장 60~90**, 세로로 이어 붙임, 리뷰 057 W-8), `title_logo` → TitleLogo(w ≤ 240, h ≤ 64), 그 밖 → Default(w, h ≤ 64). 한도 밖 → `MediaException`(지금 크기 오류와 같은 경로).

**IC-20a 덧붙임 — 064·066 본선(계약 동기화 14, 코드 `Core/Media/Autotile.cs`·`SpriteKeys.cs` 대조, 리뷰 066 "계약 갱신 필요")**. 위 시그니처는 그대로이고 아래는 덧붙임이다.
- **`Autotile` 상수**: 마스크 비트 `North = 1`·`East = 2`·`South = 4`·`West = 8`, `DecorationPercent = 5`(변형 3의 몫, P-46), `WallDecorationPercent = 8`(장식 있는 면의 몫), `FloorDecorations = 4`·`WallDecorations = 2`(지역마다 장식 수), `MossDripDecoration = 1`·`KilnVentDecoration = 0`(P-47 입자 출처인 벽 장식 번호 — DS-33 벽 장식 뜻, 리뷰 066 W-3).
- **`Autotile` 고르기 함수**(모두 같은 칸 해시 h = `CellHash(…)`에 murmur3 fmix 마무리 `Mix(h)`를 건 값을 쓴다 — 그래서 같은 런·층·칸은 언제나, 이어하기 뒤에도 같은 그림): `FloorVariant(h)` = `Mix(h) % 100`이 < 40 → 0, < 80 → 1, < 95 → 2, 그 밖 → 3(변형 0 + 장식). `FloorDecoration(h)` = `(Mix(h) >> 12) % 4`(변형 3 칸의 장식 번호). `Alt(h)` = `(Mix(h) >> 20)`의 최하위 비트(면 `face_mid_alt`·윗면 `top_0_alt`·풀 변형의 50 %). `GrassVariant(h)` = `Alt(h) ? 1 : 0`(키 큰 풀·짧은 풀·앞 잎). `WallDecoration(h)` = `(Mix(h) >> 8) % 100 ≥ 8`이면 −1(없음), 아니면 `(Mix(h) >> 24) % 2`.
- **`Autotile` 그림 처리(P-40, "조각 고르기"를 넘는 두 함수)**: `HasBakedEdge(uint[] rgba, int width, int height, bool rightColumn)` — RGBA(R이 높은 바이트, 위 행부터)의 오른쪽 열(`rightColumn`) 또는 아래 행이 **한 가지 불투명 색**이고 그 색의 밝기(299·587·114 가중)가 그림의 **불투명 픽셀 중 가장 어두운 값 이하**(더 어두운 불투명 픽셀이 없음)이면 참. null·길이 불일치·w 또는 h ≤ 1 → 거짓. `WithoutBakedEdges(rgba, w, h)` — 구운 오른쪽 열은 그 왼쪽 열로, 구운 아래 행은 그 위 행으로 바꾼 **사본**(없으면 같은 사본, null → null). Runtime 보드는 벽·비밀 문이 아닌 칸의 16×16 타일 그림을 읽을 때 이것으로 구운 격자선을 지운 뒤 칠하고(`BoardView.Layers`, 066 — P-40 "격자선 없음"의 방어선), IC-20b 규칙 6은 같은 `HasBakedEdge`로 데이터 자체를 검사한다.
- **`SpriteKeys` 덧붙임(064)**: 효과 id 상수 `EmoZ`("emo_z")·`EmoAlert`·`EmoLost`·`FxStatusIcebound`·`FxStatusIceboundBoss`·`FxSparkle`·`FxHeart`·`FxSpike`·`IllustSpringRestored`(DS-33 `fx` 세트의 이름), `OrbElements`(`FxOrb`의 다섯 속성 water·fire·ice·earth·electric — plain 없음). `TileNames3D`·`WaterSheet`·`RegionIllust`·`FxIds`·`FxOrb`·`UiChromeIds`·`TitleIds`·`Busy`·`Cursor*`는 위 시그니처 그대로 있다.

### IC-20b 검증 (`MediaValidator`, 060·064)

```csharp
public static class MediaValidator
{
    // 기존: Validate(art, audio, content), RequiredSpriteIds(content), RequiredMusic(content), 상수 TileSize·BossSize·IconSize.
    public const int CreatureFramesMin = 2, CreatureFramesMax = 4;    // 060: 기본 그림(= idle) 2..4장 (지금 정확히 2 → 범위로)
    public static readonly IReadOnlyList<string> LegacySounds;        // 060: 지금의 11개(sfx_move·sfx_item 포함)
    public static readonly IReadOnlyList<string> SfxCatalogue;        // 060: PRESENTATION §9.3 표의 78개(표 순)
    public static readonly IReadOnlyList<string> MusicPlan;           // 060: 계획 세트의 곡 7개(`bgm_title`·`bgm_moss_a`·`bgm_moss_b`·`bgm_kiln_a`·`bgm_kiln_b`·`bgm_boss_finale`·`bgm_victory` — 지금 있는 `bgm_boss`는 뺌)
    public static readonly IReadOnlyList<string> MusicPlaylists;      // 060: 계획 세트의 곡 목록 2개(`bgm_moss`·`bgm_kiln`). 세트 = MusicPlan + MusicPlaylists(리뷰 057 W-6)
    public static IReadOnlyList<MediaSet> Sets(ContentDb content);    // 060 틀 + 생물 클립 세트, 064 나머지 세트(DS-33)
    public static IReadOnlyList<string> MissingInSet(PixelArtLibrary art, MediaSet set);   // 그 세트에서 없는 id(정의 순)
}
public sealed class MediaSet { public string Name { get; }  public IReadOnlyList<string> Ids { get; } }   // 세트 이름 = DS-33 표의 이름
```
- **064·079 덧붙임(계약 동기화 14)**: 세트 이름 상수 `FxSet = "fx"`·`UiChromeSet = "ui_chrome"`·`TitleSet = "title"`·`RegionSetPrefix = "region_"`(지역 세트 = 접두어 + 팔레트), `TrySetShape(string id, out int width, out int height, out int framesMin, out int framesMax, out int fps)`(생물 클립 밖 연출 세트 그림의 DS-33 모양 — 너비·높이 0 = 크기 등급이 정함(타이틀 층·로고), fps 0 = 아무 값; fx·지역·ui_chrome·title 표에 없는 id → false — 규칙 2와 데이터 시험이 같은 값을 읽음), `Isomorphic(PixelSprite a, PixelSprite b)`(규칙 3의 판정: 같은 크기·장 수이고 두 그림의 팔레트 번호 사이 일대일 대응이 a의 모든 픽셀을 b로 옮김, null → false), `BakedEdgeTileNames`(규칙 6).
`Validate`가 더하는 오류(모두 한 줄씩, 던지지 않음 — 기존 원칙):
1. **세트 규칙(AD-76)**: 세트마다 id가 **모두 없거나 모두 있어야** 한다. 일부만 있으면 `"<세트>: partial set, missing <id>…"`(처음 5개). 그래서 구현 작업(빈 세트)과 콘텐츠 작업(채운 세트)의 모든 커밋이 같은 시험을 통과한다.
2. **있는 그림의 모양 규칙**(세트가 완전하든 아니든, 그 id가 있으면): DS-33 표의 크기·장 수·fps 범위. 생물 클립은 P-17 표(DS-33), 크기는 그 기본 그림과 같아야 한다.
3. **지역 쌍 동형 금지(P-45 AC-01, P-44 AC-04)**: 두 지역 세트가 모두 완전하면, 같은 역할의 조각 쌍(`tile_moss_<n>` ↔ `tile_kiln_<n>`, `water_moss` ↔ `water_kiln`)마다 "팔레트 글자를 1:1로 바꿔 같은 행이 되는" 경우가 있으면 오류(픽셀이 같으면 당연히 동형).
4. **소리(060)**: `LegacySounds`가 모두 있거나 `SfxCatalogue`가 모두 있어야 한다(둘 다 아니면 없는 id를 오류로). 카탈로그가 완전하면 레거시 id는 없어도 된다.
5. **음악(060)**: `RequiredMusic(content)`의 각 id는 곡 **또는 곡 목록(playlist)**으로 있어야 한다. 계획 세트(`MusicPlan` 7곡 + `MusicPlaylists` 2개)는 세트 규칙(전부/전무). 계획 세트가 완전하면 P-66 길이 범위(DS-34)를 그 7곡과 **`bgm_boss`**(40~60초)에 검사한다 — `bgm_boss`는 지금도 있어 세트 판정에서는 빼지만 길이 검사에는 넣는다.
6. **구운 격자선(P-40 AC-01 — 079 [본선], 계약 동기화 14)**: 지역 팔레트마다(지역 정의 순, 같은 팔레트는 한 번) `BakedEdgeTileNames`의 이름마다 그 타일 `tile_<palette>_<이름>`이 **있으면** 장마다 `PixelArtLibrary.Render`한 픽셀에 `Autotile.HasBakedEdge`(오른쪽 열·아래 행)를 부른다. 걸린 **첫 장에서 오류 한 줄**을 내고 그 타일의 다음 장은 보지 않는다(타일 id마다 최대 한 줄): `"art: <id> frame <n> has a baked edge line (<where> in the darkest colour, P-40)"`, `<n>` = **0부터 센** 장 번호(`MediaValidator.cs:474-481`), `<where>` = `right column`·`bottom row`·`right column and bottom row`. 없는 타일은 이 규칙이 아니라 필수 목록·세트 규칙의 몫이다. 세트가 완전한지와 상관없이 늘 돈다(`Validate`의 그림 검사 마지막 단계).
   - `public static readonly IReadOnlyList<string> BakedEdgeTileNames`(26개, 이 순서): `floor_0`, `floor_1`, `door_closed`, `door_open`, `grass_tall`, `grass_short`, `water`, `stairs_up`, `stairs_down`, `spring`, `spring_dry`, `ash`(DS-31 지역 타일 중 `wall`을 뺀 12개), `floor_2`, `floor_deco_0`~`floor_deco_3`, `spring_stone`, `grass_tall_1`, `grass_short_1`, `door_front_closed`, `door_front_half`, `door_front_open`, `door_side_closed`, `door_side_half`, `door_side_open`. P-40 AC-01이 나열한 걸을 수 있는 지형(바닥·풀·물·계단·샘·마른 샘·재·문)만이다 — **벽 조각**(`wall`·면·윗면·처마·벽 장식·`door_lintel`), 덮개(`grass_front_*`·`shore_*`), 함정 타일, 물 시트, `illust_*`(비네트 때문에 늘 걸림)는 제외(DECISIONS 2026-12-15 079 판정).

### IC-20c 소리·음악 (060)

```csharp
public sealed class SoundLayer   // 더함
{
    public double Decay { get; }      // JSON "decay": 지수 감쇠 시간 상수 τ초(0.01..3.0), 없음 0 = 끔. t = 층 시작부터 초, t ≥ attack에서 진폭 × e^(−(t − attack)/τ) (DS-34와 같은 식)
    public double Lowpass { get; }    // JSON "lowpass": 한 극 저역 통과 차단 Hz(50..8000), 없음 0 = 끔. 그 층 출력에 적용(잡음 꼬리용)
}
public sealed class EchoSpec { public double Delay { get; } public int Taps { get; } public double Feedback { get; } }   // delay 0.04..0.20초, taps 1..3, feedback 0..0.6
public sealed class SoundRecipe   // 더함
{
    public EchoSpec Echo { get; }     // JSON "echo": {"delay":0.08,"taps":2,"feedback":0.3}, 없음 null
    public double PitchMin { get; }   // JSON "pitch": [min, max] 0.5..2.0, min ≤ max, 없음 [1, 1] — 재생마다 흔들림 범위(P-18). Synth는 쓰지 않음(SoundBoard가 AudioSource.pitch로)
    public double PitchMax { get; }
    // Duration = max(layer start + length) + (Echo == null ? 0 : Delay × Taps) ≤ AudioLibrary.MaxSoundSeconds
}
public sealed class MusicVoice    // 더함
{
    public double VibratoDepth { get; }   // JSON "vibrato": [깊이(반음 0..1), 빠르기(Hz 0.5..10)], 없음 0 = 끔
    public double VibratoRate { get; }
    public double Decay { get; }          // 음표마다 지수 감쇠 τ(0 = 끔, 지금처럼 유지)
    public double Lowpass { get; }        // 0 = 끔
}
public sealed class MusicTrack    // 더함
{
    public EchoSpec Echo { get; }         // 곡 전체 에코(선택)
}
public sealed class AudioLibrary  // 바뀌는 상수·더함
{
    public const double MaxSoundSeconds = 3.5;   // 1.5 → 3.5 (가장 긴 sfx_boss_slain 3.0 + 에코 꼬리, AD-77)
    public const double MaxLoopSeconds = 120.0;  // 32 → 120 (P-66 60~90초 + 여유)
    public IReadOnlyList<string> Playlists { get; }                     // 곡 목록 id(정의 순)
    public bool TryGetPlaylist(string id, out IReadOnlyList<string> trackIds);   // DS-34 "playlists"
}
public static class Synth          // 더함 — 같은 입력이면 같은 샘플(잡음은 지금처럼 고정 시드)
{
    // Render(recipe): 층마다 파형 → (attack·release 선형) × (decay 지수) → lowpass → 더함 → 에코(y[n] += Σ_k fb^k · x[n − k·d]) → volume → [−1, 1] 자름
    // RenderLoop(track): 목소리마다 비브라토(주파수 × 2^(depth·sin(2π·rate·t)/12)), 음표 decay·lowpass, 곡 echo는 루프 이음매를 넘어 앞으로 감아 붙인다(이음매 없음)
}
```
- 시험(060, `Tests/EditMode/Core/Media/SynthTests`): decay 0과 지금 결과가 샘플 단위로 같음(기존 소리 불변), decay τ에서 t = attack + τ 진폭 비 e^−1(±2%), lowpass가 고주파 에너지를 줄임, echo 탭 위치의 피크, 비브라토 주기, 결정성(두 번 렌더 = 같은 배열), 길이 한도 3.5·120 경계.
- 지금의 `sfx.json`·`music.json`(061 전)은 새 필드 없이 그대로 읽히고 소리도 같아야 한다.

### IC-20d 060이 더한 Media 공개 멤버 (계약 동기화 13 — 코드 대조, 덧붙임만)

위 시그니처 밖에 060이 공개한 것(값 한도·시험 도우미). 시그니처를 바꾸는 것은 없다.

| 타입 | 멤버 | 뜻 |
|---|---|---|
| `AudioLibrary` | `MinDecay`·`MaxDecay`·`MaxVoiceDecay`·`MinLowpass`·`MaxLowpass`·`MinPitch`·`MaxPitch`·`MaxVibratoDepth`·`MinVibratoRate`·`MaxVibratoRate`, `MaxPlaylistTracks = 4` | DS-34 범위의 코드 값 |
| `EchoSpec` | `MinDelay`·`MaxDelay`·`MaxFeedback`·`MinTaps`·`MaxTaps`, `Tail`(= Delay × Taps) | DS-34 `echo` 범위, 소리 길이 계산 |
| `PixelArtLibrary` | `IllustrationMaxW`·`IllustrationMaxH`·`TitleLayerW`·`TitleLayerMinH`·`TitleLayerMaxH`·`TitleLogoMaxW`·`TitleLogoMaxH`, `MaxFps = 30`·`MaxSequence = 8`, `static string SizeProblem(string id, int w, int h)` | 크기 등급 한도(IC-20a), 해석기와 검증기가 같은 문구를 씀 |
| `PixelSprite` | `DefaultFps = 2`, `Steps`(Sequence 또는 기본 단계 — `FrameAt`·`CycleSeconds`의 바탕) | P-06 |
| `MediaValidator` | `RequiredSounds`(= `LegacySounds`, 옛 이름 유지), `IdleSeqMin`·`IdleSeqMax`·`IdleFpsMax`·`BossIdleFpsMax`, `CreatureClipsSet = "creature_clips"`, `static void ClipShape(string clip, bool boss, out int framesMin, out int framesMax, out int fpsMin, out int fpsMax)`, `static bool TryLengthRange(string trackId, out double min, out double max)` | DS-33 클립 표·P-66 길이 표의 한 곳 — 데이터 시험(061·063·072)이 같은 값을 읽음 |
| `MediaSet` | `ToString()` | 시험 메시지 |

---

## IC-21 연출 층 Runtime 계약 (`SpiritDepths.Runtime.*`, SPIRITDEPTHS-058~068 — 계약 동기화 12)

> 출처: PRESENTATION_SPECS(P-01~P-67, §1, §9, §10, §14.1 1~29), FEATURE_SPECS F-021·F-024·F-027·F-028·F-029(SPIRITDEPTHS-055·071). 구조 설명은 ARCHITECTURE §15, 작업·파일 나눔은 §14.5.
> 아래 시그니처는 **작업 사이의 접점**만 고정한다. 접점이 아닌 private 도우미·문구 상수는 구현 재량(지금 관례).
> 시간은 모두 **연출 초**: `GameApp.ProcessFrame(frame, dt)`의 dt만 더한 값(`Time.*`를 읽지 않음 — CODING_CONVENTION §3). 그래서 PlayMode 시험이 dt로 모든 연출 시간을 정확히 조절한다. 허용 오차는 PRESENTATION §0.1(±1/60초).
> **1회차 수정(리뷰 057 R-1~R-23·W-1~W-10, 071 최종 반영)**: 기획 문서가 출처다. 이 절이 FEATURE·GAME_RULES·CONTENT·PRESENTATION과 다르면 이 절이 틀린 것이다 — 구현자는 멈추고 보고한다.
> **계약 동기화 13(SPIRITDEPTHS-075)**: 058~063·072·073 구현과 리뷰의 "계약 갱신 필요", 074 기획 정리(PRESENTATION §14.1 30~42·§14.2 "075" 줄)를 옮겼다. 모든 멤버 이름은 본선 코드와 대조했다. 표시: **[본선]** = 지금 코드가 그렇게 한다, **[068 예정]** = 074 기획 변경으로 계약이 정해졌고 068이 구현한다(본선 코드는 아직 옛 동작 — 아래 각 항목에 옛 동작을 적음). 계약 밖이던 공개 멤버의 목록은 IC-21n.
> **계약 동기화 14(SPIRITDEPTHS-086)**: 064·066·067·068·076~083이 본선에 넣은 표면(075 병합 c0c0148 이후)과 리뷰 064·066·067·068·075 N-1/N-2·076·077·079·080·081의 "계약 갱신 필요", DECISIONS 2026-12-14~15 판정을 옮겼다. **[068 예정]이던 항목은 모두 [본선 068]**(F4 Runtime 거부 AD-87, 보스 바 재생된 HP AD-86)이다 — 옛 본선 동작 문구는 기록으로 남긴다. 계약 밖이던 새 공개·internal 멤버의 목록은 IC-21o. **덧붙임이 아닌 바뀜**(영향 분석은 IC-21o 끝 "지운·바뀐 멤버"): `ClipPlanner.Timing`의 `distance` `int` → `float`(064, IC-21c), `WindowBase.HandleInput`이 public abstract → public 비가상 + `protected abstract HandleWindowInput`(067), 067이 계약 초안과 다른 모양으로 만든 `LogLayout`·`NineSlice`·`UiChrome`(IC-21h를 코드에 맞춤), 066·067이 지운 옛 멤버(IC-21a 대체 행대로).
> **계약 동기화 15(SPIRITDEPTHS-091)**: 086 병합(2c92478) 뒤 본선에 들어온 070·085·087·088·089·092·093의 표면과 리뷰 086 2회차(W2-1~W2-3)·070·085·087·088·089·090 W-6·093의 "계약 갱신 필요", DECISIONS 2026-12-19 판정을 옮겼다(`git diff 2c92478..HEAD -- Scripts Core` 대조). **새 공개 멤버는 없다**(088·089·087의 캐시·풀·도우미는 모두 private). **뜻이 바뀐 공개 멤버 둘**(영향 분석은 IC-21o "지운·바뀐 멤버"): `BoardView.StatusDisplays(int)`가 새 목록 → 읽기 전용 살아 있는 보기(085), `BoardView.LiftOf(int)`가 다시 계산 → 마지막으로 그려진 값 읽기(093). 그 밖 동작 문구: IC-21g(085 `StatusDisplays`·`StatusJitterAp`·`StatusTintStrength`·`DazeDotsShown`, `LiftOf`, `SpriteCenter`의 떠 있는 종 들어올림, BoardLayers의 Front 렌더러와 HP 바 597~599), IC-21h(`UiChrome` 아트 경로의 P-51 채움 알파, 바쁨 표시 아트 프레임, 집중 표시 8U, P-54 테두리 중심·P-56 비행 크기 = 그려지는 보드 배율), IC-18 `WindowLayout.Toast`·`CursorHint`. Core 표면 변화 없음.
> **시간 배율의 예외(리뷰 062 W-10, contract-12)**: `FxSettings.TimeScale`(시험 전용)은 `EventPlayer.Tick`과 무대 시계(`TransitionDirector.Advance(dt × TimeScale)`, 프레임 2단계)·`AppServices.FxTime`에 곱한다. `Fader`·`Flash`·`Banner`·`Board`·`Sound`의 `Tick`은 프레임 dt 그대로다(보드의 대기·달리기 시계와 소리 논리 시계도) — 그래서 TimeScale ≠ 1이면 카드의 검은 프레임과 페이더 곡선이 어긋난다. TimeScale은 시험에서만 1이 아니므로 그대로 둔다(시험이 필요하면 그때 페이더도 배율을 받게 하는 계약 작업).

### IC-21a IC-18에서 대체되는 것 (계약 동기화 12)

| IC-18의 옛 계약 | 대체 | 작업 |
|---|---|---|
| 프레임 순서 2·3단계(입력이 오면 재생 중이면 `FinishAll`) | IC-21d 새 프레임 순서(입력 막음 판정 하나, 런 종료 문, 입력 버퍼, `FinishAll`은 창을 여는 입력·화면 전환만) | 058 |
| `EventPlayer.NormalMoveSeconds 0.12`·`FastMoveSeconds 0.06`·`AttackSeconds 0.2`·`HitPoint 0.6`·`HpSeconds`·`FaintSeconds`·`MoveSeconds` setter | IC-21c 클립 모델(`ClipPlanner`, PRESENTATION §1.9 시간표), `Fast` 속성 | 058(이동), 060(공격 등) |
| `InputMapper.TryWindow`의 고정 창 키(I·P·L·Esc·X), `Map`의 고정 키(R = 쉬기, Q/E/Z/C 대각), `ClickCommand` | IC-21e `KeyMap`(F-024 키 표 29동작) + IC-21d `InputMapper.Resolve`(F-028 클릭 규칙 1~6) | 058(키 표·누르고 걷기), 059(클릭 규칙·새 명령) |
| **창·커서의 고정 키**(`CursorWindow`의 `Alpha1..3`·`Tab`·방향 키, `LogWindow`의 `L`, `BagWindow`의 `I`, `PartyWindow`의 `P` 등 — 리뷰 057 R-7) | 창·커서 `HandleInput`은 **`Services.Keys`로 동작을 찾는다**(`KeyMap.Pressed`, IC-21e): 창 닫기 = 그 창을 여는 동작의 키, 커서 방향 이동 = 이동 동작 여덟의 키 + 숫자패드, "다음 후보" = `NextTarget` 동작의 키, 기술 조준 확정 = 그 기술 동작(`Skill1..3`)의 키. **고정으로 남는 것**: Esc, Enter·숫자패드 Enter(확정), 숫자패드 1~9(방향), Backspace·Delete, 마우스(F-027 5). 시험(058, `GP/Windows/KeyTests`): `Services.Keys`에서 `Log` 칸 1을 K로, `NextTarget` 칸 1을 V로 바꾼 뒤 K → 로그 창 열림, 다시 K → 닫힘, L → 아무 일 없음, 조준 중 V → 다음 후보, Tab → 아무 일 없음 | 058 |
| `InputReader`의 고정 키 목록, `InputFrame.KeyBits`(누른 키만) | IC-21d `GameKey` 확장 + `KeySet` 눌림·누르고 있음·뗌, 마우스 누름/뗌 | 058 |
| `SoundBoard.BeginStep`의 "단계당 한 번" 거름, `SfxFor` | IC-21f 클립당 한 번 + 0.04초 거름, `SfxTable.For`(PRESENTATION §9.2) | 060(틀·전투), 064(전체 표) |
| `SoundBoard.MusicFor`·`PlayMusic` 즉시 바꿈 | IC-21f `MusicDirector`(페이드·교차·낮춤·곡 목록·예약)·`SoundBoard.Prewarm` | 062 |
| AD-64 HUD 기술 버튼의 `Player.FinishAll()`, 상시 커서의 기술 키 1~3 가로채기(재생 중에도) | 기술 키·기술 버튼은 **날 입력**: 입력 가능 시점이면 바로 `CursorWindow.TrySkill`, 아니면 버퍼(IC-21d `Execute`). 조준은 입력 가능 시점에 열린다(`FinishAll` 없음 — F-027 2, 리뷰 057 R-13). 커서의 기술 키 가로채기는 `Player.InputReady`일 때만 | 058 |
| `LearnChoiceWindow`·`ItemChoiceWindow`의 `IsOpen => Pending != null` | `IsOpen => Pending != null && Ctx.ChoiceAllowed` — `WindowContext.ChoiceAllowed` = `!Player.Blocking`(058) `&& !Banner.HoldsChoice`(062가 더함). 선택 창은 그 걸음의 재생(성장 연출 포함)과 보스 배너가 끝난 다음 프레임에 열린다(P-22, F-029 5·AC-07) | 058, 062 |
| `HudTexts.LogText`의 `RejectLine(session.LastResult)` | IC-21d `NoticeBoard`(로그 자리 한 줄: 거부 사유 줄·꽁꽁 동료 줄·계단 도착 안내) | 059 |
| `UiLayout.BoardSafeArea`(HUD 패널을 피하는 사각형)와 `CameraRig`의 `UiLayout` 참조, `GP/Board/CameraRigTests` T028(HUD가 안전 영역과 겹치지 않음) | IC-21h `UiZoom.BoardSafeArea`(P-60 사각형 하나 (0, 28, W − 34, H − 60) up). 058이 `CameraRig`를 `UiZoom`으로 바꾸고 `UiLayout.BoardSafeArea`는 `UiZoom.BoardSafeArea`를 부르게 하며(호출자 `InfoTooltipLayer`·`InfoTests`는 그대로 통과), T028을 "주인공 칸 중심 = 안전 영역 중심(P-07 AC-02)"과 "보스 바가 보여도 목표 불변(P-60 AC-05)"으로 **다시 쓴다** — 로그·파티 패널은 P-60이 겹침을 허용하므로 HUD 겹침 단언은 지운다(HUD 배치는 067의 P-60 AC-01이 단언) | 058 |
| `UiRoot.Scale`·`FontSizeFor`(1280×720 기준 소수 배율), `UiLayout.Scale` | IC-21h 정수 UI 줌 `UiZoom.U`(P-50, 071 식). 옛 함수는 067이 지운다(호출자를 모두 바꾼 뒤) — **[본선 067] 지움**(`UiRoot`·`UiLayout` 둘 다, 계약 동기화 14) | 058(함수), 067(전환) |
| `BoardView.Order*` 상수 6개, `RememberedPercent`, `AnimFrameSeconds`, `NumberSeconds/NumberRise`, `FloorVariantCount 2`·`FloorVariants`(Cosmetic 흐름) | IC-21g `BoardLayers` 11층, 부드러운 안개, 클립 프레임, 떠오르는 글자(P-13), `Autotile.CellHash` 변형(IC-20a) — **[본선] 모두 지움**(`ShowNumber`·`FloorVariants`·`FloorVariantCount`·`RememberedPercent`는 066, 계약 동기화 14) | 058(층 상수), 060, 066 |
| `CameraRig.Follow`(즉시·가장자리 자름) | IC-21g 지수 따라가기(목표 = 주인공 **그림** 위치)·흔들림·보기 덮어쓰기·확대·둘러보기, **가장자리 자름 없음**(P-07) | 058, 059(보기), 060, 068 |
| 설정 창 7줄(`RowCount = 7`) | 11줄(PRESENTATION §1.8) + 키 설정 화면(P-67) — [본선 067] 줄 번호 상수 `RowBgm 0`·`RowSfx 1`·`RowSpeed 2`·`RowHoldWalk 3`·`RowScreenFx 4`·`RowGrid 5`·`RowFullscreen 6`·`RowGuides 7`·`RowGuidesReset 8`·`RowKeys 9`·`RowClose 10`(시험은 숫자 대신 이 상수를 씀) | 067 |
| ShotTour 장면 목록 | IC-21j(새 장면 8개) | 060·062·064·066·067·068 |

옛 멤버를 지우는 작업은 그 멤버의 모든 호출자·시험을 같은 커밋에서 바꾼다(지울 수 없으면 `[Obsolete]` 없이 남겨 두고 완료 보고에 적는다).

### IC-21b 연출 바탕 (`Scripts/Fx/`, 네임스페이스 `SpiritDepths.Runtime.Fx`)

```csharp
public enum EaseKind { Linear, InQuad, OutQuad, OutCubic, InOutSine, OutBack }      // 058. PRESENTATION §1.2 (OutBack s = 1.70158)
public static class Ease                                                               // 058. 순수 — dotnet 아닌 PlayMode에서 시험(Runtime 어셈블리)
{
    public static float Apply(EaseKind kind, float t);                 // t를 0..1로 자른 뒤 곡선 값
    public static float Exp(float current, float target, float k, float dt);   // current + (target − current)(1 − e^(−k·dt)), dt ≤ 0 → current
    public static float Pulse(float time, float period);               // 0.5 − 0.5·cos(2π·time/period), period ≤ 0 → 0
}
public sealed class Tween                                                              // 058
{
    public Tween(float from, float to, float seconds, EaseKind ease, float delay = 0f);   // seconds ≤ 0 → 바로 끝
    public float Value { get; }  public bool Done { get; }  public float Elapsed { get; }
    public void Tick(float dt);  public void Finish();
}
public sealed class FxRandom                                                           // 058. 연출 무작위(입자 방향·피치 흔들림·흔들림 방향, PRESENTATION §1.7) — Core 굴림 아님
{
    public FxRandom(ulong seed);   // GameApp이 Boot에서 seed = 1로 하나 만든다(AppServices.FxRandom) → 시험 재현. Core Util.Pcg32를 감쌈
    public float Range(float min, float max);  public int Below(int n);
}
public sealed class FxSettings                                                         // 058. 연출 설정의 한곳(AppServices.Fx). 설정 적용(IC-21k)이 씀
{
    public bool Fast { get; set; }                       // 이동 연출 속도 빠름(막음 클립 ×0.5, 최소 1/60)
    public ScreenFxLevel ScreenFx { get; set; }          // Core 열거형(IC-19d — 058이 Core에 만든다, AD-81). 흔들림 ×1/×0.5/0, 번쩍임 ×1/×0.6/×0.3
    public float ShakeScale { get; }  public float FlashScale { get; }
    public float TimeScale { get; set; } = 1f;           // 시험 전용(F-027 "버퍼 시험 키 타이밍" — 클립을 늘릴 때). 연출 dt에 곱함
}
public sealed class ScreenFader : IUiLayer                                             // 058. Order 890(모든 화면·창·알림·배너·번쩍임 위, P12 오류 화면 900 아래)
{
    public float Alpha { get; }  public bool Busy { get; }
    public bool FadeOut(float seconds, Action atBlack);   // 0 → 1, 끝 프레임에 atBlack 한 번. Busy면 무시하고 false
    public bool FadeIn(float seconds);                    // 1 → 0. Busy면 무시하고 false
    public bool Transition(float outSeconds, Action atBlack, float inSeconds, float holdSeconds = 0f);   // P-01: 모든 화면 전환의 한 길(ScreenFlow가 부름).
                                                          // **Busy인 동안 온 요청은 무시하고 false**(P-01 AC-06: "타이틀로" 두 번 → 전환 한 번). holdSeconds = 검은 채 머묾(058 — "타이틀로" 0.10)
    public bool Transition(float outSeconds, Action atBlack, float inSeconds, float holdSeconds, Action atFadeIn);   // 062: 밝아짐이 시작하는 프레임에 atFadeIn 한 번(타이틀 곡 요청 등)
    public void SetBlack();  public void Clear();         // 058: 바로 알파 1(Boot·카드 시작) / 바로 알파 0·진행 없음
    public bool InAtBlack { get; }  public int BlackCount { get; }   // 058: atBlack 콜백 안 / 검게 된 횟수(시험)
    public const string ItemName = "screen-fader";  public const int LayerOrder = 890;
    public void Tick(float dt);                           // GameApp 프레임 **2단계**(프레임 dt 그대로 — TimeScale 없음, IC-21 머리)
}
public sealed class ScreenFlash : IUiLayer                                             // 060. P-12 화면 번쩍임 덮개 하나. Order 700(배너 600 위, 페이더 890 아래). AppServices.Flash
{
    public float Alpha { get; }  public Color32 Color { get; }   // 시험: 지금 덮개 알파·색(P-12 AC-01·AC-04)
    public void Flash(Color32 color, float peak, float fadeSeconds);
        // 최고 알파 = peak × FxSettings.FlashScale. 그 값이 지금 Alpha 이상이면 (색·알파·사라짐)을 새 것으로, 아니면 무시("더 큰 쪽", P-12).
        // 알파는 fadeSeconds 동안 선형으로 0. peak × 배수 ≤ 0 → 무시
    public static float HurtSeverity(int lost, int remaining, int maxHp);   // P-12: s = min(0.35, 0.6·p·(1 − q/2)), p = lost/max, q = remaining/max. s < 0.05 → 0
    public void Tick(float dt);  public void Clear();     // Tick은 프레임 2단계, Clear는 화면 바뀜
}
public enum ParticleShape { Square, Cross3, Heart3 }
public enum ParticleFade { Linear, LateHalf, SizeSteps, CrossToDot, AtFloor }        // P-10 "사라짐" 열: 알파 선형 / 후반 50% 알파 / 크기 2→1→0 / 십자→점→없음 / 바닥에서
public sealed class ParticleSpec                                                       // 060. 불변. P-10 표 8종 + P-47 주변 4종이 정적 필드(Spark, Puff, Mote, Sparkle, Drip, Ember, Leaf, Heart, Spore, WallDrip, KilnEmber, VentDust)
{
    public string Kind { get; }                          // "spark"·"puff"·… (시험·로그용)
    public ParticleShape Shape { get; }  public int SizeAp { get; }  public int SmallSizeAp { get; }  public float SmallChance { get; }   // spark: 2 ap 60%·1 ap 40%
    public Color32 Color { get; }  public Color32? AltColor { get; }                  // ember: #FF9A3C·#FFD84A 번갈아
    public float SpeedMin { get; }  public float SpeedMax { get; }                     // ap/초
    public float ArcCenterDeg { get; }  public float ArcWidthDeg { get; }              // 처음 방향 부채꼴(0 = 동, 90 = 위). 360 = 모든 방향
    public Vector2 Gravity { get; }                                                    // ap/초² (위 +)
    public float SwayAp { get; }  public float SwayHz { get; }                         // mote ±3 ap 1.5 Hz
    public float LifeMin { get; }  public float LifeMax { get; }
    public ParticleFade Fade { get; }
    public float PulsePeriod { get; }  public float PulseMinAlpha { get; }             // 0 = 끔. 포자: 알파 0.5 ↔ 1, Ease.Pulse(1.0초)(P-47)
    public ParticleSpec WithColor(Color32 c);  public ParticleSpec WithArc(float centerDeg, float widthDeg);   // 피격 불티 100° 부채꼴(P-10)
}
public readonly struct ParticleView { public string Kind { get; }  public Vector2 Position { get; }  public Vector2 Velocity { get; }  public float Alpha { get; }  public int SizeAp { get; }  public bool Ambient { get; }  public Pos? SourceCell { get; } }
public sealed class ParticlePool                                                       // 060. 보드 월드 공간 SpriteRenderer 풀(BoardLayers.Effect)
{
    public const int CombatCap = 96, AmbientCap = 48;    // PRESENTATION §1.7 — 넘으면 그 종류에서 가장 오래된 것부터 지움
    public ParticlePool(Transform parent, SpriteBank sprites, FxRandom random);
    public int CombatCount { get; }  public int AmbientCount { get; }
    public int CombatSpawned { get; }  public int AmbientSpawned { get; }   // 만든 수 누적(상한으로 지운 것 포함) — P-47 AC-01 "생성 수"
    public IReadOnlyList<ParticleView> Live { get; }                        // 시험: P-10 AC-02 처음 속도 방향 등
    public void Burst(ParticleSpec spec, Vector2 worldPos, int count, bool ambient = false, Pos? sourceCell = null);
    public void FadeCell(Pos cell, float seconds);       // 066: 그 칸에서 난 주변 입자(SourceCell == cell)를 seconds 동안 사라지게(P-47 0.20초)
    public static int HitSparkCount(int damage, int maxHp, int matchup);   // P-10: clamp(round(9·√(피해/최대HP)), 2, 9), 유리 +3(≤ 12)·불리 −1(≥ 2), 반올림 0.5 올림
    public void Tick(float dt);  public void Clear();   // Clear = 층 바뀜·화면 바뀜(§1.5)
}
public sealed class ShakeState                                                         // 060. 순수(시험): P-11
{
    public void Add(float magnitudeAp, float seconds);    // 겹치면 큰 쪽
    public Vector2Int Offset { get; }                     // 정수 ap, 1/30초마다 다시 뽑음(FxRandom), 크기 × FxSettings.ShakeScale
    public void Tick(float dt, FxRandom random, float scale);
}
public enum FloatSize { Small, Normal, Big, Word }
public sealed class FloatingText { public int CreatureId { get; }  public Pos Cell { get; }  public string Text { get; }  public Color32 Color { get; }  public FloatSize Size { get; }
                                   public Vector2 World { get; } /* 지금 아래 가운데 월드 위치(쌓기·떠오름 적용) */  public float Age { get; }  public float End { get; }  public float Alpha { get; } }
public sealed class FloatingTextLayer                                                  // 060. P-13 모델 + 숫자 그리기
{
    public const float Life = 1.0f, RiseAp = 16f, FadeSeconds = 0.5f, PushedEnd = 0.70f, StackGapAp = 2f;  public const int MaxPerCreature = 4;
    public void Show(int creatureId, Pos cell, Vector2 spriteTopWorld, string text, Color32 color, FloatSize size);
        // 보이는 생물만(§1.6 — 부르는 쪽이 거름). 같은 생물(없으면 같은 칸)은 위로 쌓고 E = min(E, 지금 + 0.70), 5번째부터 가장 오래된 것을 지움(P-13)
    public IReadOnlyList<FloatingText> Items { get; }    // 시험: P-13 AC-01~07은 이 모델로 단언(글자 픽셀이 아님)
    public int Count { get; }  public void Tick(float dt);  public void Clear();
}
public sealed class FloatingWordLayer : IUiLayer                                       // 060. P-13 **낱말**(Size == Word)의 그리기 길 — IMGUI 글(리뷰 057 R-9)
{
    public const int Order = 150;                        // 화면 100 위, HUD 200 아래(HUD·창이 낱말을 덮음). 카드·무대 동안은 페이더가 덮음
    public FloatingWordLayer(FloatingTextLayer model, Func<Vector2, Vector2?> worldToGui);   // worldToGui = BoardView.WorldToGui(카메라가 없으면 null → 그 낱말은 그리지 않음)
    // Build: Items 중 Word마다 UiItem(Label) 하나 — Text, TextColor = 색, Alpha = 알파, FontPx = max(8, 7 × Z), Outline = true(1 화면 픽셀 #1B1426, 8방향),
    //   Rect = 글 폭(TextMeasure, IC-21h) × FontPx, 아래 가운데 = worldToGui(World). 글꼴 = UiRoot.Font(KoreanFont, 없으면 IMGUI 기본 글꼴 — CI에서도 모델·항목은 같음)
}
public sealed class Banner : IUiLayer                                                  // 062. P-22: Order 600(알림 500 위, 번쩍임 700·페이더 890 아래). AppServices.Banner
{
    public bool Showing { get; }  public string Kind { get; }  public float Elapsed { get; }   // Kind = "boss_wake"·"boss_phase"·"boss_defeat"·"boss_final"(P-22 표 행).
                                                         //   **패배 줄은 배너가 아니다**(062 contract-10, PRESENTATION §14.1 36): P-23 "작은 빛이 잠들었어요"는 `ResultScreen`이 무대 시계로 그린다.
                                                         //   그래서 `BossBanners.DefeatedKind`("defeat")는 쓰이지 않는 상수다 — 지금은 남겨 둔다(IC-21n). 뒤에 `BossBanners.cs`를 고치는 작업이 그때도 호출자가 없음을 grep으로 확인하면 지워도 된다(완료 보고에 적음)
    public bool BlocksInput { get; }                     // 지금 큰 배너가 **무대 배너**(BannerSpec.Stage — 벼락종게 격파)이면 참. 보스 배너(깨어남·2페이즈·둔덕어미 격파)는 거짓.
                                                         //   패배 무대 동안 배너는 입력을 막지 않는다(막는 것은 `TransitionDirector.BlocksInput`)
    public bool HoldsChoice { get; }                     // 보스 배너가 대기 중이거나 보이는 중이면 참. 배너가 끝난(알파 0) 프레임에도 참이고 **다음 Tick에서 거짓**
                                                         //   → 선택 창은 배너가 끝난 다음 프레임에 열린다(P-22 AC-05). EndNow → 바로 거짓
    public void QueueBoss(BannerSpec spec);              // 062: StepFinished에서(아래 IC-21i). 다음 Tick 프레임이 배너 0초(그 프레임 dt는 더하지 않음). 이미 큰 배너가 보이면 그것은 0.20초 동안 사라짐
    public void Show(BannerSpec spec);                   // 즉시 0초(무대 배너 — TransitionDirector)
    public void Notify(BannerSpec small);                // 작은 알림 배너(새 동료·진화): 줄을 서서 앞의 것이 사라진 뒤
    public IReadOnlyList<BannerLine> Lines { get; }      // 시험: 보이는 줄마다 (문구, 알파, 색, 큰 줄 여부)
    public void EndNow();                                // **보스 배너만** 그 프레임에 지움(사라짐 연출 없음 — 0.20초 사라지는 중인 옛 배너 포함) + 대기 중 보스 배너 취소.
                                                         //   무대 배너·작은 알림은 그대로(P-22 1). 부르는 곳 둘 [본선]: IC-21d 3f(창을 여는 입력, FinishAll 뒤)와
                                                         //   **P-23 패배 시작 프레임**(`TransitionDirector` 패배 0초 — 073, PRESENTATION §14.1 30, AD-85)
    public void Clear();                                 // 화면 바뀜: 모두 지움
    public void Tick(float dt);                          // 프레임 2단계
}
public sealed class BannerSpec { public string Kind;  public string Title;  public IReadOnlyList<string> Lines;  public Color32 TitleTop, TitleBottom, LineColor, Tint;
                                 public float In, Hold, Out;  public bool Stage;  public bool Small; }   // 값 = P-22 표, 문구 = CONTENT §16.4·§16.5
```
- **IC-21b 표면 덧붙임(060·062, [본선])**: `ParticleShape.Tall`(키가 두 배인 방울 — drip·wall_drip), `ParticleSpec.BothSides`(입자마다 부채꼴을 좌우로 뒤집음 — leaf)·`HeightOf(int sizeAp)`(Tall이면 2 × 크기), `ParticleView.HeightAp`(와 그 8인자 생성자 — 7인자 생성자도 그대로), `FloatingTextLayer.ShowAbove(…)`(Show와 같은 인자 — P-08 "숫자 위에 쌓임": 같은 생물의 살아 있는 글자 위(+2 ap)에 놓고 밀거나 줄이지 않음, 생물마다 4개 한도는 그대로)·`Zoom`·`HeightAp(FloatSize)`, `Fx.FxColors`(P-13·P-14·P-10 색 상수 한 곳 + `Hex`·`Light`), `BannerSpec.Total`(In + Hold + Out)·`Notify(kind, text, color)`·`SmallLineDelay`, `BannerLine`(Text·Alpha·Color·Big·Kind), `Banner.Queued`·`TitleBottomName`(제목 아래 반 띠 — 062 W-2, `UiItem.Clip`으로 그림)·`TitleAlpha`/`SmallAlpha`·크기 상수, `FxSettings.BlockingSeconds(float)`(빠름 적용 길이 — `EventPlayer`가 씀). 목록 전체는 IC-21n.
- **IC-21b 덧붙임(064·077·081 [본선], 계약 동기화 14 — `Scripts/Fx/ParticlePool.cs`·`ParticleSpec.cs` 대조)**:
  - `ParticleSpec` 정적 필드 9개 더(064): `StatusEmber`·`StatusDrop`·`StatusSand`·`StatusLeaf`·`StatusSweat`(P-29 상태 입자)·`IceShard`·`RiseSparkle`·`MudBubble`·`OrbTail`. 도우미 `WithSpeed(float min, float max)`(속도 범위만 바꾼 사본)·`Named(string kind)`(종류 이름만 바꾼 사본, null → 그대로) — 기존 `WithColor`·`WithArc`와 같은 불변 사본 규칙.
  - `ParticlePool.EmitAt(ParticleSpec spec, Vector2 worldPos, Vector2 velocity, float life = 0f)`(064): 부채꼴 대신 준 속도(ap/초, 위 +)로 **전투** 입자 하나 — 모이는 넋(P-33 진화·P-35 순간이동), 기둥 반짝임(P-34). 상한 규칙은 `Burst`와 같고, `life ≤ 0` → spec의 수명 범위. spec null → 아무것도 안 함.
  - `ParticlePool.SparkleFrameAt(ParticleFade fade, float u)`(077, public static): 십자→점 사라짐(`CrossToDot`) 입자의 `fx_sparkle` 그림 장 — 수명 비율 u(나이 / 수명)가 **< 0.5 → 0**(십자), **0.5 ≤ u < 0.65 → 1**(흐린 십자), **그 밖 → 2**(점 — 입자 크기는 u ≥ 0.8에서 0이라 더 그려지지 않음). 다른 `fade`는 늘 0. 장 순서(십자·흐린 십자·점)는 DECISIONS 2026-12-14 065 판정이고, **0.65 경계는 065 리뷰 제안에서 온 구현 값**이다(PRESENTATION·DECISIONS에 없음 — 리뷰 077 W-E. 기획이 값을 정하면 이 함수만 고침). 그림 경로는 `Cross3` 모양이고 시작 크기 ≥ 3이며 뱅크에 `fx_sparkle`이 있을 때만이고(장 번호는 그 그림의 장 수 − 1로 자름), 아니면 지금의 코드 무늬(P-10 크기 2→1→0)다. `fx_heart`는 `Heart3`이고 크기 ≥ 3일 때 그 그림 한 장.
  - **`ParticleView.SizeAp`·`HeightAp`(`ParticlePool.Live`)의 뜻 바뀜(081 — 리뷰 077 W-G, 시그니처 그대로)**: **그려지는 크기**다. `fx_sparkle` 그림 경로에서 장 0·1(십자)이면 3(시작 크기), 장 2(점)이면 1, `HeightAp = spec.HeightOf(SizeAp)`. 그 밖의 입자는 지금처럼 입자 크기. (081 전에는 그림 경로의 0.5 ≤ u < 0.65에서 SizeAp 1을 보고했지만 3×3 장 1이 그려졌다.)
- **연출 시계(058)**: `AppServices.FxTime`(double, 초) = `ProcessFrame`마다 `dt × FxSettings.TimeScale`를 더한 값(앱 시작 0). 바쁨 표시 각도(P-61)·타이틀 팁(P-63)처럼 "앱 시간"이 필요한 곳은 이것을 읽는다. `WindowContext.Clock`의 기본값도 058부터 `() => (float)S.FxTime`(시험이 바꾸는 길은 그대로).
- 모든 Fx 객체는 `AppServices`가 소유한다: `Fx`(FxSettings), `FxRandom`, `Fader`(058), `Flash`(060), `Particles`·`FloatingText`·`Shake`(060, 보드 쪽은 `BoardView`가 들고 `AppServices`는 참조만), `Banner`(062). 생성 순서는 `GameApp.Boot` → `AppWiring.Install` 전(설치 파일이 쓸 수 있게).
- 겹침(N) 연출 객체(입자·떠오르는 글자·물결·사라짐·작은 알림)는 입력으로 끊기지 않고, 층 바뀜(보드가 새 층을 그리는 프레임)·화면 바뀜에만 `Clear()`된다(PRESENTATION §1.5). **예외는 보스 배너 하나**: 창을 여는 입력의 `FinishAll` 뒤 `Banner.EndNow()`가 지운다(P-22 1).
- **떠오르는 숫자(Small·Normal·Big)와 "..."**는 `PixelFont` 그림(보드 `BoardLayers.AboveFog`, 월드 공간)으로 그린다: 글꼴 한 칸 = 화면 픽셀 Small Z, Normal floor(1.5Z), Big 2Z, 외곽선 1 화면 픽셀 #1B1426(P-13 AC-04). 060이 `PixelFont`에 `.`·`+`를 더한다(067이 나머지 문장 부호). **낱말(Word)**은 픽셀 글꼴에 없는 한국어라 `FloatingWordLayer`(IMGUI)로 그린다 — 미리 그린 낱말 그림은 없다(P-13).
- **번쩍임 호출자**: 060 피해 번쩍임(P-12, 주인공만, 공격이면 `Impact`·아니면 `HpChanged` 클립 시작), 062 보스 페이즈 전환·보스 격파(P-24), 064 진화·영입·되살아남·순간이동·지도 부적(P-32·P-33). 색·최고 알파·사라짐은 P-12 표.

### IC-21c 재생: 클립 모델 (`Scripts/Gameplay/`)

```csharp
public enum ClipClass { Blocking, Overlay, Stage }          // 058. PRESENTATION §1.5 막음(B)·겹침(N)·무대(S)
public sealed class Clip                                    // 058. 한 단계 결과를 나눈 재생 단위(불변)
{
    public ClipClass Class { get; }  public string Kind { get; }      // Kind = "move"·"melee"·"bolt"·"beam"·"burst"·"self"·"summon"·"faint"·"teleport"·"throw"·"recruit"·"evolve"·
                                                                      //   "levelup"·"revive"·"release"·"boss_wake"·"boss_phase"·"boss_defeat"·"trap"·"floor"·"defeat"·"victory"·"instant"(PRESENTATION §1.9 행 이름)
    public float Seconds { get; }                           // 보통 속도 길이. 빠름이면 Blocking만 ×0.5(최소 1/60) — EventPlayer가 적용
    public float ImpactAt { get; }                          // 타격 순간(초, 클립 시작부터). 타격이 없으면 −1. melee 0.10, bolt = 발사 + 비행, burst = 퍼짐 끝 등(§1.9)
    public IReadOnlyList<GameEvent> Events { get; }         // 이 클립이 맡은 이벤트(시간순). 모든 이벤트는 정확히 한 클립에 든다
    public int Id { get; }                                  // 재생 순 일련번호(소리 "클립당 한 번" 거름 키, IC-21f)
}
public static class ClipPlanner                             // 058이 만들고 060·062·064가 규칙을 더한다(같은 파일, 순서대로). 순수(World 읽기만) — PlayMode 시험 대상
{
    public static IReadOnlyList<Clip> Plan(StepResult r, World w, ClipVisibility vis);   // vis = 재생 시작 때 보드가 보여 주는 생물·칸(§1.6)
}
public sealed class ClipVisibility                          // 058. 재생 시작 때의 보임(PRESENTATION §1.6) — BoardView.Visibility()가 만든다
{
    public bool CreatureShown(int id);                      // 보드에 그려져 있음(파티원은 언제나)
    public bool CellVisible(Pos p);                         // World.IsPartyVisible(재생 시작 때 값)
}
public sealed class EventPlayer                             // IC-18 대체(058). 재생만 — Core를 부르지 않는다
{
    public const float MoveSeconds = 0.10f;                 // P-02 이동 클립(모든 이동자 함께)
    public EventPlayer(BoardView board, FxSettings fx);
    public Func<World> WorldSource { get; set; }
    public event Action<StepResult> StepStarted;            // 단계 시작(HUD·GuideToast — 지금처럼 AppServices.StepPlayed)
    public event Action<Clip> ClipStarted;                  // 060부터: 소리(타격 없는 소리)·보드 클립 시작. **보스 곡 요청·보스 바도 여기서**(062 — 아래 "건너뛴 클립")
    public event Action<Clip> Impact;                       // 060: 타격 순간(소리·떠오르는 숫자·하얀 번쩍임·입자·화면 번쩍임이 함께, P-08). ImpactAt < 0이면 없음
    public event Action<GameEvent> EventStarted;            // 호환: 클립 시작 때 그 클립의 이벤트마다(기존 구독자). 소리는 ClipStarted/Impact로 옮긴다(060)
    public event Action<StepResult> StepFinished;           // 단계의 모든 Blocking/Stage 클립이 끝난 프레임(보드 동기화·버림 판정·보스 배너 대기·RunEnded → 결과 흐름)
    public bool Busy { get; }                               // 클립(겹침 포함)이 돌거나 대기 단계가 있음
    public bool Blocking { get; }                           // Blocking·Stage 클립이 돌거나 대기 단계가 있음 — **입력 가능 시점 = !Blocking**(F-027 2), 바쁨 표시(P-61)
    public bool InputReady { get; }                         // = !Blocking
    public bool Finishing { get; }                          // FinishAll 호출 안에서만 참 — ClipStarted 구독자가 애니메이션 대신 끝 상태로 놓을 때(보스 바 P-22 AC-08)
    public Clip Current { get; }                            // 지금 Blocking/Stage 클립, 없음 null
    public bool StageActive { get; }                        // 지금 Stage 클립이 Stage 호스트에서 돌고 있음
    public int StepsFinished { get; }
    public void Enqueue(StepResult r);                      // null 무시. 클립 계획은 그 단계가 시작될 때(앞 단계 동기화 뒤의 보드 기준)
    public void Tick(float dt);                             // dt × FxSettings.TimeScale. 길이 0 클립은 그 호출 안에서 끝남
    public void FinishAll();                                // **창을 여는 입력·화면 전환에서만**(F-027 2): 대기 단계까지 모두 끝까지 — 시작하지 않은 클립도 모두 ClipStarted·Impact를
                                                            //   한 번씩 거치고(소리 거름 적용) StepFinished가 차례로 난다. 겹침 연출도 끝남. Stage 클립에는 `Stage.FinishNow()`
                                                            //   (라우터는 무대가 입력을 막는 동안 FinishAll을 부르지 않는다 — 화면 전환만 부름)
    public void Clear();                                    // 재생 없이 버림(AttachHost·새 런)
    public IStageClipHost Stage { get; set; }               // 062: 무대 클립(층 이동 카드·패배·승리)을 넘겨받는 곳. null이면 무대 클립 길이 0(062 전)
}
public interface IStageClipHost                             // 062가 구현(UI/Screens TransitionDirector). EventPlayer는 무대 클립을 여기에 넘기고 Done을 기다린다
{
    void Begin(Clip clip, StepResult step);
    bool Done { get; }
    bool BlocksInput { get; }                               // 무대가 도는 동안 참(층 카드·지역 이야기·패배·승리 — F-027 2 "입력을 받지 않는 화면")
    bool HandleInput(InputFrame f);                         // 그 무대의 고정 입력만: 지역 이야기 "계속"(Enter·Space·왼쪽 클릭, 안내가 나타나는 1.60초부터 — 페이더 알파와 무관, P-01 예외·F-029 4).
                                                            //   먹었으면 true. 그 밖의 입력은 false(라우터가 버림)
    void Tick(float dt);
    void FinishNow();                                       // 화면 전환이 부르는 FinishAll 경로에서만(입력은 무대를 끝내지 않는다 — F-027 2)
}
```
**클립 나누기 규칙(058이 이동·즉시, 060이 전투·기절·광역·생물 클립, 062가 무대·보스, 064가 나머지)**:
1. 한 단계의 이벤트를 차례로 읽으며, 보이지 않는 대상의 이벤트(§1.6)와 연출 없는 이벤트(VisionChanged·LogLine·ExpGained 등, PRESENTATION §9.2 "없음")는 앞 클립에 붙인다(길이 0 기여).
2. **이동 클립(P-02)**: 연속된 `CreatureMoved(Step|Swap)`(사이의 연출 없는 이벤트 포함)는 **하나의 0.10초 막음 클립**이다 — 주인공·동료·야생이 함께 움직인다. 같은 생물이 두 번 나오면(빠른 종 0.5 이동) 두 번째부터 다음 이동 클립.
3. 공격·기술·광역(P-08·P-16): `MoveUsed` + 그 기술의 `AttackResolved`·`HpChanged`·`StatusApplied`… = 한 클립, 타격 순간에 모든 대상이 함께 맞는다. 길이·타격 순간은 §1.9 표.
4. `FloorEntered` → 무대 클립 "floor"(062, P-20). `RunEnded(Defeat)` → "defeat"(P-23). `BossDefeated` + 마지막 보스 → "victory"(P-25 — 그 앞의 벼락종게 격파 배너도 이 무대 안, `BannerSpec.Stage`).
5. 보스 깨어남·2페이즈·격파(P-24)는 막음 클립 "boss_wake"·"boss_phase"·"boss_defeat"(062). **보스 배너(P-22)는 클립이 아니다** — 단계 재생이 끝난 다음 프레임에 `Banner`가 띄운다(IC-21i).
6. 그 밖 이벤트별 클립과 겹침 연출은 PRESENTATION 해당 P-xx(§9.2 표 순서대로 064가 채움). 해당 규칙이 아직 없는 이벤트는 "instant"(길이 0).
- **입력이 클립을 자르지 않는다**(P-03). 버퍼가 찬 동안의 재생 배율은 1×(F-027 2, PRESENTATION P-03).
- 단계 끝 `BoardView.SyncFromWorld`는 지금처럼(연출이 틀려도 최종 화면 = 규칙).
- **건너뛴 클립의 기준 시각(P-22 AC-08, 062)**: 보스 곡 요청(깨어남 `bgm_boss` 페이드인 0.50, 10층 2페이즈 `bgm_boss_finale` 기본 교차, 격파 페이드아웃 3.0과 5층 예약 +4.30)과 보스 바 상태는 **그 보스 클립의 `ClipStarted`**에서 한다. `FinishAll`이 시작하지 않은 보스 클립을 건너뛰면 그 클립의 `ClipStarted`가 FinishAll 프레임에 나므로 그 프레임이 0초가 된다. 보스 바는 `Player.Finishing`이면 내려오는 0.25초 없이 끝 상태(2페이즈를 건너뛰었으면 2페이즈 초상, 붉은 깜빡임 없음). 격파 클립을 건너뛰었으면 보스 바는 그 프레임에 없다 — 보이는 HP 규칙 전체는 IC-21i "보스 바"([본선 068]).
- **060이 정한 클립 나누기 규칙(리뷰 060 M-1, [본선])**: ① 자기·소환 클립("self"·"summon")은 **자기 효과만** 맡는다 — 그 `MoveUsed`와 같은 시각의 이벤트 중 사용자 자신, 그때의 동료 대상, 그때 그것이 소환한 생물의 이벤트. 같은 걸음의 다른 사건(야생의 공격 등)은 다음 클립으로 간다. ② **숨은 전투 클립**(사용자·대상이 보이지 않아 타격 순간이 없는 클립)은 그 `HpChanged`·`StatusApplied`/`StatusResisted`를 클립 시작에 보인다. ③ 공격이 아닌 `HpChanged`(그을음 틱·회복 등)는 그 클립 시작에, 공격에 묶인 `HpChanged`는 타격 순간에 머리 위 HP 바를 바꾼다(`BoardView.SetHp`).
- **소리 길(060·062, [본선])**: `Gameplay.ClipSounds`(생성자 `(EventPlayer, Func<SoundBoard>, Func<World>)`, `Detach()`, 시험용 `static CuesFor(Clip, World, ClipVisibility, bool impact)`)가 `ClipStarted`·`Impact`를 구독해 `SfxTable.For`의 신호를 `SoundBoard.Play(cue, clip.Id)`로 낸다 — `AtImpact` 신호는 `Impact`에서, 나머지는 `ClipStarted`에서. **무대 클립(`ClipClass.Stage`)은 건너뛴다**: `FloorEntered`·`RunEnded`의 소리는 무대(`TransitionDirector`)가 낸다(PRESENTATION §9.2, §14.1 36). 떠오르는 글자의 문구·색은 `Gameplay.FloatTexts.TryFor(GameEvent, World, out FloatSpec)`(P-13 표의 한 곳, 낱말 상수 `MissWord`…`NewMoveWord`).
- **EventPlayer 덧붙임(058·060·062, [본선])**: `ClipTime`·`ClipLength`(지금 클립의 경과·빠름 적용 길이)·`ClipsStarted`(시작한 클립 수)·`StepVisibility`(재생 중인 걸음의 `ClipVisibility`, 없으면 `ClipVisibility.All()`)·`Flash`(피해·기절 번쩍임을 보낼 `ScreenFlash`, null = 없음)·`Fx`(읽는 `FxSettings`), 상수 `StatusDelay`(0.10)·P-11 흔들림·P-12·P-24 보스 상수·`BossSouls`, 낱말 별칭 `MissWord`… . `Clip`은 공개 생성자 `(ClipClass, string kind, float seconds, float impactAt, IReadOnlyList<GameEvent>)`, `Id`의 set은 internal. `ClipPlanner`의 공개 도우미: `KindOf(MoveShape)`, `IsCombat(string)`, `Timing(kind, distance, radius, ally, out seconds, out impact)`(§1.9 표의 한 곳), `IsSilent(EventKind)`, `IsBossWake(GameEvent, World)`, `IsStage(string)`, 시간 상수(`MeleeSeconds`… `BossDefeatSeconds = 1.00`).
- **064가 정한 클립 규칙·표면([본선 064], 계약 동기화 14 — 리뷰 064 "계약 갱신 필요")**:
  - **바뀐 시그니처**: `ClipPlanner.Timing(string kind, float distance, int radius, bool ally, out float seconds, out float impact)` — `distance`가 `int` → `float`(P-31 "유클리드 거리"). 거리 = 사용자 칸 중심에서 조준 칸(없으면 처음 맞은 생물) 칸 중심까지의 유클리드 칸 수 `ClipPlanner.Distance(Pos a, Pos b)`. 060의 int 인자로 부르던 호출은 암시적 변환으로 그대로 컴파일된다(값은 같음). 영향: 이 함수를 부르는 시험·`ClipPlanner` 안뿐이다.
  - 064가 만드는 Kind: Blocking `"teleport"`(보이는 생물 0.15초, 안 보이면 0)·`"throw"`(`ThrowSeconds(cells)` = clamp(경로 칸 / 10, 0.08, 0.35), 타격 = 끝)·`"recruit"`(성공 0.50·실패 0.30)·`"evolve"`(1.40)·`"revive"`(0.60, 그 걸음에 그 생물의 기절이 없으면 0.30 + 0.60 = 0.90)·`"release"`(0.90), `"trap"`(가시 함정 `SpikeTrapId` = `"trap_spike"`만 Blocking 0.15초·타격 0.05초 — 칸이 보이거나 파티원이 밟았을 때, 그 밖 함정은 겹침), 겹침 `"place"`·`"spawn"`·`"summon_rise"`·`"dispel"`. 시간 상수 `TeleportSeconds`·`TeleportArriveSeconds`·`ThrowMin`·`ThrowMax`·`ThrowCellsPerSecond`·`RecruitSeconds`·`RecruitFailSeconds`·`EvolveSeconds`·`ReviveSeconds`·`ReleaseSeconds`·`SpikeSeconds`·`SpikeImpact`. 위 Kind 목록의 `"levelup"`은 클립으로 만들지 않는다(레벨 업은 그 걸음의 다른 클립 안 보드 연출 — 코드에 그 Kind 문자열이 없음).
  - **무대 클립 뒤의 사건(리뷰 064 F-2)**: 무대 클립(floor·defeat·victory)은 **자기 사건만** 맡는다. 같은 걸음에서 그 뒤에 오는 연출 없는 사건은 앞 클립에 붙지 않고 새 **겹침 `"instant"`(0초)** 클립으로 간다 — 무대가 끝난 뒤 차례가 와 소리·보드 연출이 빠지지 않는다(DECISIONS 2026-12-14 064 F-2).
  - `ClipSounds.CuesFor(Clip, World, ClipVisibility, bool impact, StepResult step)` 오버로드(4인자는 `step` = null로 그대로): `step` = 그 클립의 걸음(SfxTable의 "걸음당 한 번" 규칙), 타격 순간이 없는 클립은 타격 신호를 클립 시작에 낸다. internal 6인자(`…, float scale` — 빠름의 클립 안 늦춤 비율)는 계약 아님.
  - `EventPlayer`(이제 `partial` — `EventPlayer.Moments.cs`): `PlayingStep`(지금 재생 중인 걸음, 없음 null), `Banner`(작은 알림 P-22를 보낼 곳 — `AppServices.Wire`가 넣음, null = 없음), `static float[] EvolvePulseWindows()`(P-33 진화 깜빡임의 흰 구간 [시작, 끝) 쌍, 빠름 전 클립 초), 상수 `EvolveFlashPeak`·`EvolveFlashFade`·`RecruitFlashPeak`·`RecruitFlashFade`·`ReviveFlashPeak`·`ReviveFlashFade`·`TeleportFlashPeak`·`TeleportFlashFade`·`MapFlashPeak`·`MapFlashFade`(P-12 표), `EvolveSwapAt`·`EvolvePulseFrom`·`EvolvePulseTo`·`EvolveSilhouette`, `DispelFadeSeconds`, `NotifyRecruit`·`NotifyEvolve`(배너 Kind), 색 `TeleportPurple`·`MapBlue`. internal `ScaleOf(Clip)`·`ClipPlanner.IsNotice(AiStateChangedEvent)`는 계약 아님.
  - **066이 더한 재생 → 보드 호출**: `MapRevealed` → `BoardView.OnMapRevealed()`(그때 드러난 칸은 직접 볼 때까지 지도 안개 P-42), `LightChanged` → `BoardView.SetLightBand(band)`(빛 헤일로가 그 사건이 재생될 때 바뀜, P-48).

### IC-21d 입력: 키·프레임·버퍼·라우터 (058, 059가 매핑·대상·이어 가기를 더함)

```csharp
public enum GameKey                                         // Systems. 058이 F-027 5의 키를 모두 덧붙인다. 프로필에는 **이름**(Enum.ToString)으로 저장 — 값 순서는 계약 아님
{
    // 기존 값 이름 그대로(Up, Down, Left, Right, W, A, S, D, Q, E, Z, C, Num1..Num9, Alpha1..Alpha9, Space, Enter, Escape, Tab, R, G, I, P, F, X, L, N, Y, F1..F4)
    // 덧붙임: 나머지 글자 B H J K M O T U V, Alpha0, F5..F12, Backquote, Minus, Equals, LeftBracket, RightBracket, Backslash, Semicolon, Quote, Comma, Period, Slash,
    //         Insert, Home, End, PageUp, PageDown, Backspace, Delete, Num0, NumPeriod, NumMultiply, NumDivide, NumPlus, NumMinus, NumEnter
    // `Greater`는 지운다 → `Period`(Shift+'.'도 Period, F-027 5 "수식 키는 따지지 않는다"). 쓰던 시험은 058이 바꾼다
}
public readonly struct KeySet : IEquatable<KeySet>          // Systems. GameKey 128개까지(ulong 둘)
{
    public bool Has(GameKey k);  public KeySet With(GameKey k);  public bool IsEmpty { get; }  public static KeySet Of(params GameKey[] keys);
    // 058 덧붙임 [본선]: Capacity = 128, Empty, Count, Without(GameKey), Union(KeySet), Except(KeySet), ==/!=, ToString
}
public readonly struct InputFrame                           // IC-18 대체(058)
{
    public KeySet Pressed { get; }   public KeySet Held { get; }   public KeySet Released { get; }   // 이 프레임에 눌림 / 누르고 있음(눌림 포함) / 뗌
    public Vector2 Mouse { get; }                           // GUI 좌표(왼쪽 위 원점, 화면 픽셀). 커서 그림·툴팁·끌기
    public Pos? HoverCell { get; }                          // 마우스 아래 보드 칸(클릭을 받는 UI 위면 null — UiRoot.HitTest, ClickThrough 항목은 건너뜀)
    public bool LeftDown { get; }  public bool LeftHeld { get; }  public bool LeftUp { get; }
    public Pos? ClickCell { get; }                          // **왼쪽 단추를 뗀 프레임**이고 누른 곳에서 끈 거리가 **8 × Z 화면 픽셀 이하**(반 칸 — P-65 "반 칸 넘게 끌면 둘러보기",
                                                            //   그래서 정확히 반 칸은 클릭, 리뷰 057 W-4)일 때만. 넘으면 끌기(068)이고 클릭 아님(F-027 8)
    public Pos? RightClickCell { get; }  public bool RightClick { get; }
    public float WheelDelta { get; }
    public bool AnyPress { get; }                           // 어떤 키 눌림·마우스 누름(뗌 아님) — 자동 행동 멈춤
    public bool AnyInput { get; }
    public static InputFrame None { get; }
    public static InputFrame Key(GameKey k);                // 같은 프레임 눌림 + 뗌(톡 누름 — 기존 시험 호환)
    public static InputFrame Hold(GameKey k, bool pressedThisFrame);   // 누르고 있음(누르고 걷기 시험)
    public static InputFrame Release(GameKey k);
    public static InputFrame Click(Pos cell);  public static InputFrame RightClickAt(Pos cell);  public static InputFrame Wheel(float delta, Pos? hover = null);
    public static InputFrame Drag(Vector2 from, Vector2 to, bool down, bool up);   // 068 끌기 시험
    // 058 덧붙임 [본선]: 전체 필드 생성자, Empty(= None), LeftPress(Pos)·LeftRelease(Pos)(누름과 뗌을 다른 프레임에 — 클릭 소비 규칙 시험),
    //   Hover(Pos), AnyKey(), With(GameKey), And(InputFrame)(두 프레임 합치기), ToString. internal WithoutLeftRelease()(라우터 전용, 아래 "클릭 소비")
}
public static class InputReader { public static InputFrame Read(GameApp app);       // 레거시 Input Manager. 모든 GameKey의 GetKeyDown/GetKey/GetKeyUp(수식 키는 읽지 않음)
                                  public static KeyCode CodeOf(GameKey key); }      // 058: GameKey의 Unity 키 코드(Enter → Return), None → KeyCode.None — 읽기 표의 한 곳
```

```csharp
public sealed class InputBuffer                             // Gameplay(058). F-027 2: 날 입력 한 칸, 마지막이 이김
{
    public bool HasValue { get; }  public RawInput Value { get; }
    public void Put(RawInput input);
    public bool TryTake(out RawInput input);                // 꺼내면 빔
    public void Drop(BufferDrop reason);                    // 비움 + LastDrop 기록(시험)
    public BufferDrop LastDrop { get; }
    public int Puts { get; }                                // 058: Put 횟수(시험)
}
public enum RawKind { Action, Click, Button }
public readonly struct RawInput { public RawKind Kind { get; }  public KeyAction Action { get; }  public Pos Cell { get; }  public string ButtonName { get; }
                                  public static RawInput OfAction(KeyAction a);  public static RawInput OfClick(Pos cell);  public static RawInput OfButton(string name); }   // 058 팩토리
                                                            // Action = 키 동작(KeyMap으로 찾은 것), Click = 칸 좌표(그 칸에 그려진 생물이 아님, F-027 2), Button = HUD 명령 버튼 이름
public enum BufferDrop { None, StopEvent, FloorArrival, RunEnded, ChoiceWindow, ScreenChange, WindowKey }
public static class StepAlerts                              // Gameplay(058). 버퍼 버림·누르고 걷기 멈춤의 판정(F-027 2·3) — Runtime 판정(Core 자동 행동과 같은 뜻, 결과에 영향 없음)
{
    public static bool DiscardsBuffer(StepResult r, IReadOnlyCollection<int> wildsVisibleBefore, World after);
        // ① 새 야생이 파티 시야에(before에 없던 보이는 야생) · ⑤ LearnChoiceRequired·ItemChoiceRequired·Evolved·LeveledUp·동료 CreatureFainted · ⑥ TrapRevealed·TrapTriggered → true.
        // ②③④(인접·피해·빛 경계)만이면 false. 층 도착·런 종료·선택 대기는 라우터가 따로 버린다
    public static bool StopsHoldWalk(StepResult r, IReadOnlyCollection<int> wildsVisibleBefore, World after, Pos heroBefore);
        // F-027 3 "반복이 멈추는 때" 중 걸음 결과로 정해지는 것: 거부(사유 무관), 주인공 칸 그대로, 멈춤 사건 ①~⑥, 내려가는 계단 칸에 들어섬, 층 도착·런 종료, 줍기 거부(BagFull)
    public static bool WildAhead(World w, Dir d);           // 주인공 칸 + d 칸에 **파티가 보는** 야생이 있음 — 반복 걸음을 내기 직전에 본다(F-027 3 "다음에 갈 칸에 보이는 야생", 리뷰 057 R-14)
}
public sealed class HoldWalker                              // Gameplay(058). F-027 3: 조합 대기 0.06초, 두 키 대각, 반복
{
    public const float ComboWait = 0.06f;
    public void Update(InputFrame f, KeyMap keys, bool enabled, float dt);   // enabled = Settings.HoldToWalk. 방향 키 = 이동 동작 여덟의 키 + 숫자패드 1~9(5 제외)
    public bool TryTakeDirection(out Dir dir, out bool isRepeat);            // 정해진 방향 하나(라우터가 꺼냄). 합이 0이면 나오지 않음
    public void Stop();                                     // 반복 끝 + 조합 대기 버림. 그 뒤 **계속 누르고만 있는 키로는 다시 걷지 않는다**(방향 키를 새로 눌러야 함)
    public bool Repeating { get; }
    // 058 덧붙임 [본선]: Waiting(조합 대기 중), FirstDirections(정해진 첫 방향 수 — 시험), TryTakeFirst(out Dir)(3i가 꺼냄)·TryRepeat(out Dir)(5③이 꺼냄) —
    //   TryTakeDirection은 이 둘을 합친 것. 정적: TryVector(GameKey, KeyMap, out dx, out dy), IsDirectionKey(GameKey, KeyMap), ActionOf(Dir) → 이동 동작, TryDirOf(KeyAction, out Dir)
}
public sealed class InputRouter                             // Gameplay(058; 059가 대상·이어 가기·알림을 더함). GameApp 프레임 1·3·4·5단계의 입력 판단 한곳
{
    public InputRouter(AppServices services);
    public InputBuffer Buffer { get; }  public HoldWalker Walker { get; }
    public AttackTarget Target { get; }  public ResumeSlot Resume { get; }   // 059
    public bool AutoPhase { get; }                          // F-027 2 "자동 행동 중": 자동 행동 명령(Travel·계단 클릭·Approach·Rest)이 받아들여져 AutoActive가 된 순간 ~ 그 자동 행동이 끝난 걸음의 재생이 끝날 때
    public bool UiBlocked { get; }                          // **입력 막음 판정 하나**(리뷰 057 R-12): Fader.Alpha ≥ 0.5 || (Player.StageActive && Player.Stage.BlocksInput) || Banner.BlocksInput
                                                            //   || (Transitions.CardActive && !Transitions.Done)(062: 도착 걸음 재생 전의 새 런·이어하기 카드 — 아직 플레이어 무대가 아님) [본선].
                                                            //   1단계 `RunPendingPress`와 3단계 `Process`가 모두 이것을 본다
    public bool RunEndLocked { get; }                       // 세션 상태가 RunEnded(런 종료 걸음이 들어온 순간부터 — §1.5). 세션 없음도 참
    public void Process(InputFrame frame, float dt);        // GameApp.ProcessFrame 3단계(아래)
    public bool SubmitRaw(RawInput input);                  // HUD 명령 버튼·태그·시험. 3단계와 같은 판단을 같은 차례로 [본선]: ① UiBlocked·RunEndLocked → 버림(false) — 그 밖이면 Walker.Stop()
                                                            //   ② AutoPhase → 누름으로 보고 멈추기만(3d, false) ③ 게임 화면 아님·AcceptsGameInput 아님·보스 배너가 막은 선택 대기 → false
                                                            //   ④ `NextTarget` 동작(위험 태그) → 바로 NextTargetNow(true — 3h, 버퍼 아님) ⑤ InputReady면 Execute(true), 아니면 Buffer.Put(false)
    public void OnSubmitted(Command issued, StepResult r);  // 059: Core에 명령을 낸 **모든** 길(Execute, 5단계 Continue, StopAuto, WindowContext.Submit)이 결과마다 부른다 —
                                                            //   Notices·Resume·Target 갱신, 카메라 돌아감(IC-21g), AutoPhase 시작. issued = 낸 명령, null = Continue,
                                                            //   `AutoCommand`와 같은 객체 = 돌던 자동 행동의 멈춤(StopAuto — 새 명령으로 세지 않음, 리뷰 057 N-8)
    // 058·059 덧붙임 [본선] (리뷰 058 계약 2·059 계약 5):
    public bool RequestWindow(WindowId id, object arg = null);   // HUD 창 버튼(가방·메뉴·로그 클릭·초상 — R-4r): 3단계의 창 길. UiBlocked·RunEndLocked·게임 화면 아님·모달 열림 → false,
                                                            //   AutoPhase면 먼저 멈춤(3d), 그다음 3f(버퍼 버림·Walker.Stop·FinishAll·Banner.EndNow·선택 대기면 그 창만). 길을 탔으면 true
    public void OnStepFinished(StepResult r);               // 4단계(Player.StepFinished에서): 버림 판정·층 도착·런 종료·선택 대기·누르고 걷기 멈춤
    public void AfterPlayback(InputFrame frame);            // 5단계: 입력 가능 시점의 Continue·버퍼·반복 걸음
    public void OnScreenChange();                           // 화면 전환(ScreenFlow·AttachHost): 버퍼·Walker·AutoPhase·FinishAll·겹침 연출·Flash·Banner.Clear·CancelScheduled·Target·Resume·Notices
    public void NextTargetNow(World w);                     // 3h·SubmitRaw·위험 태그: Target.Next + 안전 영역 밖이면 CameraRig.LookAt(그림 중심)
    public bool HoldToWalk { get; set; }                    // Settings.HoldToWalk(AppSettings.Apply가 씀 — IC-21k)
    public Command AutoCommand { get; }                     // 지금 돌고 있는 자동 행동 명령(Travel·Approach·Rest), 없음 null
    public int CommandsIssued { get; }  public Command LastIssued { get; }   // 시험: OnSubmitted를 거친 새 명령 수·마지막 명령("명령 0개")
    public StepResult LastSilentReject { get; }             // 마지막 조용한 거부 결과(F-027 4 — 재생·줄 없음)
    public const string WaitDots = "...";                   // P-13 기다리기 글자
    public const string IceboundAllyLine = "꽁꽁 언 동료와는 자리를 바꿀 수 없어요.";   // CONTENT §16.7(알림 줄 1)
    public const string StairsHintText = "계단이에요. {키:내려가기} 키로 내려가요.";   // CONTENT §16.7, Keys.Format 전(알림 줄 2)
}
public static class InputMapper                             // Gameplay. 순수 — 날 입력 → Core 명령(입력 가능 시점의 World로)
{
    public static bool AcceptsGameInput(SessionState state);                   // 그대로(AD-41)
    public static Command Resolve(RawInput input, MapContext ctx);             // 058: 이동 Move(d, pickup: true)·기다리기/발밑 줍기(F-028 Space 규칙)·쉬기·줍기·찾기·내려가기·파티 명령·확대(명령 아님 → null).
                                                                               //   기술(`Skill1..3`)·집중(`Focus`)·`NextTarget`·`Resume`은 Resolve가 아니라 라우터가 처리(null).
                                                                               // 059: F-028 클릭 규칙 1~6(Move·Travel·Travel(stairs, true)·Approach·PickUp·Descend), Q(공격 대상 → Move(방향, pickup) 또는 Approach, 없으면 null)
    public static bool IsWindowAction(KeyAction a);                            // 가방·파티 창·로그·살펴보기 — 창을 여는 동작(F-027 2). Esc·오른쪽 클릭은 고정
    public static bool IsSilentReject(Command c, RejectReason r, World w);     // F-027 4 조용한 거부(벽 부딪힘·모르는 칸/벽 칸 클릭) → 줄·소리 없음, P-04 몸짓만
    public static bool OnStairs(World w, Pos p);
    // 058·059 덧붙임 [본선]: 상수 ButtonWait·ButtonRest·ButtonSearch("hud-btn-wait"…), TryButtonAction(string name, out KeyAction)(HUD 명령 버튼 → 동작),
    //   WindowOf(KeyAction)(창 동작 → WindowId), ClickCommand(World, Pos hero, Pos cell)(F-028 클릭 규칙 1~6의 한 곳), DirectionOf(InputFrame, KeyMap),
    //   TopStackFits(World, Pos)(발밑 더미 맨 위가 가방에 일부라도 들어감 — F-028 Space 규칙, R-022)
}
public sealed class MapContext { public World World;  public KeyMap Keys;  public AttackTarget Target; /* 059 */ }   // 058은 World·Keys만 채움
```

```csharp
public sealed class AttackTarget                            // Gameplay(059). F-028 "공격 대상"(리뷰 057 R-3)
{
    public int? Id { get; }                                 // 지금 공격 대상. 보이는 야생이 하나도 없을 때만 null
    public int? ChosenId { get; }                           // 고른 대상(Tab·위험 태그·NextTarget 동작) — 없음 null
    public void Refresh(World w);
        // ① ChosenId가 보이지 않음·층에 없음·HP 0·동료(Side ≠ Wild) → 잊음(ChosenId = null)
        // ② Id = ChosenId ?? (World.LastHeroTargetId가 파티가 보는 살아 있는 야생이면 그것) ?? Targeting.Wilds(w)[0].CreatureId ?? null(F-022 기본 대상 규칙과 같음)
    public void Next(World w);                              // Targeting.Wilds(w) 목록(거리 → hp% → 생성 순)에서 지금 Id의 다음 것(끝 → 처음, Id가 목록에 없으면 [0]) → ChosenId·Id. 보이는 야생 없음 → 아무 일 없음
    public void Forget();                                   // 층 도착(FloorEntered)·런 종료·AttachHost·타이틀로
}
public sealed class ResumeSlot                              // Gameplay(059). F-028 "이어 가기"(리뷰 057 R-2) — Runtime에만(Core·세이브 아님)
{
    public Command Pending { get; }                         // null = 없음
    public void OnIssued(Command c);                        // 명령을 Core에 내기 직전에 부름. **아무것도 비우지 않는다**(060 — QA 059 BUG-059-1, F-028 AC-22): LastIssued만 적음.
                                                            //   비우기는 Core가 판정한 뒤 OnResult가 한다(받아들여진 새 Travel/Approach만). 라우터의 차례(Execute)를 지키려고 남겨 둔 호출이다
    public Command LastIssued { get; }                      // 060: 마지막 OnIssued의 명령(시험)
    public void OnResult(Command autoCommand, Command issued, StepResult r, Pos heroBefore, World after);
        // 넣기: autoCommand(지금 자동 행동을 시작한 Travel·Travel(descend)·Approach)의 결과가 AutoStopped(사유 1~6 = NewWildSeen·WildAdjacent·PartyHurt·LightBand·GrowthOrChoice·TrapEvent, 또는 Interrupted)
        //   → Pending = autoCommand(같은 목적지·같은 대상). Arrived·NoStep(7)·TargetLost·RunEnded·Approach의 공격으로 끝남 → 넣지 않음. Rest는 넣지 않음(이어 가기 없음).
        // 비우기: issued가 Move이고 받아들여졌고 주인공 칸이 바뀜(빈 칸 이동·자리 바꾸기) · **issued가 Travel·Approach이고 Core가 받아들임**(060) · FloorEntered · RunEnded.
        //   같은 결과에 멈춤이 있으면 비운 뒤 바로 위 "넣기"가 다시 넣는다.
        // 그대로: 기본 공격(주인공 칸 그대로인 Move)·기술·아이템·Wait·Rest·Search·창 사용·**거부된 새 명령**(Icebound·NoPath·NoTarget… — 칸이 바뀌지 않으므로, F-028 AC-22)·
        //   F4의 공격 대상 없음 거부(Core 명령이 아님 — [본선 068], 아래 F4)
    public void Clear();                                    // 타이틀로 나감·이어하기(AttachHost)·R 자신의 다시 보내기 직전(아래 R)
    public static bool Stores(AutoStopReason reason);       // 060: 위 "넣기"의 사유 판정(1~6·Interrupted → true)
}
public sealed class NoticeBoard                             // Systems(059). AppServices.Notices — 로그 자리의 Runtime 한 줄(리뷰 057 R-6)
{
    public string Current { get; }  public bool IsReject { get; }  public int Version { get; }   // Current null = 없음
    public void Show(string text, bool reject);             // 로그 자리의 가장 새 항목으로 한 줄(그 걸음의 Core 로그 줄들 뒤). 소리는 부르는 쪽 — 거부 줄은 지금처럼 sfx_reject, 계단 안내는 소리 없음
    public void Clear();                                    // 다음 명령을 Core에 낼 때(OnIssued 앞)·층 도착·화면 바뀜
}
```
```csharp
public sealed class CursorWindow                            // UI/Cursor — 058이 TrySkill을, 059가 선호 대상을 더함(리뷰 057 R-8·R-13)
{
    public bool TrySkill(int slot, int? preferredId = null);   // 058: 지금 기술 키 1~3 처리(AD-60 ①)를 공개 — 자기·대상 없는 기술은 바로 명령, 대상이 필요하면 BeginAim. 쓸 수 없으면 false(지금 사유 줄)
    public bool BeginAim(int slot, int? preferredId = null);   // 059: preferredId가 그 기술의 후보(Targeting.ForMove)에 있으면 그것을 기본 대상, 아니면 지금 F-022 규칙(Ordered[0]) — F-028 "조준·집중과 같은 대상"
    public void BeginFocus(int? preferredId = null);           // 059: 같은 선호 대상 규칙으로 집중 커서를 연다 — 파티 창 "집중" 단추의 길. 커서 밖 F4는 이것을 부르지 않는다(아래 F4)
}
```
- 라우터는 `Skill1..3` → `TrySkill(slot, Target.Id)`로 부른다(059가 `Target.Id`를 넘김, 058은 null). 커서 안에서 다음 후보·확정 키는 IC-21a R-7 행.
- **F4(`Focus` 동작, 커서 밖)는 커서를 열지 않는다**(기획이 출처 — F-009 AC-15·F-024 "집중"·F-028 "조준·집중과 같은 대상", 리뷰 058·Orchestrator 판정, 계약 동기화 13에서 옛 "`BeginFocus(Target.Id)`" 문구를 바로잡음). `BeginFocus(preferredId)`는 파티 창 "집중" 단추와 커서 모드 안의 F4가 쓰는 길로 남는다. 라우터 `Execute`의 F4:
  - [058·059 때의 옛 동작 — 068이 바꿈]: `id = Target.Id ?? World.LastHeroTargetId` → 있으면 `Command.Focus(id)`, 둘 다 없으면 아무 일도 없었다.
  - **[본선 068 — `InputRouter.cs:828-846`, SPIRITDEPTHS-074 기획 변경, F-028 AC-21 (g1)~(g3), PRESENTATION §14.1 42]**: `Target.Refresh(w)` → `Target.Id`가 있으면 `Send(Command.Focus(Target.Id.Value))`(지금과 같음). **없으면**(= 파티 시야에 야생 없음 — `AttackTarget.Id`가 null인 유일한 때) `World.LastHeroTargetId`가 있든 없든 **늘 같은 반응**: `Notices.Show(Texts.Reject(RejectReason.NoTarget), reject: true)`("노릴 대상이 없다.") + `Sound.Play(new SfxCue("sfx_reject", SfxGrade.Ui), 0)` 한 번. **Runtime만의 처리**다 — `Host.Submit`을 부르지 않으므로 턴·`World.Now`·`World.Log`가 그대로이고, `OnSubmitted`·`Resume.OnIssued/OnResult`를 거치지 않아 `CommandsIssued`가 늘지 않고 **이어 가기 칸이 그대로**이며(AC-21 (g3)), 동료의 집중 대상도 바뀌지 않는다. 그 줄은 다른 거부 줄처럼 다음 명령의 `Notices.Clear()`로 지워진다. F4는 지금처럼 명령 입력(3i)이라 재생 중이면 버퍼에 들어가 입력 가능 시점에 이 판정을 한다. 068이 더한 공개 멤버는 소리 이름 상수 `InputRouter.SfxReject = "sfx_reject"`(`InputRouter.cs:897`) 하나다(시험은 `Notices.Current`·`IsReject`·`Sound.PlayCount("sfx_reject")`·`Router.CommandsIssued`·`Resume.Pending`으로 단언).
- **`Targeting.Wilds(World)`**(059가 Core에 공개 — IC-19g): 파티 시야의 살아 있는 야생을 F-022 야생 순서(거리 → hp% 오름차순 → Id)로. `AttackTarget`은 순서를 따로 구현하지 않는다(중복 없음).
- **R(이어 가기, 059 — [본선])**: `Resume.Pending`이 null이면 아무 일도 없다(소리·줄 없음). 아니면 라우터가 **`Resume.Clear()`로 칸을 비운 뒤** 그 명령을 그대로 Core에 낸다(060부터 `OnIssued`는 비우지 않으므로 — QA 059 §4 "R 자신의 다시 보내기는 칸을 비움"). **거부되면** 사유 줄을 `Notices.Show(…, reject: true)`로 보이고(조용한 거부 판정을 하지 않음) 칸은 빈 채로 둔다. 다시 멈추면 `OnResult`가 다시 넣는다. (R이 아닌 **새** Travel·Approach가 거부되면 칸은 그대로 — 위 `OnResult`.)
- **알림 줄 규칙(059, `OnSubmitted`)**:
  1. 거부된 결과이고 `IsSilentReject`가 아니면: 명령이 `Move`이고 사유가 `Blocked`이고 대상 칸에 **꽁꽁(Icebound)인 동료**가 있으면 CONTENT §16.7 "꽁꽁 언 동료와는 자리를 바꿀 수 없어요."(일반 사유 줄을 대신함, `sfx_reject`는 그대로), 아니면 지금의 사유 줄(`HudTexts.RejectLine` — 그 걸음의 Reject 분류 로그 줄, 없으면 `Texts.Reject`).
  2. **계단 도착 안내**(F-028, CONTENT §16.7 "계단이에요. {키:내려가기} 키로 내려가요." → `Keys.Format`): (a) `Travel(…, descend)` 자동 행동의 결과가 `AutoStopped(Arrived)`이고 같은 결과에 `FloorEntered`가 없음, (b) 받아들여진 `Move`(키·클릭·자리 바꾸기·누르고 걷기 포함)로 주인공 칸이 바뀌었고 새 칸이 내려가는 계단이고 같은 결과에 `FloorEntered`가 없음. **(a)·(b) 모두 그 결과에 `RunEnded`가 없을 때만**(R-031 ② "런이 끝나지 않았으면" — 리뷰 059 W-2·계약 4, 060이 고침 [본선]). Travel·Approach의 중간 걸음에는 내지 않는다. 같은 계단에 다시 들어서면 다시 낸다. 소리 없음.
- 058 동안의 거부 줄은 지금 길(`HudTexts.RejectLine(LastResult)`) 그대로이고, 059가 `NoticeBoard`로 옮기며 `HudTexts.LogText`는 `World.Log` + `Notices.Current`(가장 새 항목)를 낸다. 로그 줄바꿈·보이는 항목 고르기는 067(IC-21h `LogLayout`).
- **로그 줄 합치기(P-19, PRESENTATION §14.1 37 — 060 구현 [본선])**: `HudTexts.LogLines(session, lines, notices)` → 순수 `HudTexts.MergeLines(texts, categories, lines, notice, noticeIsReject)`: `World.Log`의 **연달아 같은 글**만 한 줄 "글` ×n`"(`HudTexts.RepeatMark` = " ×", 가장 새 것의 분류 색 — 표시만, 로그는 모든 줄을 가짐)로 합치고, 그 뒤 `Notices.Current`(Runtime 안내 한 줄 — 거부 사유 등)를 가장 새 줄로 붙인다(`IsReject` → Reject 색, 아니면 System). **Runtime 안내 줄은 합치지 않는다**(같은 거부를 다시 내도 ` ×n`이 붙지 않음 — `NoticeBoard.Show`가 글을 바꿀 뿐). " ×n"으로 합친 줄은 로그 항목 하나다(067 `LogLayout`이 한 항목으로 잼). 거부 줄 27자 한도(`Texts.RejectMaxLength`)는 " ×n" 없이 잰다. 결과 줄 = `HudLogLine`(Text·Colour·Category, `ToString`), 색 = `HudTexts.LogColour(LogCategory)`.

**새 프레임 순서(`GameApp.ProcessFrame`, IC-18 프레임 순서 대체 — 058이 틀, 059·060·062·068이 표시한 곳을 채움)**:
0. **프레임 맨 앞(1단계 전, [본선] — 리뷰 075 W-5)**: dt가 음수·NaN·무한이면 0. `Sound.TakePrewarmStall()`이 참이면 이 프레임의 dt를 `StallFrameSeconds`(1/30)로 자른다(062 R-6, AD-84). `FramesProcessed++` → `Services.FrameNumber = FramesProcessed`(068 — 보스 바 자르기의 프레임 번호), `FxTime += dt × TimeScale`, `Services.Frame = frame`(067 — HUD가 만들 때 마우스·눌린 키를 읽음), `Ui.Now = FxTime`(067 P-51 눌린 모습 시계)(`GameApp.cs:107-111`). 1단계는 dt를 쓰지 않으므로 이 차례는 1단계 결과를 바꾸지 않는다.
1. `Ui.RunPendingPress()` — **`Router.UiBlocked`이면 대기 누름을 실행하지 않고 버린다**(P-01 AC-04 — `UiBlocked`면 `Ui.Press(null)`, 아니면 `RunPendingPress()` [본선]). 이 판정은 2단계 `Fader.Tick` **앞**의 알파를 읽는다 — 1프레임 늦음을 받아들인다(PRESENTATION §14.1 38·P-01 AC-04, 리뷰 057 N-9). HUD **명령** 버튼(`hud-btn-wait`·`-rest`·`-search`·기술 칸·태그)은 `Router.SubmitRaw`로 간다(바로 `Submit`하지 않음). 창·화면 버튼(결과 화면의 "타이틀로" 등)은 지금처럼 `OnClick`.
2. `Fader.Tick(dt)` → `Flash.Tick(dt)`(060) → `Banner.Tick(dt)`(062) → `Transitions.Advance(dt × TimeScale)`(062 무대 시계 — IC-21 머리 "시간 배율의 예외") — 페이더·덮개·배너·무대 시간.
3. `Router.Process(frame, dt)` — 위에서부터 처음 맞는 것 하나만. **예외: g(확대·축소)는 프레임을 끝내지 않는다** — 확대 입력을 처리한 뒤 같은 프레임이 h·i로 이어진다(리뷰 068 R-1·N-1: 누르고 걷기가 이 프레임의 방향 키 뗌을 봐야 함, `InputRouter.cs:338-343`). **3단계 앞(068, P-65 끌어 둘러보기 — `InputRouter.Process` `InputRouter.cs:148-168`, 아래 "끌기")**: 끌기 갱신이 먼저 돌고, 끌기를 끝낸 뗌은 `WithoutLeftRelease()`로 지운 프레임이 3단계로 간다.
   a. **무대 입력**: `Player.StageActive && Player.Stage.BlocksInput`이거나 `Banner.BlocksInput`이거나 도착 전 카드(`Transitions.CardActive && !Transitions.Done`, 062) → `Player.Stage.HandleInput(frame)`(플레이어 무대) 또는 `Transitions.HandleInput(frame)`(도착 전 카드)(지역 이야기 "계속"만, 페이더 알파와 무관), 그 밖의 입력은 모두 버림. `Buffer.Drop(ScreenChange)`, `Walker.Stop()`. 끝.
   b. **페이더**: `Fader.Alpha ≥ 0.5` → 모든 입력을 버림(버퍼에도 넣지 않음, P-01). 끝.
   c. **런 종료 문**(리뷰 057 R-4, §1.5, F-027 2): `RunEndLocked` → **세션이 아예 없으면**(타이틀·정령 고르기) 열린 창이 먼저 키를 받는다(타이틀 설정 창의 Esc·방향 키 — 리뷰 057 N-1 [본선]). 창이 쓰지 않았고 세션이 없으면 **화면 자신의 키**: 모달 창이 열려 있지 않고 `AnyInput`이면 `ScreenFlow.HandleInput(frame, Keys)`(068, P-64 정령 고르기 — IC-21o `ScreenFlow`; `InputRouter.cs:271-275`, `:311`). 세션이 있고 런이 끝났으면 **모달 창이 열려 있을 때의 맨 뗌**(`LeftUp`이고 `AnyInput` 아님 — 바깥 클릭 = Esc, 리뷰 067 W-1)만 창에 넘기고(`InputRouter.cs:310`, `:687-688`) 창을 여는 입력·게임 입력은 모두 무시 — `FinishAll` 없음, 창 없음, 버퍼 없음(`Buffer.Drop(RunEnded)`), `Walker.Stop()`. 끝. 런 종료 걸음 앞의 클립(마지막 공격 등)도 제 길이대로 끝나고 그 뒤 무대(P-23·P-25)가 이어진다.
   d. **자동 행동 중**(`AutoPhase`): 누름(`AnyPress`)이 있으면 `Walker.Stop()`(이 누름은 조합 대기를 시작하지 않는다) → 세션이 `AutoActive`면 `Host.StopAuto()` 결과를 `OnSubmitted`·재생, 아니면(이미 끝난 걸음 재생 중) 아무 일 없음. 그 누름이 창을 여는 입력이면 이어서 f, 아니면 끝(실행·버퍼 모두 없음 — F-023 AC-09, F-027 2·3).
   e. **열린 창·커서**: `Windows.HandleInput(frame)`(창·커서 키는 `Services.Keys`로 — IC-21a). 모달 창이 열려 있으면 `Walker.Stop()`. `AnyInput`이 없는 프레임은 넘기지 않되, **모달 창이 열려 있을 때의 맨 왼쪽 뗌은 넘긴다**(068 — 리뷰 067 W-1, P-51 "창 바깥 클릭 = Esc": 모달 덮개 위의 뗌은 보드 칸이 없어 입력이 아니지만 `WindowBase`가 바깥 누름+뗌을 Esc로 바꾸려면 필요하다; `InputRouter.cs:676-688`). 옛 `GameApp`의 맨 뗌 전달은 이 단계로 옮겨졌다. 상시 커서의 기술 키 가로채기는 **`Player.InputReady`일 때만**(아니면 그 키는 i로 내려가 버퍼 — 계약 동기화 13에서 "g"를 바로잡음, 리뷰 057 N-6). 먹으면 끝.
   f. **창을 여는 입력**(`IsWindowAction`·Esc·오른쪽 클릭): `Buffer.Drop(WindowKey)` → `Walker.Stop()` → `Player.FinishAll()`(그 안에서 남은 단계의 `StepFinished` → 보스 배너 대기) → `Banner.EndNow()`(062 — 보이는·대기 중인 보스 배너를 지움) → **선택 대기**(`Session.Pending != null`)면 그 선택 창만(이제 `ChoiceAllowed`가 참이라 같은 프레임 `Refresh`에서 열림), 누른 키의 창은 열지 않고 그 입력은 버림 → 아니면 `Windows.Open`(누른 키의 창). P-22 1~3.
   g. **확대·축소**(068, `CameraRig.StepZoom` — 명령 아님, 버퍼 아님, **프레임을 끝내지 않음**): 게임 화면이고 모달 창이 없을 때만(`InputRouter.cs:341`). 입력(`ZoomInput`, `:252-259`): `ZoomIn` 동작 또는 `NumPlus` → +1, `ZoomOut` 동작 또는 `NumMinus` → −1, 아니면 휠(`WheelDelta` > 0 → +1, < 0 → −1)이되 **마우스가 보드 칸 위가 아니고 클릭을 받는 UI 항목 위(`Ui.HitTest`)면 휠은 무시**. 한 걸음이 실제로 바뀌었으면(`StepZoom`이 true) `Host.UpdateSettings(Settings.WithZoomOffset(Camera.ZoomOffset))`로 프로필에 저장(F-027 AC-15, `:262-268`). 확대 키는 누르고 걷기를 멈추지 않는다(`IsZoomKey` — `NonDirectionPress`에서 뺌, `:750-770`). 끌기는 3단계 앞(아래).
   h. **대상 바꾸기**(`NextTarget` 동작, 059): 명령·버퍼가 아니라 즉시 `Target.Next(world)` + 카메라 보기(IC-21g `LookAt` 규칙). `AcceptsGameInput`이 아니면 버림.
   i. **명령 입력**(키 동작·보드 클릭 — 날 입력)과 `Walker`가 정한 첫 방향: 게임 화면이 아니거나 `AcceptsGameInput`이 아니면 버림. **선택 대기를 보스 배너가 막고 있으면**(`Banner.HoldsChoice`, 062 — P-22 AC-06 (b)·F-029 AC-07) 실행도 버퍼도 없이 버림(`Drop(ChoiceWindow)`). `Player.InputReady`면 `Execute(raw)`, 아니면 `Buffer.Put(raw)`(마지막이 이김). 방향 키가 아닌 입력은 `Walker.Stop()`.
   - **끌어 둘러보기(068, P-65 — `InputRouter.cs:170-247`)**: ① **무장**: 누른 프레임의 왼쪽 누름이 3단계에서 아무도 쓰지 않았고(`PressUse.Free`) 같은 프레임에 떼지 않았으면, 게임 화면이고 모달 창이 없고 카메라가 있고 마우스가 보드 칸 위이거나 클릭을 받는 UI 항목 위가 아닐 때 무장한다. ② **끌기 시작**: 누른 곳에서 마우스가 `DragThreshold(Camera.Zoom) + 1e-3` 화면 픽셀보다 멀어지면 끌기(`Dragging` 참, `PixelCursor.Grabbing = true` → `cursor_grab`). `DragThreshold(zoom) = 8 × max(1, zoom)`(반 칸 — 정확히 반 칸은 클릭, F-027 8). ③ **움직임**: 끄는 동안 프레임마다 마우스 변화량 d(GUI 픽셀)로 `Camera.Pan((−d.x × k, d.y × k))`, k = `CameraRig.WorldPerPixel`(잡아 끄는 꼴 — 보드가 손을 따라감). ④ **끝**: 끌기를 끝낸 뗌은 클릭이 아니다(`WithoutLeftRelease`). 단추를 누르고 있지도 떼지도 않은 프레임(잃은 뗌)은 지울 것 없이 끝. 끄는 중에 화면이 바뀌거나 모달 창이 열리거나 `UiBlocked`가 되면 카메라를 움직이지 않고 끝내며 그 뒤의 뗌도 클릭·바깥 클릭이 아니다(리뷰 068 W-1·W-5 — `_dragReleasePending`). 끝날 때 `Grabbing = false`, `Camera.EndPan()`(IC-21g).
   - **클릭 소비 규칙(058 리뷰 R-1 — 계약 동기화 13에서 적음, [본선])**: 클릭 칸(`ClickCell`)은 단추를 **뗀** 프레임에 오지만, 3a~3f의 "그 누름"은 단추를 **누른** 프레임으로 판정한다(P-01 덮개·무대·런 종료·자동 행동 멈춤도 누른 프레임 기준). 누른 프레임의 쓰임에 따라 뗀 프레임이 정해진다: ① 3a·3b·3c에서 버려졌거나, 3d에서 자동 행동을 멈추는 데 쓰였거나, 3f에서 창을 연 누름 → 그 뗌(`LeftUp`·`ClickCell`)은 **입력이 아니다**(라우터가 그 프레임을 internal `InputFrame.WithoutLeftRelease()`로 바꿔 처리). ② 3e에서 창이 쓴 누름 → 뗌은 창에만 넘기고 **명령(3i)으로는 만들지 않는다**. ③ 그 밖(누른 프레임에 아무도 쓰지 않음, 또는 같은 프레임에 누르고 뗌) → 뗀 프레임의 클릭은 보통 입력. 시험은 `InputFrame.LeftPress(cell)`·`LeftRelease(cell)`로 누름과 뗌을 나눈다.
4. `Player.Tick(dt)`. 단계가 끝날 때(`StepFinished`)마다: 버림 판정 `StepAlerts.DiscardsBuffer` → `Drop(StopEvent)`, `FloorEntered` → `Drop(FloorArrival)`·`Target.Forget()`·`Notices.Clear()`, `RunEnded` → `Drop(RunEnded)`, 선택 대기 상태 → `Drop(ChoiceWindow)`. 누르고 걷기는 `StopsHoldWalk`이면 `Walker.Stop()`. 보스 배너 대기(062, IC-21i).
5. `Player.InputReady`가 된 프레임(그리고 1~4에서 막히지 않았을 때): ① 세션 `AutoActive`이고 이 프레임에 누름이 없었음 → `Host.Continue()` → `OnSubmitted`·재생(다음 걸음) ② 아니면 버퍼가 있으면 꺼내 `Execute` ③ 아니면 `Walker` 반복 걸음 — **`StepAlerts.WildAhead(world, dir)`이면 `Walker.Stop()`하고 아무것도 내지 않음**(F-027 3, AC-08), 아니면 `Execute(Action(Move<dir>))`(→ `Move(dir, pickup: true)`). 조합 대기로 정해진 첫 방향도 같은 날 입력(`RawKind.Action`, 이동 동작 여덟 중 하나)이다.
6. 쉬기 표시 `UpdateResting`(064 P-30 AC-04 — `Router.AutoCommand`가 Rest인 동안과 그 마지막 걸음 재생이 끝나 `InputReady`가 될 때까지 `Board.SetResting(true)`) → `Board.Tick(dt)` → `Particles/FloatingText/Shake.Tick` → `Target.Refresh` + 보드 표시(059) → `CameraRig.Tick(dt)`(목표 = 주인공 그림 위치, IC-21g; 068부터 그 앞에 `CameraRig.SetMapSize(층 너비, 높이)`) → `Sound.Tick(dt)` → `Ui.Refresh()` → `UiSounds.PollWindows(Windows, Sound)`(064 P-62 창 열림·닫힘 소리) → `PixelCursor.Update(services, frame)`(067 P-59)(`GameApp.cs:133-140`, `:397`).
- **`Execute(raw)`**(라우터 private — 3i·5②·`SubmitRaw`의 한 길): `Skill1..3` 동작·기술 칸 버튼 → `Windows.Cursor.TrySkill(slot, Target.Id)`(자기 기술이면 바로 명령, 대상이 필요하면 조준을 연다 — 입력 가능 시점이므로 `FinishAll` 없음, R-13). 부르기 전에 재생이 막고 있지 않았는데 부른 뒤 `Player.Blocking`이면(커서가 바로 명령을 냈음) `Player.Tick(0f)`로 그 걸음을 이 프레임에 시작한다(리뷰 068 W-2 — `Send`와 같이, 보스 바·보드가 이 프레임 `Refresh`부터 재생 상태를 보임; `InputRouter.cs:820-826`). `Focus` → 위 "F4" 항목([본선 068] `Target.Id`가 있으면 `Focus(Target.Id)`, 없으면 Runtime 거부 줄 — `LastHeroTargetId`로 넘어가지 않음). `NextTarget` → `NextTargetNow`(5②에서 버퍼로 온 경우). `Resume` → 위 R 규칙(059). 그 밖 → `InputMapper.Resolve` → null이면 끝, 아니면 `Notices.Clear()`·`Resume.OnIssued` → `Host.Submit` → `OnSubmitted` → `Player.Enqueue`(조용한 거부면 줄·소리 없음 — 재생하지 않고 `LastSilentReject`에 두고 `Walker.Stop()`, Move면 P-04 `Board.Bump`). 받아들여진 `Wait`은 주인공 위에 `WaitDots`(P-13). 받아들여진 `Search`(찾았든 아니든)는 **수색 맥박**(P-34, 064 — `SearchPulse`, `InputRouter.cs:880-892`, `:923`): `Board.BeginSearch(heroBefore, balance.searchRadius, World.IsPartyVisible)` + 주인공 `PlayPose("cast", SearchCastSeconds = 0.20)` + `sfx_search`(`InputRouter.SfxSearch`, `SfxGrade.Hero` — 사건 소리가 아님). `Send`는 `Player.Enqueue` 뒤 `Player.Tick(0f)`를 부른다(`:924-925`).
- **화면 전환**(`ScreenFlow`): `Buffer.Drop(ScreenChange)` + `Walker.Stop()` + `Player.FinishAll()` + `Banner.Clear()` + `Flash.Clear()` + 겹침 연출 `Clear` + `Music.CancelScheduled()`(062).
- `WindowContext.Submit`(IC-18, 창 버튼의 명령 길)은 그대로 두되 첫 줄의 `Player.FinishAll`은 남기고, 결과마다 `Router.OnSubmitted`를 부른다(059) — 창이 열려 있다는 것은 이미 창을 여는 입력이 `FinishAll`을 했다는 뜻이라 동작이 같다.
- **누르고 걷기 시험(058)**: F-027 AC-06~09·AC-21, AC-08(반복이 다음 칸의 보이는 야생 앞에서 멈추고 다시 누르면 공격 1번), AC-23(b)(Travel 마지막 걸음 재생 중 D → 명령 0개, 다시 걷지 않음).

### IC-21e 키 표 (`Scripts/Systems/KeyMap.cs`, 058 — 화면은 067)

```csharp
public enum KeyAction                                        // F-024 키 표 29동작, 표 순서
{
    MoveN, MoveS, MoveW, MoveE, MoveNW, MoveNE, MoveSW, MoveSE, WaitOrPickUp, Rest, PickUp, Approach, NextTarget, Resume,
    Skill1, Skill2, Skill3, Bag, Party, Search, Log, Descend, Examine, ModeFollow, ModeFight, ModeHold, Focus, ZoomIn, ZoomOut
}
public sealed class KeyMap                                   // 불변. AppServices.Keys(Boot·AttachHost·키 설정 화면이 바꿈)
{
    public const int Slots = 2;
    public static KeyMap Default();                          // F-024 키 표 기본값
    public static KeyMap FromSettings(IReadOnlyDictionary<string, IReadOnlyList<string>> keys);
        // F-027 5: null → Default. 모르는 동작 Id·모르는 키 이름·묶을 수 없는 키(고정 키 포함)·한 키가 두 칸 → **표 전체 Default**.
        // 표에 없는 동작 → 그 동작의 기본 키(이미 다른 칸에 있으면 그 칸은 빈 채)
    public IReadOnlyDictionary<string, IReadOnlyList<string>> ToSettings();   // 29동작 전부, 빈 칸 null — Settings.WithKeys로 저장
    public GameKey? Get(KeyAction action, int slot);         // slot 0·1
    public bool TryAction(GameKey key, out KeyAction action);   // 묶인 키 → 동작(고정 키는 여기 없음 — InputRouter가 따로 처리)
    public bool Pressed(InputFrame f, KeyAction action);     // 그 동작의 칸 1·2 키 중 하나가 이 프레임에 눌림 — 창·커서·라우터가 쓰는 한 길(IC-21a R-7 행)
    public KeyMap Assign(KeyAction action, int slot, GameKey? key);   // F-027 5 맞바꿈 규칙. key null = 칸 비우기. 묶을 수 없는 키 → ArgumentException
    public static bool IsBindable(GameKey key);  public static bool IsFixed(GameKey key);
    public static string Id(KeyAction action);               // 프로필 Id: "move_n","move_s","move_w","move_e","move_nw","move_ne","move_sw","move_se","wait","rest","pickup","approach",
                                                             //   "next_target","resume","skill_1","skill_2","skill_3","bag","party","search","log","descend","examine","mode_follow","mode_fight",
                                                             //   "mode_hold","focus","zoom_in","zoom_out" — 계약(저장값)
    public static string DisplayName(KeyAction action);      // F-024 동작 이름("북으로" … "기다리기/발밑 줍기" … "기술 1" … "확대") — {키:동작}의 "동작"
    public static string KeyName(GameKey key);               // CONTENT §16 표기(글자 대문자 한 글자, 숫자, Space, Enter, Tab, ↑ ↓ ← →, F1, 문장 부호 그대로, Page Up …)
    public string KeyLabel(KeyAction action);                // 칸 1, 비었으면 칸 2, 둘 다 비면 "키 없음"(F-027 5)
    public string Format(string text);                       // "{키:<DisplayName>}"를 KeyLabel로 바꿈. 모르는 동작 이름 → 자리 표시를 그대로 두고 경고 한 번
    // 058 덧붙임 [본선]: const ActionCount = 29, const NoKeyLabel = "키 없음", Held(InputFrame, KeyAction)(누르고 걷기), static TryActionOfId(string id, out KeyAction), ToString
}
```
- 프로필의 키 이름 = `GameKey` 이름 문자열(`"W"`, `"Up"`, `"Period"`). Core는 모양만 검사한다(IC-19d, DS-21).
- **동작 이름 대조(리뷰 057 architect 질문 — 계약 동기화 13에서 닫음)**: `DisplayName`의 29개 이름은 F-024 키 표의 동작 이름 그대로다("북으로" … "기다리기/발밑 줍기", "쉬기", "줍기", "다가가 공격", "공격 대상 바꾸기", "이어 가기", "기술 1~3", "가방", "파티 창", "찾기", "로그", **"내려가기"**, "살펴보기", "따라와", "싸워", "기다려", "집중", "확대", "축소"). CONTENT §12·§16.7의 자리 표시(`{키:내려가기}`·`{키:쉬기}`·`{키:기술 1}`…)는 모두 이 이름이다 — 어긋남 없음.
- 키 이름을 보이는 모든 문구(툴팁·태그·팁·가이드·안내 줄·알림 줄)는 `Services.Keys.Format(…)`을 거친다(F-027 5). **059**가 가이드 알림(`GuideToastLayer`)·커서 안내·계단 안내에 적용하고 "화면에 `{키:`가 한 번도 나오지 않음"을 시험한다(guides.json 전부를 기본 키 표로 Format → `{키:` 없음, 리뷰 057 W-9). 067은 툴팁·태그·키 설정 화면에 적용하고 문구 전부를 같은 방법으로 검사한다.

### IC-21f 소리 (`SoundBoard`·`SfxTable`·`MusicDirector`, 060·062·064)

```csharp
public enum SfxGrade { Visible, Hero, Always, Ui }          // PRESENTATION §9.1 V·H·A·U
public readonly struct SfxCue { public string Id { get; }  public SfxGrade Grade { get; }  public float VolumeScale { get; }  public float Pitch { get; }  public bool AtImpact { get; }  public float Delay { get; } }
                                                            // Pitch 0 = 레시피 흔들림 범위에서 뽑음(FxRandom), 그 밖 고정. Delay = 클립 시작(또는 타격)부터 초(예: sfx_boss_slain 0.30)
                                                            // 생성자 (id, grade, volumeScale = 1, pitch = 0, atImpact = false, delay = 0). **보스 기절의 피치 0.70은 데이터가 아니라 이 고정 Pitch다**:
                                                            //   `sfx_faint` 레시피의 `pitch`는 16종의 흔들림 0.95–1.10이고, `SfxTable`이 보스 기절에 `pitch: SfxTable.BossFaintPitch`(0.70)를 넣는다 [본선]
                                                            //   (PRESENTATION §9.3 "보스 0.70"·§14.1 35, 리뷰 061 계약 2)
public static class SfxTable                                // IC-18 `SoundBoard.SfxFor` 대체. PRESENTATION §9.2 표의 **유일한 구현**. 060 = 전투 행(8·9·10·15·46), 064 = 나머지 전부
{
    public static IReadOnlyList<SfxCue> For(GameEvent e, World w, SfxContext ctx);   // ctx = 그 클립의 보임(§1.6)·주인공 Id·발 밑 지형(발소리 P-38)·이어하기 여부 등. 없음 → 빈 목록
    public static bool IsAudible(SfxCue cue, bool sourceVisible, bool partyInvolved); // V = 보이거나 파티원 관련, H·A·U = 늘
}
public sealed class SoundBoard                              // IC-18 대체 부분만. 생성자(라이브러리 주입 — 시험이 짧은 AudioLibrary를 넣음)·FromResources·Unavailable·ForceUnavailable·SetVolumes·BgmVolume·SfxVolume·ClipCount·Destroy는 그대로
{
    public const int Voices = 8;                            // AudioSource 풀(효과음). 넘치면 가장 오래된 것을 멈추고 씀
    public const float DedupeSeconds = 0.04f;               // 같은 id가 0.04초 안 → 버림(P-18)
    public double Clock { get; }                            // 논리 시계(§1.10): Tick(dt)의 합. Tick 맨 처음에 더한다
    public void Play(SfxCue cue, int clipId);               // 거름: 같은 clipId 안에서 같은 id는 한 번(IC-18의 "단계당 한 번" 대체), 0.04초 거름, 볼륨 0·자료 없음이어도 **요청 기록은 남김**
    public IReadOnlyList<SfxRequest> Requests { get; }      // 시험: 거름을 지난 요청(id, 논리 시각, 피치, 이득, 볼륨 배수). 최근 256개.
                                                            //   **효과음 이득 = 레시피 volume × cue.VolumeScale × (SfxVolume/100)²**(P-18 4). f·d는 음악에만(리뷰 057 W-2)
    public int PlayCount(string sfxId);                     // 그대로(거름을 지난 요청 수)
    public int OneShots { get; }                            // 그대로(실제 재생 호출 수)
    public string Resolve(string sfxId);                    // 060: 데이터에 없으면 레거시 대체(sfx_step*·sfx_swap → sfx_move, sfx_pickup → sfx_item, sfx_hit_weak·sfx_block → sfx_hit, 그 밖 null = 무음)
    public void Prewarm(IEnumerable<string> trackIds);      // 062: 곡(곡 목록이면 그 곡들)의 AudioClip을 지금 합성해 둠(이미 있으면 아무것도). 부르는 곳은 아래 "곡 합성 시점"뿐
    public int LateRenders { get; }                         // 062: Prewarm 밖에서 곡을 합성한 횟수(첫 재생 때 없어서 동기 합성). 시험 구조 예산(IC-21l ⑥)
    public MusicDirector Music { get; }                     // 062
    public void Tick(float dt);                             // Clock += dt → Music.Tick → 지난 예약·대기 소리
    // **늦춘 효과음의 기준(PRESENTATION §1.10, §14.1 36 — 062 구현 [본선])**: Delay d인 신호는 요청한 프레임(클립 시작 또는 타격 순간 프레임)의 `Tick`이 Clock을
    //   진행한 **뒤의 값 + d**가 만기다(`Play`는 만기를 비워 두고 그 프레임의 `Tick`이 정함). 그래서 프레임 N에 요청한 d 소리는 Clock이 (N의 값 + d)에 처음 닿는 프레임에 난다.
    // 060·062 덧붙임 [본선]: RequestHistory = 256, MusicSources = 2, ResyncSeconds = 0.10, DuckSfx = "sfx_descend_deep",
    //   **DescendDuckGain = 0.40·DescendDuckSeconds = 2.50**(옛 이름 DuckGain/DuckSeconds — `MusicDirector.DuckGain`과 겹쳐 062가 바꿈, 리뷰 062 contract-14 e),
    //   Library, Unavailable, SynthesizeMusic(AppOptions.MusicSynthesis), Random(FxRandom — 피치 흔들림), static Curve(int 0..100)(설정 제곱 곡선),
    //   SourceCount·ActiveVoices·SoundingIds(시험: 소스 수 = Voices + MusicSources — IC-21l ⑤), PrewarmStalled·TakePrewarmStall()(062 R-6 — GameApp이 다음 프레임 dt를 자름),
    //   CachedClip(string id)·MusicSourceTracks(시험). 요청 기록 SfxRequest(Id, Time, Pitch, Gain, VolumeScale, Played — Played = Resolve 뒤 실제로 쓴 레시피 id, null = 무음)
}
public enum MusicCueKind { Cut, FadeIn, FadeOut, Crossfade }
public readonly struct MusicCue                             // 062. P-26 곡선(모두 Linear, 리뷰 057 R-19)
{
    public MusicCueKind Kind { get; }  public float Seconds { get; }
    public static MusicCue Cut();                           // 이전 곡 즉시 멈춤, 새 곡 위치 0·f 1
    public static MusicCue FadeIn(float seconds);           // 이전 곡이 있으면 즉시 멈춤 — **페이드아웃 중이던 곡·기본 교차에서 내려가던 곡도 그 프레임에 멈춤**(겹쳐 잇는 것은 Crossfade뿐,
                                                            //   PRESENTATION P-26 "페이드인과 이전 곡", 리뷰 057 N-9 [본선]). 새 곡 위치 0에서 f 0 → 1을 seconds. 상수 CrossfadeOut 0.60·CrossfadeDelay 0.40·CrossfadeIn 0.60
    public static MusicCue FadeOut(float seconds);          // 지금 곡의 **지금 f에서** 0까지 seconds, 0이 되면 곡 없음(id 무시)
    public static MusicCue Crossfade();                     // 기본 교차: 이전 곡 지금 f → 0을 0.60초(페이드인 중이었으면 그 순간 f에서), 새 곡은 요청 + 0.40초에 위치 0에서 f 0 → 1을 0.60초.
                                                            //   이전 곡이 없으면 새 곡을 요청 + 0.40초에 같은 곡선으로
}
public sealed class MusicDirector                           // 062. P-26 음악 전환 — 모두 논리 값(§1.10)
{
    public string CurrentTrack { get; }                     // 지금 곡 id(곡 목록이면 그 안의 곡), 없음 null
    public string CurrentRequest { get; }                   // 요청한 id(곡 또는 곡 목록 — 예 "bgm_moss")
    public double Position { get; }                         // 곡 안 논리 위치(초). 곡 끝을 넘친 시간은 다음 곡 위치로(§1.10)
    public float FadeGain { get; }  public float DuckGain { get; }   // f·d. 출력 = f × d × (BgmVolume/100)²(곡 volume은 합성에 들어 있음)
    public void Request(string trackOrPlaylistId, MusicCue cue);
        // 같은 프레임의 요청은 **마지막 하나만** 쓴다(그 프레임의 Sound.Tick에서 적용 — 그 Tick의 Clock이 곡선의 0초). 다른 프레임의 요청은 차례로, 뒤 요청이 그 순간의 f에서 이어받는다(P-26 AC-07, P-24 AC-05).
        // 지금 곡(또는 곡 목록)과 같은 id를 FadeIn·Crossfade로 다시 요청 → 끊지 않고 계속(f가 1 미만이면 그 cue 길이로 1까지)
        // FadeIn·Crossfade(다른 곡 시작) 요청은 예약을 취소한다
    public void Schedule(string trackOrPlaylistId, MusicCue cue, double delaySeconds);   // 예약 하나(새 예약은 앞 예약을 바꿈): 적용 시각 = 이 프레임의 Clock + delay. 그 시각 이후 첫 Tick에서 Request와 같이 적용
    public (string Id, double At)? Scheduled { get; }      // 시험
    public void CancelScheduled();                          // 층 이동 카드 시작(TransitionDirector)·화면 전환 시작(ScreenFlow)이 부름. 창 열기는 취소하지 않음(P-22 AC-08 (b))
    public void Stop(float fadeSeconds);                    // = Request(null, FadeOut(s)), 0 → 바로
    public void Duck(float gain, float seconds);            // sfx_descend_deep 등이 부름(P-26)
    public static string RegionRequest(World w, ContentDb db, bool bossEngaged, bool finalePhase);   // 지역 곡 id(곡 목록)·bgm_boss·bgm_boss_finale(P-26). IC-18 MusicFor 대체
    public void Tick(float dt);
    // 062 덧붙임 [본선]: DuckDownSeconds 0.20·DuckUpSeconds 1.00, TitleTrack·VictoryTrack·FinaleTrack, TracksOf(string id)(곡 목록이면 그 곡들), 시험용 OutgoingTrack·OutgoingGain
    //   (교차에서 내려가는 곡)·PendingTrack(요청 + 0.40초를 기다리는 곡)·StartedTracks(시작한 곡 기록, 최근 StartHistory = 64개)
}
```
- **데이터에 없는 곡 id(P-26, §14.1 36 [본선])**: 곡에도 곡 목록에도 없는 id를 요청하면 새 곡 없이 그 곡선만 적용한다 — FadeIn·Cut이면 이전 곡이 그 프레임에 멈춰 "곡 없음", Crossfade면 이전 곡만 0.60초 동안 내려간다. 오류·경고 없음(규칙 결과 불변, F-024 AC-06).
- **런 종료와 예약(P-22·P-24·P-26, §14.1 31 [본선])**: 런을 끝내는 걸음(`RunEnded`가 든 걸음)에서는 `BossMoments`가 5층 격파 뒤 지역 곡 예약을 만들지 않고, 패배·승리 무대가 시작하는 프레임에 `TransitionDirector`가 `Music.CancelScheduled()`를 부른다(그 앞 걸음의 예약도 버림). 결과·승리 화면으로 바꾸는 `ScreenFlow.ShowStageScreen`도 취소한다(FinishAll 없음 — 무대 클립이 아직 돌기 때문).
- 곡 목록(`AudioLibrary.TryGetPlaylist`)은 차례로 돌고 끝에서 처음으로(P-66 "A·B는 이어 붙어도 자연스럽게"). 층을 내려가도 같은 지역이면 곡과 위치를 이어 간다.
- 타이틀·정령 선택·패배 결과 = `bgm_title`, 승리 = `bgm_victory`(P-26·P-66). 곡이 데이터에 없으면 멈춤(오류 아님 — 061 전).
- 소리 장치 없음·음량 0이어도 논리 값과 `Requests`는 같다(§1.10, F-024 AC-06).
- **AudioSource 넘겨받기(W-10, 062)**: 음악 `AudioSource` 2개(A·B, 교차용). 곡 하나를 트는 소스는 그 곡의 AudioClip을 `loop = true`로 튼다(단일 곡 반복). **곡 목록**이면 `loop = false`이고, 논리 위치가 곡 길이를 넘는 프레임(§1.10 곡 끝)에 같은 소스의 clip을 다음 곡으로 바꾸고 `timeSamples = round(넘친 시간 × 샘플률)`로 맞춘 뒤 `Play`. 소스의 실제 위치와 논리 `Position`의 차가 **0.10초를 넘으면** 소스를 논리 위치로 옮긴다(멈칫 뒤 다시 맞춤). 이것이 CODING_CONVENTION §3 "연출 시간은 dt 합" 규칙의 유일한 예외다: 소리 장치의 재생 위치를 **읽기만** 하고 논리 값은 바꾸지 않는다.
- **곡 합성 시점(R-23, 062)**: 곡은 아래에서만 합성한다 — ① `GameApp.Boot` 끝: `bgm_title` ② 층 이동 카드의 페이더가 검은 동안(`atBlack`, P-20): 도착 층이 쓸 곡 — 그 지역 곡 목록의 곡들, 보스 층이면 `bgm_boss`, 10층이면 `bgm_boss_finale`·`bgm_victory` ③ 이어하기 카드의 검은 동안: 같은 규칙. 그 밖에 아직 합성되지 않은 곡이 요청되면 동기 합성하고 `LateRenders`를 올리며 경고 한 줄(실패 아님 — 시험은 정상 흐름에서 0을 단언).

### IC-21g 보드·카메라 (058 상수·따라가기, 059 표시·보기, 060·064 효과, 066 층 개편, 068 확대)

```csharp
public static class BoardLayers                             // 058. PRESENTATION §1.4 11단계 → SpriteRenderer.sortingOrder 띠(같은 단계 안은 띠 안의 값)
{
    public const int Water = 0, Terrain = 100, Decal = 200, Item = 300, CreatureShadow = 400, Creature = 500,   // [본선 066·077] Creature 띠 안: 500 + 1 + 줄 y(0..98로 자름, P-49 — 아래 줄(y가 큰 쪽)이 앞,
                     Front = 600, Effect = 700, Fog = 800, AboveFog = 900, Cursor = 1000;                        //   같은 줄은 ActorZ로 id가 큰 쪽이 앞). 키 큰 풀 앞 잎은 그 줄의 값을 같이 씀(E-3). **보스는 Item − 5 = 295**,
                                                            //   그 그림자는 Item − 6 = 294 — 모든 생물·아이템 뒤(066, P-49·CONTENT §14; `BoardLayers.cs:3-8`, `BoardView.Ambience.cs:46`·`:223`)
                                                            // **Front 렌더러(600)**(계약 동기화 14 — 리뷰 066, 15 — 리뷰 086 W2-2): 처마(벽 위 칸의 아래 6 ap)와 문 상인방(069 그림만)을
                                                            //   담은 렌더러 하나뿐이다(`BoardView.Layers.cs:24`, `:246`). 머리 위 HP 바는 Front가 아니라 **그 바로 아래, Creature 띠의 맨 위
                                                            //   597~599**다: `HpBack` Front − 3 = 597·`HpLost` Front − 2 = 598·`HpFill` Front − 1 = 599(`BoardView.Effects.cs:785-787`)
}
public sealed class BoardView                               // IC-18에 더함
{
    public FloatingTextLayer Text { get; }  public ParticlePool Particles { get; }  public ShakeState Shake { get; }   // 060
    public bool ShowGrid { get; set; }                      // [본선] 064가 속성을, 066이 그림을(P-40 격자선 알파 GridAlpha 0.15). 설정 적용(AppSettings.Apply)이 씀(`BoardView.Terrain.cs:62`)
    public void SetFacing(int creatureId, bool faceLeft);   // 058. P-05: flipX, 보스는 뒤집지 않음
    public float IdleCycle(int creatureId);                 // 058. 그 생물 idle 한 바퀴(초) = 단계 수 / fps. 기본 대기(2장, seq·fps 없음) = [0,0,0,1] ÷ 2 fps = **2.0초**(P-06, 리뷰 057 R-20)
    public float IdlePhase(int creatureId);                 // 058. P-06: frac(id × 0.6180340) × IdleCycle(id)
    public Vector2 SpriteCenter(int creatureId);            // 058. 그 생물의 **지금** 논리 위치 a.Pos(이동 클립 중이면 움직이는 위치) — 뜀·부딪힘·찌르기·움찔·피하기·시전 들어올림·
                                                            //   **P-49 그림 들어올림(LiftAp 3, 떠 있는 종은 +2 ap + 출렁임 0~1 ap — 3 ap 바닥 들어올림과 합쳐 5~6 ap, `BoardView.Ambience.cs:197-208`)도 빼고**. 그리지 않은 생물 → World의 칸 중심, 모름 → 원점(`BoardView.cs:150-160`).
                                                            //   카메라 목표(P-07 AC-05, `FocusPoint`)는 이것. **공격 대상 표시는 이것이 아니라** `TargetMarkerCenter` = SpriteCenter + (0, 들어올림)
                                                            //   (066 — 리뷰 066 R-1, P-57 "그림 경계"; `TargetMarkerCenter` `BoardView.cs:556`, `SetTargetMarker` `:565-600` — 중심 `:588`). 큰 순간·구슬 출발점도 들어올린 그림 위치를 쓴다.
                                                            //   P-54 마우스 올림 테두리의 중심도 SpriteCenter + (0, LiftOf(id) / 16)이다(093 — IC-21h "HUD 표시 덧붙임")
    public Vector2? WorldToGui(Vector2 world);              // 060. 보드 카메라로 GUI 좌표(왼쪽 위 원점)로. 카메라 없음 → null(FloatingWordLayer)
    public void PlayCreatureClip(int creatureId, string clip, float seconds);   // 060. P-17 클립(없으면 대체 표현), "idle"로 돌아감
    public void Flash(int creatureId, float seconds);       // 060. P-09 하얀 번쩍임
    public void SetMarkedIds(int? attackTargetId, int? aimTargetId);   // 060. P-14: 이 둘에도 HP 바(14×2 ap)를 보인다(PRESENTATION P-14 AC-06). 프레임 6단계에서 059의 Target.Id와 둘째 인자로 채움 —
                                                            //   **둘째 인자 = 조준 커서의 생물, 없으면 마우스가 올라간 생물**(`InfoTooltipLayer.HoverCell` 칸의, 보드에 그려졌고 파티가 보고 기절 중이 아닌 생물 —
                                                            //   기획이 출처, 리뷰 060 M-2). 조준 커서가 아니고 모달 창이 열려 있으면 둘째 인자는 null [본선]
    public int HpBarsShown { get; }                         // 060. P-14 12×1 ap
    public void SetTargetMarker(int? creatureId, bool hidden);   // 059. F-028 "보드 표시": 코드로 그린 네 모서리 괄호 #FFB070(P-57), BoardLayers.Cursor, SpriteCenter를 따라감.
                                                            //   hidden = 조준·살펴보기 커서 모드, 카드·무대, 열린 창(상시 커서 제외)
    public int? TargetMarkerId { get; }                     // 059. 시험: 보이는 표시의 대상(숨김이면 null)
    public CellShade ShadeAt(Pos p);                        // 그대로(규칙 음영). 066 이후 그림은 부드러운 안개(P-42)지만 이 값은 같음
    public float FogAlphaAt(Pos p);                         // 066. 칸 가운데의 지금 안개 알파(0 보임·0.55 기억·0.6 지도만·1 모름, 0.15초 전환) — 시험
    public string TilePieceAt(Pos p, int layer);            // 066. 그 칸에 그린 조각 id(바탕·앞 덮개 — P-43 AC 시험), 없으면 null
    public ClipVisibility Visibility();                     // 058. 지금 보임의 사본
    public Color32[] ComposeRegion(RectInt apRect);         // 060이 만들고 066이 층을 더함. 시험용 CPU 합성(CODING_CONVENTION §4 픽셀 단언): 그 ap 사각형을 그리기와 같은 층 순서로 합친 픽셀(왼쪽 아래 원점, 행 우선)
    public Color32[] ComposeRegion(RectInt apRect, int throughOrder);   // 066 [본선]: sortingOrder ≤ throughOrder인 렌더러만(예 BoardLayers.Fog — 빛 무리 아래의 보드). 위 하나짜리 = int.MaxValue(`BoardView.Effects.cs:1098-1105`)
    public int FloorVariant(Pos p);                         // 066 [본선]: P-46 바닥 변형 0..3(Tile.Floor 칸만, 그 밖 0) = Autotile.FloorVariant(CellHash(runSeed, 층, x, y)) — IC-20a 덧붙임(`BoardView.Layers.cs:161`).
                                                            //   해시 변형 값이다 — 샘돌 칸(아는 샘·마른 샘이 8이웃에 있는 바닥)은 이 값과 무관하게 `spring_stone`을 그린다(DS-33 "고르는 규칙" ①). 그린 조각은 `TilePieceAt`
    public bool IceOverlayShown(int creatureId);            // 077 [본선]: 065 얼음 덮개(`fx_status_icebound`·`_boss`)를 지금 그 생물 위에 그림. 그림이 없거나(→ #DDF4FF 빛, StatusGlowColour) 꽁꽁을 보이지 않으면 false(`BoardView.Status.cs:175-176`)
    public Color32? EmoTint(int creatureId);                // 077 [본선]: "!"/"?" 아이콘에 곱한 색 — 065 그림(`emo_alert`·`emo_lost`)이면 흰색, 코드 글리프면 #FFE36A·#BFE3FF. 아이콘 없음 → null(`BoardView.Status.cs:180-185`)
}
public sealed class CameraRig                               // IC-18 대체 부분
{
    public const float FollowK = 18f, TeleportK = 6f, ArrivalPanK = 5f, ReturnK = 6f, LookK = 6f;   // 058(따라가기·텔레포트), 062(도착 팬 — 한 칸 북쪽에서), 059(보기·돌아감 — P-57·P-65)
    public Vector2 Target { get; }  public Vector2 Position { get; }       // 월드 단위. Position은 Ease.Exp로 Target을 따라감, 쓸 때 화면 픽셀에 맞춤(P-07 AC-03)
    // 068 [본선] (`CameraRig.cs` 줄은 아래 "확대·끌기" 항목):
    public float Scale { get; }                                            // 그리는 배율(화면 픽셀 / ap). Zoom과 같되 0.15초 전환 동안은 옛 값과 새 값 사이(OutQuad)
    public const float ZoomSeconds = 0.15f;  public bool ZoomTransitioning { get; }   // P-65 확대 전환 길이 · 전환 중(Scale ≠ Zoom)
    public const int DragMarginCells = 4;                                  // 끌기 둘러보기: 카메라 중심 = 지도 사각형 + 4칸 안
    public bool StepZoom(int delta);                                       // 확대 입력 한 번(+1 안, −1 밖). 오프셋이 바뀌었으면 true(부르는 쪽이 저장)
    public void SetMapSize(int width, int height);                         // 끌기 자름용 층 크기(칸). ≤ 0 → 자르지 않음. GameApp 프레임 6단계가 부름
    public bool Panning { get; }                                           // 끌기가 카메라를 움직이는 중(첫 Pan ~ EndPan)
    public float WorldPerPixel { get; }                                    // 1 / (16 × Scale)
    public Pos CellAt(Vector2 gui);                                        // GUI 점(왼쪽 위 원점) 아래 보드 칸 — 지금 쓴 카메라(화면 픽셀에 맞춘 위치·그리는 배율, 흔들림 뺌). 지도 밖일 수 있음
    public Vector2 FocusAt(Vector2 centre);                                // CentreFor의 역: 카메라 중심이 안전 영역 가운데에 보이는 월드 점
    public void Follow(Vector2 heroSpriteCenter);           // 058. 프레임 6단계마다 BoardView.SpriteCenter(주인공)로 — 보기·둘러보기 중이 아니면 Target = 그 점을 안전 영역 가운데에 둔 카메라 위치(P-07)
    public void SetTarget(Vector2 focus, float k = FollowK);              // 가장자리 자름 없음(P-07), 안전 영역 = UiZoom.BoardSafeArea(IC-21h)의 가운데
    public void Snap(Vector2 focus);                                       // 층 바뀜·AttachHost·화면 크기 바뀜(P-07 엣지)
    public bool Looking { get; }                                           // 059: 보기 덮어쓰기(Tab·위험 태그 P-57, 둘러보기 P-65) 중 — 그동안 Follow는 Target을 바꾸지 않음
    public bool CellInSafeArea(Pos cell);                                  // 059: 그 칸이 안전 영역 사각형 안에 다 들어옴(F-028 "카메라")
    public void LookAt(Vector2 focus, float k = LookK);                    // 059: Looking = 참, Target = focus를 가운데에(P-57). 부르는 쪽: Tab·위험 태그 뒤 대상 칸이 CellInSafeArea가 아닐 때만
    public void ReturnToHero();                                            // 059: Looking = 거짓, k = ReturnK로 주인공에게(P-65 돌아감). InputRouter.OnSubmitted(명령이 Core로 나감)·자동 행동 걸음 시작이 부름
    public void Tick(float dt);                                            // 따라가기 + Shake 더하기(060) + 확대 전환(068)
    public int Zoom { get; }                                               // [본선 068] Z = max(1, ZoomFor(H) + ZoomOffset). 전환 중에도 이미 새 단계(그리는 값은 Scale)
    public static int ZoomFor(int screenHeight);                           // **그대로**: max(1, Mathf.RoundToInt(h / 360f)) — `Mathf.RoundToInt`는 0.5에서 짝수로(900 px → 2). UiZoom.U와 무관(리뷰 057 W-1)
    public void Pan(Vector2 deltaWorld);  public void EndPan();            // [본선 068] 끌기 둘러보기(P-65 한계) — Looking을 쓰고 돌아감은 ReturnToHero
}
```
- **안개 텍스처(P-42, 066 — 리뷰 057 R-21)**: 층마다 텍스처 하나, **점 = 8×8 ap, 칸마다 2×2 점**(점 중심 = 칸 안 4·12 ap), 크기 (2W + 2)×(2H + 2) — 가장자리 한 점 띠는 지도 밖 = 모름(알파 1)이라 바깥과 이어진다. 쌍선형으로 그리므로 칸 가운데(8 ap)는 그 칸 네 점의 평균 = 그 칸 상태의 알파(기억 0.55 정확). 벽 면 규칙(아래 칸과 더 어두운 쪽)은 점 값에 적용. 바뀐 칸의 점만 0.15초 동안 다시 쓴다(IC-21l ④).
- **모르는 칸의 벽 모양(판정 E-4, 리뷰 066 — 066 [본선], 계약 동기화 14)**: P-43 면·윗면 조각 고르기, 윗면 4비트 마스크, P-42 면 안개 규칙은 **지도 밖·벽(숨은 비밀 문 포함)·파티가 아직 모르는 칸**을 벽 모양으로 본다(`ShapeWall`, `BoardView.Layers.cs:693-697`) — 그래서 아는 벽 아래의 모르는 칸은 알게 될 때까지 벽으로 읽히고, 그린 조각이 거기 무엇이 있는지 알려 주지 않는다. 처마와 P-41 벽 접촉 그림자는 **아는 벽(과 지도 밖)만** 쓴다(`KnownWall` :686, `IsEave` :699, 그림자 :724-725). 칸의 상태가 바뀌면 그 둘레를 다시 그리고, 벽 모양이 바뀌었으면(비밀 문 드러남·벽을 알게 됨) 두 줄 위 칸도 다시 그린다(`:430-438`).
- **시전 대체 외곽선의 색(P-16·P-17 AC-06, PRESENTATION §14.1 33 — 060 가정을 074가 확정 [본선])**: 대체 표현 "cast = idle 0번 장 + 1 ap 떠오름 + 외곽선 1 ap"의 외곽선은 **시전하는 생물 자신의 속성**의 밝은 색(`BoardView.ElementLight(생물 속성)`, `CastOutlineColour`로 읽음)이다. 고리(`SetBurstRing`)·칸 물들임(`TintCells`)·입자는 **기술의 속성** 색이다. 외곽선 그림은 `SpriteBank.OutlineOf(Sprite)`(사방 1 px 큰 캔버스에 그림의 상하좌우 이웃인 투명 픽셀만 흰색 — 색은 렌더러가 입힘, 원본 그림마다 캐시, 읽을 수 없는 텍스처 → null)로 만든다.
- **BoardView·CameraRig 덧붙임(058~062 — [본선], 목록은 IC-21n)**: 방향·뒤집기 시험(`IsFacingLeft`·`IsFlipped`), 부딪힘(`Bump(int, Dir)`·`BumpsStarted`·`BumpDistance`·`BumpHalfSeconds`·`HopHeight`), 대기(`IdleFrame`·`IdleFps`·`IdlePhaseFactor`), 달리기 클립(`EndRun`·`RunClock`·`RunFrame`·`RunContinueSeconds` 0.05 — 이동 클립을 넘어 이어지는 생물별 달리기 시계, 리뷰 060 H-2), 클립(`HoldCreatureClip`·`CurrentClip`), 타격(`FlashStrong`·`FlashPattern`·`Flinch`·`Dodge`·`IsWhite`), 기절(`BeginFaint`·`EndFaint`·`IsFainting`·`GhostCount`·`GhostAlpha`; **생성 기절**(그 그림에 `_faint` 클립이 없을 때)**의 주저앉기 = `SpriteBank.Squash` [본선 060]** — 클립 진행 1/3 전 100 %, 2/3 전 75 %, 그 뒤 50 %, 대응 규칙은 IC-21n `SpriteBank` 행 = P-15 AC-05), HP 바(`SetHp`·`HpBar`·`HpBarView`·`FillAp`·`FillColour`·바 상수), 퍼짐 고리(`SetBurstRing`·`HideBurstRing`·`BurstRingRadius`·`BurstRingCentre`·`BurstRingColour`), 시전(`SetCastLift`·`CastOutlineShown`·`CastOutlineColour`), 칸 물들임(`TintCells`·`TintAlphaAt`·`TintCount`), 보스 그림(`SetBossPhase`·`ShownPhase`·`ShownPictureKey` — 062, 보스 바 초상이 따라감), 공격 대상 표시 상수(`MarkerColor`·`MarkerOutline`·`MarkerLeg`·`MarkerGapMin/Max/New`·`MarkerPulseSeconds`·`MarkerCloseSeconds`)와 `TargetMarkerGap`·`TargetMarkerCenter`(059 — P-57 이름), 떠오르는 글자(`ShowText`·`LastNumberCell`·`NumbersShown`), 연출 끝(`EndMotionEffects` — FinishAll이 부름, `ClearOverlays` — 화면 전환). `CameraRig`: `ArrivalPan()`·`ArrivalLeft`·`ArrivalSeconds` 1.0(062 P-21), `ZoomOffset`(058 보관 → 068이 적용), `SafeArea`·`SetScreen(w, h)`, `CurrentK`, `PixelPosition`·`CentreFor`·`GuiPointOf`, `Shake`·`ShakeOffset`, `TeleportCells`·`TeleportSeconds`, `PixelsPerZoomStep` 360. 옛 `ShowNumber`·`FloorVariants`·`FloorVariantCount`·`RememberedPercent`는 **066이 지웠다**(IC-21a 대체 행). 064·066·077·081이 더한 `BoardView` 멤버(부분 클래스 Status·Moments·Terrain·Ambience·Layers)는 IC-21o 표.
- **보드 읽기의 뜻(085·093 — [본선], 계약 동기화 15, 리뷰 085 W-2·093 W-1, 075 N-1에서 미룬 064 읽기)**:
  - `IReadOnlyList<string> StatusDisplays(int id)` = P-29의 입자 표시(많아야 `MaxStatusDisplays` 2개, `StatusPriority` 차례). **사본이 아니라 그 생물 자신의 목록을 감싼 읽기 전용 살아 있는 보기**다 — 부를 때 다시 채우고(`BoardView.Status.cs:85-90`, 채우기 `Displays` `:335-345`), 같은 생물에 대한 다음 호출과 **보드 프레임마다**(`TickStatus` `:453`) 덮어쓴다. 그러므로 **다음 호출이나 다음 `Tick`까지만 유효**하고, 들고 있으려면 복사한다(085가 "할당 없음"을 위해 사본에서 바꿈 — CODING_CONVENTION §3). 보이지 않는 생물 → 공유된 빈 읽기 전용 인스턴스(`NoDisplays`, `:92`) — 늘 같은 객체이므로 비교·변경에 쓰지 않는다. 목록을 훑는 동안 같은 생물의 `StatusDisplays`를 다시 부르지 않는다.
  - `float StatusTintStrength(int id)` = 지금 P-29 물들임 세기 0..1(없음·보이지 않음 → 0, `:95`; 색은 `StatusTintColour`). `int DazeDotsShown(int id)` = 지금 머리 위에 켜져 있고 알파 > 0인 어지럼 점 수(보이지 않음·점 없음 → 0, `:119-128`). `int StatusJitterAp(int id)` = 겁먹음 떨림의 x 오프셋 ap(+1/−1, 겁먹지 않음·보이지 않음 → 0, `:131`). 셋 다 읽기만 하고 할당하지 않는다.
  - `float LiftOf(int id)` = **마지막으로 그려진** P-49 들어올림(ap — 3, 떠 있는 종 5~6) = 그 생물이 마지막으로 놓일 때(`ApplyTransform` → `PictureLift`) 캐시한 `LiftNow` × 16(`BoardView.Ambience.cs:180`, 캐시 `:206`). 보이지 않는 생물 → 0. **읽기 전용**(093, 리뷰 093 F-1): 출렁임을 다시 계산하지 않고 보드 상태를 바꾸지 않는다 — `BoardView.Tick`은 모든 생물의 `ApplyTransform` 뒤에 `TickTerrainFx`로 보드 시계를 올리므로(`BoardView.cs:373`·`:379`), 같은 프레임의 뒤에 읽어도 그 프레임에 놓인 그림·P-57 표식(`TargetMarkerCenter` = `Pos + LiftNow`)·빛 무리와 같은 값이다. Runtime의 호출자는 HUD P-54 테두리 하나(`HudLayer.Dynamic.cs:583`).
- **확대·끌기(068, P-65 — [본선], `CameraRig.cs:69-251`)**: ① `ZoomOffset` set은 −1..+1로 자르고 바뀐 단계로 **바로**(전환 없음 — 부팅·설정, `:124-132`). ② `StepZoom(+1)`은 오프셋이 이미 +1이면 무시, `StepZoom(−1)`은 오프셋이 이미 −1이거나 `ZoomFor(H) + 오프셋 ≤ 1`이면 무시, 그 밖은 오프셋 ±1 → 단계가 바뀌면 지금 그리는 Scale에서 0.15초 OutQuad 전환(단계가 그대로면 전환 없음). 0 → false(`:140-156`). **전환은 장치에 대상(첫 `SetTarget`/`Snap` 뒤)과 화면 크기(`SetScreen`)가 있을 때만 돈다** — 없으면 바로 새 단계(`:164-172`). 돌고 있는 전환은 `Snap`(`:343-349`)과 바뀐 `SetScreen`(`:259-272` — 새 Zoom으로 바로)이 그 자리에서 끝낸다(Scale = Zoom). 배율이 바뀔 때 위치·목표는 안전 영역 가운데에 보이던 월드 점을 지킨다(`SetScale` — `FocusAt`→`CentreFor`). ③ `Pan(d)`: 대상이 없으면 아무것도. 위치 = 목표 = 위치 + d(누그러뜨림 없음), `SetMapSize`가 있으면 x ∈ [−4, W + 4], y ∈ [−H − 4, 4]로 자름, `Looking`·`Panning` 참, 도착 팬·돌아감 끝(`:208-228`). `EndPan()`은 `Panning`만 끈다 — 카메라는 `ReturnToHero`(다음 명령)까지 그 자리. ④ 클릭 칸: `InputReader`가 `CameraRig.CellAt(gui)`로 칸을 구한다(`InputReader.cs:60`)(P-65 "클릭한 칸 계산은 지금 카메라 기준"). 시험이 보는 값: `Zoom`·`Scale`·`ZoomTransitioning`·`Panning`·`Looking`·`Position`.
- **생물 그리기 깊이와 줄(066·077·081 — [본선], 리뷰 066 W2-1·077 W-A·W-D·081 W-1)**:
  - **줄 순서**: 생물의 `sortingOrder` = `Creature + 1 + clamp(y, 0, 98)`(보스 = `Item − 5`), 동기화 때(`BoardView.cs:738`). **이동 클립 중**(보스 아님)은 발이 있는 줄의 값 `FeetRowOrder`: 발 = `Pos.y − 0.5 + LiftNow`(뜀·찌르기 없음 + P-49 들어올림), 줄 r = ⌈−발 − 1e-4⌉ − 1(줄의 아래 선 위의 점은 위 줄), 0..98로 자름(`BoardView.cs:480`, `:493-498`; ActorZ `BoardView.Ambience.cs:211`). 그래서 북쪽으로 한 칸 걷는 생물(들어올림 3 ap)은 클립의 약 t = 0.81(1 − 3/16)에서 새 줄 값으로 **한 번에** 바뀌고, 그 프레임부터 그 줄의 키 큰 풀 앞 잎(같은 값, 더 가까운 z)이 그림 아래쪽을 덮는다 — 줄 단위라 한 프레임에 바뀌며 걸음 끝 동기화보다 이르다(한 줄씩 드러나는 것이 아님). `EndMoves`가 도착 줄 값을 쓴다(`:419-428`).
  - **값 복사**: `SetActorOrder`가 몸의 값을 물들임·빛·얼음·시전 대체 외곽선·영입 외곽선에 같이 쓴다(바뀔 때만, `BoardView.cs:502-511`).
  - **같은 줄 안의 깊이**: 몸 z = `ActorZ(id)` = −(id & 0x3FFF) × 0.0001(id가 큰 쪽이 앞). 덮개는 그 한 걸음(0.0001) **안**의 지역 z: 시전 대체 외곽선(P-17 — `CastOutlineShown`; 코드 `LiftOutlineZ`) = −0.00001(internal), 물들임·빛·영입 외곽선(`RecruitOutlineAlpha`) `OverlayZ` = −0.00002, 얼음 `IceOverlayZ` = −0.00004(`BoardView.Status.cs:620-656`). 순서 = 몸 < 시전 대체 외곽선 < 물들임·빛·영입 외곽선 < 얼음(PRESENTATION P-49 — 084), 그리고 같은 줄의 id가 더 큰 생물보다 늘 뒤(찌르기·이동 끝이 겹쳐도). 시전 대체 외곽선은 다른 곳에서 지역 0에 만들어지므로 `ApplyTransform`마다 `KeepOverlayDepth`가 값이 다를 때만 z를 고쳐 쓴다(할당 없음, `BoardView.cs:479`, `BoardView.Status.cs:650-656`).
  - **시험이 보는 표면(계약 동기화 14 — 리뷰 086 W-11)**: Runtime 어셈블리에는 `InternalsVisibleTo`가 없으므로(있는 것은 `Core/AssemblyInfo.cs`뿐) `LiftOutlineZ`·`OverlayZ` 같은 internal·private 값은 시험이 읽을 수 없다. 덮개 깊이·순서는 생물 GameObject의 **자식 이름**으로 찾아 단언한다: `StatusTint`·`StatusGlow`·`IceOverlay`(`BoardView.Status.cs:513`·`:561`·`:530`), `Outline`(시전 대체 외곽선, `BoardView.Effects.cs:573`), `RecruitOutline`(`BoardView.Moments.cs:683`) — 이 이름은 계약이다(`FxArtTests.cs:303-324`가 씀). 보드 효과 스프라이트는 GameObject 이름 `"Fx " + tag`(`BoardView.Moments.cs:723-725`)이고 수는 `FxCount(tag)` — 가시 함정 가시의 tag는 `"spike"`(`BoardView.Terrain.cs:367`), 흰 번쩍임은 `"trap_flash"`.
  - **키 큰 풀 앞 잎(P-37)**: 값 `LeafOrder` = `Creature + 1 + clamp(y, 0, 98)`, z `LeafZ` = −2(모든 생물보다 가까움) — 줄 y의 잎은 줄 y와 그 위 줄(y가 작은 쪽)의 생물 앞, 아래 줄(y가 큰 쪽) 생물 뒤(E-3, 리뷰 066 R-9; `BoardView.Terrain.cs:620-633`). 앞 잎 변형 = `FrontLeafVariant(cell)` = `Autotile.GrassVariant(CellHash(…))`(`:643`).
  - **가시 함정(P-35, 077 — DECISIONS 065 판정)**: 보이는 칸의 `trap_spike` 발동은 가시 3개(올라감 `SpikeRiseSeconds` 0.05, 끝 `SpikeSeconds` 0.15 — 클립 배율로 늘어남). 각 가시의 그림은 높이가 `SpikePeakFrom` 0.9(5 ap 중 4.5 = 반올림해 다 나옴, private) 이상인 동안 `fx_spike` 1번 장, **긴 프레임이 꼭대기를 건너뛰었으면 올라감이 끝난 뒤 첫 프레임에 한 번** 1번 장, 그 밖 0번 장(그림 없으면 코드 가시 하나)(`BoardView.Terrain.cs:358-379`, `:408`).
- **카메라 시험**: 058 = P-07 AC-01~05(AC-05: 이동 클립 0.05초에 목표 x = 출발 칸 중심 + 0.5칸), T028 다시 쓰기(IC-21a). 059 = P-57 AC-02(위험 태그 클릭으로 안전 영역 밖 대상 → `LookAt`, 이어서 Space → 돌아감), F-028 Tab 카메라. 068 = P-65 AC-04(같은 돌아감 곡선).

### IC-21h 픽셀 UI (058 `UiZoom`·`UiItem` 필드, 067 나머지)

```csharp
public static class UiZoom                                  // Systems(058 — 062 카드가 먼저 씀). P-50 순수 함수(SPIRITDEPTHS-071 식, 리뷰 057 R-10)
{
    public const int FrameW = 480, FrameH = 360, MinH = 344, SafeTop = 8, SafeBottom = 352;
    public static int U(int width, int height);             // max(1, min(floor(w / 480), floor(h / 344))) — **보드 줌 Z와 따로 계산**(Z는 CameraRig.ZoomFor)
    public static Vector2Int Virtual(int width, int height);   // 가상 화면 (floor(w / U), floor(h / U)) up
    public static Vector2Int FrameOrigin(int width, int height);   // 전체 화면 틀(480×360 up)의 왼쪽 위 up = (floor((Vw − 480) / 2), floor((Vh − 360) / 2)) — **음의 몫도 내림**(Vh 345 → −8)
    public static RectInt Frame(int width, int height);     // 그 틀의 화면 픽셀 사각형 (ox·U, oy·U, 480·U, 360·U). 지원하는 크기(Vh ≥ 344)에서 위아래 최대 8 up가 화면 밖(잘림) —
                                                            //   그래서 틀 안의 글자·단추·그림 블록은 틀 y 8~352 up 안에 둔다(SafeTop·SafeBottom). 배경은 화면 전체
    public static Rect BoardSafeArea(int width, int height);   // P-60 보드 안전 영역 (0, 28, Vw − 34, Vh − 60) up → 화면 픽셀(GUI 좌표, × U). 1280×720 → 가운데 가상 (303, 178)
    public static int FontPx(UiFont font, int u);           // P-52: Body 8·Small 7·Title 10·Banner 16 up × U, 단 U = 1이면 Small = 8 — 글꼴 크기(화면 픽셀)
}
public enum UiFont { Body, Small, Title, Banner }
```
- 예(P-50 표와 같음): 1280×720 → U 2, 가상 640×360, 틀 원점 (80, 0). 1920×1080 → U 3(min(4, 3)), 가상 640×360. 1600×900 → U 2, 가상 800×450, 원점 (160, 45). 1024×720 → U 2, 가상 512×360, 원점 (16, 0). 1280×688 → U 2, 가상 640×344, 원점 (80, −8). 1280×687 → U 1, 가상 1280×687. 480×344 미만(지원 밖)도 U = 1. 058이 P-50 표의 13개 크기를 모두 시험한다(`GP/Systems/UiZoomTests`).

```csharp
public sealed class UiItem                                  // Systems. 058이 덧붙임(기본값이면 지금 그리기와 같음)
{
    public float Alpha = 1f;                                // 그리기 알파 곱(HUD 숨김 P-60, 배너, 떠오르는 낱말)
    public Color32? TextColor;                              // null = 스킨 색
    public int FontPx;                                      // 0 = 스킨 크기
    public bool Outline;                                    // 1 화면 픽셀 8방향 외곽선 #1B1426(P-13·P-22) — UiRoot.OnGUI가 같은 글을 8번 비켜 그린 뒤 본 글
    public bool ClickThrough;                               // UiRoot.HitTest가 건너뜀: 클릭·올려 두기·휠이 밑의 보드로(P-60 가이드 알림·커서 안내 열, 바쁨 표시 — F-021 AC-07)
    public Rect? Clip;                                      // 062: Label만 — 이 화면 사각형 안만 그림(UiRoot가 GUI.BeginGroup으로). 배너 제목 두 띠(W-2)
    public const int CenteredLabelStyle = 13;               // 062: 가운데 정렬 글 스타일 번호(Systems에 둠 — Fx가 UI를 참조하지 않게, UiStyles.Centered가 같은 값)
    public UiItem Copy();                                   // 062: 얕은 복사(캐시 항목의 흐려진 사본 — HUD 알파·알림 페이드)
    // 064·067 덧붙임 [본선] (`Systems/UiItem.cs:72-95`):
    public string Sound;                                    // 064 P-62: Button을 누르면 요청할 소리 — null = sfx_ui_click, "" = 없음(동작이 제 소리를 냄, P-64), 그 밖 그 id(UiSounds 상수). 꺼진 단추는 소리 없음
    public string Tooltip;                                  // 067 P-53: 올려 두기 툴팁 글(Keys.Format을 거친 CONTENT §16.7 줄), null = 없음. Label은 올려 두기를 받지 않음
    public Color32? Tint;                                   // 067: 그리기 색에 곱하는 색(아이콘 물들임 — 흰 외곽선 그림을 #FFE9A8로), null = 없음
    public UiItem WithSound(string sfxId);                  // 064: Sound를 쓰고 this(빌더)
    // **새 필드 규칙(080 — 리뷰 080 W-6, 아래 "HUD 항목 풀")**: UiItem에 필드·속성을 더하면 `HudLayer.ResetItem`에도 새 항목의 값으로 되돌리는 줄을 더한다
}
public sealed class UiRoot                                  // 067이 바꿈 [본선]
{
    public int Zoom { get; }                                // = UiZoom.U(ScreenSize) — 모든 레이어가 up × Zoom으로 사각형을 만든다 [본선 058]
    public int FontSize { get; }                            // 067: UiZoom.FontPx(Body, Zoom)(`UiRoot.cs:126`)
    // 058 덧붙임 [본선] — UiItem 새 필드를 그리는 규칙의 순수 함수(시험): static OutlineColor(#1B1426)·OutlineOffsets(8방향), static TintOf(UiItem, Color guiColor)
    //   (067부터: GUI 색 × Tint(있으면, 채널마다 곱) → 알파 × clamp01(Alpha) — `UiRoot.cs:102-113`), static FontPxOf(UiItem, int skinPx), static DrawsOutline(UiItem), static NeedsOwnStyle(UiItem).
    //   옛 Scale·FontSizeFor·RefWidth/RefHeight/MinScale/BaseFontSize는 **067이 지웠다**
    // 064·067 덧붙임 [본선] (`UiRoot.cs:151-246`):
    public PixelTextCache PixelText { get; set; }           // 067 P-52: 픽셀 글자 텍스처 캐시(GameApp이 AppServices.PixelText를 넣음)
    public Action<UiItem> PressSound { get; set; }          // 064 P-62: Click·RunPendingPress가 OnClick을 부른 **뒤** 그 단추로 부름(GameApp → UiSounds.PlayPress). 꺼진 단추는 오지 않음
    public double Now { get; set; }                         // 067 P-51: 눌린 모습의 시계(GameApp이 프레임마다 FxTime으로)
    public const float PressedLookSeconds = 0.10f;          // 067 P-51: 누른 뒤 눌린 모습을 지키는 시간
    public void ShowPressed(string name, float seconds = PressedLookSeconds);   // 067 P-51·P-53·P-56: 그 이름의 단추를 Now부터 seconds 동안 눌린 모습으로(늘리기만). null → 아무것도
    public bool ShowsPressed(UiItem item);                  // 067 P-51 AC-04: Button이고 이름이 있고 Now < 눌린 모습 끝
    // Click·RunPendingPress 차례: OnClick → PressSound → ShowPressed(이름) → Refresh
    // UiItem.Rect는 지금처럼 화면 픽셀. 067 뒤 HUD·창 레이어는 정수 up × U로만 만든다(P-50 AC-02)
}
public static class TextMeasure                             // Systems(060이 만듦 — FloatingWordLayer, 067 로그가 씀). 글 폭(화면 픽셀) — OnGUI 밖(Build)에서 쓴다
{
    public static int Width(string text, int fontPx, Font font);   // font가 있으면 Font.RequestCharactersInTexture + GetCharacterInfo의 advance 합.
                                                                    // font null·글자 정보 없음 → 결정적 추정: 한글·CJK = fontPx, 띄어쓰기 = ceil(fontPx × 0.3), 그 밖 = ceil(fontPx × 0.55)
    public static int Estimate(string text, int fontPx);           // 060: 위 결정적 추정만(시험·글꼴 없는 CI)
}
// [본선 067 — 계약 동기화 14에서 실제 모양으로 바꿈: 아래 셋은 058 계약 초안과 시그니처가 다르다(IC-21o "지운·바뀐 멤버")]
public readonly struct LogRow { public LogRow(string text, int entry, bool newest);  public string Text { get; }  public int Entry { get; }  public bool Newest { get; } }   // UI/Hud
public static class LogLayout                               // UI/Hud(067, `UI/Hud/LogLayout.cs:37-80`). P-60 로그 줄바꿈 — 순수(측정 함수를 받음)
{
    public static List<string> Wrap(string text, Func<string, int> width, int maxWidth);   // 한 항목의 줄(≥ 1줄; null·빈 글 → 빈 줄 하나). 띄어쓰기에서 줄바꿈, 띄어쓰기 없이 넘는 덩어리만 글자 사이에서
    public static List<LogRow> Visible(IReadOnlyList<string> entries, int n, Func<string, int> width, int maxWidth);
        // entries = 오래된 것부터. 보이는 줄(위 → 아래). 가장 새 항목부터 위로: 다음 항목이 남은 줄에 통째로 들어가지 않으면 그것과 더 오래된 것은 안 보임.
        // 가장 새 항목 하나가 n줄보다 길면 그 마지막 n줄. 항목 없음·n ≤ 0 → 없음. n = `UiLayout.HudLogLinesFor(w, h)`(5, 가상 높이 < 300 up이면 3). Newest → 알파 `HudLayer.LogNewestAlpha` 1.0 / 그 밖 `LogOlderAlpha` 0.85(`HudLayer.cs:52`, `:242`·`:252`·`:259`)
}
public enum ChromePiece { Window, Button, ButtonDown, ButtonOff, Slot, Tag, Toast, Bar }   // UI/Kit. 크기(up, 정사각)·테두리: Window 16/5, Button·ButtonDown·ButtonOff 8/3, Slot 10/3, Tag 12/3, Toast 8/3, Bar 6/2
public static class UiChrome                                // UI/Kit(067, `UI/Kit/UiChrome.cs:36-303`). P-51 조각 — 그림(070, DS-33 `ui_frame_*`)이 없으면 P-51 색표로 코드가 그린 경사 테두리(대체 표현 — AC는 대체에서도 통과)
{                                                           // 픽셀 배열은 행 우선 **위 행부터**(GUI 차례)
    public static int Size(ChromePiece p);  public static int Border(ChromePiece p);  public static string Id(ChromePiece p);   // Id = "ui_frame_window", "ui_frame_button_down" …
    public static bool TryPiece(string chromeId, out ChromePiece piece);
    public static int Border(string chromeId);              // 모르는 id → 0
    public static Color32[] DrawnPixels(string chromeId, SpriteBank art, out int n, bool hover = false, Color32? tint = null);
        // **실제로 그리는** 픽셀(n×n, 위 행부터): art에 그 id가 그 크기로 있으면 그것, 없으면 Pixels(코드 대체) → 올려 두기 테·물들임. 모르는 id → null(n 0) — NineSlice.Compose 시험이 이것을 씀(리뷰 057 W-7·067 F-13, P-51 AC-03)
        // **아트 경로의 P-51 채움 알파(087 — 리뷰 070 R-4 (a), 계약 동기화 15, `UiChrome.cs:107-138`)**: DS-30 색은 불투명이므로 Slot·Toast 두 조각만 색표의 반투명 채움을 되살린다 —
        //   가운데 픽셀(px[(n/2)·n + n/2])과 **RGBA가 같은 모든 픽셀**을 Slot은 `UiPalette.SlotFill`(#000000 a = 89, α0.35)로, Toast는 같은 RGB에 a = 242(α0.95, private `ToastFillAlpha`)로 바꾼다.
        //   가운데가 투명(a 0)하면 아무것도 바꾸지 않는다. 다른 조각(창·단추·태그·막대)과 가운데 색이 아닌 픽셀(테두리·안쪽 선·씨앗)은 그린 그대로(불투명). 코드 대체 경로(Base)는 그대로.
        //   그다음 올려 두기 테·물들임(알파 보존). 이 규칙은 위치·링을 보지 않으므로 아트 쪽 조건이 DS-33 ui_chrome 행에 있다(채움 = 링 0~1에 없는 평평한 한 색 — 092 시험이 지킴)
    public static Texture2D Piece(string chromeId, SpriteBank art = null);   // 같은 픽셀(DrawnPixels — 아트 경로의 채움 알파 포함)의 새 Point 텍스처(아래 행부터) — **부르는 쪽이 소유하고 Destroy**. 모르는 id → null
    public static Color32[] Pixels(ChromePiece p, bool hover = false, Color32? tint = null);   // 코드 대체
    public static Color32[] FlipRows(Color32[] px, int n);  public static Color32 Over(Color32 under, Color32 top);  public static Color32 Bright(Color32 c, float k);   // 도우미
}
public static class NineSlice                               // UI/Kit(067, 같은 파일 `:310-358`). AD-78 CPU 9-slice — IMGUI가 그리는 것(조각 ×U 최근접, 테두리 × U)과 같은 픽셀. **Draw 없음**(그리기는 UiSkin의 GUIStyle)
{
    public static Color32[] Upscale(Color32[] piece, int n, int scale);
    public static Color32[] Compose(Color32[] piece, int n, int border, int scale, int w, int h);   // w×h 픽셀(위 행부터). 모서리는 border × scale 그대로, 변·가운데는 최근접으로 늘림
    public static int Source(int i, int len, int n, int border, int scale);   // 한 축에서 출력 픽셀 i의 원본 픽셀(len < 2 × border × scale이면 반씩 제 모서리)
}
public static class PixelFont                               // Systems — 060이 `.`·`+`를, 067이 나머지를 넓힘. 3×5, 1 up 자간, 그림자(P-52)
{
    public static bool[] Glyph(char c);  public static bool Has(char c);   // [본선 067] 숫자·라틴 대문자(소문자는 대문자로)·`+ - ? .`(060) + `/ : % ( ) ! ×`·띄어쓰기(067). 모르는 글자 → '?' 모양(`Systems/PixelFont.cs:18-48`)
    public const int Width = 3, Height = 5;                 // 글자 칸 크기(up) — 그대로
    public static int TextWidth(string s);                  // up(자간 포함) = n × (Width + 1) − 1, null·빈 문자열 → 0. **이름이 `Width(string)`가 아니다**:
                                                            //   상수 `Width`와 같은 이름의 메서드는 CS0102라 060이 `TextWidth`로 만들었다(리뷰 060 계약, 계약 동기화 13에서 바꿈 — 067은 이 이름을 쓴다)
}
public sealed class CursorSprites                           // UI/Kit(067 — AppServices.PixelCursor, `UI/Kit/CursorSprites.cs:25-145`). P-59 하드웨어 커서: Cursor.SetCursor(텍스처 × U, 기준점 × U). 실패·그림 없음 → OS 커서
{
    public const string Point = "cursor_point", Aim = "cursor_aim", Attack = "cursor_attack", Grab = "cursor_grab";
    public string CurrentId { get; }                        // 위 넷 중 하나 — P-59 AC가 단언
    public bool Grabbing { get; set; }                      // 068 끌기 둘러보기가 씀(IC-21d "끌어 둘러보기") — 참이면 늘 Grab
    public int Sets { get; }  public bool UsesOsCursor { get; }   // 시험: SetCursor 횟수, 지금 OS 커서인가
    public static Vector2Int HotspotOf(string id);          // 기준점(ap): aim·attack (5, 5), grab (6, 6), point (1, 1)
    public string Choose(AppServices s, InputFrame frame);  // 순수 판정: Grabbing → grab; 모달 조준 커서(Aim·Throw·Ribbon 모드) → aim; 모달 창 열림·마우스 칸 없음 → point;
                                                            //   그 칸의 ClickCommand가 Approach, 또는 Move이고 그 칸에 파티가 보는 살아 있는 야생 → attack; 그 밖 point
    public void Update(AppServices s, InputFrame frame);    // Choose 후 id나 U가 바뀌었을 때만 SetCursor(프레임 6단계 끝)
    public void Release();                                  // 늘린 커서 텍스처 Destroy(GameApp.OnDestroy)
}
```
- **HUD·창의 새 동작(067)**: P-60 배치(파티 패널 왼쪽 아래, 그 위 로그 5줄·상자 없음, 가이드 알림·커서 안내 열 왼쪽 위, 보스 바 줄 위 가운데, 층 표지·시각 오른쪽 위, 기술·도구 줄 오른쪽 아래, 태그 열 오른쪽, 바쁨 표시 파티 패널 오른쪽 — 사각형은 P-60 표 식 그대로), 도구 막대·키 누름 0.10초 표시·길게 누르기(기다리기 0.5초 → `Rest`, 기술 칸 0.5초 → 기술 정보)·툴팁(0.50초, 0.25초 안 재진입 즉시)·상태 아이콘·가방 칸·태그 다섯(위험·공격·전리품·이어 가기·계단 — `Router.Target`·`Router.Resume` 읽기, 클릭은 `Router.SubmitRaw`(위험 = `NextTarget`, 공격 = `Approach`, 전리품 = `PickUp`, 계단 = `Descend`, 이어 가기 = `Resume`))·바쁨 표시(`Player.Blocking || Router.AutoPhase`, P-61 각도 = 연출 시계 × 12단계)·정보 패널 "클릭하면" 줄(P-58)·모달 바깥 클릭 = 그 창의 Esc(P-51)·장막 알파 0.5. **오른쪽 클릭 행동 메뉴는 만들지 않는다**(055 결정 — "클릭하면" 줄로 대체).
- **클릭을 넘기는 HUD 요소(067)**: 가이드 알림·커서 안내 열과 바쁨 표시의 항목은 `ClickThrough = true`(P-60, F-021 AC-07 — 알림이 떠 있어도 그 밑 칸 클릭은 같은 명령). 로그(클릭 → 로그 창, 휠 → 굴림)·파티 패널·층 표지(툴팁)·기술·도구 줄·태그 열은 지금처럼 자기 동작.
- **HUD 표시 덧붙임(085·087·093 — [본선], 계약 동기화 15)**:
  - **바쁨 표시 아트(P-61, 087 — 리뷰 070 R-3)**: `ui_busy` 그림이 있으면 회전 단계 `BusyStep`(= ⌊FxTime × 12⌋ mod 8, `HudLayer.Dynamic.cs:735`)의 **프레임 `BusyStep mod 프레임 수`**를 그린다(`it.Sprite` = 그 프레임 — 키의 0번 장이 아님, `:739-747`; 070은 4장 0°/45°/90°/135°라 단계 4..7은 0..3을 되풀이). 프레임은 `SpriteBank`마다 한 번 풀어 두고(`BusyFrame` `:712-727` — 뱅크가 바뀌면 다시, `SpriteBank.Destroy`로 지워진 장은 그 장만 다시) 프레임마다 할당하지 않는다. 그림이 없거나 0장이면 지금처럼 코드 대체(2×2 up 점 넷, 45° 단계). 항목 `Text` = `BusyStep` 숫자(시험용).
  - **집중 표시(P-54·P-50, 087 — 리뷰 070 R-5)**: `FocusId`가 있으면 모드 칸 위에 `ui_icon_focus`를 **8U × 8U**(1 ap = 1 up)로 (mode.x + 3U, mode.y − 1U)에 그린다(`HudLayer.cs:201`) — 보이는 6×6은 up (mode.x + 4 … + 9, mode.y … + 5)로 10×10 모드 칸 안, 모드 아이콘의 오른쪽 위 5×5 위. 칸 밖으로 나가는 것은 투명 여백 1 up뿐. `IconOr`이므로 `ClickThrough`(모드 칸 툴팁을 막지 않음); 그림이 없으면 4×4 up 빨간 표시(`UiPalette.DangerText`)가 같은 사각형에 2 up 안으로.
  - **보드 크기를 따르는 HUD 항목(P-56·P-54, 085 — 068 보고 5)**: 줍기 비행의 시작 크기 = 16 × `BoardScale()`, P-54 마우스 올림 테두리의 상자 = (그림 + 2) × `BoardScale()`(그림 없음 → 18 × 배율) — `BoardScale()` = max(1, `CameraRig.Scale`)(카메라 없음 → 1, `HudLayer.Dynamic.cs:199`; 비행 `:187`, 테두리 `:587-588`). 그래서 P-65 0.15초 전환 동안은 소수 배율(그려지는 보드 배율)이다. 비행 크기는 `ItemPickedUp`를 받은 순간 한 번 정하고(같은 걸음의 늦은 비행도 같은 값) 비행 중 바꾸지 않는다.
  - **P-54 테두리 중심(093 — 리뷰 090 W-1, 093 F-2, DECISIONS 2026-12-19)**: 중심 = `WorldToGui(SpriteCenter(id) + (0, LiftOf(id) / 16))` — 그려진 그림의 중심(P-49 들어올림 포함), P-57 표식(`TargetMarkerCenter`)과 같은 중심(`HudLayer.Dynamic.cs:581-584`). 뜀·찌르기·부딪힘·효과·변신·떨림 같은 순간 오프셋은 따르지 않는다(표식과 같음). 보드 그림이 없으면(`CreatureSprite` null) 18 × 배율 항목이 생기지만 스프라이트가 null이라 그려지지 않는다.
- **층 표지 툴팁(067)**: CONTENT §16.7 "층 표지" 줄 "{지역 이름} {N}층"(P-60 AC-07).
- **로그(067)**: 항목 = `HudTexts.LogText`의 항목들(059 뒤 `World.Log` + `Notices.Current`). 220 up 너비, 글자 7 up(U = 1이면 8 up), 줄 높이 9 up, `LogLayout.Visible`로 고른 줄만. 측정은 `TextMeasure.Width(…, UiZoom.FontPx(Small, U), UiRoot.Font)`(P-60 AC-04).
- **062 UI 덧붙임 [본선]**: `UiStyles.SmallRight = 50`(오른쪽 정렬 작은 글 — 보스 바 "n/m"), 결과·승리 화면의 그리기 상수와 순수 곡선(`ResultScreen.CurtainAlpha`·`ButtonAlpha`·`LineAlpha`, `VictoryScreen.RingsAt`·`RingTextureStep` 12·`RingTextureRadius(int)` — 미리 만든 고리 텍스처 8개, 리뷰 062 W-5). 목록은 IC-21n.
- **무대 동안의 HUD(062가 값, 067이 새 요소에도 적용)**: `AppServices.HudAlpha`(float, 기본 1). 062 `TransitionDirector`의 "defeat"가 0.40~1.90초에 장막과 같은 곡선으로 1 → 0, 결과 화면을 떠날 때 1로. HUD 레이어(`HudLayer`·`BossBarLayer`·바쁨 표시·태그·도구 막대·로그·알림 열)는 모든 항목의 `Alpha`에 곱하고, 0이면 항목을 내지 않는다(P-60 AC-06). 층 이동 카드 동안 HUD는 그대로(페이더 아래). 벼락종게 격파 배너 동안도 그대로.
- 길게 누르기의 `Rest`는 날 입력 `Button(HudLayer.HoldRestButton)`으로 `InputRouter.SubmitRaw` — 버퍼 규칙을 따른다. **[본선 067]** `HudLayer.HoldRestButton = UiNames.HudBtnRest`(= "hud-btn-rest" — 쉬기 단추와 같은 이름, 리뷰 067 W-2; `UI/Hud/HudLayer.cs:55`, `HudLayer.Dynamic.cs:371`). 옛 초안의 "hud-btn-wait-hold"라는 이름은 없다.
- **HUD 항목 풀(080 — 리뷰 067 W-8·080 W-6, [본선], `UI/Hud/HudLayer.Pool.cs`)**: `HudLayer`의 동적 항목(`MakeDynamic`, 태그 열)은 풀에서 온다 — `Build`마다 풀의 첫 항목부터 같은 차례로 내주며 각 항목을 `ResetItem`으로 새 항목의 값으로 되돌린다(쉬는 프레임은 `UiItem`을 만들지 않음). 정적 항목(`Make`)은 지금처럼 새 객체. 공개 멤버: `int PoolSize`(지금까지 만든 풀 항목 수 — 쉬는 프레임에 늘지 않음, `:28`), `int PoolUsed`(마지막 `Build`가 내준 수, `:31`), `static void ResetItem(UiItem item)`(모든 필드를 `new UiItem()`의 값으로 — Name·Kind·Rect·Text·Visible(true)·Enabled(true)·Fill·SpriteKey·Sprite·Style·OnClick·Alpha(1)·TextColor·FontPx·Outline·ClickThrough·Clip·Sound·Tooltip·Tint의 20개; null → 아무것도, `:37-58`).
  - **규칙 ①(필드)**: `UiItem`에 필드·속성을 더하는 작업은 **`HudLayer.ResetItem`에 그 초기화를 같이 더한다**(같은 작업 범위에 `UI/Hud/HudLayer.Pool.cs`를 넣는다). 지키는 시험 = `HudFollowUpTests.W8_APooledItemIsResetLikeANewItem`(반사로 모든 필드를 비교).
  - **규칙 ②(수명)**: 풀 항목은 **다음 `Build`(= 다음 `UiRoot.Refresh`)까지만** 유효하다 — IC-18 "항목 수명". 항목 참조를 프레임 너머로 들고 있지 않는다.
- **기술 정보 창(067, F-027 6·P-53 — `UI/Hud/SkillInfoWindow.cs`, [본선])**: `WindowId.SkillInfo`, `SkillInfoWindow : WindowBase`, Order 360(정보 패널·상시 기술 커서 350 위), **모달 아님**. 여는 길: HUD 기술 칸 오른쪽 클릭 또는 0.5초 길게 누르기, 인자 = 칸 1..3(빈 칸이면 열리지 않음). `IsOpen` = 열렸고 `Session.LastResult`와 `World`가 연 때와 **같은 객체**(걸음이 일어나거나 런이 바뀌면 저절로 닫힘). `Lines`(IReadOnlyList<string>) = 연 때(`OnOpen`) 한 번 만든 `HudTexts.MoveInfoLines` — **열린 동안 같은 목록 객체, 닫히면 null**. `Slot`(닫힘 0). 입력: 아무 키 누름은 닫기만(Esc가 메뉴를 열지 않고 Space가 기다리지 않음), 오른쪽 클릭·보드 클릭도 닫기만, 왼쪽 누름은 뗄 때까지 잡음. 상수 `PadUp` 3·`LineUp` 9·`MaxWidthUp` 180·`MinWidthUp` 64, `static Rect PanelRect(lines, slotRect, w, h, font)`(칸 2 up 위, 화면 안).
- **툴팁(067, P-53 — `UI/Kit/TooltipLayer.cs`, [본선])**: `TooltipLayer : IUiLayer`, Order 950. 상수 `Delay` 0.50·`Fade` 0.10·`Reentry` 0.25, `MaxWidthUp` 180·`PadUp` 3·`LineUp` 9, 항목 이름 `TextName` "ui-tooltip-text"·`KeyName` "ui-tooltip-key". `Shown`(이 프레임 툴팁 글, 없음 null) — **같은 툴팁 글이면 프레임마다 같은 문자열 객체**(`Plain`은 글이 바뀔 때만 다시 만듦, 리뷰 067 W-8·080), `Alpha`. 정적 도우미 `Plain(text)`·`StripMarker(line, out Color32?)`(줄 머리 "[#RRGGBB]" 색 표시 떼기)·`TargetAt(items, p)`(위에서부터 마우스 아래의 첫 클릭 받는 항목).
- **창 입력(067 — `UI/Windows/WindowBase.cs:70-95`, 바뀐 시그니처)**: `WindowBase.HandleInput(InputFrame)`은 이제 **public 비가상**이다 — 열려 있고 `OutsideClickIsEsc`이면 누름·뗌이 모두 창 틀(`FrameRect` = 마지막 Build의 첫 이름 있는 Panel) 밖인 왼쪽 클릭을 Esc 누름으로 바꾼 뒤 **`protected abstract bool HandleWindowInput(InputFrame)`**을 부른다(P-51 "창 바깥 클릭 = Esc"; 마우스 (0, 0) 시험 프레임은 바깥 클릭이 아님). `protected virtual bool OutsideClickIsEsc => IsModal`(조준 커서는 false), `protected virtual bool DimsBehind => IsModal`(#000000 α0.5 장막 + 2 up 그림자), `public Rect? FrameRect`. 바깥 클릭 판정은 `ModalChrome`(`AddUnder(items, frame, w, h)`·`Reset()`·`OutsideClick(f, frame)`). 창 구현은 옛 `HandleInput` override 대신 `HandleWindowInput`을 구현한다.
- **설정 창(067)**: `RowCount = 11` — 배경음, 효과음, 이동 연출 속도, 누르고 있으면 계속 걷기, 화면 효과, 격자, 전체 화면, 가이드, 가이드 초기화, 키 설정(단추 → `KeyBindWindow`), 닫기(PRESENTATION §1.8 순서는 067 재량, 이름 상수는 `SettingsWindow.Btn*`에 더함).
- **키 설정 화면(067, P-67)**: `WindowId.KeyBind`(덧붙임) — `KeyBindWindow : WindowBase`(**`Scripts/UI/Menus/KeyBindWindow.cs`**), Order 460(설정 450 위), 모달. 29줄 × 칸 2, 잡기 상태 하나(`Capturing` = (동작, 칸) 또는 null), F-027 5의 잡기·맞바꿈·Backspace/Delete·Esc·기본값으로 — 바뀔 때마다 `GameHost.UpdateSettings(Profile.Settings.WithKeys(map.ToSettings()))` 후 `AppSettings.Apply`(IC-21k). F-027 AC-25·AC-27.

### IC-21i 화면 전환·큰 순간 (062, 068)

- `ScreenFlow`의 모든 화면 바꿈은 `Fader.Transition`(P-01)을 거친다(058). 전환 중 입력은 IC-21d 3a·3b, 전환 요청 중복은 `Transition`이 false로 버림. 전환 시간 상수는 `ScreenFlow.BootHold`·`BootIn`·`TitleStarterOut/In`·`ToTitleOut/Hold/In`·`ResultStarterOut/In`·`ToGameOut/In`·`TitleMusicIn`(P-01 표 값, 058·062).
  - **P-01 예외(PRESENTATION §14.1 36 — 062 구현을 기획이 받아들임 [본선])**: 패배 결과 화면(P-23 2.70초)과 승리 화면(P-25 2.40초)은 **페이더 없이** 무대가 바꾼다 — `TransitionDirector`가 internal `ScreenFlow.ShowStageScreen(ScreenId.Result|Victory)`를 부르고, 그것은 예약 곡 취소 + `Banner.Clear()`만 하고 `FinishAll`은 하지 않는다(무대 클립이 아직 돈다). `ScreenId.Victory`(062가 덧붙임 — 067·068의 `ScreenFlow`·`ScreenPoses` 분기는 이 값을 다룬다).
- `TransitionDirector : IStageClipHost`(062, `UI/Screens/`): 무대 클립 "floor"(P-20 층 이동 카드 1.70/2.20초 — 시작에 `Music.CancelScheduled()`, 어두워짐 시작에 `sfx_stairs`, 검은 동안 `Board.SyncFromWorld`·`CameraRig.Snap`·`Sound.Prewarm`(IC-21f), 처음 지역이면 지역 이야기 카드(`GameHost.MarkRegionStorySeen`, "계속" = `HandleInput`), 밝아짐 뒤 도착 팬 `ArrivalPanK`), "defeat"(P-23 4.16초 → 결과 카드, `HudAlpha` 곡선), "victory"(벼락종게 격파 배너 `Banner.Show(Stage)` 2.30초 → P-25 6.70초 → 승리 화면). 문구는 CONTENT §16.3~§16.6(Runtime 문구, 키 이름은 `KeyMap.Format`).
  - **무대의 시각 기준(062 구현, PRESENTATION §14.1 36 [본선])**: 카드 무대는 **게임 밝아짐이 시작하는 프레임에 끝난다**(`Done`, P-20 "무대가 끝나는 때") — 그 프레임부터 재생 대기열은 다음 클립으로 가고, 입력은 P-01 덮개 규칙(알파 < 0.5)을 따른다. 패배 무대의 0초 = 런을 끝내는 걸음에서 **주인공 기절 클립이 시작하는 프레임**(P-23). 승리 무대의 0초 = 무대 클립 시작(보스 격파 클립 뒤). 무대 시계는 프레임 2단계 `Transitions.Advance(dt × TimeScale)`(IC-21 머리). `TransitionDirector`의 상태 읽기(`CardActive`·`Variant`·`CardTime`·`DefeatActive`·`DefeatTime`·`VictoryActive`·`VictoryTime`·`CoverAlpha`·…)와 시간 상수는 IC-21n.
  - **"저장하고 끄기"(P-27, §14.1 36 [본선])**: 저장 → 알림 → 페이더 0.40초 + 음악 0.40초 아웃 → **페이더가 완전히 검게 된 프레임에 종료를 한 번 요청**(`EscMenuWindow.QuitAction` — 기본 `Application.Quit`, 시험이 바꿈, `QuitSeconds` 0.40). 페이더를 쓸 수 없으면(이미 전환 중) 저장 뒤 바로 종료 요청.
- **보스 배너 순서(062, P-22·F-029 5, 리뷰 057 R-5)**:
  1. `StepFinished(r)`에서 `BossBanners.For(r, world, content)` — 그 걸음의 보스 사건 중 격파 > 2페이즈 > 깨어남 하나 — 가 있으면 `Banner.QueueBoss(spec)`. **런을 끝내는 걸음(`RunEnded`가 든 걸음 — 승리·패배 모두)은 null**(062 R-3, PRESENTATION §14.1 31 [본선]): 벼락종게 격파 배너는 승리 무대(`BossBanners.FinalDefeat`, `BannerSpec.Stage`)가 맡고, 보스 격파·2페이즈와 주인공 패배가 한 걸음이면 배너 없이 패배 무대로 간다. 같은 걸음은 5층 지역 곡 예약도 만들지 않는다(IC-21f "런 종료와 예약"). 그 프레임의 다음 프레임 2단계가 배너 0초(= 그 걸음의 재생·성장 연출이 모두 끝난 다음 프레임, P-22 AC-01).
  2. 선택 창은 `ChoiceAllowed`(= `!Player.Blocking && !Banner.HoldsChoice`)일 때만 열린다 → 배너가 끝난 다음 프레임(P-22 AC-05). 배너 동안의 게임 입력은 버퍼 규칙대로(배너는 막지 않음, P-22 AC-04) — 그 걸음이 선택 대기를 남겼으면 4단계에서 이미 `Drop(ChoiceWindow)`(P-22 AC-06 (b)).
  3. 배너 동안·배너 시작 전(그 걸음 재생 중)의 창을 여는 입력 → IC-21d 3f(`FinishAll` → `Banner.EndNow()` → 선택 창만 또는 누른 키의 창). 창을 닫아도 배너는 다시 나오지 않는다(P-22 AC-06·07).
  4. 보스 곡·보스 바·화면 번쩍임은 보스 **클립**의 `ClipStarted`에서(IC-21c "건너뛴 클립" — `Gameplay.BossMoments`가 구독, 상수 `WakeFadeIn` 0.50·`DefeatFadeOut` 3.0·`RegionFadeIn` 2.0·`RegionDelay` 4.30). 5층 격파 → `Music.Stop(3.0)` + `Music.Schedule("bgm_moss", FadeIn(2.0), 4.30)`(곡 목록의 첫 곡 = `bgm_moss_a`, P-24 AC-06).
  5. **패배 시작과 남은 보스 배너(P-22·P-23 0.00 행, PRESENTATION §14.1 30 — 073 구현 [본선])**: 패배 무대가 시작하는 프레임(P-23 0초)에 `TransitionDirector`가 `Music.CancelScheduled()` 다음 `Banner.EndNow()`를 부른다 — 그 앞 걸음의 보스 배너(떠 있음·0.20초 사라지는 중·대기)는 **사라짐 없이** 그 프레임에 없어진다. 0.20초 사라짐(`Banner.ReplaceOutSeconds`)은 보스 배너끼리 바뀔 때만이다. 작은 알림 배너는 제 수명대로이고 늦어도 결과 화면(2.70초)의 `ShowStageScreen` → `Banner.Clear()`에서 없어진다. 무대 배너는 이때 떠 있을 수 없다(1의 null 규칙).
- **보스 바가 보이는 HP(P-28 "막대·n/m이 바뀌는 때와 격파 뒤", PRESENTATION §14.1 32 — SPIRITDEPTHS-074 기획 변경, [본선 068] — `UI/Info/BossBarLayer.cs`)**. (062 때는 규칙 상태 HP를 걸음 재생 시작부터 그렸고 격파 걸음은 재생 시작 프레임에 바가 없어졌다 — 068이 아래로 바꿨다.) 공개 읽기 `int ShownHp`(`BossBarLayer.cs:131-139`): 지금 바가 보이는 n — 걸음 재생 중이면 재생된 HP, 아니면 규칙 상태 HP, 바 없음 −1. 항목(초상·막대·채움·이름·n/m)은 한 번 만들고 제자리에서 고친다:
  - **보이는 값 n**: 층 도착·이어하기·불러오기(`AttachHost`)로 바가 보일 때는 규칙 상태 HP. 걸음 재생 중에 바가 나타나면(깨어남 클립 시작 — 내려오는 0.25초는 지금 그대로) **그 걸음 시작 HP + 그때까지 재생된 그 보스의 `HpChanged`** — 걸음 시작 HP = 그 걸음에서 그 보스의 첫 `HpChangedEvent`의 `HpAfter − Delta`(없으면 규칙 상태 HP), 재생된 값 = 마지막으로 재생된 그 보스의 `HpChangedEvent.HpAfter`. m = `MaxHp`(바뀌지 않음).
  - **바뀌는 순간 = 머리 위 HP 바(P-14)와 같은 프레임**(IC-21c "060이 정한 클립 나누기 규칙" ③): 공격·기술 클립에 묶인 `HpChanged`는 그 클립의 `EventPlayer.Impact` 프레임(근접 0.10초, 퍼짐·줄기는 모든 대상이 함께 맞는 타격 순간, 탄은 도착) — 구현 판정 `HpAtImpact(c)` = `c.ImpactAt ≥ 0 && (ClipPlanner.IsCombat(c.Kind) || (c.Kind == "trap" && c.Class == Blocking))`(**막는 함정 클립도 타격 순간**, `BossBarLayer.cs:278-280`) —, 공격이 아닌 `HpChanged`(그을음 틱·회복·소환물, 타격 순간이 없는 숨은 클립 포함)는 그 클립의 `ClipStarted` 프레임. 막대 채움과 n은 같은 프레임에 함께 바뀐다. 걸음 재생이 끝난 프레임(`StepFinished`)에는 늘 규칙 상태와 같다.
  - **격파한 걸음**: HP를 0으로 만드는 `HpChanged`가 위 순간에 보이는 프레임부터 빈 막대(채움 0 up)·"0/m"을 그대로 그리고, 그 보스의 **격파 클립(`Clip.Kind == "boss_defeat"`, `ClipPlanner.BossDefeatSeconds` 1.00 — 보통 속도 1.00초)이 끝날 때까지** 알파 1로 둔다. 그 걸음에 그 보스의 격파 클립이 없으면(계획되지 않음) 걸음이 끝난 `StepFinished`를 격파 클립 끝과 같이 본다(`BossBarLayer.cs:254-260`). 격파 클립이 끝난 **다음 프레임**에 바는 연출 없이(끊음 — 올라감·페이드 없음) 없어지고 그 층에서 다시 나오지 않는다(자리는 P-60대로 비워 둠).
    - **프레임 규칙(보통 재생에서는 하나뿐 — FinishAll 프레임은 아래 "FinishAll" 예외, `GameApp.ProcessFrame` 차례 기준 — 계약 동기화 13 1회차, 리뷰 075 R-2·N-2)**: F = **4단계 `Player.Tick`이 격파 클립의 시간을 그 길이(보통 속도 1.00초 — 빠르게 설정이면 `FxSettings.BlockingSeconds`로 절반, P-28 AC-04는 보통 속도로 시험)에 닿게 하는 프레임**. 그 `Tick` 안에서 `EventPlayer`는 그 클립을 끝내고(`EndClip`) 곧바로 다음 클립을 시작하거나, 그것이 걸음의 마지막 클립이면 `StepFinished`를 낸다 — 그래서 F의 `Tick` 뒤에는 `Player.Current`가 이미 그 클립이 아니다. **F의 6단계 `Ui.Refresh`는 여전히 "0/m"·채움 0·알파 1로 바를 그린다**(P-28 AC-04 (b) "끝나는 프레임까지"). **F + 1부터 바를 만들지 않는다**(AC-04 (d) "끝난 다음 프레임"). 곧 `Build`에서 "지금 `Player.Current`가 격파 클립인가"만 보면 F에서 한 프레임 일찍 사라지므로 안 된다. **[본선 068]**: 레이어는 격파 클립 뒤의 다음 `ClipStarted` 또는 `StepFinished`를 받은 프레임에 자르기 시작 프레임 = `AppServices.FrameNumber + 1`을 기억하고(`EndDefeat`, `BossBarLayer.cs:265-272`), `FrameNumber`가 그 값 이상인 프레임부터 바를 만들지 않는다(`:143-150`). `AppServices.FrameNumber`(int, internal set)는 `GameApp`이 프레임 맨 앞에 `FramesProcessed`로 쓴다(IC-21d 0). 걸음의 마지막 클립이든 아니든 같은 규칙이다.
    - 구현은 `StepStarted`·`ClipStarted`·`Impact`·`StepFinished` 구독이며 `EventPlayer`에 새 이벤트를 더하지 않았다.
  - **FinishAll(창 키 P-22·화면 전환) — 위 프레임 규칙의 예외**: `Player.Finishing`인 동안 난 `ClipStarted`/`Impact`는 그 프레임에 끝 상태를 만든다 — n·막대 = 걸음 뒤 규칙 상태, 격파 클립을 건너뛰었거나 그 프레임에 끝냈으면 자르기 시작 프레임 = **그 프레임**(`FrameNumber`, +1 없음)이라 **그 프레임에 바가 없다**(P-28 AC-04 (e)). 2페이즈를 건너뛰었으면 지금처럼 2페이즈 초상·깜빡임 없음.
  - **런이 끝나는 격파 걸음**: 위와 같이 0/m으로 격파 클립이 끝날 때까지 있다가 다음 프레임에 없어진다. 그동안 `AppServices.HudAlpha`(P-23 0.40초부터)를 곱한다 — 지금 `Visible`의 `HudAlpha <= 0 → 숨김`은 그대로.
  - 보스가 둘 깨어 있으면 먼저 생긴 보스(격파 클립이 끝나지 않은 보스 포함). 깨어남만 예외(깨어남 클립 시작까지 숨김 — 지금 그대로). 2페이즈의 깜빡임·흔들림은 2페이즈 클립 시작, 초상은 `BoardView.ShownPhase`(P-24 0.30초) — 062 그대로.
  - 시험(068): P-28 AC-04 (a)~(e)·AC-05를 다음 표면으로 단언한다(리뷰 075 W-1): "n/m" = `Ui.Find(BossBarLayer.HpLabel).Text`, 채움 = `Ui.Find(BossBarLayer.Name).Fill`(막대 항목 — 0 = 빈 막대), 채움 너비 = `UiItems.FillRect(bar.Rect, bar.Fill).width`, 바 없음 = `Ui.Find(BossBarLayer.Name) == null`. 이름 없는 채움 Panel을 찾지 않는다. 068이 더한 시험 표면은 `ShownHp` 하나와 `AppServices.FrameNumber`다.
- 시험(062): P-22 AC-01~08, F-029 AC-07·AC-09, P-26 AC-01~07, P-24, F-027 AC-24·P-03 AC-05·AC-06(무대와 함께 — 런 종료 문 자체는 058이 먼저 시험), P-01 AC-06(058). 073: 패배 시작의 보스 배너 지움(위 5).
- **타이틀(P-63)·두 단계 정령 고르기(P-64) — [본선 068]**: 타이틀은 `TitleScreen`(시차 층 4장 속도 3·6·10·16 up/초, 씨앗 떨어짐·로고 빛·팁 한 줄·정령 셋), 그림 id `title_layer_0..3`·`title_seed`·`title_logo`(DS-33 `title` 세트)가 없으면 대체 표현(코드 띠·6×6 #FFD98A 마름모 씨앗·16 up 글 로고). 정령 고르기는 `StarterScreen` + `ScreenFlow`의 고르기 상태(`SelectedStarter`·`SelectStarter`·`SelectNext`·`Depart`·`HandleInput`) — 입력은 IC-21d 3c(세션 없음). 멤버 표와 시간 상수는 IC-21o. 확대/둘러보기(P-65)는 IC-21d 3g·"끌어 둘러보기"와 IC-21g "확대·끌기".

### IC-21j ShotTour 장면 (PRESENTATION §0.4)

| 장면 | 등록 작업 | 등록 파일 |
|---|---|---|
| `creature_clips` | 060 (073이 `HoldsClips = true`를 더함) | `Scripts/Gameplay/BoardPoses.cs`(internal 장면 등록 — `ShotPoses`에 Add) |
| `creature_clips_all` | 073 (리뷰 063 W-1 — 모든 생물 그림의 공격 타격 장·기절 마지막 장, `HoldsClips = true`) [본선] | `Scripts/Gameplay/BoardPoses.cs`(`BoardPoses.CreatureClipsAll`, `AllPerRow` 7·`AllRoom` 13) |
| `card_floor`, `card_story`(`KeepsStage = true`), `victory`, `result`(패배 끝 상태로 바꿈) | 062 | `UI/Screens/ScreenPoses.cs` |
| `tall_grass` | 064 [본선] — 9×5 아는 방, 주인공(불씨톨 Lv5)이 키 큰 풀 칸 (`GrassHeroX` 4, `GrassHeroY` 2), 동료가 옆 바닥 칸 (5, 2)(P-37 AC-03). 깃발 없음 | `Scripts/Gameplay/BoardPoses.cs:33`, `:46`, `:76-89` |
| `floor3`, `floor7` | 066 [본선] — 실제 런(시드 `FloorSeed` 7, 스타터 `FloorStarter` "sparknut")을 그 층까지 만든 것을 메모리 저장소로 붙이고 `FinishAll` → `FloorSettleSeconds` 1.0초를 1/60초 60프레임으로 돌림(빛 무리·물·주변 입자가 움직임). 3층 = 이끼, 7층 = 가마 시작 방(P-43 AC-05, P-45 AC-02). 깃발 없음 | `Scripts/Gameplay/BoardPoses.cs:36-43`, `:88-106` |
| `game`(카드 뒤 1.0초 + 알림 1개로 바꿈), `keybind` | 067 [본선] — game: 시드 `ScreenPoses.GameSeed` 3(1층 시작에 보이는 아이템 더미가 있어 첫 걸음에 가이드 G02가 남), 첫 스타터, 메모리 프로필 → `BeginNewRun` 카드(이야기 카드는 Enter 한 번) 끝 → `AfterCardSeconds` 1.0초 → Space(기다리기) 한 번 → `ToastInSeconds` 0.5초. keybind: 키 설정 창을 열고 `BeginCapture(Rest, 0)` 잡기 상태 | `UI/Windows/WindowPoses.cs:26`, `:68-76`(keybind), `UI/Screens/ScreenPoses.cs:80-120`(game) |
| `title`·`starter`(상태 시각 바꿈) | 068 [본선] — 둘 다 `KeepsStage = true`. title: `ShowTitle` → 페이드 끝 → `ScreenFlow.ScreenTime`이 `TitleShotSeconds` 2.0초가 될 때까지 1/60초 프레임. starter: `ShowStarter` → 페이드 끝 → internal `ScreenFlow.PresetStarter(StarterShotIndex 0)`(불씨톨, 인사·소리·교차 없음 — 프로필의 마지막 런과 무관) → `ScreenTime` 1.0초(`StarterShotSeconds`) | `UI/Screens/ScreenPoses.cs:38-73` |
- 장면의 시각 대기(예 "어두워짐 시작 뒤 0.80초")는 `Prepare`가 `GameApp.ProcessFrame(InputFrame.None, dt)`를 그만큼 돌려 만든다(ShotTour는 그 뒤 프레임을 기다려 찍음 — 기존 규칙).
- **장면 작성 규칙(계약 동기화 13 — 062 `KeepsStage`, 073 `HoldsClips`, IC-18 `ShotPose`·`ShotTour.PreparePose` [본선])**: ShotTour는 `Prepare` 뒤 ① `KeepsStage`가 아니면 화면 페이드가 끝나기를 기다리고(≤ `ShotTour.SettleFrames` 180) ② 빈 프레임 하나 ③ `KeepsStage`도 `HoldsClips`도 아니면 `Player.FinishAll()` ④ UI 갱신 순으로 장면을 굳힌다. 그래서:
  - **멈춘 장면은 찍을 때까지 그 상태를 유지해야 한다.** 무대(카드·패배·승리 무대)의 어느 시각을 찍는 장면은 `KeepsStage = true`(투어가 페이더를 기다리지 않고 재생을 끝내지 않으며, `AutoUpdate`이면 찍을 때까지 시계를 멈춤). 생물 클립을 `BoardView.HoldCreatureClip`으로 멈춰 둔 장면은 `HoldsClips = true` — 투어의 `FinishAll`이 생물 클립을 끝내 대기 그림으로 돌리기 때문이다(073 전의 `creature_clips`가 대기만 찍힌 원인).
  - `HoldsClips` 장면의 `Prepare`는 **클립을 멈추기 전에 스스로 `app.Services.Player.FinishAll()`을 부른다**(붙인 호스트의 첫 걸음 재생을 끝냄 — 그 뒤 멈춘 클립은 다음 클립이 올 때까지 그대로).
  - 그 밖 장면은 두 깃발 모두 false(기본) — 투어가 끝 상태를 만든다. 새 깃발이 필요하면 IC-18 `ShotPose` 덧붙임으로 architect 작업.

### IC-21k 설정 적용 (IC-18 "설정 적용" 대체 — 058이 틀과 대부분, 064·068이 단계, 067이 창)

`AppSettings.Apply(AppServices s, Settings x)`(Systems) 하나가 적용의 유일한 길이다 — `GameApp`(Boot·AttachHost)과 설정 창·키 설정 화면이 모두 이것을 부른다(IC-18의 "공개 다시 적용 경로 없음"을 대체). 순서:
`Sound.SetVolumes(x.BgmVolume, x.SfxVolume)` → `Fx.Fast = x.FastMoves` → `Fx.ScreenFx = x.ScreenFx` → `Keys = KeyMap.FromSettings(x.Keys)` → `Router.HoldToWalk = x.HoldToWalk`(058 — 라우터가 `Walker.Update`에 넘김) → `Board.ShowGrid = x.Grid`(064가 속성과 이 단계를 함께 더함 [본선 064]) → `Camera.ZoomOffset = x.ZoomOffset`(`AppServices.Camera`의 `CameraRig.ZoomOffset` — set이 −1..+1로 자르고 바뀐 단계로 전환 없이 바로, 068 [본선]) → 전체 화면은 지금처럼 바뀌었을 때만(`SettingsWindow.FullscreenApplier`).
- **누가**: 058 = 틀 + 음량·`Fast`·`ScreenFx`·`Keys`·`HoldToWalk`·`ZoomOffset` 보관(새 `Settings` 값이 058의 Core 변경으로 생기므로 — AD-81), 064 = `Grid`, 068 = `ZoomOffset`의 Z 반영. 067 = 창이 부름.

### IC-21l 프레임 예산 (PRESENTATION §1.7)

- 목표: 1920×1080, 모든 연출 켬, 사용자 PC 60 fps(프레임 16.6 ms). CI는 시간을 단언하지 않는다(공유 기계) — 대신 **구조 예산**을 PlayMode 시험이 단언한다: ① 입자 ≤ 96 + 48 ② 떠오르는 글자 ≤ 생물마다 4 ③ 정상 상태(이동만 반복 300프레임)에서 `SpriteBank.TextureCount` 불변(프레임마다 텍스처를 만들지 않음) ④ 안개 텍스처는 층마다 하나, 바뀐 점만 다시 씀 ⑤ `SoundBoard` AudioSource 수 = Voices + 음악 2 ⑥ **곡 합성은 IC-21f의 합성 시점에서만**: 새 런 → 1층 → 2층 → 이어하기 흐름(시험용 짧은 AudioLibrary 주입)에서 `LateRenders == 0`(062). 300프레임 평균 `ProcessFrame` 시간은 로그로만 남긴다(060·066 시험, 실패 조건 아님).

### IC-21m 작업별 필수 시험 (리뷰 057 체크리스트 8 — AC 이름을 시험 이름에)

| 작업 | 이 계약이 새로 묶는 시험(그 밖 AC는 task 파일) |
|---|---|
| 058 | P-01 AC-04·06(`UiBlocked`, `Transition` 중복), F-027 AC-02~09·21·23(b)·24의 런 종료 부분·P-03 AC-06 (a)의 창 키 무시(런 종료 문 — 무대 없이: Busy 계속 참, 창 없음, 명령 0), 창·커서 다시 정한 키(IC-21a R-7 행), HUD 버튼 Travel 중 클릭 → Interrupted 뒤 명령 0개(`SubmitRaw`), 기술 키 재생 중 → 버퍼 → 입력 가능 시점에 조준(R-13), `UiZoom` 13크기, T028 다시 쓰기, P-07 AC-01~05, P-06 AC-01~03, Core `Command.Move(d, true)`·DS-21 코덱 |
| 059 | IC-19f 전부, F-028 AC 전부(클릭 규칙, Q·Tab — 같은 거리·다른 hp% 동률 시험 포함, 고른 대상 잊음(층 도착·런 종료·시야 밖·동료됨), 이어 가기 넣기·비우기·유지 F-028 AC-22·AC-25, R 거부 줄, 계단 안내 F-028 AC-23·AC-26, 조준·F4 선호 대상 AC-21 (d)(e), 보드 표시, Tab 카메라), F-027 AC-10·AC-11(꽁꽁 동료 줄), 가이드 `{키:` 없음(W-9), 거부 줄 ≤ 27자(IC-19e) |
| 060 | P-08~P-19(P-10 AC-02 부채꼴, P-12 AC-01~05 `ScreenFlash`, P-13 AC-01~07 모델, P-14 AC-06 표시 대상 HP 바), IC-20a·c 시험 |
| 062 | IC-21i 목록, 곡 합성 시점(`LateRenders == 0`) |
| 073 | P-22·P-23 0.00 행(패배 시작의 보스 배너 `Banner.EndNow` — 떠 있음·사라지는 중·대기 셋), 보스 기절 음 높이 0.70(`SfxTable.BossFaintPitch`), `creature_clips_all` 장면 등록(IC-21j) [본선] |
| 064·066·067·068 | 각 P-xx의 AC(§15.5 표), 066 = P-42 AC-01·02(안개 점), P-47 AC-01~03(`AmbientSpawned`·`FadeCell`), 067 = P-60 AC-01~07, W-3 선택 파일 검증(064) |
| 068(계약 동기화 13 덧붙임 — 본선 068에 있음) | P-28 AC-04 (a)~(e)·AC-05(IC-21i "보스 바가 보이는 HP" — `BossBarLayer.HpLabel` 글과 막대 채움 폭), F-028 AC-21 (g1)~(g3)(IC-21d F4 [본선 068] — 보이는 야생 없음: 거부 줄 `Texts.Reject(RejectReason.NoTarget)`·`sfx_reject` 1번·`Router.CommandsIssued` 불변·`Router.Resume.Pending` 불변·`Player.StepsFinished`·`Player.ClipsStarted` 불변) |

### IC-21n 계약 밖이던 연출 층 공개 멤버 (계약 동기화 13 — 리뷰 058~063·071~073 "계약 갱신 필요", 본선 코드 대조 [본선])

058~073이 더한 `public` 멤버 가운데 위 절(IC-18·IC-21a~m)에 이름만 있거나 없던 것을 클래스별로 모았다. 모두 **덧붙임**이고 이름·의미는 본선 코드 그대로다(문서가 코드를 따라감). 시험·장면·다른 작업이 기대도 되는 표면이다. 바꾸려면 "계약 변경 절차"를 따른다. 표에 없는 private·internal 이름(예: BoardView `Actor`의 `IdleTime`·`FrameChanges`)과 **private 중첩 형식의 public 필드**(BoardView `Actor`·`Ghost`·`Tint`, `ClipPlanner`의 private `Builder`(`Attacks`·`Aim`·`Target`·`UserCell`·`Takes`·`TakesAll` …), `SoundBoard`의 private `Voice`·`Delayed`(`Cue`·`Due` …), `UiRoot`의 private `StyleKey`, `MusicDirector`의 internal `Voice`(`Playlist`·`SetTrack`·`SetCurve`·`GainAt`·`FSeconds` …))는 계약이 아니다.

| 클래스(파일) | 소유 작업 | 공개 멤버(의미는 코드 주석·위 절) |
|---|---|---|
| `AppServices`(Systems) | 058·059·060·062(064·067·068 덧붙임은 IC-21o) | `Fx`(FxSettings)·`FxRandom`·`Fader`·`Flash`(060)·`Banner`(062)·`HudAlpha`(float, 기본 1 — IC-21h "무대 동안의 HUD")·`Swatches`(`ColorSprites` — 단색·그라디언트·원 스프라이트 캐시, `TextureCount`·`Solid`·`Gradient`·`Circle`·`Release`)·`Transitions`(`TransitionDirector`, 062)·`Particles`·`FloatingText`·`Shake`(보드의 것을 가리킴)·`Words`(`FloatingWordLayer`, 060)·`Keys`·`Notices`(`NoticeBoard`)·`Router`·`Camera`·`FxTime`(IC-21b "연출 시계"). IC-18 블록의 멤버는 그대로 |
| `GameApp`(Systems) | 058·062 | `StallFrameSeconds` = 1/30(멈춘 프레임 판정 — `SoundBoard.PrewarmStalled`와 함께 IC-21f), `DescribeState()`(ShotTour·시험 로그). `IsPlaying` = `Player.Blocking`(058부터 `Busy`와 같음 — 겹침 클립만 남은 동안은 false) |
| `NoticeBoard`(Systems) | 059 (AD-82) | `Current`·`IsReject`·`Version`·`Show(text, reject)`·`Clear()`(IC-21d) |
| `ShotPose`·`ShotTour`(Systems) | 062·073 | `ShotPose.KeepsStage`·`HoldsClips`, `ShotTour.SettleFrames` 180·`PreparePose(GameApp, ShotPose)`(IC-18, IC-21j 장면 작성 규칙) |
| `BoardPoses`(Gameplay, internal) | 060·073(064·066 덧붙임) | `CreatureClips`·`CreatureClipsAll`·`Seed`·`AllPerRow`·`AllRoom`(장면 이름·배치 — internal 클래스다. Runtime 어셈블리에는 `InternalsVisibleTo`가 없어(있는 것은 `Core/AssemblyInfo.cs:5-6`의 Core 쪽 둘뿐) **시험 어셈블리에서 부를 수 없다** — 시험은 `ShotTour.PreparePose`에 장면 이름을 넘겨서만 닿는다(계약 동기화 14, 리뷰 086 W-11)). 064 `TallGrass`·`GrassHeroX`·`GrassHeroY`·`GrassAllyX`·`GrassAllyY`, 066 `Floor3`·`Floor7`·`FloorSeed` 7·`FloorStarter` "sparknut"·`FloorSettleSeconds` 1.0(IC-21j) |
| `TransitionDirector`(UI/Screens) | 062 | 상태: `CardActive`·`Variant`(`CardVariant` Normal·Boss·Region·Story·Continue)·`CardTime`·`CardTitle`·`CardProgress`·`CardProgressText`·`CardSub`·`CardStory`·`AcceptsContinue`·`CardAlpha`·`Dots`·`DefeatActive`·`DefeatTime`·`VictoryActive`·`VictoryTime`·`CauseLine`·`EncourageLine`·`CoverAlpha`·`ToastAlpha`·`Done`·`BlocksInput`. 동작: `Begin`·`HandleInput`·`Tick`(아무것도 안 함)·`FinishNow`(IStageClipHost), `BeginNewRun(Action)`·`BeginContinue(Action)`(입장 카드 — IC-21d 3a), `ShowSaveToast`·`HideSaveToast`(P-27), `Advance(dt)`(프레임 2단계), `Reset()`, `Build`. 정적: `CauseText(StepResult, World)`·`EncourageText(World)`(CONTENT §16.5), `FrameRect`·`Centre`(그리기 도우미). 상수: `LayerOrder` 895, P-20 시간(`FadeOutSeconds`…`CardMusicIn`), P-23 시간(`DefeatMusicAt`…`ButtonsSeconds`), P-25 시간(`CoverAt`…`VictoryButtonsAt`), `ToastInSeconds`·`ToastOutSeconds`, `ButtonsReadyAfter`(= `ButtonsSeconds × √0.9`), 문구(`NewRunProgress`·`DescendProgress`·`ContinueProgress`·`HintText`·`SaveToastText`·`DefeatTitle`), 항목 이름(`CardIllust`…`ToastName`) |
| `ResultScreen`·`VictoryScreen`(UI/Screens) | 062 | `ResultScreen.Time`·`CurtainAlpha(t)`·`Squared`·`ButtonAlpha(t)`·`LineAlpha(t, i)`·항목 이름(`CurtainName`·`BigName`·`CauseName`·`EncourageName`)·`RetryText`·`TitleText`·`HeadingText`. `VictoryScreen.Time`·`SceneTime`·`Rings`·`RingsAt(s)`·`RingTextureStep` 12·`RingTextureRadius(int)`·`BoardLines(World, Profile)`·문구(`Title`·`Story`·`FirstWin`)·`SpringKey`·항목 이름(`BackName`…`StoryName`)·P-25 시간 상수 |
| `ScreenFlow`(UI/Screens) | 058·062(068 덧붙임은 IC-21o) | 전환 시간 상수(IC-21i), internal `ShowStageScreen(ScreenId)`(IC-21i P-01 예외). 나머지 멤버는 IC-18·P14 계약 그대로 |
| `EscMenuWindow`(UI/Menus) | 062 | `QuitAction`(Action — 기본 `Application.Quit`, 시험이 바꿈)·`QuitSeconds` 0.40·`TitleMusicOut` 0.30(IC-21i P-27) |
| `BossBarLayer`(UI/Info) | 062 (068이 보이는 HP를 바꾸고 `ShownHp`를 더함 — IC-21i) | `Name` "hud-boss"(막대)·`PortraitName`·`NameLabel`·`HpLabel`(항목 이름 — 068 시험이 `HpLabel` 글로 "n/m"을 단언)·`PortraitKey(Creature, int, SpriteBank)`·`Boss(World)`(깬 살아 있는 보스, 생성 순)·`Flashing`·`Reveal`(0~1)·`ShakeUp`·시간 상수(`FlashSeconds` 1.2·`BlinkSeconds` 0.2·`RevealSeconds` 0.25·`ShakeSeconds` 0.30·`ShakeStep` 0.05)·크기 상수(`PortraitUp` 16·`GapUp` 4·`BarWidthUp` 160·`BarHeightUp` 6·`TextUp` 8). 068 뒤 `Boss(World)`는 "규칙 상태의 보스"로 남고, 보이는 보스·HP는 레이어 안 상태(IC-21i) |
| `BossBanners`(Gameplay) | 062 | `For(StepResult, World, ContentDb)`(런을 끝내는 걸음 → null)·`Wake`·`Phase`·`Defeat`·`FinalDefeat`(BannerSpec)·`WakeKind`·`PhaseKind`·`DefeatKind`·`FinalKind`·`PhaseTitle`. `DefeatedKind` "defeat"는 **쓰지 않는 상수**(P-23 큰 줄은 `ResultScreen`이 그림 — IC-21b Banner) — 지금은 남겨 둔다. 뒤에 `BossBanners.cs`를 고치는 작업이 호출자가 없음을 grep으로 확인하면 지워도 된다(완료 보고에 적음 — IC-21b와 같은 규칙) |
| `BossMoments`(Gameplay) | 062 | 생성자(AppServices)·`Detach()`·`IsFinalFloor(World)`·`WakeFadeIn`·`DefeatFadeOut`·`RegionFadeIn`·`RegionDelay`(double)·`PhaseFlash`·`PhaseFlashFade`·`DefeatFlash`·`DefeatFlashFade`(IC-21i 4) |
| `ClipSounds`·`FloatTexts`·`FloatSpec`(Gameplay) | 060 | `ClipSounds(EventPlayer, Func<SoundBoard>, Func<World>)`·`Detach()`·`CuesFor(Clip, World, ClipVisibility, bool impact)`(IC-21c 소리 길). `FloatTexts.TryFor(GameEvent, World, out FloatSpec)`·낱말 상수(`MissWord`·`ImmuneWord`·`LevelUpWord`·`EvolveWord`·`RecruitWord`·`RecruitFailWord`·`NewMoveWord` — CONTENT §16 문구). `FloatSpec`(CreatureId·Text·Colour·Size, `ToString`) |
| `HudTexts`·`HudLogLine`(UI/Hud) | 059·060 | `RepeatMark`·`LogLines`·`MergeLines`·`LogColour`·`RejectLine`(IC-21d 로그 줄 합치기), `HudLogLine` 생성자·`Text`·`Colour`·`Category`·`ToString`. 나머지(`LightMax`·`HpText`·…)는 지금처럼 P14 구현 재량(IC-18 "그 밖의 P14 공개 타입") |
| `StepAlerts`(Gameplay) | 058 | `VisibleWilds`·`DiscardsBuffer`·`StopsHoldWalk`·`WildAhead`(IC-21d — 그대로) |
| `InfoTooltipLayer`(UI/Info) | 059 | `HoverCell`(= `HoverSource?.Invoke()` — IC-21g 마크 대상의 호버 칸), 나머지는 P15 계약 |
| `SpriteBank`(Systems) | 060 | `OutlineOf(Sprite)`(1 px 흰 테두리 스프라이트 — 캔버스가 사방 1 px 큼, 원본마다 캐시 — IC-21g 시전 테두리). `Silhouette(Sprite)`(P-09 하얀 번쩍임: 불투명 픽셀을 #FFFFFF로, 알파 유지, 원본마다 캐시). `Pattern(string name, int w, int h, string rows)`(흰 무늬 스프라이트 — 행은 위부터, `'#'` = 흰색, 그 밖 = 투명, PPU 16·가운데 피벗, `name`마다 캐시 — 입자 모양 P-10·HP 바·물들임의 1×1 픽셀). `static uint[] PixelsOf(Sprite s, out int w, out int h)`(그 스프라이트 사각형의 RGBA — R이 높은 바이트·알파가 낮은 바이트, 위 행부터; 읽을 수 없으면 null — CPU 합성 시험의 도우미, CONV §4 픽셀 단언). **`Squash(Sprite source, int percent)`** — P-15 생성 기절의 주저앉기, **P-15 AC-05·PRESENTATION §14.1 40이 기대는 대응이다**: 캔버스는 원본 그대로(w × h); 몸 높이 nh = max(1, `Math.Round`(h × percent / 100))(.NET 기본 반올림 — 16줄의 75 %·50 %는 12·8로 정확); 몸은 **아래에 붙이고**, 몸의 y번째 줄(0 = 몸 맨 위)은 원본의 min(h − 1, floor((y + 0.5) × h / nh))번째 줄을 그대로 복사; 몸 위 h − nh줄은 투명; 결과는 (원본, percent)마다 캐시; `percent >= 100` → 원본 스프라이트 그대로; 원본 null·읽을 수 없는 텍스처 → null. 이 대응(이름·식)을 바꾸려면 계약 작업 |
| `FxColors`(Fx) | 060 | 색 상수(`Outline`·`Damage`·`Strong`·`Weak`·`Heal`·`Burn`·`Miss`·`BadStatus`·`GoodStatus`·`Growth`·`Evolve`·`Recruit`·`Immune`·`WaitDots`·`HurtRed`·`White`·`Gold`·`BarBack`·`BarFill`·`BarLow`·`BarLost`·`Puff`·`EmberA`·`EmberB`)·`Hex(uint)`·`Light(Color32)` |
| `FloatingWordLayer`(Fx) | 060 | `Order` 150·`ItemPrefix` "float-word-"·`FontSource`·생성자(IC-21b) |
| 그 밖의 상수·시험 도우미(계약 동기화 13 1회차 — 리뷰 075 R-3 뒤 다시 훑음; 계약 동기화 14가 이름을 다 적음 — 리뷰 075 N-1) | 058~062(`WindowTexts.Cursor*Hint` 다섯은 **017**, 글은 059가 바꿈) | `Ease.BackS`. `ShakeState.Active`·`RedrawSeconds`. `ParticlePool.CountOf(kind)`·`SpawnedOf(kind)`. `FloatingTextLayer.CountFor(creatureId)`·`GlyphCellPixels(FloatSize, z)`·`HeightPixels(FloatSize, z)`·`WordFontPixels(z)`·`InkOrder`/`EdgeOrder`, `FloatingText.StackAp`. `ScreenFlash.MaxSeverity`·`MinSeverity`·`HurtFadeSeconds`. `Banner` 배치 상수(`BigCentre`·`NotifyCentre`·`BigUp`·`LineUp`·`FirstLineUp`·`LineGapUp`·`NotifyUp`). `ClipPlanner` 시간 상수(`BoltCast`·`BoltEnd`·`FlightMin`·`FlightMax`·`CellsPerSecond`, `BeamCast`·`BeamExtend`·`BeamEnd`, `BurstCast`·`BurstRingPerCell`·`BurstEnd`, `SelfCast`·`SelfEnd`·`OrbMax`, `SummonCast`·`SummonEnd` — `ClipPlanner.cs:82-86`; `BossWakeSeconds`·`BossPhaseSeconds`·`BossDefeatSeconds`), `EventPlayer` 흔들림·번쩍임 상수(`PartyStrongShake`·`PartyStrongShakeSeconds`·`HeroHurtShake`·`HeroHurtShakeSeconds`·`HeroFaintShake`·`HeroFaintShakeSeconds`·`IceboundShake`·`IceboundShakeSeconds` — `EventPlayer.cs:45-46`; `BossWakeShake`·`BossWakeShakeSeconds`·`BossPhaseShake`·`BossPhaseShakeSeconds`·`BossDefeatShake`·`BossDefeatShakeSeconds`·`BossFlashSeconds`·`BossPictureAt`·`BossSilhouetteSeconds`·`BossFaintSeconds` — `:70-72`; `HeroFaintFlash`·`HurtFadeSeconds`). `BoardView` 상수(`BarWidthAp`·`BarHeightAp`·`MarkedBarWidthAp`·`MarkedBarHeightAp`·`BarGapAp` — `BoardView.Effects.cs:52`; `BarLostSeconds`·`HitFlashSeconds`·`FlinchHoldSeconds`·`FlinchBackSeconds`·`DodgeOutSeconds`·`DodgeBackSeconds`·`FlinchAp`·`DodgeAp` — `:62-64`; `FaintClipSeconds`·`GhostSeconds`·`GhostSinkAp`·`GhostMoteSpacing`·`GhostMotes` — `:67-69`; `TintPeak`·`TintSeconds`·`CastLiftAp`)·`FxOptions`·`EffectOffsetAp(int)`·`DrawnHeightAp(int)`·`static LungeAp(float, bool)`, `HpBarView`(`Shown`·`WidthAp`·`HeightAp`·`FillAp`·`Fill`·`LostFromAp`·`LostToAp`). `SfxContext`(`CreatureShown`·`HeroId`·`InAttackClip`·`Resumed`), `SfxTable` id·시간 상수(`HurtWarn`·`HurtCritical`·`Faint`·`StatusDelay`·`BossRoar`·`BossPhase`·`BossSlain`·`BossSlainDelay`·`MaxSeverity`·`MinSeverity`)·`IsAudible`·`HurtSeverity`·`HitId`·`TryHurtCue`. `UiItems.AddAllFaded`, `UiNames.ResultHeading`·`ScreenVictory`·`VictoryBoard`·`VictoryLine`, `HudLayer.LogLineName(int)`·`SubmitButton(string)`, `WindowTexts.CursorAimHint`·`CursorThrowHint`·`CursorRibbonHint`·`CursorInfoHint`·`CursorFocusHint`(`WindowTexts.cs:88-92`), `CursorWindow.SkillAction(int)`, `GuideToastLayer.Alpha`·`AlphaAt(t)`. **PRESENTATION이 값을 정한 것은** 그 표 값 그대로이고(코드 상수가 그 표의 이름 — 예 `ShakeState.RedrawSeconds` 1/30 = PRESENTATION P-12 "1/30초마다") 그 값을 바꾸는 것은 기획 변경이다. 기획에 값이 없는 기술 상수(예 `FloatingTextLayer.InkOrder` 901·`EdgeOrder` 900)는 구현 값이다 |
| `BoardView`·`CameraRig`·`EventPlayer`·`Banner`·`ParticleSpec`·`FloatingTextLayer`·`SoundBoard`·`MusicDirector`·`InputRouter`·`ResumeSlot`·`KeyMap`·`UiItem`·`UiRoot`·`PixelFont` | 058~073 | 각 절의 "덧붙임" 줄이 목록이다: IC-21b 표면 덧붙임, IC-21c EventPlayer·Clip·ClipPlanner, IC-21d 입력 덧붙임, IC-21e, IC-21f, IC-21g BoardView·CameraRig 덧붙임, IC-21h |

- **문서에 없는 이름(리뷰가 적었지만 본선에 공개 멤버로 없음)**: `BoardView.NumberSeconds`·`NumberRise`·`AnimFrameSeconds`(058이 없앰 — IC-18의 선언 줄은 IC-21a 대체 행이 대신함), BoardView `IdleTime`·`FrameChanges`(private `Actor` 필드), `EventPlayer.BlockingSeconds`(실제는 `FxSettings.BlockingSeconds(float)` — IC-21b). 이것들은 계약에 넣지 않는다.

### IC-21o 064~081이 더한 공개 멤버 (계약 동기화 14 — SPIRITDEPTHS-086, `git diff c0c0148..HEAD` 대조 [본선])

IC-21n과 같은 규칙이다: 064·066·067·068·077·079·080·081이 더한 `public`·`internal` 멤버 가운데 위 절(IC-13·IC-18·IC-20a·b·IC-21b~k)에 아직 없던 것을 클래스별로 모았다. 모두 **덧붙임**이고 이름·의미는 본선 코드 그대로다. 표에 없는 private 이름과 **private 중첩 형식의 public 필드**(BoardView `Actor`·`Ghost`·`Flight`(`BoardView.Moments.cs:799`)·`BeamFx`(`:812`)·`FxSprite`·`DoorAnim`·`BoxRing`(`BoardView.Terrain.cs:924`)·`HaloLook`·`Emitter`·`ZIcon`(`BoardView.Status.cs:866`)·`Tint`·`ClipArt`(089, `BoardView.Effects.cs:335`), `ParticlePool`의 `Particle`(`ParticlePool.cs:464`), `HudLayer`의 중첩 기록 형식(private 캐시 키 `Key`(`HudLayer.cs:485`)·`StatusKey`·비행·상태 기록 — `TipRemaining`·`FillUp`·`IconKey` …), `HudTags`의 슬롯 기록(`HiddenAt`·`Hiding`·`MoveAt` …), `PixelTextCache`의 `Key`·`Entry`, `UiLayout.LegacyUnits`)는 계약이 아니다. 표의 `public` 멤버는 시험이 기대도 되는 표면이며 바꾸려면 "계약 변경 절차"를 따른다. **`internal` 멤버는 시험 표면이 아니다**: Runtime 어셈블리에는 `InternalsVisibleTo`가 없어(`InternalsVisibleTo`는 `Core/AssemblyInfo.cs:5-6`의 Core → `Core.Tests`·`SpiritDepths.Tests.EditMode` 둘뿐) 시험 어셈블리가 부를 수 없다 — 표에 적은 internal 멤버는 같은 Runtime 어셈블리 안의 호출자(예: `ShotTour`·`ShotPose.Prepare`)를 위한 약속이고, 시험은 public 읽기나 `ShotTour.PreparePose`(장면 이름으로 준비), IC-21g "시험이 보는 표면"(덮개 자식 이름·`FxCount`)으로 닿는다(계약 동기화 14, 리뷰 086 W-11). 상수의 값은 PRESENTATION·CONTENT가 정한 것은 그 표 값 그대로다(IC-21n 끝 줄과 같은 규칙).

**보드·재생(Gameplay)**

| 클래스(파일) | 소유 작업 | 공개 멤버 |
|---|---|---|
| `BoardView`(`BoardView.Status.cs`) | 064 (077이 둘 더함) | `enum EmoKind { None, Alert, Lost }`. 상수: `StatusPriority`(icebound … hasted 11개 — P-29 표시 우선순위)·`MaxStatusDisplays` 2·P-29 시간(`EmberEvery`·`DropEvery`·`SandEvery`·`LeafEvery`·`SweatEvery`·`GuardSparkEvery`·`JitterEvery`·`DazeTurnSeconds`·`CrouchSeconds`·`IceTintIn`·`IceTintOut`·`DazeFadeSeconds`·`AfterimageSeconds`·`AfterimageAlpha`)·P-30 시간(`ZEvery`·`ZLife`·`ZUp`·`ZRight`·`AlertIn`·`AlertHold`·`AlertOut`·`LostIn`·`LostHold`·`LostOut`·`RestFadeSeconds`)·`MaxZ` 2. 읽기(시험): `ShownStatuses`·`StatusDisplays`(085부터 살아 있는 보기 — IC-21g "보드 읽기의 뜻")·`StatusTintStrength`·`StatusTintColour`·`StatusGlowColour`·`StatusGlowAlpha`·`StatusTempo`·`IdleCycleNow`·`DazeDotsShown`·`StatusJitterAp`·`IsCrouched`·`AfterimageCount`·`SleepZCount`·`SleepZAlphas`·`EmoShown`·`EmoScale`·`EmoAlpha`·`HeroResting`, 077 `IceOverlayShown`·`EmoTint`(IC-21g). 동작: `OnStatusApplied`·`OnStatusRemoved`·`OnStatusTicked`(EventPlayer가 부름)·`ShowEmo(id, EmoKind)`·`SetAiSleep(id, bool)`·`SetResting(bool)`(GameApp 6단계 — IC-21d). internal `LiftOutlineZ`(IC-21g 깊이) |
| `BoardView`(`BoardView.Moments.cs`) | 064 | `enum MorphKind { None, TeleportOut, TeleportIn, Place, Spawn, Summon, Release }`. 상수: 탄·줄기·던지기(`OrbFps`·`OrbTailEvery`·`WaterSquashEvery`·`ZigzagEvery`·`MissRunSeconds`·`BeamFadeSeconds`·`BeamZigzagEvery`·`ThrowSpinPerSecond`), P-32(`PlaceSeconds`·`SpawnSeconds`·`SummonSeconds`·`ReleaseHopSeconds`·`ReleaseFadeSeconds`·`DispelSeconds`·`PlaceDropAp`·`SummonDepthAp`·`ReleaseHopAp`). 읽기: `OrbShown`·`OrbPosition`·`BeamAlpha`·`BeamLengthCells`·`ThrowShown`·`ThrowHeightAp`·`MorphOf`·`BodyAlpha`·`BodyScale`·`MorphOffsetAp`·`RecruitOutlineAlpha`·`FxCount(tag)`·`InPose`. 동작(EventPlayer가 부름): `BeginOrb`·`SetFlightTime`·`EndFlight`·`BeginThrow`·`BeginBeam`·`SetBeamTime`·`FadeBeam`·`BeginMorph`·`PendMorph`·`EndTeleportOut`·`Relocate`·`FadeOut`·`SetSpecies`·`ConvergeSouls`·`RecruitPulse`·`HeadShake`·`BeginRevive`·`EndRevive`·`PlayPose(id, clip, seconds)`(수색 맥박이 씀 — IC-21d) |
| `BoardView`(`BoardView.Terrain.cs`) | 064 (066 앞 잎, 077 가시 장) | `enum DoorPhase { None, Closed, Half, Open }`. 상수: 지형 시간(`DoorSeconds`·`DoorHalfSeconds`·`SecretFadeSeconds`·`SpringFadeSeconds`·`StairsFadeSeconds`·`StairsSparkSeconds`·`TileFadeSeconds`·`TrapRevealSeconds`·`SearchRingSeconds`·`SearchRingDelayPerCell`·`AlarmRingSeconds`·`AlarmSecondRing`·`TrampleSeconds`), `StairsSparkles` 12·`SearchRingFromAp` 14·`SearchRingToAp` 8·`AlarmRadiusCells` 4, 함정(`TrapFlashSeconds`·`SpikeRiseSeconds`·`SpikeSeconds`·`UsedTrapAlpha`), 떨굼(`ItemDropAp`·`DropArcSeconds`·`DropBounceSeconds`·`DropArcAp`·`LampPulseSeconds`), 풀(`LeafSwaySeconds`·`LeafPushSeconds`·`FrontLeafRows` 8·`FrontLeafHeight` 8). 읽기: `DoorPhaseAt`·`CrossFadeAt`·`SearchRingAlpha`·`SearchRingExists`·`SearchRingStarted`·`AlarmRingCount`·`SpikeHeightAp`·`UsedTrapAt`·`ItemCenterAt`·`HeapDotAt`·`ItemGlowAt`·`DropHeightAp`·`FrontLeafFrame`·`FrontLeafCount`·`FrontLeafVariant`. 동작: `BeginDoor`·`CrossFade`·`OnTileChanged`·`OnSecretDoor`·`OnTrapRevealed`·`BeginSearch`·`BeginAlarm`·`OnTrapTriggered(cell, trapId, spikeSeconds)`(IC-21g 가시 장)·`BeginDrop`. `ShowGrid`는 IC-21g |
| `BoardView`(`BoardView.Ambience.cs`) | 066 | 상수: `LiftAp` 3·`FloatLiftAp` 2·`FloatBobAp` 1·`FloatBobSeconds` 1.2(P-49 들어올림)·`ShadowCentreAp` 3·`CreatureShadowAlpha` 0.45·`FloatShadowAlpha` 0.30·`FloatingSpecies`("stormjelly", "foxfire")·주변 입자(`SporeEvery`·`DripEveryMin`·`DripEveryMax`·`AshEmberEvery`·`VentEvery`·`AmbientFadeSeconds`)·빛(`LightChangeSeconds`·`FlickerEvery`·`EdgeStart`·`SmallHaloCells`·`FireHaloAlpha`·`SpringHaloAlpha`)·`GlowingPhase2Boss` "bellcrab". 읽기: `LightBandShown`·`HaloRadiusCells`·`HaloAlpha`·`HaloColour`·`EdgeDarkAlpha`·`EdgeDarkAt(screenPoint, screenSize)`·`HaloShownFor`·`SpringHaloAt`·`AmbientSourceCount`·`ShadowCentre`·`CreatureShadowCount`·`LiftOf(id)`(093부터 마지막으로 그려진 들어올림을 읽기만 함 — IC-21g "보드 읽기의 뜻"). 동작: `SetLightBand(LightBand)`(EventPlayer — IC-21c) |
| `BoardView`(`BoardView.Layers.cs`) | 066 | 상수: `ShadowCornerAlpha` 0.25·`GridAlpha` 0.15·안개(`FogVisible` 0·`FogRemembered` 0.55·`FogMapOnly` 0.60·`FogUnknown` 1·`FogSeconds` 0.15·`FogDotAp` 8·`FogMapColour` #1A2A55)·벽(`FaceTopAp` 4·`EaveAp` 6·`LintelAp` 4·`FaceFrontPercent` 115·`FaceEdgePercent` 50·`TopPercent` 45)·물(`WaterSheetAp` 32·`WaterFlowXAp` −4·`WaterFlowYAp` 2·`WaterFrameCells` 3)·물결(`RippleSeconds` 0.50·`RippleAlpha` 0.8·`RippleFromAp` 6·`RippleToAp` 14·`RippleDrops` 3). 읽기: `FrontTexture`·`ShoreTexture`·`FogTexture`·`FogDotsWritten`·`WaterOffsetAp`·`WaterShown`·`RippleCount`·`FogColourAt`·`FloorVariant`(IC-21g). 동작: `OnMapRevealed()`(EventPlayer — IC-21c)·`Ripple(cell, drops)` |
| `BoardView`(`BoardView.Effects.cs`) | 060 (066 덧붙임) | `ComposeRegion(RectInt, int throughOrder)`(IC-21g). `GhostCount`는 자리만 옮김(IC-21g 덧붙임 목록) |
| `CameraRig`(Gameplay) | 068 | IC-21g 블록(`Scale`·`ZoomSeconds`·`DragMarginCells`·`ZoomTransitioning`·`StepZoom`·`SetMapSize`·`Panning`·`WorldPerPixel`·`CellAt`·`FocusAt`) |
| `InputRouter`(Gameplay) | 064·068 | `Dragging`·`static DragThreshold(int zoom)`(068 — IC-21d 끌기), `SfxReject` "sfx_reject"(068 — IC-21d F4), `SearchCastSeconds` 0.20·`SfxSearch` "sfx_search"(064 — IC-21d 수색 맥박) |
| `ClipPlanner`(Gameplay) | 064 | IC-21c "064가 정한 클립 규칙·표면"의 상수와 `static ThrowSeconds(int cells)`(= clamp(cells / `ThrowCellsPerSecond` 10, `ThrowMin` 0.08, `ThrowMax` 0.35)), `SpikeTrapId` "trap_spike". internal `IsNotice(AiStateChangedEvent)`와 private `Builder`의 `TakesTimed`(064)는 계약 아님 |
| `EventPlayer`(Gameplay, `EventPlayer.Moments.cs`) | 064 | IC-21c 목록(`PlayingStep`·`EvolvePulseWindows()`·`EvolveFlashPeak`…·`NotifyRecruit`·`NotifyEvolve`·`TeleportPurple`·`MapBlue`). internal `ScaleOf(Clip)`는 계약 아님 |
| `BoardPoses`(Gameplay, internal) | 064·066 | IC-21n 행과 IC-21j |

**효과·소리·그림(Fx·Systems)**

| 클래스(파일) | 소유 작업 | 공개 멤버 |
|---|---|---|
| `ParticleSpec`·`ParticlePool`(Fx) | 064 (077·081 덧붙임) | IC-21b 덧붙임(9개 정적 모양·`WithSpeed`·`Named`·`EmitAt`·`SparkleFrameAt`·그리는 크기) |
| `SfxTable`·`SfxContext`(Systems) | 064 | `SfxTable.RestartedVolume` 0.6·`EliminationVolume` 0.6(§9.2 11·34행), `DropLandDelay` 0.27·`WaterLandPitch` 1.2(P-36), `static StatusSound(statusId)`(P-29 표, 모름 → null), `static StepSound(World, Pos to, StepResult step)`(P-38 발소리 id). `SfxContext` 공개 필드 `InThrowClip`·`CellShown`(Func<Pos,bool> — 걸음 시작 때 파티 시야, null = 모두 보임)·`InTrapClip`·`ReviveDelay`·`Step`(`Systems/SfxTable.cs:55-86`). internal `Seen(Pos)`는 계약 아님 |
| `SpriteBank`(Systems) | 064 | `TintMask(Sprite)`(외곽선 #1B1426이 아닌 불투명 픽셀을 흰색으로 — P-29 물들임 덮개, 원본마다 캐시, null·읽을 수 없음 → null), `FromPixels(string name, int w, int h, uint[] rgbaTopFirst)`(위 행부터 RGBA, PPU 16·가운데 피벗, **이름마다 처음 것을 캐시** — 뒤 호출은 픽셀과 무관하게 캐시를 돌려줌; 길이가 틀리면 null)(`Systems/SpriteBank.cs:306-340`) |
| `UiSounds`(Systems) | 064 (067 `Ready`) | 상수 `Click` "sfx_ui_click"·`Soft`·`Select`·`Confirm`·`Open`·`Close`·`Ready`("sfx_ui_ready" — 기술 재사용 0). `static Of(UiItem)`(null → null, `Sound` null → Click, "" → null), `static PlayPress(SoundBoard, UiItem)`(`UiRoot.PressSound`의 구현), `PollWindows(WindowHost, SoundBoard)`(프레임마다 창 `IsOpen`이 바뀌면 Open/Close — 커서 창 제외, 첫 관찰은 기록만). 모든 UI 소리는 clipId 0(`Systems/UiSounds.cs:14-66`) |
| `PixelTextCache`(Systems) | 067 (080) | P-52 픽셀 글자 스프라이트 캐시(`AppServices.PixelText`·`UiRoot.PixelText`): `MaxEntries` 192(LRU), `ShadowColor`(#000000 α0.8), `Count`·`Made`·`Evicted`(시험), `Get(text, colour, cell = 1)`(맞으면 할당 없음), `Touch(IReadOnlyList<UiItem>)`(`UiRoot.Refresh`가 부름 — 화면의 글자는 쫓겨나지 않음), `Owns(Sprite)`, `static SizeUp(text, cell)`·`static Render(text, colour, cell, out w, out h)`, `Release()` |
| `AppServices`(Systems) | 064·067·068 | `PixelText`(067), `Frame`(InputFrame, internal set — 067, IC-21d 0), `FrameNumber`(int, internal set — 068, IC-21i), `PixelCursor`(`CursorSprites` — 067, IC-21h) |
| `UiItem`·`UiRoot`(Systems) | 064·067 | IC-21h 블록 |

**HUD·창·화면(UI)**

| 클래스(파일) | 소유 작업 | 공개 멤버 |
|---|---|---|
| `HudLayer`(UI/Hud, `HudLayer.cs`·`.Dynamic.cs`·`.Pool.cs`) | 067 (080 풀) | 상수: `HoldSeconds` 0.5, `LogNewestAlpha` 1·`LogOlderAlpha` 0.85, `HoldRestButton`(IC-21h), P-54·P-55·P-56·P-61 시간(`LowHpPeriod`·`CriticalHpPeriod`·`LowHpPeak`·`LevelFlashSeconds`·`SparkSeconds`·`SparkSpeedUp`·`SparkCount`·`HoverOutlineDelay`·`HoverOutlinePeriod`·`StatusAppearSeconds`·`StatusVanishSeconds`·`ReadyFlashSeconds`·`FlightSeconds`·`FlightStagger`·`FlightArcUp`·`FlightArrivePress`·`FlightGlowSeconds`·`HpLostSeconds`·`LevelPopSeconds`·`EvolveFadeSeconds`·`ExpSeconds`·`BusyStepsPerSecond` 12). 읽기: `Tags`(HudTags)·`BusyShown`·`BusyStep`·`HoldProgress`·`InfoSlot`·`FlightCount`·`ExpShown`·`PoolSize`·`PoolUsed`. 정적: `ResetItem(UiItem)`(IC-21h), `LowHpAlpha(t, period)`·`LowHpPeriodOf(hp, max)`·`FlightPoint(from, to, p, u)`·`HpBarRect(card, u)`·`HpNumberRect(card, text, u)`. internal 도우미(`Services`(`HudLayer.cs:88`)·`ModalOpen`(`:158`)·`Num(int)`(`:401`)·`Number(...)`(`:424`)·`NewPanel`·`NewLabel`·`NewButton`·`NewIcon`·`CreatureKey`·`Keys`·`SubmitAction`·`HpFillUp`·`SolidRect`·`IconOr`·`LevelText`·`Transparent`)는 계약 아님 |
| `HudTags`(UI/Hud) | 067 | P-57 태그 열: `SlideSeconds` 0.15·`BrightSeconds` 0.30·`FlashSeconds` 0.10, `Shown`(지금 보이는 태그 이름 — `UiLayout.HudTagOrder` 이름). 생성자·`Reset`·`Build`는 internal |
| `HudTexts`(UI/Hud) | 067 | CONTENT §16.7 툴팁·태그 글(키 자리 표시 포함): `TipWait`·`TipRest`·`TipSearch`·`TipBag`·`TipMenu`·`TipParty`·`TipLog`·`TipStairs`·`TipResume`·`BusyText`. 정적: `ToolTip(buttonName, KeyMap)`·`MoveTip(World, hero, slot, KeyMap)`·`MoveInfoLines(World, hero, slot)`(기술 정보 창 줄)·`DangerTip(n, KeyMap)`·`AttackTip(name, KeyMap)`·`LootTip(name, KeyMap)`·`FloorTip(World)`·`StatusTip`(두 오버로드)·`TipColour(Color32)`("[#RRGGBB]" 줄 머리 — TooltipLayer가 뗌)·`StatusEffect(StatusDef)`·`TimeNumber(World)` |
| `LogLayout`·`LogRow`, `SkillInfoWindow`, `TooltipLayer`, `UiChrome`·`ChromePiece`·`NineSlice`, `CursorSprites`, `ModalChrome`, `WindowBase` | 067 (080) | IC-21h |
| `ClickLine`(UI/Info) | 067 | P-58 "클릭하면" 줄: `Prefix` "클릭하면:", 동작 글 `Descend`·`PickUp`·`Attack`·`ApproachAttack`·`TravelDescend`·`Swap`·`GoPickUp`·`Move`·`Travel`, `static ActionOf(World, Pos)`(`InputMapper.ClickCommand`의 결과로 고름, 없음 → null)·`static LineOf(World, Pos)`("클릭하면: …", 없음 → null)(`UI/Info/ClickLine.cs:15-55`) |
| `InfoPanel`(UI/Info) | 067 | `ClickAction`(열 때 정한 그 칸의 동작 글, 줄 없음 null), 항목 이름 `ClickIconName`·`ClickPrefixName`·`ClickActionName`·`ClickRuleName`, `static OnGrid(px, u)`(= ceil(px / u) × u) |
| `BossBarLayer`(UI/Info) | 068 | `ShownHp`(IC-21i) |
| `UiLayout`(UI/Kit) | 067 | IC-18 UiLayout 블록(067 주석) |
| `UiNames`(UI/Kit) | 067 | HUD 항목 이름 상수·함수: `HudExpFill`·`HudGuide`·`HudBusy`·`HudBusyText`·`HudTags`·`HudTagPrefix`·`HudTagDanger`·`HudTagAttack`·`HudTagLoot`·`HudTagStairs`·`HudTagResume`·`HudTagIcon(tag)`·`HudTagCount`·`HudHoldBar`·`HudMoveCover(slot)`·`HudMoveTurns(slot)`·`HudMoveFlash(slot)`·`HudPortrait(i)`·`HudPicture(i)`·`HudLowHp(i)`·`HudFlash(i)`·`HudLevel(i)`·`HudLevelPop(i)`·`HudHpLost(i)`·`HudEvolveFade(i)`·`HudHp(i)`·`HudSparkPrefix`·`HudStatus(i, k)`·`HudStatusTurns(i, k)`·`HudFlightPrefix`·`HudMoveInfo`·`HudStatusVanish`·`HudOutline`·`HudBagGlow`·`HudFloorNumber`·`HudTimeNumber`·`HudLightNumber`; 창 `WindowScrim`·`WindowShadow`; 키 설정 `KeyBindPanel`·`KeyBindTitle`·`KeyBindHeader`·`KeyBindNotice`·`KeyBindHelp1`·`KeyBindHelp2`·`BtnKeyBindDefaults`·`BtnKeyBindBack`·`KeyBindScroll`·`KeyBindRow(r)`·`KeyBindCell(r, slot)` |
| `UiPalette`(UI/Kit) | 067 | P-51·P-52·P-54·P-55·P-57 색(Color32): `Bevel0..3`·`WindowFill`·`InnerLine`·`Seed`·`SeedCentre`·`ButtonFill`·`ButtonTop`·`ButtonBottom`·`SlotFill`·`ToastFill`·`ToastBorder`·`Scrim`·`HoverBorder`·`TitleText`·`BodyText`·`DimText`·`WarnText`·`DangerText`·`LevelText`·`StatusGood`·`StatusBad`·`HpLost`·`TagDanger`·`TagAttack`·`TagLoot`·`TagStairs`·`TagResume`, `static Hex32(int rgb)`. 옛 스킨 색은 "지운·바뀐 멤버" |
| `UiStyles`(UI/Kit) | 067 | 새 스타일 번호(번호는 계약 — IC-18 UiStyles 블록에 더함): Panel `Slot` 8·`Toast` 9·`TagDanger` 60·`TagAttack` 61·`TagLoot` 62·`TagStairs` 63·`TagResume` 64·`Scrim` 65·`Shadow` 66·`SlotSelected` 67·`Clear` 68; Label `SmallRight` 50(062)·`Title` 51·`Dim` 52·`SmallBody` 53·`SmallCentered` 54·`Banner` 55; Button `ButtonDown` 25·`Tool` 26·`SlotButton` 28·`SlotButtonSelected` 29·`ClearButton` 32·`KeyCell` 33(`UI/Kit/UiStyles.cs:28-107`) |
| `UiSkin`(UI/Kit) | 067 | `Art`(SpriteBank — 조각 그림 출처, 바꾸면 캐시를 비움; ScreensInstall이 넣음), `static FontOf(UiItemKind, int style)`(P-52 글자 크기 등급) |
| `KeyBindWindow`(UI/Menus) | 067 | IC-21h "키 설정 화면"의 표면: `Rows`(= 29)·`VisibleRows` 15·크기 상수(`WidthUp`·`HeightUp`·`RowUp`·`CellWidthUp`·`CellHeightUp`)·시간(`PulseSeconds`·`FlashSeconds`·`NoticeIn`·`NoticeStay`·`NoticeOut`)·문구(`Title`·`HeaderAction`·`HeaderKey1`·`HeaderKey2`·`Empty` …)·`Capturing`·`Scroll`·`Notice`·`NoticeAlpha`·`static CellName(KeyAction, slot)`·`BeginCapture(action, slot)`·`ScrollBy(rows)`·`ResetDefaults()`·`static CaptureBorderAlpha(t)` |
| `SettingsWindow`(UI/Menus) | 067 | `BtnHoldWalk`·`BtnScreenFx`·`BtnGrid`·`BtnKeys`, `Row*` 상수(IC-21a 설정 행), `RowCount` 11 |
| `WindowTexts`(UI/Windows) | 067 | `SettingsHoldWalk`·`SettingsScreenFx`·`FxNormal`·`FxWeak`·`FxOff`·`SettingsGrid`·`SettingsKeys` |
| `BagWindow`·`LearnChoiceWindow`·`WindowLayout`(UI/Windows) | 067 | `BagWindow.DetailText`·`TitleName` "bag-detail-title"·`static CountName(i)`; `LearnChoiceWindow.static MoveColumns(ContentDb, moveId)`(F-026 열 — 기술 정보 창과 같은 글); `WindowLayout.BagSlotUp` 24·`BagGapUp` 1·`BagInfoUp` 140. 모든 창의 `HandleWindowInput` override는 IC-21h "창 입력" |
| `ScreenFlow`(UI/Screens) | 068 | `ShownAt`(double — 지금 타이틀·고르기 화면을 보인 때의 FxTime)·`ScreenTime`(= FxTime − ShownAt), 고르기: `SelectedStarter`(Starters 안의 번호 — 고르기 화면에서는 늘 하나)·`SelectedStarterId`(없음 null)·`PreviousStarter`·`SelectedAt`(−∞ = 연 뒤 바꾼 적 없음)·`SinceSelected`(+∞ 없음)·`StarterCount`(= min(3, Starters))·`SelectStarter(index)`(바뀌면 `sfx_ui_select` + 인사·배경 교차, 같은 번호·범위 밖·확인 창 열림·다른 화면 → false)·`SelectNext(step)`(끝에서 반대 끝으로)·`Depart()`(이어할 저장이 있으면 확인 창을 `sfx_ui_open`으로 열고 false, 아니면 그 프레임에 런 시작 + `sfx_ui_confirm`; 확인 창 열림·페이더 바쁨 → false)·`HandleInput(frame, keys)`(IC-21d 3c: Esc = 확인 창 닫기(`sfx_ui_close`) 또는 타이틀로, 확인 창이 열려 있으면 Esc만; ←/A·→/D 고르기, 1~3(위 숫자·숫자패드) 고르기, Enter·NumEnter·Space 출발; 고르기 화면 아님 → false). internal `PresetStarter(index)`(인사·소리·교차 없이 고름 — ShotTour)(`UI/Screens/ScreenFlow.cs:79-106`, `:280-375`) |
| `ScreenPoses`(UI/Screens, internal) | 067·068 | `TitleShotSeconds` 2.0·`StarterShotSeconds` 1.0·`StarterShotIndex` 0·`GameSeed` 3·`AfterCardSeconds` 1.0·`ToastInSeconds` 0.5(IC-21j) |
| `ScreenTexts`(UI/Screens) | 068 | `Tips`(CONTENT §16.1 팁 6줄)·`static FirstTipIndex(totalRuns)`(= totalRuns mod 6, ≤ 0 → 0 — F-029 1)·`static StarterRole(speciesId)`·`static StarterIntro(speciesId, line)`(CONTENT §16.2, 없음 "")·`static FirstMoveLine(ContentDb, SpeciesDef)`("첫 기술: …", 없음 "첫 기술: 없음") |
| `TitleScreen`(UI/Screens) | 068 | 항목 이름(`LayerName`·`ShadeName`·`SeedName`·`SeedGlowName`·`DropName`·`LogoGlowName`·`SpiritName`·`SpiritGlowName`·`TipName`·`VersionName`), `LayerSpeeds`(3·6·10·16 up/초)·`FallbackTileHeight` 180, P-63 시간(`SeedBobPeriod` 3.0·`DropEvery` 1.6·`DropFall` 0.40·`LogoGlowPeriod` 4.0·`DropGlowSeconds` 0.30·`TipShow` 8.0·`TipFade` 0.30)·`LogoGlowBase` 0.15·`LogoGlowPulse` 0.30·`DropGlowBoost` 0.25·`SpiritX`(72·240·408)·`SpiritPeriods`(6·7.5·9)·`SpiritBaseY` 290·`SpiritAmplitude` 12, 그림 id `SeedArt` "title_seed"·`LogoArt` "title_logo"·`LayerArt` "title_layer_". 순수 함수(시험): `LayerOffset(layer, t, tileHeight)`(= 속도 × max(0, t)를 tileHeight로 감은 값, 없는 층·tileHeight ≤ 0 → 0 — `TitleScreen.cs:133-138`)·`DropProgress(t)`(방울 k(k ≥ 1)가 [1.6k − 0.40, 1.6k) 동안 떨어지는 진행 0..1(InQuad 전), 떨어지는 방울이 없으면 −1 — 첫 방울은 1.2초에 떨어지기 시작해 1.6초에 닿는다, `:140-149`)·`SinceLanding(t)`(마지막 방울이 닿은 뒤 지난 초, 첫 방울 전(t < 1.6, 1e-5 여유)은 +∞ — `:151-157`)·`LogoGlowAlpha(t)`(= min(1, 0.15 + 0.30 × Pulse(t, 4.0) + 떨어진 방울 뒤 0.30초 동안 0.25 → 0))·`TipAt(t, first, out alpha)`(주기 8.3초), 읽기 `Time`·`FirstTip`. internal `ElementColour`·`FallbackLayer`는 계약 아님(`UI/Screens/TitleScreen.cs:38-192`) |
| `StarterScreen`(UI/Screens) | 068 | `StartText` "출발", 항목 이름(`GoName`·`BackNewName`·`ShowcaseName`·`ShowcaseGlowName`·`ShadowName`·`InfoName`·`InfoNameLabel`·`ElementIconName`·`RoleName`·`IntroName`·`StatName`·`MoveName`·`HintName`·`PickIconName`·`BorderName`), P-64 값(`CrossfadeSeconds` 0.30·`BrightSeconds` 0.40·`BrightFrom` 1.4·`HopSeconds` 0.15·`HopUp` 2·`PickDim` 0.5·`PickHover` 0.8·`ElementDim` 0.35). 순수: `BrightnessAt(since)`(= 1.4 − 0.4 × OutQuad(since / 0.40), ±∞·since < 0 → 1 — `StarterScreen.cs:95-99`)·`HopAt(since)`(= 2 × sin(π × since / 0.15), [0, 0.15) 밖·±∞ → 0 — `:105-109`)·`BottomColour(ContentDb, starter)`(속성 색 × 0.35). 읽기: `ShowcaseBrightness`·`BackgroundBlend`(0.30초 0 → 1)·`BackgroundBottom`·`PickBrightness(index)`(1.0 고름·0.8 올려 둠·0.5 그 밖)(`UI/Screens/StarterScreen.cs:33-135`, `:265-270`) |

**Core(engine-free)**: `Autotile`·`SpriteKeys`·`MediaValidator` 덧붙임은 IC-20a·IC-20b, `SessionTestHooks.StepOf`는 IC-13.

**지운·바뀐 멤버(덧붙임이 아닌 것 — 영향 분석)**: 아래는 c0c0148 뒤 본선 코드가 이미 지웠거나 시그니처를 바꾼 것이다. 문서는 코드를 따라간다(이 작업이 코드를 바꾸지 않음). 아래 지운 이름은 `Scripts`·`Tests`에 호출자가 남아 있지 않다(grep — `ShowNumber(`·`FloorVariants(`·`RememberedPercent`·`FontSizeFor`·`BaseFontSize`·`ChooseText`·`FooterText`·`BarButtonWidth` 0건).
- `BoardView.ShowNumber`·`RememberedPercent`·`FloorVariantCount`·`static FloorVariants(...)`(066이 지움) — 대체: 떠오르는 글자 `ShowText`(IC-21b), 안개 `FogRemembered`, 바닥 변형 `FloorVariant(Pos)` = `Autotile`(IC-20a). 영향: 없음(호출자 없음).
- `ClipPlanner.Timing(string, int distance, …)` → `Timing(string, float distance, …)`(064 — 유클리드 거리 `ClipPlanner.Distance`, IC-21c). 영향: int 인자는 암묵 변환되므로 소스 호환.
- `WindowBase.HandleInput`: public abstract → public 비가상 + `protected abstract HandleWindowInput`(067 — IC-21h "창 입력"). 영향: 창을 새로 만드는 작업은 `HandleWindowInput`을 구현해야 한다(옛 override는 컴파일 오류). 본선의 창 12개(`HandleWindowInput` override)는 모두 바뀌었고 옛 `override bool HandleInput`은 `Scripts`·`Tests`에 남아 있지 않다(grep).
- `UiRoot.BaseFontSize`·`Scale`·`FontSizeFor`·`RefWidth`·`RefHeight`·`MinScale`, `UiLayout.RefWidth`·`RefHeight`·`MinScale`·`BarButtonWidth`·`SafeAreaGap`·`Scale`(067) — 대체: `UiZoom.U`·`FontPx`, `UiLayout.Up`·`ToScreen`. `UiLayout.HudLogLines` 4 → 5, `LogLineHeight`·`Px`의 값이 U 기준으로 바뀜(IC-18 UiLayout 블록).
- `UiPalette`의 옛 스킨 색(`Panel`·`PanelBorder`·`Card`·`CardBorder`·`ModalFill`·`Gold`·`LogFill`·`LogHover`·`LogBorder`·`Button`·`ButtonHover`·`ButtonActive`·`ButtonBorder`·`PrimaryFill`·`PrimaryHover`·`Text`·`TextSubtle`·`TextDim`·`TextWarning`)을 067이 지웠고 `FillExp`(#7050C8 → #A88AF0)·`BarTextShadow`(α0.85 → 0.8)의 값이 바뀜 — P-51·P-52 색표가 출처.
- `LogLayout`·`NineSlice`·`UiChrome`: 058 계약 초안의 시그니처와 본선이 다르다 — IC-21h가 본선 모양으로 바뀜(`LogLine` → `LogRow`, `NineSlice.Draw` 없음, `UiChrome.Piece`가 `SpriteBank` 인자를 받고 새 텍스처를 부르는 쪽이 소유).
- `StarterScreen.ChooseText`·`TitleScreen.FooterText`(068이 지움 — P-63·P-64 화면에 없는 글), `SettingsWindow.RowCount` 7 → 11(067), `WindowLayout.SideColumn`의 뜻이 067에서 P-60 가이드 열 `UiLayout.Hud[HudGuide]`로 바뀜(시그니처 그대로 — IC-18 WindowLayout, `WindowLayout.cs:131-135`; 영향: 옛 왼쪽 칼럼 뜻에 기대던 호출자는 `Scripts`·`Tests`에 없음) 같은 열을 쓰는 `WindowLayout.Toast`·`CursorHint`도 067부터 up 단위 `HudUp[HudGuide]` 위의 값이다 — Toast = (col.x, col.y, col.w, min(60, col.h/2)) up, CursorHint top = col.y + min(60, col.h/2) + 4 up, 높이 min(60, max(0, col.bottom − top)) up(`WindowLayout.cs:137-152`; 시그니처 그대로, 옛 Px(150)·Px(130) 상한은 Px(r) = max(1, round(r/2)) up(`UiLayout.cs:266-270`)이라 75·65 up ≥ 60 up으로 여전히 참이지만 느슨했다 — 계약 동기화 15, 리뷰 086 W2-1).
- `ClipSounds.CuesFor` 5인자 오버로드를 더함(`StepResult step` — 064), 4인자는 그대로.
- **계약 동기화 15 — 2c92478 뒤 뜻이 바뀐 공개 멤버(시그니처 그대로)**:
  - `BoardView.StatusDisplays(int)`(085): 부를 때마다 새 `List` 사본 → 그 생물 목록의 **읽기 전용 살아 있는 보기**(다음 호출·다음 보드 프레임까지 유효, 보이지 않음 → 공유 빈 인스턴스, `BoardView.Status.cs:85-92`). 영향: 결과를 들고 있다가 나중에 읽는 호출자는 바뀐 값을 보게 된다. 지금 호출자는 시험뿐이고(`Scripts`에 없음 — grep) `StatusFxTests`는 받은 즉시 읽으며 `StatusLookAllocTests`·`BoardTickAllocTests`·`BoardFrameAllocTests`는 할당 측정을 위해 일부러 보기를 쓴다. 새 호출자가 값을 남기려면 복사한다.
  - `BoardView.LiftOf(int)`(093): 읽을 때 `PictureLift`로 다시 계산(지금 보드 시계, 그리고 `LiftNow`를 덮어씀) → 캐시된 `LiftNow` × 16만 읽음(`BoardView.Ambience.cs:180`). 영향: 출렁임이 바뀌는 프레임에 `Tick` 뒤에 읽으면 예전에는 다음 시계의 값(그린 그림과 1 ap 차이)이 나왔고 지금은 그린 값이 나온다. Runtime 호출자는 HUD P-54 테두리 하나(093이 더함, `HudLayer.Dynamic.cs:583`); 시험(AmbienceTests·ClipTests·CreatureClipTests·HpBarFaintTests·ImpactTests·InputRuleRuntimeTests·FxArtTests·TerrainFxTests·BoardLayerTests)은 그린 변환·표식이나 3 ap와 비교하므로 "그린 값"이 그들이 필요한 뜻이다(리뷰 093).
  - 그 밖 2c92478 뒤 바뀐 것은 private뿐이다: `BoardView.ClearZ`·`ResetStatus`가 static → 인스턴스(089), `BaseKey`가 캐시를 씀(088). 공개 표면 변화 없음.

---

## 계약 변경 절차

1. 구현자는 바꿀 시그니처·이유·영향(호출하는 작업·시험)을 완료 보고 또는 Orchestrator에 적는다. 직접 고치지 않는다.
2. Orchestrator가 architect 작업을 만들고, architect가 이 문서·영향 분석을 갱신한다.
3. Order 상수·`Seeds` 식·`Pcg32` 시험 벡터·`SaveCodec.Version`·이벤트 필드 순서는 결과 재현성에 직접 영향을 주므로 바꾸면 모든 시드 기반 시험의 기대값을 다시 확인해야 한다.
