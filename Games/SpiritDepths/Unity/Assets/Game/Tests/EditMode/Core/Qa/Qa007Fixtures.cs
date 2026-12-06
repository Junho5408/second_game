using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Moves;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA SPIRITDEPTHS-007 helpers. The rule set is the session install plus the same P05 objects the combat/status/moves
    /// install partials add (Qa007InstallTests checks the default rule set holds these types), so the QA can add brains.
    /// The hand formulas here are transcribed from GAME_RULES R-005..R-009 and CONTENT_SPECS §1–§4, not from the code or data.
    /// </summary>
    internal static class Qa007
    {
        internal static ContentDb Db => TestContent.Db;

        internal static RuleSet Rules(Action<RuleSet> extra = null)
        {
            RuleSet r = RuleSetFactory.CreateSessionOnly();
            r.Combat = new CombatRules();
            r.CommandHandlers[CommandKind.UseMove] = new UseMoveHandler();
            var status = new StatusRules();
            r.Status = status;
            r.SubCatalogs.Add(status);
            r.TimePhases.Add(new StatusTickPhase(status));
            r.StatSources.Add(new StatusStatSource(status, StatStage.StatusAdd));
            r.StatSources.Add(new StatusStatSource(status, StatStage.StatusMul));
            r.DamageListeners.Add(new StatusDamageListener(status));
            r.MoveEffects["status"] = new StatusMoveEffect();
            r.MoveEffects["selfStatus"] = new SelfStatusMoveEffect();
            r.MoveEffects["healPct"] = new HealPctMoveEffect();
            r.MoveEffects["drain"] = new DrainMoveEffect();
            extra?.Invoke(r);
            r.Freeze();
            return r;
        }

        internal static ScenarioBuilder Builder(Action<RuleSet> extra = null) => new ScenarioBuilder(Db, Rules(extra));

        internal static List<T> Of<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is T t) list.Add(t);
            }
            return list;
        }

        internal static List<string> Lines(IReadOnlyList<GameEvent> events)
        {
            var list = new List<string>();
            foreach (LogLineEvent l in Of<LogLineEvent>(events)) list.Add(l.Text);
            return list;
        }

        /// <summary>Every public property of the event (reflection) — a full, implementation-independent event signature.</summary>
        internal static string Describe(GameEvent e)
        {
            var sb = new StringBuilder(e.GetType().Name);
            PropertyInfo[] props = e.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            Array.Sort(props, (a, b) => string.CompareOrdinal(a.Name, b.Name));
            foreach (PropertyInfo p in props)
            {
                object v = p.GetValue(e);
                sb.Append('|').Append(p.Name).Append('=');
                if (v is string s) sb.Append(s);
                else if (v is IEnumerable en)
                {
                    sb.Append('[');
                    foreach (object o in en) sb.Append(o).Append(',');
                    sb.Append(']');
                }
                else sb.Append(v);
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- hand formulas (spec transcription)

        /// <summary>CONTENT §2: element, HP, +HP, ATK, +ATK, DEF, +DEF, AGI, +AGI (growth in tenths). SPIRITDEPTHS-043 values:
        /// sparknut HP 24 / DEF 5, frostbun DEF 5, iciclehare HP 26 (+5.0) / DEF 6.</summary>
        internal static readonly Dictionary<string, (string el, int hp, int ghp, int atk, int gatk, int def, int gdef, int agi, int gagi)> Species =
            new Dictionary<string, (string, int, int, int, int, int, int, int, int)>
            {
                ["sparknut"] = ("fire", 24, 40, 7, 15, 5, 9, 6, 6),
                ["hearthtail"] = ("fire", 24, 45, 8, 18, 5, 11, 7, 7),
                ["puddlit"] = ("water", 23, 45, 6, 13, 5, 11, 5, 5),
                ["wellfawn"] = ("water", 27, 50, 7, 15, 6, 13, 6, 6),
                ["frostbun"] = ("ice", 25, 50, 5, 12, 5, 12, 4, 5),
                ["iciclehare"] = ("ice", 26, 50, 6, 14, 6, 14, 5, 6),
                ["clodpup"] = ("earth", 22, 45, 6, 13, 6, 13, 4, 4),
                ["cairnhound"] = ("earth", 27, 50, 8, 16, 7, 15, 5, 5),
                ["staticfluff"] = ("electric", 16, 35, 6, 14, 4, 9, 8, 8),
                ["stormjelly"] = ("electric", 20, 40, 7, 17, 5, 10, 9, 9),
                ["frostcap"] = ("ice", 18, 40, 5, 12, 5, 10, 3, 4),
                ["diverbug"] = ("water", 15, 35, 6, 13, 6, 11, 6, 6),
                ["foxfire"] = ("fire", 14, 35, 8, 16, 3, 8, 9, 8),
                ["flickfinch"] = ("electric", 15, 35, 7, 15, 4, 9, 10, 9),
            };

        /// <summary>R-005 step 1: floor(base + growth × (Lv − 1)), growth in tenths.</summary>
        internal static int Lv(int b, int g10, int level) => (b * 10 + g10 * (level - 1)) / 10;

        internal static int HandMaxHp(string sp, int level, bool wild)
        {
            var s = Species[sp];
            int v = Lv(s.hp, s.ghp, level);
            return wild ? v * 75 / 100 : v;
        }

        internal static int HandAtk(string sp, int level, bool wild, bool empowered)
        {
            var s = Species[sp];
            int v = Lv(s.atk, s.gatk, level);
            if (wild) v = v * 70 / 100;
            return empowered ? v * 130 / 100 : v;
        }

        internal static int HandDef(string sp, int level, bool guarded)
        {
            var s = Species[sp];
            int v = Lv(s.def, s.gdef, level);
            return guarded ? v * 150 / 100 : v;
        }

        internal static int HandAgi(string sp, int level, bool soaked)
        {
            var s = Species[sp];
            int v = Lv(s.agi, s.gagi, level);
            return soaked ? Math.Max(0, v - 4) : v;
        }

        /// <summary>R-007 ring 물 → 불 → 얼음 → 땅 → 전기 → 물: 150 forward, 67 backward, 100 otherwise; plain 100.</summary>
        internal static int HandE(string moveEl, string defEl)
        {
            string[] ring = { "water", "fire", "ice", "earth", "electric" };
            int a = Array.IndexOf(ring, moveEl);
            int d = Array.IndexOf(ring, defEl);
            if (a < 0 || d < 0) return 100;
            if ((a + 1) % 5 == d) return 150;
            if ((d + 1) % 5 == a) return 67;
            return 100;
        }

        /// <summary>R-007 S: plain 100, same element 125, otherwise 100 (no resonance knot here).</summary>
        internal static int HandS(string moveEl, string userEl) => moveEl == "plain" ? 100 : (moveEl == userEl ? 125 : 100);

        /// <summary>R-007 with one floor; decimal arithmetic on purpose (independent of the code's long math).</summary>
        internal static int HandDamage(int p, int atk, int def, int v, int e, int s)
        {
            if (p <= 0) return 0;
            decimal num = (decimal)(p + atk) * 10m * v * e * s;
            decimal den = (decimal)(10 + def) * 1000000m;
            int d = (int)Math.Floor(num / den);
            return d < 1 ? 1 : d;
        }

        /// <summary>R-006: clamp(acc + 3 × (a − d), 20, 100).</summary>
        internal static int HandHit(int acc, int a, int d) => Math.Min(100, Math.Max(20, acc + 3 * (a - d)));

        internal static bool IsParty(Creature c) => c.Side == Side.Hero || c.Side == Side.Ally;
    }

    /// <summary>
    /// Random fighter for allies and wilds (stands in for P06): picks uniformly (progress stream — deterministic) among every
    /// (slot move, candidate target) whose <see cref="MoveUse.ValidateMove"/> is None, the basic attack on adjacent hostiles,
    /// one greedy step toward the nearest hostile, and waiting.
    /// </summary>
    internal sealed class Qa007FuzzBrain : IAiBrain
    {
        internal int Actions;

        public void TakeTurn(World w, Creature self)
        {
            Actions++;
            var options = new List<KeyValuePair<string, Pos?>>();
            var candidates = new List<Pos?> { null };
            Creature nearest = null;
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                candidates.Add(c.Pos);
                if (c == self || Qa007.IsParty(c) == Qa007.IsParty(self)) continue;
                if (nearest == null || Pos.Chebyshev(self.Pos, c.Pos) < Pos.Chebyshev(self.Pos, nearest.Pos)) nearest = c;
                if (Pos.Chebyshev(self.Pos, c.Pos) == 1) options.Add(new KeyValuePair<string, Pos?>(MoveDef.BumpId, c.Pos));
            }
            for (int s = 0; s < self.MoveSlots.Count; s++)
            {
                string id = self.MoveSlots[s];
                if (id == null) continue;
                for (int k = 0; k < candidates.Count; k++)
                {
                    if (MoveUse.ValidateMove(w, self, id, candidates[k]) == RejectReason.None)
                        options.Add(new KeyValuePair<string, Pos?>(id, candidates[k]));
                }
            }
            int pick = w.Progress.Below(options.Count + 2);
            if (pick < options.Count)
            {
                KeyValuePair<string, Pos?> o = options[pick];
                if (o.Key == MoveDef.BumpId) w.Rules.Combat.Bump(w, self, w.CreatureAt(o.Value.Value));
                else MoveUse.Execute(w, self, o.Key, o.Value);
                return;
            }
            if (pick == options.Count && nearest != null)
            {
                int dx = Math.Sign(nearest.Pos.X - self.Pos.X);
                int dy = Math.Sign(nearest.Pos.Y - self.Pos.Y);
                for (int d = 0; d < 8; d++)
                {
                    Dir dir = (Dir)d;
                    Pos to = self.Pos.Step(dir);
                    if (to.X - self.Pos.X != dx || to.Y - self.Pos.Y != dy) continue;
                    if (MovementRules.Step(w, self, dir))
                    {
                        ActionClock.Spend(w, self, RuleCosts.Move, ActionKind.Move);
                        return;
                    }
                }
            }
            ActionClock.Wait(w, self);
        }
    }
}
