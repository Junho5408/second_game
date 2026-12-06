# QA: SPIRITDEPTHS-012 (P10 보스·저장·기록)

## 2차 재시험 (2026-12-06) — 결과: PASS → AWAITING_UNITY (`qa=pass`, `unity-editmode=pending`)

- 대상: 브랜치 `worktree-agent-a25095f6858406528`, 커밋 `cbb2c0a`(리뷰 5차 APPROVED_WITH_WARNINGS). 수정 커밋 `1d9a91f`(DS-20 값 범위 표, IC-14b, `WorldDecoder` 범위 검사), `fb99f8e`(`investigateWaits` 하한만, 리뷰 R-7).
- 프로덕션 코드는 수정하지 않았다. 1차 QA 파일(`Qa012*.cs` 8개)은 `259c347` 이후 바뀌지 않았다(`git diff 259c347..HEAD -- …/Qa/Qa012*` 비어 있음).

### 1. BUG-1~3 수정 확인 — 모두 수정됨

| 결함 | 판정 | 근거 |
|---|---|---|
| BUG-SPIRITDEPTHS-012-1 (레벨 상한) | 수정됨 | `Qa012BugReproTests` Bug1 사례(레벨 2147483647·21, 불러온 뒤 `Submit`) 통과. 이제 `Corrupt` |
| BUG-SPIRITDEPTHS-012-2 (`nextCreatureId` 상한) | 수정됨 | Bug2 사례(int 최대, 증거 사례) 통과 |
| BUG-SPIRITDEPTHS-012-3 (범위 밖 값) | 수정됨 | Bug3 11개 범위 사례와 `bossPhase` 3·0 사례, `Qa012CorruptSaveTests.EveryLeaf_WrongKindOrNumber_NeverThrows` 통과 |

재현 시험 19건(`Qa012BugReproTests` 18 + `EveryLeaf_WrongKindOrNumber_NeverThrows` 1)이 **수정 없이** 모두 통과한다.

### 2. 회귀

