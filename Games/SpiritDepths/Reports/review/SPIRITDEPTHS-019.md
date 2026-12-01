# Review: SPIRITDEPTHS-019 — P02 후속: 전사 시험 견고성(W-01~W-03)

- 결과: **APPROVED**
- 검토 범위: `git diff cf78aff` (커밋 8741dc9, 824f691)
- 근거 문서: Reports/review/SPIRITDEPTHS-004.md W-01..W-03, Docs/tech/CODING_CONVENTION §1.7, DS-0 파일 규칙

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-019` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 726/726 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `LANG=sv_SE.UTF-8 LC_ALL=sv_SE.UTF-8 dotnet test Core.Tests --no-build --filter FullyQualifiedName~ContentData` | 223/223 통과 (004 검토 시 1 실패 → 해소) |
| `grep -rlP '\xEF\xBB\xBF' Tests/EditMode/Core/ContentData/` | 일치 없음 (원시 BOM 바이트 없음) |

독립 검사자 보고: 새 문화권 시험이 구 포매터(cf78aff)에서 `agiDelta=−4`로 실패함을 확인 — 시험이 결함을 실제로 잡는다.

## 수용 기준
1. **ContentDataFormat 정수 InvariantCulture + 문화권 전환 시험 1개** — 충족.
   `I(int)`/`I(int?)` 헬퍼로 Learnset, Deck, Counts, Ints, Effects 5종, Params 모든 정수 서식 경유.
   `I(int?)`는 null → "" 로 기존 문자열 연결 동작과 동일. `DeckSum`은 int 반환(서식 없음).
   `Content4_ParamsFormatIsCultureFree`는 InvariantCulture 복제에 U+2212 음수 기호를 넣어 ICU 데이터 없이 재현하고,
   전환이 실제로 적용되었는지 자체 단언 후 `finally`에서 원래 문화권 복원.
2. **DS0 시험은 DS-0 규칙만 단언, version 첫 키 공백 무관, BOM 리터럴 이스케이프** — 충족.
   CR 단언 제거, 정규식 `^\s*\{\s*"version"\s*:\s*1\s*,` 로 구조적 검사, `'﻿'` 이스케이프,
   `text[0]` 접근 전 `Assert.IsNotEmpty` 추가(빈 파일 시 IndexOutOfRange 대신 명확한 실패).

## 체크리스트
- 아키텍처/규약: 시험 코드만 변경, Core 미변경. 범위 내.
- null/무효 상태: 빈 파일 가드 추가, nullable int 처리 명시.
- 성능: 정적 Regex 1회 생성, 문제 없음.
- 기존 기능 파손: 전체 726 통과, 출력 문자열 변화 없음(Invariant와 en-US 동일).
- 시험 충분성: 문화권 회귀 시험이 실제 데이터(`soaked.Params`)와 음수 포함 Ints 모두 확인.

## 발견 사항
없음 (차단/경고 없음).

참고(조치 불요): `ElementStatusDataTests.cs` 새 시험의 `"−"`(U+2212)는 원시 문자지만 가시 문자이고 의도가 주석에 명시되어 W-03과 같은 문제는 아님.
