using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022 FR-1, FR-2, FR-5, FR-35, FR-38 (plano §4.6; T8.3): a barra escondida no modo do Enter, os ícones e o cadeado.
    public class ChatBarPlayTests : ChatPlayFixture
    {
        const string BarHiddenClass = "chat-window__bar--hidden";

        VisualElement Bar => Window.Q("chat-bar");
        Button Icon(string name) => Window.Q<Button>(name);
        Sprite PictureOf(string name) => Icon(name).resolvedStyle.backgroundImage.sprite;

        void AssertBar(bool shown, string when)
        {
            Assert.AreEqual(!shown, Bar.ClassListContains(BarHiddenClass), when);
            Assert.AreEqual(shown ? 1f : 0f, Bar.resolvedStyle.opacity, when);
            Assert.AreEqual(shown, Bar.worldBound.Overlaps(Window.Q("chat-slot").worldBound), when);
        }

        [UnityTest]
        public IEnumerator Bar_InTheEnterMode_ShowsOnlyWhileTyping_AndTheWindowKeepsItsSize()
        {
            yield return InGameWithChat();
            AssertBar(false, "FR-2: fora da digitação");
            Sprite off = PictureOf("chat-mode");
            float height = Window.layout.height;

            yield return Tap(_keyboard.enterKey);
            yield return Frames();
            Assert.IsTrue(HasFocus(MessageField), "o Enter foca o campo mesmo com a barra escondida");
            AssertBar(true, "digitando");
            Assert.AreNotSame(off, PictureOf("chat-mode"), "FR-38: o ícone acende");
            Assert.AreEqual(height, Window.layout.height, 0.5f, "a vaga da barra fica");

            yield return Tap(_keyboard.tabKey);
            yield return Frames();
            RecipientField.Focus();
            yield return Frames();
            AssertBar(true, "no destinatário também");

            yield return Tap(_keyboard.escapeKey);
            yield return Frames();
            AssertBar(false, "Esc sai do campo");
            Assert.AreSame(off, PictureOf("chat-mode"));
        }

        [UnityTest]
        public IEnumerator ModeIcon_DoesWhatBmDoes()
        {
            yield return InGameWithChat();
            yield return Click(Icon("chat-mode"));
            yield return Frames();
            Assert.IsTrue(HasFocus(MessageField), "FR-33: sempre focado");
            AssertBar(true, "sempre focado");

            yield return Click(Icon("chat-mode"));
            yield return Frames();
            Assert.IsFalse(HasFocus(MessageField), "de volta ao modo do Enter");
            AssertBar(false, "modo do Enter");
        }

        [UnityTest]
        public IEnumerator PressingABarButton_KeepsTheFieldAndTheBar()
        {
            yield return InGameWithChat();
            yield return Tap(_keyboard.enterKey);
            yield return Frames();

            Button button = Icon("chat-recipients");
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = button.worldBound.center }))
            {
                down.target = button;
                button.SendEvent(down);
            }
            yield return Frames();

            Assert.IsTrue(HasFocus(MessageField), "o aperto não tira o foco");
            AssertBar(true, "a barra continua sob o ponteiro");
        }

        [UnityTest]
        public IEnumerator Gear_OpensTheMenuOfTheActiveTab()
        {
            yield return InGameWithChat();
            TabButton("Público");
            yield return Click(TabButton("Batalha"));
            yield return Click(Icon("chat-gear"));
            yield return Frames();

            Assert.IsTrue(Item("EXP").ClassListContains(CheckedItemClass), "FR-38: os filtros da aba Batalha");
            Assert.IsFalse(Item("Falas").ClassListContains(CheckedItemClass));
        }

        [UnityTest]
        public IEnumerator Lock_Closed_TheWindowNeitherMovesNorResizes_AndIsRemembered()
        {
            yield return InGameWithChat();
            // Solta do canto, para o arrasto poder ir a qualquer lado.
            yield return Drag(Window, new Vector2(30f, -40f));
            Sprite open = PictureOf("chat-lock");
            yield return Click(Icon("chat-lock"));
            yield return Frames();
            Assert.AreNotSame(open, PictureOf("chat-lock"), "FR-38: o cadeado fecha");
            Rect locked = Window.layout;

            yield return Drag(Window, new Vector2(50f, -50f));
            yield return Drag(Window.Q("chat-resize"), new Vector2(0f, -60f));
            Assert.AreEqual(locked, Window.layout, "trancada");

            yield return RemoveChat();
            yield return AddChat();
            locked = Window.layout;
            yield return Drag(Window, new Vector2(50f, -50f));
            Assert.AreEqual(locked, Window.layout, "lembrado");

            yield return Click(Icon("chat-lock"));
            yield return Drag(Window.Q("chat-resize"), new Vector2(0f, -60f));
            Assert.Greater(Window.layout.height, locked.height, "aberto, volta a redimensionar");
            float x = Window.layout.x;
            yield return Drag(Window, new Vector2(50f, 0f));
            Assert.Greater(Window.layout.x, x, "e a arrastar");
        }
    }
}
