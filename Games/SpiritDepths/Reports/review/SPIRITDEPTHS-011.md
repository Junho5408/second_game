# 리뷰 SPIRITDEPTHS-011 (P09 아이템·던지기·매듭·빛·회복·샘터·함정·드롭·등잔)

- 결과: **APPROVED_WITH_WARNINGS**
- 기준 커밋: a900a23 → 검토 대상: 4d6d204(생존), af0c6fc(함정), eec525f(아이템), 4872c2e(드롭·등잔), b6c9531(QA 소유 Qa010 도우미 수정)
- 브랜치: worktree-agent-a76dae4b3c74093eb
- 다음 상태: QA (verification에 `qa` 있음). **QA에 요청: W-1·W-2 시험을 QA 시험으로 추가**

## 검증 실행
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-011` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 2352/2352 |
| `dotnet test Core.Tests --no-build --filter FullyQualifiedName~Sim` | PASS — 26/26 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff a900a23 --stat` | 80개 파일. Core 변경 43개는 모두 `Rules/{Items,Survival,Traps}/`, 시험은 `GT/Rules/{Items,Survival,Traps}/` + QA 커밋의 `Qa010RecruitTests.cs`(qa 접두사, 범위 검사 OK) |
| 변이 시험(스크래치 복사본, 전체 2352개) | 아래 "변이 확인" 표 |

## 계약 준수
- **IC-10g 공개 표면**: `ItemRules`(ValidateThrow/Throw/ValidateEquip/Equip/Unequip/RollDrop/BlinkDestination), `KnotStatSource`, `LampReviver`, `SurvivalRules.AddLight`, `TrapRules.Search/Reveal`이 계약과 정확히 같다. 나머지(`ValidateUnequip`, `ValidateSearch`, 효과·리스너·처리기)는 모두 internal. **계약 밖 공개 추가 없음.**
- **AD-35**: P09 폴더 어디에도 `EndInDefeat`·`RunEndedEvent`·`Run.Result`·`DeathCause`·Session/Texts 참조 없음(설치 파일의 `namespace SpiritDepths.Core.Session`은 기존 `*Install.cs` 관례와 같음). 빛 = `ApplyDamage(w, hero, 1, HpCause.Light, null, null, false)`, 가시 = `ApplyDamage(..., HpCause.Trap, null, trap.Id, false)`. 세션 경유 시험: `F001_AC09`("빛이 꺼짐", RunEnded 1개, 이후 Wait 거부 RunEnded), `TrapTests` 가시 사망("가시 함정"), 등잔 부활 시 RunEnded 0·`Run.Result == None`(DropAndLampTests).
- **AD-42**: `LightPhase`·`RegenPhase`가 `w.Run.Ended || !t.IsWhole`에서 할당 없이 반환, 회복은 10의 배수가 아니면 반환. `AD42_LightAndRegenIgnoreFractionalTimesAndAnEndedRun`.
- **AD-26**: 순간이동 함정 → `MovementRules.Teleport`, 바깥 리스너 루프는 `StillOn`으로 멈춤. 시험 `AD26_WarpTrapRunsShrineAndManualDiscoveryOnlyAtTheArrivalCell`이 원래 칸 샘·숨은 함정·비밀 문 불변, 도착 칸 주변 굴림 정확히 2번(`ForcedRemaining == 1`), (y,x) 순 결과를 확인.
- **AD-29**: `LampReviver`가 `revival_lamp.params.hpPct`를 읽음, `AD29_TheLampReadsHpPctFromTheItemData`.
- **결정성**: 드롭·순간이동 함정·순간이동 부적·수동 발견 모두 `w.Progress`(R-024/R-025 "진행 흐름"), 후보는 (y,x) 순 목록 → `Below(count)`. 드롭 굴림은 KillReward 200(경험치 100 뒤), `F005_AC15a_TheThirdRollIsTheDropRoll`.
- **리뷰 030 W-1**: `F023_AC12_W1_Condition1BeatsArrivalAndNothingIsPickedUp`가 PickUp 처리기 설치를 단언한 뒤 같은 시나리오를 반복 — 이제 '자동 줍기 없음' 단언이 실패할 수 있음.
- **b6c9531(Qa010 도우미)**: 약화 아님. 사건 목록을 첫 사건의 시각(주인공 행동 시각)에서 자르고 그 앞부분은 여전히 정확히 비교한다. 그 구성들에는 두뇌가 없어 같은 시각의 다른 행위자 사건이 없고, 잘린 뒤쪽은 정수 시각 1의 시각 단계(LightChanged)뿐이다. 추가 영입·놓아주기 사건은 여전히 실패시킨다.

