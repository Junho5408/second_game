# Origami 진행 상황

> 담당: Orchestrator

## 현재 단계

## 완료

## 진행 중 / 막힘

## 2026-11-27 — 첫 플레이 가능 버전

| 작업 | 담당 | 결과 |
|---|---|---|
| ORIGAMI-001 기획 | game-designer | COMPLETED (QA 반려 1회 → 수정) |
| ORIGAMI-002 구조·인터페이스 | architect | COMPLETED |
| ORIGAMI-003 Core 규칙 | developer | COMPLETED (무작위 100만 명령 독립 모델 대조 0 불일치) |
| ORIGAMI-004 Core 화면 흐름 | developer | COMPLETED |
| ORIGAMI-005 Unity 화면 | developer | COMPLETED (CI run 45948502253: EditMode 283/283, PlayMode 21/21, Windows 빌드 성공) |
| ORIGAMI-006 키보드 전용 단축키 | architect | BACKLOG |

사용자 플레이테스트 대기: 한글 표시, 화면 배치, 실제 입력, 그래픽, 7일 완주.

## 2026-11-27 — v2 재기획 (3D 공간·캐릭터·책·자유 접기)

| 작업 | 담당 | 결과 |
|---|---|---|
| ORIGAMI-006 키보드 단축키 | architect | CANCELLED (v2로 대체) |
| ORIGAMI-007 v2 기획 | game-designer | COMPLETED — 리뷰 3회(2회 반려 후 APPROVED_WITH_WARNINGS), QA PASS, scope 3종 OK |
| ORIGAMI-008 v2 기술 설계 | architect | COMPLETED — 리뷰 APPROVED_WITH_WARNINGS, QA PASS, scope 3종 OK |
| ORIGAMI-009 Core 접기 엔진·판정 | developer | COMPLETED — 리뷰 W(독립 대조 900열 0 불일치), QA 595/595, Unity CI 46023021200 성공 |
| ORIGAMI-010 Core 공방 규칙·경제·튜토리얼 | developer | COMPLETED — 리뷰 W, QA 803/803 (7일 플레이 5종 고정값 일치) |
| ORIGAMI-015 문서 정리 | game-designer | COMPLETED |
| ORIGAMI-012 Unity 접기 테이블 | developer | COMPLETED — Unity CI 46028807396: EditMode 735/735, PlayMode 54/54, Windows 빌드 성공 (손맛 AC-19는 플레이테스트 대기) |
| ORIGAMI-011 Core 책·문구·화면 흐름 | developer | COMPLETED — 리뷰 W, QA 972/972 (키 표 143칸, 7일 키 입력 플레이) |
| ORIGAMI-013 Unity 책 화면 | developer | COMPLETED — Unity CI 46036542487: EditMode 972/972, PlayMode 90/90, 빌드 성공 |
| ORIGAMI-014 공방 통합·v1 삭제·빌드 | developer | COMPLETED — Unity CI 46041182289: EditMode 728/728, PlayMode 102 통과 + 1 미검증(OnGUI, 배치 모드), Windows 빌드 Origami-windows-build |
| ORIGAMI-016 기술 문서 후속 정리 | architect | COMPLETED — 리뷰 W, QA PASS (NaN 계약 테스트 6개 추가) |

다음 문서 정리 때 반영: W-5(매미 겹 기법 근거 표현), O-1(F-006 AC-04 시험 순서), O-2(GAME_DESIGN 규칙 범위 R-021).

### v2 첫 플레이 가능 빌드 (2026-11-27)
- 빌드: Actions run 46041182289 → artifact `Origami-windows-build`
- 사용자 플레이테스트 대기: 화면 그리기(HUD·버튼·책·대화상자), 한글 표시, 책만 보고 집 ★3·튤립 ★2 접기(F-007 AC-07), 접는 손맛(F-005 AC-19), 실제 마우스로 종이 집기
- 후속(비차단): GUI 매 프레임 할당(014 W-2), 드래그 중 종이 메시 재생성(012 W-2), C-180 문서 한 줄(014 W-3), ARCH §2 BookTexts 문구(016 W-1)
- 스튜디오 확인 필요: PlayMode 러너가 종료 코드 2를 내도 CI 단계는 성공으로 표시됨 → 지금은 QA가 결과 XML로 판정. unity.yml이 실패 테스트도 확실히 빨간불로 만드는지 점검할 것

## 2026-11-28 — 3D 에셋 교체 (사용자 요청: 맵·캐릭터가 허접함)

