using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Book;
using Origami.Core.Catalog;
using Origami.Runtime.UI;
using UnityEngine;

namespace Origami.Runtime.Book
{
    /// <summary>One spine of the book screen's spine row (C-392). Immutable.</summary>
    internal sealed class BookSpine
    {
        public BookSpine(string bookId, string label, bool owned, bool current, Color color)
        {
            BookId = bookId;
            Label = label;
            Owned = owned;
            Current = current;
            Color = color;
        }

        public string BookId { get; }

        /// <summary>"1".."6" (shelf number), BOSS <see cref="BookTexts.BossSpineLabel"/>.</summary>
        public string Label { get; }

        /// <summary>Readable (owned, or BOSS): drawn bright; otherwise dark with the padlock.</summary>
        public bool Owned { get; }

        /// <summary>The book on screen (brass underline).</summary>
        public bool Current { get; }

        /// <summary>Drawn colour = <see cref="BookColors.Shown"/>(book, owned).</summary>
        public Color Color { get; }

        /// <summary>The padlock icon is drawn on this spine.</summary>
        public bool Locked => !Owned;
    }

    /// <summary>
    /// IMGUI book view (C-392 v3, F-007, F-008, CONTENT §3): a spine row on top (B1..B6, plus BOSS when
    /// <see cref="IBookHost.BossPageAvailable"/>) — owned bright, locked dark with a padlock, colour = <c>BookDefinition.ColorHex</c>, a
    /// click = <c>OpenBook(b)</c> — and under it always a two-page spread (even, odd) of the current book:
    /// <c>BookPages.Get(CurrentBookId, page, OwnedBookIds)</c>. A locked book shows page 0 as its cover (name, line, grey silhouettes,
    /// price, money, the next quota and "사기", dimmed while money &lt; price) and seals every other page ("봉인됨 — 이 책을 사세요");
    /// B3 page 0 carries the S4 pencil note with the crane mark, BOSS page 0 the S10 note under <c>LastPageTitle</c>. A contents entry
    /// turns to its cover page.
    /// <para>
    /// The panel has no <c>Update</c> and no <c>OnGUI</c> (CODING_CONVENTION: the only OnGUI is <c>OrigamiGui</c>): the host GUI calls
    /// <see cref="Draw"/> from its OnGUI. <see cref="Prepare"/> builds pages, strings and textures and may be called outside OnGUI;
    /// <see cref="Draw"/> calls it itself when the book, the spread, the owned books, the money, the boss pages or the next quota
    /// changed. Every button only calls a <c>Click…</c> method, which only calls the <see cref="IBookHost"/>; the panel never changes
    /// game state. Textures are cached per (book, page, readable) — the only things a page picture depends on — and destroyed in
    /// <c>OnDestroy</c>.
    /// </para>
    /// </summary>
    public sealed class BookPanel : MonoBehaviour
    {
        /// <summary>Diagram/silhouette texture size in pixels (not part of the contract).</summary>
        internal const int TextureSize = 256;

        /// <summary>Page-0 entry silhouette and icon texture sizes.</summary>
        internal const int EntryTextureSize = 96, IconSize = 64;

        private const float Pad = 12f, FooterHeight = 46f, TitleHeight = 34f, ButtonHeight = 38f, Gap = 6f;
        private const float SpineRowHeight = 44f, SpineWidth = 46f, SpineGap = 6f;
        private const int TitleFontSize = 20, TextFontSize = 15, ButtonFontSize = 16, SmallFontSize = 13;

        // ORIGAMI-029 skin (C-194/C-192 "스킨만"): walnut cover with a brass border, pages in the paper panel colour #E9E2D0, ink #2E170A.
        internal static readonly Color PaperColor = WorkshopSkin.PaperPanel;
        internal static readonly Color InkColor = WorkshopSkin.Ink;
        private static readonly Color SealedInkColor = new Color(0.45f, 0.40f, 0.36f, 1f);
        private static readonly Color PageEdgeColor = new Color(0x57 / 255f, 0x35 / 255f, 0x1C / 255f, 0.6f);
        private static readonly Color BrassColor = new Color(0xEF / 255f, 0xDD / 255f, 0xA1 / 255f, 1f);
        private static readonly Color SpineInk = new Color(0xE9 / 255f, 0xE2 / 255f, 0xD0 / 255f, 1f);
        private static readonly Color DimmedButton = new Color(1f, 1f, 1f, 0.45f);
        private static readonly string[] NoIds = new string[0];

        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private IBookHost _host;
        private bool _prepared;
        private string _preparedBook;
        private int _preparedPage, _preparedMask, _preparedMoney, _preparedQuota;
        private bool _preparedBoss;
        private IReadOnlyList<BookSpine> _spines = new ReadOnlyCollection<BookSpine>(new BookSpine[0]);

