using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>SPIRITDEPTHS-064 (WP4) P-31: the bolt's orb, the beam and the thrown item, played through the app.</summary>
    public class FlightTests
    {
        private const float Frame = 1f / 60f;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>A known 9×5 room, the hero at (2, 3) knowing <paramref name="move"/>, hunting wilds (turn at t = 100) at
        /// <paramref name="wildXs"/> on row 3; every attack hits with variance 100.</summary>
        private static Func<ContentDb, ScenarioBuilder> Line(string move, params int[] wildXs) => Line(move, true, wildXs);

        private static Func<ContentDb, ScenarioBuilder> Line(string move, bool forceHits, params int[] wildXs)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3).Moves(move);
                foreach (int x in wildXs) b.Put("clodpup", 3, Side.Wild, x, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                var rolls = new List<int>();
                foreach (int _ in wildXs)
                {
                    rolls.Add(1);
                    rolls.Add(100);
                }
                if (forceHits) b.Roll(rolls.ToArray());
                return b;
            };
        }

        private static int WildAt(FxRig rig, int x)
        {
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Wild && c.Pos.X == x) return c.Id;
            }
            return 0;
        }

        private static bool HasText(FxRig rig, int creatureId)
        {
            foreach (FloatingText t in rig.Board.Text.Items)
            {
                if (t.CreatureId == creatureId) return true;
            }
            return false;
        }

        /// <summary>P-31 AC-01 / AC-02: a bolt at distance 2 flies 2/12 s (clip 0.08 + 0.167 + 0.08, the damage number at 0.247 s);
        /// at distance 4 the flight is capped at 0.30 s. The orb is drawn while it flies.</summary>
        [TestCase(4, 2f / 12f)]
        [TestCase(6, 0.30f)]
        public void P31_AC01_AC02_BoltFlight(int wildX, float flight)
        {
            FxRig rig = FxRig.Start(Line("spark_flick", wildX));
            int target = WildAt(rig, wildX);
            Clip bolt = null;
            rig.Player.ClipStarted += c =>
            {
                if (c.Kind == "bolt") bolt = c;
            };
            rig.Submit(Command.UseMove(1, new Pos(wildX, 3)));
            Assert.IsNotNull(FxRig.First<AttackResolvedEvent>(rig.Session.LastResult, e => e.Hit), "premise: a hit");
            rig.Frame(0f);
            Assert.IsNotNull(bolt, "a bolt clip");
            Assert.AreEqual(0.08f + flight + 0.08f, bolt.Seconds, Frame, "clip length (cast 0.08 + flight + finish 0.08)");
            Assert.AreEqual(0.08f + flight, bolt.ImpactAt, Frame, "impact = arrival");
            float shownAt = -1f;
            bool orbSeen = false;
            for (int i = 0; i < 100 && shownAt < 0f; i++)
            {
                rig.Frame(0.005f);
                if (rig.Board.OrbShown) orbSeen = true;
                if (HasText(rig, target)) shownAt = rig.Player.ClipTime;
            }
            Assert.IsTrue(orbSeen, "the orb was drawn in flight");
            Assert.AreEqual(0.08f + flight, shownAt, Frame, "the damage number at the arrival");
            rig.Settle();
            Assert.IsFalse(rig.Board.OrbShown, "no orb after the clip");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-31 (review 064 F-10): the flight is the Euclidean distance / 12 — hero (2, 3) → wild (4, 5) is 2√2 / 12 = 0.236 s
        /// (the Chebyshev distance 2 would give 0.167 s).</summary>
        [Test]
        public void P31_DiagonalBoltFliesTheEuclideanDistance()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 7);
                b.Hero("sparknut", 5, 2, 3).Moves("spark_flick");
                b.Put("clodpup", 3, Side.Wild, 4, 5).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                b.Roll(1, 100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            Clip bolt = null;
            rig.Player.ClipStarted += c =>
            {
                if (c.Kind == "bolt") bolt = c;
            };
            rig.Submit(Command.UseMove(1, new Pos(4, 5)));
            Assert.IsNotNull(FxRig.First<AttackResolvedEvent>(rig.Session.LastResult, e => e.Hit), "premise: a hit");
            rig.Frame(0f);
            Assert.IsNotNull(bolt, "a bolt clip");
            Assert.AreEqual(0.08f + 0.236f, bolt.ImpactAt, Frame, "impact = 0.08 + 2√2/12");
            Assert.AreEqual(0.08f + 0.236f + 0.08f, bolt.Seconds, Frame, "clip length");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-31 AC-03: a beam → every target's damage number in the same frame at 0.13 s, the clip ends at 0.23 s and the beam
        /// is gone at 0.48 s.</summary>
        [Test]
        public void P31_AC03_Beam()
        {
            FxRig rig = FxRig.Start(Line("bonfire_lance", false, 4, 5));   // hit or miss: both show their number / word at the impact
            int a = WildAt(rig, 4), b = WildAt(rig, 5);
            Clip beam = null;
            rig.Player.ClipStarted += c =>
            {
                if (c.Kind == "beam") beam = c;
            };
            rig.Submit(Command.UseMove(1, new Pos(4, 3)));
            Assert.AreEqual(2, FxRig.Count<AttackResolvedEvent>(rig.Session.LastResult), "premise: two targets");
            rig.Frame(0f);
            Assert.IsNotNull(beam, "a beam clip");
            Assert.AreEqual(0.23f, beam.Seconds, 1e-3f, "0.08 + 0.05 + 0.10");
            float t = 0f, aAt = -1f, bAt = -1f, endAt = -1f, goneAt = -1f;
            for (int i = 0; i < 200 && goneAt < 0f; i++)
            {
                rig.Frame(0.01f);
                t += 0.01f;
                if (aAt < 0f && HasText(rig, a)) aAt = t;
                if (bAt < 0f && HasText(rig, b)) bAt = t;
                if (endAt < 0f && !ReferenceEquals(rig.Player.Current, beam)) endAt = t;
                if (endAt >= 0f && rig.Board.BeamAlpha <= 0f) goneAt = t;
            }
            Assert.AreEqual(0.13f, aAt, 0.011f, "first target at 0.13 s");
            Assert.AreEqual(aAt, bAt, 1e-4f, "both in the same frame");
            Assert.AreEqual(0.23f, endAt, 0.011f, "the clip ends at 0.23 s");
            Assert.AreEqual(0.48f, goneAt, 0.011f, "the beam is gone at 0.48 s");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-31 AC-04: a 3-cell throw takes 0.30 s and the item is 12 ap above the ground at 0.15 s; a 5-cell throw takes 0.35 s.</summary>
        [TestCase(3, 0.30f)]
        [TestCase(5, 0.35f)]
        public void P31_AC04_Throw(int cells, float seconds)
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Bag("glow_fruit", 1);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            Clip thrown = null;
            rig.Player.ClipStarted += c =>
            {
                if (c.Kind == "throw") thrown = c;
            };
            int req0 = rig.Sound.Requests.Count;
            rig.Submit(Command.Throw(0, new Pos(2 + cells, 3)));
            ItemThrownEvent ev = FxRig.First<ItemThrownEvent>(rig.Session.LastResult);
            Assert.IsNotNull(ev, "premise: thrown");
            Assert.AreEqual(cells, ev.Path.Count, "premise: path length");
            rig.Frame(0f);
            Assert.IsNotNull(thrown, "a throw clip");
            Assert.AreEqual(seconds, thrown.Seconds, 1e-4f);
            Assert.AreEqual(1, rig.RequestsOf("sfx_throw", req0), "sfx_throw at the start");
            if (cells == 3)
            {
                rig.Frame(0.15f);
                Assert.IsTrue(rig.Board.ThrowShown, "the item is drawn");
                Assert.AreEqual(12f, rig.Board.ThrowHeightAp, 0.01f, "12 ap up at 0.15 s");
            }
            rig.Settle();
            Assert.IsFalse(rig.Board.ThrowShown, "landed");
            Assert.AreEqual(1, rig.RequestsOf("sfx_item_land", req0), "the landing sound");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-31 AC-05: over a cell that is not visible the orb is not drawn (the playback passes the step's visibility; here
        /// the board call with the middle of three cells hidden).</summary>
        [Test]
        public void P31_AC05_OrbHiddenOverAnUnseenCell()
        {
            FxRig rig = FxRig.Start(Line("spark_flick", 6));
            BoardView board = rig.Board;
            var hidden = new Pos(4, 3);
            board.BeginOrb(BoardView.CellCenter(new Pos(2, 3)), BoardView.CellCenter(new Pos(5, 3)), "fire", 0f, 0.30f, p => p != hidden, false, false);
            board.SetFlightTime(0.05f);   // over (2, 3)
            Assert.IsTrue(board.OrbShown, "drawn over a visible cell");
            board.SetFlightTime(0.15f);   // over (3.5 → 4, 3): the middle cell
            Assert.AreEqual(hidden, new Pos(Mathf.FloorToInt(board.OrbPosition.Value.x), Mathf.FloorToInt(-board.OrbPosition.Value.y)),
                "premise: over the hidden cell");
            Assert.IsFalse(board.OrbShown, "not drawn over the hidden cell");
            board.SetFlightTime(0.28f);
            Assert.IsTrue(board.OrbShown, "drawn again over the visible target cell");
            board.EndFlight();
        }

        /// <summary>
        /// P-31 (fallback, task AC "missing fx sprites"): without 065's <c>fx_orb_fire</c> the orb is the code 4×4 square — a 2×2 #FFFFFF
        /// centre in a 1 ap rim of the bright fire colour #F7A689 (PRESENTATION §1 "밝은 속성 색"), composed on the board.
        /// </summary>
        [Test]
        public void P31_TheOrbFallsBackToACodeOrb()
        {
            FxRig rig = FxRig.Start(Line("spark_flick", 6), clipLessArt: true);
            Assert.IsFalse(rig.App.Services.Sprites.Has(Core.Media.SpriteKeys.FxOrb("fire")), "premise: no fx_orb_fire picture");
            BoardView board = rig.Board;
            board.BeginOrb(BoardView.CellCenter(new Pos(3, 3)), BoardView.CellCenter(new Pos(5, 3)), "fire", 0f, 0.2f, null, false, false);
            board.SetFlightTime(0.1f);   // over the centre of (4, 3)
            Assert.IsTrue(board.OrbShown, "drawn with the code orb");
            Color32[] px = board.ComposeRegion(new RectInt(4 * 16, -(3 + 1) * 16, 16, 16));
            int minX = 99, minY = 99, maxX = -1, maxY = -1, whites = 0;
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    Color32 c = px[y * 16 + x];
                    if (c.r != 255 || c.g != 255 || c.b != 255 || c.a != 255) continue;
                    whites++;
                    minX = Math.Min(minX, x);
                    minY = Math.Min(minY, y);
                    maxX = Math.Max(maxX, x);
                    maxY = Math.Max(maxY, y);
                }
            }
            Assert.AreEqual(4, whites, "a 2×2 white centre");
            Assert.AreEqual(1, maxX - minX, "2 wide");
            Assert.AreEqual(1, maxY - minY, "2 high");
            for (int y = minY - 1; y <= maxY + 1; y++)
            {
                for (int x = minX - 1; x <= maxX + 1; x++)
                {
                    if (x >= minX && x <= maxX && y >= minY && y <= maxY) continue;
                    Color32 c = px[y * 16 + x];
                    Assert.AreEqual(new Color32(0xF7, 0xA6, 0x89, 255), c, "rim pixel (" + x + ", " + y + ") is bright fire");
                }
            }
            board.EndFlight();
        }
    }
}
