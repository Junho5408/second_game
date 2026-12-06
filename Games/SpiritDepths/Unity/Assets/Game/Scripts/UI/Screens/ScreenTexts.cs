using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Korean texts of the title, starter and result screens (pure functions over Core state — names come from the content, the
    /// death cause from <c>Run.DeathCause</c>, no rule is recomputed). IP rule: only our own names.
    /// </summary>
    public static class ScreenTexts
    {
        public const string GameTitle = "스피릿 뎁스";
        public const string GameSubtitle = "꺼져 가는 빛샘을 되살리러";
        public const string None = "없음";
        public const string Dash = "—";

        /// <summary>F-001 result: 승리 / 패배 / 포기 (None → "진행 중").</summary>
        public static string Outcome(RunResult r)
        {
            switch (r)
            {
                case RunResult.Victory: return "승리!";
                case RunResult.Defeat: return "패배";
                case RunResult.Abandon: return "포기";
                default: return "진행 중";
            }
        }

        /// <summary>
        /// The seven F-001 result items in IC-18 order: outcome, floor reached, hero species · Lv, total time, last allies, death
        /// cause, seed. Floor reached = max(Run.MaxFloorReached, current floor). Last allies = Run.FinalAllySpeciesIds (empty →
        /// "없음", F-001 AC-08). The cause of a victory is "—".
        /// </summary>
        public static string[] ResultLines(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            ContentDb db = w.Content;
            RunInfo run = w.Run;
            int floor = Math.Max(run.MaxFloorReached, w.Floor != null ? w.Floor.Number : 0);
            Creature hero = w.Hero;
            string heroText = hero != null
                ? SpeciesName(db, hero.SpeciesId) + " Lv " + Num(hero.Level)
                : SpeciesName(db, run.StarterId);
            string cause = run.Result == RunResult.Victory ? Dash : (run.DeathCause ?? Dash);
            return new[]
            {
                Outcome(run.Result),
                "도달 층   " + Num(floor) + "층",
                "주인공   " + heroText,
                "총 시각   " + w.Now,
                "마지막 동료   " + AllyList(db, run.FinalAllySpeciesIds),
                "사인   " + cause,
                "시드   " + run.Seed.ToString(CultureInfo.InvariantCulture),
            };
        }

        /// <summary>Species names joined with ", "; empty → "없음".</summary>
        public static string AllyList(ContentDb db, IReadOnlyList<string> speciesIds)
        {
            if (speciesIds == null || speciesIds.Count == 0) return None;
            var sb = new StringBuilder();
            for (int i = 0; i < speciesIds.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(SpeciesName(db, speciesIds[i]));
            }
            return sb.ToString();
        }

        /// <summary>Content name; unknown / null id → the id itself (or "?").</summary>
        public static string SpeciesName(ContentDb db, string speciesId)
        {
            if (speciesId == null) return "?";
            return db != null && db.TryGetSpecies(speciesId, out SpeciesDef d) ? d.Name : speciesId;
        }

        public static string ElementName(ContentDb db, string elementId)
        {
            if (elementId == null) return "?";
            return db != null && db.TryGetElement(elementId, out ElementDef e) ? e.Name : elementId;
        }

        /// <summary>
        /// Starter card text (F-001 "이름·속성·능력치·첫 기술"): element, Lv 1 stats (R-005 level value — the hero has no wild
        /// correction), the moves known at Lv 1 (learnset level ≤ 1) with element · power · range · cooldown.
        /// </summary>
        public static string StarterInfo(ContentDb db, SpeciesDef s)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (s == null) throw new ArgumentNullException(nameof(s));
            var sb = new StringBuilder();
            sb.Append("속성: ").Append(ElementName(db, s.ElementId)).Append('\n');
            sb.Append("HP ").Append(Num(StatCalculator.LevelValue(s, StatKind.Hp, 1)))
              .Append(" · 공격 ").Append(Num(StatCalculator.LevelValue(s, StatKind.Atk, 1)))
              .Append(" · 방어 ").Append(Num(StatCalculator.LevelValue(s, StatKind.Def, 1)))
              .Append(" · 민첩 ").Append(Num(StatCalculator.LevelValue(s, StatKind.Agi, 1)));
            int shown = 0;
            for (int i = 0; i < s.Learnset.Count && shown < 3; i++)
            {
                LearnEntry e = s.Learnset[i];
                if (e.Level > 1 || !db.TryGetMove(e.MoveId, out MoveDef m)) continue;
                sb.Append('\n').Append(shown == 0 ? "첫 기술: " : "기술: ").Append(m.Name);
                sb.Append("\n(").Append(ElementName(db, m.ElementId)).Append(" · 위력 ").Append(Num(m.Power))
                  .Append(" · 사거리 ").Append(Num(m.Range)).Append(" · 재사용 ").Append(Num(m.Cooldown)).Append(')');
                shown++;
            }
            return sb.ToString();
        }

        /// <summary>Records panel text (R-027 profile): totals, wins per starter, best floor, the last runs (newest first).</summary>
        public static string Records(Profile p, ContentDb db)
        {
            var sb = new StringBuilder();
            sb.Append("기록\n");
            if (p == null)
            {
                sb.Append(None);
                return sb.ToString();
            }
            sb.Append("총 런 ").Append(Num(p.TotalRuns)).Append(" · 승리 ").Append(Num(p.Wins))
              .Append(" · 최고 도달 ").Append(Num(p.BestFloor)).Append("층\n");
            if (db != null && db.Starters.Count > 0)
            {
                sb.Append("스타터별 승리: ");
                for (int i = 0; i < db.Starters.Count; i++)
                {
                    if (i > 0) sb.Append(" · ");
                    sb.Append(db.Starters[i].Name).Append(' ').Append(Num(p.WinsOf(db.Starters[i].Id)));
                }
                sb.Append('\n');
            }
            sb.Append("\n최근 런\n");
            if (p.Recent.Count == 0) sb.Append(None);
            for (int i = 0; i < p.Recent.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(Num(i + 1)).Append(". ").Append(RunLine(p.Recent[i], db));
            }
            return sb.ToString();
        }

        /// <summary>"패배 · 3층 · 불씨톨 Lv 5 · 흙강아지 · 기본 공격" (cause only when there is one).</summary>
        public static string RunLine(RunRecord r, ContentDb db)
        {
            if (r == null) return "?";
            var sb = new StringBuilder();
            sb.Append(Outcome(r.Result)).Append(" · ").Append(Num(r.Floor)).Append("층 · ")
              .Append(SpeciesName(db, r.HeroSpeciesId)).Append(" Lv ").Append(Num(r.HeroLevel));
            if (!string.IsNullOrEmpty(r.Cause)) sb.Append(" · ").Append(r.Cause);
            return sb.ToString();
        }

        private static string Num(int v) => v.ToString(CultureInfo.InvariantCulture);
    }
}
