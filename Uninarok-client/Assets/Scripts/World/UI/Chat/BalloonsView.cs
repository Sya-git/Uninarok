using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.World.View;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-9; PLAN-0022 4.7. Os balões de fala sobre as unidades, na UiRoot.WorldLayer: um pool feito de uma vez, um
    // balão por unidade, e a posição só em translate, sem alocar por frame. Componente à parte pela ordem de execução: a
    // posição é lida depois de a câmera e as unidades andarem. Thread principal.
    [DefaultExecutionOrder(960)]
    internal sealed class BalloonsView : MonoBehaviour
    {
        const int Pool = 64;
        /// <summary>Largura da âncora, que centra o balão: metade dela fica de cada lado da unidade.</summary>
        const float AnchorWidth = 220f;
        /// <summary>Quanto o balão fica acima do topo da cabeça, em pixels de painel.</summary>
        const float Gap = 4f;

        // Vaga livre: prazo zero.
        readonly uint[] _units = new uint[Pool];
        readonly float[] _expires = new float[Pool];
        readonly VisualElement[] _anchors = new VisualElement[Pool];
        readonly Label[] _labels = new Label[Pool];
        readonly Vector2[] _positions = new Vector2[Pool];
        VisualElement _layer;
        UnitHead _head;
        Func<Camera> _camera;

        /// <summary>Chamado uma vez, logo depois do AddComponent.</summary>
        public void Init(VisualElement layer, StyleSheet styles, UnitHead head, Func<Camera> camera)
        {
            _head = head;
            _camera = camera;
            _layer = new VisualElement { name = "chat-balloons", pickingMode = PickingMode.Ignore };
            _layer.AddToClassList("chat-balloons");
            if (styles != null) _layer.styleSheets.Add(styles);
            for (int i = 0; i < Pool; i++)
            {
                var anchor = new VisualElement { pickingMode = PickingMode.Ignore };
                anchor.AddToClassList("chat-balloons__anchor");
                anchor.style.width = AnchorWidth;
                // O texto é de jogador: sem marcação.
                var label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
                label.AddToClassList("chat-balloon");
                label.style.display = DisplayStyle.None;
                anchor.Add(label);
                _layer.Add(anchor);
                _anchors[i] = anchor;
                _labels[i] = label;
            }

            layer.Add(_layer);
        }

        /// <summary>A fala de uma unidade: troca o texto e o prazo do balão dela, ou ocupa uma vaga.</summary>
        public void Say(uint unit, string text, float seconds)
        {
            if (string.IsNullOrEmpty(text)) return;

            int slot = SlotFor(unit);
            // A vaga que muda de dono não aparece na posição do anterior.
            if (_units[slot] != unit) _labels[slot].style.display = DisplayStyle.None;
            _units[slot] = unit;
            _expires[slot] = Time.unscaledTime + seconds;
            _labels[slot].text = text;
        }

        public void Clear()
        {
            for (int i = 0; i < Pool; i++) Free(i);
        }

        // A da própria unidade; senão a de prazo mais curto, que é uma livre enquanto houver.
        int SlotFor(uint unit)
        {
            int shortest = 0;
            for (int i = 0; i < Pool; i++)
            {
                if (_expires[i] > 0f && _units[i] == unit) return i;
                if (_expires[i] < _expires[shortest]) shortest = i;
            }

            return shortest;
        }

        void Free(int slot)
        {
            _expires[slot] = 0f;
            _units[slot] = 0;
            _labels[slot].style.display = DisplayStyle.None;
        }

        void LateUpdate()
        {
            IPanel panel = _layer?.panel;
            if (panel == null) return;

            Camera camera = _camera();
            float now = Time.unscaledTime;
            for (int i = 0; i < Pool; i++)
            {
                if (_expires[i] <= 0f) continue;
                if (now >= _expires[i]) Free(i);
                else Place(i, camera, panel);
            }
        }

        // Sem a unidade à vista (saiu, ou o sprite ainda carrega) o balão fica escondido até o prazo.
        void Place(int slot, Camera camera, IPanel panel)
        {
            Label label = _labels[slot];
            Vector3 screen = default;
            bool seen = camera != null && _head(_units[slot], camera, out Vector3 head) &&
                        (screen = camera.WorldToScreenPoint(head)).z > camera.nearClipPlane;
            if (!seen)
            {
                label.style.display = DisplayStyle.None;
                return;
            }

            Vector2 at = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            var position = new Vector2(Mathf.Round(at.x - AnchorWidth * 0.5f), Mathf.Round(at.y - Gap));
            if (position != _positions[slot])
            {
                _positions[slot] = position;
                _anchors[slot].style.translate = new Translate(position.x, position.y);
            }

            label.style.display = DisplayStyle.Flex;
        }

        void OnDestroy() => _layer?.RemoveFromHierarchy();
    }
}