        private GUIStyle _titleStyle, _textStyle, _buttonStyle, _smallStyle, _sealedStyle, _coverStyle, _spineStyle, _noteStyle;

        /// <summary>Left page of the last <see cref="Prepare"/> (null before the first Prepare or without a host).</summary>
        public BookPage LeftPage { get; private set; }

        /// <summary>Right page of the last <see cref="Prepare"/> (null when the left page is the book's last page).</summary>
        public BookPage RightPage { get; private set; }

        internal BookPageView LeftView { get; private set; }
        internal BookPageView RightView { get; private set; }

        /// <summary>The ← / → buttons of the spread (always both; drawn disabled at the first/last spread).</summary>
        internal IReadOnlyList<BookButton> SpreadButtons { get; } = new[]
        {
            new BookButton(BookButtonKind.TurnBack, BookTexts.PrevButton, null),
            new BookButton(BookButtonKind.TurnForward, BookTexts.NextButton, null),
        };

        /// <summary>The book of the prepared spread (the host's, null/unknown → B1); null before the first Prepare.</summary>
        internal string ShownBookId => _prepared ? _preparedBook : null;

        /// <summary>Spines of the last <see cref="Prepare"/>: B1..B6 (+ BOSS), left to right.</summary>
        internal IReadOnlyList<BookSpine> Spines => _spines;

        /// <summary>C-392 test hook: the book IDs of the spine row, left to right.</summary>
        internal IReadOnlyList<string> SpineBookIds
        {
            get
            {
                var ids = new List<string>();
                foreach (var s in _spines) ids.Add(s.BookId);
                return ids;
            }
        }

        internal bool CanTurnBack => LeftPage != null && LeftPage.Index > 0;

        internal bool CanTurnForward
        {
            get
            {
                if (LeftPage == null) return false;
                var book = BookCatalog.Find(LeftPage.BookId);
                return book != null && LeftPage.Index + 2 < book.PageCount;
            }
        }

        /// <summary>Number of cached textures (tests).</summary>
        internal int CachedTextureCount => _textures.Count;

        /// <summary>Connects the game (null = disconnect). Clears the prepared spread; textures stay cached.</summary>
        public void Bind(IBookHost host)
        {
            _host = host;
            _prepared = false;
            LeftPage = null;
            RightPage = null;
            LeftView = null;
            RightView = null;
            _spines = new ReadOnlyCollection<BookSpine>(new BookSpine[0]);
        }

        /// <summary>
        /// Builds the spine row and the current spread from the host (left = host page clamped to an even page of the current book,
        /// right = left + 1 when it exists), its page views and its textures. Does nothing when nothing changed since the last call.
        /// Without a host the pages are cleared. Safe outside OnGUI.
        /// </summary>
        public void Prepare()
        {
            if (_host == null)
            {
                Bind(null);
                return;
            }
            var book = CurrentBook();
            int page = book.ClampToSpread(_host.CurrentPage);
            var owned = OwnedList();
            int mask = OwnedMask(owned);
            int money = _host.Money;
            bool boss = _host.BossPageAvailable;
            var quota = _host.NextQuota;
            int quotaKey = quota == null ? 0 : quota.Number;
            if (_prepared && book.Id == _preparedBook && page == _preparedPage && mask == _preparedMask && money == _preparedMoney &&
                boss == _preparedBoss && quotaKey == _preparedQuota) return;

            LeftPage = BookPages.Get(book.Id, page, owned);
            RightPage = page + 1 < book.PageCount ? BookPages.Get(book.Id, page + 1, owned) : null;
            LeftView = BookPageView.Build(LeftPage, money, quota);
            RightView = RightPage != null ? BookPageView.Build(RightPage, money, quota) : null;
            _spines = BuildSpines(book.Id, owned, boss);
            _prepared = true;
            _preparedBook = book.Id;
            _preparedPage = page;
            _preparedMask = mask;
            _preparedMoney = money;
            _preparedBoss = boss;
            _preparedQuota = quotaKey;
            TextureFor(LeftPage);
            if (RightPage != null) TextureFor(RightPage);
            for (int i = 0; i < LeftView.Silhouettes.Count; i++) EntryTexture(i);
        }

