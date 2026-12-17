using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-16, FR-17 (plano §4.8, §6, T5.7): as teclas do chat (lista de emotes, macros, criação de sala, Alt+1 a Alt+0,
    // altura, esconder, páginas) e a de sentar obedecem ao KeyBindings: a padrão e a remapeada agem, e a antiga deixa de agir.
    // Mora ao lado do ConsumerKeyTests, e não nele, porque monta o mundo e o ChatBinder de verdade pelo ChatPlayFixture.
    public class ChatKeyBindingsPlayTests : ChatPlayFixture
    {
        KeyBindings Keys => _rig.World.Keys;

        UiWindow Panel(string name) => _root.HudLayer.parent.Q<UiWindow>(name);

        bool PanelOpen(string name) => Panel(name) is UiWindow window && window.IsOpen;

        string Help(string command) => _rig.World.Session.Chat.Commands.All.First(c => c.Name == command).Help;

        // Remapeia para Alt+; (ou Ctrl+;), que nenhuma outra ação usa.
        void Remap(int action, bool alt = true)
        {
            Assert.AreEqual(KeyAssign.Assigned, Keys.Assign(action, new KeyChord(UnityEngine.InputSystem.Key.Semicolon, alt: alt, ctrl: !alt)));
        }

        [UnityTest]
        public IEnumerator Panels_DefaultKeysToggle_AndRemappedReplaceThem()
        {
            yield return InGameWithChat();

            yield return Tap(_keyboard.lKey, _keyboard.leftAltKey);
            Assert.IsTrue(PanelOpen("chat.emotes"), "Alt+L abre a lista de emotes");
            yield return Tap(_keyboard.lKey, _keyboard.leftAltKey);
            Assert.IsFalse(PanelOpen("chat.emotes"), "Alt+L fecha");
            yield return Tap(_keyboard.mKey, _keyboard.leftAltKey);
            Assert.IsTrue(PanelOpen("chat.macros"), "Alt+M abre os macros");
            yield return Tap(_keyboard.mKey, _keyboard.leftAltKey);
            yield return Tap(_keyboard.cKey, _keyboard.leftAltKey);
            Assert.IsTrue(PanelOpen("chat.room.create"), "Alt+C abre a criação de sala");
            yield return Tap(_keyboard.cKey, _keyboard.leftAltKey);
            Assert.IsFalse(PanelOpen("chat.room.create"));

            Remap(KeyActions.EmoteList);
            Remap(KeyActions.Macros, alt: false);
            yield return Tap(_keyboard.lKey, _keyboard.leftAltKey);
            yield return Tap(_keyboard.mKey, _keyboard.leftAltKey);
            Assert.IsFalse(PanelOpen("chat.emotes"), "a antiga Alt+L não abre");
            Assert.IsFalse(PanelOpen("chat.macros"), "a antiga Alt+M não abre");
            yield return Tap(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsTrue(PanelOpen("chat.emotes"), "a nova da lista abre");
            yield return Tap(_keyboard.semicolonKey, _keyboard.leftCtrlKey);
            Assert.IsTrue(PanelOpen("chat.macros"), "a nova dos macros abre");
        }

        [UnityTest]
        public IEnumerator RoomCreate_Remapped_ReplacesAltC()
        {
            yield return InGameWithChat();
            Remap(KeyActions.RoomCreate);

            yield return Tap(_keyboard.cKey, _keyboard.leftAltKey);
            Assert.IsFalse(PanelOpen("chat.room.create"), "a antiga não abre");
            yield return Tap(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.IsTrue(PanelOpen("chat.room.create"), "a nova abre");
        }

        [UnityTest]
        public IEnumerator MacroKeys_DefaultAndRemapped_SayTheMacro()
        {
            const string MacrosKey = "Uninarok.chat.macros";
            bool had = PlayerPrefs.HasKey(MacrosKey);
            string saved = had ? PlayerPrefs.GetString(MacrosKey) : null;
            try
            {
                new Uninarok.World.UI.Chat.PlayerPrefsChatPrefs().SetMacro(0, "oi do macro");
                yield return InGameWithChat();

                yield return Tap(_keyboard.digit1Key, _keyboard.leftAltKey);
                Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT), "Alt+1 diz o macro 1");

                Remap(KeyActions.Macro(0));
                yield return Tap(_keyboard.digit1Key, _keyboard.leftAltKey);
                Assert.AreEqual(1, Sent(PacketIds.GLOBAL_CHAT), "a antiga não diz");
                yield return Tap(_keyboard.semicolonKey, _keyboard.leftAltKey);
                Assert.AreEqual(2, Sent(PacketIds.GLOBAL_CHAT), "a nova diz");
            }
            finally
            {
                if (had) PlayerPrefs.SetString(MacrosKey, saved);
                else PlayerPrefs.DeleteKey(MacrosKey);
            }
        }

        [UnityTest]
        public IEnumerator Height_AndHide_DefaultAndRemapped()
        {
            yield return InGameWithChat();
            float before = Window.layout.height;
            yield return Tap(_keyboard.f10Key);
            Assert.Greater(Mathf.Abs(Window.layout.height - before), 0.5f, "F10 muda a altura");

            Remap(KeyActions.ChatHeight);
            float now = Window.layout.height;
            yield return Tap(_keyboard.f10Key);
            Assert.AreEqual(now, Window.layout.height, 0.5f, "a antiga F10 não muda");
            yield return Tap(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.Greater(Mathf.Abs(Window.layout.height - now), 0.5f, "a nova muda");

            yield return Tap(_keyboard.f10Key, _keyboard.leftAltKey);
            Assert.AreEqual(DisplayStyle.None, Window.resolvedStyle.display, "Alt+F10 esconde");
            Remap(KeyActions.ChatHide, alt: false);
            yield return Tap(_keyboard.f10Key, _keyboard.leftAltKey);
            Assert.AreEqual(DisplayStyle.None, Window.resolvedStyle.display, "a antiga não mostra");
            yield return Tap(_keyboard.semicolonKey, _keyboard.leftCtrlKey);
            Assert.AreEqual(DisplayStyle.Flex, Window.resolvedStyle.display, "a nova mostra");
        }

        [UnityTest]
        public IEnumerator Pages_DefaultAndRemapped_ScrollTheHistory()
        {
            yield return InGameWithChat();
            for (int i = 0; i < 60; i++) AddLine("linha " + i);
            yield return Frames(8);
            ScrollView scroll = History;
            float bottom = scroll.scrollOffset.y;

            yield return Tap(_keyboard.pageUpKey);
            float up = scroll.scrollOffset.y;
            Assert.Less(up, bottom, "Page Up sobe");

            Remap(KeyActions.ChatPageDown);
            yield return Tap(_keyboard.pageDownKey);
            Assert.AreEqual(up, scroll.scrollOffset.y, 0.5f, "a antiga Page Down não desce");
            yield return Tap(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.Greater(scroll.scrollOffset.y, up, "a nova desce");
        }

        [UnityTest]
        public IEnumerator Help_OfChatAndEmotion_FollowsTheKeyBindings()
        {
            yield return InGameWithChat();
            StringAssert.Contains("Alt+C", Help("/chat"));
            StringAssert.Contains("Alt+L", Help("/emotion"));

            Remap(KeyActions.RoomCreate);
            yield return Frames(3);
            StringAssert.Contains("(também " + Keys.Label(KeyActions.RoomCreate) + ")", Help("/chat"));
            StringAssert.DoesNotContain("Alt+C", Help("/chat"));
        }

        [UnityTest]
        public IEnumerator Sit_DefaultAndRemapped()
        {
            yield return InGameWithChat();
            yield return Tap(_keyboard.insertKey);
            Assert.AreEqual(1, Sent(PacketIds.REQUEST_ACT), "Insert senta");

            Remap(KeyActions.Sit);
            yield return Tap(_keyboard.insertKey);
            Assert.AreEqual(1, Sent(PacketIds.REQUEST_ACT), "a antiga não senta");
            yield return Tap(_keyboard.semicolonKey, _keyboard.leftAltKey);
            Assert.AreEqual(2, Sent(PacketIds.REQUEST_ACT), "a nova senta");
        }
    }
}