| 작업 | 담당 | 결과 |
|---|---|---|
| ORIGAMI-017 3D 에셋 파이프라인 | architect | COMPLETED — 리뷰 1회 반려 후 통과, Unity CI 46090446550 (PlayMode 109/110 + OnGUI 1 미검증, 빌드 성공), LFS 제거 |
| ORIGAMI-018 에셋 선정·가져오기 (CC0) | content-designer | COMPLETED — 21개, +2.1MB (전체 3.8MB), Unity CI 46093130343 가져오기 오류 0 |
| ORIGAMI-019 화면 적용·애니메이션·조명 | developer | COMPLETED — 리뷰 1회 반려(캐릭터 1.6cm) 후 통과, Unity CI 46096898759: EditMode 735/735, PlayMode 146/147 + OnGUI 1 미검증, 빌드 Origami-windows-build 34.9MB |
| ORIGAMI-020 기술 문서 정리 | architect | 대기(비차단) |

### 3D 에셋 빌드 (2026-11-28)
- 빌드: Actions run 46096898759 → artifact `Origami-windows-build`
- 사용자 플레이테스트 대기: 전체 분위기·색, 창 유리 투명도, 앉은 자세·발 뜸(약 0.2m), 문 근처 가림 처리, 걷기 발 미끄러짐 + 기존 항목(화면 그리기, 한글, 책만 보고 접기, 손맛)

## 2026-11-29 — ForgeTax 느낌으로 (1인칭·밤의 등불 공방)

사용자: "아직도 분위기·캐릭터가 허접" + 참고작 ForgeTax. 선택: 1인칭, 밤 공방. 조사: Docs/research/.

| 작업 | 담당 | 결과 |
|---|---|---|
| ORIGAMI-020 문서 정리 | architect | CANCELLED (023에 합침) |
| ORIGAMI-021 1인칭 밤 공방 기획 | game-designer | COMPLETED — 리뷰 1회 반려 후 통과, QA PASS, [Core] 81줄 불변 |
| ORIGAMI-022 렌더 시험 + CI 스크린샷 | architect | COMPLETED — CI 46225492573: PPv2 동작, 플레이어 Linear, EditMode 742/742, PlayMode 147+1 미검증, 스크린샷 아티팩트 Origami-screenshots |
| ORIGAMI-023 계약·가져오기 규칙·템플릿 재질 | architect | COMPLETED — CI 46229468211: EditMode 798/798, PlayMode 147+1 미검증, 빌드 성공 |
| ORIGAMI-024 책상 구석 에셋 | content-designer | COMPLETED — 10개 1.69MB, CI 46232730167 ArtSet 35/35, 도구 Art/Tools~ |
| ORIGAMI-025 책상 구석 시험 장면 | developer | COMPLETED — 리뷰 1회 반려 후 통과, CI 46236803971: desk 0.084·seated 0.201·종이 0.725 (strict 통과), 사용자에게 스크린샷 전달 |
| ORIGAMI-026 방 전체 에셋 | content-designer | COMPLETED — 모델 8 + 코드 조립용 질감, +4.2MB, CI 46240206344 RoomArt 57/57 |
| ORIGAMI-028 방 전체 밤 공방 | developer→architect | COMPLETED — 리뷰 3회 수정(밝기·시험) 후 통과, CI 46247282877: 플레이어 샷 8종 strict 통과, PlayMode 335+3 미검증, 빌드 성공 |
| ORIGAMI-029 월드 UI | developer | COMPLETED — CI 46251786865: PlayMode 363+2 미검증, 플레이어 샷 12종 strict 통과, HUD 동전+돈만 |
| ORIGAMI-033 기술 문서 동기화 | architect | COMPLETED — 문서=코드, 반복 소리 DecompressOnLoad → CI 46249633800 이음새 시험 Passed |
| ORIGAMI-027 1인칭 | developer | COMPLETED — CI 46240206344: PlayMode 302+3 미검증, 빌드·스크린샷 성공, 캐릭터 제거 |
| ORIGAMI-030 효과음 에셋 | content-designer | COMPLETED — 15종 28개 0.54MB, 변형 간 음량 ≤0.42dB, CI AudioSet 31+1 미검증 |
| ORIGAMI-031 소리 연결 | developer | COMPLETED — 리뷰 1회 반려(시험 준비) 후 통과, CI 46255570051: SoundBoard 22/22, PlayMode 395+2 미검증, 청취자 1개 |
| ORIGAMI-034 GUI 화면 크기 맞춤·줄바꿈 | developer | COMPLETED — CI 46255570051: GuiLayout 10/10, 가격표 인기 값 빨강 #C0301C+밑줄 |
| ORIGAMI-035 기획 문서 동기화 | game-designer | COMPLETED |
| ORIGAMI-032 옛 에셋 삭제 | content-designer | COMPLETED — Kenney·Crafter·옛 질감 21개(2.1MB) 삭제, Art 8.7→6.4MB, CI 46258216949: EditMode 798/798, PlayMode 395+2 미검증, 샷 12종 밝기 차 ≤0.0043, 빌드 성공 |
| ORIGAMI-036 기술 문서·README 최종 동기화 | architect | COMPLETED — C-191/193/194/195/197/198 = 코드 |
| ORIGAMI-037 기획 문서 마지막 정리 | game-designer | COMPLETED — 리뷰 1회 반려(앉음 닫기 버튼 없음) 후 통과 |
| ORIGAMI-038 GAME_DESIGN 책 닫기 문구 | game-designer | COMPLETED |

