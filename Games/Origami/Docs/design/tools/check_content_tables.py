"""CONTENT_SPECS.md의 표가 balance_check.py 출력과 글자 그대로 같은지 검사한다 (ORIGAMI-040).

balance_check.py의 v3 모드(books, steps, recog, shortcut, errors, confusion, econ, boss)를 실행하고, 출력에 나온
마크다운 표(‘|’로 시작하는 줄이 이어진 덩어리)마다 CONTENT_SPECS.md 안에 똑같은 덩어리가 있는지 본다.

사용법 (저장소 루트에서):
  python3 Games/Origami/Docs/design/tools/check_content_tables.py           # 표가 모두 있으면 "OK", 아니면 빠진 표를 출력하고 종료 코드 1
  python3 Games/Origami/Docs/design/tools/check_content_tables.py --fresh   # 사람 오차 모의실험 캐시 없이 (약 5분)
"""
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent  # Docs/design/
MODES = ["books", "steps", "recog", "shortcut", "errors", "confusion", "econ", "boss"]


def blocks(text):
    out, cur = [], []
    for line in text.splitlines():
        if line.startswith("|"):
            cur.append(line)
        elif cur:
            out.append("\n".join(cur))
            cur = []
    if cur:
        out.append("\n".join(cur))
    return out


def main():
    doc = (HERE / "CONTENT_SPECS.md").read_text(encoding="utf-8")
    extra = [a for a in sys.argv[1:] if a == "--fresh"]
    missing, total, failed = [], 0, []
    for i, mode in enumerate(MODES):
        args = [sys.executable, str(HERE / "balance_check.py"), mode] + (extra if mode == "errors" else [])
        res = subprocess.run(args, capture_output=True, text=True)
        if res.returncode != 0:
            failed.append(mode)
        for b in blocks(res.stdout):
            total += 1
            if b not in doc:
                missing.append((mode, b))
    for mode in failed:
        print(f"FAIL balance_check.py {mode} 종료 코드가 0이 아님")
    for mode, b in missing:
        print(f"MISSING ({mode}):\n{b}\n")
    print(f"표 {total}개 중 문서에 있음 {total - len(missing)}개")
    if missing or failed:
        return 1
    print("OK")
    return 0


if __name__ == "__main__":
    sys.exit(main())
