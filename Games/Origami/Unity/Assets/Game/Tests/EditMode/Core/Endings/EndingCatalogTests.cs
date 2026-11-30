using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Endings;

namespace Origami.Tests.Endings
{
    // C-335 / D-335 EndingCatalog — R-018 v3 table = CONTENT §8.
    public class EndingCatalogTests
    {
        [Test]
        public void D335_EndingsInPriorityOrder()
        {
            var e = EndingCatalog.Endings;
            Assert.AreEqual(4, e.Count);
            CollectionAssert.AreEqual(new[] { "BAD-1", "BAD-2", "TRUE", "GOOD" }, e.Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, e.Select(x => x.Priority).ToArray());
            CollectionAssert.AreEqual(new[] { "빚", "접힌 밤", "날아오른 용", "새벽" }, e.Select(x => x.DisplayName).ToArray());
            CollectionAssert.AreEqual(new[] { RetryKind.Chapter, RetryKind.LastNight, RetryKind.None, RetryKind.None },
                e.Select(x => x.Retry).ToArray());
        }

        [Test]
        public void R018_EndingTexts()
        {
            Assert.AreEqual("그날 밤 등불이 꺼졌다. 아침, 판매대 위에 처음 보는 종이 인형이 놓였다.", EndingCatalog.Find("BAD-1").Text);
            Assert.AreEqual("마지막 등불이 꺼졌다. 당신은 용의 마지막 주름이 되었다.", EndingCatalog.Find("BAD-2").Text);
            Assert.AreEqual("용이 날개를 펴고 달 속으로 날아갔다. 새벽, 열린 문 앞에 스승이 서 있었다.", EndingCatalog.Find("TRUE").Text);
            Assert.AreEqual("펼쳐진 종이 위에 스승의 글씨가 남았다. \"고맙다. 이제 네 공방이다.\" 문이 열렸다.", EndingCatalog.Find("GOOD").Text);
            Assert.AreEqual("공방의 등불은 그 뒤로도 꺼지지 않았다.", EndingCatalog.EpilogueText);
        }

        [Test]
        public void R024_EndingTextLength188()
        {
            // D-335: 4 ending texts + epilogue = 188 characters (42 + 32 + 44 + 48 + 22).
            CollectionAssert.AreEqual(new[] { 42, 32, 44, 48 }, EndingCatalog.Endings.Select(x => x.Text.Length).ToArray());
            Assert.AreEqual(188, EndingCatalog.Endings.Sum(x => x.Text.Length) + EndingCatalog.EpilogueText.Length);
        }

        [Test]
        public void D335_TextsHaveNoCornerBrackets()
        {
            foreach (var e in EndingCatalog.Endings)
            {
                StringAssert.DoesNotContain("「", e.Text, e.Id);
                StringAssert.DoesNotContain("」", e.Text, e.Id);
            }
            StringAssert.DoesNotContain("「", EndingCatalog.EpilogueText);
        }

        [Test]
        public void C335_Find()
        {
            foreach (var e in EndingCatalog.Endings)
                Assert.AreSame(e, EndingCatalog.Find(e.Id));
            Assert.IsNull(EndingCatalog.Find(null));
            Assert.IsNull(EndingCatalog.Find(""));
            Assert.IsNull(EndingCatalog.Find("good"), "Ordinal");
            Assert.IsNull(EndingCatalog.Find("E-01"), "v2 IDs are not v3 endings");
        }

        [Test]
        public void C335_EndingsIsReadOnly()
        {
            var list = (IList<EndingDefinition>)EndingCatalog.Endings;
            Assert.IsTrue(list.IsReadOnly);
            Assert.Throws<NotSupportedException>(() => list[0] = list[1]);
        }

        [Test]
        public void C335_RetryKindValues()
        {
            Assert.AreEqual(0, (int)RetryKind.None);
            Assert.AreEqual(1, (int)RetryKind.Chapter);
            Assert.AreEqual(2, (int)RetryKind.LastNight);
        }
    }
}