- ORIGAMI-035 기획 문서 동기화: COMPLETED (QA PASS, [Core] 불변). 남은 문구 정리(F-007 AC-06 "B·Esc" 표현, CONTENT §6.7 가격표 색, CODING_CONVENTION 기준 해상도, Systems README 달빛 값)는 마지막 문서 정리에서.
- 마무리(2026-11-29): 모든 작업 COMPLETED. 최종 빌드: Actions run 46258216949 → artifact `Origami-windows-build`. 보류(동작 영향 없음): ArtImportRules LegacySets 정리, CREDITS 크기 숫자, OrigamiApp 8단계 주석, 장식 종이학·창 청록 테두리(선택 연출).
- 사용자 플레이테스트 대기: 한글 표시, 화면 그리기(OnGUI 2건 CI 미검증), 손맛, 1인칭 멀미, 소리 크기·거슬림(F-014 AC-06), 책만 보고 접기, 창 비활성 시 소리.

## v3 (2026-11-30) — 규칙 개편: 12밤+보스, 할당량, 책 6권 24종+용, 스토리, 엔딩 4종

| 작업 | 담당 | 상태 |
|---|---|---|
| ORIGAMI-039 v3 기획(규칙·기능·스토리·엔딩) | game-designer | COMPLETED — QA 1회 실패(F-008 AC-05 규칙 모순 등), 041이 수정 담당 후 재리뷰·재QA 통과 |
| ORIGAMI-040 v3 콘텐츠·판정 검증·수치 | game-designer | COMPLETED — balance_check v3 전 모드 ALL PASS, 표 41/41 일치 |
| ORIGAMI-041 039↔040 대조 정리 | game-designer | COMPLETED — 리뷰 반려 1회(R1/R2), [Core] AC 전체 재계산 후 통과, 735/735 |
| ORIGAMI-042 v3 기술 문서 | architect | COMPLETED — 리뷰 1회 반려 후 APPROVED_WITH_WARNINGS, QA PASS(규칙 14개·AC 10개 추적, Core 시험 65파일 이전표), 잔여 문서 버그 → 043 |
| ORIGAMI-043 기술 문서 정정 | architect | COMPLETED — BUG-042-1..3·nit 해소, 잔여 BUG-043-1은 051 수용 기준으로 |
| ORIGAMI-044 (T3) 책 카탈로그 | developer | COMPLETED — 책 7권·B1 4작품 27쪽, 시험 +84, 리뷰 W 1(표지 문구 머리말 → DECISIONS) |
| ORIGAMI-045 (T4) 장·할당량·포화·정산·엔딩·이야기 표 | developer | COMPLETED — 가격 표 24×18 전부 대조, 시험 +105; 병합 후 dotnet 924/924 |
| ORIGAMI-046 (T5) v3 Core 전환 | developer | COMPLETED — CI 46365407776: 컴파일 OK, EditMode 1029/1029; PlayMode 255/397(§15.10 예정된 빨강: PaperStackView 6장 124, Book shim 16, 기타 2 → 051/054) — 리뷰 APPROVED_WITH_WARNINGS, QA Core PASS(AC 21개 재연, 다시 하기 6→4·9→7), dotnet 966/966; 삭제 시험 대체표 `Docs/research/2026-11-30-ORIGAMI-046-deleted-tests.md` |
| ORIGAMI-047 (T6) 보스·등불 기름·용 | developer | COMPLETED — CI 46376441262 컴파일·EditMode 1200/1200 — 리뷰 반려 2회(범위 밖 시험 파일 → 범위 확장), 4차 APPROVED, QA Core PASS |
| ORIGAMI-048 (T7) B2·B3 7작품 | developer | COMPLETED — 범위 밖 옛 시험(B3 2쪽=강아지)을 047이 고친 뒤 재리뷰·QA 통과 |
| ORIGAMI-049 (T8) B4·B5 8작품 | developer | COMPLETED — 192쌍 일치도 대조 |
| ORIGAMI-051 (T10) 책장·가격표·달력·6장 화면 | developer | COMPLETED — CI 46382134669: EditMode 1235/1235, PlayMode 413 + 2 OnGUI 미검증, 빌드 Origami-windows-build(15360106149), 플레이어 샷 전부 ok |
| ORIGAMI-050 (T9) B6 나머지·전체 카탈로그 시험 | developer | COMPLETED — 25작품·300쌍 < 0.81(최대 0.772), 가격 표 432칸 일치 |
| ORIGAMI-053 (T13) 효과음 hit·lamp_out, 책 색 | content-designer | COMPLETED — CI 46384796176: PlayMode 416 + 2 OnGUI 미검증, AudioSet 35/35, 빌드 15360059842 |
| ORIGAMI-052 (T11) 편지·영수증·결과 화면·다시 하기·기름 + shim 삭제 | developer | COMPLETED — 범위 문제로 리뷰 반려 후 해소, CI 버그 1(편지 기준점) 수정, CI 46392863716: EditMode 1228/1228, PlayMode 434 + 2 OnGUI 미검증, 빌드 15363849837 |
| ORIGAMI-056 기술 문서 동기화 | architect | COMPLETED — shim 삭제·C-340 536자·저녁 띠 /DailySheets·A3-19/A3-20 |
| ORIGAMI-054 (T12) 보스 밤 연출 | developer | COMPLETED — 범위 2회·CI 버그 1(샷 날짜 범위) 수정, CI 46405288765: EditMode 1278/1278, PlayMode 450 + 3 OnGUI 미검증, 빌드 15372221981, 보스 샷 2장·HUD 인셋 확인 |
| ORIGAMI-055 v3 전체 QA | qa-engineer | COMPLETED — 전체 런 8흐름(GOOD·TRUE·BAD-1×3·BAD-2+다시 하기), 그림자 모델 퍼즈 62,400명령, 명세 전사 32 AC, 관문 ALL PASS, 플레이 약 124분(계산값), Finish 2.9ms; CI 46414143597: EditMode 1321/1321, PlayMode 450 + 3 OnGUI 미검증, 샷 strict 통과 |
| ORIGAMI-057 기획 문서 마지막 동기화 | game-designer | COMPLETED |
| ORIGAMI-058 check_shots boss_window 예외·폴더 없음 처리 | architect | COMPLETED | BACKLOG — T5 전환 → T6∥T7∥T8∥T10 → T9·T11 → T13 → T12 → T14 QA |