| 명령 | 결과 |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | **PASS 2989/2989** (수정 후 2973 + 이번 QA 추가 16) |
| `dotnet test … --filter "FullyQualifiedName~Qa012"` | **PASS 103/103** (1차 87 + 새 16) |
| `dotnet test … --filter TestCategory=Sim` (전체) | **PASS 34/34**, 6분 59초 (새 Sim 시험 추가 전). 1차 `Qa012SaveFuzzSimTests` 통계는 1차와 같다 |
| `dotnet test … --filter "TestCategory=Sim&FullyQualifiedName~Qa012LegalEdge"` | **PASS 1/1** (새 Sim: 60개 시드, 램프층 60/60 통과, 생성 덱 리필 300) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-012 --role qa` | OK |

### 3. "합법 상태는 절대 거부하지 않는다"(DS-20 원칙 1) 독립 재확인 — 거부 0건

아키텍트의 `SaveRangeFuzz*`는 읽지 않고, 실제 규칙 경로로 새 범위의 끝에 닿는 상태를 만든 뒤 `GameHost.Attach(s, store).SaveNow()` → 새 `GameHost` → `ContinueRun()`으로 불러왔다. 매번 `Ok`, 같은 `SessionState`, 같은 지문(fingerprint)을 확인한다(`HostRoundTrip`). 새 파일 `Qa012LegalEdgeTests.cs`(16사례), `Qa012LegalEdgeSimTests.cs`(Sim 1사례).

| 범위 끝 | 시험 | 결과 |
|---|---|---|
| 레벨 20(상한)에서 처치 → exp 0. Lv19 exp = need−1(범위 최대) 저장 → 1점 더해 Lv20 | `Exp_AtTheLevelCapAndJustBelowNeed` | 통과 |
| 동료 경험치가 주인공 레벨에서 막힘 → exp = need(8)−1 | `Exp_AllyCappedAtTheHerosLevel` | 통과 |
| 여러 레벨이 한 번에 오르는 처치 + 진화(sparknut Lv6 → hearthtail), 배움 선택 대기마다 저장 | `Exp_MultiLevelKillWithEvolution` | 통과 |
| 영입 생물이 주인공 레벨로 합류(리본, Lv 8 → 3) | `Recruit_JoinsAtTheHerosLevel` | 통과 |
| 소환물(무덤어미 2페이즈 소환) 실제 레벨로 살아 있는 동안 매 걸음 저장 | `Summons_AtTheirRealLevel_SavedEveryStep` (시드 1·3) | 통과. 소환물 있는 저장 56·31회 |
| 가속 주인공으로 분수 시각(`now` = x.25/x.5/x.75)에서 상태·도주·재사용 대기·로그 시각, 매 걸음 저장 220걸음 | `FractionalTimes_StatusesFleeCooldowns_EveryStep` (시드 1·2) | 통과. 분수 시각 저장 127·156회, 분수 시각에 걸린 상태 105·187, 도주 중 21·1, 재사용 대기 237·397 |
| 특성 도주(staticfluff, 25 % 미만) `fleeUntil` = now+8: 도주 중·끝나는 순간·끝난 뒤 14턴 | `FleeUntil_FromTheTraitThreshold_SavedThroughout` | 통과 |
| 재사용 대기가 정확히 `now`에 끝남(저장 안 됨 → 불러온 쪽도 즉시 사용 가능, 동기 진행) | `Cooldown_EndingExactlyNow` | 통과 |
| 빛 500(최대)에서 저장, 빛 열매로 상한까지 채운 뒤 저장, 빛 0과 빛 꺼짐 피해 | `Light_AtMaxAndAtZero` | 통과 |
| 부활 램프로 되살아난 직후 저장 | `RevivalLamp_ReviveThenSave` | 통과 |
| 1~10층 모든 도착 저장(보스층 5는 `FloorTransition.Descend` + `SaveNow`), 램프층 통과(`lampFloor`), 생성 덱 리필 | `EveryFloorArrival_LoadsThroughTheHost` (시드 1·2·3) + Sim 60시드 | 통과. 램프층 3/3·60/60, 리필 각 5(합 300) |
| 실제 3층 긴 런 1500걸음(t 705), 15걸음마다 호스트 왕복 + 150걸음마다 동기 진행 5걸음 | `LongRun_RespawnsAndDeckRefills` | 통과 |

1차 퍼즈(`Qa012SaveFuzz*`: 실제 1~10층, 무덤어미·벌종게 보스전, 매 걸음 `SaveCodec` 왕복, 동기 재로드)도 이제 새 범위 검사를 거치며 모두 통과한다 — 실제 플레이에서 나온 상태가 거부된 경우는 없다.

시험 전제 조정(결함 아님): 처음 실행 때 4건이 시험 전제 때문에 실패했다 — staticfluff가 한 방에 죽음(HP 11/40으로 조정), 열매 사용 뒤 한 턴이 지나 빛 499(상한 검사로 변경), 3층 긴 런에서 재등장이 0회(아래), 부활 HP 값 가정(“HP > 0, 램프 소모”로 변경). 모두 디코더의 거부가 아니었다.

### 알려진 후속 항목 (SPIRITDEPTHS-040으로 이관 — 이 작업의 실패로 보지 않음)

- 리뷰 W-6: 손상 저장에 따라 `ContinueRun`이 오래 돌 수 있음
- 리뷰 W-7: `pending.item` 검증 없음
- 리뷰 W-8·W-10: 다시 저장할 때 카운터가 상한을 넘어 감길 수 있음
- 리뷰 W-9: 끝난 런이 불러와짐
- `perm`/`override`가 int 최대 근처일 때 넘침 위험

### 이번에 시험하지 않은 영역

- 재등장 덱(`SpawnDeck`)과 드롭 덱의 **리필 순간** 저장: 3층 긴 런(t 705)에서 재등장 0회, 스폰 덱 뽑기 6·리필 0, 드롭 분류 뽑기 1·리필 0이었다. 생성 덱(방·함정) 리필은 도착 스윕에서 확인했다. 덱 `draws = refills×size+(size−remaining)` 범위는 리필 0인 덱과 생성 덱 리필로만 실제 확인됐다.
- 혼란 면역(`dazeImmuneFrom`)이 실제로 걸린 상태의 저장: 분수 시각 퍼즈에서 0회 관측.
- Unity 측 실행(`unity-editmode`)은 CI 대기 중이다.

### 상태 결정

수용 기준 전부 통과, BUG-1~3 수정 확인, 합법 상태 거부 0건, Critical/High 결함 없음 → `qa=pass`, 작업에 `unity-editmode` 항목이 있으므로 **AWAITING_UNITY** (`unity-editmode=pending`).

---

# 1차 QA (기록, 커밋 `259c347`)

**결과: FAIL → FIX_REQUIRED (`qa=fail`)**.

- 작업 파일의 수용 기준은 모두 통과한다.
- 보스전, 저장 왕복, 이어하기 동기 진행, 기록·프로필에서는 결함을 찾지 못했다.
- 결함 3건은 모두 같은 영역에 있다. 손상·편집된 저장 파일을 디코더가 받아들이는 경우다.
  - **BUG-SPIRITDEPTHS-012-1** (Medium): 레벨 상한이 없다. `level` 2147483647인 저장은 `Ok`로 불러와지고, 첫 `Submit`에서 `OverflowException`이 난다.
  - **BUG-SPIRITDEPTHS-012-2** (Low): `nextCreatureId` 상한이 없다. Id가 음수로 넘어가고, 그 런의 다음 저장은 `Corrupt`가 된다.
  - **BUG-SPIRITDEPTHS-012-3** (Low): 음수 시각·빛 범위 밖 값 등 규칙상 불가능한 값도 `Ok`로 불러와진다.
- 이 작업의 Orchestrator 지시는 "huge sizes, NaN/negative numbers … must give Corrupt"와 "real defects → FIX_REQUIRED"였다. 그래서 FIX_REQUIRED로 둔다.
- 세 결함 모두 디코더 `Core/Save/WorldDecoder.cs`(작업 범위 안)의 범위 검사로 고칠 수 있다. 재현 시험 19건이 커밋돼 있고, 고치기 전까지 실패한다(아래). **수정 전에는 병합하지 말 것.**

## 대상과 범위

- 대상: 브랜치 `worktree-agent-a25095f6858406528`, 커밋 `f0be5de` (리뷰 3차 APPROVED_WITH_WARNINGS)
- 기준 문서:
  - 설계: FEATURE_SPECS F-001 AC-01·05·07·10, F-015 AC-08, F-018 AC-01~15, F-019 AC-01~10. GAME_RULES R-016, R-026, R-027, R-028. GAME_DESIGN 범위 밖(해금 없음)
  - 기술: IC-10h, IC-14a/b, DS-20, DS-21, AD-22, AD-30, AD-33, AD-35. CODING_CONVENTION 시험 API 허용 목록
- 프로덕션 코드는 수정하지 않았다.

### 새 시험

모두 `Unity/Assets/Game/Tests/EditMode/Core/Qa/`에 있고, `.meta`는 `gen_meta.py`로 만들었다.

| 파일 | 사례 | 내용 |
|---|---|---|
| `Qa012Fixtures.cs` | — | 기본 규칙 세트, 왕복 검사 `RoundTripProblem`, 무작위 명령 구동기 `Pick` |
| `Qa012AcceptanceTests.cs` | 9 | 기준을 그대로 옮긴 보강 시험: 규칙 인자 없는 `new GameHost(db, store)`, `LoadResult` 형식(AD-30), AC-05의 승리 수 불변(0이 아닌 승리 수), 벼락종게 한 방 처치, 소환물 리본, 승리 직후 틱, 보스전 중 선택 대기 저장 2건, 페이즈 전환과 강제 소환 사이의 저장 |
| `Qa012BossFightTests.cs` | 12 | 실제 5·10층 지도에서 끝까지 싸우는 보스전, 페이즈 경계, 보스층 도착 저장 |
| `Qa012RecordTests.cs` | 8 | 포기·패배·승리 기록을 호스트 여러 개에 걸쳐 확인, 최근 10개, 프로필 손상, 스타터 |
| `Qa012CorruptSaveTests.cs` | 36 | 손상 저장을 `GameHost`로 끝까지 처리 |
| `Qa012SaveFuzzTests.cs` | 4 | 저장 퍼즈 가벼운 실행(AD-22: 시나리오마다 시드 2개) |
| `Qa012SaveFuzzSimTests.cs` | 3 | [Sim] 저장 퍼즈. 파일 전체를 `#if !UNITY_5_3_OR_NEWER`로 감싸고 `[Category("Sim"), Explicit]` |
| `Qa012BugReproTests.cs` | 18 | BUG-1~3 재현 시험. 지금은 실패한다 |

