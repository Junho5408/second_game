using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// Board drawing (ARCHITECTURE §9): vision / memory shade, creatures only in view (party always), items, placeholder art when
    /// pictures are missing (P13 data may not exist — never an exception), changed-cells-only repaint.
    /// </summary>
    public class BoardViewTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>Room 10×3 with a wall column at x = 5 (no gap): the hero at (2,2) cannot see (8,2).</summary>
        private static GameSession WalledRoom(GameApp app, bool known, out int wildId)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            if (known) b.RoomKnown(10, 3);
            else b.Room(10, 3);
            b.Wall((5, 1), (5, 2), (5, 3));
            b.Hero("sparknut", 1, 2, 2);
            wildId = b.Put("clodpup", 1, Side.Wild, 8, 2).Ai(WildAiState.Sleeping).Id;
            b.Item(3, 2, "glow_fruit");
            return AppRig.Attach(app, b);
        }

        [Test]
        public void P12_VisionShade_VisibleAndUnknown()
        {
            GameApp app = AppRig.Boot();
            GameSession s = WalledRoom(app, false, out _);
            BoardView board = app.Services.Board;
            Assert.AreEqual(CellShade.Visible, board.ShadeAt(new Pos(2, 2)));
            Assert.AreEqual(CellShade.Visible, board.ShadeAt(new Pos(4, 2)));
            Assert.AreEqual(CellShade.Unknown, board.ShadeAt(new Pos(8, 2)), "behind the wall, never seen");
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(8, 2)));
        }

        [Test]
        public void P12_MemoryShade_RememberedButNotVisible()
        {
            GameApp app = AppRig.Boot();
            WalledRoom(app, true, out _);
            Assert.AreEqual(CellShade.Remembered, app.Services.Board.ShadeAt(new Pos(8, 2)));
            Assert.AreEqual(CellShade.Visible, app.Services.Board.ShadeAt(new Pos(3, 2)));
            Assert.AreEqual(CellShade.Unknown, app.Services.Board.ShadeAt(new Pos(-1, 0)), "outside the map");
        }

        [Test]
        public void P12_CreaturesOnlyInView_PlaceholderWhenArtIsMissing()
        {
            GameApp app = AppRig.Boot();
            GameSession s = WalledRoom(app, true, out int wild);
            BoardView board = app.Services.Board;
            int hero = s.World.Hero.Id;
            Assert.IsTrue(board.IsCreatureShown(hero));
            Assert.IsFalse(board.IsCreatureShown(wild), "the wild behind the wall is not drawn");
            Assert.AreEqual(1, board.ShownCreatureCount);
            Assert.IsNotNull(board.CreatureSprite(hero), "a sprite or the placeholder, never nothing");
            Vector3? p = board.CreaturePosition(hero);
            Assert.IsTrue(p.HasValue);
            Assert.AreEqual(2.5f, p.Value.x, 1e-4);
            Assert.AreEqual(-2.5f, p.Value.y, 1e-4, "cell (2,2) centre = (2.5, −2.5)");
        }

        [Test]
        public void P12_ItemsInViewAreDrawn()
        {
            GameApp app = AppRig.Boot();
            GameSession s = WalledRoom(app, true, out _);
            Assert.AreEqual(1, app.Services.Board.ShownItemCount);
            Assert.IsNotNull(app.Services.Board.ItemSprite(s.World, "glow_fruit"));
            Assert.IsNotNull(app.Services.Board.ItemSprite(s.World, "dew_heal"), "unidentified dew: template or placeholder");
            Assert.IsNotNull(app.Services.Board.ItemSprite(s.World, "charm_map"));
        }

        [Test]
        public void P12_TerrainTextureIsSixteenPixelsPerCell()
        {
            GameApp app = AppRig.Boot();
            GameSession s = WalledRoom(app, true, out _);
            Texture2D tex = app.Services.Board.TerrainTexture;
            Assert.IsNotNull(tex);
            Assert.AreEqual(s.World.Floor.Grid.Width * 16, tex.width);
            Assert.AreEqual(s.World.Floor.Grid.Height * 16, tex.height);
            Assert.AreEqual(FilterMode.Point, tex.filterMode);
        }

        [Test]
        public void P12_OnlyChangedCellsAreRepainted()
        {
            GameApp app = AppRig.Boot();
            GameSession s = WalledRoom(app, true, out _);
            BoardView board = app.Services.Board;
            int cells = s.World.Floor.Grid.Width * s.World.Floor.Grid.Height;
            board.SyncFromWorld(null);
            int before = board.CellsPainted;
            board.SyncFromWorld(s.World);
            int afterFirst = board.CellsPainted;
            Assert.AreEqual(cells, afterFirst - before, "a new floor paints every cell once");
            board.SyncFromWorld(s.World);
            Assert.AreEqual(afterFirst, board.CellsPainted, "nothing changed → nothing repainted");
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);   // Wait: the view does not change
            app.Services.Player.FinishAll();
            Assert.Less(board.CellsPainted - afterFirst, cells, "a step repaints only changed cells");
        }

        [Test]
        public void R004_RememberedDoorDoesNotShowAHiddenCreature()
        {
            // Review F3: a door that is remembered but not in view is drawn as remembered, whoever stands in it now.
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(10, 3);
            b.Wall((5, 1), (5, 2), (5, 3));
            b.Door((8, 2));
            b.Hero("sparknut", 1, 2, 2);
            int wild = b.Put("clodpup", 1, Side.Wild, 8, 2).Ai(WildAiState.Sleeping).Id;
            GameSession s = AppRig.Attach(app, b);
            BoardView board = app.Services.Board;
            var door = new Pos(8, 2);
            Assert.AreEqual(CellShade.Remembered, board.ShadeAt(door));
            Texture2D tex = board.TerrainTexture;
            Color32[] withCreature = tex.GetPixels32();
            int painted = board.CellsPainted;

            s.Testing.Remove(wild);   // the hidden creature leaves the door
            board.SyncFromWorld(s.World);
            Assert.AreEqual(painted, board.CellsPainted, "the remembered door is not repainted");
            CollectionAssert.AreEqual(withCreature, tex.GetPixels32(), "and looks the same");
        }

        [Test]
        public void DS31_FloorVariantsComeFromTheCosmeticStream()
        {
            // Review F4: (runSeed, Cosmetic, a = floor, 0), one Below(2) per cell in (y, x) order.
            byte[] a = BoardView.FloorVariants(7u, 3, 12, 5);
            byte[] again = BoardView.FloorVariants(7u, 3, 12, 5);
            CollectionAssert.AreEqual(a, again, "same run and floor → same variants");
            Pcg32 rng = Seeds.Create(7u, StreamKind.Cosmetic, 3, 0);
            for (int i = 0; i < a.Length; i++) Assert.AreEqual(rng.NextBelow(2), a[i], "cell " + i);
            CollectionAssert.Contains(a, (byte)0);
            CollectionAssert.Contains(a, (byte)1);
            CollectionAssert.AreNotEqual(a, BoardView.FloorVariants(7u, 4, 12, 5), "another floor differs");
            CollectionAssert.AreNotEqual(a, BoardView.FloorVariants(8u, 3, 12, 5), "another run differs");

            GameApp app = AppRig.Boot();
            GameSession s = WalledRoom(app, true, out _);
            byte[] expected = BoardView.FloorVariants(s.World.Run.Seed, s.World.Floor.Number, s.World.Floor.Grid.Width, s.World.Floor.Grid.Height);
            for (int y = 0; y < s.World.Floor.Grid.Height; y++)
            {
                for (int x = 0; x < s.World.Floor.Grid.Width; x++)
                    Assert.AreEqual(expected[y * s.World.Floor.Grid.Width + x], app.Services.Board.FloorVariant(new Pos(x, y)));
            }
        }

        [Test]
        public void P12_SyncNullHidesEverything()
        {
            GameApp app = AppRig.Boot();
            WalledRoom(app, true, out _);
            BoardView board = app.Services.Board;
            board.SyncFromWorld(null);
            Assert.AreEqual(0, board.ShownCreatureCount);
            Assert.AreEqual(0, board.ShownItemCount);
            Assert.IsNull(board.World);
        }

        [Test]
        public void P12_TemporaryRunBoardRendersWithoutErrors()
        {
            GameApp app = AppRig.Boot();
            if (AppRig.ScreensInstalled(app)) Assert.Ignore("screens installed (P14)");
            BoardView board = app.Services.Board;
            Assert.IsNotNull(board.World, app.DescribeState());
            Assert.Greater(board.ShownCreatureCount, 0, "at least the hero");
            Assert.AreEqual(CellShade.Visible, board.ShadeAt(board.World.Hero.Pos));
        }

        [Test]
        public void P12_ScreenToCellRoundTrip()
        {
            GameApp app = AppRig.Boot();
            WalledRoom(app, true, out _);
            Camera cam = app.Services.Board.ViewCamera;
            Assert.IsNotNull(cam);
            if (cam.pixelWidth <= 0 || cam.pixelHeight <= 0) Assert.Ignore("no camera viewport in this editor");
            var cell = new Pos(3, 2);
            Vector3 screen = cam.WorldToScreenPoint(BoardView.CellCenter(cell));
            Vector2Int back = app.Services.Board.ScreenToCell(screen);
            Assert.AreEqual(cell.X, back.x);
            Assert.AreEqual(cell.Y, back.y);
        }
    }
}
