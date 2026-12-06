# QA: SPIRITDEPTHS-011 (P09 아이템·던지기·매듭·빛·회복·샘터·함정·드롭·등잔)

**결과: PASS → COMPLETED (`qa=pass`)**. 모든 수용 기준을 통과했고 확인된 결함은 없다. 리뷰가 넘긴 W-1, W-2, W-4 시험을 추가했다. 각 시험은 해당 코드 변이에서 실패하는 것을 확인했다. 규칙 영역 독립 시험 64개 사례와 실제 층 퍼즈(일반 1개 + Sim 1개)도 추가했으며 모두 통과한다.

- 대상: 브랜치 `worktree-agent-a76dae4b3c74093eb`, 커밋 `d74f2e6`
  - 구현: `4d6d204`, `af0c6fc`, `eec525f`, `4872c2e`
  - QA 도우미: `b6c9531`
  - 리뷰: `d74f2e6` (APPROVED_WITH_WARNINGS)
- 기준 문서: GAME_RULES R-002, R-003, R-009~R-011, R-017, R-022~R-025, R-027, R-029; FEATURE_SPECS F-001, F-004~F-017, F-023; CONTENT §5, §8, §9; INTERFACE_CONTRACTS IC-05, IC-10g; DECISIONS AD-26, AD-29, AD-35, AD-42
- 프로덕션 코드는 수정하지 않았다. 새 시험(모두 `Unity/Assets/Game/Tests/EditMode/Core/Qa/`, `.meta`는 `gen_meta.py`로 생성):
  - `Qa011ReviewHandoverTests.cs`: W-1, W-2, W-4, 16 사례
  - `Qa011RuleTests.cs`: 규칙 영역 독립 시험, 64 사례
  - `Qa011FuzzTests.cs`: 퍼즈 일반 실행(12 시드 × 160 걸음, 재실행 비교)
  - `Qa011FuzzSimTests.cs`: [Sim] 200 시드 × 400 걸음. `#if !UNITY_5_3_OR_NEWER`, `[Category("Sim"), Explicit]`(AD-22)
- 기대값은 명세에서 손으로 계산했고 코드에서 읽지 않았다(예: 가시 floor(23×15/100)=3, 등잔 floor(23×50/100)=11, 직선 round 규칙).
- 시험 API는 CODING_CONVENTION W-03 허용 목록만 쓴다. `[Values]`·`GreaterOrEqual`는 쓰지 않는다.

## 검증

| 명령 | 결과 |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | **PASS 2433/2433**(QA 전 2352 + QA 81) |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` | **PASS 27/27**(이전 26 + `Qa011FuzzSimTests`), 2분 16초 |
| `dotnet test … --filter "FullyQualifiedName~Qa011"` | PASS 81/81 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-011 --role qa` | OK |
| 변이 시험(저장소 밖 스크래치 복사본, `Qa011*`만 실행) | 33개 변이 모두 잡힘(아래 표) |

## 리뷰 인계 시험 (W-1·W-2·W-4)

