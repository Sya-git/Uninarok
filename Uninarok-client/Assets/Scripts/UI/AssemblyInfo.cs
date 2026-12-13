using System.Runtime.CompilerServices;

// Os testes de SPEC-0018 (base de janelas) acessam o Clamp interno (PLAN-0018 4.1).
[assembly: InternalsVisibleTo("Uninarok.UI.Tests")]
[assembly: InternalsVisibleTo("Uninarok.UI.PlayTests")]
// Os testes do UiWorldBinder montam o UiRoot (PLAN-0018 6).
[assembly: InternalsVisibleTo("Uninarok.World.PlayTests")]
// SPEC-0023: os testes das telas de entrada montam o UiRoot.
[assembly: InternalsVisibleTo("Uninarok.Front.PlayTests")]