## 손계산 확인 (샘플)
- F-013 AC-04: 40×60/100 = 24 → HP 34. F-017 AC-01: 20×15/100 = 3. F-016 AC-02: 빛 0, 시각 5·10·15 → 9·8·7(10에서 주인공 회복 없음 — `RegenPhase`가 빛 0이면 주인공만 건너뜀, R-010).
- F-016 AC-10: 최대 39 → 10턴마다 floor(39×5/100)=1, 200턴 20번 → HP 21, 빛 500−200 = 300. 코드와 일치.

## 구현자 해석 12개 판단 (GAME_RULES·FEATURE_SPECS·CONTENT_SPECS 대조)
| 해석 | 판단 |
|---|---|
| LightChanged는 값이 바뀔 때만(빛 0에서는 없음), 열매는 항상 | 기획과 모순 없음. **IC-05 문구("정수 시각마다·열매")와 다름** → W-3 |
| 빛이 0이 된 그 정수 시각도 5의 배수면 피해 | R-011 "0: 5의 배수 시각마다 HP −1"의 문자 그대로 읽기. 기획 확인 요청(I-1) |
| 샘터: 주인공만 발동, 파티 순서로 각자 회복 → 정화 | CONTENT §8 room_shrine과 일치(최종 상태 같음, 사건 순서만 선택) |
| 함정: 주인공·동료, 숨김/드러남 모두 발동, 순서 제거 → TrapRevealed(Trigger) → TrapTriggered → 효과 | R-025(파티원 발동, 1회용, Move로 드러난 함정 발동), F-009 AC-12, F-017 AC-03과 일치 |
| 순간이동: floor-like·생물/함정 없음, Progress `Below`, (y,x) | R-025 "생물·함정 없는 무작위 바닥 칸". 샘·물·풀 포함은 기획 확인 요청(I-1) |
| 던지기: 닫힌 문이 막음, 첫 칸이 막히면 주인공 칸에 떨어짐 | R-022 "벽·숨은 비밀 문·닫힌 문 … 그 바로 앞 칸"의 문자 그대로. **시험 없음** → W-1. 첫 칸 막힘 시 불티·잠 이슬이 주인공 3×3에 깨짐은 기획 확인(I-1) |
| 던진 이슬은 모두 ItemShattered(효과 없는 이슬은 빈 목록) | R-022·R-023(던져 깨기 = 식별)과 일치 |
| Equip/Unequip 가방 자리 규칙 | R-022·F-013 AC-10과 일치(칸이 1개면 비워지므로 자리 있음, 같은 종류면 합쳐짐) |
| 순간이동 부적: 닿을 수 없는 칸 = 먼 칸, 대체 = 가장 먼 도달 칸 중 (y,x) 최소 | GAME_RULES 공통 약속(경로 없음 = 거리 ∞)·CONTENT §5.3·F-013 AC-24와 일치 |
| 소환물·보스 드롭 없음(굴림도 없음) | R-024 명시와 일치 |
| 위협 부적 Id 순 | 기획 침묵(결정성 선택). 시험 없음 → W-4 |
| Search는 주인공/층이 없을 때만 NotSupported | R-025·R-029에 Search 거부 사유 없음 → 일치 |

모순되는 해석은 없다.

