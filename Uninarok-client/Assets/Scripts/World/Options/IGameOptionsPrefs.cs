namespace Uninarok.World
{
    // SPEC-0024 FR-8, FR-9, FR-10, FR-12, FR-13, plan 4.3: armazenamento das opções de jogo (inteiros por nome).
    public interface IGameOptionsPrefs
    {
        int Get(string name, int fallback);
        void Set(string name, int value);
    }
}