| 항목 | 시험 | 내용 |
|---|---|---|
| W-1 벽·숨은 비밀 문·닫힌 문 | `W1_ABlockerOnTheLineStopsTheItemOnTheCellBefore("wall"/"secret"/"door")` | Room(9,9)에서 주인공은 (1,1), 막는 칸은 (3,1), 대상은 (4,1)이다. (4,1)은 (4,3)의 동료가 본다. 결과: 착지 (2,1), `ItemThrown.Path == [(2,1)]`, `ItemPlaced(Thrown, (2,1), 1)`, 가방 −1, 시각 1.0 |
| W-1 대각선 | `W1_DiagonalLineStopsBeforeAClosedDoorAndTheDewShattersThere` | (1,1)→(5,3)의 직선은 (2,2)(3,2)(4,3)(5,3)이다(round 0.5 올림). 닫힌 문이 (3,2)에 있어 착지는 (2,2)다. 불티가 3×3 안의 주인공을 태운다 |
| W-1 생물이 선 문 | `W1_ADoorWithACreatureOnItDoesNotBlock_TheCreatureCatchesTheItem(Ally/Wild)` | 생물이 선 문 (3,1)은 막지 않는다. 착지 (3,1), Path [(2,1),(3,1)], 피해 없음 |
| W-1 첫 칸이 막힘 | `W1_FirstCellBlocks_ItemLandsOnTheHeroCell(wall/secret/door)` | Path는 빈 목록, 착지 = 주인공 칸 (1,1), `ItemPlaced(Thrown)`가 (1,1)에 생긴다 |
| W-1 첫 칸 막힘 + 불티 | `W1_FirstCellBlocks_AThrownCinderDewBurnsTheHero` | `ItemShattered(center (1,1), [hero])`, 그을음 4. (3,3)의 동료는 3×3 밖이라 그대로다. 바닥 아이템 없음 |
| W-2 | `W2_RegenIsAtLeastOne_HeroMaxHp12` | 최대 12, HP 5에서 기다리기 10번 → HP 6. HpChanged(NaturalRegen) Delta 1이 정확히 1개 |
| W-2 (동료) | `W2_RegenIsAtLeastOne_AllyMaxHp7` | HP 2 → 시각 10에 3, 시각 20에 4 |
| W-4 위협 부적 | `W4_DreadScaresInIdOrder` | Id 2·3·4가 (6,4)·(3,2)·(5,1)에 있다. (y,x) 순서도 거리 순서도 Id 순서와 다르다. `StatusApplied(scared)` 순서는 [2,3,4], 모두 8 |
| W-4 감정 중복 제거 | `W4_IdentifyCandidatesListEachUnknownKindOnce` | 가방: haste 20(칸 0), slumber(칸 1), haste 5(칸 2). 후보는 정확히 [haste, slumber](사건과 `Pending.Item` 모두) |
| W-4 순간이동 부적 균등 추첨 | `W4_BlinkDrawsUniformlyAmongUnreachableCells` | Room(9,3), 벽 열 x=3. 후보는 닿을 수 없는 18칸이다. 시드 1~12마다 착지 = `후보[Progress 복제본.NextBelow(18)]`이고, 생성기는 정확히 1번 진행한다(상태 비교). 서로 다른 착지 칸이 2개 이상 나온다 |
| W-4 (UseItem 경유) | `W4_BlinkCharmThroughUseItemLandsOnThePredictedUnreachableCell` | 예측한 칸에 Teleport로 도착 |

## 규칙 영역 독립 QA (`Qa011RuleTests`)