- 시험 API는 CODING_CONVENTION 허용 목록만 쓴다. `GreaterOrEqual`·`IsInstanceOf`·`Assume`·정적 가변 필드는 쓰지 않는다.
- 같은 무작위 흐름을 비교하는 동기 진행 구간에서는 강제 굴림(`Roll`)을 쓰지 않는다. 강제 굴림은 저장되지 않는 시험 훅이기 때문이다.

## 검증

| 명령 | 결과 |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | **FAIL 19 / 2889**: 통과 2870 = QA 전 2802 + QA 68. 실패 19건은 모두 BUG-1~3 재현 시험(`Qa012BugReproTests` 18건, `EveryLeaf_WrongKindOrNumber_NeverThrows` 1건). 다른 실패는 없다 |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` | **PASS 31/31**: 이전 28 + `Qa012SaveFuzzSimTests` 3. 4분 11초 |
| `dotnet test … --filter "FullyQualifiedName~Qa012"` | 68 통과, 19 실패(위와 같은 재현 시험) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-012 --role qa` | OK |
| 변이 시험(scratch 복사본, `Qa012*` 중 재현 시험 제외) | 의미 있는 변이 17개 모두 잡힘(아래 표) |

## 수용 기준

| 기준 | 판정 | 근거 |
|---|---|---|
| 설치 표시 `boss`, IC-10h 표면 | PASS | 개발자 `BossInstallTests`. 아래 F-018 시험이 실제 규칙 세트로 보스 규칙을 돌린다 |
| `SaveInstall`: `persistence` 표시, `Persistence is RunPersistence` (AD-33) | PASS | `AD33_HostWithoutRulesArgument_InstallsPersistence`: 기준 문구 그대로 규칙 인자 없이 만들고, 표시가 한 번만 있는지도 본다 |
| 저장된 `profile.json`을 생성자·`Attach`가 읽음 (W2-06) | PASS | 개발자 `W2_06_…`. `Records_AbandonDefeatVictory_PersistAcrossHosts`의 `Attach` 단계는 파일에서 읽은 총 런 2를 확인한다 |
| `SaveCodec.Decode`가 Session의 `LoadResult`를 돌려줌 (AD-30) | PASS | `AD30_DecodeReturnsTheSessionLoadResult`(반환 형식·네임스페이스 반영 검사) |
| F-001 AC-01 (중단 저장 있음) | PASS | 개발자 `F001_AC01_Part_…`, `Starters_AllAvailableOnAFreshProfile`(스타터 3종 모두 도착 직후 저장) |
| F-001 AC-05 | PASS | `F001_AC05_DefeatKeepsNonZeroWins`: 승리 2, 스타터별 1·1이던 프로필에서 패배 후 총 런 5, 승리 2, 스타터별 승리 그대로. 사인 "흙강아지 · 기본 공격", 저장 없음, `Move(E)` → RunEnded |
| F-001 AC-07 | PASS | 개발자 시험(시험 방)에 더해, 실제 10층 지도에서 `Bellcrab_FoughtToVictory_ThroughTheHost` ×2와 `Records_…` 승리 단계 |
| F-001 AC-10 | PASS | `Records_…`: 3층 포기 뒤 1층 패배 → 최고 도달 층 3, 이후 승리 → 10 |
| F-015 AC-08 | PASS | `Moundmother_FoughtToTheEnd_ThenFloor6` ×2: 실제 전투 끝의 처치 칸 더미가 [dew_sturdy, bond_ribbon, glow_fruit] |
| F-018 AC-01 | PASS | `BossFloorArrival_ThroughTheHost_BuildsTheMapAndSaves(5)`: 호스트로 내려가 도착, 지도 전 칸, 보스 (10,7) 자는 중, 다음 행동 = 도착 + 1.0, HP 최대, 계단 없음, 아이템 없음, 동료 (10,18)·(10,17), 도착 저장이 같은 지문으로 읽힘. 10층 쌍둥이(벼락종게 (10,8))도 같은 시험 |
| F-018 AC-02 | PASS | `Phase2_AtTheSpecThresholdOnly`: 91→90에서 전환, 92→91에서는 전환 없음. 실제 전투 시험은 HP가 처음 90 이하가 되는 단계에서 전환이 정확히 1번 일어나는지 확인한다(단단함 10, burrow_call, 흙강아지 Lv5가 보스 인접 칸에 나옴) |
| F-018 AC-03 | PASS | 개발자 시험. 실제 전투(공격력 낮춘 주인공)에서는 소환 4마리까지 나오고 동시 생존은 4를 넘지 않음 |
| F-018 AC-04 | PASS | 실제 전투: 소환물이 모두 사라지고 경험치는 주인공·동료만 40. (10,4)가 내려가는 계단이 되고, 그 계단으로 6층 도착 시 저장 |
| F-018 AC-05 | PASS | 개발자 시험(보스). `F018_RibbonOnASummonIsRejected`(소환물도 NotRecruitable, 지문 불변) |
| F-018 AC-06 | PASS | 개발자 시험(둔덕어미). `F018_AC06_Bellcrab_OneHitFromFullIsVictoryWithoutPhase2`: HP 360에서 한 방에 0이면 전환 없이 승리 |
| F-018 AC-07 | PASS | 181→180 경계 시험. 실제 10층 전투에서 전환 시 속성 fire, 상태 없음(둔화 30이 지워짐), ATK 22→26, 기술 [molten_rain, ash_wave, cinder_nip] |
| F-018 AC-08, AC-10, AC-12, AC-15 | PASS | 개발자 시험 `BossTests`를 확인하고 다시 실행했다 |
| F-018 AC-09 | PASS | 실제 10층 전투 ×2. 그을음 틱으로 죽어도 승리(`Bellcrab_DiesToABurnTick_IsVictory`). 동료가 처치해도 승리(`Bellcrab_KilledByAnAlly_IsVictory`, 마지막 동료 기록) |
| F-019 AC-01 | PASS | 개발자 시험. 퍼즈에서 매 걸음 `Decode(Encode(w))`가 Ok이고 지문이 같음(아래) |
| F-019 AC-02 | PASS | 퍼즈 동기 진행: 저장 → 불러오기 뒤 같은 명령을 주면 수락 여부·상태·사건 종류·지문이 매 걸음 같다 |
| F-019 AC-03 | PASS | 승리·패배 직후 저장 없음(전투·기록 시험). 불러온 뒤에도 저장이 남는지는 `LoadThroughHost`가 모든 경우에 확인한다 |
| F-019 AC-04 | PASS | `WrongVersion` 0, 2, −1, 99999 → `Version`, 찾은 버전 보고, 월드 없음, 상태 Incompatible |
| F-019 AC-05 | PASS | `Records_…`: 저장이 지워진 뒤 새 호스트에서도 기록이 남아 있음 |
| F-019 AC-08 | PASS | `F019_AC08_LearnChoiceFromTheBossKill_SavesAndLoads`: 보스 처치 경험치로 생긴 배우기 대기. `F019_AC08_ItemChoiceWithSummonsAlive_LockStep`: 소환물 2마리가 깨어 있는 중의 아이템 대상 대기. 둘 다 같은 대기로 복원되고 이어서 동기 진행 |
| F-019 AC-09 | PASS | `Records_…`: 3층 저장 위에 새 런 → 포기(3층, 동료 clodpup, 시드 5). `Abandon_OfAMidBossFightSave_RecordsFloor5`: 보스전 중 저장을 포기하면 5층, 종·Lv·시각·동료 기록 |
| F-019 AC-10 | PASS | `UnreadableProfile_…` ×4, `CorruptSave_DeleteRecordsNothing`: 삭제해도 프로필 파일이 바이트 그대로 |
| `WorldDecoder` + 지문 왕복 | PASS | 개발자 `WorldDecoderTests`. 퍼즈 왕복 약 41,000번 |
| 설명의 W-01/W-02: 키 누락·종류 오류·hex·모르는 ID → Corrupt | PASS | `EveryMissingKey_IsCorrupt`: 저장의 모든 객체 키 194개(배열은 첫·끝 원소)를 하나씩 지움(`gameVersion` 제외, 아래 참고). `EveryLeaf…`: 종류가 틀린 값 → 모두 Corrupt |

