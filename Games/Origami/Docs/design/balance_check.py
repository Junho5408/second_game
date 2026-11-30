#!/usr/bin/env python3
"""Origami 기획 수치 검증 스크립트 (game-designer). v2: ORIGAMI-007, v3: ORIGAMI-040.

게임 코드가 아니다. 기획 문서(GAME_RULES / FEATURE_SPECS / CONTENT_SPECS)의 수치를 다시 만들어 내는 참고용 계산기다.
CONTENT_SPECS v3의 표(작품 25종 기준 순서·책 쪽·판매가·일치도·오차·혼동·지름길·경제·보스·플레이 시간)는 이 스크립트 출력을
그대로 붙인 것이다. 모든 관문은 "PASS <이름>" / "FAIL <이름>"으로 출력하고, 하나라도 실패하면 종료 코드 1이다.

v3 (기본, 브리프 Docs/research/2026-11-30-v3-brief.md):
  python3 Games/Origami/Docs/design/balance_check.py            # v3 전부 (모의실험 캐시가 없으면 약 5분, 4코어)
  python3 Games/Origami/Docs/design/balance_check.py recog      # 25×25 일치도(격자 0.004) < 0.80, 위 N겹 필요성, 불변성, 자석 일관성
  python3 Games/Origami/Docs/design/balance_check.py shortcut   # 유료 작품 + 용: 모든 부분 순서 × 25 기준 < 0.91
  python3 Games/Origami/Docs/design/balance_check.py errors     # 사람 오차 σ 1/2/3mm: ★3@σ1 ≥ 50%, 인정@σ2 ≥ 85%
  python3 Games/Origami/Docs/design/balance_check.py confusion  # σ3에서 다른 보유 작품으로 인정 < 1%
  python3 Games/Origami/Docs/design/balance_check.py econ       # 판매가 표, 12밤·할당량·4프로필, 플레이 시간
  python3 Games/Origami/Docs/design/balance_check.py boss       # 보스 몬테카를로: 보통(중앙) 승률 80~92%
  python3 Games/Origami/Docs/design/balance_check.py steps      # 25종 기준 순서 표(CONTENT §2)
  python3 Games/Origami/Docs/design/balance_check.py books      # 책 6권 + 보스 쪽 쪽 번호(CONTENT §3)
  --fresh  사람 오차 모의실험 캐시(임시 폴더, 순서·설정 해시로 구분)를 쓰지 않고 다시 계산한다. 시드가 고정이라 결과는 같다.

v2 (보존, 기록용 — v3가 대체. 이유는 CONTENT_SPECS v3 §9.7):
  python3 Games/Origami/Docs/design/balance_check.py v2-econ | v2-recog | v2-steps | v2-errors | v2-shortcut | v2

판정(IoU)은 격자 샘플링 근사다(격자 0.004, 무게중심 정렬 후 D4 8가지). 정확값과 약 ±0.003 차이가 날 수 있다.
접기 규칙은 GAME_RULES R-007(전체 접기 = Fold3DSpike FoldPlanner, 위 N겹 접기, 접었다 펴기), 자석은 R-021을 그대로 옮겼다.
MODELS·REF의 v2 5종 순서는 바꾸지 않는다(tools/gen_parity.py가 MODELS로 PythonParityData.cs를 만든다).
"""
import itertools
import math
import random
import sys

try:
    import numpy as np
except ImportError:  # pragma: no cover
    np = None

# =============================================================== 경제 (GAME_RULES 기본 수치, CONTENT_SPECS §5)
MODELS = ["plane", "house", "tulip", "dog", "cicada"]
NAMES = dict(plane="종이비행기", house="집", tulip="튤립", dog="강아지 얼굴", cicada="매미")
BASE = dict(plane=6, house=8, tulip=12, dog=18, cicada=26)
PAGE = dict(plane=0, house=0, tulip=20, dog=50, cicada=150)
POPULAR = ["plane", "house", "tulip", "house", "dog", "tulip", "cicada"]
START, PAPER, SHEETS, DAYS = 20, 2, 5, 7
GRADE_PCT = {3: 150, 2: 100, 1: 60}
TYCOON = 600
BUYABLE = ("tulip", "dog", "cicada")


def price(m, grade, day):
    if grade == 0:
        return 0
    return BASE[m] * GRADE_PCT[grade] * (150 if POPULAR[day - 1] == m else 100) // 10000


def exp_price(m, day, probs):
    """probs[m] = {3: p, 2: p, 1: p} (나머지는 구겨진 종이 0원). probs None = 항상 ★3."""
    if probs is None:
        return price(m, 3, day)
    return sum(p * price(m, g, day) for g, p in probs[m].items())


def sim(buy_day, grade=3, log=None, probs=None, only=None, first="plane"):
    """모든 종이를 같은 등급(또는 기대 등급 probs)으로 완성, 그날 가장 비싸게 팔리는 보유 작품만 접는다.
    only = 이 작품만 접기(첫 무료 종이는 first). 페이지는 아침에 산다."""
    money, owned = START, {"plane", "house"}
    for day in range(1, DAYS + 1):
        for m, d in buy_day.items():
            if d == day:
                if money < PAGE[m]:
                    return None
                money -= PAGE[m]
                owned.add(m)
        if day > 1 and money < PAPER:
            return None
        sales = 0
        for s in range(SHEETS):
            free = day == 1 and s == 0
            if not free:
                if money < PAPER:
                    break
                money -= PAPER
            if free:
                m = first
            elif only is not None and only in owned:
                m = only
            else:
                m = max(owned, key=lambda k: (exp_price(k, day, probs), -MODELS.index(k)))
            sales += exp_price(m, day, probs) if probs is not None else price(m, grade, day)
        money += sales
        if log is not None:
            log.append((day, round(money, 1)))
    return money


def best(grade=3, probs=None):
    top = None
    for days in itertools.product([None] + list(range(1, 8)), repeat=3):
        r = sim(dict(zip(BUYABLE, days)), grade, probs=probs)
        if r is not None and (top is None or r > top[0]):
            top = (r, days)
    return top


def tulip_only_one_star():
    """N-1: 튤립만 ★1로 접는 런. 1일차 = 무료 plane ★1 + plane ★1 4장(튤립 페이지 살 돈 모으기), 2일차 아침 튤립 구입, 2~7일 튤립만 ★1."""
    probs = {m: {1: 1.0} for m in MODELS}
    return sim({"tulip": 2}, probs=probs, only="tulip")


# 책 쪽 (R-010, F-007): [0 목차][1 접기 기호] + 작품마다 [표지, 1단계 … N단계, 완성]
def book_pages():
    pages, start = 2, {}
    for m in MODELS:
        start[m] = pages
        pages += len(REF[m]) + 2
    return pages, start


def turn_page(p, total):
    p = max(0, min(total - 1, p))
    return p - p % 2


# 플레이 시간 가정 (W-4): 동작 1번(책 확인 + 끌기) 느림 15초 / 보통 10초 / 빠름 6초, 종이 1장 고정 20/15/10초(꺼내기·완성·결과),
# 하루 고정 90/60/40초(걷기·판매대·책장·잠·정산).
PLAY = {"느림": (15, 20, 90), "보통": (10, 15, 60), "빠름": (6, 10, 40)}


def play_time(plan_days):
    """최적 ★3 계획에서 접는 작품 목록으로 분 단위 시간."""
    log = []
    _plan_sheets(plan_days, log)
    out = {}
    for k, (act_s, sheet_s, day_s) in PLAY.items():
        sec = DAYS * day_s + sum(sheet_s + act_s * len(REF[m]) for m in log)
        out[k] = round(sec / 60)
    return out, log


def _plan_sheets(buy_day, log):
    money, owned = START, {"plane", "house"}
    for day in range(1, DAYS + 1):
        for m, d in buy_day.items():
            if d == day:
                money -= PAGE[m]
                owned.add(m)
        sales = 0
        for s in range(SHEETS):
            free = day == 1 and s == 0
            if not free:
                money -= PAPER
            m = "plane" if free else max(owned, key=lambda k: (price(k, 3, day), -MODELS.index(k)))
            log.append(m)
            sales += price(m, 3, day)
        money += sales