| 영역 | 시험 | 확인한 것 |
|---|---|---|
| 빛 단계와 0 | `Light_FromThreeToOut_DamageEveryFifthWholeTime_NoRegen` | 빛 3 → 2·1·0. 1→0에서만 Crossed다. HP −1은 시각 5·10·15·20에 생기고, 10·20의 회복은 없다. HP 16 |
| 빛 단계 경계 | `Light_BandsAndCrossingsThroughAddLight` | 0 Out, 1~100 Dim, 101~500 Normal. 500과 0에서 자른다. 값이 같아도 보고한다. Crossed가 정확하다 |
| 빛 꺼짐 사망(세션) | `Light_HastedHeroAtLightZero_DiesAtFifteen_CauseLightOut` | 신속이라 0.5마다 행동하고, 0.5에 적용한 상태 때문에 소수 시각에도 시각 사건이 있다. 피해는 정수 시각 5·10·15에만 생긴다. 15에 패배, `Run.DeathCause` 및 `RunEnded.Cause` = "빛이 꺼짐", RunEnded 1개 |
| R-002 ① 순서 | `Light_RegenRunsBeforeTheLightPhaseAtTheSameWholeTime` | 시각 10에 회복 +1 → 빛 0 → 빛 피해 −1 순서 |
| 둔화로 건너뛴 정수 시각 | `Light_And_Regen_SlowedHeroSkippingWholeTimesStillCountsEveryOne` | 기다리기 2.0씩 1→21. 빛 −20, LightChanged 20개, 회복은 10·20에서 |
| 회복 (AD-42) | `Regen_HastedHero_OnlyAtWholeMultiplesOfTen`, `Regen_FromAFractionalStartTime` | 소수 시각 방문이 있어도 회복은 10과 20에서만. 시작 0.5 → 10.5까지 회복 1번 |
| 샘터 1회 | `Shrine_DriesOnTheFirstEntryEvenAtFullHealth_ThenNeverAgain` | 모두 HP 최대여도 마른다(TileChanged 1). 다시 들어가면 아무 일 없다 |
| 샘터 경로 | `Shrine_HeroSwappingOntoTheSpringUsesIt`, `Shrine_ATravelStepOverTheSpringUsesIt` | 자리 바꾸기와 Travel 걸음도 발동한다. 시각은 이동 비용만 든다 |
| 함정 4종 × 숨김/드러남 (주인공) | `Traps_HeroTriggersEachKindHiddenOrRevealed` ×8 | 함정이 사라진다. 숨긴 함정만 `TrapRevealed(Trigger)`를 `TrapTriggered` 앞에 낸다. 효과: 가시 −3(HP 10/23, 최대 기준). 늪 둔화 4, 걸음 2.0. 경보 AlarmRaised(함정 칸), 자는 야생 → 살핌(목표 함정 칸). 순간이동은 함정 없는 floor-like 칸으로 Teleport |
| 함정 (동료) | `Traps_AllyTriggersEachKindHidden` ×4, `Traps_AllyDoesNotWalkIntoARevealedTrap` | 동료가 밟으면 효과가 동료에게 간다(가시 −3, 늪 둔화 4, 동료 다음 시각 0.5+2.0=2.5, 경보, 순간이동). 드러난 함정은 동료 AI가 피한다(F-009 AC-12 첫 문장) |
| 순간이동 후보 | `Traps_WarpNeverLandsOnATrapCell` | 숨은·드러난 함정 칸은 후보가 아니다. 후보가 없으면 제자리 |
| 가시 사망 | `Traps_SpikeKillsTheHero_NoDiscoveryRollAfterTheRunEnded` | "가시 함정" 패배. 런 종료 뒤 수동 발견 굴림 없음(강제 굴림 남음) |
| 수동 발견 | `Discovery_RollsOncePerHiddenThingInYxOrder_…` | 숨은 것마다 1번, (y,x) 순서(이 배치는 (x,y) 순서와 다르다). 드러난 함정과 거리 2는 굴리지 않는다. Roll(26,25,50) → (4,1)만 드러남, 굴림 3번 |
| 수동 발견 (자리 바꾸기·순간이동 부적) | `Discovery_AfterASwapRollsAroundTheNewCell`, `Discovery_AfterABlinkRollsAroundTheArrivalCell` | 새 칸·도착 칸 주변에서 굴린다. 순간이동 함정 쪽 AD-26은 개발 시험 `AD26_*`가 덮는다 |
| Search | `Search_CostAndYxOrder` ×3 | 2.0 × 속도 배율(신속 1.0, 둔화 4.0). (y,x) 순서: 비밀 문 (3,1) → (2,2) → (4,5). 거리 4는 숨은 채. 다시 찾으면 사건 없음 |
| 매듭 | `Knots_OnAnAlly_StatsFollowTheWornKnot`, `Knots_FullBag_SameKindSwapAndUnequipIntoAStackWithRoom` | 동료 DEF +3, 바꿔 끼면 AGI +3이고 DEF는 원래대로, 풀면 AGI도 원래대로. 주인공 능력치는 그대로. 매듭 총수가 보존된다. 가방이 가득해도 같은 종류 교체, 쌓을 자리가 있는 Unequip은 된다 |
| 이슬 마시기 | `Dew_DrunkByTheAdjacentAlly` ×7, `Dew_HasteDrinkCostsHalf`, `Dew_SlumberDrunkByTheHeroSkipsSixTurns`, `Dew_CinderOnAFireDrinkerIsResistedButConsumedAndIdentified` | 7종 모두 수치가 맞고, 식별되고, 소비된다. 신속 이슬을 마신 행동은 0.5(R-002 예). 잠 6이면 다음 명령은 시각 7. 불 속성은 그을음 면역이어도 소비·식별된다. 동료에게 먹인 신속은 주인공 비용을 바꾸지 않는다 |
| 이슬 던지기 | `Dew_ThrownAtAWildAndAnAlly` ×7 | 불티·잠만 3×3의 야생+동료에 4턴. 나머지는 영향 목록이 비고 효과도 없다. 7종 모두 식별되고 바닥에 남지 않는다 |
| 부적 | `Charm_ThrownLandsUnreadAndUnidentified` ×3, `Charm_LureReachesWildsOutOfSight` | 던진 부적은 바닥에 놓이고 미확인으로 남으며 효과가 없다. 부름은 시야 밖 야생에도 닿는다. 단련·지도·감정·순간이동·위협은 개발 시험과 W-4가 덮는다 |
| 던지기 경계 | `Throw_AtAnAdjacentVisibleWallShattersOnTheThrower` | 보이는 인접 벽 칸도 유효한 대상이다. 착지는 주인공 칸 |
| 드롭 덱 | `Drops_DeckCompositionOverManyDropsAndOneRollEach` | 300번 성공: 굴림은 정확히 1번씩, 모두 야생 칸에 Loot. 분류는 정확히 이슬 120·부적 100·열매 40·리본 20·매듭 20(덱 20바퀴). 종류는 덱 한 바퀴 오차 안. 튼튼 이슬·단련 부적·등잔은 0. 실패 굴림(11)은 아무것도 놓지 않고 덱과 생성기를 건드리지 않는다 |
| 등잔 | `Lamp_TwoLampsTwoRevivalsThenDefeat`, `Lamp_UsesTheFirstSlotHoldingALamp`, `Lamp_RevivesAtHalfOfAnOddMax_RemovesOnlyBadStatuses` | 빛 꺼짐 상태에서 5·55에 부활(HP 10), 105에 "빛이 꺼짐" 패배. 그 전에는 RunEnded 0, Result None. 첫 등잔 칸을 쓴다. 최대 23 → 11. HpChanged(Revive) → CreatureRevived → StatusRemoved(Revive) 순서. 나쁜 상태만 지우고 신속은 남아 걸음 0.5 |
| 미확인 정보 누출 | `Unidentified_TargetRulesDependOnlyOnTheCategory`, `Unidentified_ThrownCharmLogShowsOnlyTheGlyphName` | 이슬 7종, 부적 6종 각각 10개 대상과 5개 던지기 칸에 대한 거부/허용 결과가 분류 안에서 같다. 거부로 종류를 알 수 없다. 던진 미확인 부적의 로그에는 무늬 이름만 나온다 |
| 결정성 | `Determinism_ItemPlayReplaysExactly(2/11/29)` | 실제 1층에서 다음 명령 열을 두 번 실행하면 명령별 사건 종류 열과 최종 지문이 같다: 던지기, 지도·순간이동·감정·위협 부적, Search, Equip/Unequip, 신속, 이동 25번, Rest |

