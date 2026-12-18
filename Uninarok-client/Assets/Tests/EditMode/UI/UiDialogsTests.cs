using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Uninarok.UI.Tests
{
    // SPEC-0023 FR-16, FR-18; PLAN-0023 4.6 e 6. Pilha de diálogos, Enter, Esc, captura, frame de liberação e CloseAll.
    public class UiDialogsTests
    {
        int _frame;
        VisualElement _layer;
        UiKeyboard _keyboard;
        UiDialogs _dialogs;
        List<string> _calls;

        [SetUp]
        public void SetUp()
        {
            _frame = 1;
            _layer = new VisualElement();
            _keyboard = new UiKeyboard(() => _frame, () => false);
            _dialogs = new UiDialogs(_layer, _keyboard, () => _frame,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml"));
            _calls = new List<string>();
        }

        void Confirm(string id) => _dialogs.Confirm(id, () => _calls.Add(id + " ok"), () => _calls.Add(id + " cancel"));

        bool Enter() => _keyboard.Submit.Dispatch();

        [Test]
        public void NoDialog_IsClosedAndConsumesNothing()
        {
            Assert.That(_dialogs.IsOpen, Is.False);
            Assert.That(_dialogs.BlocksInput, Is.False);
            Assert.That(_dialogs.TryEscape(), Is.False);
            Assert.That(Enter(), Is.False);
        }

        // SPEC-0029 FR-4; PLAN-0029 4.7. Valor inicial da caixa de quantidade.
        [TestCase(null, "20")]
        [TestCase(1, "1")]
        [TestCase(5, "5")]
        [TestCase(999, "20")]
        [TestCase(0, "1")]
        [TestCase(-3, "1")]
        public void Amount_Initial_StartsClampedTo1ToMax(int? initial, string expected)
        {
            _dialogs.Amount(20, _ => { }, null, initial);

            Assert.That(_layer.Q<TextField>().value, Is.EqualTo(expected));
        }

        [Test]
        public void Amount_Initial_OkConfirmsInitial()
        {
            int result = 0;
            _dialogs.Amount(20, value => result = value, null, 1);

            Enter();

            Assert.That(result, Is.EqualTo(1));
        }

        // SPEC-0029 FR-4: com label, o nome do item e só o OK; o Esc cancela e o Enter confirma.
        [Test]
        public void Amount_LabelWithoutCancel_ShowsNameAndOnlyOk_EscCancels_EnterConfirms()
        {
            bool cancelled = false;
            _dialogs.Amount(20, _ => { }, () => cancelled = true, 1, "Faca Envenenada", false);

            Assert.That(_layer.Q<Label>("dialog-text").text, Is.EqualTo("Faca Envenenada"));
            Assert.That(_layer.Q("dialog-buttons").childCount, Is.EqualTo(1));
            Assert.That(_layer.Q<Button>().text, Is.EqualTo("OK"));

            Assert.That(_dialogs.TryEscape(), Is.True);
            Assert.That(cancelled, Is.True);

            int result = 0;
            _dialogs.Amount(20, value => result = value, null, 3, "Faca", false);
            Enter();
            Assert.That(result, Is.EqualTo(3));
        }

        [Test]
        public void Amount_Default_KeepsQuantityTitleAndBothButtons()
        {
            _dialogs.Amount(20, _ => { }, null);

            Assert.That(_layer.Q<Label>("dialog-text").text, Is.EqualTo("Quantidade"));
            Assert.That(_layer.Q("dialog-buttons").childCount, Is.EqualTo(2));
        }

        [Test]
        public void Open_StacksInLayerAndBlocksWorld()
        {
            _dialogs.Message("a");
            Confirm("b");

            Assert.That(_dialogs.IsOpen, Is.True);
            Assert.That(_dialogs.BlocksInput, Is.True);
            Assert.That(_layer.childCount, Is.EqualTo(2));
            foreach (VisualElement dialog in _layer.Children())
            {
                Assert.That(dialog.ClassListContains("ui-blocks-world"), Is.True);
            }
        }

        [Test]
        public void Enter_Message_CallsOkAndCloses()
        {
            _dialogs.Message("a", () => _calls.Add("ok"));

            Assert.That(Enter(), Is.True);

            Assert.That(_calls, Is.EqualTo(new[] { "ok" }));
            Assert.That(_dialogs.IsOpen, Is.False);
            Assert.That(_layer.childCount, Is.Zero);
        }

        // O diálogo é o primeiro do Enter (prioridade 0): quem vem depois não roda.
        [Test]
        public void Enter_WithOpenDialog_DoesNotReachLowerPriorities()
        {
            int later = 0;
            _keyboard.Submit.Register(10, () => { later++; return true; });
            _dialogs.Message("a");

            Enter();

            Assert.That(later, Is.Zero);
        }

        [Test]
        public void Enter_OnlyTopDialogAnswers()
        {
            Confirm("a");
            Confirm("b");

            Enter();

            Assert.That(_calls, Is.EqualTo(new[] { "b ok" }));
            Assert.That(_layer.childCount, Is.EqualTo(1));
            Enter();
            Assert.That(_calls, Is.EqualTo(new[] { "b ok", "a ok" }));
            Assert.That(_dialogs.IsOpen, Is.False);
        }

        [Test]
        public void TryEscape_Confirm_CancelsOnlyTopDialog()
        {
            Confirm("a");
            Confirm("b");

            Assert.That(_dialogs.TryEscape(), Is.True);

            Assert.That(_calls, Is.EqualTo(new[] { "b cancel" }));
            Assert.That(_dialogs.IsOpen, Is.True);
            Assert.That(_layer.childCount, Is.EqualTo(1));
        }

        [Test]
        public void TryEscape_Message_ConsumesAndCloses()
        {
            _dialogs.Message("a");

            Assert.That(_dialogs.TryEscape(), Is.True);

            Assert.That(_dialogs.IsOpen, Is.False);
        }

        // FR-18: com um botão só, o Esc vale como o OK.
        [Test]
        public void TryEscape_Message_CallsOk()
        {
            _dialogs.Message("a", () => _calls.Add("ok"));

            _dialogs.TryEscape();

            Assert.That(_calls, Is.EqualTo(new[] { "ok" }));
        }

        [Test]
        public void Input_FieldUsesPasswordAndMaxLength()
        {
            _dialogs.Input("nascimento", true, 6, _ => { });

            TextField field = _layer.Q<TextField>();
            Assert.That(field, Is.Not.Null);
            Assert.That(field.isPasswordField, Is.True);
            Assert.That(field.maxLength, Is.EqualTo(6));
        }

        // FR-16: o texto digitado vai para o ok, e o campo não fica com ele depois de fechar.
        [Test]
        public void Enter_Input_PassesTextAndClearsField()
        {
            _dialogs.Input("nascimento", true, 6, text => _calls.Add(text));
            TextField field = _layer.Q<TextField>();
            field.value = "900101";

            Enter();

            Assert.That(_calls, Is.EqualTo(new[] { "900101" }));
            Assert.That(field.value, Is.Empty);
        }

        [Test]
        public void TryEscape_Input_CancelsAndClearsField()
        {
            _dialogs.Input("nascimento", true, 6, _ => _calls.Add("ok"), () => _calls.Add("cancel"));
            TextField field = _layer.Q<TextField>();
            field.value = "900101";

            _dialogs.TryEscape();

            Assert.That(_calls, Is.EqualTo(new[] { "cancel" }));
            Assert.That(field.value, Is.Empty);
        }

        [Test]
        public void Capture_HeldWhileAnyDialogIsOpen()
        {
            _dialogs.Message("a");
            _dialogs.Message("b");
            Assert.That(_keyboard.Captured, Is.True);

            _dialogs.TryEscape();
            _frame++;

            Assert.That(_keyboard.Captured, Is.True);
        }

        // A tecla que fechou o último diálogo não pode acionar outra coisa no mesmo frame.
        [Test]
        public void ClosedThisFrame_StillBlocksInputUntilNextFrame()
        {
            _dialogs.Message("a");
            _frame++;

            Enter();

            Assert.That(_dialogs.IsOpen, Is.False);
            Assert.That(_dialogs.BlocksInput, Is.True);
            Assert.That(_keyboard.Captured, Is.True);
            _frame++;
            Assert.That(_dialogs.BlocksInput, Is.False);
            Assert.That(_keyboard.Captured, Is.False);
        }

        // FR-18: a sessão caiu; nada do que estava aberto responde.
        [Test]
        public void CloseAll_ClosesEverythingWithoutCallbacks()
        {
            _dialogs.Message("a", () => _calls.Add("message ok"));
            Confirm("b");
            _dialogs.Input("c", false, 24, _ => _calls.Add("input ok"), () => _calls.Add("input cancel"));
            TextField field = _layer.Q<TextField>();
            field.value = "abc";

            _dialogs.CloseAll();

            Assert.That(_calls, Is.Empty);
            Assert.That(_dialogs.IsOpen, Is.False);
            Assert.That(_layer.childCount, Is.Zero);
            Assert.That(field.value, Is.Empty);
            _frame++;
            Assert.That(_keyboard.Captured, Is.False);
        }
    }
}