## Orchestrator 확인 항목

1. **모든 기준에 시험이 있는가**: 위 표에 정리했다. 기준이 말하는 동작을 바꾸는 변이는 모두 잡혔다(변이 표).
2. **저장 왕복 퍼즈** (`Qa012SaveFuzzTests` / `…SimTests`):
   - 매 걸음 `Decode(Encode(w))`가 Ok이고 다시 인코딩한 지문이 같은지 본다.
   - 무작위 시점에 저장·불러오기를 한다. 절반은 `GameHost` `SaveNow` → 새 호스트 `ContinueRun`, 절반은 직접 디코드다. 그 뒤 10~49걸음을 원본과 동기로 진행한다.
   - 무작위 명령은 이동·공격·기술·아이템·던지기·집중(소환물 우선)·모드·쉬기·여행·내려가기·줍기·찾기·장착·풀어주기·선택 응답이다.
   - 시나리오 3종:
     - 실제 층 1~10: 계단으로 옮겨 층 도착 저장 포함
     - 둔덕어미전: 페이즈 2, 소환물, 집중, 처치, 6층
     - 벼락종게전: 페이즈 2, 승리
   - Sim 결과:

     | 시나리오 | 런 | 걸음(= 왕복) | 불러오기(호스트) | 동기 진행 걸음 | 내용 |
     |---|---|---|---|---|---|
     | 둔덕어미 | 60 | 17,644 | 369 (179) | 10,791 | 페이즈 2 1,297, 소환물 생존 1,208, 소환물 집중 834, 선택 대기 48, 처치 59, 내려감 116 |
     | 벼락종게 | 60 | 2,371 | 84 (페이즈 2에서 68) | 1,778 | 승리 56, 패배 4 |
     | 실제 층 | 100 | 20,951 | 575 (258) | 15,467 | 내려감 110, 패배 55 |

   - 실패 0. 페이즈 전환과 강제 `burrow_call` 사이에 저장하는 경우는 퍼즈에 잘 안 나와서 `R026_SaveBetweenPhaseChangeAndTheForcedSummon_LockStep`을 따로 만들었다.
