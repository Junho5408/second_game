# Review — SPIRITDEPTHS-044 밸런스 1차 데이터 반영 (043 변경 목록)

- Reviewer: code-reviewer
- Base: `69d3209` → HEAD `a355098` (commits `45f507b`, `a355098`)
- **Result: APPROVED_WITH_WARNINGS**

## 확인한 것
| 검사 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-044` | OK |
| `check_meta.py Games/SpiritDepths/Unity` | OK (새 파일 없음) |
| `git diff 69d3209 --stat` | Content JSON 6개(balance, floors, item_decks, items, rooms, species), 그리고 태스크 파일(status/result/notes/base_commit만 바뀜). bosses.json, guides.json은 안 바뀜 |
| diff 행 대조 | `Reports/review/SPIRITDEPTHS-043.md` '후속 작업 1'의 18행을 diff와 한 행씩 대조함. 모든 old→new가 일치하고 목록 밖 변경은 없음. sleepPct는 6~9층만 30이고 1층 70, 2~4층 60은 그대로. 2층 initialWilds 5도 그대로 |
| startBag / guarantees | startBag 순서는 bond_ribbon 1, small_glow_fruit 1, dew_sturdy 2, charm_temper 3. guarantees[0]은 bond_ribbon 2만 있음. guarantees[1]은 바뀌지 않음 |
| 스펙 대조 | CONTENT_SPECS §2 종 표(sparknut 24/5, frostbun def 5, iciclehare 26/6/5.0, bellcrab atk 36), §13.3 (regenPct 6, wakePct 10, lightDim 150), G06 150과 일치 |
| Content 시험 `--filter ContentDataLoadTests\|ContentValidatorRuleTests\|ContentLoaderTests` | Passed 290/290. ContentValidator 오류 없음, DS-8 덱 합 규칙도 통과 |
| `verify_core.sh SpiritDepths` | Failed 267 / Passed 2960 / Total 3227. 태스크 노트와 일치 |

### 실패 267건 분류 (TRX)
- 137건(+2건 직접 메시지): `load failed: Corrupt world.gen.guarantees[0].remaining: must be 0..0`. 원인은 세이브 시험 픽스처(`Tests/EditMode/Core/Save/SaveFixtures.cs`, `WorldDecoderTests.cs`)가 옛 묶음 0(dew_sturdy·charm_temper)을 그대로 쓰기 때문이다. 디코더 범위는 데이터에서 읽으므로 동작은 맞다.
- ContentData 값 고정 시험(FloorDataTests 10, SpeciesDataTests 6, ItemDeckDataTests 3, ItemDataTests 1, ProgressionDataTests 1): 메시지가 전부 "Expected <옛 값> But was <043 새 값>"이다(예: `regenPct Expected 5 But was 6`, `light=300` → `light=200`, `wilds=3` → `wilds=1`).
- 나머지(LightGauge, Gen nest 3 / Lv 범위, Qa*, Bot, 전투 수치 등): 옛 lightDim 100, 빛 300, 둥지 3, 층 Lv, 종 능력치를 시험 쪽에 하드코딩한 것.
- ContentValidator나 콘텐츠 로드 오류는 0건이다. 태스크 설명대로 예상된 파급이며 SPIRITDEPTHS-045가 고친다.

## 경고 (Warnings)

**W-1 (medium, 머지 조건)** 브랜치 전체 `verify_core` 빨강
- 위치: Core 시험 267건 (위 분류).
- 문제: 044만 머지하면 Core 시험이 빨간 상태가 된다.
- 영향: CI와 다른 태스크의 검증이 깨진다.
- 수정: 태스크에 적힌 대로 045(시험 파급)와 같은 브랜치에서 함께 머지하고, 045 완료 시 `verify_core.sh` 전부 통과를 머지 조건으로 삼을 것. 044를 단독으로 머지하지 말 것.

**W-2 (low)** 043 이전 세이브 비호환
- 위치: `item_decks.json` `guarantees[0]` 항목 수가 3에서 1로 줄었다. 세이브 디코더가 `world.gen.guarantees[0]`의 remaining 범위를 데이터에서 읽는다.
- 문제: 묶음 0에 dew_sturdy/charm_temper 잔량이 들어 있는 기존 세이브는 이제 Corrupt로 거부된다.
- 영향: 아직 릴리스 전이라 로컬/개발 세이브에만 해당한다.
- 수정: 045에서 세이브 픽스처를 갱신하고, Orchestrator가 `Docs/DECISIONS.md`에 "043 이전 세이브는 지원하지 않음(릴리스 전)"을 기록할 것.

**W-3 (info)** 문서 예시 미갱신
- 위치: `Docs/tech/DATA_STRUCTURE.md:293,296` balance 예시가 아직 `lightDim 100`, `wakePct 30`이다.
- 영향: 데이터 태스크 범위 밖이다. 043 후속 작업 3(architect)에 이미 있다.
- 수정: 계약 동기화 태스크에서 처리할 것.

**W-4 (info)** 태스크 노트의 "342/342"
- 문제: 리뷰에서 돌린 필터(ContentDataLoad·ContentValidatorRule·ContentLoader)는 290/290이 나왔다. 노트의 342는 다른 필터 조합으로 보인다.
- 영향: 결과(전부 통과)는 같아서 영향은 없다.
