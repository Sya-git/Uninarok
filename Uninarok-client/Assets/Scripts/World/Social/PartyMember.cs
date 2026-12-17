namespace Uninarok.World
{
    /// <summary>Divisão de EXP do grupo (SPEC-0031 FR-7).</summary>
    public enum PartyExp { Each = 0, Even = 1 }

    /// <summary>Um membro do grupo (SPEC-0031 FR-4; plano §4.2).</summary>
    public sealed class PartyMember
    {
        public uint AccountId, CharId;
        /// <summary><see cref="Map"/> vai sem ".gat" (<c>MapSceneKeys.MapName</c>).</summary>
        public string Name, Map;
        public bool Leader, Online;
        /// <summary><see cref="MaxHp"/> 0: nunca recebido.</summary>
        public int Hp, MaxHp;
        /// <summary><c>class_</c> e nível base do servidor (FR-18).</summary>
        public int Job, Level;
        public bool Dead;
    }
}
