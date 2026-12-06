# Review: SPIRITDEPTHS-031 — 성능 후속: 색인 사용 보장 시험·세대 넘침 시험·정적 배열 규약

- 결과: **APPROVED**
- 검토 범위: `git diff f0a068e` (커밋 9140fdd, 06c525e)
- 근거: 작업 파일 AC 1~2, 리뷰 027 보고서 W-01~W-05, CODING_CONVENTION §1.4

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-031` | OK |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 2047/2047 |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` (Debug) | 24/24 통과 |
| 독립 검사자(전달받은 결과): Release Sim 24/24. 변이 4종(넘침 때 Array.Clear 없음 / Id만 보는 ContainsKey / CreatureAt 선형 강제 / 넘침 분기 삭제)이 모두 새 시험을 실패시킴 | 구현자 notes의 변이 결과와 일치 |

## 수용 기준
1. **W-01~W-05 각각 해결, 행동 수정에는 수정 전 실패하는 시험**: 충족.
   - W-01: `World`에 `CreatureIndexActiveForTests`, `CreatureIndexHitsForTests`(private `_indexHits`, 격자 안 색인 경로에서만 `unchecked` 증가) 추가.
     `AssertIndexUsed`가 색인 활성, 격자 안 모든 질의가 색인으로 답해짐(증분 = W×H), 격자 밖 질의는 세지 않음을 단언한다. WithRoom, SetFloor(작은/큰 격자),
     ScenarioBuilder.Build, 새 런(1층·3층), FloorTransition.Descend, 무작위 1만 회 뒤, Id 재사용 뒤, 세션 뒤에 호출된다. 선형 강제 변이에서 실패한다.
     027 권고의 "WorldJson 복원 뒤"는 디코더(P10)가 아직 없으므로 해당 없음. `_indexHits`는 WorldJson(필드별 수동 인코딩)에 나타나지 않는다.
   - W-02: 기존 넘침 시험 끝 단언을 `Is.InRange(1, 100)`으로 교체. 새 훅 `JumpGenerationKeepingMarksForTests`로 세대 2의 표시를 남긴 채 int.MaxValue-1로 뛰고,
     모서리만 평가하는 계산 두 번으로 넘침(→1)을 지난 뒤 세대 2, 3…에서 ReferenceBfs와 비교한다. Clear 없는 변이에서 실패한다. `GenerationForTests` 주석은
     "clears every mark"로 정정.
   - W-03: `static readonly int[] DX/DY` → 인스턴스 `private readonly int[] _dx, _dy`(생성자에서 1회 생성). §1.4 충족, 뜨거운 경로 비용 변화 없음.
   - W-04: `OnCreatureMoved`가 `TryGetValue` + `ReferenceEquals`로 같은 객체인지 확인. `RemovedCreature_IdReused_StalePosWrite_DoesNotTouchTheIndex`가
     027의 탐침 m3 상황(옛 객체의 Pos를 다른 생물 칸, 새 생물 칸, 빈 칸으로 쓰기)을 다루며, 수정 전 코드에서 실패한다.
   - W-05: 시험 이름을 `WorldJson_HasNoIndexData_SameStateByDifferentHistoriesEncodesEqually`로 바꾸고 증명 범위의 한계를 주석에 적었다.
2. **동작 불변**: 충족. 운영 경로의 변경은 카운터 증가 하나와 OnCreatureMoved의 같은 객체 확인(목록에 있는 생물에는 결과 동일)뿐. verify_core 2047/2047, Sim 24/24(Debug, Release).

## 발견 사항
결함 없음. 참고 사항만 남긴다(조치 불필요).

### I-01 (정보): `JumpGenerationKeepingMarksForTests` 주석이 실제 거부 조건보다 좁다
- 위치: `Core/Map/DistanceField.cs:104-106`.
- 내용: 주석은 "values below 1 are rejected"라고 하지만 코드는 현재 세대보다 작은 값을 모두 거부한다(`_gen >= 1`이므로 1 미만도 포함). 앞 문장 "the current generation or more"와
  모순은 없고 시험 전용 훅이라 영향 없음. 다음에 이 파일을 만질 때 "values below the current generation are rejected"로 맞추면 된다.

### I-02 (정보): 운영 코드에 시험용 카운터가 남는다
- 위치: `Core/State/World.cs:46, :129`.
- 내용: 027 리뷰가 권고한 방식이며, 비용은 격자 안 `CreatureAt`마다 int 증가 하나다. 저장·지문 밖이고 `unchecked`라 넘쳐도 안전하다(시험은 증분만 비교). 문제 아님.

## 체크리스트
1. 명세/AC: 2개 모두 충족.
2. 아키텍처/규약: Core에 UnityEngine 없음. §1.4 위반(W-03) 해소. 새 훅은 모두 internal, 기존 시험 훅 관례를 따른다.
3. 의존성/경계: file_scope 4개 파일 안. 공개 API 변화 없음.
4. null/무효 상태: 층 없음(`CreatureIndexActiveForTests` false 단언), 격자 밖, 제거 뒤 Id 재사용을 다룬다.
5. 성능/메모리: DistanceField마다 8원소 int[] 2개 추가(무시할 만함). 호출당 할당 없음.
6. 불필요한 추상화/중복: 없음.
7. 회귀 위험: 낮음. 전체 시험과 Sim 통과.
8. 시험: 각 행동 수정과 보호 대상에 대해 변이로 실패가 확인된 시험이 있다.

## 상태
APPROVED → verification이 core-tests, review이므로 **COMPLETED**.