        /// <summary>
        /// Picture of page <paramref name="page"/> of the current book for the host's owned books: step diagram, cover picture,
        /// finished shape, or the symbol table of page 1. Null for page 0 (its silhouettes are <see cref="EntryTexture"/>), sealed pages,
        /// pages outside the book, and without a host. Cached; the panel owns (and destroys) the texture.
        /// </summary>
        public Texture2D DiagramTexture(int page)
        {
            if (_host == null) return null;
            var book = CurrentBook();
            if (page < 0 || page >= book.PageCount) return null;
            var owned = OwnedList();
            BookPage p;
            bool fresh = _prepared && _preparedBook == book.Id && _preparedMask == OwnedMask(owned);
            if (fresh && LeftPage != null && LeftPage.Index == page) p = LeftPage;
            else if (fresh && RightPage != null && RightPage.Index == page) p = RightPage;
            else p = BookPages.Get(book.Id, page, owned);
            return TextureFor(p);
        }

        /// <summary>
        /// Page 0 entry <paramref name="index"/> (book order) of the current book as a small silhouette — grey while the book is locked
        /// (C-392 "회색 실루엣"), in paper colours when it is readable. Null without a host or out of range. Cached.
        /// </summary>
        internal Texture2D EntryTexture(int index)
        {
            if (_host == null) return null;
            var book = CurrentBook();
            if (index < 0 || index >= book.Models.Count) return null;
            bool readable = !book.Sellable || Contains(OwnedList(), book.Id);
            string key = book.Id + "|e" + index + "|" + (readable ? "1" : "0");
            if (_textures.TryGetValue(key, out var cached) && cached != null) return cached;
            var m = book.Models[index];
            var tex = DiagramRaster.RenderShape(m.ReferenceState, m.CoverRotationDeg, !readable, EntryTextureSize);
            _textures[key] = tex;
            return tex;
        }

        /// <summary>The padlock icon of locked spines (cached).</summary>
        internal Texture2D LockTexture => Icon("lock", () => DiagramRaster.RenderLock(IconSize));

        /// <summary>The crane mark of the B3 margin note (cached).</summary>
        internal Texture2D CraneTexture => Icon("crane", () => DiagramRaster.RenderCrane(IconSize));

        /// <summary>
        /// Spine click (C-392 <c>ClickSpine</c>): <c>host.OpenBook(bookId)</c> for a book of the spine row (Core decides, R-010);
        /// anything else (null, unknown, BOSS while not shown) and no host: nothing.
        /// </summary>
        public void ClickSpine(string bookId)
        {
            if (_host == null || bookId == null) return;
            if (!_prepared) Prepare();
            foreach (var s in _spines)
            {
                if (!string.Equals(s.BookId, bookId, StringComparison.Ordinal)) continue;
                _host.OpenBook(bookId);
                return;
            }
        }

        /// <summary>Contents entry button: <c>host.TurnPage(CoverPage)</c> of the model in the current book. Other IDs and no host: nothing.</summary>
        public void ClickContents(string modelId)
        {
            if (_host == null) return;
            var book = CurrentBook();
            if (modelId == null || !book.Contains(modelId)) return;
            _host.TurnPage(book.CoverPage(modelId));
        }

        /// <summary>"사기" (C-392 <c>ClickBuy</c>): <c>host.BuyBook(current book)</c> (Core accepts or rejects, F-008). No host: nothing.</summary>
        public void ClickBuy()
        {
            if (_host == null) return;
            _host.BuyBook(CurrentBook().Id);
        }

        /// <summary>← / → buttons (delta ∓2): <c>host.TurnPage(CurrentPage + delta)</c>, saturated to int. No host: nothing.</summary>
        public void ClickTurn(int delta)
        {
            if (_host == null) return;
            long target = (long)_host.CurrentPage + delta;
            _host.TurnPage((int)Math.Max(int.MinValue, Math.Min(int.MaxValue, target)));
        }

        /// <summary>What a drawn button does when clicked (Draw calls this; tests call it with the view's buttons).</summary>
        internal void Press(BookButton button)
        {
            if (button == null) return;
            switch (button.Kind)
            {
                case BookButtonKind.Contents:
                    ClickContents(button.ModelId);
                    break;
                case BookButtonKind.Buy:
                    ClickBuy();
                    break;
                case BookButtonKind.TurnBack:
                    ClickTurn(-2);
                    break;
                case BookButtonKind.TurnForward:
                    ClickTurn(2);
                    break;
                case BookButtonKind.Spine:
                    ClickSpine(button.BookId);
                    break;
            }
        }

