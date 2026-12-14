using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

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
        /// The HUD log (F-024 "로그 최근 4줄"): the last <paramref name="lines"/> lines of <c>World.Log</c>; when the last step was
        /// rejected (its line is not stored in the world, R-029) its reason line is the newest line (F-024 AC-03) — unless that step is
        /// <paramref name="silentReject"/> (F-027 4 quiet rejection: bumping a wall, clicking an unknown cell — no line, no sound, 058).
        /// </summary>
        public static string LogText(GameSession session, int lines, StepResult silentReject = null)
        {
            if (session == null || lines <= 0) return string.Empty;
            IReadOnlyList<LogLine> log = session.World.Log.Lines;
            string reject = silentReject != null && ReferenceEquals(session.LastResult, silentReject) ? null : RejectLine(session.LastResult);
            int fromWorld = reject != null ? lines - 1 : lines;
            var sb = new StringBuilder();
            for (int i = System.Math.Max(0, log.Count - fromWorld); i < log.Count; i++)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(log[i].Text);
            }
            if (reject != null)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(reject);
            }
            return sb.ToString();
        }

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
}