def econ():
    print("판매가 표 [★3,★2,★1 일반 | ★3,★2,★1 인기]")
    for m in MODELS:
        print(" ", m, [BASE[m] * g * p // 10000 for p in (100, 150) for g in (150, 100, 60)])
    res = {}
    for g in (3, 2, 1):
        r = best(g)
        log = []
        sim(dict(zip(BUYABLE, r[1])), g, log)
        res[g] = r
        print(f"모두 ★{g}: 최대 최종 돈 {r[0]} (책 구입일 tulip/dog/cicada = {r[1]}) 일별 {log}")
    print("책 구입 없이 모두 ★3:", sim({}, 3))
    t1 = tulip_only_one_star()
    print("튤립만 ★1 (1일 plane ★1, 2일 아침 튤립 구입):", t1, "/ 튤립 완성 수 30")
    assert res[3][0] == 967 and res[2][0] == 562 and res[1][0] == 242
    assert res[2][0] < TYCOON <= res[3][0], "재벌은 ★3 위주 플레이에서만"
    assert sim({}, 3) == 437 < TYCOON
    assert t1 == 197 and t1 > 20
    # 최단 파산: 모든 종이 실패 → 1일 끝 12, 2일 끝 2, 3일 1장 후 0, 4일 아침 파산
    m = START - 4 * PAPER
    m -= 5 * PAPER
    m -= PAPER
    assert m == 0 < PAPER
    total, start = book_pages()
    print("책:", total, "쪽, 작품 표지 쪽", start)
    assert total == 44 and start == dict(plane=2, house=10, tulip=17, dog=24, cicada=32)
    assert [turn_page(p, total) for p in (-1, 0, 17, 31, 43, 99)] == [0, 0, 16, 30, 42, 42]
    pt, sheets = play_time(dict(zip(BUYABLE, res[3][1])))
    print("플레이 시간(분, ★3 최적 계획 35장):", pt, "작품별 장수", {m: sheets.count(m) for m in MODELS})
    print("경제 검증 OK")


# =============================================================== 접기 엔진 (R-007: Fold3DSpike FoldPlanner + 위 N겹 + 접었다 펴기)
EPS = 1e-9
MIN_AREA = 1e-7
MIN_DRAG = 0.03


def _sub(a, b):
    return (a[0] - b[0], a[1] - b[1])


def _dot(a, b):
    return a[0] * b[0] + a[1] * b[1]


def _cross(a, b):
    return a[0] * b[1] - a[1] * b[0]


def _area(p):
    return 0.5 * sum(_cross(p[i], p[(i + 1) % len(p)]) for i in range(len(p)))


class Facet:
    """평평한 볼록 조각. w = 테이블 위 위치, p = 펼친 종이 위 같은 점(종이 좌표), layer = 전체 쌓임 순서(0 = 맨 아래)."""
    __slots__ = ("w", "p", "layer", "front")

    def __init__(self, w, p, layer, front):
        self.w, self.p, self.layer, self.front = list(w), list(p), layer, front

    def contains(self, q, eps=1e-6):
        n = len(self.w)
        return all(_cross(_sub(self.w[(i + 1) % n], self.w[i]), _sub(q, self.w[i])) >= -eps for i in range(n))

    def strictly(self, q, eps=1e-6):
        n = len(self.w)
        return all(_cross(_sub(self.w[(i + 1) % n], self.w[i]), _sub(q, self.w[i]))
                   / math.dist(self.w[i], self.w[(i + 1) % n]) > eps for i in range(n))

    def to_world(self, q):
        a, b, c = self.p[0], self.p[1], self.p[2]
        A, B, C = self.w[0], self.w[1], self.w[2]
        e1, e2 = _sub(b, a), _sub(c, a)
        det = _cross(e1, e2)
        d = _sub(q, a)
        s, t = _cross(d, e2) / det, _cross(e1, d) / det
        return (A[0] + s * (B[0] - A[0]) + t * (C[0] - A[0]), A[1] + s * (B[1] - A[1]) + t * (C[1] - A[1]))


SQUARE = [(-1, -1), (1, -1), (1, 1), (-1, 1)]


class State:
    """종이 상태 = 조각들 + 접은 자국(원래 종이 좌표의 선분 목록) + 접은 횟수."""

    def __init__(self, facets=None, creases=None, folds=0):
        self.f = facets if facets is not None else [Facet(SQUARE, SQUARE, 0, False)]
        self.c = creases if creases is not None else []
        self.folds = folds


class Line:
    def __init__(self, grab, drop):
        self.pt = ((grab[0] + drop[0]) / 2, (grab[1] + drop[1]) / 2)
        n = _sub(drop, grab)
        ln = math.hypot(*n)
        self.n = (n[0] / ln, n[1] / ln)

    def side(self, q):
        v = _dot(_sub(q, self.pt), self.n)
        return 0.0 if abs(v) < EPS else v

    def refl(self, q):
        s = _dot(_sub(q, self.pt), self.n)
        return (q[0] - 2 * s * self.n[0], q[1] - 2 * s * self.n[1])


class FoldError(Exception):
    pass


def _split(f, L):
    s = [L.side(q) for q in f.w]
    if not any(v < 0 for v in s):
        return None, f
    if not any(v > 0 for v in s):
        return f, None
    mw, mp, sw, sp = [], [], [], []
    n = len(f.w)
    for i in range(n):
        j = (i + 1) % n
        if s[i] <= 0:
            mw.append(f.w[i]); mp.append(f.p[i])
        if s[i] >= 0:
            sw.append(f.w[i]); sp.append(f.p[i])
        if (s[i] < 0 < s[j]) or (s[i] > 0 > s[j]):
            t = s[i] / (s[i] - s[j])
            mw.append((f.w[i][0] + (f.w[j][0] - f.w[i][0]) * t, f.w[i][1] + (f.w[j][1] - f.w[i][1]) * t))
            mp.append((f.p[i][0] + (f.p[j][0] - f.p[i][0]) * t, f.p[i][1] + (f.p[j][1] - f.p[i][1]) * t))
            sw.append(mw[-1]); sp.append(mp[-1])
    m = Facet(mw, mp, f.layer, f.front) if len(mw) >= 3 and abs(_area(mw)) > MIN_AREA else None
    st = Facet(sw, sp, f.layer, f.front) if len(sw) >= 3 and abs(_area(sw)) > MIN_AREA else None
    if m is None:
        return None, f
    if st is None:
        return f, None
    return m, st


def _overlap_len(a, b, c, d):
    u = _sub(b, a)
    lu = math.hypot(*u)
    if lu < 1e-9 or abs(_cross(u, _sub(c, a))) / lu > 1e-6 or abs(_cross(u, _sub(d, a))) / lu > 1e-6:
        return 0
    t1, t2 = _dot(_sub(c, a), u) / lu, _dot(_sub(d, a), u) / lu
    return min(lu, max(t1, t2)) - max(0, min(t1, t2))


HINGE_MIN = 0.02


def _hinged(a, b, L):
    """R-007 연결: 두 조각이 원래 종이에서 변을 HINGE_MIN(2mm) 이상 공유하고, 그 변이 이번 접는 선 위에 있지 않다."""
    na, nb = len(a.p), len(b.p)
    for i in range(na):
        if L.side(a.w[i]) == 0 and L.side(a.w[(i + 1) % na]) == 0:
            continue
        for j in range(nb):
            if _overlap_len(a.p[i], a.p[(i + 1) % na], b.p[j], b.p[(j + 1) % nb]) >= HINGE_MIN:
                return True
    return False


def _clip(poly, a, b):
    out, n = [], len(poly)
    for i in range(n):
        P, Q = poly[i], poly[(i + 1) % n]
        sp, sq = _cross(_sub(b, a), _sub(P, a)), _cross(_sub(b, a), _sub(Q, a))
        if sp >= 0:
            out.append(P)
        if (sp > 0 > sq) or (sp < 0 < sq):
            t = sp / (sp - sq)
            out.append((P[0] + (Q[0] - P[0]) * t, P[1] + (Q[1] - P[1]) * t))
    return out


def _overlap_area(a, b):
    poly = list(a.w) if _area(a.w) > 0 else list(reversed(a.w))
    bw = b.w if _area(b.w) > 0 else list(reversed(b.w))
    for i in range(len(bw)):
        poly = _clip(poly, bw[i], bw[(i + 1) % len(bw)])
        if len(poly) < 3:
            return 0
    return abs(_area(poly))


def plan(st, grab, drop, layers=0):
    """R-007 움직이는 부분 정하기. layers = 0 전체, n ≥ 1 위 n겹. 반환 (움직이는 조각, 남는 조각, 선, 일부만 접힘 여부)."""
    if math.dist(grab, drop) < MIN_DRAG:
        raise FoldError("조금 더 끌어 주세요")
    L = Line(grab, drop)
    pieces = [(i,) + _split(f, L) for i, f in enumerate(st.f)]
    grab_side = [i for i, m, s in pieces if m is not None]
    mv = set(grab_side)
    if layers:
        stack = sorted([i for i, f in enumerate(st.f) if f.contains(grab)], key=lambda i: -st.f[i].layer)
        if not stack:
            raise FoldError("잡은 곳에 종이가 없어요")
        if layers < len(stack):
            mv = {i for i in stack[:layers] if pieces[i][1] is not None}
            changed = True
            while changed:
                changed = False
                for j in grab_side:
                    if j in mv:
                        continue
                    mj = pieces[j][1]
                    for i in list(mv):
                        mi = pieces[i][1]
                        if _hinged(mi, mj, L) or (mj.layer > mi.layer and _overlap_area(mi, mj) > MIN_AREA):
                            mv.add(j)
                            changed = True
                            break
    if not mv:
        raise FoldError("접히는 부분이 없어요")
    moving, static = [], []
    for i, m, s in pieces:
        if i in mv:
            moving.append(m)
            if s is not None:
                static.append(s)
        else:
            static.append(st.f[i])
    if not static:
        raise FoldError("접는 선이 종이 밖이에요")
    return moving, static, L, len(mv) < len(grab_side)


def fold(st, grab, drop, mountain=False, layers=0):
    moving, static, L, partial = plan(st, grab, drop, layers)
    lay = [f.layer for f in moving + static]
    max_a, min_a = max(lay), min(lay)
    max_m, min_m = max(f.layer for f in moving), min(f.layer for f in moving)
    out = [Facet(f.w, f.p, f.layer, f.front) for f in static]
    if mountain and partial:
        for f in out:
            if f.layer >= min_m:
                f.layer += max_m - min_m + 1
    for f in moving:
        if not mountain:
            layer = max_a + 1 + (max_m - f.layer)
        elif partial:
            layer = min_m + (max_m - f.layer)
        else:
            layer = min_a - 1 - (f.layer - min_m)
        out.append(Facet([L.refl(q) for q in reversed(f.w)], list(reversed(f.p)), layer, not f.front))
    rank = {v: i for i, v in enumerate(sorted(set(f.layer for f in out)))}
    for f in out:
        f.layer = rank[f.layer]
    return State(out, list(st.c), st.folds + 1)


def crease(st, grab, drop, layers=0):
    """접었다 펴기: 종이 모양은 그대로, 움직였을 조각들의 접는 선 부분이 자국(원래 종이 좌표)으로 남는다."""
    moving, _, L, _ = plan(st, grab, drop, layers)
    marks = []
    for f in moving:
        n = len(f.w)
        for i in range(n):
            j = (i + 1) % n
            if L.side(f.w[i]) == 0 and L.side(f.w[j]) == 0:
                marks.append((f.p[i], f.p[j]))
    return State([Facet(f.w, f.p, f.layer, f.front) for f in st.f], list(st.c) + marks, st.folds)


def flip(st):
    xs = [q[0] for f in st.f for q in f.w]
    cx = 0.5 * (min(xs) + max(xs))
    mx = max(f.layer for f in st.f)
    return State([Facet([(2 * cx - q[0], q[1]) for q in reversed(f.w)], list(reversed(f.p)), mx - f.layer, not f.front)
                  for f in st.f], list(st.c), st.folds)


def transform(st, tf):
    """판정 불변성 검사용: 모든 조각 위치에 변환 tf를 적용(뒤집힘이면 꼭짓점 순서를 바꿔 반시계 유지)."""
    out = []
    for f in st.f:
        w = [tf(q) for q in f.w]
        p = list(f.p)
        if _area(w) < 0:
            w.reverse(); p.reverse()
        out.append(Facet(w, p, f.layer, f.front))
    return State(out, list(st.c), st.folds)


def act(st, s):
    """s = ("F", grab, drop, mountain, layers) · ("C", grab, drop, layers) · ("X",) 뒤집기."""
    k = s[0]
    if k == "F":
        return fold(st, s[1], s[2], s[3] if len(s) > 3 else False, s[4] if len(s) > 4 else 0)
    if k == "C":
        return crease(st, s[1], s[2], s[3] if len(s) > 3 else 0)
    if k == "X":
        return flip(st)
    raise ValueError(k)


def apply(steps, st=None):
    st = st or State()
    for s in steps:
        st = act(st, s)
    return st


# --------------------------------------------------------------- 자국과 기준점 (R-021)
def mark_pieces(st):
    """접은 자국을 각 조각에 잘라 테이블 위치로 옮긴 선분 (a, b, 조각)."""
    out = []
    for f in st.f:
        pp = f.p if _area(f.p) > 0 else list(reversed(f.p))
        for a, b in st.c:
            t0, t1, d, ok = 0.0, 1.0, _sub(b, a), True
            for i in range(len(pp)):
                P, Q = pp[i], pp[(i + 1) % len(pp)]
                e = _sub(Q, P)
                num, den = _cross(e, _sub(a, P)), _cross(e, d)
                if abs(den) < 1e-12:
                    if num < -1e-9:
                        ok = False
                        break
                    continue
                t = -num / den
                if den > 0:
                    t0 = max(t0, t)
                else:
                    t1 = min(t1, t)
            if ok and t1 - t0 > 1e-6:
                out.append((f.to_world((a[0] + d[0] * t0, a[1] + d[1] * t0)),
                            f.to_world((a[0] + d[0] * t1, a[1] + d[1] * t1)), f))
    return out


def visible(st, q, f):
    return not any(g is not f and g.layer > f.layer and g.strictly(q) for g in st.f)


def landmarks(st):
    """기준점 = 모든 조각 꼭짓점(시험판 자석과 같음) + 보이는 자국 점(자국 조각 끝점, 자국끼리 교차점)."""
    pts = [q for f in st.f for q in f.w]
    mp = mark_pieces(st)
    for a, b, f in mp:
        pts.extend(q for q in (a, b) if visible(st, q, f))
    for i in range(len(mp)):
        for j in range(i + 1, len(mp)):
            a, b, f = mp[i]
            c, d, g = mp[j]
            den = _cross(_sub(b, a), _sub(d, c))
            if abs(den) < 1e-9:
                continue
            t, u = _cross(_sub(c, a), _sub(d, c)) / den, _cross(_sub(c, a), _sub(b, a)) / den
            if -1e-9 <= t <= 1 + 1e-9 and -1e-9 <= u <= 1 + 1e-9:
                q = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
                if visible(st, q, f) or visible(st, q, g):
                    pts.append(q)
    res = []
    for q in pts:
        if all(math.dist(q, r) > 1e-6 for r in res):
            res.append(q)
    return res


SNAP_POINT, SNAP_LINE, SNAP_MARK, LINE_PAIR_MIN = 0.06, 0.04, 0.04, 0.2


def _refl_ab(p, a, b):
    d = _sub(b, a)
    ln = math.hypot(*d)
    d = (d[0] / ln, d[1] / ln)
    t = _dot(_sub(p, a), d)
    f = (a[0] + d[0] * t, a[1] + d[1] * t)
    return (2 * f[0] - p[0], 2 * f[1] - p[1])


def _key(q):
    """동점 처리용 좌표 키: x, 그다음 y (1e-9 단위로 반올림)."""
    return (round(q[0], 9), round(q[1], 9))


def snap(st, grab, drop):
    """R-021 놓기 자석. 반환 (놓는 점, 종류): P 기준점, L 접는 선 맞춤, M 자국 선, - 없음.
    동점 순서(리뷰 N-8, 결정적): 거리(L은 거리 합)를 1e-9로 반올림해 작은 것 → 점 좌표 x → y가 작은 것.
    L의 쌍은 두 점을 (x, y) 순으로 정렬한 (앞 점, 뒤 점)으로 비교한다."""
    lms = [q for q in landmarks(st) if math.dist(q, grab) > 1e-6]
    near = [(round(math.dist(q, drop), 9),) + _key(q) + (q,) for q in lms if math.dist(q, drop) <= SNAP_POINT]
    if near:
        return min(near)[-1], "P"
    if math.dist(grab, drop) < 1e-9:
        return drop, "-"
    L = Line(grab, drop)
    cand = [(abs(_dot(_sub(q, L.pt), L.n)), q) for q in lms]
    cand = [c for c in cand if c[0] <= SNAP_LINE]
    pairs = []
    for (da, a), (db, b) in itertools.combinations(cand, 2):
        if math.dist(a, b) >= LINE_PAIR_MIN:
            a, b = sorted((a, b), key=_key)
            pairs.append((round(da + db, 9), _key(a), _key(b), a, b))
    if pairs:
        pair = min(pairs)
        return _refl_ab(grab, pair[3], pair[4]), "L"
    marks = []
    for a, b, f in mark_pieces(st):
        ab = _sub(b, a)
        t = max(0, min(1, _dot(_sub(drop, a), ab) / _dot(ab, ab)))
        q = (a[0] + ab[0] * t, a[1] + ab[1] * t)
        d = math.dist(q, drop)
        if d <= SNAP_MARK and visible(st, q, f):
            marks.append((round(d, 9),) + _key(q) + (q,))
    if marks:
        return min(marks)[-1], "M"
    return drop, "-"


# =============================================================== 작품 기준 순서 (CONTENT_SPECS §2)
S2 = math.sqrt(2)
K = 1 - S2                       # ≈ -0.4142
X0 = 2 * math.tan(math.pi / 8)   # ≈ 0.8284
C = (-1, -1)


def _r6(p):
    return (round(p[0], 6), round(p[1], 6))


def _tip(q, side):
    """다이아몬드 기본형에서 덮개 끝 C를 '대각선 위 (-1+q, -1+q)와 옆 꼭짓점 side를 잇는 선'으로 접을 때 놓는 점."""
    return _r6(_refl_ab(C, (-1 + q, -1 + q), side))



REF = {
    "plane": [("C", (-1, 1), (1, 1)), ("F", (-1, 1), (0, 0)), ("F", (1, 1), (0, 0)),
              ("F", (-1, 0), (0, K)), ("F", (1, 0), (0, K)), ("F", (-X0, -1), (X0, -1))],
    "house": [("F", (-1, 1), (-1, -1)), ("C", (-1, 0), (1, 0)), ("C", (-1, -1), (-1, 0)),
              ("F", (-1, 0), (-0.6, -0.8)), ("F", (1, 0), (0.6, -0.8))],
    "tulip": [("F", (1, 1), C), ("F", (-1, 1), C), ("F", (1, -1), C),
              ("F", C, _tip(0.7, (0, -1)), False, 2), ("F", C, _tip(0.7, (-1, 0)), False, 2)],
    "dog": [("F", (1, 1), C), ("C", (-1, 1), (1, -1)), ("C", C, (0, 0)),
            ("F", (-1, 1), (-1.4, 0.0)), ("F", (1, -1), (0.0, -1.4)), ("F", C, (-0.5, -0.5))],
    # 매미 (수정 2차, 리뷰 R-1): 위 1겹 머리 단계 삭제. 날개 = 위 2겹(이음선 때문에 위 1겹을 골라도 같음), 머리 = 남은 바닥 2겹 전체.
    # 날개 선 = 아래 꼭짓점 (0,-1)과 대각선 자국 위 (-0.38,-0.38)을 지나는 선(q = 0.62, 손으로 맞춤). 머리 = C를 두 날개 선이 만난 점으로.
    # 옆 = 옆 꼭짓점을 두 자국(대각선·세로)이 만나는 점 (-0.5,-0.5)에 맞춰 뒤로(산접기).
    "cicada": [("F", (1, 1), C), ("F", (-1, 1), C), ("F", (1, -1), C), ("C", (-1, 0), (0, -1)), ("C", (-1, 0), (0, 0)),
               ("F", C, _tip(0.62, (0, -1)), False, 2), ("F", C, _tip(0.62, (-1, 0)), False, 2),
               ("F", C, (-0.38, -0.38)),
               ("F", (-1, 0), (-0.5, -0.5), True), ("F", (0, -1), (-0.5, -0.5), True)],
}
FOLDS = {m: sum(1 for s in REF[m] if s[0] == "F") for m in MODELS}


def describe(s):
    if s[0] == "C":
        return f"접었다 펴기 {s[1]}→{s[2]}" + (f" 위 {s[3]}겹" if len(s) > 3 and s[3] else "")
    if s[0] == "X":
        return "뒤집기"
    return (("산접기" if len(s) > 3 and s[3] else "골접기") + f" {s[1]}→{s[2]}"
            + (f" 위 {s[4]}겹" if len(s) > 4 and s[4] else " 전체"))


def line_on_paper(st, s):
    """접는 선이 현재 종이 윤곽 위에 그려지는 양 끝점."""
    L = Line(s[1], s[2])
    d = (-L.n[1], L.n[0])
    ts = []
    for f in st.f:
        w = f.w if _area(f.w) > 0 else list(reversed(f.w))
        t0, t1, ok = -10.0, 10.0, True
        for i in range(len(w)):
            P, Q = w[i], w[(i + 1) % len(w)]
            e = _sub(Q, P)
            num, den = _cross(e, _sub(L.pt, P)), _cross(e, d)
            if abs(den) < 1e-12:
                if num < -1e-9:
                    ok = False
                    break
                continue
            t = -num / den
            if den > 0:
                t0 = max(t0, t)
            else:
                t1 = min(t1, t)
        if ok and t1 > t0 + 1e-9:
            ts += [t0, t1]
    a, b = min(ts), max(ts)
    return _r6((L.pt[0] + d[0] * a, L.pt[1] + d[1] * a)), _r6((L.pt[0] + d[0] * b, L.pt[1] + d[1] * b))


def steps():
    for m in MODELS:
        st = State()
        print(f"{m} ({NAMES[m]}) 동작 {len(REF[m])} / 접기 {FOLDS[m]}")
        for i, s in enumerate(REF[m], 1):
            d2, kind = snap(st, s[1], s[2])
            mv, _, _, partial = plan(st, s[1], s[2], (s[4] if len(s) > 4 else 0) if s[0] == "F" else (s[3] if len(s) > 3 else 0))
            a, b = line_on_paper(st, s)
            print(f"  {i}. {describe(s)}  선 {a}–{b}  자석 {kind}  움직이는 조각 {len(mv)}{' (일부 겹)' if partial else ''}")
            st = act(st, s)
        print(f"  완성: 조각 {len(st.f)}, 자국 {len(st.c)}")


# =============================================================== 판정 (R-011~R-013)
R_FINE = 0.004


def grid(r):
    n = int(round(4.4 / r))
    g = (np.arange(n) - (n - 1) / 2) * r
    return np.meshgrid(g, g), g


def rmask(polys, G, shift=(0, 0)):
    (XX, YY), g = G
    r = g[1] - g[0]
    m = np.zeros(XX.shape, bool)
    for f in polys:
        f = [(q[0] - shift[0], q[1] - shift[1]) for q in f]
        if _area(f) < 0:
            f = list(reversed(f))
        xs, ys = [q[0] for q in f], [q[1] for q in f]
        i0, i1 = np.searchsorted(g, min(xs) - r), np.searchsorted(g, max(xs) + r)
        j0, j1 = np.searchsorted(g, min(ys) - r), np.searchsorted(g, max(ys) + r)
        X, Y = XX[j0:j1, i0:i1], YY[j0:j1, i0:i1]
        inside = np.ones(X.shape, bool)
        for i in range(len(f)):
            a, b = f[i], f[(i + 1) % len(f)]
            inside &= ((b[0] - a[0]) * (Y - a[1]) - (b[1] - a[1]) * (X - a[0])) >= -1e-12
        m[j0:j1, i0:i1] |= inside
    return m


def cmask(st, G):
    """윤곽(모든 조각의 합집합)을 넓이 무게중심이 원점에 오게 옮긴 격자 마스크."""
    polys = [f.w for f in st.f]
    (XX, YY), _ = G
    m0 = rmask(polys, G)
    return rmask(polys, G, (XX[m0].mean(), YY[m0].mean()))


def d4(m):
    out = []
    for k in range(4):
        r = np.rot90(m, k)
        out += [r, np.fliplr(r)]
    return out


def iou(ma, mbs):
    return max((ma & mb).sum() / (ma | mb).sum() for mb in mbs)


def judge(st, owned, refm, G):
    """R-012: (작품 또는 None, 최고 후보, 일치도). 동점은 카탈로그 순서."""
    ma = cmask(st, G)
    sc = {m: iou(ma, refm[m]) for m in owned}
    b = max(owned, key=lambda m: (sc[m], -MODELS.index(m)))
    return (b if sc[b] >= 0.85 else None), b, sc[b]


GRADE3_MIN, GRADE2_MIN, MATCH_MIN = 97, 93, 85   # GAME_RULES 기본 수치 (W-3 재조정: 95/90 → 97/93)
MARGIN = 0.02        # 문서가 기대는 판정 결과는 경계(0.85/0.93/0.97)에서 이만큼 떨어져야 한다(DECISIONS 지름길 정책, 리뷰 R-3)
GRID_ERR = 0.002     # 격자 0.004 근사 오차 여유. ★2 구간(0.93~0.97, 폭 0.04)은 가운데 0.95 ± GRID_ERR만 허용


def margin_ok(s):
    if GRADE2_MIN / 100 <= s < GRADE3_MIN / 100:
        return abs(s - 0.95) <= GRID_ERR
    return all(abs(s - b / 100) >= MARGIN for b in (GRADE3_MIN, GRADE2_MIN, MATCH_MIN))


def grade(s):
    p = math.floor(s * 100 + 1e-9)
    return 3 if p >= GRADE3_MIN else 2 if p >= GRADE2_MIN else 1 if p >= MATCH_MIN else 0


def recognition():
    G = grid(R_FINE)
    fin = {m: apply(REF[m]) for m in MODELS}
    refm = {m: d4(cmask(fin[m], G)) for m in MODELS}
    H, P, T, Dg, Ci = REF["house"], REF["plane"], REF["tulip"], REF["dog"], REF["cicada"]
    hf = [s for s in H if s[0] == "F"]
    var = lambda dy: [hf[0], ("F", (-1, 0), (-0.6, -0.8 + dy)), ("F", (1, 0), (0.6, -0.8 + dy))]
    cases = [
        # (ID, 이름, 순서, 보유, 기대 작품(None = 구겨진 종이), 기대 일치도, 허용 오차)
        ("J-02", "house 아래에서 위로(대칭)", [("F", (-1, -1), (-1, 1)), ("F", (-1, 0), (-0.6, 0.8)), ("F", (1, 0), (0.6, 0.8))], MODELS, "house", 1.0, 0.005),
        ("J-03", "plane 오른쪽 먼저, 자국 없이", [P[2], P[1], P[4], P[3], ("F", (X0, -1), (-X0, -1))], MODELS, "plane", 1.0, 0.005),
        ("J-04", "house Var(0.01)", var(0.01), MODELS, "house", 0.992, 0.006),
        ("J-05", "house Var(0.06)", var(0.06), MODELS, "house", 0.951, 0.006),
        ("J-06", "house Var(0.15)", var(0.15), MODELS, "house", 0.892, 0.006),
        ("J-07", "plane 3·4단계 놓는 점 y=-0.30", P[:3] + [("F", (-1, 0), (0, -0.3)), ("F", (1, 0), (0, -0.3)), P[5]], MODELS, None, 0.804, 0.006),
        ("J-08", "house 지붕 한쪽만", hf[:2], MODELS, None, 0.783, 0.006),
        ("J-09", "반으로 한 번", hf[:1], MODELS, None, 0.728, 0.006),
        ("J-10", "dog 귀 없이(턱만)", Dg[:3] + Dg[5:], MODELS, None, None, None),
        ("J-11", "cicada 옆 접기 없이(1~8단계)", Ci[:8], MODELS, None, None, None),
        ("J-12", "dog (plane·house만 보유)", Dg, ["plane", "house"], None, None, None),
        ("J-14", "tulip 꽃잎을 전체 겹으로", [s[:4] for s in T], MODELS, None, None, None),
        ("J-15", "cicada 1~5단계 + 6단계를 전체 겹으로 + 9·10단계(C의 모든 겹이 넘어가 7·8단계는 할 수 없다)",
         Ci[:5] + [Ci[5][:4]] + Ci[8:], MODELS, None, None, None),
        ("J-16", "house 자국 없이(접기만)", hf, MODELS, "house", 1.0, 0.005),
        ("J-17", "cicada 날개(6·7단계)를 위 1겹으로(이음선 때문에 덮개 2겹이 같이 접힘)",
         Ci[:5] + [s[:4] + (1,) for s in Ci[5:7]] + Ci[7:], MODELS, "cicada", 1.0, 0.005),
        ("J-18", "cicada 머리(8단계) 없이", Ci[:7] + Ci[8:], MODELS, None, None, None),
    ]
    for m in MODELS:
        cases.insert(0, ("J-01", f"{m} 기준 순서", REF[m], MODELS, m, 1.0, 0.005))
        cases.append(("J-13", f"{m} 기준 + 뒤집기", REF[m] + [("X",)], MODELS, m, 1.0, 0.01))
    ok = True
    for cid, name, seq, owned, exp, val, tol in cases:
        got, b, s = judge(apply(seq), owned, refm, G)
        good = got == exp and (val is None or abs(s - val) <= tol)
        good = good and margin_ok(s)  # 등급 경계에서 0.02 이상(★2 구간은 가운데) — DECISIONS 지름길 정책
        if exp is None:  # 구겨진 종이여야 한다(0.85 − 0.02 이하)
            good = good and s <= MATCH_MIN / 100 - MARGIN
        ok &= good
        res = f"{NAMES[got]} ★{grade(s)}" if got else "구겨진 종이"
        print(f"{'OK ' if good else 'BAD'} {cid} {name}: 최고 {b} {s:.3f} → {res}")
    # F-009 AC-03 / N-2: 평행이동·회전·반전 불변
    tfs = {"이동(+0.3,-0.2)": lambda q: (q[0] + 0.3, q[1] - 0.2), "90° 회전": lambda q: (-q[1], q[0]),
           "좌우 반전": lambda q: (-q[0], q[1])}
    for m in MODELS:
        vals = [iou(cmask(transform(fin[m], tf), G), refm[m]) for tf in tfs.values()]
        good = all(v >= 0.99 for v in vals)
        ok &= good
        print(f"{'OK ' if good else 'BAD'} 불변성 {m}: " + ", ".join(f"{k} {v:.3f}" for k, v in zip(tfs, vals)))
    print("작품 사이 일치도(대각선 제외 최대값은 0.75 이하 목표, 0.85 미만 필수)")
    worst = 0
    masks = {m: cmask(fin[m], G) for m in MODELS}
    for a in MODELS:
        row = [iou(masks[a], refm[b]) for b in MODELS]
        worst = max(worst, max(v for b, v in zip(MODELS, row) if b != a))
        print(" ", a.ljust(6), " ".join(f"{v:.3f}" for v in row), f" 윤곽 넓이 {masks[a].sum() * R_FINE ** 2:.3f}")
    ok &= worst <= 0.75
    # R-021: 정확한 입력이면 자석이 기준 순서를 바꾸지 않는다
    for m in MODELS:
        st, kinds, allsame = State(), [], True
        for s in REF[m]:
            d2, k = snap(st, s[1], s[2])
            L1, L2 = Line(s[1], s[2]), Line(s[1], d2)
            same = abs(abs(_dot(L1.n, L2.n)) - 1) < 1e-9 and abs(_dot(_sub(L2.pt, L1.pt), L1.n)) < 1e-5
            ok &= same
            allsame &= same
            kinds.append(k if same else k + "!")
            st = act(st, s)
        print(f"{'OK ' if allsame else 'BAD'} 자석 {m}: {' '.join(kinds)} (P 기준점, L 접는 선, M 자국 선, - 자유)")
    print("판정 검증", "OK" if ok else "실패")
    if not ok:
        sys.exit(1)


# =============================================================== 사람 오차 모의실험 (W-3)
SIGMAS = [0.005, 0.01, 0.02, 0.03]   # 축마다 표준편차: 0.5 / 1 / 2 / 3 mm
TRIALS = 100
R_MC = 0.01


def _moving_area(st, s):
    layers = (s[4] if len(s) > 4 else 0) if s[0] == "F" else (s[3] if len(s) > 3 else 0)
    try:
        return sum(abs(_area(f.w)) for f in plan(st, s[1], s[2], layers)[0])
    except (FoldError, ZeroDivisionError):
        return None


def run_human(seq, sigma, rng, retries=5):
    """사람 모델: 잡기는 정확(잡기 자석 0.16), 겹 수는 책대로. 놓는 점 = 기준 + 가우스(축마다 sigma), 그 뒤 R-021 자석.
    미리보기에서 움직이는 넓이가 의도의 2/3~3/2 밖이면 다시 놓는다(최대 retries번)."""
    st = State()
    for s in seq:
        if s[0] in "FC":
            want = _moving_area(st, s)
            for _ in range(retries + 1):
                d = (s[2][0] + rng.gauss(0, sigma), s[2][1] + rng.gauss(0, sigma))
                d2, _k = snap(st, s[1], d)
                s2 = (s[0], s[1], d2) + tuple(s[3:])
                got = _moving_area(st, s2)
                if got is not None and want and 2 / 3 <= got / want <= 1.5:
                    break
            s = s2
        try:
            st = act(st, s)
        except (FoldError, ZeroDivisionError):
            return None
    return st


def _mc_task(args):
    m, sigma = args
    G = grid(R_MC)
    fin = {k: d4(cmask(apply(REF[k]), G)) for k in MODELS}
    rng = random.Random(f"origami-{m}-{sigma}")
    cnt = {3: 0, 2: 0, 1: 0, 0: 0}
    vals = []
    for _ in range(TRIALS):
        st = run_human(REF[m], sigma, rng)
        if st is None:
            cnt[0] += 1
            vals.append(0.0)
            continue
        got, b, s = judge(st, MODELS, fin, G)
        g = grade(s) if got == m else 0
        cnt[g] += 1
        vals.append(s if got == m else 0.0)
    return m, sigma, cnt, vals


def errors():
    from multiprocessing import Pool
    tasks = [(m, s) for s in SIGMAS for m in MODELS]
    with Pool(4) as p:
        res = p.map(_mc_task, tasks)
    table = {(m, s): (cnt, sorted(v)[len(v) // 2]) for m, s, cnt, v in res}
    raw = {(m, s): v for m, s, _, v in res}
    print(f"사람 오차 모의실험 (작품·σ마다 {TRIALS}회, 시드 'origami-<id>-<σ>'): ★3% / ★2 이상% / 인정% / 중앙값")
    for s in SIGMAS:
        row = []
        for m in MODELS:
            cnt, med = table[(m, s)]
            n = sum(cnt.values())
            row.append(f"{m} {100 * cnt[3] // n}/{100 * (cnt[3] + cnt[2]) // n}/{100 * (n - cnt[0]) // n}/{med:.2f}")
        print(f"  σ={s * 100:.1f}mm  " + "  ".join(row))
    for s in SIGMAS:
        probs = {}
        for m in MODELS:
            cnt, _ = table[(m, s)]
            n = sum(cnt.values())
            probs[m] = {g: cnt[g] / n for g in (3, 2, 1)}
        r = best(probs=probs)
        print(f"  기대 최종 돈 σ={s * 100:.1f}mm: {r[0]:.0f} (구입일 {r[1]})")
    print("  등급 기준 후보별 ★3% (σ=1/2/3mm): 기준 = (★3 최소, ★2 최소, ★1 최소)")
    for th in ((95, 90, 85), (97, 93, 85), (98, 94, 85)):
        cells = []
        for m in MODELS:
            cells.append(m + " " + "/".join(str(sum(1 for v in raw[(m, s)] if math.floor(v * 100 + 1e-9) >= th[0]))
                                            for s in SIGMAS[1:]))
        print(f"    {th}: " + "  ".join(cells))
    return table


# =============================================================== 지름길 탐색 (W-1)
R_SEARCH = 0.03
SEARCH_DEPTH = dict(plane=4, house=2, tulip=4, dog=3, cicada=4)
BEAM = 25
GRID_PTS = [(x * 0.25, y * 0.25) for x in range(-6, 7) for y in range(-6, 7)]
_SG = None
_MT = None


def _fmask(st):
    (XX, YY), g = _SG
    m = rmask([f.w for f in st.f], _SG)
    ys, xs = np.nonzero(m)
    if len(ys) == 0 or m[0].any() or m[-1].any() or m[:, 0].any() or m[:, -1].any():
        return None
    n = len(g)
    cy, cx = int(round(ys.mean() - (n - 1) / 2)), int(round(xs.mean() - (n - 1) / 2))
    return np.roll(np.roll(m, -cy, 0), -cx, 1)


def _cand_points(st):
    out = []
    for f in st.f:
        n = len(f.w)
        for i in range(n):
            mid = ((f.w[i][0] + f.w[(i + 1) % n][0]) / 2, (f.w[i][1] + f.w[(i + 1) % n][1]) / 2)
            for q in (f.w[i], mid):
                if all(math.dist(q, r) > 1e-6 for r in out):
                    out.append(q)
    return out


def _sc_init(mt):
    global _SG, _MT
    _SG = grid(R_SEARCH)
    _MT = mt


def _expand(args):
    st, path, sel = args
    V = _cand_points(st)
    drops = V + [g for g in GRID_PTS if all(math.dist(g, v) > 1e-6 for v in V)]
    out = []
    for gp in V:
        for d in drops:
            if math.dist(gp, d) < MIN_DRAG:
                continue
            for lay in ((0, 1, 2) if sel else (0,)):
                try:
                    ns = fold(st, gp, d, False, lay)
                except (FoldError, ZeroDivisionError):
                    continue
                m = _fmask(ns)
                if m is not None:
                    out.append((iou(m, _MT), hash(m.tobytes()), ns, path + [(gp, d, lay)]))
    return out


def beam(target, depth, sel=False):
    """빔 탐색: 매 단계 잡기 = 조각 꼭짓점·변 가운데, 놓기 = 그 점들 + 0.25 격자(-1.5~1.5), 전체(또는 sel이면 위 1·2겹도) 골접기.
    목표 윤곽과의 일치도 상위 BEAM개만 다음 단계로. 증명이 아니라 '이 범위에서 못 찾음'을 기록한다."""
    from multiprocessing import Pool
    global _SG
    _SG = grid(R_SEARCH)
    mt = d4(_fmask(target))
    frontier, seen, best_per_depth = [(0, State(), [])], set(), []
    with Pool(4, initializer=_sc_init, initargs=(mt,)) as p:
        for _ in range(depth):
            cand = []
            for lst in p.imap(_expand, [(st, path, sel) for _, st, path in frontier]):
                for sc, k, ns, path in lst:
                    if k not in seen:
                        seen.add(k)
                        cand.append((sc, ns, path))
            cand.sort(key=lambda c: -c[0])
            frontier = cand[:BEAM]
            best_per_depth.append(frontier[0])
    return best_per_depth


OLD_GLIDER = [("F", (-1, 1), (0, 0)), ("F", (1, 1), (0, 0)), ("F", (0, 1), (0, 0)), ("F", (-0.5, 0.5), (0, 0)),
              ("F", (0.5, 0.5), (0, 0)), ("F", (-0.3, -1), (0.3, -1))]


SHORTCUT_MAX = GRADE2_MIN / 100 - MARGIN   # 0.91: 유료 작품은 책보다 적은 접기로 이 값 이상이면 실패(★2 경계 0.93 − 여유 0.02)
TECH_DEPTH = dict(tulip=5)                  # 기법 필요성: 전체 겹만으로 책 접기 수만큼 탐색


def subsequences():
    """리뷰 R-2: 각 책 순서에서 접기를 1개 이상 뺀 모든 부분 순서(남은 동작 순서 유지)를 정확히 다시 잰다.
    접었다 펴기는 모양을 바꾸지 않으므로 그대로 둔다(빼도 같은 상태). 무효가 되는 순서(잡을 곳 없음 등)는 건너뛴다.
    각 부분 순서의 상태를 5종 기준 모두와 비교한다: 그 작품보다 접기 수가 적은데 유료 작품 m과 0.91 이상이면 실패."""
    G = grid(R_FINE)
    refm = {m: d4(cmask(apply(REF[m]), G)) for m in MODELS}
    ok, found = True, {m: [] for m in MODELS}
    for src in MODELS:
        seq = REF[src]
        fidx = [i for i, s in enumerate(seq) if s[0] == "F"]
        n_valid = n_all = 0
        for k in range(1, len(fidx) + 1):
            for drop in itertools.combinations(fidx, k):
                n_all += 1
                sub = [s for i, s in enumerate(seq) if i not in drop]
                try:
                    st = apply(sub)
                except (FoldError, ZeroDivisionError):
                    continue
                if st.folds == 0:
                    continue
                n_valid += 1
                ma = cmask(st, G)
                for m in MODELS:
                    if st.folds >= FOLDS[m]:
                        continue
                    found[m].append((iou(ma, refm[m]), src, [d + 1 for d in drop], st.folds))
        print(f"  {src}: 부분 순서 {n_all}개 중 유효 {n_valid}개 검사")
    for m in MODELS:
        top3 = sorted(found[m], key=lambda r: -r[0])[:3]
        v = top3[0][0]
        paid = PAGE[m] > 0
        good = v < SHORTCUT_MAX or not paid
        ok &= good
        print(f"  {'OK ' if good else 'BAD'}{'' if paid else '(무료, 기록만)'} 부분 순서 최고 {m} (책 {FOLDS[m]}접기), 상위 3개:")
        for v, src, drop, nf in top3:
            print(f"      {v:.3f} ← {src} 순서에서 {drop}단계 뺌({nf}접기) → "
                  f"{NAMES[m] + ' ★' + str(grade(v)) if v >= 0.85 else '구겨진 종이'}")
    return ok


def shortcut():
    G = grid(R_FINE)
    ok = True
    print(f"지름길 검사 (DECISIONS 지름길 정책): 유료 작품은 책보다 적은 접기로 {SHORTCUT_MAX:.2f}(★2 경계 0.93 − 여유 0.02) 이상이면 실패. "
          "★1까지는 허용. 무료 plane·house는 기록만")
    print("[1] 책 순서의 모든 부분 순서 (전수)")
    ok &= subsequences()
    print(f"[2] 빔 탐색 (빔 {BEAM}, 격자 {R_SEARCH}로 고르고 격자 {R_FINE}로 다시 잼)")
    # 탐색기가 실제 지름길을 찾는지 먼저 확인: v2 초안 글라이더(리뷰 W-1)는 3번 안에 0.85를 넘어야 한다
    tgt = apply(OLD_GLIDER)
    ref = d4(cmask(tgt, G))
    found = max(iou(cmask(apply([("F",) + x[:2] + (False, x[2]) for x in b[2]]), G), ref) for b in beam(tgt, 3))
    print(f"  점검: 초안 글라이더 6접기 → 3접기 안에서 찾은 최고 {found:.3f} (0.85 이상이어야 탐색기가 유효)")
    ok &= found >= 0.85
    for m in MODELS:
        tgt = apply(REF[m])
        ref = d4(cmask(tgt, G))
        for sel in (False, True):
            depth = SEARCH_DEPTH[m] if not sel else min(SEARCH_DEPTH[m], 3)
            res = beam(tgt, depth, sel)
            fine = [iou(cmask(apply([("F",) + x[:2] + (False, x[2]) for x in b[2]]), G), ref) for b in res]
            top = max(fine)
            paid = PAGE[m] > 0
            good = top < SHORTCUT_MAX or not paid
            ok &= good
            path = res[fine.index(top)][2]
            print(f"  {'OK ' if good else 'BAD'}{'' if paid else '(무료, 기록만)'} {m} (책 {FOLDS[m]}접기) {'위 1·2겹 포함' if sel else '전체 접기만'} 깊이 {depth}: "
                  f"깊이별 최고 {' '.join(f'{v:.3f}' for v in fine)} / 최고 경로 {[(_r6(a), _r6(b), l) for a, b, l in path]}")
    print("[3] 기법 필요성: 전체 겹 접기만으로 책 접기 수까지 탐색해도 ★2 미만(0.91 미만)이어야 '위 N겹이 ★2 이상에 필요'라고 쓴다")
    for m, depth in TECH_DEPTH.items():
        tgt = apply(REF[m])
        ref = d4(cmask(tgt, G))
        res = beam(tgt, depth, False)
        fine = [iou(cmask(apply([("F",) + x[:2] + (False, x[2]) for x in b[2]]), G), ref) for b in res]
        good = max(fine) < SHORTCUT_MAX
        ok &= good
        print(f"  {'OK ' if good else 'BAD'} {m} 전체 겹만 깊이 {depth}: 깊이별 최고 {' '.join(f'{v:.3f}' for v in fine)}")
    print("지름길 검증", "OK" if ok else "실패")
    if not ok:
        sys.exit(1)


# ======================================================================================== v3 (ORIGAMI-040)
# 브리프 Docs/research/2026-11-30-v3-brief.md §4~§8. 시제품: Docs/research/2026-11-30-v3-tools/ (c1~c8, fin, sc, econ_v3, boss_v3).
# v2 작품 5종(plane·house·tulip·dog·cicada)의 순서는 위 REF 그대로다(바꾸지 않는다). 새 작품 20종(19 + 용)을 REF에 더한다.


def _fl(a, b, g, layers=0, mt=False):
    """시제품 m.FL과 같다: 잡는 점 g를 a–b 선에 대칭한 점(6자리 반올림)으로 놓는 접기."""
    return ("F", g, _r6(_refl_ab(g, a, b)), mt, layers)


def _on(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)


def _ray(o, ang):
    return (o[0] + math.cos(math.radians(ang)), o[1] + math.sin(math.radians(ang)))


_A, _B, _TR = (-1, 1), (1, -1), (1, 1)
TQ = S2 - 1                                                # t = √2 − 1 = tan 22.5° ≈ 0.414214 (k = −t, x₀ = 2t)
_TRI = [("F", (1, 1), C)]                                  # 대각선 반 접기 → 삼각형 (빗변 x + y = 0, 직각 꼭짓점 C)
_HALF = [("F", (-1, 1), (-1, -1))]                         # 가로 반 접기 → 직사각형 [−1,1]×[−1,0]
_DIAG = ("C", (-1, 1), (1, -1))                            # 삼각형을 반으로 접었다 펴기: 자국 C–(0,0) (강아지 2단계와 같음)
# 연 기본형: 대각선 자국 C–(1,1), 왼쪽 변·아래쪽 변을 자국에 맞춤(접는 선이 C를 지남). 모서리는 자국 위 (t, t)에 놓인다(정확값).
# 연의 옆 꼭짓점 = (2t−1, 1), (1, 2t−1). 시제품은 놓는 점을 6자리로 반올림했는데, 그러면 접는 선이 C를 1e-6만큼 비켜
# C 옆에 아주 작은 조각이 생기고 덮개 가장자리가 자국을 덮어 자국 자석(M)이 꺼진다. 그래서 v3 정본은 정확값을 쓴다.
_KITE = [("C", (1, -1), (-1, 1)), ("F", (-1, 1), (TQ, TQ), False, 0), ("F", (1, -1), (TQ, TQ), False, 0)]
_KHALF = ("F", (1, 2 * TQ - 1), (2 * TQ - 1, 1))           # 연을 대각선 자국으로 반 접기: 옆 꼭짓점 → 반대쪽 옆 꼭짓점 (P 자석)
_BLZ = [("C", (-1, -1), (1, 1)), ("C", (1, -1), (-1, 1)),   # 방석 기본형: 두 대각선 자국(가운데 기준점) + 네 모서리를 가운데로
        ("F", (-1, -1), (0, 0)), ("F", (1, -1), (0, 0)), ("F", (1, 1), (0, 0)), ("F", (-1, 1), (0, 0))]


def _flapout(corner, k=0.12):
    """방석의 덮개 하나(끝이 가운데)를 그 바깥 변과 평행한 선(변에서 가운데 쪽으로 k)으로 위 1겹만 밖으로 접는다."""
    e1, e2 = (corner[0], 0), (0, corner[1])
    return _fl(_on(e1, (0, 0), k), _on(e2, (0, 0), k), (0, 0), 1)


def _snapfix(seq):
    """시제품 놓는 점이 R-021 자석 범위 안에 있으면(정확히 입력해도 자석이 옮김) 자석이 옮긴 점(반올림 없음)을 기준으로 삼는다.
    그래야 '책대로 정확히 접은 결과 = 기준 상태'가 된다(recog 자석 일관성). 지금은 컵만 해당(3단계 = 2단계 접는 선 끝 P, 4단계 = L)."""
    st, out = State(), []
    for s in seq:
        if s[0] in "FC":
            d2, _k = snap(st, s[1], s[2])
            s = (s[0], s[1], d2) + tuple(s[3:])
        out.append(s)
        st = act(st, s)
    return out


_P = REF["plane"]
V3_NEW = {
    "envelope": _P[:3],
    "hat": _TRI + [_DIAG, _fl(_on(C, _A, 0.6), _on(C, _B, 0.6), C)],
    "pencil": _HALF + [("F", (1, 0), (0.5, -0.5)), ("F", (1, -1), (0.5, -0.5)), ("F", (-1, 0), (-0.4, 0), False, 0)],
    "rocket": [_P[0], _P[2], _P[3], _P[4]],
    "crown": _HALF + [("C", (-1, 0), (1, 0)), ("F", (-1, -1), (-0.6, 0.2)), ("F", (1, -1), (0.6, 0.2))],
    "cup": _snapfix(_TRI + [("F", _A, (-0.17, -1)), ("F", _B, (-1, -0.17)), _fl(_on(C, _A, 0.42), _on(C, _B, 0.42), C)]),
    "rabbit": _TRI + [_DIAG, _fl(_on(_A, C, 0.2), _on(_A, _B, 0.55), _A), _fl(_on(_B, C, 0.2), _on(_B, _A, 0.55), _B)],
    "fox": _TRI + [_fl(_on(_A, C, 0.45), _on(_A, _B, 0.3), _A), _fl(_on(_B, C, 0.45), _on(_B, _A, 0.3), _B),
                   _fl(_on(C, _A, 0.5), _on(C, _B, 0.5), C)],
    "cat": _TRI + [_fl(_on(C, _A, 0.3), _on(C, _B, 0.3), C, 0, True), _fl(_on(_A, C, 0.3), _on(_A, _B, 0.18), _A),
                   _fl(_on(_B, C, 0.3), _on(_B, _A, 0.18), _B)],
    "sailboat": _TRI + [_DIAG, _fl(_on(C, _A, 0.68), _on(C, _B, 0.68), C, 1)],
    # 물고기: D16 기준 자국(ORIGAMI-041) — 작은 정사각형의 대각선 C–(0,0)을 접었다 펴서 꼬리를 접을 방향(대칭선)을 보여 준다.
    # 3단계 자국 자체는 놓는 점 (0, −1)이 종이 위라 자석 P가 있고(CONTENT §2 표), 이 자국을 쓰는 4단계(꼬리)의 놓는 점 (0.3, 0.3)이
    # 종이 밖이라 4단계에는 자석이 생기지 않는다(고깔모자·토끼·돛단배와 같은 안내 자국, CONTENT §0 C-3).
    "fish": [("F", (-1, 1), C), ("F", (1, -1), C), ("C", (-1, 0), (0, -1)), _fl((-0.85, 0.15), (0.15, -0.85), C)],
    "whale": _KITE + [_KHALF],
    "boat": _HALF + [("F", (-1, 0), (-0.6, -0.8)), ("F", (1, 0), (0.6, -0.8)),
                     _fl((-1, -0.35), (-0.35, -1), (-1, -1)), _fl((1, -0.35), (0.35, -1), (1, -1))],
    "icecream": _KITE + [("C", (1, 1), C), _fl((0.2, 0.8), (0.8, 0.2), (1, 1))],
    "tie": _KITE + [("C", (1, 1), C), _fl((-0.3, 0.5), (0.5, -0.3), (1, 1))],
    "penguin": _KITE + [_fl((-0.7, -0.1), (-0.1, -0.7), C)],
    "bird": _KITE + [_KHALF, _fl((-0.45, -0.45), (-0.15, -0.75), C, 0, True)],
    "blintz": _BLZ,
    "star": _BLZ + [_flapout((-1, 1)), _flapout((1, 1)), _flapout((1, -1)), _flapout((-1, -1))],
    # 용: 연 → 겹연(옆 꼭짓점을 (1,1)에서 나가는 선으로 대각선 자국 위 (1−2t, 1−2t)에 — 정확값) → 대각선으로 반 산접기
    # (잡기 = 4단계 접는 선 끝 (t, −t), 놓기 = 맞은편 (−t, t)) → 머리(C, 산접기)·꼬리((1,1), 골접기)
    "dragon": _KITE + [("F", (1, 2 * TQ - 1), (1 - 2 * TQ, 1 - 2 * TQ), False, 0),
                       ("F", (2 * TQ - 1, 1), (1 - 2 * TQ, 1 - 2 * TQ), False, 0),
                       ("F", (TQ, -TQ), (-TQ, TQ), True, 0),
                       _fl((-0.55, -0.55), (-0.25, -0.85), C, 0, True), _fl((0.55, 0.55), (0.85, 0.25), _TR, 0, False)],
}
REF.update(V3_NEW)

# 책 6권 + 보스 쪽 (브리프 D6·D7·§6). 카탈로그 순서 = 책 순서 = 판정 동점 우선순위.
V3_BOOKS = [
    ("B1", "첫걸음", 0, ["plane", "house", "envelope", "hat"]),
    ("B2", "문방구", 30, ["pencil", "rocket", "crown", "cup"]),
    ("B3", "동물 얼굴", 60, ["rabbit", "fox", "cat", "dog"]),
    ("B4", "바다", 100, ["sailboat", "fish", "whale", "boat"]),
    ("B5", "연 접기", 200, ["icecream", "tie", "penguin", "bird"]),
    ("B6", "여름밤", 200, ["blintz", "tulip", "star", "cicada"]),
]
BOSS_PAGE = ("마지막 쪽", ["dragon"])
SELLABLE = [m for b in V3_BOOKS for m in b[3]]
CATALOGUE = SELLABLE + ["dragon"]
BOOK_OF = {m: i for i, b in enumerate(V3_BOOKS) for m in b[3]}
V3_NAMES = dict(plane="종이비행기", house="집", envelope="편지봉투", hat="고깔모자", pencil="연필", rocket="로켓",
                crown="왕관", cup="컵", rabbit="토끼", fox="여우", cat="고양이", dog="강아지 얼굴", sailboat="돛단배",
                fish="물고기", whale="고래", boat="통통배", icecream="아이스크림", tie="넥타이", penguin="펭귄", bird="새",
                blintz="방석", tulip="튤립", star="별", cicada="매미", dragon="미완의 종이 용")
V3_BASE = dict(plane=6, house=8, envelope=5, hat=5, pencil=10, rocket=9, crown=11, cup=12, rabbit=15, fox=16, cat=17,
               dog=18, sailboat=20, fish=22, whale=24, boat=28, icecream=26, tie=28, penguin=30, bird=34, blintz=30,
               tulip=36, star=44, cicada=52)
V2_MODELS = MODELS
V3_FOLDS = {m: sum(1 for s in REF[m] if s[0] == "F") for m in CATALOGUE}


def v3_paid(m):
    """지름길 검사 대상: 돈을 내고 사는 책의 작품 + 용(보스 승리 조건). B1(무료, 처음부터 보유)은 기록만."""
    return m == "dragon" or V3_BOOKS[BOOK_OF[m]][2] > 0


def _counts(seq):
    f = sum(1 for s in seq if s[0] == "F")
    c = sum(1 for s in seq if s[0] == "C")
    n = sum(1 for s in seq if s[0] == "F" and len(s) > 4 and s[4])
    mt = sum(1 for s in seq if s[0] == "F" and len(s) > 3 and s[3])
    return f, c, n, mt


V3_MARGIN_RECOG = 0.80      # D15: 작품끼리 일치도 상한 (목표 ≤ 0.75)
V3_RECOG_AIM = 0.75


def v3_refs(G, models=None):
    models = models or CATALOGUE
    masks = {m: cmask(apply(REF[m]), G) for m in models}
    return masks, {m: d4(v) for m, v in masks.items()}


def v3_judge(st, cands, refm, G):
    """R-012 v3: 후보(보유 작품, 보스 2페이즈면 + 용) 중 최고. 동점은 카탈로그 순서."""
    ma = cmask(st, G)
    sc = {m: iou(ma, refm[m]) for m in cands}
    b = max(cands, key=lambda m: (sc[m], -CATALOGUE.index(m)))
    return (b if sc[b] >= MATCH_MIN / 100 else None), b, sc[b]


def _md(header, rows):
    out = ["| " + " | ".join(str(c) for c in header) + " |", "|" + "---|" * len(header)]
    out += ["| " + " | ".join(str(c) for c in r) + " |" for r in rows]
    return "\n".join(out)


def _gate(ok, name):
    print(("PASS " if ok else "FAIL ") + name)
    return ok


def _pair_table(G):
    masks, refm = v3_refs(G)
    sym = {}
    for i, a in enumerate(CATALOGUE):
        for b in CATALOGUE[i + 1:]:
            sym[(a, b)] = max(iou(masks[a], refm[b]), iou(masks[b], refm[a]))
    return masks, refm, sym


def _pv(sym, a, b):
    return sym[(a, b)] if (a, b) in sym else sym[(b, a)]


# v2 판정 사례(CONTENT v2 §4 J-xx)를 v3 후보(24종 모두 보유)로 다시 잰다 — 정보(관문 아님). T3 테스트 이전용.
def _v2_cases():
    H, P, T, Dg, Ci = REF["house"], REF["plane"], REF["tulip"], REF["dog"], REF["cicada"]
    hf = [s for s in H if s[0] == "F"]
    var = lambda dy: [hf[0], ("F", (-1, 0), (-0.6, -0.8 + dy)), ("F", (1, 0), (0.6, -0.8 + dy))]
    return [
        ("J-02", [("F", (-1, -1), (-1, 1)), ("F", (-1, 0), (-0.6, 0.8)), ("F", (1, 0), (0.6, 0.8))], "house"),
        ("J-03", [P[2], P[1], P[4], P[3], ("F", (X0, -1), (-X0, -1))], "plane"),
        ("J-04", var(0.01), "house"), ("J-05", var(0.06), "house"), ("J-06", var(0.15), "house"),
        ("J-07", P[:3] + [("F", (-1, 0), (0, -0.3)), ("F", (1, 0), (0, -0.3)), P[5]], None),
        ("J-08", hf[:2], None), ("J-09", hf[:1], None), ("J-10", Dg[:3] + Dg[5:], None), ("J-11", Ci[:8], None),
        ("J-14", [s[:4] for s in T], None), ("J-15", Ci[:5] + [Ci[5][:4]] + Ci[8:], None), ("J-16", hf, "house"),
        ("J-17", Ci[:5] + [s[:4] + (1,) for s in Ci[5:7]] + Ci[7:], "cicada"), ("J-18", Ci[:7] + Ci[8:], None),
    ]


# FEATURE_SPECS가 가리키는 v3 시험 상태(ORIGAMI-041): F-010 AC-03(반으로 한 번, B1만 보유), F-016 AC-05(용 ★1).
def _v3_test_states():
    D = REF["dragon"]
    b1 = list(V3_BOOKS[0][3])
    return [
        ("T-01", "반으로 한 번: 접기 (−1, 1) → (−1, −1)", [("F", (-1, 1), (-1, -1))], b1, (None, None)),
        ("T-02", "용 1~7단계 + 꼬리를 (−0.1, −0.1)에: 접기 (1, 1) → (−0.1, −0.1)", D[:7] + [("F", (1, 1), (-0.1, -0.1), False, 0)],
         b1 + ["dragon"], ("dragon", 1)),
    ]


def _cands_label(cands):
    return "B1" + (" + `dragon`" if "dragon" in cands else "")


def v3_recog():
    """recog 관문(D15): 25×25 D4 일치도(격자 0.004) < 0.80. + 불변성, 자석 일관성, v2 J 사례 재측정(정보)."""
    G = grid(R_FINE)
    masks, refm, sym = _pair_table(G)
    ok = True
    print(f"### recog — 작품끼리 일치도 (격자 {R_FINE}, D4 8가지, 두 방향 중 큰 값). 관문 < {V3_MARGIN_RECOG:.2f}, 목표 ≤ {V3_RECOG_AIM:.2f}")
    print()
    rows = []
    for i, a in enumerate(CATALOGUE, 1):
        v, b = max((_pv(sym, a, x), x) for x in CATALOGUE if x != a)
        f, c, n, mt = _counts(REF[a])
        good = v < V3_MARGIN_RECOG
        ok &= good
        rows.append((i, f"`{a}`", len(REF[a]), f, c, n, mt, f"{masks[a].sum() * R_FINE ** 2:.3f}", f"`{b}`", f"{v:.3f}",
                     ("통과" if v <= V3_RECOG_AIM else "통과 (목표 0.75 초과)") if good else "**실패**"))
    print(_md(("순서", "ID", "동작", "접기", "접었다 펴기", "위 N겹", "산접기", "윤곽 넓이", "가장 닮은 작품", "일치도", "관문"), rows))
    print()
    top = sorted(sym.items(), key=lambda kv: -kv[1])[:12]
    print("가까운 쌍 상위 12: " + ", ".join(f"{a}–{b} {v:.3f}" for (a, b), v in top))
    print(f"최대 {max(sym.values()):.3f} (쌍 {len(sym)}개)")
    print()
    tfs = {"이동": lambda q: (q[0] + 0.3, q[1] - 0.2), "90°": lambda q: (-q[1], q[0]), "반전": lambda q: (-q[0], q[1])}
    inv_bad = []
    for m in CATALOGUE:
        st = apply(REF[m])
        vals = [iou(cmask(transform(st, tf), G), refm[m]) for tf in tfs.values()]
        if min(vals) < 0.99:
            inv_bad.append((m, [round(v, 3) for v in vals]))
    print(f"불변성 (기준 상태를 (+0.3,−0.2) 이동·90° 회전·좌우 반전 → 자기 기준과 ≥ 0.99): "
          f"{'25종 모두 통과' if not inv_bad else inv_bad}")
    snap_bad = []
    for m in CATALOGUE:
        st = State()
        for s in REF[m]:
            if s[0] in "FC":
                d2, _k = snap(st, s[1], s[2])
                L1, L2 = Line(s[1], s[2]), Line(s[1], d2)
                if not (abs(abs(_dot(L1.n, L2.n)) - 1) < 1e-9 and abs(_dot(_sub(L2.pt, L1.pt), L1.n)) < 1e-5):
                    snap_bad.append(m)
            st = act(st, s)
    print(f"자석 일관성 (정확한 입력이면 R-021 자석이 접는 선을 바꾸지 않음): {'25종 모두 통과' if not snap_bad else snap_bad}")
    print()
    print("v2 판정 사례를 v3 후보(판매 작품 24종 모두 보유)로 다시 잼 (정보, 관문 아님 — 바뀐 것은 테스트 이전 때 반영):")
    print()
    jrows = []
    for cid, seq, exp in _v2_cases():
        got, b, s = v3_judge(apply(seq), SELLABLE, refm, G)
        same = got == exp
        jrows.append((cid, f"`{b}` {s:.3f}", (f"`{got}` ★{grade(s)}" if got else "구겨진 종이"),
                      (f"`{exp}`" if exp else "구겨진 종이"), "같음" if same else "**바뀜**"))
    print(_md(("ID", "최고 후보 · 일치도", "v3 결과", "v2 결과", "비교"), jrows))
    print()
    print("v3 시험 상태 (FEATURE 수용 기준이 가리키는 상태, 관문 = 기대와 같음):")
    print()
    trows3 = []
    for cid, desc, seq, cands, exp in _v3_test_states():
        got, b, sc = v3_judge(apply(seq), cands, refm, G)
        res = f"`{got}` ★{grade(sc)}" if got else "구겨진 종이"
        trows3.append((cid, desc, _cands_label(cands), f"`{b}` {sc:.3f}", res, "같음" if got == exp[0] and (got is None or grade(sc) == exp[1]) else "**다름**"))
    print(_md(("ID", "상태 (Core 명령)", "후보", "최고 후보 · 일치도", "결과", "기대와"), trows3))
    print()
    states_ok = all(r[-1] == "같음" for r in trows3)
    print("위 N겹의 필요성: 책 순서의 위 N겹 단계를 전체 겹으로 바꾸면 (그 작품 기준과의 일치도, 또는 순서가 무효). 관문 < 0.85 (위 N겹이 실제로 필요):")
    print()
    trows, topn_ok = [], True
    for m in CATALOGUE:
        if not any(s[0] == "F" and len(s) > 4 and s[4] for s in REF[m]):
            continue
        full = [(s[:4] + (0,)) if s[0] == "F" and len(s) > 4 and s[4] else s for s in REF[m]]
        try:
            v = iou(cmask(apply(full), G), refm[m])
            cell, good = f"{v:.3f}", v < MATCH_MIN / 100
        except FoldError as e:
            cell, good = f"무효 ({e})", True
        topn_ok &= good
        trows.append((f"`{m}`", ", ".join(f"{i}단계 위 {s[4]}겹" for i, s in enumerate(REF[m], 1)
                                         if s[0] == "F" and len(s) > 4 and s[4]), cell, "통과" if good else "**실패**"))
    print(_md(("ID", "위 N겹 단계", "전체 겹으로 바꾸면", "관문"), trows))
    print()
    ok &= _gate(topn_ok, "recog-topn-needed")
    ok &= _gate(not inv_bad, "recog-invariance")
    ok &= _gate(not snap_bad, "recog-snap")
    ok &= _gate(states_ok, "recog-test-states")
    ok &= _gate(max(sym.values()) < V3_MARGIN_RECOG, f"recog-pairs (max {max(sym.values()):.3f} < {V3_MARGIN_RECOG:.2f})")
    return ok


# --------------------------------------------------------------- 지름길 (D15): 유료 작품 + 용, 모든 부분 순서 × 25 기준
_SC = {}


def _v3_sc_init():
    G = grid(R_MC)
    _SC["G"] = G
    _SC["ref"] = v3_refs(G)[1]


def _v3_sc_task(src):
    G, refm = _SC["G"], _SC["ref"]
    seq = REF[src]
    fidx = [i for i, s in enumerate(seq) if s[0] == "F"]
    n_all = n_valid = 0
    out = []
    for k in range(1, len(fidx) + 1):
        for drop in itertools.combinations(fidx, k):
            n_all += 1
            sub = [s for i, s in enumerate(seq) if i not in drop]
            try:
                st = apply(sub)
            except (FoldError, ZeroDivisionError, ValueError):
                continue
            if st.folds == 0:
                continue
            n_valid += 1
            ma = cmask(st, G)
            for t in CATALOGUE:
                if st.folds < V3_FOLDS[t]:
                    out.append((iou(ma, refm[t]), t, src, drop, st.folds))
    return src, n_all, n_valid, out


V3_SC_RECHECK = 0.80   # 격자 0.01 값이 이 이상이거나 목표별 상위 3이면 격자 0.004로 다시 잰다


def v3_shortcut():
    from multiprocessing import Pool
    with Pool(4, initializer=_v3_sc_init) as p:
        res = p.map(_v3_sc_task, CATALOGUE)
    allr, cnt = [], {}
    for src, n_all, n_valid, out in res:
        cnt[src] = (n_valid, n_all)
        allr += out
    G = grid(R_FINE)
    refm = v3_refs(G)[1]
    best = {}
    for t in CATALOGUE:
        cand = sorted([r for r in allr if r[1] == t], key=lambda r: -r[0])
        pick = cand[:3] + [r for r in cand[3:] if r[0] >= V3_SC_RECHECK]
        fine = []
        for v, _t, src, drop, nf in pick:
            sub = [s for i, s in enumerate(REF[src]) if i not in drop]
            fine.append((iou(cmask(apply(sub), G), refm[t]), src, drop, nf))
        best[t] = max(fine) if fine else (0.0, "-", (), 0)
    print(f"### shortcut — 책보다 적은 접기로 만든 모든 부분 순서(25종의 책 순서에서 접기를 1개 이상 뺌, 접었다 펴기는 유지) × 25 기준. "
          f"유료 작품(B2~B6)과 용은 < {SHORTCUT_MAX:.2f}, B1은 기록만. 격자 {R_MC}로 고르고 {R_FINE}로 다시 잼")
    print()
    rows, ok = [], True
    for t in CATALOGUE:
        v, src, drop, nf = best[t]
        paid = v3_paid(t)
        good = v < SHORTCUT_MAX or not paid
        ok &= good
        steps_ = "·".join(str(d + 1) for d in drop)
        res_ = (f"{V3_NAMES[t]} ★{grade(v)}" if v >= MATCH_MIN / 100 else "구겨진 종이")
        rows.append((f"`{t}`", V3_FOLDS[t], f"{cnt[t][0]} / {cnt[t][1]}", f"{v:.3f}", f"`{src}`에서 {steps_}단계 뺌 ({nf}접기)",
                     res_, ("통과" if good else "**실패**") if paid else "무료 — 기록만"))
    print(_md(("목표 (ID)", "책 접기 수", "그 작품 순서의 부분 순서 (유효 / 전체)", "최고 일치도", "어디서", "그 결과", "관문"), rows))
    print()
    return _gate(ok, f"shortcut (paid + dragon < {SHORTCUT_MAX:.2f})")


# --------------------------------------------------------------- 사람 오차 모의실험 (errors · confusion 공용)
V3_SIGMAS = (0.01, 0.02, 0.03)
V3_TRIALS = {0.01: 200, 0.02: 200, 0.03: 400}   # σ3은 혼동 관문(1%)을 재려고 400회
V3_STAR3_S1, V3_REC_S2, V3_CONF_S3 = 0.50, 0.85, 0.01
_MC = {}


def _v3_mc_init():
    G = grid(R_MC)
    _MC["G"] = G
    _MC["ref"] = v3_refs(G)[1]


def _v3_mc_task(args):
    m, sigma = args
    G, refm = _MC["G"], _MC["ref"]
    cands = SELLABLE + (["dragon"] if m == "dragon" else [])
    rng = random.Random(f"origami-v3-{m}-{sigma}")
    cnt = {"3": 0, "2": 0, "1": 0, "0": 0, "w": 0}
    wrong = {}
    for _ in range(V3_TRIALS[sigma]):
        st = run_human(REF[m], sigma, rng)
        if st is None:
            cnt["0"] += 1
            continue
        got, _b, s = v3_judge(st, cands, refm, G)
        if got == m:
            cnt[str(grade(s))] += 1
        elif got is None:
            cnt["0"] += 1
        else:
            cnt["w"] += 1
            wrong[got] = wrong.get(got, 0) + 1
    return m, sigma, cnt, wrong


def _mc_key():
    import hashlib
    blob = repr([(m, REF[m]) for m in CATALOGUE]) + repr(V3_TRIALS) + repr(V3_SIGMAS) + "v3-mc-1"
    return hashlib.sha256(blob.encode()).hexdigest()[:16]


def v3_mc():
    """결과: {(m, σ): (cnt, wrong)}. 시드 고정이라 결정적이다. 같은 순서·설정이면 임시 폴더의 캐시를 쓴다(--fresh = 다시 계산)."""
    import json
    import os
    import tempfile
    path = os.path.join(tempfile.gettempdir(), f"origami_v3_mc_{_mc_key()}.json")
    if "--fresh" not in sys.argv and os.path.exists(path):
        with open(path) as fh:
            raw = json.load(fh)
        return {(m, float(s)): (c, w) for m, s, c, w in raw}
    from multiprocessing import Pool
    with Pool(4, initializer=_v3_mc_init) as p:
        res = p.map(_v3_mc_task, [(m, s) for m in CATALOGUE for s in V3_SIGMAS])
    with open(path, "w") as fh:
        json.dump(res, fh)
    return {(m, s): (c, w) for m, s, c, w in res}


def _rates(mc, m, sigma):
    c, _w = mc[(m, sigma)]
    n = sum(c.values())
    return {g: c[str(g)] / n for g in (3, 2, 1)}, c["w"] / n, n


def v3_difficulty(m, star3_s2):
    n = len(REF[m])
    return 1 + (n >= 5) + (n >= 8) + (star3_s2 < 0.5)


def v3_errors(mc=None):
    mc = mc or v3_mc()
    print(f"### errors — 사람 오차 모의실험 (놓는 점에 축마다 가우스 σ, 그 뒤 R-021 자석, 미리보기 넓이 2/3~3/2 밖이면 다시 놓기 최대 5번). "
          f"시드 `origami-v3-<id>-<σ>`, 회수 σ1·σ2 {V3_TRIALS[0.01]} / σ3 {V3_TRIALS[0.03]}, 판정 격자 {R_MC}, 후보 = 판매 24종 (용은 + 용)")
    print()
    print("칸 = ★3% / ★2 이상% / 인정(★1 이상)% (그 작품으로 인정된 것만 셈). 관문: ★3 at σ1 ≥ 50%, ★1 이상 at σ2 ≥ 85%")
    print()
    rows, ok = [], True
    for m in CATALOGUE:
        cells = []
        for s in V3_SIGMAS:
            p, _w, _n = _rates(mc, m, s)
            cells.append(f"{100 * p[3]:.0f} / {100 * (p[3] + p[2]):.0f} / {100 * (p[3] + p[2] + p[1]):.0f}")
        p1, _, _ = _rates(mc, m, 0.01)
        p2, _, _ = _rates(mc, m, 0.02)
        g1, g2 = p1[3] >= V3_STAR3_S1, sum(p2.values()) >= V3_REC_S2
        ok &= g1 and g2
        rows.append((f"`{m}`", *cells, "★" * v3_difficulty(m, p2[3]),
                     "통과" if g1 and g2 else "**실패**" + ("" if g1 else " ★3σ1") + ("" if g2 else " 인정σ2")))
    print(_md(("ID", "σ 1mm", "σ 2mm", "σ 3mm", "책 난이도", "관문"), rows))
    print()
    print("책 난이도 = 1 + (동작 ≥ 5) + (동작 ≥ 8) + (σ 2mm ★3 < 50%) — 품(동작 수)과 정밀도(보통 손의 ★3)를 함께 보여 준다.")
    print()
    ok1 = all(_rates(mc, m, 0.01)[0][3] >= V3_STAR3_S1 for m in CATALOGUE)
    ok2 = all(sum(_rates(mc, m, 0.02)[0].values()) >= V3_REC_S2 for m in CATALOGUE)
    _gate(ok1, "errors-star3-sigma1 (≥ 50%)")
    _gate(ok2, "errors-recognised-sigma2 (≥ 85%)")
    return ok


def v3_confusion(mc=None):
    mc = mc or v3_mc()
    print(f"### confusion — σ 3mm ({V3_TRIALS[0.03]}회)에서 다른 보유 작품으로 인정된 비율 (후보 = 판매 24종, 용은 + 용). 관문 < 1%")
    print()
    rows, ok = [], True
    for m in CATALOGUE:
        _p, w, n = _rates(mc, m, 0.03)
        to = mc[(m, 0.03)][1]
        good = w < V3_CONF_S3
        ok &= good
        rows.append((f"`{m}`", f"{round(w * n)} / {n}", f"{100 * w:.2f}%",
                     ", ".join(f"`{k}` {v}" for k, v in sorted(to.items(), key=lambda kv: -kv[1])) or "—",
                     "통과" if good else "**실패**"))
    print(_md(("ID", "다른 작품으로 인정", "비율", "어느 작품으로", "관문"), rows))
    print()
    return _gate(ok, "confusion-sigma3 (< 1%)")


# --------------------------------------------------------------- 경제 (브리프 §4·§5, GAME_RULES R-015·R-016·R-017·R-022)
V3_START, V3_PAPER, V3_SHEETS, V3_DAYS = 20, 2, 6, 12
V3_QUOTA = {3: 30, 6: 100, 9: 260, 12: 610}
V3_POPULAR = [0, 1, 0, 2, 1, 3, 2, 4, 3, 5, 4, 5]   # 밤 1~12의 인기 책 번호(0 = B1): B1 B2 B1 B3 B2 B4 B3 B5 B4 B6 B5 B6
V3_POP_PCT = 150
V3_SAT = (100, 60, 30)                               # 같은 밤 같은 작품의 1번째 / 2번째 / 3번째 이상 (판매대 순서)
# 프로필: (오차 모의실험 σ, 효율 = 그 밖의 실수(순서·읽기)로 버리지 않는 종이 비율, 새 책마다 연습으로 잃는 종이 수)
V3_PROFILES = {"careful": (0.01, 0.9, 0.5), "median": (0.02, 0.8, 1.0), "weak": (0.03, 0.75, 1.3), "rushed": (0.03, 0.7, 1.5)}
V3_PROFILE_KO = {"careful": "신중", "median": "보통(중앙)", "weak": "서툰", "rushed": "서두름"}
V3_BUY_MARGIN = 1.1
V3_MEDIAN_MARGIN, V3_CAREFUL_LEFT = 1.2, 600


def v3_sale(m, g, night, copy):
    """R-015 v3: floor(floor(기본가 × 등급PCT × 수요PCT / 10000) × 포화PCT / 100). copy = 그날 같은 작품의 몇 번째(1부터)."""
    if g == 0:
        return 0
    dem = V3_POP_PCT if V3_POPULAR[night - 1] == BOOK_OF[m] else 100
    return V3_BASE[m] * GRADE_PCT[g] * dem // 10000 * V3_SAT[min(copy, 3) - 1] // 100


def _night(owned, night, n, rates, eff):
    """기대값 계획: 보유 작품 × 몇 번째 판매의 기대 판매가 중 큰 것부터 n장(소수 허용). 반환 (기대 판매액, [(작품, 장 수)])."""
    vals = []
    for b in owned:
        for m in V3_BOOKS[b][3]:
            for k in range(1, V3_SHEETS + 1):
                ev = eff * sum(rates[m][g] * v3_sale(m, g, night, k) for g in (3, 2, 1))
                vals.append((-ev, CATALOGUE.index(m), k, m, ev))
    vals.sort()
    inc, picks, left = 0.0, [], max(0.0, n)
    for _a, _b, _k, m, ev in vals:
        if left <= 1e-9:
            break
        w = min(1.0, left)
        inc += w * ev
        picks.append((m, w))
        left -= w
    return inc, picks


def _sheet_cost(day, n=V3_SHEETS):
    return V3_PAPER * (n - (1 if day == 1 else 0))


def v3_run(profile, mc, verbose=False):
    sigma, eff, loss = V3_PROFILES[profile]
    rates = {m: _rates(mc, m, sigma)[0] for m in SELLABLE}
    money, owned, log, sold, sheets_log = float(V3_START), [0], [], {m: 0.0 for m in SELLABLE}, []
    margins, end, spent = {}, None, 0
    for day in range(1, V3_DAYS + 1):
        if day > 1 and money < V3_PAPER:
            end = ("Bankrupt", day)
            break
        nextq = min(d for d in V3_QUOTA if d >= day)
        bought = []
        while len(owned) < len(V3_BOOKS):
            b = len(owned)
            price = V3_BOOKS[b][2]
            if money - price < _sheet_cost(day):
                break
            trial = owned + [b]
            proj = 0.0
            for d in range(day, nextq + 1):
                lost = loss * (len(bought) + 1) if d == day else 0
                proj += _night(trial, d, V3_SHEETS - lost, rates, eff)[0] - _sheet_cost(d)
            if money - price + proj >= V3_QUOTA[nextq] * V3_BUY_MARGIN:
                owned.append(b)
                bought.append(b)
                money -= price
                spent += price
            else:
                break
        n = V3_SHEETS
        if money < _sheet_cost(day):
            n = int(money // V3_PAPER) + (1 if day == 1 else 0)
        money -= _sheet_cost(day, n)
        inc, picks = _night(owned, day, n - loss * len(bought), rates, eff)
        for m, w in picks:
            sold[m] += w * sum(rates[m].values()) * eff
        sheets_log.append((day, n, picks, bought))
        money += inc
        cell = f"{money:.0f}"
        if bought:
            cell += " +" + "+".join(V3_BOOKS[b][0] for b in bought)
        if day in V3_QUOTA:
            q = V3_QUOTA[day]
            margins[day] = money / q
            if money < q:
                log.append((day, cell + f" < {q} → BAD-1"))
                end = ("QuotaFailed", day)
                break
            money -= q
            cell += f" → {money:.0f} (×{margins[day]:.2f})"
        log.append((day, cell))
    return dict(money=money, owned=owned, log=log, sold=sold, margins=margins, end=end, spent=spent,
                sheets=sheets_log, rates=rates, eff=eff, sigma=sigma)


def _play_minutes(run, boss_sheets):
    """플레이 시간(분): 밤마다 하루 고정 + 종이마다 (종이 고정 + 동작 수 × 동작 시간). + 처음 읽기 20초 × 보유 작품, 이야기 3분, 도입 2분,
    보스(보스 평균 종이 × (종이 고정 + 용 동작 수 × 동작 시간) + 2분)."""
    out = {}
    for k, (act_s, sheet_s, day_s) in PLAY.items():
        sec = 0.0
        for day, n, picks, bought in run["sheets"]:
            w = sum(x for _m, x in picks)
            acts = (sum(len(REF[m]) * x for m, x in picks) / w) if w else 0
            sec += day_s + n * (sheet_s + acts * act_s)
        sec += 20 * 4 * len(run["owned"]) + 180 + 120
        sec += boss_sheets * (sheet_s + len(REF["dragon"]) * act_s) + 120
        out[k] = round(sec / 60)
    return out


def v3_econ(mc=None, quiet=False):
    mc = mc or v3_mc()
    runs = {p: v3_run(p, mc) for p in V3_PROFILES}
    if not quiet:
        print(f"### econ — 12밤, 할당량 {V3_QUOTA}, 하루 종이 {V3_SHEETS}장, 시작 {V3_START}냥, 종이 {V3_PAPER}냥(첫 장 무료), "
              f"인기 책 ×{V3_POP_PCT / 100}, 포화 {V3_SAT}%. 등급 확률 = errors 모의실험(프로필 σ)")
        print()
        print(_md(("프로필", "σ", "효율", "새 책 연습 손실(장)"),
                  [(V3_PROFILE_KO[p], f"{s * 100:.0f}mm", e, l) for p, (s, e, l) in V3_PROFILES.items()]))
        print()
        print("책 구입 정책: 아침에 다음 책(B2 → B6 순)을, 산 뒤 돈 + 다음 할당량 밤까지의 기대 순수입 ≥ 할당량 × 1.1이고 "
              "산 뒤에도 오늘 종이값이 남으면 산다. 밤의 계획: 보유 작품 × 판매 순번의 기대 판매가가 큰 것부터 6장.")
        print()
        print("밤이 끝난 뒤 돈 (+Bn = 그날 아침 산 책, 할당량 밤은 '정산 후 → 납부 후 (배율 = 정산 후 돈 / 할당량)'):")
        print()
        rows = []
        for p, r in runs.items():
            cells = {d: c for d, c in r["log"]}
            rows.append([V3_PROFILE_KO[p]] + [cells.get(d, "") for d in range(1, V3_DAYS + 1)])
        print(_md(["프로필"] + [f"밤 {d}" + (f" (Q {V3_QUOTA[d]})" if d in V3_QUOTA else "") for d in range(1, V3_DAYS + 1)], rows))
        print()
        rows = []
        for p, r in runs.items():
            end = "12밤 통과" if r["end"] is None else f"{'할당량 실패' if r['end'][0] == 'QuotaFailed' else '파산'} (밤 {r['end'][1]}) → BAD-1"
            top = sorted(r["sold"].items(), key=lambda kv: (-kv[1], CATALOGUE.index(kv[0])))[:4]
            rows.append((V3_PROFILE_KO[p], end, f"{r['money']:.0f}" if r["end"] is None else "—", len(r["owned"]), r["spent"],
                         " / ".join(f"×{r['margins'][d]:.2f}" for d in sorted(r["margins"])),
                         ", ".join(f"`{m}` {v:.1f}" for m, v in top)))
        print(_md(("프로필", "결과", "Q4 뒤 남은 돈", "보유 책", "책에 쓴 돈", "할당량 배율 (Q1 / Q2 / Q3 / Q4)", "가장 많이 판 4종 (기대 판매 수)"), rows))
        print()
        r = runs["median"]
        _w, bs = _boss_stats("median", r, mc, V3_BOSS_SHEETS)
        acts = [sum(len(REF[m]) * x for m, x in picks) / max(1e-9, sum(x for _m, x in picks)) for _d, _n, picks, _b in r["sheets"]]
        print(f"플레이 시간 (보통(중앙) 프로필의 계획: 종이 {sum(n for _d, n, _p, _b in r['sheets'])}장, 장당 평균 동작 "
              f"{sum(acts) / len(acts):.1f}, 보스 평균 종이 {bs:.1f}장. 시간 = 밤마다 하루 고정 + 종이마다 (종이 고정 + 동작 × 동작 시간) "
              f"+ 처음 읽기 20초 × 보유 작품 + 이야기 3분 + 도입 2분 + 보스(종이 × (종이 고정 + 용 {len(REF['dragon'])}동작) + 2분)):")
        print()
        pm = _play_minutes(r, bs)
        print(_md(("속도", "동작 1번", "종이 1장 고정", "하루 고정", "1회 플레이 (분)"),
                  [(k, f"{a}초", f"{s}초", f"{d}초", pm[k]) for k, (a, s, d) in PLAY.items()]))
        print()
    med, weak, care = runs["median"], runs["weak"], runs["careful"]
    ok = True
    g1 = med["end"] is None and all(med["margins"][d] >= V3_MEDIAN_MARGIN for d in V3_QUOTA)
    g2 = weak["end"] is not None
    g3 = care["end"] is None and care["money"] >= V3_CAREFUL_LEFT
    if not quiet:
        ok &= _gate(g1, f"econ-median-margin (every quota ≥ ×{V3_MEDIAN_MARGIN})")
        ok &= _gate(g2, "econ-weak-fails (≥ 1 quota failed)")
        ok &= _gate(g3, f"econ-careful-left (≥ {V3_CAREFUL_LEFT} after Q4)")
    return (g1 and g2 and g3), runs


# --------------------------------------------------------------- 최종 보스 (브리프 §7, GAME_RULES R-025·R-026)
V3_BOSS_HP, V3_BOSS_LAMPS, V3_BOSS_SHEETS, V3_OIL_SHEETS, V3_OIL_PRICE = 12, 3, 9, 2, 100
V3_BOSS_RUNS = 20000
V3_BOSS_WIN = (0.80, 0.92)


def boss_queue(sold):
    """R-025: 판 횟수가 많은 서로 다른 작품 4종(같으면 카탈로그 순서), 모자라면 B1 작품으로 채움."""
    q = [m for m, v in sorted(sold.items(), key=lambda kv: (-kv[1], CATALOGUE.index(kv[0]))) if v > 0][:4]
    for m in V3_BOOKS[0][3]:
        if len(q) >= 4:
            break
        if m not in q:
            q.append(m)
    return q


def _draw(p, r):
    x = r.random()
    for g in (3, 2, 1):
        if x < p[g]:
            return g
        x -= p[g]
    return 0


def boss_fight(queue, rates, drag, eff, sheets, r):
    """한 번의 보스전. 종이마다: 확률 1−효율로 실수를 보고 버림(종이만 잃음). 아니면 모의실험 등급:
    1페이즈 = 요구 작품 ★g → 피해 g, 다음 요구 / 구겨짐·다른 작품 → 등불 −1, 같은 요구.
    2페이즈(HP ≤ 0) = 용 ★2 이상 승리 / ★1 종이만 잃음 / 그 밖 등불 −1. 등불 0 또는 종이 0 → 패배."""
    hp, lamps, sh, used, qi = V3_BOSS_HP, V3_BOSS_LAMPS, sheets, 0, 0
    while True:
        if sh == 0 or lamps == 0:
            return False, used
        sh -= 1
        used += 1
        if r.random() >= eff:
            continue
        if hp > 0:
            g = _draw(rates[queue[qi]], r)
            if g:
                hp -= g
                qi = (qi + 1) % len(queue)
            else:
                lamps -= 1
        else:
            g = _draw(drag, r)
            if g >= 2:
                return True, used
            if g == 0:
                lamps -= 1


def _boss_stats(p, r, mc, sheets):
    rates = {m: _rates(mc, m, r["sigma"])[0] for m in CATALOGUE}
    rng = random.Random(f"origami-v3-boss-{p}-{sheets}")
    out = [boss_fight(boss_queue(r["sold"]), rates, rates["dragon"], r["eff"], sheets, rng) for _ in range(V3_BOSS_RUNS)]
    return sum(1 for w, _u in out if w) / len(out), sum(u for _w, u in out) / len(out)


def v3_boss(mc=None):
    mc = mc or v3_mc()
    _ok, runs = v3_econ(mc, quiet=True)
    print(f"### boss — HP {V3_BOSS_HP}, 등불 {V3_BOSS_LAMPS}, 보스 종이 {V3_BOSS_SHEETS} (+{V3_OIL_SHEETS} 등불 기름), "
          f"{V3_BOSS_RUNS}회, 시드 `origami-v3-boss-<프로필>-<종이>`. 요구 작품 = 그 프로필 econ 런의 가장 많이 판 4종, "
          f"등급 확률 = errors 모의실험(프로필 σ, 용은 후보 + 용), 효율 = econ과 같음")
    print()
    rows, res = [], {}
    for p, r in runs.items():
        q = boss_queue(r["sold"])
        d = _rates(mc, "dragon", r["sigma"])[0]
        cells = []
        for sh in (V3_BOSS_SHEETS, V3_BOSS_SHEETS + V3_OIL_SHEETS):
            res[(p, sh)] = _boss_stats(p, r, mc, sh)
            cells += [f"{100 * res[(p, sh)][0]:.1f}%", f"{res[(p, sh)][1]:.1f}"]
        rows.append((V3_PROFILE_KO[p], ", ".join(f"`{m}`" for m in q), f"{100 * (d[3] + d[2]):.0f}%", *cells))
    print(_md(("프로필", "요구 작품 (순환)", "용 ★2 이상 (σ)", f"승률 (종이 {V3_BOSS_SHEETS})", "평균 사용 종이",
               f"승률 (종이 {V3_BOSS_SHEETS + V3_OIL_SHEETS}, 기름)", "평균 사용 종이 (기름)"), rows))
    print()
    win = res[("median", V3_BOSS_SHEETS)][0]
    return _gate(V3_BOSS_WIN[0] <= win <= V3_BOSS_WIN[1],
                 f"boss-median-win ({100 * win:.1f}% in {100 * V3_BOSS_WIN[0]:.0f}–{100 * V3_BOSS_WIN[1]:.0f}%)")


# --------------------------------------------------------------- 문서용 표: 가격(§5), 기준 순서(§2), 책 쪽(§3)
def v3_prices():
    print("### prices — 판매가 (R-015 v3). 칸 = ★3 / ★2 / ★1")
    print()
    rows = []
    for m in SELLABLE:
        b = BOOK_OF[m]
        pop = next(d for d in range(1, V3_DAYS + 1) if V3_POPULAR[d - 1] == b)
        nor = next(d for d in range(1, V3_DAYS + 1) if V3_POPULAR[d - 1] != b)
        cell = lambda d, k: " / ".join(str(v3_sale(m, g, d, k)) for g in (3, 2, 1))
        rows.append((f"`{m}`", V3_NAMES[m], V3_BOOKS[b][0], V3_BASE[m], cell(nor, 1), cell(nor, 2), cell(nor, 3), cell(pop, 1),
                     cell(pop, 2), cell(pop, 3)))
    print(_md(("ID", "이름", "책", "기본가", "일반 1번째", "일반 2번째", "일반 3번째 이상", "인기 1번째", "인기 2번째", "인기 3번째 이상"), rows))
    print()
    print(_md(["밤"] + [str(d) for d in range(1, V3_DAYS + 1)], [["인기 책"] + [V3_BOOKS[b][0] for b in V3_POPULAR]]))
    print()


_SYM = [(TQ, "t"), (-TQ, "−t"), (2 * TQ, "2t"), (-2 * TQ, "−2t"), (2 * TQ - 1, "2t−1"), (1 - 2 * TQ, "1−2t")]


def _num(v):
    for x, name in _SYM:
        if abs(v - x) < 5e-7:
            return name
    if abs(v - round(v)) < 1e-9:
        s = str(int(round(v)))
    else:
        s = f"{v:.6f}".rstrip("0").rstrip(".")
    return s.replace("-", "−")


def _pt(q, sp=True):
    return "(" + (", " if sp else ",").join(_num(c) for c in q) + ")"


def v3_book_pages():
    """책마다 [0 목차][1 접기 기호] + 작품마다 [표지, 1단계 … N단계, 완성]. 보스 쪽도 같은 틀(0쪽 = 스승의 메모)."""
    out = []
    for code, name, price, ms in V3_BOOKS + [("boss", BOSS_PAGE[0], 0, BOSS_PAGE[1])]:
        p, start = 2, {}
        for m in ms:
            start[m] = p
            p += len(REF[m]) + 2
        out.append((code, name, price, ms, p, start))
    return out


def v3_steps():
    print("### steps — 기준 접기 순서 (선 = 현재 종이 윤곽 위 접는 선의 두 끝, 자석 = 정확한 입력이 걸리는 R-021 놓기 자석)")
    for m in CATALOGUE:
        txt = V3_TEXT[m]
        assert len(txt) == len(REF[m]), m
        f, c, n, mt = _counts(REF[m])
        book = V3_BOOKS[BOOK_OF[m]][0] if m in BOOK_OF else "보스 쪽"
        print()
        print(f"#### `{m}` {V3_NAMES[m]} — {book}, 동작 {len(REF[m])} (접기 {f} + 접었다 펴기 {c})"
              + (f", 기본가 {V3_BASE[m]}" if m in V3_BASE else ", 팔지 않음"))
        print()
        st, rows = State(), []
        for i, s in enumerate(REF[m], 1):
            _d2, kind = snap(st, s[1], s[2])
            a, b = line_on_paper(st, s)
            if s[0] == "C":
                what, lay = "접었다 펴기", (s[3] if len(s) > 3 else 0)
            else:
                what, lay = ("**산접기**" if len(s) > 3 and s[3] else "접기"), (s[4] if len(s) > 4 else 0)
            rows.append((i, f"{what} {_pt(s[1])} → {_pt(s[2])}", f"**위 {lay}겹**" if lay else "전체",
                         f"{_pt(a, False)}–{_pt(b, False)}", "−" if kind == "-" else kind, txt[i - 1]))
            st = act(st, s)
        print(_md(("단계", "동작", "겹", "선", "자석", "책 설명"), rows))


V3_IDEA = dict(
    plane="v2 그대로(튜토리얼): 가운데 자국 → 위 모서리 둘 → 비스듬한 변 둘 → 반",
    house="v2 그대로: 반 → 자국 둘 → 지붕 둘",
    envelope="비행기 1~3단계: 가운데 자국 → 위 모서리 둘 → 뾰족한 오각형",
    hat="삼각형 → 가운데 자국 → 직각 꼭짓점을 긴 변 너머로",
    pencil="반 → 오른쪽 모서리 둘을 가로 가운데로 → 왼쪽 끝 3cm",
    rocket="가운데 자국 → 오른쪽 위 모서리만 → 비스듬한 변 둘을 자국으로",
    crown="반 → 가운데 자국 → 아래 모서리 둘을 위쪽 변 너머로",
    cup="삼각형 → 두 꼭짓점을 맞은편 변으로 → 직각 꼭짓점을 위로",
    rabbit="삼각형 → 가운데 자국 → 두 꼭짓점을 바깥으로(귀)",
    fox="삼각형 → 두 꼭짓점을 안쪽으로(귀) → 직각 꼭짓점을 긴 변 가운데로",
    cat="삼각형 → 직각 꼭짓점 산접기 → 두 꼭짓점을 안쪽으로(귀)",
    dog="v2 그대로: 삼각형 → 자국 둘 → 귀 둘 → 턱",
    sailboat="삼각형 → 가운데 자국 → 위 1겹만 긴 변 너머로(돛)",
    fish="네 겹 정사각형 → 대각선 자국 → 모서리를 반대쪽 모서리 너머로(꼬리)",
    whale="연 기본형 → 대각선으로 반",
    boat="집의 지붕(자국 없이) → 아래 모서리 둘을 안쪽으로(뱃머리)",
    icecream="연 기본형 → 가로 자국 → 위 꼭짓점을 두 자국의 교차점으로",
    tie="연 기본형 → 가로 자국 → 위 꼭짓점을 아래 꼭짓점 가까이로",
    penguin="연 기본형 → 아래 꼭짓점을 한가운데 너머로(부리)",
    bird="연 기본형 → 대각선으로 반 → 아래 꼭짓점 산접기(머리)",
    blintz="두 대각선 자국 → 네 모서리를 한가운데로",
    tulip="v2 그대로: 다이아몬드 기본형 → 위 2겹 꽃잎 둘",
    star="방석 → 덮개 넷을 위 1겹씩 바깥으로(뿔)",
    cicada="v2 그대로: 다이아몬드 → 자국 둘 → 위 2겹 날개 둘 → 머리 → 옆 둘 산접기",
    dragon="연 → 겹연 → 대각선으로 반 산접기 → 머리(산)·꼬리(골)",
)


def v3_catalogue():
    print("### catalogue — 작품 표 (카탈로그 순서 = 책 순서 = 판정 동점 우선순위). 자유 단계 = 정확한 입력에도 놓기 자석이 걸리지 않는 단계")
    print()
    rows = []
    for i, m in enumerate(CATALOGUE, 1):
        f, c, n, mt = _counts(REF[m])
        st, free = State(), 0
        for s in REF[m]:
            free += snap(st, s[1], s[2])[1] == "-"
            st = act(st, s)
        b = V3_BOOKS[BOOK_OF[m]] if m in BOOK_OF else None
        rows.append((i, f"`{m}`", V3_NAMES[m], f"{b[0]} ({b[2]})" if b else "보스 쪽 (무료)", V3_BASE.get(m, "— (팔지 않음)"),
                     f"{len(REF[m])} ({f} + {c})", n, mt, free, "v2" if m in V2_MODELS else "새", V3_IDEA[m]))
    print(_md(("순서", "ID", "이름", "책 (가격)", "기본가", "동작 (접기 + 접었다 펴기)", "위 N겹", "산접기", "자유 단계", "v2/새", "접기 개요"), rows))
    print()


def v3_books():
    v3_catalogue()
    print("### books — 책 쪽 (R-010 v3). 쪽 = [0 목차][1 접기 기호] + 작품마다 [표지, 1단계 … N단계, 완성]. 펼침 = (짝수, 홀수) 쪽")
    print()
    rows = []
    for code, name, price, ms, total, start in v3_book_pages():
        rows.append((code if code != "boss" else "보스", f"「{name}」", price if code != "boss" else "— (S10에 받음)",
                     ", ".join(f"`{m}` {start[m]}" for m in ms), total, (total + 1) // 2))
    print(_md(("책", "이름", "가격", "작품과 표지 쪽", "쪽 수", "펼침 수"), rows))
    print()
    tot = sum(r[4] for r in v3_book_pages())
    print(f"모든 책 + 보스 쪽 = {tot}쪽")
    print()


# --------------------------------------------------------------- 책 설명 문장 (CONTENT_SPECS §2 "책 설명" 열의 정본, 단계 수 = 동작 수)
# 방향: x 오른쪽, y 앉은 사람에게서 먼 쪽(= 도해의 위). 종이 한 변 20cm(좌표 2). v2 작품 5종은 v2 문장을 그대로 쓴다.
V3_TEXT = {
    "plane": [
        "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요. (Ctrl을 누른 채 놓기)",
        "왼쪽 위 모서리를 가운데 자국 위, 종이 한가운데로 접어요.",
        "오른쪽 위 모서리도 같은 점(왼쪽 모서리 끝)으로 접어요.",
        "왼쪽 비스듬한 변을 가운데 자국에 맞춰 접어요. 접는 선은 위 꼭짓점에서 시작해요.",
        "오른쪽도 똑같이. 모서리를 왼쪽 모서리 끝에 맞춰요.",
        "가운데 자국을 따라 반으로 접어요.",
    ],
    "house": [
        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
        "왼쪽 변을 오른쪽 변에 맞춰 접었다 펴서 가운데 세로 자국을 만들어요(두 겹 함께).",
        "아래쪽 변을 위쪽 변에 맞춰 접었다 펴서 가로 자국을 만들어요.",
        "왼쪽 위 모서리를 접어 내려요. 접는 선이 위쪽 변의 세로 자국 끝과 왼쪽 변의 가로 자국 끝을 지나요.",
        "오른쪽도 똑같이. 지붕 완성!",
    ],
    "envelope": [
        "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요.",
        "왼쪽 위 모서리를 가운데 자국 위, 종이 한가운데로 접어요.",
        "오른쪽 위 모서리도 같은 점(왼쪽 모서리 끝)으로 접어요. 뾰족한 봉투 덮개 완성!",
    ],
    "hat": [
        "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 모자 챙이에요.",
        "삼각형을 반으로 접었다 펴서 가운데 자국을 만들어요. 모자의 한가운데 선이에요.",
        "직각 꼭짓점을 가운데 자국을 따라 긴 변 너머로 접어 올려요. 접는 선은 두 짧은 변 위, 꼭짓점에서 12cm인 곳을 지나요. 고깔모자 완성!",
    ],
    "pencil": [
        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
        "오른쪽 위 모서리를 접어 내려요. 접는 선은 위쪽 변의 오른쪽 끝에서 5cm인 곳과 오른쪽 변 한가운데를 지나요.",
        "오른쪽 아래 모서리도 같은 점(첫 모서리 끝)으로 접어 올려요. 연필 끝이 뾰족해져요.",
        "왼쪽 끝을 3cm 접어 넣어 지우개 쪽을 만들어요. 연필 완성!",
    ],
    "rocket": [
        "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요.",
        "오른쪽 위 모서리만 가운데 자국 위, 종이 한가운데로 접어요. 왼쪽 위 모서리는 그대로!",
        "왼쪽 변 가운데를 가운데 자국 위로 접어요. 접는 선은 위쪽 변 가운데에서 비스듬히 내려가요.",
        "오른쪽 비스듬한 변도 가운데 자국에 맞춰 접어요. 로켓 완성!",
    ],
    "crown": [
        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
        "왼쪽 변을 오른쪽 변에 맞춰 접었다 펴서 가운데 세로 자국을 만들어요. 왕관의 가운데 선이에요.",
        "왼쪽 아래 모서리를 위쪽 변 너머로 접어 올려요. 끝은 가운데 자국에서 6cm, 위쪽 변 위로 2cm에 놓아요(접는 선은 오른쪽 아래 모서리를 지나요).",
        "오른쪽 아래 모서리도 똑같이 가운데 자국 반대쪽 6cm, 위쪽 변 위로 2cm에 놓아요. 왕관 완성!",
    ],
    "cup": [
        "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 컵 입구예요.",
        "왼쪽 위 꼭짓점을 아래쪽 변 위, 직각 꼭짓점에서 8.3cm인 곳으로 접어 내려요.",
        "오른쪽 꼭짓점을 왼쪽 변 위, 2단계 접는 선이 끝나는 점에 맞춰 접어요.",
        "직각 꼭짓점을 접어 올려요. 접는 선은 두 덮개 끝(아래쪽 변 위·왼쪽 변 위의 두 점)을 지나요. 컵 완성!",
    ],
    "rabbit": [
        "대각선으로 반 접어 삼각형을 만들어요.",
        "삼각형을 반으로 접었다 펴서 가운데 자국을 만들어요. 두 귀를 똑같이 세울 기준선이에요.",
        "왼쪽 위 꼭짓점을 바깥으로 접어 귀를 세워요. 접는 선은 짧은 변 위 꼭짓점에서 4cm인 곳부터 긴 변 가운데를 1.4cm 지난 곳까지예요.",
        "오른쪽 꼭짓점도 가운데 자국을 사이에 두고 똑같이 접어요. 토끼 완성!",
    ],
    "fox": [
        "대각선으로 반 접어 삼각형을 만들어요.",
        "왼쪽 위 꼭짓점을 안쪽 아래로 접어 귀를 만들어요. 접는 선은 짧은 변 위 꼭짓점에서 9cm인 곳부터 긴 변 위 꼭짓점에서 8.5cm인 곳까지예요.",
        "오른쪽 꼭짓점도 똑같이 안쪽으로 접어요.",
        "직각 꼭짓점을 긴 변 한가운데까지 접어 올려 얼굴을 만들어요. 여우 완성!",
    ],
    "cat": [
        "대각선으로 반 접어 삼각형을 만들어요.",
        "직각 꼭짓점을 뒤로 산접기해요. 접는 선은 두 짧은 변 위, 꼭짓점에서 6cm인 곳을 지나요.",
        "왼쪽 위 꼭짓점을 안쪽으로 접어 귀를 만들어요. 접는 선은 짧은 변 위 꼭짓점에서 6cm인 곳부터 긴 변 위 꼭짓점에서 5.1cm인 곳까지예요.",
        "오른쪽 꼭짓점도 똑같이 접어요. 고양이 완성!",
    ],
    "dog": [
        "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 강아지 머리 윗선이에요.",
        "삼각형을 반으로 접었다 펴서 가운데 자국을 만들어요.",
        "아래 꼭짓점을 긴 변 가운데에 맞춰 접었다 펴서 가로 자국을 만들어요.",
        "왼쪽 꼭짓점을 바깥 아래로 접어 귀를 만들어요. 접는 선은 짧은 변 위 꼭짓점에서 5.8cm 지점부터 긴 변 가운데 바로 옆(0.5cm)까지.",
        "오른쪽 귀도 똑같이.",
        "아래 꼭짓점을 두 자국이 만나는 점까지 접어 올려 턱을 만들어요.",
    ],
    "sailboat": [
        "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 배 바닥이에요.",
        "삼각형을 반으로 접었다 펴서 가운데 자국(돛대)을 만들어요.",
        "맨 위 1겹만 집어 직각 꼭짓점을 가운데 자국을 따라 긴 변 너머로 접어요. 접는 선은 두 짧은 변 위, 꼭짓점에서 13.6cm인 곳을 지나요. 아래 겹은 그대로 — 돛단배 완성!",
    ],
    "fish": [
        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요.",
        "오른쪽 변을 왼쪽 변에 맞춰 한 번 더 반으로 접어요. 작은 정사각형이 돼요.",
        "작은 정사각형의 왼쪽 위 모서리를 오른쪽 아래 모서리에 맞춰 접었다 펴요. 왼쪽 아래에서 오른쪽 위로 가는 대각선 자국이 꼬리의 가운데 선이에요.",
        "왼쪽 아래 모서리를 대각선 자국을 따라 반대쪽 모서리 너머까지 접어 꼬리를 만들어요. 접는 선은 오른쪽 변의 아래에서 3cm, 위쪽 변의 왼쪽에서 3cm인 곳을 지나요. 물고기 완성!",
    ],
    "whale": [
        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요. 왼쪽 아래에서 오른쪽 위로 가는 자국이 생겨요.",
        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
        "아래쪽 변도 대각선 자국에 맞춰 접어요. 모서리 끝이 첫 모서리 끝과 만나요. 연 모양(연 기본형)이에요.",
        "연을 대각선 자국을 따라 반으로 접어요. 오른쪽 옆 꼭짓점을 위쪽 옆 꼭짓점에 맞춰요. 고래 완성!",
    ],
    "boat": [
        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
        "왼쪽 위 모서리를 접어 내려요. 끝을 왼쪽 변에서 4cm, 아래쪽 변에서 2cm인 곳에 놓아요(접는 선은 위쪽 변 가운데를 지나요).",
        "오른쪽 위 모서리도 똑같이 접어 내려요. 지붕 모양이 돼요.",
        "왼쪽 아래 모서리를 안쪽 위로 접어 뱃머리를 만들어요. 접는 선은 아래쪽 변의 왼쪽 끝에서 6.5cm인 곳을 지나 대각선 방향으로 가요.",
        "오른쪽 아래 모서리도 똑같이 접어요. 통통배 완성!",
    ],
    "icecream": [
        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
        "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
        "위 꼭짓점(오른쪽 위 모서리)을 아래 꼭짓점에 맞춰 접었다 펴요. 가로지르는 자국이 대각선 자국과 만나는 점이 다음 단계의 기준점이에요.",
        "위 꼭짓점을 두 자국이 만나는 점까지 접어 내려요. 아이스크림 완성!",
    ],
    "tie": [
        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
        "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
        "위 꼭짓점을 아래 꼭짓점에 맞춰 접었다 펴서 가로지르는 자국을 만들어요.",
        "위 꼭짓점을 대각선 자국을 따라 아래 꼭짓점 2.8cm 앞까지 접어 내려요. 접는 선은 가로 자국보다 1.4cm 위에 나란히 지나요. 넥타이 완성!",
    ],
    "penguin": [
        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
        "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
        "아래 꼭짓점을 대각선 자국을 따라 접어 올려 부리를 만들어요. 끝은 대각선 자국 위, 종이 한가운데에서 2.8cm 더 간 곳이에요. 펭귄 완성!",
    ],
    "bird": [
        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
        "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
        "연을 대각선 자국을 따라 반으로 접어요. 오른쪽 옆 꼭짓점을 위쪽 옆 꼭짓점에 맞춰요.",
        "아래 꼭짓점을 뒤로 산접기해 머리를 만들어요. 끝은 대각선 자국 위, 종이 한가운데에서 1.4cm 더 간 곳이에요. 새 완성!",
    ],
    "blintz": [
        "왼쪽 아래 모서리를 오른쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 접었다 펴요. 두 자국이 만나는 점이 종이 한가운데예요.",
        "왼쪽 아래 모서리를 한가운데 점으로 접어요.",
        "오른쪽 아래 모서리도 한가운데로.",
        "오른쪽 위 모서리도 한가운데로.",
        "왼쪽 위 모서리도 한가운데로. 방석 완성!",
    ],
    "tulip": [
        "대각선으로 반 접어 삼각형을 만들어요.",
        "왼쪽 위 꼭짓점을 직각 꼭짓점에 맞춰 접어요.",
        "오른쪽 꼭짓점도 같은 점으로. 작은 정사각형(다이아몬드 기본형)이 돼요.",
        "맨 위 덮개(2겹)만 집어서 끝을 오른쪽 바깥으로 접어 꽃잎을 만들어요. 접는 선은 오른쪽 아래 꼭짓점에서 가운데 대각선 위 (−0.3,−0.3)(꼭짓점 C에서 대각선을 따라 9.9cm)을 지나요. 아래 바닥은 그대로!",
        "남은 덮개(2겹)도 똑같이. 접는 선은 왼쪽 위 꼭짓점과, 첫 꽃잎 접는 선이 대각선과 만난 점을 지나요.",
    ],
    "star": [
        "왼쪽 아래 모서리를 오른쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 접었다 펴요. 두 자국이 만나는 점이 종이 한가운데예요.",
        "왼쪽 아래 모서리를 한가운데 점으로 접어요.",
        "오른쪽 아래 모서리도 한가운데로.",
        "오른쪽 위 모서리도 한가운데로.",
        "왼쪽 위 모서리도 한가운데로. 방석 기본형이에요.",
        "가운데에서 맨 위 1겹(마지막에 접은 덮개)만 집어 끝을 왼쪽 위 바깥으로 접어 별의 첫 뿔을 만들어요. 접는 선은 덮개 바깥 변과 나란히, 변에서 0.85cm 안쪽이에요.",
        "다음 덮개도 맨 위 1겹만 집어 오른쪽 위 바깥으로 똑같이 접어요.",
        "다음 덮개는 오른쪽 아래 바깥으로.",
        "마지막 덮개는 왼쪽 아래 바깥으로. 별 완성!",
    ],
    "cicada": [
        "대각선으로 반 접어 삼각형.",
        "왼쪽 위 꼭짓점을 직각 꼭짓점 C에 맞춰요.",
        "오른쪽 꼭짓점도 C로. 다이아몬드 기본형.",
        "다이아몬드를 대각선으로 반 접었다 펴서 몸통 가운데 자국을 만들어요.",
        "왼쪽 변을 오른쪽 변에 맞춰 접었다 펴서 세로 자국을 만들어요. 두 자국이 가운데 (−0.5,−0.5)에서 만나요(9·10단계 기준점).",
        "맨 위 덮개(2겹)만 집어 끝 C를 오른쪽 바깥으로 접어 날개를 만들어요. 접는 선은 오른쪽 아래 꼭짓점에서 대각선 자국 위 (−0.38,−0.38)(C에서 대각선을 따라 8.8cm)을 지나요. 아래 바닥은 그대로!",
        "남은 덮개(2겹)로 반대쪽 날개. 접는 선은 왼쪽 위 꼭짓점과, 첫 날개 선이 대각선 자국과 만난 점을 지나요.",
        "머리: 바닥에 남은 C 끝을 두 날개 선이 만난 점까지 접어 올려요.",
        "왼쪽 옆 꼭짓점을 뒤로 접어 두 자국이 만나는 가운데 점에 맞춰요.",
        "오른쪽 옆도 뒤로 같은 점에 맞춰요. 매미 완성!",
    ],
    "dragon": [
        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
        "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
        "오른쪽 옆 꼭짓점을 대각선 자국 위로 접어요. 이번 접는 선은 위 꼭짓점(오른쪽 위 모서리)에서 시작해요.",
        "위쪽 옆 꼭짓점도 같은 점으로 접어요. 길쭉한 겹연이 돼요.",
        "겹연을 대각선 자국을 따라 뒤로 반 산접기해요. 4단계 접는 선 끝을 맞은편 끝에 맞춰요.",
        "아래 꼭짓점을 뒤로 산접기해 머리를 만들어요. 끝은 대각선 자국 위, 종이 한가운데 1.4cm 앞이에요.",
        "위 꼭짓점을 앞으로 접어 꼬리를 만들어요. 끝은 대각선 자국 위, 한가운데 1.4cm 앞이에요. 스승의 용 완성!",
    ],
}


# =============================================================== 실행
V2_MODES = {"v2-econ": econ, "v2-steps": steps, "v2-recog": recognition, "v2-errors": errors, "v2-shortcut": shortcut}
V3_MODES = ("all", "recog", "shortcut", "errors", "confusion", "econ", "boss", "steps", "books")


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    mode = args[0] if args else "all"
    if mode == "v2":
        for k in ("v2-econ", "v2-steps", "v2-recog", "v2-errors", "v2-shortcut"):
            if np is None and k != "v2-econ":
                break
            V2_MODES[k]()
        return 0
    if mode in V2_MODES:
        if np is None and mode != "v2-econ":
            print("numpy 없음: 판정 검증 생략")
            return 1
        V2_MODES[mode]()
        return 0
    if mode not in V3_MODES:
        print("모드: " + " | ".join(V3_MODES + tuple(V2_MODES) + ("v2",)))
        return 2
    if np is None:
        print("numpy 없음: v3 검증은 numpy가 필요하다")
        return 1
    ok = True
    if mode in ("all", "steps"):
        v3_steps()
    if mode in ("all", "books"):
        v3_books()
    if mode in ("all", "recog"):
        ok &= v3_recog()
    if mode in ("all", "shortcut"):
        ok &= v3_shortcut()
    mc = v3_mc() if mode in ("all", "errors", "confusion", "econ", "boss") else None
    if mode in ("all", "errors"):
        ok &= v3_errors(mc)
    if mode in ("all", "confusion"):
        ok &= v3_confusion(mc)
    if mode in ("all", "econ"):
        v3_prices()
        ok &= v3_econ(mc)[0]
    if mode in ("all", "boss"):
        ok &= v3_boss(mc)
    print("ALL PASS" if ok else "SOME GATES FAILED")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
