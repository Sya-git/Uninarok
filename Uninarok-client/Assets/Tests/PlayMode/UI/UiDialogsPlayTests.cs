using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Uninarok.UI.PlayTests
{
    // SPEC-0026 FR-11; PLAN-0026 4.5. Caixa de quantidade num painel de verdade: sem ele o campo não avisa a mudança.
    public class UiDialogsPlayTests
    {
        GameObject _go;
        VisualElement _layer;
        UiKeyboard _keyboard;
        UiDialogs _dialogs;
        List<string> _calls;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("Dialogs");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _go.SetActive(true);
            yield return null;

            _layer = new VisualElement();
            document.rootVisualElement.Add(_layer);
            _keyboard = new UiKeyboard(() => Time.frameCount, () => false);
            _dialogs = new UiDialogs(_layer, _keyboard, () => Time.frameCount,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml"));
            _calls = new List<string>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_go);
            yield return null;
        }

        TextField Open(int max)
        {
            _dialogs.Amount(max, value => _calls.Add("ok " + value), () => _calls.Add("cancel"));
            return _layer.Q<TextField>();
        }

        void ClickOk()
        {
            Button ok = _layer.Query<Button>().Where(b => b.text == "OK").First();
            using (NavigationSubmitEvent evt = NavigationSubmitEvent.GetPooled())
            {
                evt.target = ok;
                ok.SendEvent(evt);
            }
        }

        [UnityTest]
        public IEnumerator Amount_FieldStartsAtMax()
        {
            TextField field = Open(20);

            Assert.That(field.value, Is.EqualTo("20"));
            yield break;
        }

        [UnityTest]
        public IEnumerator Amount_Ok_PassesTypedValue()
        {
            Open(20).value = "3";

            ClickOk();

            Assert.That(_calls, Is.EqualTo(new[] { "ok 3" }));
            Assert.That(_dialogs.IsOpen, Is.False);
            yield break;
        }

        [UnityTest]
        public IEnumerator Amount_ZeroOrEmpty_DoesNotConfirm()
        {
            TextField field = Open(20);

            foreach (string text in new[] { "0", "" })
            {
                field.value = text;
                ClickOk();
                Assert.That(_keyboard.Submit.Dispatch(), Is.True, "o Enter não passa adiante");
            }

            Assert.That(_calls, Is.Empty);
            Assert.That(_dialogs.IsOpen, Is.True);
            yield break;
        }

        [UnityTest]
        public IEnumerator Amount_AboveMax_ConfirmsMax()
        {
            Open(20).value = "999";

            _keyboard.Submit.Dispatch();

            Assert.That(_calls, Is.EqualTo(new[] { "ok 20" }));
            yield break;
        }

        [UnityTest]
        public IEnumerator Amount_NonDigits_AreRemoved()
        {
            TextField field = Open(20);

            field.value = "-1a2";

            Assert.That(field.value, Is.EqualTo("12"));
            yield break;
        }

        // Esc (pela pilha do UiRoot) e Cancelar respondem pelo mesmo caminho.
        [UnityTest]
        public IEnumerator Amount_Escape_CallsCancel()
        {
            Open(20);

            Assert.That(_dialogs.TryEscape(), Is.True);

            Assert.That(_calls, Is.EqualTo(new[] { "cancel" }));
            Assert.That(_dialogs.IsOpen, Is.False);
            yield break;
        }
    }
}