        /// <summary>
        /// Draws the spine row and the spread into <paramref name="area"/> (GUI coordinates of the caller's current GUI.matrix). Only
        /// inside OnGUI. Without a host it draws nothing.
        /// </summary>
        public void Draw(Rect area)
        {
            if (_host == null) return;
            Prepare();
            if (LeftView == null) return;
            EnsureStyles();

            GUI.Box(area, GUIContent.none, _coverStyle);
            DrawSpines(new Rect(area.x + Pad, area.y + Pad * 0.5f, area.width - Pad * 2f, SpineRowHeight));

            float top = area.y + Pad * 0.5f + SpineRowHeight + Pad * 0.5f;
            float pageW = Mathf.Max(10f, (area.width - Pad * 3f) * 0.5f);
            float pageH = Mathf.Max(10f, area.yMax - top - Pad - FooterHeight);
            var leftRect = new Rect(area.x + Pad, top, pageW, pageH);
            var rightRect = new Rect(leftRect.xMax + Pad, top, pageW, pageH);
            DrawPage(LeftView, leftRect);
            if (RightView != null) DrawPage(RightView, rightRect);

            float fy = area.yMax - FooterHeight + (FooterHeight - ButtonHeight) * 0.5f;
            float bw = Mathf.Min(140f, pageW * 0.45f);
            var wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && CanTurnBack;
            if (GUI.Button(new Rect(area.x + Pad, fy, bw, ButtonHeight), SpreadButtons[0].Label, _buttonStyle)) Press(SpreadButtons[0]);
            GUI.enabled = wasEnabled && CanTurnForward;
            if (GUI.Button(new Rect(area.xMax - Pad - bw, fy, bw, ButtonHeight), SpreadButtons[1].Label, _buttonStyle)) Press(SpreadButtons[1]);
            GUI.enabled = wasEnabled;
        }

        private void DrawSpines(Rect row)
        {
            var spines = _spines;
            float w = Mathf.Min(SpineWidth, (row.width - SpineGap * Mathf.Max(0, spines.Count - 1)) / Mathf.Max(1, spines.Count));
            var oldColor = GUI.color;
            for (int i = 0; i < spines.Count; i++)
            {
                var s = spines[i];
                var r = new Rect(row.x + i * (w + SpineGap), row.y, w, row.height);
                GUI.color = s.Color;
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                if (s.Current)
                {
                    GUI.color = BrassColor;
                    GUI.DrawTexture(new Rect(r.x, r.yMax - 4f, r.width, 4f), Texture2D.whiteTexture);
                }
                GUI.color = oldColor;
                GUI.Label(new Rect(r.x, r.y + 2f, r.width, r.height * 0.5f), s.Label, _spineStyle);
                if (s.Locked)
                {
                    float icon = Mathf.Min(r.width, r.height) * 0.45f;
                    GUI.DrawTexture(new Rect(r.center.x - icon * 0.5f, r.yMax - icon - 5f, icon, icon), LockTexture, ScaleMode.ScaleToFit, true);
                }
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Press(new BookButton(BookButtonKind.Spine, s.Label, null, s.BookId));
            }
            GUI.color = oldColor;
        }

        private void DrawPage(BookPageView view, Rect r)
        {
            var oldColor = GUI.color;
            GUI.color = PageEdgeColor;
            GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), Texture2D.whiteTexture);
            GUI.color = PaperColor;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = oldColor;

            float x = r.x + 10f, w = Mathf.Max(10f, r.width - 20f);
            float y = r.y + 8f;
            float bottom = r.yMax - 22f;
            GUI.Label(new Rect(r.x, r.yMax - 22f, r.width, 20f), BookTexts.PageNumber(view.Page.Index), _smallStyle);

            if (view.Page.Sealed)
            {
                GUI.Label(new Rect(x, r.y, w, r.height - 22f), view.Lines.Count > 0 ? view.Lines[0] : BookTexts.Sealed, _sealedStyle);
                return;
            }

            if (view.Title.Length > 0)
            {
                // ORIGAMI-034: a long title wraps (the box grows) instead of being cut on a narrow page.
                float th = Mathf.Max(TitleHeight, _titleStyle.CalcHeight(new GUIContent(view.Title), w));
                GUI.Label(new Rect(x, y, w, th), view.Title, _titleStyle);
                y += th + Gap;
            }