## 변이 확인 (전체 스위트 2352개 기준)
| 변이 | 결과 |
|---|---|
| 빛 꺼짐 피해 제거 | 6 실패 (잡힘) |
| 함정 발동 진영 검사 제거(야생도 발동) | 2 실패 (잡힘) |
| 샘터 주인공 전용 검사 제거 | 1 실패 (잡힘) |
| 수동 발견 주인공 전용 검사 제거 | 2 실패 (잡힘) |
| LightPhase / RegenPhase `Run.Ended` 검사 제거 | 각 1 실패 (잡힘) |
| 등잔 나쁜 상태 제거 삭제 | 1 실패 (잡힘) |
| 가시 최소 1 제거 | 1 실패 (잡힘) |
| 순간이동 후보에서 함정 칸 검사 제거 | 2 실패 (잡힘) |
| AddLight 500 자르기 제거 | 1 실패 (잡힘) |
| **던지기 막힘 검사 제거**(`if (!g.InBounds(p)) break;`) | **2352 통과** → W-1 |
| **사람이 선 문도 막음**(`return true;`) | **2352 통과** → W-1 |
| **회복 최소 1 제거**(`IntMath.Pct(max, pct)`) | **2352 통과** → W-2 |
| 위협 부적 Id 역순 | 2352 통과 → W-4 |
| 순간이동 부적: 닿을 수 없는 칸을 대체 분기로 | 2352 통과 → W-4 |
| ShrineListener / TrapTriggerListener / ManualDiscoveryListener의 `Run.Ended` 검사 제거 | 2352 통과 — `MovementRules.StillOn`이 리스너마다 이미 `Run.Ended`를 검사하므로 방어 코드(I-2, 조치 불필요) |

나열된 M3 AC는 모두 이름 붙은 시험이 있고, 변이시킨 AC 동작은 모두 잡혔다. 살아남은 변이는 AC가 아니라 규칙 본문(R-022 던지기 막힘, R-010 최소 1)의 분기다.

## 발견 사항

### W-1 (medium) 던지기 막힘 규칙(R-022)에 시험이 없음 — 사전 리뷰 contract-01 · correctness-1 · tests-unity-01 (같은 사항, 병합)
- 위치: `Core/Rules/Items/ItemRules.cs` `Flight`(259-273)·`BlocksFlight`(276-281); `GT/Rules/Items/ThrowTests.cs`(Door·SecretDoor 사례 없음, Wall은 시야 거부 시험에서 한 번만 씀).
- 문제: GAME_RULES R-022 "벽·숨은 비밀 문·닫힌 문에 막히면 그 바로 앞 칸"과 "사람이 선 문은 열림"을 확인하는 시험이 없다. 위 두 변이가 전체 스위트를 통과한다. 동료가 보는 칸은 파티 시야라 벽 뒤 칸도 유효한 대상이 되므로 실제 플레이에서 닿는 경로다. 구현자 해석 "첫 칸이 막히면 주인공 칸"도 시험이 없다.
- 영향: 코드는 현재 맞지만, 이후 수정(P10 저장·P11 통합)에서 막힘 처리가 깨져도 아무 시험도 실패하지 않는다.
- 수정(QA 시험으로 추가 권장): `Room(9,9)` 주인공 (1,1)에서 리본 던지기 — (a) 벽 (3,1), 대상 (4,1)(동료가 보도록 배치) → (2,1)에 떨어짐, `ItemThrown.Path == [(2,1)]`; (b) 빈 닫힌 문 (3,1) → (2,1); (c) 숨은 비밀 문 (3,1) → (2,1); (d) 문 (3,1)에 동료가 섬 → 리본은 (3,1)(문이 막지 않고 생물에서 멈춤); (e) 첫 칸 (2,1)이 벽 → 주인공 칸 (1,1), Path 빈 목록, 불티 이슬이면 주인공이 그을음 4. 각 단언이 위 변이에서 실패해야 한다.

### W-2 (medium) 자연 회복 최소 1(R-010)에 시험이 없음 — 사전 리뷰 correctness-2 · tests-unity-02 (병합)
- 위치: `Core/Rules/Survival/RegenPhase.cs:38` `Math.Max(1, IntMath.Pct(max, pct))`; `GT/Rules/Survival/RegenAndRestTests.cs`(최대 HP 20·23·39·44만 사용).
- 문제: GAME_RULES:225 `max(1, floor(최대HP × 5/100))`의 최소 1 분기가 실행되지 않는다. 변이 시 2352 통과. Lv1~2 생물은 최대 HP < 20이 흔하다(그런 생물은 영영 회복하지 않게 된다).
- 영향: 회귀를 잡지 못함. 플레이 영향 큼(약한 동료의 회복 정지).
- 수정: 최대 HP 12·HP 5 주인공(또는 동료) → 기다리기 10번 → HP 6, `HpChanged(NaturalRegen).Delta == 1`.

