using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0022 FR-4, FR-6, FR-7 (plano §4.2, §6): abas e anel de linhas do ChatLog. Escritos antes do código (T2.1).
    public sealed class ChatLogTests
    {
        static LogKit NewLog() => new LogKit(ChatKit.New("ChatLog"));

        static string[] Texts(LogKit log, int tab = 0) => log.Lines(tab).Select(l => l.Text).ToArray();

        // Duas abas, uma de falas e outra de EXP.
        static LogKit TalkAndExp()
        {
            var log = NewLog();
            log.SingleTab(LogKit.Category("Talk"));
            Assert.IsTrue(log.AddTab("exp"));
            ChatKit.Set(log.Tabs[1], "Filter", LogKit.Category("Exp"));
            return log;
        }

        [Test, Ignore("pending T2.2")]
        public void Limits()
        {
            var type = ChatKit.TypeOf("ChatLog");
            Assert.AreEqual(400, ChatKit.Get(type, "MaxLines"));
            Assert.AreEqual(6, ChatKit.Get(type, "MaxTabs"));
        }

        [Test, Ignore("pending T2.2")]
        public void Add_KeepsTheLast400PerTab_AndSaysWhenTheOldestWasDropped()
        {
            var log = NewLog();
            log.SingleTab(LogKit.AllCategories);
            var dropped = new List<bool>();
            ChatKit.OnAny(log.Log, "Added", a => dropped.Add((bool)a[2]));

            for (int i = 0; i <= 400; i++) log.Add("Talk", "linha " + i);

            var texts = Texts(log);
            Assert.AreEqual(400, texts.Length);
            Assert.AreEqual(("linha 1", "linha 400"), (texts[0], texts[399]));
            Assert.AreEqual(401, dropped.Count);
            Assert.AreEqual(1, dropped.Count(d => d), "só a linha 401 descarta");
            Assert.IsTrue(dropped[400]);
        }

        [Test, Ignore("pending T2.2")]
        public void Add_GoesOnlyToTheTabsThatShowItsCategory_AndReportsTabAndLine()
        {
            var log = TalkAndExp();
            var added = new List<(int, string)>();
            ChatKit.OnAny(log.Log, "Added", a => added.Add(((int)a[0], new Line(a[1]).Text)));

            log.Add("Talk", "fala");
            log.Add("Exp", "exp");
            log.Add("SkillFail", "falha");

            CollectionAssert.AreEqual(new[] { "fala" }, Texts(log, 0));
            CollectionAssert.AreEqual(new[] { "exp" }, Texts(log, 1));
            CollectionAssert.AreEqual(new[] { (0, "fala"), (1, "exp") }, added);
        }

        [Test, Ignore("pending T2.2")]
        public void Add_WithCategoryNone_EntersEveryTab()
        {
            var log = TalkAndExp();

            log.Add("None", "ajuda");

            CollectionAssert.AreEqual(new[] { "ajuda" }, Texts(log, 0));
            CollectionAssert.AreEqual(new[] { "ajuda" }, Texts(log, 1));
        }

        [Test, Ignore("pending T2.2")]
        public void AddTab_UpToSix()
        {
            var log = NewLog();
            log.SingleTab(LogKit.AllCategories);

            for (int i = 2; i <= 6; i++) Assert.IsTrue(log.AddTab("aba " + i), "aba " + i);

            Assert.IsFalse(log.AddTab("sétima"));
            Assert.AreEqual(6, log.Tabs.Length);
            Assert.AreEqual("aba 6", ChatKit.Get(log.Tabs[5], "Name"));
        }

        [Test, Ignore("pending T2.2")]
        public void RemoveTab_TheLastOneStays()
        {
            var log = TalkAndExp();

            Assert.IsTrue(log.RemoveTab(0));
            Assert.IsFalse(log.RemoveTab(0));

            Assert.AreEqual(1, log.Tabs.Length);
            Assert.AreEqual("exp", ChatKit.Get(log.Tabs[0], "Name"));
        }

        [Test, Ignore("pending T2.2")]
        public void ClearLines_KeepsTabsAndFilters()
        {
            var log = TalkAndExp();
            log.Add("Talk", "fala");

            log.ClearLines();

            Assert.AreEqual(2, log.Tabs.Length);
            Assert.AreEqual(0, log.Lines(0).Length);
            Assert.AreEqual(LogKit.Category("Exp"), ChatKit.Get(log.Tabs[1], "Filter"));
        }
    }
}
