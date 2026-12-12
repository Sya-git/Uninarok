using System;
using System.Collections.Generic;
using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>As abas da janela de skills (PLAN-0019 4.3).</summary>
    public enum SkillTab : byte { First, Second, Etc }

    /// <summary>O fundo de uma célula: nenhum, azul (pode subir) ou vermelho (hover, pré-requisito).</summary>
    public enum SkillCellLook : byte { Plain, Blue, Red }

    /// <summary>O que a vista mostra de uma célula da grade ou de uma linha da lista (PLAN-0019 4.3).</summary>
    public struct SkillCell
    {
        public int SkillId;          // 0 = célula vazia
        public int Learned;          // 0: não aprendida ou fora da lista do servidor
        public int Chosen;           // 1..Learned; 0 se não aprendida
        public int Pending;          // níveis pendentes (FR-3)
        public int NeedLevel;        // nível exigido mostrado no hover (FR-6); 0 = nenhum
        public int Sp;               // SP do nível escolhido, só para a lista (FR-9); -1 = vazio
        public SkillCellLook Look;   // Plain, Blue, Red
        public SkillTarget Target;   // Passive se fora da lista
        public bool Raisable;        // condição do azul (4.4), sem o hover: botão Lv UP da lista
        public bool SeparateLevels;
    }

    /// <summary>
    /// O modelo da janela de skills: abas, células, nível escolhido, pendentes, Aplicar e hover (SPEC-0019 FR-1 a FR-9; PLAN-0019 4.3, 4.4).
    /// C# puro, sem UI: a vista só desenha o que ele diz. Thread principal; nada se aloca por frame.
    /// A T3.2 implementa abas e células (<see cref="SkillTabs"/>), a T3.3 o nível escolhido e o uso; o resto ainda devolve o valor padrão e as T3.4 a T3.7 o implementam.
    /// </summary>
    public sealed class SkillWindowModel
    {
        public const int Columns = 7;
        public const int ApplyReplyMs = 2000;   // sem progresso do Aplicar por este tempo: o servidor recusou (H5)

        static readonly SkillCell EmptyCell = default;

        readonly SkillTabs _tabs;
        readonly SkillPending _pending = new SkillPending();
        readonly ISkillLevelStore _store;
        readonly Dictionary<int, int> _levels = new Dictionary<int, int>(64);   // nível escolhido por skill (FR-4), do personagem carregado
        readonly List<int> _scratch = new List<int>(16);                        // ids a limpar ou limitar, fora da enumeração
        WorldSession _session;
        int _loadedCharacter;
        bool _builtListReceived;
        bool _built;
        SkillDatabase _builtDb;
        int _job = -1;                  // o último job visto: sem personagem próprio (carregando mapa) mantém este
        int _applyExpected;             // nível esperado da cabeça já pedida (0 = nenhum pedido em voo)
        uint _applyStamp;               // relógio do último envio ou progresso do Aplicar
        uint _now;                      // o relógio do último Sync
        int _hoveredId;                 // a skill sob o mouse (0 = nenhuma)
        bool _hoverArmed = true;        // o mouse está fora de toda skill: a próxima entrada conta no HoverChanges
        bool _hoverGap;                 // o mouse saiu de uma skill neste quadro (EndHoverFrame decide se arma)
        int _builtJob = -1, _builtListVersion, _builtCharacter, _builtPoints;

        public SkillWindowModel(ISkillLevelStore store, int capacity = 128)
        {
            _store = store;
            _tabs = new SkillTabs(capacity, _pending);
        }

        public bool HasTab(SkillTab tab) => _tabs.HasTab(tab);
        public SkillTab CurrentClassTab => _tabs.CurrentClassTab;
        /// <summary>FR-7: a aba tem um pré-requisito ainda não adquirido da skill sob o mouse (o título fica vermelho).</summary>
        public bool TabMissing(SkillTab tab) => _tabs.TabMissing(tab);
        public int CellCount(SkillTab tab) => _tabs.CellCount(tab);

        public ref readonly SkillCell Cell(SkillTab tab, int index)
        {
            if (!_tabs.InRange(tab, index)) return ref EmptyCell;
            return ref _tabs.At(tab, index);
        }

        public int RowCount(SkillTab tab) => _tabs.RowCount(tab);
        public int RowCell(SkillTab tab, int row) => _tabs.RowCell(tab, row);
        public int SkillPoints { get; private set; }
        public int Remaining => SkillPoints - PendingTotal;
        public int PendingTotal => _pending.Total;
        public bool Applying { get; private set; }
        public int Version { get; private set; }

        /// <summary>
        /// Por frame: compara catálogo, job, versão da lista, personagem e pontos (só inteiros e referências) e refaz as abas se algo mudou.
        /// Sem personagem próprio mantém o último job.
        /// </summary>
        public bool Sync(WorldSession session, SkillDatabase db, uint now)
        {
            if (session.Own.TryGet(out var model, out int slot)) _job = model[slot].Look.Job;
            _session = session;
            _now = now;
            bool applyMoved = Applying && StepApply();
            int listVersion = session.Skills.Version, character = session.CharacterId, points = session.Status.SkillPoints;
            bool received = session.Skills.ListReceived;

            if (!applyMoved && _built && ReferenceEquals(db, _builtDb) && _job == _builtJob && listVersion == _builtListVersion
                && character == _builtCharacter && points == _builtPoints && received == _builtListReceived)
                return false;

            _pending.Bind(db, session.Skills, _tabs);
            ClearPendingOnExternalChange(db, listVersion, character, points);

            if (character != 0 && character != _loadedCharacter)
            {
                _loadedCharacter = character;
                _store?.Load(character, _levels);
            }
            if (received) ClampLevels(session.Skills);
            _builtListReceived = received;

            _built = true;
            _builtDb = db;
            _builtJob = _job;
            _builtListVersion = listVersion;
            _builtCharacter = character;
            _builtPoints = points;
            SkillPoints = points;
            _tabs.Build(db, _job, session.Skills, _levels, Remaining);
            Version++;
            return true;
        }

        /// <summary>FR-4: há para onde mover o nível escolhido (só com níveis separados, entre 1 e o aprendido).</summary>
        public bool CanStep(SkillTab tab, int i, int delta)
        {
            if (!_tabs.InRange(tab, i)) return false;
            ref readonly var c = ref _tabs.At(tab, i);
            return c.SkillId != 0 && c.SeparateLevels && c.Learned > 0 && Math.Clamp(c.Chosen + delta, 1, c.Learned) != c.Chosen;
        }

        /// <summary>
        /// FR-4: move o nível escolhido (limitado a 1..aprendido) e grava na hora. Voltar até o aprendido apaga a entrada,
        /// e a skill volta a acompanhar o aprendido.
        /// </summary>
        public void Step(SkillTab tab, int i, int delta)
        {
            if (!CanStep(tab, i, delta)) return;
            ref var c = ref _tabs.At(tab, i);
            c.Chosen = Math.Clamp(c.Chosen + delta, 1, c.Learned);
            _tabs.RefreshSp(ref c);
            if (c.Chosen == c.Learned) _levels.Remove(c.SkillId);
            else _levels[c.SkillId] = c.Chosen;
            if (_loadedCharacter != 0) _store?.Save(_loadedCharacter, _levels);
            Version++;
        }

        /// <summary>
        /// FR-3: soma um nível pendente na skill da célula, com os pré-requisitos antes dela; nada muda se não cabe nos pontos
        /// ou nos máximos. A <c>Etc</c> não recebe. Nada vai ao servidor antes do Aplicar.
        /// </summary>
        public void Click(SkillTab tab, int i)
        {
            if (!_built || tab == SkillTab.Etc || !_tabs.InRange(tab, i)) return;
            int id = _tabs.At(tab, i).SkillId;
            if (id == 0 || !_pending.TryRaise(id, Remaining)) return;
            RefreshPending();
        }

        void RefreshPending()
        {
            _tabs.RefreshPending(Remaining);
            Version++;
        }
        public bool CanApply => _pending.Total > 0 && !Applying;

        /// <summary>
        /// FR-3: começa a enviar a fila, um <c>UPGRADE_SKILL</c> por vez (<c>OwnSkillUse.Learn</c>). Avança no <see cref="Sync"/>
        /// com a resposta do servidor; sem progresso em <see cref="ApplyReplyMs"/> para e mantém o resto (D8, D26).
        /// </summary>
        public void Apply()
        {
            if (!CanApply || _session == null) return;
            Applying = true;
            _applyExpected = 0;
            _applyStamp = _now;
            StepApply();
            RefreshPending();
        }

        // Um passo do Aplicar, por frame (4.4): confirma a cabeça quando o aprendido chegou ao esperado, envia a próxima quando
        // está liberada na lista local e para sem progresso em ApplyReplyMs. Devolve true se algo que a vista mostra mudou.
        bool StepApply()
        {
            bool moved = false;
            for (int guard = 0; guard < 4096 && Applying; guard++)
            {
                int head = _pending.Head;
                if (head == 0) { EndApply(); return true; }
                if (_applyExpected != 0)
                {
                    if (_pending.LearnedOf(head) < _applyExpected) break;   // ainda sem resposta
                    _pending.PopHead();
                    _applyExpected = 0;
                    _applyStamp = _now;
                    moved = true;
                    continue;
                }
                int expected = _pending.LearnedOf(head) + 1;
                if (!_session.SkillUse.Learn(head)) break;                  // ainda não liberada (espera o 0x010F) ou fora do jogo
                _applyExpected = expected;
                _applyStamp = _now;
                break;
            }
            if (Applying && _now - _applyStamp >= ApplyReplyMs)             // o servidor recusou (H5): a fila fica
            {
                EndApply();
                return true;
            }
            return moved;
        }

        void EndApply()
        {
            Applying = false;
            _applyExpected = 0;
        }

        /// <summary>FR-3: Resetar e fechar a janela descartam os pendentes, sem enviar nada.</summary>
        public void ResetPending()
        {
            bool wasApplying = Applying;
            EndApply();   // fechar durante o Aplicar: nada mais é enviado; a resposta em voo só atualiza a lista (D25)
            if (_pending.Total == 0) { if (wasApplying) Version++; return; }
            _pending.Clear();
            RefreshPending();
        }

        // Mudanças de fora (4.4): job, personagem ou catálogo novos, pontos abaixo do pendente ou lista em que algo não cabe mais
        // limpam tudo. Com Aplicar em curso (T3.6) as mudanças da lista e dos pontos são as respostas esperadas.
        void ClearPendingOnExternalChange(SkillDatabase db, int listVersion, int character, int points)
        {
            if (_pending.Total == 0) return;
            bool changed = !_built || _job != _builtJob || character != _builtCharacter || !ReferenceEquals(db, _builtDb);
            if (!changed && !Applying)
                changed = points < _pending.Total || (listVersion != _builtListVersion && !_pending.StillFits());
            if (changed) _pending.Clear();
        }

        /// <summary>
        /// FR-6, FR-7, FR-8: o mouse está sobre a célula <paramref name="i"/> da aba (-1 ou célula vazia: saiu). A skill e os pré-requisitos
        /// ficam <c>Red</c> até sair. <see cref="HoverChanges"/> sobe só quando o mouse entra numa skill vindo de nenhuma: de uma skill
        /// para a vizinha (o sair e o entrar chegam no mesmo quadro, sem <see cref="EndHoverFrame"/> entre eles) e repetições não contam.
        /// </summary>
        public void Hover(SkillTab tab, int i)
        {
            int id = _built && _tabs.InRange(tab, i) ? _tabs.At(tab, i).SkillId : 0;
            if (id != 0)
            {
                if (_hoverArmed) HoverChanges++;
                _hoverArmed = false;
            }
            else
                _hoverGap = true;
            if (id == _hoveredId) return;
            _hoveredId = id;
            _tabs.SetHover(id, tab);
            Version++;
        }

        /// <summary>
        /// Fim do quadro da vista: se o mouse saiu de toda skill e não entrou em outra neste quadro, a próxima skill sob o mouse
        /// conta no <see cref="HoverChanges"/>. Sair de uma skill e entrar na vizinha no mesmo quadro não arma nada.
        /// </summary>
        public void EndHoverFrame()
        {
            if (_hoverGap && _hoveredId == 0) _hoverArmed = true;
            _hoverGap = false;
        }

        /// <summary>Esquece o hover (a janela fechou): a primeira skill sob o mouse depois de reabrir conta.</summary>
        public void ClearHover()
        {
            Hover(SkillTab.First, -1);
            _hoverArmed = true;
            _hoverGap = false;
        }

        /// <summary>FR-8: sobe a cada entrada do mouse de nenhuma skill para uma skill (a vista dispara o doridori do retrato).</summary>
        public int HoverChanges { get; private set; }

        /// <summary>
        /// FR-5: usa a skill da célula no nível escolhido (<c>Choose</c> do uso próprio; 0 = o aprendido nas skills sem níveis
        /// separados). Não aprendida e passiva não chamam nada. O resultado não é mostrado.
        /// </summary>
        public SkillUseResult Use(SkillTab tab, int i)
        {
            if (_session == null || !_tabs.InRange(tab, i)) return SkillUseResult.NoData;
            ref readonly var c = ref _tabs.At(tab, i);
            if (c.SkillId == 0) return SkillUseResult.NoData;
            if (c.Learned == 0) return SkillUseResult.NotLearned;
            if (c.Target == SkillTarget.Passive) return SkillUseResult.Passive;
            return _session.SkillUse.Choose(c.SkillId, c.SeparateLevels ? c.Chosen : 0);
        }

        // Limite ao entrar e a cada mudança da lista (FR-4): entrada maior que o aprendido vira o aprendido; skill fora da lista
        // ou com nível 0, entrada apagada. Só depois do primeiro SKILL_LIST. Mudou: grava.
        void ClampLevels(OwnSkills skills)
        {
            if (_levels.Count == 0) return;
            _scratch.Clear();
            foreach (var kv in _levels)
                if (!skills.TryGet(kv.Key, out var own) || own.Level <= 0 || kv.Value > own.Level) _scratch.Add(kv.Key);
            if (_scratch.Count == 0) return;
            for (int k = 0; k < _scratch.Count; k++)
            {
                int id = _scratch[k];
                if (skills.TryGet(id, out var own) && own.Level > 0) _levels[id] = own.Level;
                else _levels.Remove(id);
            }
            if (_loadedCharacter != 0) _store?.Save(_loadedCharacter, _levels);
        }
        public void Clear() { }
    }
}