3. **손상 저장을 호스트로 처리** (`Qa012CorruptSaveTests`):
   - 각 경우를 두 번 확인한다. 타이틀 호스트(Session null)와, 다른 런이 진행 중인 `Attach` 호스트다.
   - 확인 내용: `ContinueRun`이 예외 없음. Corrupt(버전이면 Version). 월드 없음. 메시지 있음. Session은 그대로(같은 객체, 지문 불변). 저장 파일은 바이트 그대로 남음. 프로필 불변.
   - 통과한 경우:
     - 잘린 JSON: 67개 절단점과 빈 파일
     - 버전: 정수 4종 → Version. 문자열 "1", 1.5, 2147483648, null, true, [1] → Corrupt
     - saveVersion 없음, world 없음, world가 배열 또는 빈 객체, 파일이 [] / {} / null / 공백
     - 큰 크기: width·height 10억, int 최대·최소, 층 번호 int 최대, 좌표·Id int 최대, 20만 글자 행, 10만 칸 가방. 모두 할당 없이 즉시 Corrupt
     - NaN / Infinity / −Infinity / 1e400 / 1.5 / 0.5 / 1e10
     - 모든 키 누락
     - 모든 잎 값을 다른 종류로 바꾼 경우
   - **실패**: 음수·범위 밖 정수의 상당수가 `Ok`로 불러와진다(BUG-3). 레벨 int 최대는 불러온 뒤 진행 중에 예외가 난다(BUG-1).
