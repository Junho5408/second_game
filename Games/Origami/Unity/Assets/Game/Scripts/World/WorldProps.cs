using Origami.Core.Game;
using Origami.Core.Screens;
using Origami.Runtime.Folding;
using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// The room's information props (C-395 v3, CONTENT §6.7, ARCHITECTURE §2 "World"): <see cref="Calendar"/> (13 days, quota nights,
    /// paid quotas), <see cref="PaperStack"/> (sheets left, 0..6), <see cref="DeskBook"/> (book click; the current book's colour),
    /// <see cref="PriceTags"/> (<c>DisplayedPiece.Price</c>, popular, saturation), <see cref="Board"/> (today's popular book) and
    /// <see cref="Shelf"/> (the six spines, owned bright) and (T11) <see cref="StoryProps"/> (door letter, receipt, paper scale, lamp oil). They only read <c>ScreenFlow.Snapshot</c> (and the catalogue / calendar
    /// tables) and the only command they issue is <c>ScreenFlow.ToggleBook</c>.
    /// World does not know Gameplay: the owner passes the flow and the table (<see cref="Bind"/>) and drives the frame.
    /// <para>
    /// <b>Frame</b> (<see cref="Refresh"/>, once per frame after <c>FoldTable.ProcessFrame</c>): (1) <see cref="Show"/> the flow's
    /// snapshot when its reference changed (each view redraws only when its own value changed); (2) paper avoidance: the table's
    /// <c>TryGetPaperWorldBounds</c> widened by <see cref="PaperMargin"/> against the book's and the stack's home rectangles
    /// (<see cref="PropSlide"/>): book outward −x down to centre <see cref="BookMinX"/>, stack +x up to <see cref="StackMaxX"/>,
    /// moving at <see cref="SlideSpeed"/>; beyond the limit → Hidden at once (renderers off); (3) the desk-book click; (4) the price-tag
    /// pop-in.
    /// </para>
    /// <para>
    /// <b>Book click</b> (F-007 AC-06, C-191 "grab first"): seated, no overlay, pointer not over the GUI and on the table plane. The
    /// mouse ray is rebuilt from the camera position through the pointer's paper-plane point (<c>FoldTable.PaperToWorld</c> at the
    /// top layer) — the same ray <c>ScreenToPaper</c> intersected, so no screen position is needed. On <c>LeftDown</c>: a press on the
    /// book counts only if the table did <b>not</b> start a drag this frame (<c>!IsDragging</c>, paper wins). On <c>LeftUp</c> over
    /// the book after such a press → <c>Flow.ToggleBook()</c> (= B). A drag that started on the paper and ends over the book only
    /// folds. Walking: decoration, no command.
    /// </para>
    /// </summary>
    public sealed class WorldProps : MonoBehaviour
    {
        /// <summary>Paper bounds margin (m).</summary>
        public const float PaperMargin = 0.01f;

        /// <summary>Furthest centre x of the book (desk edge 1.8 + half width) / of the stack (desk edge 3.2 − half width).</summary>
        public const float BookMinX = 1.875f, StackMaxX = 3.1f;

        /// <summary>Slide speed (m/s): the longest slide 0.405 m takes &lt; 0.15 s.</summary>
        public const float SlideSpeed = 3.0f;

        private ScreenFlow _flow;
        private FoldTable _table;
        private GameSnapshot _shown;
        private bool _shownOnce;
        private bool _bookPress;
        private bool _built;

        public CalendarView Calendar { get; private set; }
        public PaperStackView PaperStack { get; private set; }
        public DeskBookView DeskBook { get; private set; }
        public PriceTagsView PriceTags { get; private set; }
        public BoardView Board { get; private set; }
        public ShelfView Shelf { get; private set; }

        /// <summary>[T11] Door letter, counter receipt, paper scale and lamp oil (C-395 "이야기 소품", CONTENT §6.10).</summary>
        public StoryPropsView StoryProps { get; private set; }

        /// <summary>Times <see cref="Flow"/>.ToggleBook was called by a book click (tests).</summary>
        internal int BookClicks { get; private set; }

        /// <summary>A press on the book is waiting for its release.</summary>
        internal bool BookPressed => _bookPress;

        internal ScreenFlow Flow => _flow;

        /// <summary>Connects the flow (snapshot + ToggleBook) and the table (paper bounds, drag state); either may be null.</summary>
        public void Bind(ScreenFlow flow, FoldTable table)
        {
            Build();
            _flow = flow;
            _table = table;
            _bookPress = false;
            _shownOnce = false;
            if (flow != null) Show(flow.Snapshot);
        }

        /// <summary>
        /// Shows <paramref name="snapshot"/> on every prop (null → day 1, no sheets, no tags, B1 only, no drawing change). Cheap when
        /// nothing changed: the calendar redraws only on a new day / paid quota, the board on a new popular book, the tags on a new
        /// display list, the shelf on a new owned set, the desk book on a new current book.
        /// </summary>
        public void Show(GameSnapshot snapshot)
        {
            Build();
            if (_shownOnce && ReferenceEquals(snapshot, _shown)) return;
            _shownOnce = true;
            _shown = snapshot;
            Calendar.Show(snapshot != null ? snapshot.Day : 1, snapshot != null ? snapshot.QuotasPaidCount : 0);
            PaperStack.Show(StackSheets(snapshot));
            PriceTags.Show(snapshot);
            Shelf.Show(snapshot?.OwnedBookIds);
            DeskBook.Show(snapshot?.CurrentBookId);
            if (snapshot != null) Board.Show(snapshot.PopularBookId);
            StoryProps.Show(snapshot);
        }

        /// <summary>
        /// Sheets on the desk stack (C-395): today's <c>SheetsLeft</c>; from the boss night on (T12, <c>Boss</c> not null) the boss
        /// sheets left (0..11, oil included). Null → 0.
        /// </summary>
        public static int StackSheets(GameSnapshot snapshot) =>
            snapshot == null ? 0 : snapshot.Boss != null ? snapshot.Boss.SheetsLeft : snapshot.SheetsLeft;

        /// <summary>One frame (see the class remarks). <paramref name="camera"/> = the rig camera (null → no book click). dt NaN/negative → 0.</summary>
        public void Refresh(PointerFrame pointer, Camera camera, float dt)
        {
            Build();
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            if (_flow != null) Show(_flow.Snapshot);
            Avoid(dt);
            BookClick(pointer, camera);
            PriceTags.Tick(dt);
        }

        private void Avoid(float dt)
        {
            Rect? paper = null;
            if (_table != null && _table.TryGetPaperWorldBounds(out var b))
            {
                var min = transform.InverseTransformPoint(b.min);
                var max = transform.InverseTransformPoint(b.max);
                paper = Rect.MinMaxRect(Mathf.Min(min.x, max.x) - PaperMargin, Mathf.Min(min.z, max.z) - PaperMargin,
                    Mathf.Max(min.x, max.x) + PaperMargin, Mathf.Max(min.z, max.z) + PaperMargin);
            }
            var bookPlace = PropSlide.Target(paper, DeskBookView.HomeFootprint, -1, BookMinX - DeskBookView.HomeCentre.x, out float bookOffset);
            DeskBook.Place(bookPlace, bookOffset, dt);
            var stackPlace = PropSlide.Target(paper, PaperStackView.HomeFootprint, +1, StackMaxX - PaperStackView.HomeCentre.x, out float stackOffset);
            PaperStack.Place(stackPlace, stackOffset, dt);
        }

        private void BookClick(PointerFrame p, Camera camera)
        {
            var flow = _flow;
            bool active = flow != null && _table != null && camera != null && flow.Overlay == Overlay.None &&
                          flow.Snapshot.Mode == WorkshopMode.Seated;
            if (!active)
            {
                _bookPress = false;
                return;
            }
            bool over = false;
            if (p.HasPaperPoint && !p.OverGui)
            {
                var eye = camera.transform.position;
                var dir = _table.PaperToWorld(p.PaperPoint, _table.TopLayer) - eye;
                over = dir.sqrMagnitude > 1e-12f && DeskBook.HitTest(new Ray(eye, dir));
            }
            if (p.LeftDown) _bookPress = over && !_table.IsDragging;
            if (p.LeftUp)
            {
                bool click = _bookPress && over && !_table.IsDragging;
                _bookPress = false;
                if (click)
                {
                    BookClicks++;
                    flow.ToggleBook();
                }
            }
            else if (!p.LeftHeld && !p.LeftDown)
            {
                _bookPress = false;
            }
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            Calendar = Child<CalendarView>("Calendar");
            PaperStack = Child<PaperStackView>("PaperStack");
            DeskBook = Child<DeskBookView>("DeskBook");
            PriceTags = Child<PriceTagsView>("PriceTags");
            Board = Child<BoardView>("ChalkBoardDrawing");
            Shelf = Child<ShelfView>("ShelfSpines");
            StoryProps = Child<StoryPropsView>("StoryProps");
        }

        private T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}
