using System;
using Uninarok.ClientData;
using Uninarok.Networking.Client;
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
    // SPEC-0023 FR-9, FR-10, FR-11, FR-12, FR-14, FR-15, FR-16; PLAN-0023 4.9. Seleção de personagem: a grade de 5 x 3 (CharacterGridModel) com os
    // retratos, e o painel do selecionado. As posições são as do layout original, numa área de 997x626 centralizada. As imagens
    // vêm sem texto: rótulos e textos de botão são desenhados aqui. Peça nula: estilo simples.
    internal sealed class CharacterSelectView
    {
        internal const string PortraitLayer = "UiPortrait";
        const int Columns = CharacterGridModel.Columns;
        const int Slots = CharacterGridModel.SlotsPerPage;
        const float GridLeft = 10f, GridTop = 20f, SlotWidth = 157f, SlotHeight = 195f;
        const float PortraitTop = 12f;   // põe os pés na sombra da moldura selecionada
        const int BirthDateDigits = 6;   // AAMMDD

        // Linhas do painel, na ordem da imagem.
        static readonly string[] RowNames = { "map", "job", "level", "exp", "hp", "sp", "str", "agi", "vit", "int", "dex", "luk" };
        static readonly string[] RowLabels = { "Mapa", "Classe", "Nível", "EXP", "HP", "SP", "FOR", "AGI", "VIT", "INT", "DES", "SOR" };

        readonly NetworkFlow _flow;
        readonly UiDialogs _dialogs;
        readonly FrontSkin _skin;
        readonly Material _unitMaterial;
        readonly Func<ClientMessageTable> _messages;

        readonly VisualElement[] _cells = new VisualElement[Slots];
        readonly VisualElement[] _frames = new VisualElement[Slots];
        readonly Image[] _portraitImages = new Image[Slots];
        readonly Label[] _names = new Label[Slots];
        readonly Label[] _values = new Label[RowNames.Length];
        readonly Label _page;
        readonly Button _previousPage;
        readonly Button _nextPage;
        readonly Button _start;
        readonly Button _close;
        readonly Button _delete;
        readonly Button _cancelDelete;
        readonly Button _confirmDelete;
        readonly Button _move;

        // FR-15: prazo da exclusão agendada por célula (nulo: sem agendamento) e os segundos já escritos. A base de tempo é a
        // do NetworkClient, em que os prazos da sessão são marcados.
        readonly IClock _clock = new UnityClock();
        readonly Label[] _deleteTimes = new Label[Slots];
        readonly long?[] _deadlines = new long?[Slots];
        readonly long[] _shownSeconds = new long[Slots];

        CharacterGridModel _grid = new CharacterGridModel();
        AddressablesUnitAssetSource _source;
        CharacterPortraits _portraits;
        int _loadGeneration;      // muda ao sair: uma carga atrasada é descartada
        int _shownPage = -1;
        int _restoreCharId;       // último personagem ainda não encontrado na lista
        int _hovered = -1;
        bool _startEnabled = true;
        bool _visible;
        bool _covered;            // a criação está por cima

        internal VisualElement Root { get; }

        // Clique num slot vazio e destrancado (FR-13).
        internal event Action<byte> CreateRequested;

        // A criação usa a mesma fonte de assets; nula enquanto não carrega.
        internal AddressablesUnitAssetSource AssetSource => _source;

        internal CharacterSelectView(NetworkFlow flow, UiDialogs dialogs, FrontSkin skin, Material unitMaterial,
            Func<ClientMessageTable> messages)
        {
            _flow = flow;
            _dialogs = dialogs;
            _skin = skin;
            _unitMaterial = unitMaterial;
            _messages = messages;

            Root = new VisualElement { name = "front-characters" };
            Root.AddToClassList("front-chars");
            Root.style.display = DisplayStyle.None;
            Root.Add(LoginView.CreateBackground(skin));

            var dim = new VisualElement { name = "dim", pickingMode = PickingMode.Ignore };
            dim.AddToClassList("front-chars__dim");
            if (skin != null && skin.SelectionDim != null) dim.style.backgroundImage = new StyleBackground(skin.SelectionDim);
            Root.Add(dim);

            var canvas = new VisualElement { name = "canvas" };
            canvas.AddToClassList("front-chars__canvas");
            Root.Add(canvas);

            for (int cell = 0; cell < Slots; cell++) canvas.Add(CreateSlot(cell));

            var panel = new VisualElement { name = "panel" };
            panel.AddToClassList("front-chars__panel");
            if (skin != null && skin.InfoPanel != null) panel.style.backgroundImage = new StyleBackground(skin.InfoPanel);
            else panel.AddToClassList("front-chars__panel--plain");
            canvas.Add(panel);

            for (int i = 0; i < RowNames.Length; i++) panel.Add(CreateRow(i));

            _previousPage = LoginView.CreateButton("previous-page", "front-chars__previous", "<", () => ChangePage(-1),
                skin != null ? skin.PageLeftNormal : null, skin != null ? skin.PageLeftHover : null,
                skin != null ? skin.PageLeftPressed : null);
            panel.Add(_previousPage);

            _page = new Label { name = "page" };
            _page.AddToClassList("front-chars__page");
            panel.Add(_page);

            _nextPage = LoginView.CreateButton("next-page", "front-chars__next", ">", () => ChangePage(1),
                skin != null ? skin.PageRightNormal : null, skin != null ? skin.PageRightHover : null,
                skin != null ? skin.PageRightPressed : null);
            panel.Add(_nextPage);

            bool poring = skin != null && skin.StartNormal != null;
            _start = LoginView.CreateButton("start", "front-chars__start", poring ? string.Empty : "Iniciar", Enter,
                skin != null ? skin.StartNormal : null, skin != null ? skin.StartHover : null,
                skin != null ? skin.StartPressed : null);
            if (poring)
            {
                // O Poring não traz texto: o rótulo é a legenda embaixo dele, e o botão fica sem texto próprio.
                var caption = new Label("Iniciar") { pickingMode = PickingMode.Ignore };
                caption.AddToClassList("front-chars__start-caption");
                _start.Add(caption);
            }
            panel.Add(_start);

            // FR-15: os dois no mesmo lugar, um de cada vez. As imagens próprias de exclusão do cliente trazem texto em
            // coreano: usa-se o botão em branco do painel.
            _delete = CreatePanelButton("delete", "Excluir", AskDelete);
            panel.Add(_delete);
            _cancelDelete = CreatePanelButton("cancel-delete", "Cancelar exclusão", CancelDelete);
            panel.Add(_cancelDelete);
            // FR-16: só com o prazo vencido, acima do cancelar (que continua valendo).
            _confirmDelete = CreatePanelButton("confirm-delete", "Excluir de vez", AskBirthDate);
            _confirmDelete.AddToClassList("front-chars__confirm-delete");
            panel.Add(_confirmDelete);
            // FR-12: liga o modo de troca; durante ele, o mesmo botão desiste.
            _move = CreatePanelButton("move", "Trocar slot", ToggleSwap);
            _move.AddToClassList("front-chars__move");
            panel.Add(_move);

            _close = LoginView.CreateButton("close", "front-chars__close", "X", Cancel,
                skin != null ? skin.SelectionCloseNormal : null, skin != null ? skin.SelectionCloseHover : null,
                skin != null ? skin.SelectionClosePressed : null);
            canvas.Add(_close);
        }

        // Ao aparecer, começa de novo e carrega os assets dos retratos; ao sumir, solta tudo.
        internal void SetVisible(bool visible)
        {
            if (visible == _visible) return;
            _visible = visible;
            Root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            _covered = false;

            if (!visible)
            {
                ReleasePortraits();
                return;
            }

            _grid = new CharacterGridModel();
            _shownPage = -1;
            _hovered = -1;
            _restoreCharId = FrontPrefs.LastCharacter(_flow.Context.AccountId);
            LoadPortraits();
        }

        // Relê a lista da sessão e redesenha. Chamado quando o fluxo, a lista ou o PIN mudam.
        internal void Refresh()
        {
            if (!_visible) return;

            _grid.Load(in _flow.Context.Slots, _flow.Context.Characters);
            // A lista pode vir em páginas: o último personagem é procurado até aparecer ou o jogador escolher outro.
            if (_restoreCharId != 0 && _grid.SelectById(_restoreCharId)) _restoreCharId = 0;
            Draw();
        }

        internal void Tick(float deltaTime)
        {
            _portraits?.Tick(deltaTime);
            if (!_visible) return;
            for (int cell = 0; cell < Slots; cell++) DrawDeleteTime(cell);
        }

        // Coberta, a seleção não responde e fica sem os retratos: eles ocupam o mesmo lugar do mundo que o da criação, e um
        // apareceria na câmera do outro.
        internal void SetCovered(bool covered)
        {
            if (covered == _covered) return;
            _covered = covered;
            if (_visible) Draw();
        }

        // O personagem recém-criado.
        internal void SelectSlot(int slot)
        {
            _restoreCharId = 0;
            _grid.Select(slot);
            if (_visible) Draw();
        }

        // Setas do teclado: atravessam as páginas.
        internal void Move(int columns, int rows)
        {
            if (!AcceptsInput()) return;
            _restoreCharId = 0;
            _grid.MoveSelection(columns, rows);
            Draw();
        }

        // Duplo clique, Enter ou o botão de iniciar.
        internal void Enter()
        {
            if (!AcceptsInput() || !CanEnter(out CharInfo character)) return;
            if (!_flow.SelectCharacter((byte)_grid.SelectedSlot)) return;
            FrontPrefs.SaveLastCharacter(_flow.Context.AccountId, character.CharId);
        }

        // Esc ou o X: sai do modo de troca; fora dele, pergunta antes de voltar ao login.
        internal void Cancel()
        {
            if (!AcceptsInput()) return;
            if (_grid.IsSwapping)
            {
                EndSwap();
                return;
            }

            _dialogs.Confirm("Voltar à tela de login?", () =>
            {
                if (_flow.State == FlowState.CharSelection) _flow.ReturnToLogin();
            });
        }

        // O servidor recusou a entrada (0x006C): mostra o motivo e fica na seleção.
        internal void ShowEnterRefusal(byte code)
        {
            var reason = new ServerReason(ReasonSource.CharacterRefusal, code);
            var failure = new FlowFailure(FailureCode.LoginRefused, null, in reason);
            _dialogs.Message(FrontMessages.ForFailure(failure, _messages()));
        }

        // FR-15, FR-16: o servidor recusou agendar, cancelar ou concluir a exclusão.
        internal void ShowDeleteRefusal(CharacterRequest request, int result) =>
            _dialogs.Message(FrontMessages.ForDelete(request, result, _messages()));

        // FR-12: o servidor recusou a troca; a grade não mudou.
        internal void ShowMoveRefusal(int result) => _dialogs.Message(FrontMessages.ForMove(result, _messages()));

        void ToggleSwap()
        {
            if (!AcceptsInput()) return;
            if (_grid.IsSwapping) _grid.CancelSwap();
            else if (_flow.Character.Pending != CharacterRequest.None || !_grid.BeginSwap()) return;
            Draw();
        }

        void EndSwap()
        {
            _grid.CancelSwap();
            Draw();
        }

        // O destino clicado. A própria origem desiste; um slot trancado não conta. A grade só muda quando a lista nova
        // chega do servidor.
        void AskMove(int destination)
        {
            int source = _grid.SwapSource;
            if (destination == source)
            {
                EndSwap();
                return;
            }

            if (!_grid.CanSwapWith(destination) || !_grid.TryGetCharacter(source, out CharInfo character)) return;

            int charId = character.CharId;
            string question = _grid.TryGetCharacter(destination, out CharInfo other)
                ? "Trocar " + character.Name + " de lugar com " + other.Name + "?"
                : "Mover " + character.Name + " para o slot escolhido?";
            _dialogs.Confirm(question, () =>
            {
                // A lista pode ter mudado com a janela aberta: a origem precisa ainda ser o mesmo personagem.
                if (_grid.TryGetCharacter(source, out CharInfo current) && current.CharId == charId)
                    _flow.MoveCharacter((byte)source, (byte)destination);
                EndSwap();
            }, EndSwap);
        }

        void AskDelete()
        {
            if (!AcceptsInput() || !TryGetSelected(out CharInfo character)) return;

            int charId = character.CharId;
            _dialogs.Confirm("Excluir o personagem " + character.Name + "?\nA exclusão é agendada e pode ser cancelada " +
                "antes do fim do prazo.", () =>
            {
                if (_flow.DeleteCharacter(charId)) Draw();
            });
        }

        void CancelDelete()
        {
            if (!AcceptsInput() || !TryGetSelected(out CharInfo character)) return;
            if (_flow.CancelDelete(character.CharId)) Draw();
        }

        // FR-16: a janela é a confirmação final. A data é dado pessoal: campo mascarado (o diálogo o zera ao fechar), nada é
        // guardado nem vai para log.
        void AskBirthDate()
        {
            if (!AcceptsInput() || !TryGetSelected(out CharInfo character) || !IsExpired(character.CharId)) return;

            int charId = character.CharId;
            _dialogs.Input("Excluir " + character.Name + " em definitivo? Não pode ser desfeito.\n" +
                "Digite a data de nascimento da conta (AAMMDD).", true, BirthDateDigits, birthDate =>
            {
                if (!IsBirthDate(birthDate))
                {
                    _dialogs.Message("A data de nascimento tem 6 dígitos: AAMMDD.");
                    return;
                }

                if (_flow.ConfirmDelete(charId, birthDate)) Draw();
            });
        }

        // Só o formato: uma conta sem data cadastrada responde a 000000, então mês e dia não são conferidos.
        static bool IsBirthDate(string text)
        {
            if (text.Length != BirthDateDigits) return false;
            foreach (char c in text)
                if (c < '0' || c > '9') return false;
            return true;
        }

        // O selecionado, se houver um num slot destrancado.
        bool TryGetSelected(out CharInfo character) =>
            _grid.TryGetCharacter(_grid.SelectedSlot, out character) && !_grid.IsLocked(_grid.SelectedSlot);

        // Só para exibição e para as ações da tela: quem decide é o servidor.
        bool IsScheduled(int charId) => _flow.Context.DeleteDeadlines.ContainsKey(charId);

        bool IsExpired(int charId) =>
            _flow.Context.DeleteDeadlines.TryGetValue(charId, out long deadline) && deadline <= _clock.NowMs;

        // Com o PIN por resolver (à espera do estado ou na janela dele) as ações ficam desligadas (FR-7).
        bool AcceptsInput() => _visible && !_covered && _flow.State == FlowState.CharSelection && !_dialogs.BlocksInput
            && _flow.Character.PinGate == PinGate.Passed;

        // FR-15: o agendado para exclusão não entra no jogo; continua podendo ser escolhido, para ver o tempo e cancelar.
        bool CanEnter(out CharInfo character) =>
            TryGetSelected(out character) && !_grid.IsSwapping && !IsScheduled(character.CharId)
            && _flow.Character.PinGate == PinGate.Passed;

        void ChangePage(int delta)
        {
            if (!AcceptsInput()) return;
            _restoreCharId = 0;
            _grid.ChangePage(delta);
            Draw();
        }

        void Click(int cell, int clickCount)
        {
            if (!AcceptsInput()) return;
            _restoreCharId = 0;
            _grid.Select(_grid.Page * Slots + cell);
            Draw();
            if (_grid.IsSwapping) AskMove(_grid.SelectedSlot);
            else if (_grid.CanCreate) CreateRequested?.Invoke((byte)_grid.SelectedSlot);
            else if (clickCount >= 2) Enter();
        }

        void Draw()
        {
            int page = _grid.Page;
            // Noutra página as células mostram outros personagens: o retrato anterior não pode ficar até o novo carregar.
            if (page != _shownPage && _portraits != null)
                for (int cell = 0; cell < Slots; cell++) _portraits.Clear(cell);
            _shownPage = page;

            for (int cell = 0; cell < Slots; cell++) DrawSlot(cell);
            DrawPanel();
            DrawPanelButtons();

            _page.text = (page + 1) + " / " + _grid.PageCount;
            bool unlocked = _flow.Character.PinGate == PinGate.Passed;
            _close.SetEnabled(unlocked);
            SetPageButton(_previousPage, unlocked && page > 0, _skin != null ? _skin.PageLeftNormal : null,
                _skin != null ? _skin.PageLeftDisabled : null);
            SetPageButton(_nextPage, unlocked && page < _grid.PageCount - 1, _skin != null ? _skin.PageRightNormal : null,
                _skin != null ? _skin.PageRightDisabled : null);

            bool canEnter = _flow.State == FlowState.CharSelection && CanEnter(out _);
            if (canEnter == _startEnabled) return;
            _startEnabled = canEnter;
            SetEnabled(_start, canEnter, _skin != null ? _skin.StartNormal : null, _skin != null ? _skin.StartDisabled : null);
        }

        static void SetPageButton(Button button, bool enabled, Sprite normal, Sprite disabled)
        {
            if (button.enabledSelf != enabled) SetEnabled(button, enabled, normal, disabled);
        }

        static void SetEnabled(Button button, bool enabled, Sprite normal, Sprite disabled)
        {
            button.SetEnabled(enabled);
            Sprite sprite = enabled ? normal : disabled;
            if (sprite != null) button.style.backgroundImage = new StyleBackground(sprite);
        }

        void DrawSlot(int cell)
        {
            int slot = _grid.Page * Slots + cell;
            bool locked = _grid.IsLocked(slot);
            bool occupied = _grid.TryGetCharacter(slot, out CharInfo character) && !locked;

            _cells[cell].EnableInClassList("front-chars__slot--selected", slot == _grid.SelectedSlot);
            _cells[cell].EnableInClassList("front-chars__slot--locked", locked);
            _cells[cell].EnableInClassList("front-chars__slot--empty", !locked && !occupied);
            DrawFrame(cell);
            _names[cell].text = occupied ? character.Name.ToString() : string.Empty;

            _deadlines[cell] = occupied && _flow.Context.DeleteDeadlines.TryGetValue(character.CharId, out long deadline)
                ? deadline : (long?)null;
            _shownSeconds[cell] = -1;
            _deleteTimes[cell].style.display = _deadlines[cell].HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            DrawDeleteTime(cell);

            bool portrait = occupied && _portraits != null;
            _portraitImages[cell].style.display = portrait ? DisplayStyle.Flex : DisplayStyle.None;
            if (_portraits == null) return;

            if (!occupied || _covered)
            {
                _portraits.Clear(cell);
                return;
            }

            EntityLook look = LookOf(in character);
            UnitLook unit = EntityLookMapping.ToUnitLook(EntityKind.Player, in look);
            _portraits.Set(cell, in unit, UninarokDirection.South);
        }

        // Chamado a cada frame: o texto (e a alocação dele) só muda quando o segundo muda.
        void DrawDeleteTime(int cell)
        {
            if (!(_deadlines[cell] is long deadline)) return;

            long seconds = Math.Max(0L, (deadline - _clock.NowMs + 999L) / 1000L);
            if (seconds == _shownSeconds[cell]) return;
            _shownSeconds[cell] = seconds;
            _deleteTimes[cell].text = DeleteTimeText(seconds);
            // O prazo acabou com a tela aberta: a exclusão definitiva aparece.
            if (seconds == 0) DrawPanelButtons();
        }

        static string DeleteTimeText(long seconds)
        {
            if (seconds == 0) return "Prazo encerrado";

            TimeSpan left = TimeSpan.FromSeconds(seconds);
            string days = left.Days > 0 ? left.Days + "d " : string.Empty;
            return $"Exclusão em {days}{left.Hours:00}:{left.Minutes:00}:{left.Seconds:00}";
        }

        void DrawPanelButtons()
        {
            // Na troca, a seleção é o destino: só o botão de desistir fica.
            bool swapping = _grid.IsSwapping;
            CharInfo character = default;
            bool selected = !swapping && TryGetSelected(out character);
            bool scheduled = selected && IsScheduled(character.CharId);
            _delete.style.display = selected && !scheduled ? DisplayStyle.Flex : DisplayStyle.None;
            _cancelDelete.style.display = scheduled ? DisplayStyle.Flex : DisplayStyle.None;
            _confirmDelete.style.display = scheduled && IsExpired(character.CharId) ? DisplayStyle.Flex : DisplayStyle.None;

            bool free = _flow.State == FlowState.CharSelection && _flow.Character.PinGate == PinGate.Passed
                && _flow.Character.Pending == CharacterRequest.None;
            _delete.SetEnabled(free);
            _cancelDelete.SetEnabled(free);
            _confirmDelete.SetEnabled(free);

            // FR-12: sem a permissão do servidor, a opção não aparece.
            _move.style.display = swapping || selected && _grid.CanSwap ? DisplayStyle.Flex : DisplayStyle.None;
            _move.SetEnabled(free);
            SetPanelButtonText(_move, swapping ? "Cancelar troca" : "Trocar slot");
        }

        static void SetPanelButtonText(Button button, string text)
        {
            Label caption = button.Q<Label>(className: "front-chars__panel-button-caption");
            if (caption != null) caption.text = text;
            else button.text = text;
        }

        // Botão em branco do painel, com o rótulo por cima (o texto de um botão com imagem não aparece).
        Button CreatePanelButton(string name, string text, Action clicked)
        {
            bool skinned = _skin != null && _skin.PanelButtonNormal != null;
            Button button = LoginView.CreateButton(name, "front-chars__panel-button", skinned ? string.Empty : text, clicked,
                _skin != null ? _skin.PanelButtonNormal : null, _skin != null ? _skin.PanelButtonHover : null,
                _skin != null ? _skin.PanelButtonPressed : null);
            if (skinned)
            {
                var caption = new Label(text) { pickingMode = PickingMode.Ignore };
                caption.AddToClassList("front-chars__panel-button-caption");
                button.Add(caption);
            }

            return button;
        }

        // A moldura tem o tamanho da própria imagem, centrada na célula.
        void DrawFrame(int cell)
        {
            if (_skin == null) return;

            int slot = _grid.Page * Slots + cell;
            bool selected = slot == _grid.SelectedSlot;
            bool hovered = cell == _hovered;
            Sprite sprite;
            if (_grid.IsLocked(slot)) sprite = _skin.LockedSlot;
            else if (_grid.IsOccupied(slot))
                sprite = selected ? _skin.SlotSelected : hovered ? _skin.SlotHover : _skin.SlotNormal;
            else sprite = selected ? _skin.EmptySlotSelected : hovered ? _skin.EmptySlotHover : _skin.EmptySlotNormal;

            VisualElement frame = _frames[cell];
            frame.EnableInClassList("front-chars__frame--plain", sprite == null);
            if (sprite == null)
            {
                frame.style.backgroundImage = StyleKeyword.Null;
                return;
            }

            frame.style.backgroundImage = new StyleBackground(sprite);
            frame.style.left = Mathf.Floor((SlotWidth - sprite.rect.width) * 0.5f);
            frame.style.top = Mathf.Floor((SlotHeight - sprite.rect.height) * 0.5f);
            frame.style.width = sprite.rect.width;
            frame.style.height = sprite.rect.height;
        }

        // FR-10: os valores são os que o servidor mandou na lista.
        void DrawPanel()
        {
            if (!_grid.TryGetCharacter(_grid.SelectedSlot, out CharInfo c) || _grid.IsLocked(_grid.SelectedSlot))
            {
                for (int i = 0; i < _values.Length; i++) _values[i].text = string.Empty;
                return;
            }

            // Não há tabela de nomes de mapa nos dados do cliente: fica o nome do mapa, sem a extensão.
            string map = c.MapName.ToString();
            int dot = map.LastIndexOf('.');
            _values[0].text = dot > 0 ? map.Substring(0, dot) : map;
            _values[1].text = JobName(c.Class, c.Sex, _messages());
            _values[2].text = c.BaseLevel.ToString();
            _values[3].text = c.BaseExp.ToString();
            _values[4].text = c.Hp + " / " + c.MaxHp;
            _values[5].text = c.Sp + " / " + c.MaxSp;
            _values[6].text = c.Str.ToString();
            _values[7].text = c.Agi.ToString();
            _values[8].text = c.Vit.ToString();
            _values[9].text = c.Int.ToString();
            _values[10].text = c.Dex.ToString();
            _values[11].text = c.Luk.ToString();
        }

        // O nome da classe está na msgstringtable; o cliente original liga a classe ao id no próprio executável, e a ligação é
        // repetida aqui. Classe sem id, ou sem a tabela: o nome do PlayerJob.
        internal static string JobName(short job, AccountSex sex, ClientMessageTable table)
        {
            int id = JobNameId(job, sex == AccountSex.SEX_FEMALE);
            if (id > 0 && table != null && table.TryGet(id, out string name)) return name;

            string identifier = ((PlayerJob)job).ToString();
            return identifier.StartsWith("JOB_", StringComparison.Ordinal) ? identifier.Substring(4) : identifier;
        }

        static int JobNameId(int job, bool female)
        {
            // Variações montadas usam o nome da classe.
            if (job == (int)PlayerJob.JOB_KNIGHT2) job = (int)PlayerJob.JOB_KNIGHT;
            else if (job == (int)PlayerJob.JOB_CRUSADER2) job = (int)PlayerJob.JOB_CRUSADER;
            else if (job == 4014) job = 4008;
            else if (job == 4022) job = 4015;
            // A 3ª classe transcendente tem o nome da normal.
            else if (job >= 4060 && job <= 4065) job -= 6;
            else if (job >= 4073 && job <= 4079) job -= 7;

            if (job >= 0 && job <= 12) return (female ? 874 : 861) + job;
            if (job == 20) return 969;
            if (job >= 14 && job <= 19) return (female && job <= 18 ? 964 : 958) + job - 14;
            if (job >= 4001 && job <= 4007) return (female ? 977 : 970) + job - 4001;
            if (job >= 4008 && job <= 4013) return (female ? 990 : 984) + job - 4008;
            if (job >= 4015 && job <= 4019) return (female ? 1002 : 996) + job - 4015;
            if (job >= 4054 && job <= 4059) return 1648 + job - 4054;
            if (job >= 4066 && job <= 4072) return 1654 + job - 4066;
            switch (job)
            {
                case 23: return female ? 1116 : 1115;
                case 24: return 1683;
                case 25: return 1684;
                case 4020: return 1001;
                case 4021: return 1007;
                case 4046: return female ? 1118 : 1117;
                case 4047:
                case 4048: return female ? 1120 : 1119;
                case 4049: return female ? 1122 : 1121;
                case 4218: return 3019;
                default: return 0;
            }
        }

        // A mesma montagem do WorldSession.LookOf, que é interno do mundo.
        static EntityLook LookOf(in CharInfo c) => new EntityLook
        {
            Job = c.Class,
            HairStyle = unchecked((ushort)c.Hair),
            HairColour = unchecked((ushort)c.HairColor),
            ClothColour = unchecked((ushort)c.ClothesColor),
            BodyStyle = unchecked((ushort)c.Body),
            Weapon = c.Weapon,
            Shield = c.LookShield,
            HeadTop = unchecked((ushort)c.LookHeadTop),
            HeadMid = unchecked((ushort)c.LookHeadMid),
            HeadBottom = unchecked((ushort)c.LookHeadBottom),
            Robe = unchecked((ushort)c.LookRobe),
            Sex = (byte)c.Sex,
        };

        void LoadPortraits()
        {
            int layer = LayerMask.NameToLayer(PortraitLayer);
            if (layer < 0)
            {
                Debug.LogWarning("[Front] sem a camada '" + PortraitLayer + "'; a seleção fica sem os retratos");
                return;
            }

            int generation = ++_loadGeneration;
            AddressablesUnitAssetSource.LoadAsync((source, reason) =>
            {
                if (generation != _loadGeneration)
                {
                    source?.Dispose();
                    return;
                }

                if (source == null)
                {
                    Debug.LogWarning("[Front] sem o catálogo de sprites; a seleção fica sem os retratos: " + reason);
                    return;
                }

                _source = source;
                _portraits = new CharacterPortraits(new UnitLoader(source), _unitMaterial, layer, Slots);
                for (int cell = 0; cell < Slots; cell++)
                {
                    _portraitImages[cell].image = _portraits.Texture;
                    _portraitImages[cell].sourceRect = _portraits.CellRect(cell);
                }

                // Sem nada desenhado ainda, a próxima atualização já põe os retratos.
                if (_shownPage >= 0) Draw();
            });
        }

        // Os retratos antes da fonte: o Dispose deles ainda solta assets dela. A criação já foi fechada pelo FrontController.
        void ReleasePortraits()
        {
            _loadGeneration++;
            _portraits?.Dispose();
            _portraits = null;
            _source?.Dispose();
            _source = null;
            for (int cell = 0; cell < Slots; cell++) _portraitImages[cell].image = null;
        }

        VisualElement CreateSlot(int cell)
        {
            var slot = new VisualElement { name = "slot-" + cell };
            slot.AddToClassList("front-chars__slot");
            slot.style.left = GridLeft + cell % Columns * SlotWidth;
            slot.style.top = GridTop + cell / Columns * SlotHeight;
            _cells[cell] = slot;

            var frame = new VisualElement { name = "frame", pickingMode = PickingMode.Ignore };
            frame.AddToClassList("front-chars__frame");
            if (_skin == null) frame.AddToClassList("front-chars__frame--plain");
            slot.Add(frame);
            _frames[cell] = frame;

            var portrait = new Image { name = "portrait", pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
            portrait.AddToClassList("front-chars__portrait");
            portrait.style.left = (SlotWidth - CharacterPortraits.CellWidth) * 0.5f;
            portrait.style.top = PortraitTop;
            portrait.style.width = CharacterPortraits.CellWidth;
            portrait.style.height = CharacterPortraits.CellHeight;
            portrait.style.display = DisplayStyle.None;
            slot.Add(portrait);
            _portraitImages[cell] = portrait;

            var name = new Label { name = "name", pickingMode = PickingMode.Ignore };
            name.AddToClassList("front-chars__name");
            slot.Add(name);
            _names[cell] = name;

            var deleteTime = new Label { name = "delete-time", pickingMode = PickingMode.Ignore };
            deleteTime.AddToClassList("front-chars__delete-time");
            deleteTime.style.display = DisplayStyle.None;
            slot.Add(deleteTime);
            _deleteTimes[cell] = deleteTime;

            slot.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 0) Click(cell, evt.clickCount);
            });
            slot.RegisterCallback<PointerEnterEvent>(_ => { _hovered = cell; DrawFrame(cell); });
            slot.RegisterCallback<PointerLeaveEvent>(_ => { _hovered = -1; DrawFrame(cell); });
            return slot;
        }

        VisualElement CreateRow(int index)
        {
            var row = new VisualElement { name = "row-" + RowNames[index], pickingMode = PickingMode.Ignore };
            row.AddToClassList("front-chars__row");
            row.style.top = 87f + 17f * index;

            var label = new Label(RowLabels[index]);
            label.AddToClassList("front-chars__label");
            row.Add(label);

            var value = new Label { name = RowNames[index] };
            value.AddToClassList("front-chars__value");
            row.Add(value);
            _values[index] = value;
            return row;
        }
    }
}
