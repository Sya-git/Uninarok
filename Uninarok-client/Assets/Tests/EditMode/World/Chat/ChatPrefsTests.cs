using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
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

        static readonly string[] Keys = { AlwaysFocusKey, HeightKey, HiddenKey };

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

        [Test, Ignore("pending T3.5")]
        public void WithNothingStored_TheModeIsEnter()
        {
            Assert.IsFalse(AlwaysFocus(NewPrefs()), "FR-2: o modo inicial");
        }

        [Test, Ignore("pending T3.5")]
        public void AlwaysFocus_SurvivesReopening_BothWays()
        {
            object prefs = NewPrefs();

            ChatKit.Set(prefs, "AlwaysFocus", true);
            Assert.IsTrue(AlwaysFocus(prefs));
            Assert.IsTrue(AlwaysFocus(NewPrefs()));

            ChatKit.Set(prefs, "AlwaysFocus", false);
            Assert.IsFalse(AlwaysFocus(NewPrefs()));
        }

        [TestCase("/bm", Ignore = "pending T3.5")]
        [TestCase("/battlemode", Ignore = "pending T3.5")]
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

        [Test, Ignore("pending T4.4")]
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
    }
}
