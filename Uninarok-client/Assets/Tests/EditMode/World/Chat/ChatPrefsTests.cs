using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Uninarok.World.Chat;
using Uninarok.World.UI;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0022 FR-2, FR-5, FR-32, FR-33 (plano §4.4 a §4.6, §6): as preferências do chat lembradas neste computador. Escritos
    // antes do código (T3.1), por reflexão. O que o responsável tiver guardado volta no fim de cada teste.
    public sealed class ChatPrefsTests
    {
        const string AlwaysFocusKey = "Uninarok.chat.alwaysFocus";
        const string HeightKey = "Uninarok.chat.height";
        const string HiddenKey = "Uninarok.chat.hidden";
        const string TabsKey = "Uninarok.chat.tabs";
        const string MacrosKey = "Uninarok.chat.macros";

        static readonly string[] Keys = { AlwaysFocusKey, HeightKey, HiddenKey, TabsKey, MacrosKey };

        readonly Dictionary<string, (int Int, float Float, string Text)> _saved = new Dictionary<string, (int, float, string)>();
        Rig _rig;

        [SetUp]
        public void SetUp()
        {
            _saved.Clear();
            foreach (string key in Keys)
            {
                if (PlayerPrefs.HasKey(key))
                    _saved[key] = (PlayerPrefs.GetInt(key, int.MinValue), PlayerPrefs.GetFloat(key, float.NaN), PlayerPrefs.GetString(key));
                PlayerPrefs.DeleteKey(key);
            }
            _rig = null;
        }

        [TearDown]
        public void TearDown()
        {
            _rig?.Dispose();
            foreach (string key in Keys)
            {
                PlayerPrefs.DeleteKey(key);
                if (!_saved.TryGetValue(key, out var value)) continue;
                // Cada chave guarda um tipo só: os getters dos outros devolvem o valor padrão pedido.
                if (value.Text.Length > 0) PlayerPrefs.SetString(key, value.Text);
                else if (value.Int != int.MinValue) PlayerPrefs.SetInt(key, value.Int);
                else PlayerPrefs.SetFloat(key, value.Float);
            }
            PlayerPrefs.Save();
        }

        // Uma instância nova é o jogo reaberto: tudo o que ela sabe veio do computador.
        static object NewPrefs()
        {
            var type = typeof(UiWorldBinder).Assembly.GetType("Uninarok.World.UI.Chat.PlayerPrefsChatPrefs");
            Assert.IsNotNull(type, "sem o tipo Uninarok.World.UI.Chat.PlayerPrefsChatPrefs");
            Assert.IsTrue(ChatKit.TypeOf("IChatPrefs").IsAssignableFrom(type), "PlayerPrefsChatPrefs não é um IChatPrefs");
            return Activator.CreateInstance(type, true);
        }

        static bool AlwaysFocus(object prefs) => (bool)ChatKit.Get(prefs, "AlwaysFocus");

        // ---- modos (T3.5) ----

        [Test]
        public void WithNothingStored_TheModeIsEnter()
        {
            Assert.IsFalse(AlwaysFocus(NewPrefs()), "FR-2: o modo inicial");
        }

        [Test]
        public void AlwaysFocus_SurvivesReopening_BothWays()
        {
            object prefs = NewPrefs();

            ChatKit.Set(prefs, "AlwaysFocus", true);
            Assert.IsTrue(AlwaysFocus(prefs));
            Assert.IsTrue(AlwaysFocus(NewPrefs()));

            ChatKit.Set(prefs, "AlwaysFocus", false);
            Assert.IsFalse(AlwaysFocus(NewPrefs()));
        }

        [TestCase("/bm")]
        [TestCase("/battlemode")]
        public void Command_TogglesTheMode_SaysWhichStayed_AndSendsNothing(string command)
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            var chat = new OwnChatKit(_rig.Session);
            object prefs = NewPrefs();
            ChatKit.Call(chat.Chat, "UsePrefs", prefs);

            chat.Submit(command);
            string focused = chat.Only.Text;
            Assert.IsTrue(AlwaysFocus(prefs), "do modo do Enter ao sempre focado");
            Assert.IsTrue(AlwaysFocus(NewPrefs()), "FR-32: lembrado");

            chat.Log.ClearLines();
            chat.Submit(command);
            string enter = chat.Only.Text;
            Assert.IsFalse(AlwaysFocus(prefs));
            Assert.IsFalse(AlwaysFocus(NewPrefs()));

            Assert.IsNotEmpty(focused);
            Assert.IsNotEmpty(enter);
            Assert.AreNotEqual(focused, enter, "a resposta diz qual modo ficou");
            Assert.AreEqual(0, _rig.Client.Sent.Count, "nada vai ao servidor");
        }

        // ---- altura e visibilidade (T4.4) ----

        [Test]
        public void HeightAndVisibility_SurviveReopening()
        {
            object prefs = NewPrefs();
            Assert.IsFalse((bool)ChatKit.Get(prefs, "Hidden"), "a janela começa visível");

            ChatKit.Set(prefs, "Height", 217.5f);
            ChatKit.Set(prefs, "Hidden", true);

            object reopened = NewPrefs();
            Assert.AreEqual(217.5f, (float)ChatKit.Get(reopened, "Height"), 0.01f, "FR-5: a altura arrastada");
            Assert.IsTrue((bool)ChatKit.Get(reopened, "Hidden"));

            ChatKit.Set(reopened, "Hidden", false);
            Assert.IsFalse((bool)ChatKit.Get(NewPrefs(), "Hidden"));
        }

        // ---- macros (T5.7) ----

        // Casa 0 é o Alt+1; casa 9, o Alt+0.
        static string[] Macros(object prefs) =>
            Enumerable.Range(0, 10).Select(slot => (string)ChatKit.Call(prefs, "GetMacro", slot)).ToArray();

        static readonly string[] DefaultMacros = { "/!", "/?", "/ho", "/lv", "/swt", "/ic", "/an", "/ag", "/$", "/..." };

        [Test, Ignore("pending T5.7")]
        public void Macros_WithNothingStored_AreTheTenInitialEmotes()
        {
            CollectionAssert.AreEqual(DefaultMacros, Macros(NewPrefs()), "FR-22");
        }

        [Test, Ignore("pending T5.7")]
        public void Macros_SurviveReopening_AlsoWhenEmptied()
        {
            object prefs = NewPrefs();

            ChatKit.Call(prefs, "SetMacro", 0, "olá, \"mundo\"");
            ChatKit.Call(prefs, "SetMacro", 1, string.Empty);
            ChatKit.Call(prefs, "SetMacro", 9, "@where");

            var expected = (string[])DefaultMacros.Clone();
            expected[0] = "olá, \"mundo\"";
            expected[1] = string.Empty;
            expected[9] = "@where";
            CollectionAssert.AreEqual(expected, Macros(prefs));
            CollectionAssert.AreEqual(expected, Macros(NewPrefs()), "FR-22: lembrados neste computador");
        }

        // ---- abas (T4.6) ----

        static (string, ChatCategory)[] Tabs(ChatLog log) => log.Tabs.Select(t => (t.Name, t.Filter)).ToArray();

        [Test]
        public void Tabs_AndTheirFilters_SurviveReopening()
        {
            var log = new ChatLog();
            log.RemoveTab(1);
            log.Tabs[0].Name = "Só \"falas\"";
            log.Tabs[0].Filter = ChatCategory.Talk;
            log.AddTab("Loot");
            log.Tabs[1].Filter = ChatCategory.Item | ChatCategory.Exp;
            log.AddTab("Nada");
            log.Tabs[2].Filter = ChatCategory.None;
            ChatKit.Call(NewPrefs(), "SaveTabs", log);

            var reopened = new ChatLog();
            ChatKit.Call(NewPrefs(), "LoadTabs", reopened);

            CollectionAssert.AreEqual(Tabs(log), Tabs(reopened), "FR-6: nomes, ordem e filtros");
        }

        [Test]
        public void Tabs_WithNothingStored_AreTheTwoDefaultOnes()
        {
            var log = new ChatLog();

            ChatKit.Call(NewPrefs(), "LoadTabs", log);

            CollectionAssert.AreEqual(new[]
            {
                ("Conversa", ChatCategory.Talk | ChatCategory.Whisper | ChatCategory.Notice | ChatCategory.Item),
                ("Batalha", ChatCategory.Item | ChatCategory.Exp | ChatCategory.SkillFail),
            }, Tabs(log), "FR-6: conversa e batalha");
        }
    }
}
