# Review: SPIRITDEPTHS-027 — 성능: 칸별 생물 색인(O(1) CreatureAt)과 이동 경로 비용 절감

- 결과: **APPROVED_WITH_WARNINGS**
- 검토 범위: `git diff 76db9aa` (커밋 a4e3e3c, 84f39a5, 0fde8c6)
- 근거 문서: 작업 파일 AC 1~4, ARCHITECTURE §11·AD-38, INTERFACE_CONTRACTS IC-06·IC-07, CODING_CONVENTION §1.4
- 사전 다관점 검토 결과(10건)를 모두 직접 재확인했다. 같은 결함을 가리키는 항목은 한 건으로 묶었고(아래 W-02, W-03), 버린 항목은 없다.

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-027` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 2031/2031 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| 비트 동일성: 임시 사본(base 76db9aa / head)에 넣은 반사 호출 하니스. `Qa008AiFuzzTests.Play`를 seed 1..300 × 300걸음으로 돌려 걸음별 서명과 최종 `Fingerprint()` 전체를 FNV-1a로 해시 | base/head × Debug/Release 4회 모두 `FD0D32AA730FBA99`, 62,420걸음, 실패 0 → **동일** |
| `dotnet test -c Release --filter TestCategory=Sim` (head) | 24/24 통과 |
| `AiPerfSimTests` Release/Debug, base와 head 비교(아래 성능 표) | 통과 |
| 변이 m1: `SetFloor`에서 `RebuildCreatureIndex();` 삭제 → 전체 시험 실행 | **2031/2031 통과**(색인이 꺼져도 시험이 알아채지 못함, W-01) |
| 변이 m2: `NextGeneration`의 `if (_gen == int.MaxValue)` → `if (false)` → PathEquivalence | **4/4 통과**(W-02) |
| 탐침 m3: 제거된 생물의 Id 재사용 뒤 옛 객체에 Pos 쓰기 | head 실패(`CreatureAt` = 제거된 생물), base 통과(W-04) |

### 성능 (이 환경, ms/걸음, 각 2000걸음 1회 측정, 잡음 ±0.03 정도)
| 상황 | base Release | head Release | base Debug | head Debug |
|---|---|---|---|---|
| 40×30, 야생 10마리 모두 깨어 있음 (seed 1/2/3) | 0.098 / 0.175 / 0.076 | 0.081 / 0.151 / 0.057 | 0.321 / 0.673 / 0.287 | 0.189 / 0.387 / 0.196 |
| 40×30, 6/10 잠듦 | 0.042 / 0.047 / 0.029 | 0.054 / 0.055 / 0.042 | 0.133 / 0.158 / 0.090 | 0.089 / 0.092 / 0.070 |
| 개방 방 78×38 | 0.281 | 0.261 | 1.287 | 0.535 |

AC-2 충족: Release에서 모두 깨어 있을 때 ≤ 0.2ms이고 Debug 수치도 보고했다. Debug는 크게 줄었다. 다만 Release의 "6/10 잠듦" 경우는
여러 번 돌려도 head가 약 0.01ms 느리게 나온다. 예산 안이라 결함으로 보지 않는다(I-01 참고).

## 수용 기준
1. **O(1) CreatureAt과 모든 위치 변경 경로의 일관성(무작위 1만 회 = 선형 탐색)**: 일관성 부분은 충족한다. `RandomOperations_10000_IndexEqualsLinearScan`은
   추가, 제거, 임의 Pos 쓰기, 자리 바꾸기(중간 상태 포함), SetSide, RestoreParty, 크기가 다른 SetFloor, 격자 밖 좌표를 섞어 돌리고, 연산마다 격자 전체와
   격자 밖 둘레를 선형 정의와 비교한다. 특수 경우를 실제로 거쳤는지도 단언한다. 실제 세션(명령과 층 내려가기), Swap, PlaceArrivals 시험도 있다.
   **O(1)인지(색인이 실제로 쓰이는지)는 시험하지 않는다**(W-01).
2. **성능 측정 보고**: 충족(위 표, 작업 notes).
3. **동작 불변**: 충족. 전체 시험이 통과하고, 300층 퍼즈의 걸음별 서명과 지문이 비트 단위로 같으며(직접 재현), Sim 24/24 통과. 색인 필드는 WorldJson에 없다.
4. **주석 정리**: 충족. ITimePhase.cs 문구를 바꿨고 IStatusBehaviour.cs의 'Deviation from IC-10b' 문단을 지웠다.

## 집중 점검 항목 결과
- **Creature.Pos를 OnCreatureMoved 없이 쓰는 경로**: 없음. `_pos`에 쓰는 곳은 Creature.cs의 생성자(:34)와 Pos setter(:87)뿐이다. 생성자는
  `AddCreature`에서만 불리고, 바로 뒤에 `IndexAdd`가 따른다. Core의 모든 `.Pos =`는 setter를 거친다: MovementRules :85/:102/:198-199/:256(걸음, 순간이동,
  자리 바꾸기, 배치), ScenarioBuilder :459(`MoveCreature`; :345는 아직 만들지 않은 Put 명세라 무관). SessionTestHooks, Recruit/Release(`SetSide`),
  `RestoreParty`는 위치를 바꾸지 않는다. 색인은 진영과 무관하므로 갱신할 필요가 없다. `Floor`를 쓰는 곳은 `SetFloor` 하나뿐이고(World.cs:572는 시야 캐시의 필드),
  `FloorState.Grid`는 get 전용이며 `TileGrid.Width/Height`는 바뀌지 않는다. 따라서 **격자 크기가 바뀐 뒤 옛 색인을 읽는 일은 없다**. 미래의 WorldDecoder(P10)는
  `SetFloor`와 `AddCreature`를 어느 순서로 불러도 색인이 맞는다(SetFloor가 목록에서 다시 만든다).
- **자리 바꾸기(한 칸에 2마리)**: `IndexRemove`는 칸의 개수를 줄이고, 떠나는 생물이 그 칸의 대표였을 때만 선형으로 다음 Id를 찾는다. `_creatures`가 Id 오름차순이라는
  불변식(SetNextCreatureId는 살아 있는 최대 Id보다 커야 함)과 맞물려 옛 "목록의 첫 번째" 정의와 같다. 3마리 이상(배치 전 동료 좌표가 겹치는 경우)도 개수로 일반화되어 있다.
- **MovePolicy.ForWild**: 옛 `TerrainBlocked || OtherCreatureAt != null`과 식이 같다(층 없음 → 막힘, 격자 밖 → 막힘, Passable, CreatureAt != mover).
- **DistanceField 스탬프**: 읽기는 `_mark[i]==_gen`일 때만 `_dist`를 쓰고, 거부된 칸은 Unreachable을 기록한다. 첫 계산 전에는 `_gen=1`이고 표시가 모두 0이다.
  넘침 때는 표시를 지우고 1로 돌아간다. 확인해 보니 **넘침 처리 코드는 맞다**. Step 모드에서 `n == moverIndex`는 옛 `p == _mover`와 같다(mover가 격자 밖이면 둘 다 일치 없음).
  Walk 모드도 옛 StepFilter(blocked=null)와 같다. 호출마다 할당이 없고, 방향 오프셋 표는 Dirs.All 순서에서 만든다.
- **콜백을 칸마다 한 번만 부르는 변화**: Core의 호출자(MovePolicy.ForWild/ForPartyMember/ForTravel과 StepPlanner 경로)는 모두 현재 상태의 순수 술어라 결과가 같다.
  공개 `Compute`의 호출 횟수 의미가 바뀐 점은 계약 문서에 반영해야 한다(아래 "계약 갱신 필요").
- **정적 상태**: 정적 가변 상태는 없다. 다만 `static readonly int[]` 두 개가 규약 문구에 어긋난다(W-03).
- **재진입**: AD-38과 같다. 계산 도중 콜백이 같은 버퍼로 다시 계산하면 깨지지만 이는 옛 구현도 마찬가지이고, 그런 호출자는 없다.

## 발견 사항

### W-01 (medium): 색인이 실제로 쓰이는지 지키는 시험이 없다
- 위치: `Core/State/World.cs:196`(`RebuildCreatureIndex();`), `:121`(`f == _indexFloor` 분기), `Tests/EditMode/Core/State/CreatureIndexTests.cs` 전체.
- 문제: `CreatureAt`은 `_indexFloor != Floor`이면 아무 신호 없이 선형 탐색으로 돌아간다. 변이 m1에서 SetFloor의 재구성 호출을 지우자 색인이 한 번도 만들어지지 않았는데도
  CreatureIndexTests 9/9와 전체 2031/2031이 통과했다. 일관성 시험은 선형 탐색과 비교하는데, 대체 경로가 바로 그 선형 탐색이므로 늘 맞는다.
- 영향: AC-1의 "O(1)(칸별 색인)"을 지키는 회귀 장치가 없다. 나중에 SetFloor를 건너뛰는 경로가 생기거나 재구성이 깨지면 최적화가 조용히 사라진다.
  Sim AiPerf에는 임계 단언이 없어 이것도 잡지 못한다. 동작은 바뀌지 않으므로 차단 사유는 아니다.
- 권고: World에 internal 시험 훅을 추가한다. 예: `internal bool CreatureIndexActiveForTests => Floor != null && _indexFloor == Floor;` 또는 격자 안 질의가
  대체 경로로 간 횟수를 세는 카운터. CreatureIndexTests에서 StateFixtures.WithRoom, ScenarioBuilder.Build, FloorTransition.Descend, WorldJson 복원 뒤에
  색인이 켜져 있음(또는 대체 횟수 0)을 단언한다.

### W-02 (low): 세대 넘침 시험이 넘침 처리를 검증하지 못하고, 시험 훅 주석이 틀렸다 (contract-01 + correctness-2 + tests-unity-01)
- 위치: `Tests/EditMode/Core/Rules/Movement/PathEquivalenceTests.cs:153-167`, `Core/Map/DistanceField.cs:89-99`(훅), `:121-129`(NextGeneration).
- 문제: (a) 끝의 `Assert.Less(GenerationForTests, 100)`은 넘침 분기가 없어 `_gen`이 int.MinValue+k로 음수가 되어도 참이다. 변이 m2에서 4/4가 통과한 것으로 확인했다.
  (b) `GenerationForTests` setter가 표시를 모두 지우므로, 넘침 때의 `Array.Clear`가 막으려는 상황(앞 주기에서 남은 작은 값의 표시)을 만들 수 없다.
  (c) `:90`의 주석 "Setting it invalidates nothing by itself"는 `:97`의 `Array.Clear`와 모순이다.
- 영향: 집중 점검 항목인 넘침 처리가 시험으로 보호되지 않는다. 운영 코드는 검사해 보니 맞고, 실제로 넘치려면 약 2^31번 계산해야 하므로 위험은 낮다.
- 권고: `Assert.That(f.GenerationForTests, Is.InRange(1, 100))`로 바꾼다. 표시를 지우지 않는 두 번째 훅을 두거나 setter가 지우지 않게 바꾼다. 그 다음 낮은 세대(1..k)로
  몇 번 계산해 표시 1..k를 남기고, int.MaxValue-1로 뛰어 넘침을 지나며 계산한 결과를 ReferenceBfs와 비교한다. 이 시험은 넘침 때 Clear가 없는 변이에서 실패해야 한다.
  주석은 "setting it clears every mark"로 고친다.

### W-03 (low): `private static readonly int[] DX/DY`가 CODING_CONVENTION §1.4에 어긋난다 (contract-02 + correctness-3 + tests-unity-05)
- 위치: `Core/Map/DistanceField.cs:20-21`.
- 문제: §1.4는 정적 필드를 `const` 또는 "static readonly + 불변 값(읽기 전용 컬렉션)"으로만 허용한다. `int[]`는 원소를 바꿀 수 있다. Core에서 정적 배열 필드는 이 두 개뿐이고,
  다른 표(Dirs 등)는 `IReadOnlyList`/`Array.AsReadOnly`를 쓴다. 어디서도 쓰지 않으므로 동작에는 영향이 없다.
- 영향: 규약 위반이고 나쁜 선례가 된다.
- 권고: 인스턴스 `private readonly int[] _dx, _dy`를 생성자에서 만든다(버퍼당 한 번, 뜨거운 경로 비용 없음). 정적으로 두려면 DECISIONS/CODING_CONVENTION에 예외를 적는다.
  **사전 검토의 대안 중 `static ReadOnlySpan<int> X => new int[]{…}`는 쓰지 말 것**: netstandard2.1/Mono에서는 byte/sbyte/bool 리터럴만 할당 없이 최적화되고,
  int는 접근할 때마다 할당한다(검증자 지적에 동의).

### W-04 (low): `OnCreatureMoved`가 Id만 보고 같은 객체인지는 보지 않는다
- 위치: `Core/State/World.cs:388`(`if (!_byId.ContainsKey(c.Id)) return;`).
- 문제: 제거된 생물의 Id가 `SetNextCreatureId`로 다시 쓰이면, 옛 Creature 객체에 대한 Pos 쓰기가 검사를 통과해 `IndexRemove/IndexAdd`를 실행한다. 그러면 칸 개수와
  `_cellFirst`가 어긋나고, 목록에 없는 생물이 `CreatureAt`에 나타난다(탐침 m3: head 실패, base 통과). 옛 구현에서는 시야 버전만 올라가 무해했다.
- 영향: 오늘 게임 경로에서는 닿지 않는다. 복원기는 새 World를 만들고, 플레이 중에는 Id를 다시 쓰지 않는다. 그러나 색인이 깨지는 새 실패 방식이다.
- 권고: `if (!_byId.TryGetValue(c.Id, out Creature cur) || !ReferenceEquals(cur, c)) return;`로 바꾸고, `RemovedCreature_PosWrite_DoesNotTouchTheIndex`에 Id 재사용 경우를 추가한다.

### W-05 (low): `Index_IsNotInTheFingerprint_SameStateByDifferentHistories`의 이름이 시험 내용보다 크다
- 위치: `Tests/EditMode/Core/State/CreatureIndexTests.cs:232-249`.
- 문제: 색인은 현재 위치만으로 정해지므로, 두 World의 상태가 같으면 색인도 같다. 그래서 `a == b`로는 색인이 새어 나가도 잡을 수 없다. `Fingerprint()`는 부르지도 않는다.
  실제 검사는 "index"라는 부분 문자열 검사 하나뿐이다.
- 권고: 이름을 실제 검사 내용에 맞추거나, WorldJson을 새 World로 복원한 뒤 모든 칸의 `CreatureAt`을 선형 정의와 비교하고 다시 인코딩한 문자열이 같은지 확인한다
  (색인이 복원된 것이 아니라 다시 만들어진다는 증거). AC-3("WorldJson에 나타나지 않음")은 지금 시험으로도 최소한은 충족한다.

### W-06 (low, 문서 후속): 계약·아키텍처 문서에 색인과 콜백 의미가 빠져 있다 (contract-03)
- 위치: `Docs/tech/INTERFACE_CONTRACTS.md` IC-06(:658), IC-07(:723, :766), `ARCHITECTURE.md` §11, AD 표.
- 문제: 아래 "계약 갱신 필요"의 내용이 문서에 없다. Docs/는 이 작업의 file_scope 밖이라 구현자가 고칠 수 없었다.
- 권고: Orchestrator가 architect 문서 작업을 만든다. 이 작업을 막지는 않는다.

### I-01 (정보): Release에서 "6/10 잠듦" 경우가 약 0.01ms 느리다
- 0.029–0.047 → 0.042–0.055 ms/걸음으로, 반복해도 같은 방향이다. 추정 원인은 `PickWanderGoal`이 격자를 두 번 훑으며 칸마다 `walk[p]`를 읽는데,
  인덱서 비용이 배열 하나 → 둘(`_mark`, `_dist`)로 늘어난 것이다. 예산(0.2ms)에 한참 못 미치므로 조치는 필요 없다. 작업 notes가 말하는 PickWanderGoal 최적화 후속에서 함께 보면 된다.

## 계약 갱신 필요 (Orchestrator → architect)
공개 시그니처는 바뀌지 않았다(추가된 것은 모두 private 또는 internal 시험 훅 `DistanceField.GenerationForTests`). 바뀐 것은 다음 동작 약속이다.
1. **IC-06 `DistanceField.Compute`**: `passable`은 현재 상태의 순수 함수여야 하고, 한 번의 계산에서 칸마다 많아야 한 번 불린다. 호출 횟수와 순서는 계약이 아니다.
   생성 직후와 모든 계산 뒤에, 그 계산이 닿지 않은 칸은 Unreachable이다(스탬프 방식이며 전체를 지우지 않는다).
2. **IC-07 `World.CreatureAt`**: 현재 층 격자 안의 칸은 O(1)(칸별 색인), 격자 밖 좌표는 선형 탐색. 정의(Id가 가장 작은 생물)는 그대로다.
3. **IC-07 `OnCreatureMoved`**: 시야 무효화와 함께 칸별 색인을 갱신한다. 불변식: 생물은 `AddCreature`로만 들어오고, 위치는 `Creature.Pos` setter로만 바뀐다.
   `SetFloor`가 색인을 다시 만든다. P07 Gen, P08 Recruit, P10 WorldDecoder는 이 불변식을 지켜야 한다.
4. **ARCHITECTURE**: AD-38 옆에 AD 행을 추가한다(칸별 생물 색인은 저장·지문 밖의 작업 공간이고, DS-20·WorldDecoder 변경 없음, SetFloor가 다시 만듦). §11 수단 목록에 색인과
   DistanceField 스탬프를 넣고, §14에 SPIRITDEPTHS-027 행을 둔다.
5. (W-03을 정적 배열 유지로 해결할 경우) CODING_CONVENTION §1.4에 그 예외를 적는다.

## 체크리스트
1. 명세/AC: 4개 모두 충족한다. AC-1의 O(1) 회귀 보호가 빠진 점은 W-01.
2. 아키텍처/규약: Core에 UnityEngine을 쓰지 않는다. 색인은 World 인스턴스 필드이며 AD-38 선례를 따른다. 규약 위반은 W-03 하나.
3. 의존성/경계: 범위 안이며 공개 API는 바뀌지 않았다.
4. null/무효 상태: 층 없음, 격자 밖, 제거 뒤 쓰기(Id 재사용 경우는 W-04), 크기가 다른 층을 다룬다.
5. 성능/메모리: 호출마다 할당이 없고, 색인 배열은 크기가 바뀔 때만 다시 만든다. DistanceField마다 int[] 하나가 더 들지만 무시할 만하다.
6. 불필요한 추상화/중복: 없다. StepFilter 클래스를 없애 오히려 단순해졌다.
7. 회귀 위험: 비트 동일성과 Sim으로 확인했다.
8. 시험: 일관성 시험은 충실하다. 공백은 W-01, W-02, W-05.

## 상태
APPROVED_WITH_WARNINGS → verification이 core-tests, review이므로 **COMPLETED**.
W-01~W-05는 하나의 후속 developer 작업으로 묶기를 권고한다(작음). W-06은 architect 문서 작업이다.