4. **기록·프로필** (`Qa012RecordTests`):
   - 호스트 5개를 차례로 같은 저장소에 붙였다.
   - 포기(3층, 동료) → 패배(빛이 꺼짐) → 승리(실제 10층) 기록이 모두 파일에 남는다. 최근 기록 순서는 [승리, 패배, 포기]이고 최고 도달 층은 3에서 10이 된다.
   - `winsByStarter`는 스타터 순서 3종으로 저장된다. 최근 기록 12개 중 새 것 10개가 남는다.
   - 프로필 파일이 깨지면 새 프로필로 시작하고, 다음 기록이 파일을 다시 쓴다.
   - **스타터 해금**: 설계에 해금이 없다(GAME_DESIGN 범위 밖 "영구 메타 성장(해금…)"). 그래서 새 프로필에서 세 스타터가 모두 런을 시작할 수 있는지와 승리 수 0인 세 항목이 저장되는지를 확인했다.
5. **ScenarioBuilder로 보스전 끝까지**:
   - `Moundmother_FoughtToTheEnd_ThenFloor6`, `Bellcrab_FoughtToVictory_ThroughTheHost`: 실제 `FromNewRun` 층에서 강제 굴림 없이 37~40걸음 / 19~21걸음 싸운다.
   - 벼락종게 승리는 AD-35 경로로 끝난다. 그 단계에 `BossDefeated`가 먼저, `RunEnded`가 1번만 나온다. `EndPending`은 false, `DeathCause`는 null이고, `FinalAllySpeciesIds`는 끝난 순간의 파티다.
   - 호스트는 저장을 지우고 승리를 기록한다. 이후 명령은 RunEnded로 거부된다.

## 변이 시험

scratch 복사본에서 실행했다. 재현 시험과 `EveryLeaf`는 제외했다.

| 변이 | 잡은 시험 |
|---|---|
| 페이즈 임계 `>` → `>=` | `Phase2_AtTheSpecThresholdOnly` (91→90, 181→180) |
| 처치 시 소환물 제거 생략 | 둔덕어미 전투 ×2, `F019_AC08_LearnChoice…` |
| 벼락종게 `EndInVictory` 생략 | 승리 시험 6건 |
| 보스 계단 생략 / 처치 경험치 생략 / 단단함 생략 | 둔덕어미 전투 ×2(+ AC-08) |
| 2페이즈 상태 제거 생략 | 벼락종게 전투 ×2 |
| 승리 수 / 최고 층 기록 생략 | 승리 시험, 기록 시험 |
| 포기 기록 생략 | `Records_…`, `Abandon_…` |
| `ContinueRun`이 저장을 지움 | `Premise_…`, `EveryMissingKey…` |
| 디코더: 집중 / 소환 표시 / 보스 페이즈 / 강제 기술을 복원하지 않음 | 퍼즈 4건 / 퍼즈·AC-08 / 퍼즈·AC-08·R026 / `R026_SaveBetween…` |

