using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>SPIRITDEPTHS-064 (WP4) P-34 terrain events, P-35 traps, P-36 floor items, P-37 tall grass in front.</summary>
    public class TerrainFxTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static Clip RunTo(FxRig rig, string kind, float dt = 0.001f, int max = 3000)
        {
            for (int i = 0; i < max; i++)
            {
                if (rig.Player.Current != null && rig.Player.Current.Kind == kind) return rig.Player.Current;
                rig.Frame(dt);
            }
            return rig.Player.Current != null && rig.Player.Current.Kind == kind ? rig.Player.Current : null;
        }

        /// <summary>P-34 AC-01: the hero steps into a door → in the move clip's first frame the door is at its half phase, open at
        /// 0.05 s, one sfx_door_open; the move clip is still 0.10 s.</summary>
        [Test]
        public void P34_AC01_DoorOpens()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Door((3, 3));
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            var door = new Pos(3, 3);
            Clip move = null;
            rig.Player.ClipStarted += c =>
            {
                if (c.Kind == "move") move = c;
            };
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.D);
            Assert.IsNotNull(FxRig.First<DoorChangedEvent>(rig.Session.LastResult, e => e.Open), "premise: the door opened");
            Assert.IsNotNull(move, "a move clip");
            Assert.AreEqual(0.10f, move.Seconds, 1e-4f, "the move clip is still 0.10 s");
            Assert.AreEqual(DoorPhase.Half, rig.Board.DoorPhaseAt(door), "half in the first frame");
            rig.Frame(0.05f);
            Assert.AreEqual(DoorPhase.Open, rig.Board.DoorPhaseAt(door), "open at 0.05 s");
            Assert.AreEqual(1, rig.RequestsOf("sfx_door_open", req0));
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-34 AC-02: search (radius 3) → the ring of a visible cell at distance 2 starts at 0.10 s and is gone at 0.70 s;
        /// at distance 3 it starts at 0.15 s. The hero takes its cast pose for 0.20 s; one sfx_search.</summary>
        [Test]
        public void P34_AC02_SearchPulse()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 7);
                b.Hero("sparknut", 5, 4, 4);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            Assert.AreEqual(3, rig.Db.Balance.Get("searchRadius"), "premise: radius 3");
            var d2 = new Pos(6, 4);
            var d3 = new Pos(7, 4);
            int hero = rig.Session.World.Hero.Id;
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.F);
            Assert.AreEqual(CommandKind.Search, rig.Issued[rig.Issued.Count - 1].Kind, "premise: a search");
            Assert.AreEqual(1, rig.RequestsOf("sfx_search", req0), "sfx_search");
            Assert.IsTrue(rig.Board.InPose(hero), "the cast pose");
            Assert.AreEqual("cast", rig.Board.CurrentClip(hero));
            Assert.IsTrue(rig.Board.SearchRingExists(d2) && rig.Board.SearchRingExists(d3), "rings wait");
            rig.Frame(0.09f);
            Assert.IsFalse(rig.Board.SearchRingStarted(d2), "not yet at 0.09 s");
            rig.Frame(0.02f);
            Assert.IsTrue(rig.Board.SearchRingStarted(d2), "started at 0.11 s");
            Assert.IsFalse(rig.Board.SearchRingStarted(d3), "distance 3 not yet");
            rig.Frame(0.05f);
            Assert.IsTrue(rig.Board.SearchRingStarted(d3), "distance 3 at 0.16 s");
            rig.Frame(0.06f);
            Assert.IsFalse(rig.Board.InPose(hero), "the pose ended at 0.20 s");
            rig.Frame(0.47f);
            Assert.IsTrue(rig.Board.SearchRingExists(d2), "still there at 0.69 s");
            rig.Frame(0.02f);
            Assert.IsFalse(rig.Board.SearchRingExists(d2), "gone at 0.71 s");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-34 AC-03: a secret door found → at 0.30 s the wall and door pictures are half and half (cross-fade alpha 0.5);
        /// one sfx_secret.</summary>
        [Test]
        public void P34_AC03_SecretDoor()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.SecretDoor((5, 3));
                b.Hero("sparknut", 5, 3, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            var cell = new Pos(5, 3);
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.F);
            Assert.IsNotNull(FxRig.First<SecretDoorRevealedEvent>(rig.Session.LastResult), "premise: found");
            for (int i = 0; i < 300 && rig.Board.CrossFadeAt(cell) < 0f; i++) rig.Frame(0.001f);
            Assert.AreEqual(0f, rig.Board.CrossFadeAt(cell), 1e-3f, "the cross-fade starts at 0");
            rig.Frame(0.30f);
            Assert.AreEqual(0.5f, rig.Board.CrossFadeAt(cell), 0.02f, "half at 0.30 s");
            Assert.AreEqual(1, rig.RequestsOf("sfx_secret", req0));
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-34 AC-04: the floor 5 boss falls → 12 sparkles on the stairs cell, one sfx_stairs_appear (a real floor 5 from a
        /// new run — the boss stairs cell comes from the boss floor; the hero is put beside the boss, the boss at 1 HP).</summary>
        [Test]
        public void P34_AC04_StairsAppear()
        {
            ContentDb db0 = AppRig.Db(AppRig.Boot());
            GameSession probe = ScenarioBuilder.FromNewRun(db0, 1, "sparknut", 5).Build();
            Creature boss0 = null;
            foreach (Creature c in probe.World.Creatures)
            {
                if (c.IsBoss) boss0 = c;
            }
            Assert.IsNotNull(boss0, "premise: a boss on floor 5");
            Pos bossCell = boss0.Pos;
            Pos side = default;
            bool found = false;
            foreach (Dir d in new[] { Dir.W, Dir.E, Dir.N, Dir.S })
            {
                Pos p = bossCell.Step(d);
                if (!found && probe.World.Floor.Grid[p] == Tile.Floor && probe.World.CreatureAt(p) == null)
                {
                    side = p;
                    found = true;
                }
            }
            Assert.IsTrue(found, "premise: a free cell beside the boss");
            GameApp.Shutdown();
            ScenarioBuilder Scenario(ContentDb db)
            {
                ScenarioBuilder b = ScenarioBuilder.FromNewRun(db, 1, "sparknut", 5);
                b.MoveHero(side.X, side.Y);
                b.Modify(boss0.Id).Hp(1).Ai(WildAiState.Hunting).Next(100);
                b.Modify(b.FindFirst("sparknut").Id).Moves("cinder_nip");
                b.Roll(1, 100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Settle();
            int req0 = rig.Sound.Requests.Count;
            int spark0 = rig.Board.Particles.SpawnedOf("stairs_sparkle");
            rig.Submit(Command.UseMove(1, bossCell));
            TileChangedEvent stairs = FxRig.First<TileChangedEvent>(rig.Session.LastResult, e => e.NewTile == Tile.StairsDown);
            Assert.IsNotNull(stairs, "premise: the stairs appeared " + string.Join(",", rig.Session.LastResult.Events));
            Assert.IsTrue(rig.Session.World.IsPartyVisible(stairs.Cell), "premise: the stairs cell is visible");
            for (int i = 0; i < 400; i++) rig.Frame(0.01f);
            Assert.AreEqual(12, rig.Board.Particles.SpawnedOf("stairs_sparkle") - spark0, "12 sparkles");
            Assert.AreEqual(1, rig.RequestsOf("sfx_stairs_appear", req0));
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-34 AC-05: a door out of sight opens (a wild beyond the sight radius walks through) → no sound request for it.</summary>
        [Test]
        public void P34_AC05_UnseenDoorIsSilent()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(24, 1);
                b.Door((19, 1));
                b.Hero("sparknut", 5, 1, 1);
                b.Put("clodpup", 3, Side.Wild, 21, 1).Moves().Wandering(16, 1).Next(0.5);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int req0 = rig.Sound.Requests.Count;
            bool opened = false;
            for (int i = 0; i < 12 && !opened; i++)
            {
                rig.Settle();
                rig.Press(GameKey.Space);
                opened = FxRig.First<DoorChangedEvent>(rig.Session.LastResult) != null;
            }
            Assert.IsTrue(opened, "premise: the far door opened");
            Assert.IsFalse(rig.Session.World.IsPartyVisible(new Pos(19, 1)), "premise: out of sight");
            rig.Settle();
            Assert.AreEqual(0, rig.RequestsOf("sfx_door_open", req0) + rig.RequestsOf("sfx_door_close", req0), "no door sound");
            Assert.AreEqual(DoorPhase.None, rig.Board.DoorPhaseAt(new Pos(19, 1)), "no door picture");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-35 AC-01 / AC-02: the hero steps on a spike trap on a visible cell → after the move clip a 0.15 s trap clip, the
        /// damage number at 0.05 s, one sfx_trap; the used-trap mark stays on the cell while on the floor.</summary>
        [Test]
        public void P35_AC01_AC02_SpikeTrap()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Trap("trap_spike", 3, 3, true);
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int hero = rig.Session.World.Hero.Id;
            var cell = new Pos(3, 3);
            var kinds = new List<string>();
            rig.Player.ClipStarted += c =>
            {
                if (c.Class == ClipClass.Blocking) kinds.Add(c.Kind);
            };
            int req0 = rig.Sound.Requests.Count;
            int texts0 = rig.Board.Text.Shown;
            rig.Press(GameKey.D);
            Assert.IsNotNull(FxRig.First<TrapTriggeredEvent>(rig.Session.LastResult), "premise: triggered");
            Clip trap = RunTo(rig, "trap");
            Assert.IsNotNull(trap, "a trap clip");
            CollectionAssert.AreEqual(new[] { "move", "trap" }, kinds.GetRange(0, 2), "after the move clip");
            Assert.AreEqual(0.15f, trap.Seconds, 1e-4f, "0.15 s");
            Assert.AreEqual(texts0, rig.Board.Text.Shown, "no number before the impact");
            rig.Frame(0.049f - rig.Player.ClipTime);
            Assert.AreEqual(texts0, rig.Board.Text.Shown, "no number at 0.049 s");
            rig.Frame(0.002f);
            Assert.AreEqual(texts0 + 1, rig.Board.Text.Shown, "the damage number at 0.05 s");
            Assert.AreEqual(1, rig.RequestsOf("sfx_trap", req0));
            rig.Settle();
            Assert.IsTrue(rig.Board.UsedTrapAt(cell), "the used mark");
            rig.Press(GameKey.D);
            rig.Settle();
            rig.Press(GameKey.Space);
            rig.Settle();
            Assert.IsTrue(rig.Board.UsedTrapAt(cell), "still there later on the floor");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-35 / P-12 (review 064 W-3): the hero's hurt warning from a visible spike trap sounds with the damage number at the
        /// trap clip's 0.05 s impact, not at the clip start.</summary>
        [Test]
        public void P35_TheHurtWarningWaitsForTheImpact()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Trap("trap_spike", 3, 3, true);
                b.Hero("sparknut", 5, 2, 3).Hp(8);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.D);
            Assert.IsNotNull(FxRig.First<TrapTriggeredEvent>(rig.Session.LastResult), "premise: triggered");
            Clip trap = RunTo(rig, "trap");
            Assert.IsNotNull(trap, "a trap clip");
            int Warnings() => rig.RequestsOf(SfxTable.HurtWarn, req0) + rig.RequestsOf(SfxTable.HurtCritical, req0);
            Assert.AreEqual(0, Warnings(), "no warning at the clip start");
            float at = -1f;
            for (int i = 0; i < 20 && at < 0f; i++)
            {
                rig.Frame(0.005f);
                if (Warnings() > 0) at = rig.Player.ClipTime;
            }
            Assert.AreEqual(0.05f, at, 0.006f, "the warning at the 0.05 s impact");
            rig.Settle();
            Assert.AreEqual(1, Warnings(), "premise / once: the loss is worth a warning");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-35 AC-03: a trap triggered on a cell that is not visible draws nothing and requests no sound (party members always
        /// see their own cell and wilds never trigger traps, so the board call and the sound table are checked directly).</summary>
        [Test]
        public void P35_AC03_UnseenTrapIsSilent()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(24, 1);
                b.Trap("trap_spike", 20, 1, false);
                b.Hero("sparknut", 5, 1, 1);
                b.Put("clodpup", 3, Side.Wild, 21, 1).Moves().Ai(WildAiState.Hunting).Next(100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            var cell = new Pos(20, 1);
            Assert.IsFalse(rig.Session.World.IsPartyVisible(cell), "premise: not visible");
            rig.Board.OnTrapTriggered(cell, "trap_spike", 0.15f);
            Assert.AreEqual(0, rig.Board.FxCount("spike") + rig.Board.FxCount("trap_flash"), "no picture");
            Assert.IsFalse(rig.Board.UsedTrapAt(cell));
            int wild = 0;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Wild) wild = c.Id;
            }
            var ctx = new SfxContext { HeroId = rig.Session.World.Hero.Id, CreatureShown = _ => false, CellShown = _ => false };
            var e = new TrapTriggeredEvent(rig.Session.World.Now, cell, "trap_spike", wild);
            Assert.AreEqual(0, SfxTable.For(e, rig.Session.World, ctx).Count, "no sound");
            var seen = new SfxContext { HeroId = rig.Session.World.Hero.Id, CreatureShown = _ => true, CellShown = _ => true };
            Assert.AreEqual("sfx_trap", SfxTable.For(e, rig.Session.World, seen)[0].Id, "control: a seen trap sounds");
        }

        /// <summary>P-36 AC-01: an item dropped on a visible cell → 8 ap up at 0.135 s, on its place at 0.27 s with one sfx_item_land
        /// in that frame, still at 0.35 s.</summary>
        [Test]
        public void P36_AC01_ItemDrop()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Bag("glow_fruit", 1);
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            var cell = new Pos(2, 3);
            int req0 = rig.Sound.Requests.Count;
            rig.Submit(Command.Drop(0));
            Assert.IsNotNull(FxRig.First<ItemPlacedEvent>(rig.Session.LastResult), "premise: placed");
            AssertDropArc(rig, cell, req0);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-36 AC-01 (review 064 F-11): a wild that faints on a visible cell drops its loot (ItemPlaced Loot, played in the
        /// faint clip) — the same arc from the drop's start: 8 ap up at 0.135 s, on its place at 0.27 s with one sfx_item_land then.</summary>
        [Test]
        public void P36_AC01_LootOfAFaintingWild()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 3);
                b.Put("clodpup", 3, Side.Wild, 3, 3).Hp(1).Moves().Ai(WildAiState.Hunting).Next(100);
                b.Roll(1, 100, 1);   // hit, variance, the R-024 drop roll
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            var cell = new Pos(3, 3);
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.D);
            StepResult r = rig.Session.LastResult;
            Assert.IsNotNull(FxRig.First<CreatureFaintedEvent>(r), "premise: the wild fainted");
            Assert.IsNotNull(FxRig.First<ItemPlacedEvent>(r, e => e.Reason == PlaceReason.Loot && e.Cell == cell), "premise: it dropped loot");
            AssertDropArc(rig, cell, req0);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>From the first frame the drop shows on <paramref name="cell"/>: 8 ap up at 0.135 s, not landed at 0.269 s, on its
        /// place at 0.27 s with one sfx_item_land in that frame, the drop over at 0.35 s.</summary>
        private static void AssertDropArc(FxRig rig, Pos cell, int req0)
        {
            for (int i = 0; i < 3000 && rig.Board.DropHeightAp(cell) == null; i++) rig.Frame(0.001f);
            Assert.IsNotNull(rig.Board.DropHeightAp(cell), "a drop");
            Assert.AreEqual(0f, rig.Board.DropHeightAp(cell).Value, 1e-3f, "from the floor");
            rig.Frame(0.135f);
            Assert.AreEqual(8f, rig.Board.DropHeightAp(cell).Value, 0.05f, "8 ap up at 0.135 s");
            Assert.AreEqual(0, rig.RequestsOf("sfx_item_land", req0), "not landed yet");
            rig.Frame(0.134f);
            Assert.AreEqual(0, rig.RequestsOf("sfx_item_land", req0), "not at 0.269 s");
            rig.Frame(0.001f);
            Assert.AreEqual(0f, rig.Board.DropHeightAp(cell).Value, 0.05f, "on its place at 0.27 s");
            Assert.AreEqual(1, rig.RequestsOf("sfx_item_land", req0), "sfx_item_land in that frame");
            rig.Frame(0.08f);
            Assert.IsNull(rig.Board.DropHeightAp(cell), "still at 0.35 s");
            Assert.IsNotNull(rig.Board.ItemCenterAt(cell), "the floor picture is back");
        }

        /// <summary>P-36 AC-02 / AC-03: a cell with two piles has the heap dot, one pile none; the item picture's centre is 3 ap below
        /// the cell centre; the revival lamp glows.</summary>
        [Test]
        public void P36_AC02_AC03_HeapsAndPlace()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Item(4, 3, "glow_fruit").Item(4, 3, "dew_heal");
                b.Item(6, 3, "glow_fruit");
                b.Item(5, 2, "revival_lamp");
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Frame(0.05f);
            Assert.IsTrue(rig.Board.HeapDotAt(new Pos(4, 3)), "two piles: the dot");
            Assert.IsFalse(rig.Board.HeapDotAt(new Pos(6, 3)), "one pile: none");
            Vector2 c = rig.Board.ItemCenterAt(new Pos(6, 3)).Value;
            Vector3 cell = BoardView.CellCenter(new Pos(6, 3));
            Assert.AreEqual(cell.x, c.x, 1e-4f);
            Assert.AreEqual(cell.y - 3f / 16f, c.y, 1e-4f, "3 ap below the cell centre");
            Assert.Greater(rig.Board.ItemGlowAt(new Pos(5, 2)), 0f, "the lamp glows");
            Assert.AreEqual(0f, rig.Board.ItemGlowAt(new Pos(6, 3)), "a fruit does not");
        }

        /// <summary>
        /// P-37 AC-01: the creature on a tall grass cell is hidden by the front leaves in the cell's bottom 8 ap rows — with the P-49
        /// 3 ap lift these are the picture's rows 0–4 ("가리는 줄", 064 review W-7: <see cref="BoardView.FrontLeafRows"/> = 8) — (the
        /// composed pixels equal an empty tall grass cell at the same sway frame there — the fallback leaves are the tile's bottom rows)
        /// and cell rows 8–15 carry no leaf pixel (the composition equals the same board with the front-leaf renderers switched off); the
        /// ally on the floor cell beside it is not hidden. Clip-less art: the fallback leaves whatever 069 ships. Composed under the P-48
        /// light (its halo is a radial gradient around the hero, so two cells differ above the fog).
        /// </summary>
        [Test]
        public void P37_AC01_FrontLeavesHideTheFeet()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Grass((3, 3), (3, 1), (5, 1));
                b.Hero("sparknut", 5, 3, 3);
                b.Put("sparknut", 5, Side.Ally, 4, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            foreach (string palette in new[] { "moss", "kiln" })
                Assert.IsFalse(rig.App.Services.Sprites.Has(SpriteKeys.Tile(palette, "grass_front_0")), "premise: the fallback leaves");
            const int covered = 8;   // P-37 "가리는 줄": picture rows 0–4 = cell rows 3–7 with the P-49 lift; the leaves span cell rows 0–7
            Assert.AreEqual(covered, BoardView.FrontLeafRows, "premise: the leaves are the cell's bottom 8 ap (064 review W-7)");
            Assert.AreEqual(3f, rig.Board.LiftOf(rig.Session.World.Hero.Id), 1e-4f, "premise: the P-49 3 ap lift");
            var heroCell = new Pos(3, 3);
            Pos empty = new Pos(3, 1);
            for (int i = 0; i < 200 && rig.Board.FrontLeafFrame(heroCell) != rig.Board.FrontLeafFrame(empty); i++) rig.Frame(0.01f);
            if (rig.Board.FrontLeafFrame(heroCell) != rig.Board.FrontLeafFrame(empty)) empty = new Pos(5, 1);
            for (int i = 0; i < 200 && rig.Board.FrontLeafFrame(heroCell) != rig.Board.FrontLeafFrame(empty); i++) rig.Frame(0.01f);
            Assert.AreEqual(rig.Board.FrontLeafFrame(heroCell), rig.Board.FrontLeafFrame(empty), "premise: the same sway frame");
            Color32[] withHero = Cell(rig, heroCell), plain = Cell(rig, empty);
            for (int y = 0; y < covered; y++)
            {
                for (int x = 0; x < 16; x++)
                    Assert.AreEqual(plain[y * 16 + x], withHero[y * 16 + x], "covered at ap (" + x + ", " + y + ")");
            }
            // the same frame without the leaves: cell rows 0–7 show the feet, rows 8–15 are the same pixels (no leaf pixel above row 7)
            var leaves = new List<SpriteRenderer>();
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.enabled && r.gameObject.name == "FrontLeaves") leaves.Add(r);
            }
            Assert.Greater(leaves.Count, 0, "premise: front-leaf renderers");
            foreach (SpriteRenderer r in leaves) r.enabled = false;
            Color32[] noLeaves = Cell(rig, heroCell);
            foreach (SpriteRenderer r in leaves) r.enabled = true;
            int feet = 0;
            for (int i = 0; i < covered * 16; i++)
            {
                if (!noLeaves[i].Equals(withHero[i])) feet++;
            }
            Assert.Greater(feet, 0, "premise: the leaves hide some of the body in cell rows 0–7");
            int above = 0;
            for (int y = covered; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    Assert.AreEqual(noLeaves[y * 16 + x], withHero[y * 16 + x], "no leaf pixel at ap (" + x + ", " + y + ")");
                    if (!plain[y * 16 + x].Equals(withHero[y * 16 + x])) above++;
                }
            }
            Assert.Greater(above, 0, "the body shows above the leaves");
            // the ally on the floor beside it: its bottom rows are not the floor's alone
            Pos allyCell = new Pos(4, 3), floor = new Pos(6, 3);
            Color32[] ally = Cell(rig, allyCell), bare = Cell(rig, floor);
            int allyFeet = 0;
            for (int i = 0; i < covered * 16; i++)
            {
                if (!ally[i].Equals(bare[i])) allyFeet++;
            }
            Assert.Greater(allyFeet, 0, "the ally's feet show");
        }

        private static Color32[] Cell(FxRig rig, Pos p) => rig.Board.ComposeRegion(new RectInt(p.X * 16, -(p.Y + 1) * 16, 16, 16), BoardLayers.Fog);

        /// <summary>P-37 AC-02: the front leaves change frame every 0.60 s, and two neighbouring grass cells change at different times.</summary>
        [Test]
        public void P37_AC02_Sway()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Grass((3, 2), (4, 2));
                b.Hero("sparknut", 5, 2, 4);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            Pos a = new Pos(3, 2), b2 = new Pos(4, 2);
            var changesA = new List<float>();
            var changesB = new List<float>();
            int fa = rig.Board.FrontLeafFrame(a), fb = rig.Board.FrontLeafFrame(b2);
            Assert.GreaterOrEqual(fa, 0, "premise: leaves drawn");
            float t = 0f;
            for (int i = 0; i < 150; i++)
            {
                rig.Frame(0.01f);
                t += 0.01f;
                int na = rig.Board.FrontLeafFrame(a), nb = rig.Board.FrontLeafFrame(b2);
                if (na != fa) changesA.Add(t);
                if (nb != fb) changesB.Add(t);
                fa = na;
                fb = nb;
            }
            Assert.GreaterOrEqual(changesA.Count, 2, "cell A changes");
            Assert.AreEqual(0.60f, changesA[1] - changesA[0], 0.011f, "every 0.60 s");
            Assert.AreEqual(0.60f, changesB[1] - changesB[0], 0.011f, "every 0.60 s");
            Assert.Greater(Math.Abs(changesA[0] - changesB[0]), 0.015f, "different phases");
        }

        /// <summary>P-37 AC-03 set-up (the eye check is the shot's): the "tall_grass" scene through the tour's own steps — the hero on
        /// tall grass with its front leaves, the ally on the floor beside it, both shown; it holds no clips.</summary>
        [Test]
        public void P37_AC03_TheTallGrassScene()
        {
            GameApp app = AppRig.Boot();
            ShotPose pose = null;
            foreach (ShotPose p in app.Services.ShotPoses)
            {
                if (p.Name == "tall_grass") pose = p;
            }
            Assert.IsNotNull(pose, "the scene is registered");
            Assert.IsFalse(pose.HoldsClips);
            ShotTour.PreparePose(app, pose);
            World w = app.Services.Host.Session.World;
            Creature hero = w.Hero;
            Assert.AreEqual(Tile.TallGrass, w.Floor.Grid[hero.Pos], "the hero stands on tall grass");
            Assert.IsTrue(app.Services.Board.FrontLeafFrame(hero.Pos) >= 0, "with its front leaves");
            Creature ally = null;
            foreach (Creature c in w.Creatures)
            {
                if (c.Side == Side.Ally) ally = c;
            }
            Assert.IsNotNull(ally);
            Assert.AreEqual(Tile.Floor, w.Floor.Grid[ally.Pos], "the ally on the floor");
            Assert.AreEqual(1, Pos.Chebyshev(hero.Pos, ally.Pos), "beside the hero");
            Assert.IsTrue(app.Services.Board.IsCreatureShown(hero.Id) && app.Services.Board.IsCreatureShown(ally.Id));
            Assert.AreEqual(-1, app.Services.Board.FrontLeafFrame(ally.Pos), "no leaves on the ally");
        }
    }
}
