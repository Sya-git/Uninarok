using System;
using Uninarok.ClientData;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.World;
using Uninarok.World.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.Front
{
    // SPEC-0023 FR-13, FR-14; PLAN-0023 4.11. Criação de personagem, por cima da seleção: as escolhas ficam no CreationModel e o
    // personagem é desenhado por um CharacterPortraits de uma célula. As posições são as das imagens do cliente original
    // (janela de 794x422 sobre o fundo de 997x626). Peça nula: estilo simples.
    internal sealed class CreationView
    {
        const string InvalidNameMessage = "O nome precisa ter de 4 a 23 caracteres.";
        const string SelectedClass = "front-create__choice--selected";
        const int Directions = 8;
        const int NameMaxLength = 23;   // o campo do fio; o CreationModel confere os bytes
        const int StyleColumns = 4;
        const float StyleLeft = 596f, StyleTop = 56f, StyleStepX = 39f, StyleStepY = 38f;
        const int ColourColumns = 5;
        const float ColourLeft = 616f, ColourTop = 304f, ColourStepX = 28f, ColourStepY = 27f;
        const float PortraitLeft = 442f, PortraitTop = 107f;   // põe os pés no pedestal desenhado na janela

        readonly NetworkFlow _flow;
        readonly UiDialogs _dialogs;
        readonly FrontSkin _skin;
        readonly Material _unitMaterial;
        readonly Func<ClientMessageTable> _messages;
        readonly Func<AddressablesUnitAssetSource> _source;   // o da seleção; nulo enquanto não carrega

        readonly Image _portrait;
        readonly TextField _name;
        readonly Button _make;
        readonly Choice _human;
        readonly Choice _doram;
        readonly Choice _male;
        readonly Choice _female;
        readonly Choice[] _styles = new Choice[FrontSkin.HumanHairStyles];
        readonly VisualElement[] _thumbnails = new VisualElement[FrontSkin.HumanHairStyles];
        readonly Choice[] _colours = new Choice[FrontSkin.HairColors];

        CharacterPortraits _portraits;

        internal VisualElement Root { get; }

        // Nulo com a janela fechada.
        internal CreationModel Model { get; private set; }

        internal UninarokDirection Facing { get; private set; }

        internal bool IsOpen => Model != null;

        // Fechada por cancelamento, sucesso ou saída da seleção.
        internal event Action Closed;

        internal CreationView(NetworkFlow flow, UiDialogs dialogs, FrontSkin skin, Material unitMaterial,
            Func<ClientMessageTable> messages, Func<AddressablesUnitAssetSource> source)
        {
            _flow = flow;
            _dialogs = dialogs;
            _skin = skin;
            _unitMaterial = unitMaterial;
            _messages = messages;
            _source = source;
            bool hasSkin = skin != null;

            // Cobre a seleção inteira: nenhum clique chega à grade.
            Root = new VisualElement { name = "front-creation" };
            Root.AddToClassList("front-create");
            Root.style.display = DisplayStyle.None;
            Root.Add(LoginView.CreateBackground(skin));

            var canvas = new VisualElement { name = "canvas" };
            canvas.AddToClassList("front-create__canvas");
            if (hasSkin && skin.CreationBackdrop != null)
                canvas.style.backgroundImage = new StyleBackground(skin.CreationBackdrop);
            Root.Add(canvas);

            var window = new VisualElement { name = "window" };
            window.AddToClassList("front-create__window");
            if (hasSkin && skin.CreationWindow != null) window.style.backgroundImage = new StyleBackground(skin.CreationWindow);
            else window.AddToClassList("front-create__window--plain");
            canvas.Add(window);

            var title = new Label("Criar personagem") { name = "title", pickingMode = PickingMode.Ignore };
            title.AddToClassList("front-create__title");
            window.Add(title);

            _human = CreateRace(window, "race-human", "Humano", CreationRace.Human, 46f,
                hasSkin ? skin.HumanOff : null, hasSkin ? skin.HumanOn : null);
            _doram = CreateRace(window, "race-doram", "Doram", CreationRace.Doram, 220f,
                hasSkin ? skin.DoramOff : null, hasSkin ? skin.DoramOn : null);

            _portrait = new Image { name = "portrait", pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
            _portrait.AddToClassList("front-create__item");
            Place(_portrait, PortraitLeft, PortraitTop);
            _portrait.style.width = CharacterPortraits.CellWidth;
            _portrait.style.height = CharacterPortraits.CellHeight;
            window.Add(_portrait);

            Button left = LoginView.CreateButton("rotate-left", "front-create__item", Text(skin, skin?.RotateLeftNormal, "<"),
                () => Rotate(-1), hasSkin ? skin.RotateLeftNormal : null, hasSkin ? skin.RotateLeftHover : null,
                hasSkin ? skin.RotateLeftPressed : null);
            Place(left, 418f, 216f);
            window.Add(left);

            Button right = LoginView.CreateButton("rotate-right", "front-create__item", Text(skin, skin?.RotateRightNormal, ">"),
                () => Rotate(1), hasSkin ? skin.RotateRightNormal : null, hasSkin ? skin.RotateRightHover : null,
                hasSkin ? skin.RotateRightPressed : null);
            Place(right, 556f, 216f);
            window.Add(right);

            _name = new TextField { name = "name", maxLength = NameMaxLength };
            _name.AddToClassList("front-create__name");
            _name.textEdition.placeholder = "Nome";
            window.Add(_name);

            _male = CreateSex(window, "sex-male", "M", AccountSex.SEX_MALE, 435f, hasSkin ? skin.MaleOff : null,
                hasSkin ? skin.MaleHover : null, hasSkin ? skin.MalePressed : null, hasSkin ? skin.MaleOn : null);
            _female = CreateSex(window, "sex-female", "F", AccountSex.SEX_FEMALE, 501f, hasSkin ? skin.FemaleOff : null,
                hasSkin ? skin.FemaleHover : null, hasSkin ? skin.FemalePressed : null, hasSkin ? skin.FemaleOn : null);

            for (int i = 0; i < _styles.Length; i++)
            {
                int style = i + 1;
                var choice = new Choice("style-" + style, style.ToString(), () => Change(model => model.SetHairStyle(style)),
                    hasSkin ? skin.HairStyleCellNormal : null, hasSkin ? skin.HairStyleCellHover : null,
                    hasSkin ? skin.HairStyleCellPressed : null, hasSkin ? skin.HairStyleCellSelected : null);
                Place(choice.Button, StyleLeft + i % StyleColumns * StyleStepX, StyleTop + i / StyleColumns * StyleStepY);
                var thumbnail = new VisualElement { name = "thumbnail", pickingMode = PickingMode.Ignore };
                thumbnail.AddToClassList("front-create__thumbnail");
                choice.Button.Add(thumbnail);
                window.Add(choice.Button);
                _styles[i] = choice;
                _thumbnails[i] = thumbnail;
            }

            for (int i = 0; i < _colours.Length; i++)
            {
                int colour = i;
                var choice = new Choice("colour-" + colour, colour.ToString(),
                    () => Change(model => model.SetHairColour(colour)), Piece(skin?.HairColorOff, i),
                    Piece(skin?.HairColorHover, i), Piece(skin?.HairColorPressed, i), Piece(skin?.HairColorOn, i));
                Place(choice.Button, ColourLeft + i % ColourColumns * ColourStepX, ColourTop + i / ColourColumns * ColourStepY);
                window.Add(choice.Button);
                _colours[i] = choice;
            }

            bool makeSkinned = hasSkin && skin.MakeNormal != null;
            _make = LoginView.CreateButton("make", "front-create__item", makeSkinned ? string.Empty : "Criar", Confirm,
                hasSkin ? skin.MakeNormal : null, hasSkin ? skin.MakeHover : null, hasSkin ? skin.MakePressed : null);
            Place(_make, 506f, 378f);
            if (makeSkinned)
            {
                var caption = new Label("Criar") { pickingMode = PickingMode.Ignore };
                caption.AddToClassList("front-create__make-caption");
                _make.Add(caption);
            }
            window.Add(_make);

            Button close = LoginView.CreateButton("close", "front-create__item", Text(skin, skin?.CreationCloseNormal, "X"),
                Cancel, hasSkin ? skin.CreationCloseNormal : null, hasSkin ? skin.CreationCloseHover : null,
                hasSkin ? skin.CreationClosePressed : null);
            Place(close, 768f, 9f);
            window.Add(close);
        }

        // Sempre começa das escolhas iniciais, com o sexo da conta.
        internal void Open(byte slot, AccountSex sex)
        {
            if (IsOpen) return;
            Model = new CreationModel(slot, sex);
            Facing = UninarokDirection.South;
            _name.SetValueWithoutNotify(string.Empty);
            Root.style.display = DisplayStyle.Flex;
            Draw();
            Refresh();
            // Só no próximo update do painel o campo recém-mostrado aceita o foco.
            Root.schedule.Execute(FocusName);
        }

        // Solta o retrato antes de a seleção soltar a fonte dos assets.
        internal void Close()
        {
            if (!IsOpen) return;
            Model = null;
            _portraits?.Dispose();
            _portraits = null;
            _portrait.image = null;
            // Um campo escondido que continuasse focado seguraria o teclado.
            (Root.focusController?.focusedElement as VisualElement)?.Blur();
            Root.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        internal void Tick(float deltaTime)
        {
            if (!IsOpen) return;
            // A fonte pode chegar depois de a janela abrir.
            if (_portraits == null) DrawPortrait();
            _portraits?.Tick(deltaTime);
        }

        // Com o pedido em curso nada é reenviado.
        internal void Refresh()
        {
            if (IsOpen) _make.SetEnabled(_flow.State == FlowState.CharSelection);
        }

        // Enter ou o botão de criar.
        internal void Confirm()
        {
            if (!AcceptsInput()) return;
            Model.SetName(_name.value);
            if (!Model.TryBuildDraft(out CharacterDraft draft))
            {
                _dialogs.Message(InvalidNameMessage, FocusName);
                return;
            }

            _flow.CreateCharacter(in draft);
        }

        // Esc ou o X: volta à seleção.
        internal void Cancel()
        {
            if (!IsOpen || _dialogs.BlocksInput || _flow.State != FlowState.CharSelection) return;
            Close();
        }

        // 0x006E: mostra o motivo; as escolhas ficam como estão.
        internal void ShowRefusal(byte code)
        {
            if (IsOpen) _dialogs.Message(FrontMessages.ForCreation(code, _messages()), FocusName);
        }

        bool AcceptsInput() => IsOpen && _flow.State == FlowState.CharSelection && !_dialogs.BlocksInput
            && _flow.Character.PinGate == PinGate.Passed;

        void Change(Action<CreationModel> change)
        {
            if (!AcceptsInput()) return;
            change(Model);
            Draw();
        }

        void Rotate(int delta)
        {
            if (!AcceptsInput()) return;
            Facing = (UninarokDirection)(((int)Facing + delta + Directions) % Directions);
            DrawPortrait();
        }

        void FocusName()
        {
            if (IsOpen && !_dialogs.IsOpen) _name.Focus();
        }

        void Draw()
        {
            bool doram = Model.Race == CreationRace.Doram;
            bool female = Model.Sex == AccountSex.SEX_FEMALE;
            _human.Selected = !doram;
            _doram.Selected = doram;
            _male.Selected = !female;
            _female.Selected = female;

            Sprite[] thumbnails = null;
            if (_skin != null)
                thumbnails = doram ? (female ? _skin.DoramFemaleHairStyles : _skin.DoramMaleHairStyles)
                    : female ? _skin.FemaleHairStyles : _skin.MaleHairStyles;

            for (int i = 0; i < _styles.Length; i++)
            {
                _styles[i].Button.style.display = i < Model.StyleCount ? DisplayStyle.Flex : DisplayStyle.None;
                _styles[i].Selected = Model.HairStyle == i + 1;
                Sprite thumbnail = Piece(thumbnails, i);
                _thumbnails[i].style.backgroundImage = thumbnail != null ? new StyleBackground(thumbnail) : StyleKeyword.Null;
            }

            for (int i = 0; i < _colours.Length; i++) _colours[i].Selected = Model.HairColour == i;
            DrawPortrait();
        }

        void DrawPortrait()
        {
            if (_portraits == null)
            {
                AddressablesUnitAssetSource source = _source();
                if (source == null) return;

                int layer = LayerMask.NameToLayer(CharacterSelectView.PortraitLayer);
                _portraits = new CharacterPortraits(new UnitLoader(source), _unitMaterial, layer, 1);
                _portrait.image = _portraits.Texture;
            }

            var look = new EntityLook
            {
                Job = (short)Model.Job,
                HairStyle = (ushort)Model.HairStyle,
                HairColour = (ushort)Model.HairColour,
                Sex = (byte)Model.Sex,
            };
            UnitLook unit = EntityLookMapping.ToUnitLook(EntityKind.Player, in look);
            _portraits.Set(0, in unit, Facing);
        }

        Choice CreateRace(VisualElement window, string name, string text, CreationRace race, float top, Sprite off, Sprite on)
        {
            var choice = new Choice(name, string.Empty, () => Change(model => model.SetRace(race)), off, null, null, on);
            choice.Button.AddToClassList("front-create__race");
            Place(choice.Button, 20f, top);
            // A faixa do nome vem em branco na imagem.
            var caption = new Label(text) { pickingMode = PickingMode.Ignore };
            caption.AddToClassList("front-create__race-caption");
            choice.Button.Add(caption);
            window.Add(choice.Button);
            return choice;
        }

        Choice CreateSex(VisualElement window, string name, string text, AccountSex sex, float left, Sprite normal,
            Sprite hover, Sprite pressed, Sprite selected)
        {
            var choice = new Choice(name, text, () => Change(model => model.SetSex(sex)), normal, hover, pressed, selected);
            Place(choice.Button, left, 303f);
            window.Add(choice.Button);
            return choice;
        }

        // Com a imagem, o texto do botão fica vazio.
        static string Text(FrontSkin skin, Sprite sprite, string text) => skin != null && sprite != null ? string.Empty : text;

        static Sprite Piece(Sprite[] pieces, int index) => pieces != null && index < pieces.Length ? pieces[index] : null;

        static void Place(VisualElement element, float left, float top)
        {
            element.style.left = left;
            element.style.top = top;
        }

        // Botão que fica marcado: troca de imagem conforme o ponteiro e a escolha. Sem as imagens, texto e contorno.
        sealed class Choice
        {
            readonly Sprite _normal, _hover, _pressed, _selected;
            bool _over, _down, _on;

            internal Button Button { get; }

            internal bool Selected
            {
                set
                {
                    _on = value;
                    Button.EnableInClassList(SelectedClass, value);
                    Refresh();
                }
            }

            internal Choice(string name, string text, Action clicked, Sprite normal, Sprite hover, Sprite pressed, Sprite selected)
            {
                _normal = normal;
                _hover = hover;
                _pressed = pressed;
                _selected = selected;
                bool skinned = normal != null && selected != null;

                Button = new Button(clicked) { name = name, text = skinned ? string.Empty : text, focusable = false };
                Button.AddToClassList("front-create__item");
                Button.AddToClassList("front-create__choice");
                if (!skinned)
                {
                    Button.AddToClassList("front-create__choice--plain");
                    return;
                }

                Button.style.width = normal.rect.width;
                Button.style.height = normal.rect.height;
                Button.RegisterCallback<PointerEnterEvent>(_ => { _over = true; Refresh(); });
                Button.RegisterCallback<PointerLeaveEvent>(_ => { _over = false; Refresh(); });
                // Trickle down: o Clickable do botão interrompe a propagação no próprio elemento.
                Button.RegisterCallback<PointerDownEvent>(evt => { _down = evt.button == 0; Refresh(); }, TrickleDown.TrickleDown);
                Button.RegisterCallback<PointerUpEvent>(_ => { _down = false; Refresh(); }, TrickleDown.TrickleDown);
                Button.RegisterCallback<PointerCaptureOutEvent>(_ => { _down = false; Refresh(); });
                Refresh();
            }

            void Refresh()
            {
                if (_normal == null || _selected == null) return;
                Sprite sprite = _down && _pressed != null ? _pressed : _on ? _selected : _over && _hover != null ? _hover : _normal;
                Button.style.backgroundImage = new StyleBackground(sprite);
            }
        }
    }
}
