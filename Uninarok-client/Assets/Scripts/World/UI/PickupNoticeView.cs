using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.ClientData;

namespace Uninarok.World.UI
{
    /// <summary>
    /// O aviso de coleta no alto e centro da tela (SPEC-0021 FR-13, FR-14; PLAN-0021 4.8): o item ganho com ícone, nome e
    /// quantidade, ou o motivo da recusa. Só um por vez: o novo substitui o atual e reinicia o tempo. Não pega o ponteiro.
    /// Só exibe: quem carrega os dados e assina os eventos é quem chama <see cref="Init"/>. O aviso que chega antes dos
    /// dados aparece quando eles chegam, se ainda dentro do tempo. Thread principal.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PickupNoticeView : MonoBehaviour
    {
        /// <summary>Mensagem do cliente para o item ganho: <c> - %d obtido.</c>.</summary>
        const int GainTemplateId = 696;

        enum Notice : byte { None, Gain, Refused }

        VisualElement _root, _box;
        Image _icon;
        Label _label;
        TargetUiSettings _settings;
        ClientMessageTable _messages;
        ItemDatabase _items;
        ItemIconCache _icons;

        Notice _notice;
        ItemGain _gain;
        byte _refusal;
        float _until;
        int _iconVersion;

        /// <summary>Relógio do tempo do aviso, em segundos.</summary>
        internal Func<float> Now { get; set; } = () => Time.unscaledTime;

        internal VisualElement Box => _box;
        internal Image Icon => _icon;
        internal Label Text => _label;

        /// <summary>
        /// Põe o bloco em <paramref name="layer"/> (a <c>UiRoot.HudLayer</c>). Chamada uma vez, depois do
        /// <c>AddComponent</c>.
        /// </summary>
        internal void Init(VisualElement layer, TargetUiSettings settings, StyleSheet styles)
        {
            _settings = settings;

            _root = new VisualElement { name = "pickup-notice", pickingMode = PickingMode.Ignore };
            _root.AddToClassList("pickup-notice");
            if (styles != null) _root.styleSheets.Add(styles);

            _box = new VisualElement { pickingMode = PickingMode.Ignore };
            _box.AddToClassList("pickup-notice__box");
            _icon = new Image { pickingMode = PickingMode.Ignore };
            _icon.AddToClassList("pickup-notice__icon");
            _label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
            _label.AddToClassList("pickup-notice__text");

            _box.Add(_icon);
            _box.Add(_label);
            _root.Add(_box);
            layer.Add(_root);
        }

        internal void SetMessages(ClientMessageTable messages)
        {
            _messages = messages;
            Compose();
        }

        /// <summary>O cache de ícones é de quem chama, que também o libera.</summary>
        internal void SetItems(ItemDatabase items, ItemIconCache icons)
        {
            _items = items;
            _icons = icons;
            Compose();
        }

        /// <summary>Um item entrou no inventário (<c>WorldSession.ItemAdded</c>).</summary>
        internal void ShowGain(ItemGain gain)
        {
            _gain = gain;
            Begin(Notice.Gain);
        }

        /// <summary>A coleta foi recusada (<c>OwnCombat.PickupRefused</c>).</summary>
        internal void ShowRefused(byte result)
        {
            _refusal = result;
            Begin(Notice.Refused);
        }

        /// <summary>Esconde o aviso (troca de mapa ou saída do mundo).</summary>
        internal void Clear()
        {
            _notice = Notice.None;
            if (_box == null) return;
            _icon.sprite = null;
            Display(_box, false);
        }

        void Update() => Refresh();

        void OnDisable() => Clear();

        void OnDestroy() => _root?.RemoveFromHierarchy();

        /// <summary>Encerra o aviso vencido e põe o ícone que chegou (a cada quadro; os testes a chamam direto).</summary>
        internal void Refresh()
        {
            if (_notice == Notice.None) return;
            if (Now() >= _until) Clear();
            else if (_notice == Notice.Gain && _icons != null && _icons.Version != _iconVersion) ShowIcon();
        }

        void Begin(Notice notice)
        {
            _notice = notice;
            _until = Now() + _settings.NoticeSeconds;
            Compose();
        }

        // Sem os dados de que o texto depende, o bloco fica escondido.
        void Compose()
        {
            if (_box == null) return;
            var text = _notice == Notice.Gain ? GainText() : _notice == Notice.Refused ? RefusedText() : null;
            if (text == null)
            {
                Display(_box, false);
                return;
            }
            _label.text = text;
            ShowIcon();
            Display(_box, true);
        }

        string GainText()
        {
            if (_messages == null || _items == null || !_messages.TryGet(GainTemplateId, out var template)) return null;
            return _items.FullName(_gain.ItemId, _gain.Identified, _gain.Refine) + ClientText.Format(template, _gain.Amount);
        }

        string RefusedText() =>
            _messages != null && _messages.TryGet(PickupMessages.MessageId(_refusal), out var text) ? text : null;

        // A recusa não tem ícone. A versão é lida antes do pedido: o ícone que chegar depois é visto no Refresh.
        void ShowIcon()
        {
            Sprite sprite = null;
            if (_notice == Notice.Gain && _icons != null)
            {
                _iconVersion = _icons.Version;
                _icons.TryGet(_gain.ItemId, _gain.Identified, out sprite);
            }
            _icon.sprite = sprite;
            Display(_icon, sprite != null);
        }

        static void Display(VisualElement element, bool shown) =>
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