## 퍼즈 (`Qa011FuzzTests` / `Qa011FuzzSimTests`)

구성:
- 실제 층: `FromNewRun`, 층 1~9(보스 층 포함). 규칙은 `CreateDefault`(AI 포함).
- 무작위 명령:
  - Throw: 유효한 칸과 잘못된 칸·슬롯
  - 아이템 20종 모두의 UseItem: 무작위 대상
  - ChooseItemTarget: 후보, 후보 아닌 것, 대기 중 다른 명령
  - 그 밖: Equip/Unequip, Search, PickUp, Drop, Move, Wait, Rest, Travel, Descend
- 자극: 숨은·드러난 함정 4종(야생 밑 포함), 샘, 빛 0~11, 약한 야생, 주인공 밑 아이템(등잔 포함)

매 걸음 확인하는 불변식:
- 예외 없음
- 모든 생물 0 ≤ HP ≤ 최대. HP 0은 런 종료 때만
- 빛 0..500. 각 LightChanged의 단계·Crossed가 직전 값과 맞고, 마지막 LightChanged = `w.Light`
- 가방 ≤ 16칸, 칸마다 1..20
- 아이템 보존: 가방 + 모든 바닥 더미 + 착용 매듭은 ItemUsed, ItemShattered, CreatureRevived, Loot/Reward 수만큼만 바뀐다. 층 이동이 있으면 다시 센다
- 발동한 함정은 사라지고, 발동한 생물은 파티원이다
- ItemThrown: From = 주인공 칸, Path ≤ 5, k번째 칸의 거리 k, 착지 = 경로 끝(또는 주인공 칸)
- 깨진 이슬의 영향 대상은 3×3 안
- 대기 아이템 ⇔ AwaitingItemChoice
- 거부는 상태를 바꾸지 않는다(지문 표본)
- RunEnded는 많아야 1개, 부활은 주인공만
- 시드마다 두 번 실행해 걸음별 서명과 최종 지문이 같다(R-001)

