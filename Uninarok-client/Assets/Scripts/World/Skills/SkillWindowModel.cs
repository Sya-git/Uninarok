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
    /// A T3.2 implementa abas e células (<see cref="SkillTabs"/>); o resto ainda devolve o valor padrão e as T3.3 a T3.7 o implementam.
    /// </summary>
    public sealed class SkillWindowModel
    {
        public const int Columns = 7;
        public const int ApplyReplyMs = 2000;   // sem progresso do Aplicar por este tempo: o servidor recusou (H5)

        static readonly SkillCell EmptyCell = default;

        readonly SkillTabs _tabs;
        bool _built;
        SkillDatabase _builtDb;
        int _job = -1;                  // o último job visto: sem personagem próprio (carregando mapa) mantém este
        int _builtJob = -1, _builtListVersion, _builtCharacter, _builtPoints;

        public SkillWindowModel(ISkillLevelStore store, int capacity = 128)
        {
            _tabs = new SkillTabs(capacity);
        }

        public bool HasTab(SkillTab tab) => _tabs.HasTab(tab);
        public SkillTab CurrentClassTab => _tabs.CurrentClassTab;
        public bool TabMissing(SkillTab tab) => false;
        public int CellCount(SkillTab tab) => _tabs.CellCount(tab);

        public ref readonly SkillCell Cell(SkillTab tab, int index)
        {
            if (!_tabs.InRange(tab, index)) return ref EmptyCell;
            return ref _tabs.At(tab, index);
        }

        public int RowCount(SkillTab tab) => 0;
        public int RowCell(SkillTab tab, int row) => -1;
        public int SkillPoints { get; private set; }
        public int Remaining => SkillPoints - PendingTotal;
        public int PendingTotal => 0;
        public bool Applying => false;
        public int Version { get; private set; }

        /// <summary>
        /// Por frame: compara catálogo, job, versão da lista, personagem e pontos (só inteiros e referências) e refaz as abas se algo mudou.
        /// Sem personagem próprio mantém o último job.
        /// </summary>
        public bool Sync(WorldSession session, SkillDatabase db, uint now)
        {
            if (session.Own.TryGet(out var model, out int slot)) _job = model[slot].Look.Job;
            int listVersion = session.Skills.Version, character = session.CharacterId, points = session.Status.SkillPoints;

            if (_built && ReferenceEquals(db, _builtDb) && _job == _builtJob && listVersion == _builtListVersion
                && character == _builtCharacter && points == _builtPoints)
                return false;

            _built = true;
            _builtDb = db;
            _builtJob = _job;
            _builtListVersion = listVersion;
            _builtCharacter = character;
            _builtPoints = points;
            SkillPoints = points;
            _tabs.Build(db, _job, session.Skills);
            Version++;
            return true;
        }

        public bool CanStep(SkillTab tab, int i, int delta) => false;
        public void Step(SkillTab tab, int i, int delta) { }
        public void Click(SkillTab tab, int i) { }
        public bool CanApply => false;
        public void Apply() { }
        public void ResetPending() { }
        public void Hover(SkillTab tab, int i) { }
        public int HoverChanges => 0;
        public SkillUseResult Use(SkillTab tab, int i) => SkillUseResult.NoData;
        public void Clear() { }
    }
}
