using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0024 FR-1 (PLAN-0024 4.6, D9): a pilha do Esc com o mundo, o ChatBinder e o UiWorldBinder de verdade. Cada Esc faz uma coisa
    // só, nesta ordem: campo do chat, mira armada, janela da frente, menu.
    public class EscapeOrderPlayTests : ChatPlayFixture
    {
        const int FireWall = 18;

        UiWindow _window;
        RestartPromptView _view;

        RestartPrompt Restart => _rig.World.Session.Restart;
        SkillUseState AimState => _rig.World.Session.SkillUse.State;

        [UnityTest]
        public IEnumerator Escape_ActsOnFieldThenAimThenFrontWindowThenMenu_OneAction_PerKey()
        {
            yield return InGameWithChat();
            Arm();
            OpenWindow();
            OpenMenu();

            TextField field = MessageField;
            field.Focus();
            yield return Frames();
            Assert.IsTrue(HasFocus(field), "o campo do chat tem o foco");
            Assert.AreEqual(SkillUseState.Armed, AimState);

            // 1: só sai do campo.
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(HasFocus(field), "o primeiro Esc tira o foco do campo");
            Assert.AreEqual(SkillUseState.Armed, AimState, "a mira continua armada");
            Assert.IsTrue(_window.IsOpen, "a janela continua aberta");
            Assert.IsTrue(Restart.MenuOpen, "o menu continua aberto");

            // 2: só desarma a mira.
            yield return Tap(_keyboard.escapeKey);
            Assert.AreNotEqual(SkillUseState.Armed, AimState, "o segundo Esc cancela a mira");
            Assert.IsTrue(_window.IsOpen);
            Assert.IsTrue(Restart.MenuOpen);

            // 3: só fecha a janela da frente.
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_window.IsOpen, "o terceiro Esc fecha a janela");
            Assert.IsTrue(Restart.MenuOpen);

            // 4: só fecha o menu.
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(Restart.MenuOpen, "o quarto Esc fecha o menu");
        }

        [UnityTest]
        public IEnumerator FocusedField_WithArmedAim_FirstEscapeOnlyLeavesTheField()
        {
            yield return InGameWithChat();
            Arm();

            TextField field = MessageField;
            field.Focus();
            yield return Frames();
            Assert.IsTrue(HasFocus(field));

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(HasFocus(field), "saiu do campo");
            Assert.AreEqual(SkillUseState.Armed, AimState, "a mira não foi cancelada");

            yield return Tap(_keyboard.escapeKey);
            Assert.AreNotEqual(SkillUseState.Armed, AimState, "agora sim");
        }

        // Um Fire Wall armado, como no OwnInputArmedPlayTests.
        void Arm()
        {
            _rig.World.Session.UseSkills(Make<SkillSettings>(), null, null);
            _rig.Client.Deliver(OwnInputArmedPlayTests.FireWallList());
            _input.Bind();
            Assert.AreEqual(SkillUseResult.Armed, _rig.World.Session.SkillUse.Choose(FireWall));
        }

        void OpenWindow()
        {
            _window = new UiWindow("test.escape.window", "w", _root.Skin);
            _root.Windows.Add(_window, new Vector2(10f, 10f));
            _root.Windows.Open(_window);
            Assert.IsTrue(_window.IsOpen);
        }

        // O aviso na pilha, no lugar de 20; o menu abre pelo próprio Esc do modelo, vivo e em jogo.
        void OpenMenu()
        {
            var go = Track(new GameObject("Restart Prompt"));
            go.SetActive(false);
            go.AddComponent<UIDocument>().panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _view = go.AddComponent<RestartPromptView>();
            _view.World = _rig.World;
            go.SetActive(true);
            _ui.Prompt = _view;
            Restart.ToggleByEscape();
            Assert.IsTrue(Restart.MenuOpen, "menu aberto à mão");
        }
    }
}