| 실행 | 결과 |
|---|---|
| 일반 12 시드 × 160 | PASS. 1318 걸음, 던지기 102(깨짐 27), 사용 89, 함정 21(순간이동 4), 드러남 49, 부활 98, 빛 꺼짐 피해 89, 층 이동 13 |
| Sim 200 시드 × 400 | PASS, 29초. 32,988 걸음(수락 17,618), 던지기 2,382(깨짐 669), 사용 2,089, 선택 39, Equip 226, Unequip 176, Search 1,711, 함정 388(순간이동 108), 드러남 1,182, 부활 427, Loot 97, 처치 1,357, 샘터 11, 빛 꺼짐 피해 2,050, 층 이동 192. 런 종료 168개는 모두 사인이 있는 패배다("빛이 꺼짐", "가시 함정", "그을음", 생물·기술 등) |

## 변이 확인 (스크래치 복사본, `FullyQualifiedName~Qa011`)

| # | 변이 | 잡은 시험 |
|---|---|---|
| M1 | 던지기 막힘 검사 제거(`if (!g.InBounds(p)) break;`) | W1 ×8, `Throw_AtAnAdjacentVisibleWall…` |
| M2 | 사람이 선 문도 막음(`return true;`) | `W1_ADoorWithACreature…`(Ally, Wild) |
| M3 | 닫힌 문이 막지 않음 | `W1_ABlocker…("door")`, `W1_Diagonal…`, `W1_FirstCellBlocks…("door")` |
| M4 | 첫 칸이 막히면 대상 칸에 착지 | `W1_FirstCellBlocks…` ×4, `Throw_AtAnAdjacentVisibleWall…`, 퍼즈 일반 실행(착지 불변식) |
| M5 | 회복 최소 1 제거 | `W2_…HeroMaxHp12`, `W2_…AllyMaxHp7` |
| M6 / M6b | 위협 부적 Id 역순 / (y,x) 순 | `W4_DreadScaresInIdOrder` |
| M7 | 감정 후보 중복 제거 삭제 | `W4_IdentifyCandidatesListEachUnknownKindOnce` |
| M8 / M8b / M8c | 닿을 수 없는 칸을 대체 분기로 / 첫 후보 고정(굴림 없음) / 2번 추첨 | `W4_BlinkDraws…`, `W4_BlinkCharmThroughUseItem…` |
| R1 / R2 | Light / Regen 단계의 `!t.IsWhole` 검사 제거 | `Light_HastedHeroAtLightZero…`, `Regen_HastedHero…` (처음에는 살아남았다. 소수 시각 방문이 없었기 때문이다. 0.5에 상태를 적용하도록 시험을 보강한 뒤 잡힘) |
| R3 | 샘이 마르지 않음 | 샘터 시험 3개 |
| R4 | 숨은 함정 발동 시 TrapRevealed 없음 | 함정 시험 8개 |
| R5 | 수동 발견 (x,y) 순서 | `Discovery_RollsOncePerHiddenThing…` (보강 뒤. 개발 시험 F017_AC08도 잡는다) |
| R6 | 드러난 함정도 수동 발견 굴림 | `Discovery_RollsOncePerHiddenThing…` |
| R7 | Search 비용 1.0 | `Search_CostAndYxOrder` ×3 |
| R8 | 등잔: 마지막 칸 사용 | `Lamp_UsesTheFirstSlotHoldingALamp`(보강) |
| R9 | 드롭 덱을 굴림 전에 뽑음 | `Drops_DeckComposition…` |
| R10 | 불티 마시기에 shatterTurns 사용 | `Dew_DrunkByTheAdjacentAlly("dew_cinder")` |
| R11 | 던진 아이템을 모두 식별 | `Charm_Thrown…` ×3, `Unidentified_ThrownCharmLog…` |
| R12 / R13 | Equip이 옛 매듭을 잃음 / Unequip이 매듭을 잃음 | 매듭 시험 2개(R13은 퍼즈 보존 불변식도 잡음) |
| R14 | 이슬 아닌 던진 아이템이 사라짐 | 12개(퍼즈 보존 불변식 포함) |
| R15 | 빛 0에서도 주인공 회복 | 빛·등잔 시험 3개 |
| R16 | 등잔이 좋은 상태도 지움 | `Lamp_RevivesAtHalfOfAnOddMax…` |
| R17 | AddLight 500 자르기 제거 | `Light_BandsAndCrossings…`, 퍼즈(빛 범위) |
| R18 | 순간이동 후보에서 함정 검사 제거 | `Traps_WarpNeverLandsOnATrapCell` |
| R19 | 가시가 현재 HP 기준 | 가시 시험 3개(보강: HP 10/23) |
| R20 | 부름이 시야 밖 야생을 빼먹음 | `Charm_LureReachesWildsOutOfSight` |