            var tex = view.HasPicture ? DiagramTexture(view.Page.Index) : null;
            if (view.Page.Kind == BookPageKind.Symbols)
            {
                float side = Mathf.Max(10f, Mathf.Min(w * 0.38f, bottom - y));
                if (tex != null) GUI.DrawTexture(new Rect(x, y, side, side), tex, ScaleMode.ScaleToFit, true);
                float rowH = side / DiagramRaster.SymbolRows;
                for (int i = 0; i < view.Lines.Count && i < DiagramRaster.SymbolRows; i++)
                    GUI.Label(new Rect(x + side + Gap, y + i * rowH, w - side - Gap, rowH), view.Lines[i], _textStyle);
                return;
            }

            if (tex != null)
            {
                float side = Mathf.Max(10f, Mathf.Min(w, (bottom - y) * 0.55f));
                GUI.DrawTexture(new Rect(x + (w - side) * 0.5f, y, side, side), tex, ScaleMode.ScaleToFit, true);
                y += side + Gap;
            }

            if (view.Silhouettes.Count > 0)
            {
                // Locked cover: the grey silhouettes in one row with their names under them.
                int n = view.Silhouettes.Count;
                float cell = Mathf.Min(72f, (w - Gap * (n - 1)) / n);
                for (int i = 0; i < n; i++)
                {
                    var cr = new Rect(x + i * (cell + Gap), y, cell, cell);
                    var et = EntryTexture(i);
                    if (et != null) GUI.DrawTexture(cr, et, ScaleMode.ScaleToFit, true);
                    GUI.Label(new Rect(cr.x, cr.yMax, cell + Gap, 18f), view.Silhouettes[i].Name, _smallStyle);
                }
                y += cell + 20f + Gap;
            }

            foreach (var line in view.Lines)
            {
                float h = _textStyle.CalcHeight(new GUIContent(line), w);
                GUI.Label(new Rect(x, y, w, h), line, _textStyle);
                y += h + 2f;
            }

            var wasEnabled = GUI.enabled;
            foreach (var b in view.Buttons)
            {
                y += Gap;
                float bh = ButtonRowHeight(_buttonStyle, b.Label, w);
                var c = GUI.color;
                if (!b.Enabled) GUI.color = DimmedButton;   // dimmed "사기" (money < price); Core still decides when pressed
                if (GUI.Button(new Rect(x, y, w, bh), b.Label, _buttonStyle)) Press(b);
                GUI.color = c;
                y += bh;
            }
            GUI.enabled = wasEnabled;