잡히지 않은 변이 2개는 동작이 같아지는 변이다.
- `cr.BossPhase = bossPhase` 한 줄 삭제: `CreatureInit`이 같은 값을 넣는다. 두 곳을 같이 바꾸면 잡힌다.
- `DecodeSafely` catch 축소: 실제 코덱은 예외를 내지 않는다. 개발자 `W3_*` 시험이 가짜 코덱으로 이 경로를 확인한다.

## 결함

### BUG-SPIRITDEPTHS-012-1 — 최대 레벨을 넘는 생물 레벨을 받아들임. int 최대면 불러온 뒤 첫 걸음에 예외

- 기능: F-019 불러오기, IC-14b `WorldDecoder`, IC-14a W-3("나쁜 파일이 게임을 던지게 하면 안 됨")
- 심각도: **Medium**
  - 이어하기 직후 `GameHost.Submit`이 `OverflowException`을 던진다. Runtime 루프가 깨진다.
  - 우회: 새 런을 시작하면 저장이 포기 기록과 함께 지워진다.
  - 정상 플레이로는 이런 저장이 생기지 않는다. 손상·편집된 파일에서만 생긴다.
- 전제: 이어할 수 있는 v1 저장의 생물 하나가 `"level": 2147483647`
- 재현:
  1. `Qa012CorruptSaveTests.BaseSave()`(실제 5층, 페이즈 2 둔덕어미와 소환물 2)에서 소환물의 `level`을 2147483647로 바꾼다.
  2. `new GameHost(db, store).ContinueRun()` → `Ok`
  3. `Submit(Command.Wait())`
- 기대: 불러오기가 `Failure(Corrupt)`. 레벨은 1..progression.maxLevel(20)이다. R-012가 Lv 20에서 멈추고, 야생 최대는 floors.json levelMax 11이다.
- 실제: `Ok`. 이어서 다음 예외가 난다.
  ```
  System.OverflowException: Arithmetic operation resulted in an overflow.
     at SpiritDepths.Core.Util.IntMath.FloorDiv(Int64 a, Int64 b) IntMath.cs:15
     at SpiritDepths.Core.State.StatPipeline.LevelValue(...) StatPipeline.cs:26
     … MoveUse.ResolveAttack … WildBrain.HuntTurn … TurnEngine.Advance … GameHost.Submit(Command c) GameHost.cs:168
  ```
  레벨 21과 100000도 `Ok`로 불러와진다(100000은 30걸음 동안 예외 없음).
- 증거: `Bug1_CreatureLevelAboveMaxLevel_IsCorrupt("2147483647")` → "loaded, then play threw OverflowException". `("21")` → "loaded as a resumable run". `Bug1_Evidence_LoadedRunThrowsOnTheFirstSteps` 실패. `EveryLeaf_WrongKindOrNumber_NeverThrows` → `world.creatures[4].level = 2147483647: OkThenThrew`
- 재현성: 항상(결정적)
- 고칠 곳: `WorldDecoder.ReadCreature`의 `Int(c, "level")`를 1..`db.Progression.MaxLevel` 범위로 검사한다.

### BUG-SPIRITDEPTHS-012-2 — `nextCreatureId`가 int 최대여도 받아들임. Id가 넘어가 그 런의 다음 저장을 읽을 수 없음

- 기능: F-019 AC-01·02, DS-20 `nextCreatureId`
- 심각도: **Low**. 편집된 파일에서만 생기지만, 결과는 다음 불러오기에서 런을 잃는 것이다.
- 재현:
  1. 기준 저장의 `world.nextCreatureId`를 2147483647로 바꾼다.
  2. `ContinueRun()` → `Ok`
  3. `Wait`를 반복한다. 보스가 `burrow_call`을 쓴다.
  4. 소환물 Id가 2147483647과 **−2147483648**이 된다.
  5. 그 월드를 `SaveCodec.Encode` → `Decode`하면 `Corrupt: world.creatures[5].id: creature ids must be ascending and >= 1`
- 기대: 불러오기가 Corrupt. 또는 Id 계수기가 넘어가지 않는다.
- 실제: 위와 같다. `Bug2_Evidence_WrappedIdMakesTheNextSaveUnloadable` → "ids handed out: 1,26,27,28,29,2147483647,-2147483648"
- 증거: `Bug2_CreatureIdCounterThatWouldWrap_IsCorrupt`, `Bug2_Evidence_…` 실패
- 재현성: 항상

