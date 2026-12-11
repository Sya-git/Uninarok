using System.Runtime.CompilerServices;

// Os testes de SPEC-0018 (base de janelas) acessam o Clamp interno (PLAN-0018 4.1).
[assembly: InternalsVisibleTo("Uninarok.UI.Tests")]
[assembly: InternalsVisibleTo("Uninarok.UI.PlayTests")]
