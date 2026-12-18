namespace Uninarok.World
{
    // Persistência das teclas de atalho (plano §4.8): JSON só do que difere do padrão, vazio quando nada mudou.
    public interface IKeyBindingsPrefs
    {
        string Overrides { get; set; }
    }
}