### W-3 (low) IC-05 LightChangedEvent 문구와 구현 차이 — 사전 리뷰 contract-02 · correctness-4 (병합)
- 위치: `Core/Rules/Survival/SurvivalRules.cs:37` `Decay`(`if (w.Light <= 0) return;`); `GT/Rules/Survival/LightGaugeTests.cs:126`; `Docs/tech/INTERFACE_CONTRACTS.md:582` "정수 시각마다·열매".
- 문제: 빛 0에서는 정수 시각에 LightChanged를 내지 않는다(값이 안 바뀌면 없음). 반면 `AddLight`는 값이 안 바뀌어도(500에서 열매) 낸다. 계약 문구는 "정수 시각마다". b6c9531 커밋 메시지도 "every whole time"이라 적는다.
- 영향: 현재 소비자(LogWriter·Automation)는 `Crossed`만 쓰므로 기능 영향 없음. 이후 Runtime HUD 작업이 IC-05를 믿으면 헷갈린다.
- 수정: 코드 유지(빛 0에서 매 턴 할당을 피함 — AD-42 정신). architect가 IC-05를 "값이 바뀐 정수 시각마다(빛 0에서는 없음)·열매(항상)"로 고치고 DECISIONS에 기록.

### W-4 (low) 구현자 결정성 해석 두 개·중복 제거에 시험이 없음 — 사전 리뷰 tests-unity-03 · correctness-3 (병합)
- 위치: `Core/Rules/Items/CharmEffects.cs:182`(위협 부적 Id 정렬), `:101`(감정 후보 `seen` 중복 제거); `ItemRules.cs:177`(닿을 수 없는 칸을 `far`에 포함); `GT/Rules/Items/CharmTests.cs:296-305`.
- 문제: 정렬 역순·`seen` 제거·닿을 수 없는 칸을 대체 분기로 보내는 변이가 모두 통과한다. `BlinkDestinationCountsUnreachableCellsAsFar`는 `p.X >= 4`만 확인해 무작위 선택과 (4,1) 고정 선택을 구분하지 못한다.
- 영향: 결정성(같은 시드 같은 플레이)이 조용히 바뀔 수 있음. 정상 동작에는 영향 없음.
- 수정: (a) Id가 위치 순서와 다른 보이는 야생 둘 → `StatusApplied(scared)` 순서 = Id 순; (b) 한 미확인 이슬이 두 칸(20 초과) + 다른 미확인 종류 → 후보 정확히 [X, Y]; (c) 순간이동 부적이 Progress 굴림을 1번 소비함(강제 굴림 잔량 또는 서로 다른 시드에서 서로 다른 벽 뒤 칸)을 단언.

### W-5 (low) 모듈 표(ARCHITECTURE §2.1)와 다른 배치 — 사전 리뷰 contract-03
- 위치: `Core/Rules/Survival/ShrineListener.cs:25`(`var g = w.Floor.Grid` — Map의 `TileGrid`를 `using` 없이 사용), `Core/Rules/Survival/FruitEffect.cs`(§2.1은 열매를 Items에 둠), `Core/Rules/Items/CharmEffects.cs:134`(TrapRules.Reveal의 비밀 문 분기 복제).
- 판단: **수용**. §2.1 표가 자기모순(열매는 Items 소유인데 빛 게이지는 Survival 소유이고 Items→Survival 의존 금지)이라 구현자의 선택이 최소 변경이다. 동작은 맞고 `CreateDefault`에 모두 등록된다. 다만 `var`로 using을 피한 것은 의존 위반을 숨기는 것이므로 표를 고쳐 정식화해야 한다. 두 비밀 문 드러냄 코드는 지금 같은 사건(TileChanged → SecretDoorRevealed)을 낸다.
- 수정: architect가 §2.1을 Survival 의존 "State, Map, Rules/Combat, Rules/Status", 열매 효과를 Survival 행으로 갱신, DECISIONS에 기록. 선택: 비밀 문 드러냄을 State/Map의 공용 internal 도우미로 옮겨 두 곳이 함께 쓰게 함(복제 표류 방지).