- 수치(balance_check): 할당량 여유 ×3.52/×3.85/×1.92/×1.88, 보스 승률 86.8%(기름 97.3%), 플레이 약 124분(83~175).
- 다음: 042 완료 후 T3(카탈로그)∥T4(12일·할당량) → T5 스토리 → T6 보스·엔딩 → T7–T9 작품 묶음 → T10–T12 화면 → T13 콘텐츠 → T14 전체 QA·Unity CI.

- v3 마무리(2026-11-30): ORIGAMI-039~058 모두 COMPLETED. 최종 빌드: Actions run 46414143597 → artifact `Origami-windows-build`(15376519103).
- 남은 일(동작 영향 없음): BUG-055-fullrun-1·fuzz-1 문서 표현(Low), 퍼즈 시험 Unity 실행 시간(EditMode +163초) 축소 여부, ShotPoses BossDay 상수 중복(W-8), ARCHITECTURE 버전 표기(W-7), GAME_RULES R-025 보스 첫 종이 튜토리얼 아님 문장(W-3).
- 사용자 플레이테스트 필요: 2시간 체감, 보스 그림자 읽기 쉬움(F-016 AC-12), Windows 플레이어에서 Finish 속도, OnGUI 그리기 3건(CI 미검증), 이야기 분량·어조.
