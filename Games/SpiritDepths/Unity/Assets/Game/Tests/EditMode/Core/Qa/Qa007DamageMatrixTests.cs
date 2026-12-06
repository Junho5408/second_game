using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 007: R-005 (wild scaling, status add/multiply), R-006 (hit chance) and R-007 (damage) computed by hand from the
    /// spec tables and compared with the real pipeline (MoveUse.Execute on the real content) over a matrix of attacker /
    /// defender elements × sides × levels × V × empowered/guarded/soaked.
    /// </summary>
    public class Qa007DamageMatrixTests
    {
        private static readonly string[] Fighters =
            { "sparknut", "puddlit", "frostbun", "clodpup", "staticfluff", "hearthtail", "flickfinch", "diverbug" };

        /// <summary>CONTENT §3 transcription: element, power, accuracy, effect chance (0 = none).</summary>
        private static readonly Dictionary<string, (string el, int p, int acc, int chance)> Moves =
            new Dictionary<string, (string, int, int, int)>
            {
                ["bump"] = ("plain", 4, 90, 0),
                ["spark_flick"] = ("fire", 6, 90, 0),
                ["cinder_nip"] = ("fire", 9, 95, 30),
                ["splash_shot"] = ("water", 6, 95, 0),
                ["geyser"] = ("water", 16, 85, 0),
                ["frost_flick"] = ("ice", 7, 95, 0),
                ["hail_burst"] = ("ice", 15, 85, 0),
                ["mud_toss"] = ("earth", 6, 90, 20),
                ["boulder_ram"] = ("earth", 14, 85, 0),
                ["zap_shot"] = ("electric", 6, 95, 0),
                ["bolt_line"] = ("electric", 11, 90, 0),
            };

        private static readonly int[] Variances = { 90, 97, 100, 110 };

        private enum Orientation { HeroHitsWild, WildHitsHero, AllyHitsWild, WildHitsAlly }

        private static World Build(string att, int la, string def, int ld, Orientation o, out Creature a, out Creature d)
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(9, 9);
            PutSpec pa, pd;
            switch (o)
            {
                case Orientation.HeroHitsWild:
                    pa = b.Hero(att, la, 4, 4);
                    pd = b.Put(def, ld, Side.Wild, 5, 4);
                    break;
                case Orientation.WildHitsHero:
                    pd = b.Hero(def, ld, 5, 4);
                    pa = b.Put(att, la, Side.Wild, 4, 4);
                    break;
                case Orientation.AllyHitsWild:
                    b.Hero("puddlit", 1, 9, 9);
                    pa = b.Put(att, la, Side.Ally, 4, 4);
                    pd = b.Put(def, ld, Side.Wild, 5, 4);
                    break;
                default:
                    b.Hero("puddlit", 1, 9, 9);
                    pd = b.Put(def, ld, Side.Ally, 5, 4);
                    pa = b.Put(att, la, Side.Wild, 4, 4);
                    break;
            }
            pd.Stats(999, null, null, null); // final HP override only (survives every hit); ATK/DEF/AGI stay R-005
            pa.Stats(999, null, null, null);
            World w = b.Build().World;
            a = w.Get(pa.Id);
            d = w.Get(pd.Id);
            return w;
        }

        private static void SetStatus(World w, Creature c, string id, bool on)
        {
            if (on && !c.HasStatus(id)) w.Rules.Status.Apply(w, c, id, 50, null);
            if (!on && c.HasStatus(id)) w.Rules.Status.Remove(w, c, id, RemoveReason.Item);
        }

        [Test]
        public void R005_R007_DamageMatrixMatchesTheHandFormula()
        {
            int checkedHits = 0;
            var failures = new List<string>();
            int[][] levels = { new[] { 1, 1 }, new[] { 6, 9 }, new[] { 12, 3 } };
            foreach (Orientation o in new[] { Orientation.HeroHitsWild, Orientation.WildHitsHero, Orientation.AllyHitsWild, Orientation.WildHitsAlly })
            {
                foreach (string att in Fighters)
                {
                    foreach (string def in Fighters)
                    {
                        foreach (int[] lv in levels)
                        {
                            World w = Build(att, lv[0], def, lv[1], o, out Creature a, out Creature d);
                            bool attWild = a.Side == Side.Wild;
                            foreach (KeyValuePair<string, (string el, int p, int acc, int chance)> mv in Moves)
                            {
                                foreach (int v in Variances)
                                {
                                    for (int mask = 0; mask < 4; mask++)
                                    {
                                        bool emp = (mask & 1) != 0, grd = (mask & 2) != 0;
                                        SetStatus(w, a, "empowered", emp);
                                        SetStatus(w, d, "guarded", grd);
                                        d.Hp = d.MaxHp;
                                        w.TakeEvents();
                                        if (mv.Value.chance > 0) w.Progress.Force(1, v, 100);
                                        else w.Progress.Force(1, v);
                                        MoveUse.Execute(w, a, mv.Key, d.Pos);

                                        int atk = Qa007.HandAtk(att, lv[0], attWild, emp);
                                        int dfn = Qa007.HandDef(def, lv[1], grd);
                                        int e = Qa007.HandE(mv.Value.el, Qa007.Species[def].el);
                                        int s = Qa007.HandS(mv.Value.el, Qa007.Species[att].el);
                                        int expected = Qa007.HandDamage(mv.Value.p, atk, dfn, v, e, s);
                                        List<AttackResolvedEvent> ar = Qa007.Of<AttackResolvedEvent>(w.PendingEvents);
                                        string tag = o + " " + att + " L" + lv[0] + " → " + def + " L" + lv[1] + " " + mv.Key + " V" + v + " emp=" + emp + " grd=" + grd;
                                        if (ar.Count != 1 || !ar[0].Hit || ar[0].Damage != expected || ar[0].Effectiveness != e
                                            || d.Hp != 999 - expected || w.Progress.ForcedRemaining != 0
                                            || StatCalculator.Get(w, a, StatKind.Atk) != atk || StatCalculator.Get(w, d, StatKind.Def) != dfn)
                                        {
                                            failures.Add(tag + ": expected dmg " + expected + " E" + e + " (atk " + atk + " def " + dfn + "), got "
                                                + (ar.Count == 1 ? ar[0].Damage + " E" + ar[0].Effectiveness : ar.Count + " events")
                                                + " hp " + d.Hp + " forcedLeft " + w.Progress.ForcedRemaining
                                                + " atk " + StatCalculator.Get(w, a, StatKind.Atk) + " def " + StatCalculator.Get(w, d, StatKind.Def));
                                            w.Progress.ClearForced();
                                        }
                                        checkedHits++;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures.GetRange(0, System.Math.Min(20, failures.Count))));
            Assert.AreEqual(4 * 8 * 8 * 3 * 11 * 4 * 4, checkedHits);
        }

        [Test]
        public void R006_HitChanceMatrixWithSoakedOnEitherSide()
        {
            var failures = new List<string>();
            foreach (Orientation o in new[] { Orientation.HeroHitsWild, Orientation.WildHitsHero })
            {
                foreach (string att in Fighters)
                {
                    foreach (string def in Fighters)
                    {
                        World w = Build(att, 7, def, 2, o, out Creature a, out Creature d);
                        foreach (string move in new[] { "bump", "geyser", "frost_flick" })
                        {
                            for (int mask = 0; mask < 4; mask++)
                            {
                                bool sa = (mask & 1) != 0, sd = (mask & 2) != 0;
                                SetStatus(w, a, "soaked", sa);
                                SetStatus(w, d, "soaked", sd);
                                bool aSoaked = sa && Qa007.Species[att].el != "water"; // R-009 water is immune to soaked
                                bool dSoaked = sd && Qa007.Species[def].el != "water";
                                Assert.AreEqual(aSoaked, a.HasStatus("soaked"), att + " soaked immunity");
                                Assert.AreEqual(dSoaked, d.HasStatus("soaked"), def + " soaked immunity");
                                int chance = Qa007.HandHit(Moves[move].acc, Qa007.HandAgi(att, 7, aSoaked), Qa007.HandAgi(def, 2, dSoaked));
                                Assert.AreEqual(chance, HitRules.HitChance(Moves[move].acc, StatCalculator.Get(w, a, StatKind.Agi), StatCalculator.Get(w, d, StatKind.Agi)));
                                // roll = chance → hit (V follows), roll = chance + 1 → miss (nothing more rolled)
                                foreach (int roll in chance < 100 ? new[] { chance, chance + 1 } : new[] { chance })
                                {
                                    d.Hp = d.MaxHp;
                                    w.TakeEvents();
                                    bool hit = roll <= chance;
                                    if (hit) w.Progress.Force(roll, 100);
                                    else w.Progress.Force(roll);
                                    MoveUse.Execute(w, a, move, d.Pos);
                                    List<AttackResolvedEvent> ar = Qa007.Of<AttackResolvedEvent>(w.PendingEvents);
                                    if (ar.Count != 1 || ar[0].Hit != hit || w.Progress.ForcedRemaining != 0 || (hit ? d.Hp >= 999 : d.Hp != 999))
                                    {
                                        failures.Add(o + " " + att + "→" + def + " " + move + " soak " + sa + "/" + sd + " chance " + chance + " roll " + roll
                                            + ": hit=" + (ar.Count == 1 ? ar[0].Hit.ToString() : "?") + " left " + w.Progress.ForcedRemaining);
                                        w.Progress.ClearForced();
                                    }
                                }
                            }
                        }
                    }
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures.GetRange(0, System.Math.Min(20, failures.Count))));
        }

        [Test]
        public void R005_MaxHpWildScalingForEverySpeciesLevelAndSide()
        {
            foreach (string sp in Qa007.Species.Keys)
            {
                foreach (int level in new[] { 1, 2, 5, 9, 15 })
                {
                    ScenarioBuilder b = Qa007.Builder();
                    b.Room(5, 5);
                    PutSpec hero = b.Hero(sp, level, 1, 1);
                    PutSpec ally = b.Put(sp, level, Side.Ally, 2, 1);
                    PutSpec wild = b.Put(sp, level, Side.Wild, 4, 4);
                    World w = b.Build().World;
                    Assert.AreEqual(Qa007.HandMaxHp(sp, level, false), w.Get(hero.Id).MaxHp, sp + " L" + level + " hero");
                    Assert.AreEqual(Qa007.HandMaxHp(sp, level, false), w.Get(ally.Id).MaxHp, sp + " L" + level + " ally");
                    Assert.AreEqual(Qa007.HandMaxHp(sp, level, true), w.Get(wild.Id).MaxHp, sp + " L" + level + " wild");
                    Assert.AreEqual(Qa007.HandAtk(sp, level, true, false), StatCalculator.Get(w, w.Get(wild.Id), StatKind.Atk), sp + " wild ATK");
                    Assert.AreEqual(Qa007.HandAtk(sp, level, false, false), StatCalculator.Get(w, w.Get(ally.Id), StatKind.Atk), sp + " ally ATK");
                    Assert.AreEqual(Qa007.HandDef(sp, level, false), StatCalculator.Get(w, w.Get(wild.Id), StatKind.Def), sp + " wild DEF");
                    Assert.AreEqual(Qa007.HandAgi(sp, level, false), StatCalculator.Get(w, w.Get(wild.Id), StatKind.Agi), sp + " wild AGI");
                    Assert.AreEqual(w.Get(wild.Id).MaxHp, w.Get(wild.Id).Hp, "a new wild starts at full HP");
                }
            }
        }

        [Test]
        public void R005_WorkedExampleAndBossesAreNotScaled()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec clod = b.Put("clodpup", 5, Side.Wild, 3, 3);
            PutSpec mother = b.Put("moundmother", 8, Side.Wild, 6, 6);
            PutSpec crab = b.Put("bellcrab", 15, Side.Wild, 8, 8);
            World w = b.Build().World;
            Creature c = w.Get(clod.Id);
            Assert.AreEqual(30, c.MaxHp);
            Assert.AreEqual(7, StatCalculator.Get(w, c, StatKind.Atk));
            Assert.AreEqual(11, StatCalculator.Get(w, c, StatKind.Def));
            Assert.AreEqual(5, StatCalculator.Get(w, c, StatKind.Agi));
            Creature m = w.Get(mother.Id);
            Assert.AreEqual(180, m.MaxHp);
            Assert.AreEqual(13, StatCalculator.Get(w, m, StatKind.Atk));
            Assert.AreEqual(13, StatCalculator.Get(w, m, StatKind.Def));
            Assert.AreEqual(3, StatCalculator.Get(w, m, StatKind.Agi));
            Creature k = w.Get(crab.Id);
            Assert.AreEqual(360, k.MaxHp);
            Assert.AreEqual(36, StatCalculator.Get(w, k, StatKind.Atk), "CONTENT §10.2 (SPIRITDEPTHS-043)");
            Assert.AreEqual(20, StatCalculator.Get(w, k, StatKind.Def));
            Assert.AreEqual(7, StatCalculator.Get(w, k, StatKind.Agi));
            Assert.AreEqual("electric", k.ElementId, "bellcrab phase 1 is electric");
        }

        [Test]
        public void R007_WorkedExamplesAndMinimum()
        {
            Assert.AreEqual(6, HitRules.Damage(4, 7, 6, 100, 100, 100));
            Assert.AreEqual(7, HitRules.Damage(4, 7, 6, 110, 100, 100));
            Assert.AreEqual(6, HitRules.Damage(4, 7, 6, 90, 100, 100));
            Assert.AreEqual(16, HitRules.Damage(6, 7, 5, 100, 150, 125));
            Assert.AreEqual(6, HitRules.Damage(6, 7, 6, 100, 67, 125));
            Assert.AreEqual(1, HitRules.Damage(3, 1, 40, 90, 67, 100));
            Assert.AreEqual(0, HitRules.Damage(0, 50, 1, 110, 150, 150), "power 0: no damage, no minimum");
            for (int p = 1; p <= 18; p++)
                for (int atk = 0; atk <= 40; atk += 3)
                    for (int def = 0; def <= 30; def += 4)
                        foreach (int e in new[] { 67, 100, 150 })
                            foreach (int s in new[] { 100, 125, 150 })
                                foreach (int v in new[] { 90, 95, 101, 110 })
                                    Assert.AreEqual(Qa007.HandDamage(p, atk, def, v, e, s), HitRules.Damage(p, atk, def, v, e, s));
        }

        [Test]
        public void R007_ElementChartFromDataEqualsTheRing()
        {
            string[] els = { "water", "fire", "ice", "earth", "electric", "plain" };
            foreach (string a in els)
                foreach (string d in els)
                {
                    if (d == "plain") continue; // no plain creature
                    Assert.AreEqual(Qa007.HandE(a, d), Qa007.Db.Elements.Multiplier(a, d), a + "→" + d);
                }
        }

        [Test]
        public void R007_ResonanceKnotGives150AndPlainMoveNoStab()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Knot("resonance_knot");
            b.Put("clodpup", 1, Side.Wild, 2, 1);
            World w = b.Build().World;
            Creature h = w.Get(hero.Id);
            Assert.AreEqual(150, HitRules.Stab(w, h, w.Content.Move("spark_flick")));
            Assert.AreEqual(100, HitRules.Stab(w, h, w.Content.Move("splash_shot")));
            Assert.AreEqual(100, HitRules.Stab(w, h, w.Content.Move("bump")));
        }

        [Test]
        public void R007_SessionPathHitsMatchTheHandFormula()
        {
            // one UseMove through the session per attacker element: the HpChanged of the hit equals the hand damage
            foreach (string att in new[] { "sparknut", "puddlit", "frostbun", "clodpup", "staticfluff" })
            {
                string move = new Dictionary<string, string>
                {
                    ["sparknut"] = "spark_flick", ["puddlit"] = "splash_shot", ["frostbun"] = "frost_flick",
                    ["clodpup"] = "mud_toss", ["staticfluff"] = "zap_shot",
                }[att];
                foreach (string def in new[] { "puddlit", "sparknut", "frostbun", "clodpup", "staticfluff" })
                {
                    ScenarioBuilder b = Qa007.Builder();
                    b.Room(7, 7);
                    b.Hero(att, 4, 1, 1).Moves(move);
                    PutSpec wild = b.Put(def, 4, Side.Wild, 3, 1).Stats(999, null, null, null);
                    b.Roll(1, 104, 100);
                    GameSession s = b.Build();
                    StepResult r = s.Submit(Command.UseMove(1, new Pos(3, 1)));
                    Assert.IsTrue(r.Accepted);
                    int expected = Qa007.HandDamage(Moves[move].p, Qa007.HandAtk(att, 4, false, false), Qa007.HandDef(def, 4, false), 104,
                        Qa007.HandE(Moves[move].el, Qa007.Species[def].el), 125);
                    List<HpChangedEvent> hp = Qa007.Of<HpChangedEvent>(r.Events);
                    Assert.AreEqual(1, hp.Count, att + "→" + def);
                    Assert.AreEqual(-expected, hp[0].Delta, att + "→" + def);
                    Assert.AreEqual(wild.Id, hp[0].Id);
                    int e = Qa007.HandE(Moves[move].el, Qa007.Species[def].el);
                    bool strong = Qa007.Lines(r.Events).Exists(l => l.Contains("상성 유리!"));
                    bool weak = Qa007.Lines(r.Events).Exists(l => l.Contains("상성 불리…"));
                    Assert.AreEqual(e == 150, strong, att + "→" + def + " 상성 유리 line");
                    Assert.AreEqual(e == 67, weak, att + "→" + def + " 상성 불리 line");
                }
            }
        }
    }
}