### W-6 (low) 시험 관례 — 사전 리뷰 tests-unity-04
- 위치: `GT/Rules/Items/CharmTests.cs:275`·`:304` `Assert.GreaterOrEqual`(CODING_CONVENTION W-03 허용 목록은 Greater/Less만), `:139` `before.EndsWith(" 이슬")`(§1.7 `StringComparison.Ordinal` 필요).
- 영향: 컴파일 문제 없음(NUnit 3.5에도 있고 Qa·PlayMode에서 이미 사용). 관례 위반만.
- 수정: `Assert.IsTrue(x >= 10, msg)`, `EndsWith(" 이슬", StringComparison.Ordinal)`. 또는 architect가 GreaterOrEqual/LessOrEqual을 허용 목록에 추가(선례 있음).

### I-1 (info) 기획 확인 요청 — 사전 리뷰 contract-04 · correctness-5 (병합, 결함 아님)
기획이 정하지 않은 점에 대한 구현자 해석. 모두 규칙 문구와 모순 없음. game-designer가 GAME_RULES 또는 DECISIONS에 확인해 두면 이후 QA·Runtime 작업이 버그로 오인하지 않는다.
- (a) 던지기 첫 칸이 막히면 주인공 칸에 떨어짐 → 불티·잠 이슬이 던진 쪽 3×3에서 깨짐(R-022 "그 바로 앞 칸").
- (b) 샘터: 파티원마다 회복 → 정화를 차례로(전원 회복 뒤 전원 정화가 아님). 최종 상태 같음, 사건 순서만 다름.
- (c) 위협 부적 Id 순(R-002 생성 순).
- (d) 빛이 0이 된 그 정수 시각도 5의 배수면 피해(R-011, F-016 AC-02는 이미 0인 경우만 다룸).
- (e) 순간이동 함정·부적 후보에 샘·마른 샘·얕은 물·풀 포함(`Tiles.IsFloorLike`). 마르지 않은 샘에 도착하면 샘터 발동(시험 `AD26_WarpOntoASpringUsesItOnce`로 고정). 순간이동 부적은 숨은 비밀 문으로 막힌 비밀 방(걸음 거리 ∞)도 고를 수 있다. 생성기는 샘 칸에 아이템·함정을 두지 않는다.

### I-2 (info) 리스너의 `Run.Ended` 검사는 방어 코드
- `ShrineListener`·`TrapTriggerListener`·`ManualDiscoveryListener`의 `w.Run.Ended` 반환은 `MovementRules.StillOn`(리스너마다 `!w.Run.Ended` 검사)이 먼저 걸러 정상 경로로는 닿지 않는다. 계약(IC-10g "리스너는 즉시 return")을 따른 것이므로 유지. 조치 불필요.

## 계약 갱신 필요 (architect)
공개 API 추가는 없음. 다음 문서 표류만 정리:
1. IC-05 `LightChangedEvent` 발행 시점: "값이 바뀐 정수 시각마다(빛 0에서는 없음)·열매(값이 같아도)" (W-3).
2. ARCHITECTURE §2.1: Rules/Survival 의존에 Map 추가, "열매 효과"를 Survival 행으로 이동(W-5). 선택: 비밀 문 드러냄 공용 도우미.
3. CODING_CONVENTION W-03: GreaterOrEqual/LessOrEqual 허용 여부 결정(W-6).
4. (기획) I-1 (a)~(e) 확인 기록.

## 결론
계약 표면·AD-35·AD-42·AD-26·AD-29·결정성이 모두 지켜졌고, 나열된 M3 AC는 모두 시험되며 AC 변이는 잡힌다. 남은 것은 AC 밖 규칙 분기(R-022 던지기 막힘, R-010 최소 1)의 시험 공백(medium)과 문서 표류(low)다. 다음 단계가 QA이므로 **APPROVED_WITH_WARNINGS**로 넘기고, QA가 W-1·W-2(가능하면 W-4) 시험을 QA 시험 폴더에 추가할 것을 요청한다.