            if (view.HasMargin)
            {
                // B3 page 0 margin (S4): crane mark + the master's pencil note at the bottom of the page.
                float icon = 28f;
                float h = _noteStyle.CalcHeight(new GUIContent(view.MarginText), w - icon - Gap);
                float my = Mathf.Max(y + Gap, bottom - h - 4f);
                GUI.DrawTexture(new Rect(x, my, icon, icon), CraneTexture, ScaleMode.ScaleToFit, true);
                GUI.Label(new Rect(x + icon + Gap, my, w - icon - Gap, h), view.MarginText, _noteStyle);
            }
        }

        /// <summary>
        /// Height of a page button: 38, or more when its (word-wrapped) label needs more lines at width <paramref name="width"/>
        /// (ORIGAMI-034: labels never clip on the narrow seated book).
        /// </summary>
        internal static float ButtonRowHeight(GUIStyle style, string label, float width)
        {
            if (style == null || string.IsNullOrEmpty(label)) return ButtonHeight;
            return Mathf.Max(ButtonHeight, style.CalcHeight(new GUIContent(label), width) + 4f);
        }

        /// <summary>
        /// Styles from the code-built <see cref="WorkshopSkin"/> (ORIGAMI-029): ink labels on the paper pages, walnut/brass buttons
        /// and cover, the Korean OS font (A-5). Created lazily inside OnGUI.
        /// </summary>
        private void EnsureStyles()
        {
            if (_titleStyle != null && _coverStyle != null && _coverStyle.normal.background != null) return;
            var skin = WorkshopSkin.Get();
            var font = KoreanFont.Get(TextFontSize);
            var label = new GUIStyle(skin.label) { padding = new RectOffset(0, 0, 0, 0), alignment = TextAnchor.UpperLeft };
            _titleStyle = new GUIStyle(label) { fontSize = TitleFontSize, fontStyle = FontStyle.Bold, wordWrap = true };
            _textStyle = new GUIStyle(label) { fontSize = TextFontSize, wordWrap = true };
            _smallStyle = new GUIStyle(label) { fontSize = SmallFontSize, alignment = TextAnchor.MiddleCenter };
            _sealedStyle = new GUIStyle(label) { fontSize = TitleFontSize, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            _noteStyle = new GUIStyle(label) { fontSize = SmallFontSize, wordWrap = true, fontStyle = FontStyle.Italic };
            _spineStyle = new GUIStyle(label) { fontSize = ButtonFontSize, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _buttonStyle = new GUIStyle(skin.button) { fontSize = ButtonFontSize, wordWrap = true };
            _coverStyle = new GUIStyle(skin.box);
            foreach (var s in new[] { _titleStyle, _textStyle, _smallStyle, _sealedStyle, _noteStyle, _spineStyle })
            {
                s.normal.textColor = InkColor;
                if (font != null) s.font = font;
            }
            _sealedStyle.normal.textColor = SealedInkColor;
            _noteStyle.normal.textColor = SealedInkColor;
            _spineStyle.normal.textColor = SpineInk;
            if (font != null) _buttonStyle.font = font;
        }

        /// <summary>The host's current book (null/unknown → B1).</summary>
        private BookDefinition CurrentBook()
        {
            var b = _host != null ? BookCatalog.Find(_host.CurrentBookId) : null;
            return b ?? BookCatalog.Find(BookIds.B1);
        }

        private static IReadOnlyList<BookSpine> BuildSpines(string current, IReadOnlyList<string> owned, bool boss)
        {
            var list = new List<BookSpine>();
            foreach (var b in BookCatalog.Books)
            {
                bool shelf = BookIds.IsShelfBook(b.Id);
                if (!shelf && !(boss && b.Id == BookIds.Boss)) continue;
                bool readable = !b.Sellable || Contains(owned, b.Id);
                string label = shelf ? b.Order.ToString(System.Globalization.CultureInfo.InvariantCulture) : BookTexts.BossSpineLabel;
                list.Add(new BookSpine(b.Id, label, readable, b.Id == current, BookColors.Shown(b.Id, readable)));
            }
            return new ReadOnlyCollection<BookSpine>(list);
        }

        private Texture2D TextureFor(BookPage p)
        {
            if (p == null || p.Sealed) return null;
            string key = p.BookId + "|" + p.Index;
            if (p.Kind == BookPageKind.Symbols) key = "symbols";
            if (_textures.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = null;
            switch (p.Kind)
            {
                case BookPageKind.Symbols:
                    tex = DiagramRaster.RenderSymbols(TextureSize);
                    break;
                case BookPageKind.Cover:
                    if (p.Cover != null) tex = DiagramRaster.RenderShape(p.Cover.Silhouette, p.Cover.RotationDeg, false, TextureSize);
                    break;
                case BookPageKind.Step:
                    if (p.Diagram != null) tex = DiagramRaster.Render(p.Diagram, TextureSize);
                    break;
                case BookPageKind.Complete:
                    if (p.CompleteShape != null)
                    {
                        var model = ModelCatalog.Find(p.ModelId);
                        tex = DiagramRaster.RenderShape(p.CompleteShape, model != null ? model.CoverRotationDeg : 0.0, false, TextureSize);
                    }
                    break;
            }
            if (tex == null) return null;
            _textures[key] = tex;
            return tex;
        }

        private Texture2D Icon(string key, Func<Texture2D> make)
        {
            if (_textures.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = make();
            _textures[key] = tex;
            return tex;
        }

        private IReadOnlyList<string> OwnedList()
        {
            var ids = _host != null ? _host.OwnedBookIds : null;
            return ids ?? (IReadOnlyList<string>)NoIds;
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            if (ids == null) return false;
            for (int i = 0; i < ids.Count; i++)
                if (string.Equals(ids[i], id, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Owned books as bits of their <c>BookCatalog.Books</c> index (cache key).</summary>
        private static int OwnedMask(IReadOnlyList<string> ids)
        {
            if (ids == null) return 0;
            int mask = 0;
            var books = BookCatalog.Books;
            for (int b = 0; b < books.Count && b < 31; b++)
                if (Contains(ids, books[b].Id)) mask |= 1 << b;
            return mask;
        }

        private void OnDestroy()
        {
            foreach (var tex in _textures.Values)
            {
                // Immediate: the textures are runtime-only objects owned by this panel, and nothing draws them after this.
                if (tex != null) DestroyImmediate(tex);
            }
            _textures.Clear();
        }
    }
}