스크래치 복사본 위치: `/tmp/claude-0/-home-user/cc7b3717-5b6d-5a7b-8a20-75785ad2e726/scratchpad/qa011/`(커밋하지 않음). 변이마다 파일을 원래대로 되돌렸고, 원본 Core와 복사본 Core의 `diff -r` 결과는 차이가 없다.

## 수용 기준별 결과

| 수용 기준 | 결과 | 근거 |
|---|---|---|
| IC-10g 표면, `LampReviver`가 hpPct를 읽음(AD-29), 설치 표시 items·survival·traps | PASS | `ItemsInstallTests`, `SurvivalInstallTests`, `TrapTests.AD23_*`, `AD29_TheLampReadsHpPctFromTheItemData`; 리뷰의 표면 대조 |
| AD-26 순간이동 함정: 원래 칸 무처리, 도착 칸 (y,x) 굴림 1번씩 | PASS | `AD26_WarpTrapRunsShrineAndManualDiscoveryOnlyAtTheArrivalCell`, `AD26_WarpOntoASpringUsesItOnce`; QA `Discovery_*` |
| F-001 AC-01(빛·가방 부분), AC-06, AC-09 | PASS | `F001_AC01_Part_*`, `F001_AC06_*`, `F001_AC09_*`; QA `Light_HastedHeroAtLightZero…`, `Lamp_*` |
| F-004 AC-10 | PASS | `F004_AC10_ResonanceKnotRaisesTheSameElementBonus` |
| F-005 AC-15(a) | PASS | `F005_AC15a_TheThirdRollIsTheDropRoll` |
| F-006 AC-13 | PASS | `F006_AC13_CleanseOnADazedAllyStartsTheDazeImmunity` |
| F-007 AC-08 | PASS | `F007_AC08_TemperBonusSurvivesEvolution` |
| F-009 AC-12 둘째 문장 | PASS | `F009_AC12_Part_AnAllyTriggersAHiddenTrap`; QA `Traps_AllyTriggersEachKindHidden` ×4 |
| F-010 AC-07·09·14 | PASS | `F013_AC16_F010_AC07_*`, `F017_AC03_F010_AC09_*`, `F017_AC02_F010_AC14_*`; QA `W4_DreadScaresInIdOrder` |
| F-011 AC-02 | PASS | `F011_AC02_KillsDropsAndItemUseOnFloorsOneAndTwoDoNotChangeFloorThree` |
| F-013 AC-03~10·12~20·23·24 | PASS | 같은 이름의 개발 시험; QA W-1, `Dew_*`, `Knots_*`, `Charm_*`, W-4 |
| F-014 AC-03~08 | PASS | `F014_AC03`~`AC08`; QA `W4_IdentifyCandidates…`, `Unidentified_*` |
| F-015 AC-07·09 | PASS | `F015_AC07_Light_*`, Sim `F015_AC07_*`(Sim PASS), `F015_AC09_*`; QA `Drops_DeckComposition…` |
| F-016 AC-01~10 | PASS | `F016_AC01`~`AC10`; QA `Light_*`, `Regen_*`, W-2 |
| F-017 AC-01~08 | PASS | `F017_AC01`~`AC08`; QA `Traps_*`, `Discovery_*`, `Search_*` |
| F-023 AC-04·05·08 | PASS | `F023_AC04_*` ×2, `F023_AC05_*`, `F023_AC08_*` |
| 029: F-023 AC-13, F-017 AC-09, F-023 AC-12 줍기 부분 | PASS | `F023_AC13_*`, `F017_AC09_*`(sparknut 2.0 / staticfluff 1.0; QA 늪 함정 주인공·동료 비용), `F023_AC12_*` ×3 |
| 리뷰 030 W-1(처리기 설치 상태에서 조건 1 우선, 자동 줍기 없음) | PASS | `F023_AC12_W1_Condition1BeatsArrivalAndNothingIsPickedUp` |
| AD-35(P09가 런 종료·사인 문장을 만들지 않음, 세션 사인) | PASS | 사인 "빛이 꺼짐"·"가시 함정"은 세션 경유로 확인, 등잔 부활 시 RunEnded 0; 리뷰 소스 대조 |

