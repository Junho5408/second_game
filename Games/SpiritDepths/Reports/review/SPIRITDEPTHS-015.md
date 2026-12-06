# Review — SPIRITDEPTHS-015 (P13 픽셀아트·소리 데이터) — 3차(재리뷰)

- Reviewer: code-reviewer
- Base commit: dfd0485 → HEAD a2ed6fc (수정 커밋 9004738)
- **RESULT: APPROVED**

## 이력
- 1차 (9977ee8): CHANGES_REQUESTED. 필수 수정 R-01 퐁당이 IP(드퀘 슬라임 실루엣), R-02 서리토(고양이처럼 보임, 입김 없음), R-03 번쩍깃새(번개 깃 없음). 권장 수정 R-04~R-08.
- 2차 (edb0892): CHANGES_REQUESTED. R-01~R-08 모두 해결. 다만 수정 중에 샘사슴(wellfawn)을 새로 그리면서 §2.2 생김새가 깨졌다(R-09: 뿔 없음, 어깨 돔이 혹처럼 보임, 프레임 1 발굽 웅덩이 없음).
- 3차 (이 문서): R-09 해결. 새 결함 없음.

## 실행한 검증

| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-015` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 1363 passed, 0 failed |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff cd3a072 HEAD --stat` | `creatures.json`(`creature_wellfawn` 두 프레임만)과 task file만 바뀜 |
| 직접 짠 렌더 스크립트로 퐁당이·샘사슴·서리토를 12x·3x 렌더(scratchpad `rv3/big.png`·`small.png`), 눈으로 확인 | 아래 표 |

## R-09 해결 여부

| 요구 | 결과 | 근거 |
|---|---|---|
| 머리에 물줄기 뿔 | 해결 | 0-3행, 눈(`w`, 3열 5행) 바로 위 머리에 `c`/`j` 1px 물줄기 뿔이 갈라져 솟는다. 모두 외곽선이 있다. 프레임마다 `c`/`j`가 바뀌고 물방울 픽셀이 한 칸 내려가서 물이 흐르는 것처럼 보인다. 12x·3x 모두 작은 뿔 달린 아기 사슴으로 읽힌다. |
| 어깨 돔 제거 | 해결 | 7행(10-14열)이 평평한 등 외곽선이다. 혹이나 투구로 보이는 덩어리가 없다. |
| 프레임 1 발굽 웅덩이 | 해결 | 두 프레임 모두 14행에 땅에 닿은 발굽 아래 `cc` 웅덩이 2개가 있고(프레임 0: 5·11열 부근, 프레임 1: 4·11열 부근), 15행에서 외곽선으로 닫힌다. 대기 애니메이션 중 깜빡이지 않는다. |
| 주색·외곽선 | 유지 | `CONTENT14_BodyColourIsTheElementColour`(몸 주색 `b`)와 `DS30_CreaturesAreOutlinedAndAnimated` 통과. 물 계열 색이 화면을 채운다. |
| IP | 문제 없음 | 일반적인 옆모습 파란 아기 사슴. 특정 작품 생물과 닮지 않았다. |

CONTENT_SPECS §2.2 "작은 뿔이 흘러내리는 샘물 줄기로 된 아기 사슴, 발굽 자국에 물이 고임"을 만족한다. 수정 범위는 지시대로 `creature_wellfawn` 하나다(팔레트·version·스프라이트 ID와 순서는 그대로).

## 검사 도구 지적 확인

| ID | 판정 | 비고 |
|---|---|---|
| (없음) | — | 검사 도구도 지적 없음. 시험 탐침(외곽선을 열거나 몸 색을 바꾸면 해당 시험이 실패함)으로 시험이 살아 있음을 확인했다고 보고했고, 이 리뷰의 판단과 어긋나지 않는다. |

## 소견

### [INFO] 모양은 시험으로 잡히지 않음 (변경 요구 없음)
- 위치: `Games/SpiritDepths/Unity/Assets/Game/Tests/EditMode/Core/MediaData/ArtDataTests.cs`
- 뿔·돔·웅덩이 같은 생김새는 시험이 검사하지 않는다. 그림 품질은 시험으로 판정할 수 없으므로 리뷰 렌더 확인과 사용자 플레이테스트로 본다. 2차에서 이미 적은 내용이다.

### [INFO] 뿔 모양 (변경 요구 없음)
- 16×16에서 뿔 세 가닥이 작은 왕관처럼 보일 여지가 조금 있다. 그러나 물색이고 머리 위에서 갈라지므로 §2.2를 만족한다. 플레이테스트 피드백이 있으면 그때 다룬다.

## 계약 갱신 필요
- 없음 (공개 API 추가·변경 없음. 시험 도우미는 `internal`/`private`).

## 필수 수정
- 없음.
