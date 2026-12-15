using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// HUD texts and the light-gauge band (F-024 HUD list, R-011). Pure functions over Core state — names from the content, log
    /// and reject lines from Core's LogWriter (<c>World.Log</c> and the rejected step's LogLine, R-029/F-024 AC-03).
    /// </summary>
    public static class HudTexts
    {
        public const int DefaultLightMax = 500, DefaultLightDim = 150;
        public const string EmptySlot = "빈 자리";

        public static int LightMax(ContentDb db) => Balance(db, "lightMax", DefaultLightMax);

        public static int LightDim(ContentDb db) => Balance(db, "lightDim", DefaultLightDim);

        /// <summary>R-011: 0 → Out ("꺼져감"), ≤ lightDim (balance.json, default 150) → Dim ("희미함", yellow), else Normal.</summary>
        public static LightBand Band(World w)
        {
            if (w.Light <= 0) return LightBand.Out;
            return w.Light <= LightDim(w.Content) ? LightBand.Dim : LightBand.Normal;
        }

        /// <summary>F-024: the gauge fill — Normal pale light, Dim yellow; Out has no fill (red track, <see cref="LightFrameStyle"/>).</summary>
        public static int LightFillStyle(World w) => Band(w) == LightBand.Dim ? UiStyles.FillLightDim : UiStyles.FillLight;

        public static int LightFrameStyle(World w) => Band(w) == LightBand.Out ? UiStyles.BarFrameDanger : UiStyles.BarFrame;

        public static float LightFill(World w)
        {
            int max = LightMax(w.Content);
            return max > 0 ? Clamp01(w.Light / (float)max) : 0f;
        }

        /// <summary>"빛 420/500", "빛 80/500 · 희미함", "빛 0/500 · 꺼져감".</summary>
        public static string LightText(World w)
        {
            string s = "빛 " + Num(w.Light) + "/" + Num(LightMax(w.Content));
            switch (Band(w))
            {
                case LightBand.Dim: return s + " · 희미함";
                case LightBand.Out: return s + " · 꺼져감";
                default: return s;
            }
        }

        /// <summary>Experience toward the next level (R-012 need(L)); at the max level the bar is full.</summary>
        public static float ExpFill(World w, Creature hero)
        {
            if (hero == null) return 0f;
            if (hero.Level >= w.Content.Progression.MaxLevel) return 1f;
            int need = w.Content.NeedExp(hero.Level);
            return need > 0 ? Clamp01(hero.Exp / (float)need) : 0f;
        }

        /// <summary>"경험치 3/10" or "경험치 최대 (Lv 20)".</summary>
        public static string ExpText(World w, Creature hero)
        {
            if (hero == null) return "경험치 —";
            if (hero.Level >= w.Content.Progression.MaxLevel) return "경험치 최대 (Lv " + Num(hero.Level) + ")";
            return "경험치 " + Num(hero.Exp) + "/" + Num(w.Content.NeedExp(hero.Level));
        }

        /// <summary>Member card first line: "불씨톨 Lv 3" (the hero gets a "주인공" tag).</summary>
        public static string MemberLine(World w, Creature c)
        {
            string name = c.Species != null ? c.Species.Name : c.SpeciesId;
            string line = name + "  Lv " + Num(c.Level);
            return c.Side == Side.Hero ? line + "  · 주인공" : line;
        }

        public static string HpText(Creature c) => "HP " + Num(c.Hp) + "/" + Num(c.MaxHp);

        public static float HpFill(Creature c)
        {
            int max = c.MaxHp;
            return max > 0 ? Clamp01(c.Hp / (float)max) : 0f;
        }

        /// <summary>HP ≤ 25 % → orange fill, else green.</summary>
        public static int HpFillStyle(Creature c) => c.Hp * 4 <= c.MaxHp ? UiStyles.FillHpLow : UiStyles.FillHp;

        /// <summary>"매듭: 단단 매듭" or null.</summary>
        public static string KnotText(World w, Creature c) => c.KnotId == null ? null : "매듭: " + Texts.ItemName(w, c.KnotId);

        /// <summary>"3층 · 이끼 굴" (boss floors: " · 보스").</summary>
        public static string FloorText(World w)
        {
            FloorState f = w.Floor;
            if (f == null) return "—";
            string region = f.RegionId != null && w.Content.TryGetRegion(f.RegionId, out RegionDef r) ? r.Name : null;
            string s = Num(f.Number) + "층";
            if (region != null) s += " · " + region;
            if (f.Kind == FloorKind.Boss) s += " · 보스";
            return s;
        }

        // ---- 067 (P-53, P-57, P-60, P-61): CONTENT §16.7 tooltip / tag lines — the keys bound now (F-027 5) ----
        public const string TipWait = "기다리기 ({키:기다리기/발밑 줍기}) · 길게: 쉬기", TipRest = "쉬기 ({키:쉬기})", TipSearch = "찾기 ({키:찾기})",
                            TipBag = "가방 ({키:가방})", TipMenu = "메뉴 (Esc)", TipParty = "파티 ({키:파티 창})", TipLog = "로그 ({키:로그})",
                            TipStairs = "내려가기 ({키:내려가기})", TipResume = "이어 가기 ({키:이어 가기})", BusyText = "아무 키: 멈추기";

        /// <summary>The toolbar button's §16.7 tooltip with the bound keys.</summary>
        public static string ToolTip(string buttonName, KeyMap keys)
        {
            keys = keys ?? KeyMap.Default();
            switch (buttonName)
            {
                case UiNames.HudBtnWait: return keys.Format(TipWait);
                case UiNames.HudBtnRest: return keys.Format(TipRest);
                case UiNames.HudBtnSearch: return keys.Format(TipSearch);
                case UiNames.HudBtnBag: return keys.Format(TipBag);
                case UiNames.HudBtnMenu: return TipMenu;
                default: return null;
            }
        }

        /// <summary>"{기술 이름} ({키:기술 n}) · 우클릭: 정보"; empty slot → null.</summary>
        public static string MoveTip(World w, Creature hero, int slot, KeyMap keys)
        {
            string id = MoveId(hero, slot);
            if (id == null || !w.Content.TryGetMove(id, out MoveDef m)) return null;
            return (keys ?? KeyMap.Default()).Format(m.Name + " ({키:기술 " + Num(slot) + "}) · 우클릭: 정보");
        }

        /// <summary>
        /// The skill info panel lines (F-027 6, P-53, review 067 F-2): the F-026 learn-window columns one per line — name, element,
        /// "위력 n", "거리 n", "재사용 n턴", each effect — then "재사용까지 n턴" while the move cools down. Empty slot → null.
        /// </summary>
        public static IReadOnlyList<string> MoveInfoLines(World w, Creature hero, int slot)
        {
            string id = MoveId(hero, slot);
            if (id == null || !w.Content.TryGetMove(id, out MoveDef _)) return null;
            var lines = new List<string>(LearnChoiceWindow.MoveColumns(w.Content, id));
            int wait = CooldownTurns(w, hero, id);
            if (wait > 0) lines.Add("재사용까지 " + Num(wait) + "턴");
            return lines;
        }

        /// <summary>The skill info panel text: <see cref="MoveInfoLines"/> joined by new lines (empty slot → null).</summary>
        public static string MoveInfo(World w, Creature hero, int slot)
        {
            IReadOnlyList<string> lines = MoveInfoLines(w, hero, slot);
            return lines == null ? null : string.Join("\n", lines);
        }

        public static string DangerTip(int n, KeyMap keys) => (keys ?? KeyMap.Default()).Format("보이는 적 " + Num(n) + " ({키:공격 대상 바꾸기})");

        public static string AttackTip(string name, KeyMap keys) => (keys ?? KeyMap.Default()).Format("공격: " + name + " ({키:다가가 공격})");

        public static string LootTip(string name, KeyMap keys) => (keys ?? KeyMap.Default()).Format("줍기: " + name + " ({키:줍기})");

        /// <summary>P-60 floor mark tooltip "{지역 이름} {N}층" (no region → "{N}층").</summary>
        public static string FloorTip(World w)
        {
            FloorState f = w.Floor;
            if (f == null) return null;
            string region = f.RegionId != null && w.Content.TryGetRegion(f.RegionId, out RegionDef r) ? r.Name : null;
            return region != null ? region + " " + Num(f.Number) + "층" : Num(f.Number) + "층";
        }

        /// <summary>P-55 status tooltip: the name, then "남은 n턴" or "남은 행동 n번" (unknown remaining → the name only).</summary>
        public static string StatusTip(string name, int remaining, bool countsActions) => StatusTip(name, null, remaining, countsActions, null);

        /// <summary>
        /// P-55 status tooltip (review 067 F-16 b): the name line in the good / bad colour (<see cref="TipColour"/> marker: good #8FE3FF,
        /// bad #FFA04A; <paramref name="bad"/> null → no colour), the effect line when there is one (<see cref="StatusEffect"/>), then
        /// "남은 n턴" / "남은 행동 n번" (unknown remaining → no line).
        /// </summary>
        public static string StatusTip(string name, bool? bad, int remaining, bool countsActions, string effect)
        {
            var sb = new StringBuilder();
            if (bad.HasValue) sb.Append(TipColour(bad.Value ? UiPalette.StatusBad : UiPalette.StatusGood));
            sb.Append(name);
            if (!string.IsNullOrEmpty(effect)) sb.Append('\n').Append(effect);
            if (remaining > 0) sb.Append('\n').Append(countsActions ? "남은 행동 " + Num(remaining) + "번" : "남은 " + Num(remaining) + "턴");
            return sb.ToString();
        }

        /// <summary>
        /// The tooltip line-colour marker "[#RRGGBB]" (P-55): a tooltip line that starts with it is drawn in that colour; the
        /// <see cref="TooltipLayer"/> removes it from the shown text (<see cref="TooltipLayer.Plain"/>).
        /// </summary>
        public static string TipColour(UnityEngine.Color32 c) => "[#" + c.r.ToString("X2", CultureInfo.InvariantCulture) +
                                                              c.g.ToString("X2", CultureInfo.InvariantCulture) + c.b.ToString("X2", CultureInfo.InvariantCulture) + "]";

        /// <summary>
        /// P-55 effect line of a status from its R-009 numbers (CONTENT §4): tick damage / heal "턴마다 최대 HP n% 피해|회복", "민첩 −n",
        /// "행동 비용 ×k", "공격 ×k", "방어 ×k", "풀린 뒤 면역 n턴". No numbers (꽁꽁, 꾸벅잠, 겁먹음) → null (the line is left out).
        /// </summary>
        public static string StatusEffect(StatusDef def)
        {
            if (def == null || def.Params == null || def.Params.Count == 0) return null;
            var parts = new List<string>();
            if (def.Params.TryGetValue("tickPct", out int tick)) parts.Add("턴마다 최대 HP " + Num(tick) + "% " + (def.IsBad ? "피해" : "회복"));
            if (def.Params.TryGetValue("agiDelta", out int agi)) parts.Add("민첩 " + (agi < 0 ? "−" + Num(-agi) : "+" + Num(agi)));
            if (def.Params.TryGetValue("costPct", out int cost)) parts.Add("행동 비용 ×" + Ratio(cost));
            if (def.Params.TryGetValue("atkPct", out int atk)) parts.Add("공격 ×" + Ratio(atk));
            if (def.Params.TryGetValue("defPct", out int dfn)) parts.Add("방어 ×" + Ratio(dfn));
            if (def.Params.TryGetValue("immuneTurns", out int imm)) parts.Add("풀린 뒤 면역 " + Num(imm) + "턴");
            return parts.Count == 0 ? null : string.Join(" · ", parts);
        }

        private static string Ratio(int pct) => (pct / 100f).ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>The time as the HUD pixel number (P-52): "12.5".</summary>
        public static string TimeNumber(World w) => w.Now.ToString();

        public static string TimeText(World w) => "시각 " + w.Now;

        /// <summary>
        /// Move slot <paramref name="slot"/> (1..3): "1  불티 튕기기" + second line "위력 6 · 거리 4" (the element is the slot's colour
        /// icon; short so it fits the 1024-wide slot, review 016 W-5), or "재사용까지 2턴" while the
        /// cooldown runs (F-024 "재사용 남은 턴 숫자" — turns = ceil(remaining quarters / 4)); an empty slot "1  —".
        /// </summary>
        public static string MoveText(World w, Creature hero, int slot)
        {
            string id = MoveId(hero, slot);
            if (id == null || !w.Content.TryGetMove(id, out MoveDef m)) return Num(slot) + "  —";
            string head = Num(slot) + "  " + m.Name;
            int wait = CooldownTurns(w, hero, id);
            if (wait > 0) return head + "\n재사용까지 " + Num(wait) + "턴";
            return head + "\n위력 " + Num(m.Power) + " · 거리 " + Num(m.Range);
        }

        /// <summary>The move id in slot 1..3; empty / out of range / no hero → null.</summary>
        public static string MoveId(Creature hero, int slot)
        {
            if (hero == null || slot < 1 || slot > hero.MoveSlots.Count) return null;
            return hero.MoveSlots[slot - 1];
        }

        /// <summary>Whole turns until the move is ready (0 = ready).</summary>
        public static int CooldownTurns(World w, Creature hero, string moveId)
        {
            if (hero == null || moveId == null) return 0;
            int q = (hero.CooldownReadyAt(moveId) - w.Now).Quarters;
            return q <= 0 ? 0 : (q + GameTime.QuartersPerTurn - 1) / GameTime.QuartersPerTurn;
        }

        /// <summary>"모드: 따라와" + second line: the focus target ("집중: 흙강아지") or the keys.</summary>
        public static string ModeText(World w)
        {
            string mode;
            switch (w.Party.Mode)
            {
                case PartyMode.Fight: mode = "싸워"; break;
                case PartyMode.Hold: mode = "기다려"; break;
                default: mode = "따라와"; break;
            }
            string second = "F1·F2·F3";
            if (w.Party.FocusId.HasValue)
            {
                Creature t = w.Get(w.Party.FocusId.Value);
                if (t != null) second = "집중: " + (t.Species != null ? t.Species.Name : t.SpeciesId);
            }
            return "모드: " + mode + "\n" + second;
        }

        /// <summary>
        /// The HUD log (F-024 "로그 최근 4줄") as text: the lines of <see cref="LogLines"/> joined with '\n' (merged repeats "×n",
        /// P-19 — display only). No session → empty.
        /// </summary>
        public static string LogText(GameSession session, int lines, NoticeBoard notices = null)
        {
            IReadOnlyList<HudLogLine> list = LogLines(session, lines, notices);
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(list[i].Text);
            }
            return sb.ToString();
        }

        /// <summary>P-19 repeat suffix: " ×n".</summary>
        public const string RepeatMark = " \u00D7";

        /// <summary>
        /// The HUD log lines (F-024, P-19, 060): <c>World.Log</c> with consecutive identical texts merged into one "<c>text ×n</c>"
        /// line (display only — the log keeps every line), the last <paramref name="lines"/> of them, and as the newest line the
        /// Runtime notice of <paramref name="notices"/> (059, IC-21d: reject reason → Reject colour, other notices → System colour).
        /// Each line carries its P-19 category colour.
        /// </summary>
        public static IReadOnlyList<HudLogLine> LogLines(GameSession session, int lines, NoticeBoard notices = null)
        {
            if (session == null || lines <= 0) return new List<HudLogLine>();
            IReadOnlyList<LogLine> log = session.World.Log.Lines;
            var texts = new string[log.Count];
            var cats = new LogCategory[log.Count];
            for (int i = 0; i < log.Count; i++)
            {
                texts[i] = log[i].Text;
                cats[i] = log[i].Category;
            }
            return MergeLines(texts, cats, lines, notices?.Current, notices != null && notices.IsReject);
        }

        /// <summary>
        /// The pure part of <see cref="LogLines"/>: stored lines (<paramref name="texts"/> oldest first, <paramref name="categories"/> the
        /// same length) merged — consecutive identical texts become one "<c>text ×n</c>" line with the newest one's category — the
        /// last <paramref name="lines"/> display lines, then <paramref name="notice"/> (if any) as the newest line (Reject colour when
        /// <paramref name="noticeIsReject"/>, else System). Null lists → empty.
        /// </summary>
        public static IReadOnlyList<HudLogLine> MergeLines(IReadOnlyList<string> texts, IReadOnlyList<LogCategory> categories, int lines,
                                                           string notice = null, bool noticeIsReject = false)
        {
            var result = new List<HudLogLine>();
            if (texts == null || categories == null || lines <= 0) return result;
            int count = Math.Min(texts.Count, categories.Count);
            int fromWorld = notice != null ? lines - 1 : lines;
            // Merge from the newest backwards until enough display lines are found.
            var merged = new List<HudLogLine>();
            int i = count - 1;
            while (i >= 0 && merged.Count < fromWorld)
            {
                string line = texts[i];
                int n = 1;
                while (i - n >= 0 && string.Equals(texts[i - n], line, StringComparison.Ordinal)) n++;
                string text = n > 1 ? line + RepeatMark + n.ToString(CultureInfo.InvariantCulture) : line;
                merged.Add(new HudLogLine(text, LogColour(categories[i]), categories[i]));
                i -= n;
            }
            for (int k = merged.Count - 1; k >= 0; k--) result.Add(merged[k]);
            if (notice != null)
            {
                LogCategory c = noticeIsReject ? LogCategory.Reject : LogCategory.System;
                result.Add(new HudLogLine(notice, LogColour(c), c));
            }
            return result;
        }

        /// <summary>P-19 category colours.</summary>
        public static UnityEngine.Color32 LogColour(LogCategory c)
        {
            switch (c)
            {
                case LogCategory.Combat: return Hex(0xF2E6D8);
                case LogCategory.Status: return Hex(0xFFB060);
                case LogCategory.Growth: return Hex(0xB6F27A);
                case LogCategory.Party: return Hex(0x7FE0C8);
                case LogCategory.Item: return Hex(0xFFE27A);
                case LogCategory.Trap: return Hex(0xFF9A3C);
                case LogCategory.Floor: return Hex(0xC9B8FF);
                case LogCategory.Boss: return Hex(0xFF6B5A);
                case LogCategory.Reject: return Hex(0xFF8A7A);
                default: return Hex(0xC8D0E0);
            }
        }

        private static UnityEngine.Color32 Hex(uint rgb) => new UnityEngine.Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);

        /// <summary>The reason line of a rejected step (its Reject LogLine, else <c>Texts.Reject</c>); accepted / null → null.</summary>
        public static string RejectLine(StepResult r)
        {
            if (r == null || r.Accepted) return null;
            for (int i = r.Events.Count - 1; i >= 0; i--)
            {
                if (r.Events[i] is LogLineEvent l && l.Category == LogCategory.Reject && !string.IsNullOrEmpty(l.Text)) return l.Text;
            }
            string t = Texts.Reject(r.Reject);
            return string.IsNullOrEmpty(t) ? null : t;
        }

        private static int Balance(ContentDb db, string key, int fallback) =>
            db != null && db.Balance != null && db.Balance.All.TryGetValue(key, out int v) ? v : fallback;

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        private static string Num(int v) => v.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>One HUD log line (P-19): its text (merged repeats "×n"), colour and category.</summary>
    public readonly struct HudLogLine
    {
        public HudLogLine(string text, UnityEngine.Color32 colour, LogCategory category)
        {
            Text = text;
            Colour = colour;
            Category = category;
        }

        public string Text { get; }
        public UnityEngine.Color32 Colour { get; }
        public LogCategory Category { get; }

        public override string ToString() => Category + ": " + Text;
    }
}