### BUG-SPIRITDEPTHS-012-3 — 규칙이 지키는 범위 밖의 값을 받아들임(음수 시각·빛 등)

- 기능: F-019 AC-07("이어할 수 없는 저장"), IC-14b
- 심각도: **Low**. 30걸음 진행에서 예외는 없었다. 대신 규칙상 있을 수 없는 상태로 런이 이어진다. 예: 빛 −2147483648이 그대로 남고 빛 꺼짐 피해가 계속된다.
- 재현: 기준 저장에서 아래 값 하나를 바꿔 `ContinueRun()`. 값마다 근거 규칙이 있다.

  | 값 | 규칙상 범위 | 근거 |
  |---|---|---|
  | `now` −1, `timeEventsDoneAt` −1, `floor.arrivalTime` −4, `log[0].t` −1, `dazeImmuneFrom` −1, `fleeUntil` −1 | 0 이상 | 시각은 0에서 시작 (R-002) |
  | `light` −1, `light` 501 | 0..500 | 0..lightMax (R-011) |
  | `perm[0]` −1 | 0 이상 | 영구 상승은 더하기만 한다 |
  | `bag[0].count` 99 | stackMax 20 이하 | |
  | 보스의 `bossPhase` 0, 3 | 1, 2 | 보스는 1부터 시작(`Creature`), 페이즈는 2개 (R-026) |
  | `run.maxFloor` 11 | 층 수 이하 | floors.json은 10층 |

- 기대: Corrupt
- 실제: 모두 `Ok`. 전체 목록은 `EveryLeaf…`의 TestContext 출력에 있다(95건). 그중에는 `hp` 2147483647(최대 500), 덱 계수 int 최대 같은 값도 있다.
- 증거: `Bug3_ValueOutsideItsRuleRange_IsCorrupt` 11건, `Bug3_BossPhaseOutsideOneAndTwo_IsCorrupt` 2건 실패
- 재현성: 항상
- 비고: 계약(IC-14b, 리뷰 012 R-2)이 명시한 검사 목록에는 이 범위들이 없다. 이 작업의 QA 지시("negative numbers … must give Corrupt")와 F-019 AC-07의 취지에 따라 결함으로 올린다. 수정 범위를 정할 때는 다음 계약 동기화에 범위 목록을 넣는 것을 권한다.

## 결함이 아닌 관찰

- `gameVersion` 키가 없어도 불러와진다. `SaveCodec` 문서가 "gameVersion은 정보용이고 확인하지 않는다"고 정해 두었으므로 결함이 아니다. `EveryMissingKey…`가 이 동작을 명시적으로 단언한다.
- HP가 최대보다 큰 값(`hp` > max)은 BUG-3 표에 넣지 않았다. 최대 HP가 줄어드는 경로(매듭 해제 등)에서 HP를 깎는지 확인하지 않았기 때문이다. `override` 음수도 넣지 않았다. 시험 훅 값이다.
- `run.maxFloor`가 매우 크면 기록의 최고 도달 층도 그대로 커진다. `ProfileCodec`에 상한이 없지만 프로필을 초기화하지는 않는다.
- 보스층·기록 경로에서 그 밖의 결함은 찾지 못했다.

## 시험하지 않은 영역

- Unity 쪽: F-018 AC-14(보스 HP 막대·전환 연출), F-019 AC-06·07(타이틀 "이어하기"·확인 창·삭제 UI), 실제 파일 `ISaveStore`(원자적 쓰기, 쓰는 중 종료), 리뷰 W-1의 `ScreenFlow.StartRun` 처리. `unity-editmode`는 CI에서 확인할 몫이다.
- `RunPersistence.Probe`는 머리만 읽는다(리뷰 W-1, 계약대로). 본문이 깨진 v1 저장은 타이틀에서 "이어하기"로 보이고 누르면 Corrupt가 된다. UI 흐름은 확인하지 않았다.
- 무작위 구동기는 장착·풀어주기·던지기를 낮은 비율로만 섞는다. 동료 매듭과 소환물이 함께 있는 조합은 퍼즈에서 드물다.

## 상태 결정

- 수용 기준은 모두 PASS이고, Critical/High 결함은 없다.
- 이 작업에 대한 Orchestrator 지시("real defects → FIX_REQUIRED")에 따라 **FIX_REQUIRED**, `qa=fail`로 둔다.
- 수정이 끝나면 `Qa012BugReproTests` 18건과 `EveryLeaf…`가 통과해야 한다. 그다음 QA를 다시 돌리고, `unity-editmode` 항목을 위해 AWAITING_UNITY로 넘긴다.