## 버그

없음. 이번 QA에서 재현 가능한 결함은 찾지 못했다.

## 기획 확인 요청 (명세가 정하지 않은 경우, 버그 아님)

리뷰 I-1 (a)~(e)에 더해 다음을 game-designer에게 넘긴다:

1. **함정 위에서 영입된 동료**(스크래치 탐침으로 확인): 야생은 함정을 발동하지 않으므로 함정 칸에 설 수 있다(R-017). 그 야생을 영입하면 함정 칸에 선 동료가 된다. R-003 "주인공이 들어가는 칸은 동료가 있던 칸이라 [함정이 없다]"는 이 경우 성립하지 않는다. 지금 동작은 이렇다: 그 동료는 발동하지 않는다(들어선 것이 아니므로). 주인공이 그 동료와 자리를 바꾸면 주인공이 함정을 발동한다. 의도인지 확인이 필요하다.
2. **층 도착 배치 후 수동 발견**: 도착 배치(Place)는 들어서기가 아니라서 입구 주변 수동 발견 굴림이 없다. 근거는 `MovementRules.PlaceArrivals`/`Place`의 주석 "No entering sequence (placement is not a step)"이고 리스너를 부르지 않는다(코드 확인). R-025는 "칸에 들어선 뒤"라고만 쓴다.
3. **순간이동 부적 도착 칸**: 부적의 Teleport도 도착 칸에서 샘터와 수동 발견을 일으킨다(`Discovery_AfterABlinkRollsAroundTheArrivalCell`). R-025 "순간이동이면 도착 칸에서"는 함정 문맥에서만 나온다. 부적에도 적용되는지 확인이 필요하다.
4. **보이는 벽 칸을 겨냥한 던지기**: R-022의 조건(시야 안, 거리 1~5)을 만족하므로 유효하다. 인접 벽이면 주인공 칸에 떨어지고, 불티·잠 이슬은 던진 쪽에서 깨진다(`Throw_AtAnAdjacentVisibleWall…`). 거부해야 하는지 확인이 필요하다.
5. **같은 종류 매듭 Equip**(스크래치 탐침으로 확인): 같은 종류를 바꿔 끼는 Equip은 수락되고 시각 1.0을 쓰지만 아무 변화가 없다(KnotChanged new == old). 거부(InvalidItemTarget)해야 하는지 확인이 필요하다.
6. **빛 1 → 0이 되는 정수 시각이 10의 배수일 때**: R-002 ① 순서(회복 → 빛)를 글자대로 따르면 주인공은 회복한 뒤 빛 피해를 받는다(`Light_RegenRunsBeforeTheLightPhaseAtTheSameWholeTime`). 리뷰 I-1(d)와 같은 맥락이다.

## 시험하지 않은 부분

- Unity 컴파일·EditMode: 이 작업에는 `unity-*` 항목이 없다. 새 시험은 W-03 허용 API만 쓰고, Sim 파일은 `#if !UNITY_5_3_OR_NEWER`로 감쌌다.
- R-028 저장/불러오기 왕복(P10 범위, 아직 `WorldJson` 복원 없음). 결정성은 같은 명령 재실행으로만 확인했다.
- 로그 문장 전체(Session·LogWriter 범위). 미확인 부적의 던지기 줄만 확인했다.
- 보스 층의 등잔·드롭 상호작용: 소환물·보스 무드롭은 개발 시험과 Sim으로만 확인했다. 퍼즈에서는 보스 층(5층)을 거치기만 한다.
