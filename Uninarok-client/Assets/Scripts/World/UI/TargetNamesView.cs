using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Units;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Os nomes na tela (SPEC-0021 FR-7 a FR-11; PLAN-0021 4.7): um rótulo para o alvo sob o mouse e outro para o
    /// monstro atacado (<c>Combat.MarkedTarget</c>), que não repete o primeiro. Só exibe: quem carrega os dados e pede os
    /// nomes é quem chama <see cref="Init"/>; antes dos dados chegarem, o que depende deles não aparece. O texto é
    /// composto só quando o nome, a quantidade ou os dados mudam e guardado por id; a posição só é escrita quando muda.
    /// Sem alocação por quadro para alvos conhecidos. Thread principal.
    /// </summary>
    [DefaultExecutionOrder(960)]
    [DisallowMultipleComponent]
    public sealed class TargetNamesView : MonoBehaviour
    {
        /// <summary>Mensagem do cliente para o item no chão: <c>%s : %d un</c>.</summary>
        const int ItemTemplateId = 183;

        /// <summary>Textos guardados; ao passar disso o cache recomeça.</summary>
        const int MaxCached = 256;

        internal delegate bool NameSource(uint id, out UnitName name);

        /// <summary>O ponto dos pés do alvo no mundo; falso quando ele não tem vista à mostra.</summary>
        internal delegate bool AnchorSource(uint id, out Vector3 point);

        // O texto de um id e o que o produziu. Version: a do nome, ou a quantidade do item.
        struct Composed
        {
            public TargetKind Kind;
            public int Version, ItemId, Data;
            public bool Identified;
            public string Text;
        }

        // O contorno: o texto em preto a 1 px para cada lado, atrás do rótulo colorido (PLAN-0021 D14).
        static readonly Vector2Int[] Around =
        {
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
        };

        // Um nome (âncora, contorno e rótulo) e o que já foi escrito nele, para não reescrever.
        sealed class Tag
        {
            public VisualElement Anchor;
            public Label Label;
            public readonly Label[] Outline = new Label[8];
            public float Width;
            public string Text;
            public Color Color;
            public bool Coloured, Shown;
            public float X = float.NaN, Y = float.NaN;
        }

        readonly Dictionary<uint, Composed> _texts = new Dictionary<uint, Composed>();
        readonly Tag _hover = new Tag();
        readonly Tag _attacked = new Tag();

        VisualElement _root;
        TargetUiSettings _settings;
        ClientMessageTable _messages;
        ItemDatabase _items;
        ClientTitleTable _titles;
        int _data; // muda a cada tabela que chega

        internal Func<WorldModel> Model { get; set; }
        internal Func<uint> Hover { get; set; }
        internal Func<uint> Marked { get; set; }
        internal NameSource Names { get; set; }
        internal AnchorSource Anchor { get; set; }
        internal Func<Camera> CameraSource { get; set; }

        internal Label HoverLabel => _hover.Label;
        internal Label AttackedLabel => _attacked.Label;

        /// <summary>
        /// Liga a vista ao mundo e põe os rótulos em <paramref name="layer"/> (a <c>UiRoot.WorldLayer</c>). Chamada uma
        /// vez, depois do <c>AddComponent</c>; as fontes já postas pelos testes são mantidas.
        /// </summary>
        internal void Init(WorldBootstrap world, OwnInput input, VisualElement layer, TargetUiSettings settings, StyleSheet styles)
        {
            _settings = settings;
            Model ??= () => world != null && world.Session != null ? world.Session.Model : null;
            Hover ??= () => input != null ? input.HoverTarget : 0;
            Marked ??= () => world != null && world.Session != null ? world.Session.Combat.MarkedTarget(world.Clock.Now) : 0;
            Names ??= (uint id, out UnitName name) =>
            {
                name = null;
                return world != null && world.Session != null && world.Session.Names.TryGet(id, out name);
            };
            Anchor ??= (uint id, out Vector3 point) => FeetOf(world, id, out point);
            CameraSource ??= () => UnitSystem.Camera != null ? UnitSystem.Camera : Camera.main;

            _root = new VisualElement { name = "target-names", pickingMode = PickingMode.Ignore };
            _root.AddToClassList("target-names");
            if (styles != null) _root.styleSheets.Add(styles);
            Build(_hover);
            Build(_attacked);
            layer.Add(_root);
        }

        internal void SetMessages(ClientMessageTable messages)
        {
            _messages = messages;
            _data++;
        }

        internal void SetItems(ItemDatabase items)
        {
            _items = items;
            _data++;
        }

        internal void SetTitles(ClientTitleTable titles)
        {
            _titles = titles;
            _data++;
        }

        /// <summary>Esconde os nomes e esquece os textos (troca de mapa ou saída do mundo).</summary>
        internal void Clear()
        {
            _texts.Clear();
            Hide(_hover);
            Hide(_attacked);
        }

        void LateUpdate() => Refresh();

        void OnDisable() => Clear();

        void OnDestroy() => _root?.RemoveFromHierarchy();

        /// <summary>Atualiza os dois rótulos (a cada quadro; os testes a chamam direto).</summary>
        internal void Refresh()
        {
            if (_root == null) return;
            var model = Model();
            var camera = CameraSource();
            bool ready = model != null && camera != null && _root.panel != null;
            uint hover = ready ? Hover() : 0;
            uint marked = ready ? Marked() : 0;
            Show(_hover, model, camera, hover);
            Show(_attacked, model, camera, marked != hover ? marked : 0);
        }

        void Build(Tag tag)
        {
            tag.Anchor = new VisualElement { pickingMode = PickingMode.Ignore };
            tag.Anchor.AddToClassList("target-name");
            for (int i = 0; i < Around.Length; i++)
            {
                var copy = tag.Outline[i] = NewLabel(tag.Anchor, "target-name__outline");
                copy.style.left = Around[i].x;
                copy.style.top = Around[i].y;
            }
            tag.Label = NewLabel(tag.Anchor, "target-name__text"); // por último: fica por cima
            _root.Add(tag.Anchor);
        }

        static Label NewLabel(VisualElement parent, string className)
        {
            // Sem rich text: o nome vem do servidor.
            var label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        void Show(Tag tag, WorldModel model, Camera camera, uint id)
        {
            if (id == 0 || !model.TryGetSlot(id, out int slot))
            {
                Hide(tag);
                return;
            }
            ref readonly var e = ref model[slot];
            var kind = TargetRules.KindOf(e, model.OwnId, !e.IsItem && EntityLookMapping.IsInvisible(e.Look));
            var text = TextOf(e, kind);
            if (text == null || !Anchor(id, out var feet))
            {
                Hide(tag);
                return;
            }
            var screen = camera.WorldToScreenPoint(feet);
            if (screen.z <= camera.nearClipPlane || !camera.pixelRect.Contains(screen))
            {
                Hide(tag);
                return;
            }

            var label = tag.Label;
            if (!ReferenceEquals(tag.Text, text))
            {
                tag.Text = text;
                label.text = text;
                for (int i = 0; i < tag.Outline.Length; i++) tag.Outline[i].text = text;
                tag.Width = 0f;
            }
            // Medida já no quadro em que o texto muda: a do layout só chega no seguinte, e o nome deslizaria.
            if (!(tag.Width > 0f))
                tag.Width = label.MeasureTextSize(text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
            var colour = ColourOf(kind, id);
            if (!tag.Coloured || tag.Color != colour)
            {
                tag.Coloured = true;
                tag.Color = colour;
                label.style.color = colour;
            }

            var offset = kind == TargetKind.Item ? _settings.ItemNameOffset : _settings.UnitNameOffset;
            var at = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y));
            float width = tag.Width > 0f ? tag.Width : 0f;
            float x = Mathf.Round(at.x + offset.x - width * 0.5f), y = Mathf.Round(at.y + offset.y);
            if (x != tag.X || y != tag.Y)
            {
                tag.X = x;
                tag.Y = y;
                tag.Anchor.style.translate = new Translate(x, y);
            }

            if (!tag.Shown)
            {
                tag.Shown = true;
                tag.Anchor.style.display = label.style.display = DisplayStyle.Flex;
            }
        }

        static void Hide(Tag tag)
        {
            if (!tag.Shown) return;
            tag.Shown = false;
            tag.Anchor.style.display = tag.Label.style.display = DisplayStyle.None;
        }

        // Nulo: nada a mostrar (sem nome ainda, sem os dados, ou um tipo sem nome).
        string TextOf(in Entity e, TargetKind kind)
        {
            UnitName name = null;
            int version;
            if (kind == TargetKind.Item) version = e.ItemAmount;
            else if (kind != TargetKind.None && Names(e.Id, out name)) version = name.Version;
            else return null;

            bool known = _texts.TryGetValue(e.Id, out var c);
            if (known && c.Kind == kind && c.Version == version && c.Data == _data
                && c.ItemId == e.ItemId && c.Identified == e.Identified) return c.Text;

            if (!known && _texts.Count >= MaxCached) _texts.Clear();
            c = new Composed
            {
                Kind = kind,
                Version = version,
                Data = _data,
                ItemId = e.ItemId,
                Identified = e.Identified,
                Text = kind == TargetKind.Item ? ItemText(e) : UnitText(kind, name),
            };
            _texts[e.Id] = c;
            return c.Text;
        }

        string ItemText(in Entity e)
        {
            if (_messages == null || _items == null || !_messages.TryGet(ItemTemplateId, out var template)) return null;
            return TargetNameFormat.Item(template, _items.Name((uint)e.ItemId, e.Identified), e.ItemAmount);
        }

        string UnitText(TargetKind kind, UnitName name)
        {
            string title = null;
            if (_titles != null) _titles.TryGet(name.TitleId, out title);
            return TargetNameFormat.Unit(kind, name, title);
        }

        // O id de uma unidade de jogador é o id da conta.
        Color ColourOf(TargetKind kind, uint id)
        {
            switch (kind)
            {
                case TargetKind.Monster: return _settings.Monster;
                case TargetKind.Npc: return _settings.Npc;
                case TargetKind.Item: return _settings.Item;
                default:
                    var gms = _settings.GmAccountIds;
                    for (int i = 0; i < gms.Length; i++)
                        if ((uint)gms[i] == id) return _settings.Gm;
                    return _settings.Player;
            }
        }

        static bool FeetOf(WorldBootstrap world, uint id, out Vector3 point)
        {
            point = default;
            var presenter = world != null ? world.Presenter : null;
            if (presenter == null) return false;
            Component view = presenter.ViewOf(id);
            if (view == null) view = presenter.ItemViewOf(id);
            if (view == null || !view.gameObject.activeInHierarchy) return false;
            point = view.transform.position;
            return true;
        }
    }
}
