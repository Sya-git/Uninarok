using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0028 FR-5, FR-10 (PLAN-0028 4.5 e 6): as vistas da conversa com NPCs, em um painel real.
    public class NpcDialogViewTests
    {
        sealed class Positions : IWindowPositionStore
        {
            public bool TryLoad(string id, out Vector2 position)
            {
                position = default;
                return false;
            }

            public void Save(string id, Vector2 position) { }
        }

        GameObject _go;
        VisualElement _layer;
        StyleSheet _styles;

        [SetUp]
        public void Setup()
        {
            _go = new GameObject("Npc Dialog Views");
            _go.SetActive(false);
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _go.SetActive(true);
            _layer = new VisualElement { pickingMode = PickingMode.Ignore };
            _layer.style.position = Position.Absolute;
            _layer.style.left = _layer.style.top = _layer.style.right = _layer.style.bottom = 0f;
            document.rootVisualElement.Add(_layer);
            _styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Scripts/World/UI/Npc/NpcDialog.uss");
        }

        [UnityTearDown]
        public IEnumerator TearDownViews()
        {
            Object.Destroy(_go);
            yield return null;
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Cliques do botão esquerdo no meio do elemento; o segundo de um duplo clique vem com clickCount 2. Os eventos vão
        // direto ao painel: em batch mode, sem a Game View em foco, o mouse do Input System não chega ao UI Toolkit.
        static IEnumerator Click(VisualElement element, int times = 1)
        {
            for (int i = 1; i <= times; i++)
            {
                var mouse = new Event
                {
                    type = EventType.MouseDown, button = 0, clickCount = i, mousePosition = element.worldBound.center,
                };
                using (PointerDownEvent down = PointerDownEvent.GetPooled(mouse))
                {
                    down.target = element;
                    element.SendEvent(down);
                }

                mouse.type = EventType.MouseUp;
                using (PointerUpEvent up = PointerUpEvent.GetPooled(mouse))
                {
                    up.target = element;
                    element.SendEvent(up);
                }
            }
            yield return Frames();
        }

        static List<string> Options(int count)
        {
            var options = new List<string>();
            for (int i = 0; i < count; i++) options.Add("Option " + i);
            return options;
        }

        static void AssertVisible(NpcMenuView menu)
        {
            Rect row = menu.Rows[menu.SelectedIndex].worldBound, view = menu.Scroll.contentViewport.worldBound;
            Assert.GreaterOrEqual(row.yMin, view.yMin - 1f, "linha " + menu.SelectedIndex + " acima da área visível");
            Assert.LessOrEqual(row.yMax, view.yMax + 1f, "linha " + menu.SelectedIndex + " abaixo da área visível");
        }

        [UnityTest]
        public IEnumerator Menu_ClickSelects_DoubleClickAndOkChoose_CancelAsks()
        {
            var menu = new NpcMenuView(_layer, new Positions(), null, _styles);
            var chosen = new List<int>();
            int cancelled = 0;
            menu.Chosen += chosen.Add;
            menu.CancelClicked += () => cancelled++;
            menu.Refresh(NpcPrompt.Menu, Options(3));
            yield return Frames();
            Assert.AreEqual(0, menu.SelectedIndex, "a primeira vem selecionada");

            yield return Click(menu.Rows[2]);
            Assert.AreEqual(2, menu.SelectedIndex, "um clique seleciona");
            Assert.IsEmpty(chosen, "um clique não escolhe");

            menu.Refresh(NpcPrompt.Menu, Options(3));
            Assert.AreEqual(2, menu.SelectedIndex, "as mesmas opções mantêm a seleção");

            yield return Click(menu.Rows[1], times: 2);
            CollectionAssert.AreEqual(new[] { 1 }, chosen, "duplo clique escolhe a linha");

            yield return Click(menu.OkButton);
            CollectionAssert.AreEqual(new[] { 1, 1 }, chosen, "OK escolhe a selecionada");

            yield return Click(menu.CancelButton);
            Assert.AreEqual(1, cancelled);

            menu.Refresh(NpcPrompt.None, null);
            Assert.AreEqual(-1, menu.SelectedIndex);
            menu.Confirm();
            Assert.AreEqual(2, chosen.Count, "escondido, não escolhe");
        }

        [UnityTest]
        public IEnumerator Menu_ArrowsMoveWithoutWrapping_AndKeepTheSelectionVisible()
        {
            var menu = new NpcMenuView(_layer, new Positions(), null, _styles);
            menu.Refresh(NpcPrompt.Menu, Options(30));
            yield return Frames();

            menu.MoveSelection(-1);
            Assert.AreEqual(0, menu.SelectedIndex, "não dá a volta para o fim");

            for (int i = 1; i < 30; i++)
            {
                menu.MoveSelection(1);
                yield return Frames(1);
                Assert.AreEqual(i, menu.SelectedIndex);
                AssertVisible(menu);
            }
            Assert.Greater(menu.Scroll.scrollOffset.y, 0f, "a lista rolou");

            menu.MoveSelection(1);
            Assert.AreEqual(29, menu.SelectedIndex, "não dá a volta para o começo");

            for (int i = 28; i >= 0; i--)
            {
                menu.MoveSelection(-1);
                yield return Frames(1);
                Assert.AreEqual(i, menu.SelectedIndex);
                AssertVisible(menu);
            }
        }
    }
}
