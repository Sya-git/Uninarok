# T8.2 Verificação de release (FR-8, FR-11)

Método: `PlayerBuildInterface.CompilePlayerScripts` pelo script-execute do Unity MCP, alvo StandaloneWindows64 / grupo Standalone, `ScriptCompilationOptions.None` (não development), para uma pasta temporária fora do repositório. Os `Uninarok*.dll` produzidos foram carregados com `Assembly.LoadFile` e seus tipos listados por reflexão (`GetTypes`). Nenhuma configuração de projeto nem build target foi alterada.

```csharp
var s = new ScriptCompilationSettings { group = BuildTargetGroup.Standalone,
  target = BuildTarget.StandaloneWindows64, options = ScriptCompilationOptions.None };
PlayerBuildInterface.CompilePlayerScripts(s, outDir);
// then for each Uninarok*.dll: Assembly.LoadFile(f).GetTypes(); print types whose namespace
// starts with "Uninarok.World.Dev" or whose name is "RestartPromptView"
```

## Resultado (release, `options = None`)

```
Uninarok.CameraRig.dll types=6
Uninarok.Map.dll types=13
Uninarok.Networking.Core.dll types=22
Uninarok.Networking.dll types=114
Uninarok.SpriteCatalog.dll types=34
Uninarok.Sprites.dll types=12
Uninarok.Units.dll types=54
Uninarok.World.dll types=54
Uninarok.World.UI.dll types=3
  Uninarok.World.UI.RestartPromptView
Uninarok.World.View.dll types=31
```

- `Uninarok.World.Dev.dll` não é produzido: nenhum tipo no namespace `Uninarok.World.Dev` (FR-11 vale).
- `Uninarok.World.UI.RestartPromptView` está presente (FR-8 vale).

## Controle positivo (mesma chamada com `ScriptCompilationOptions.DevelopmentBuild`)

`Uninarok.World.Dev.dll` é produzido com 13 tipos (`CombatDebugView`, `DevCommandLine`, `DevInventory`, `DevMessages`, `WorldDebugView`, `WorldDevTools` e aninhados), então a verificação detecta de fato os tipos Dev quando eles são compilados.

Veredito: aprovado.
