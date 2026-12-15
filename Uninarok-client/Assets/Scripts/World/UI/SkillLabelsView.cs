using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Os rótulos de texto sobre os personagens (SPEC-0015 FR-5, FR-9, FR-15; PLAN-0015 4.8, D8, D17): o nome da skill com "!!" sobre
    /// o lançador e a mensagem de recusa sobre o personagem próprio, lidos de <see cref="SkillTimeline.Labels"/>. Um pool fixo de
    /// <see cref="Label"/>s de UI Toolkit (<c>SkillLabels.uxml</c>, <c>SkillLabel.uxml</c> e <c>SkillLabels.uss</c>) feito de uma vez; o texto só é posto quando o rótulo do pool muda
    /// e a posição é só <c>style.translate</c>, então não há alocação por quadro. Em toda build.
    /// </summary>
    [DefaultExecutionOrder(960)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class SkillLabelsView : MonoBehaviour
    {
        /// <summary>Quanto o rótulo fica acima do topo da cabeça, em pixels de painel.</summary>
        const float Gap = 4f;

        public WorldBootstrap World;
        public StyleSheet Styles;
        /// <summary><c>UI/Skills/SkillLabels.uxml</c> (a camada).</summary>
        public VisualTreeAsset LayerTree;
        /// <summary><c>UI/Skills/SkillLabel.uxml</c> (um rótulo do pool).</summary>
        public VisualTreeAsset LabelTree;
        [Min(1)] public int Pool = 32;

        UIDocument _document;
        VisualElement _layer;
        Label[] _labels = Array.Empty<Label>();
        string[] _texts = Array.Empty<string>();
        int _shown;

        internal Func<SkillTimeline> Timeline { get; set; }
        internal UnitHead Head { get; set; }
        internal Func<Camera> CameraSource { get; set; }

        /// <summary>Rótulos à mostra no último quadro.</summary>
        internal int Shown => _shown;

        internal Label LabelAt(int i) => _labels[i];

        void OnEnable()
        {
            Timeline ??= () => World != null && World.Session != null ? World.Session.SkillTimeline : null;
            Head ??= HeadOfWorld;
            CameraSource ??= () => Camera.main;
            _document = GetComponent<UIDocument>();
            var root = _document.rootVisualElement;
            if (root == null) return;
            if (LayerTree == null || LabelTree == null)
            {
                Debug.LogWarning("[World] skill labels without UXML trees: skill labels are not shown");
                return;
            }
            _layer = LayerTree.CloneTree().Q("skill-labels");
            if (Styles != null) _layer.styleSheets.Add(Styles);
            root.Add(_layer);
            _labels = new Label[Mathf.Max(1, Pool)];
            _texts = new string[_labels.Length];
            for (int i = 0; i < _labels.Length; i++)
            {
                var label = LabelTree.CloneTree().Q<Label>("skill-label");
                _labels[i] = label;
                _layer.Add(label);
            }
        }

        void OnDisable()
        {
            _layer?.RemoveFromHierarchy();
            _layer = null;
            _labels = Array.Empty<Label>();
            _texts = Array.Empty<string>();
            _shown = 0;
        }

        bool HeadOfWorld(uint id, Camera camera, out Vector3 head)
        {
            head = default;
            return World != null && UnitHeads.Of(World.Presenter, id, camera, out head);
        }

        void LateUpdate() => Refresh();

        /// <summary>Põe os rótulos do timeline no pool (a cada quadro; os testes a chamam direto).</summary>
        internal void Refresh()
        {
            if (_layer == null) return;
            var timeline = Timeline?.Invoke();
            var camera = CameraSource?.Invoke();
            var panel = _layer.panel;
            int used = 0;
            if (timeline != null && camera != null && panel != null && Head != null)
            {
                var labels = timeline.Labels;
                for (int i = 0; i < labels.Length && used < _labels.Length; i++)
                {
                    ref readonly var l = ref labels[i];
                    if (!Head(l.UnitId, camera, out var head)) continue;
                    var s = camera.WorldToScreenPoint(head);
                    if (s.z <= camera.nearClipPlane) continue;
                    var at = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(s.x, Screen.height - s.y));
                    var label = _labels[used];
                    if (!ReferenceEquals(_texts[used], l.Text))
                    {
                        _texts[used] = l.Text;
                        label.text = l.Text;
                    }
                    var size = label.resolvedStyle;
                    float w = float.IsNaN(size.width) ? 0f : size.width, h = float.IsNaN(size.height) ? 0f : size.height;
                    label.style.translate = new Translate(Mathf.Round(at.x - w * 0.5f), Mathf.Round(at.y - h - Gap));
                    if (label.style.display != DisplayStyle.Flex) label.style.display = DisplayStyle.Flex;
                    used++;
                }
            }
            for (int i = used; i < _shown; i++) _labels[i].style.display = DisplayStyle.None;
            _shown = used;
        }
    }
}
