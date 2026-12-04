# T9.5 Custo da atualização de combate (FR-12, PLAN-0011 6.1)

Resultado: **GC: 0 B em toda chamada medida ao longo de 600 quadros (aprovado). CPU: o overlay excede o guia de 0,5 ms no Editor (média 1,02 ms, p95 1,37 ms, máx 4,07 ms); a task portanto NÃO é marcada.** O próprio FR-12 trata o tempo de quadro como "medido e relatado, não uma meta de aprovação/reprovação"; o Done-when da task pede que seja registrado contra o guia de 0,5 ms, e está acima dele.

Fonte do guia: o valor de 0,5 ms é o texto do FR-12 de `spec.md` ("guide: 0.5 ms on the owner's PC"); o mesmo orçamento do FR-9 da SPEC-0003 (`BACKLOG.md`, 0,5 ms de atualização de animação).

## Método

- Máquina: o PC do dono (Windows 11), **Unity Editor em Play Mode, Mono (sem IL2CPP), o PlayMode do test runner**. O editor não é um player: o Mono e as verificações do editor superestimam o tempo de CPU, então o player seria mais rápido; nada aqui foi medido em um build.
- Código descartável (mantido como texto em `measure-source.txt`, nunca commitado em Assets) foi adicionado temporariamente às classes dos testes existentes e removido com `git checkout`: reutiliza as configurações de `CombatOverlay_ZeroAllocation_100Numbers300Units` (PlayMode, `WorldPresenterPlayTests`) e `Combat_ZeroAllocation_100Fighting` (EditMode, `CombatAllocationTests`).
- Por quadro, cada chamada é envolvida por `GC.GetAllocatedBytesForCurrentThread()` (bytes exatos alocados por aquela chamada na main thread) e `Stopwatch.GetTimestamp()`.
- Quadros reais: o laço do PlayMode `yield return null` entre as iterações medidas, 240 quadros de aquecimento (pools, shaders, JIT) antes dos 600 medidos; o relógio avança 16 ms por quadro. As configurações do projeto não foram alteradas (nada a restaurar).
- Carga, verificada a partir dos objetos a cada quadro (colunas `numbers`, `bars`, `arrows`, `marks`, `shown` em `combat-frames.csv`): 300 unidades exibidas (`WorldPresenter.ShownCount` 300 em todos os 600 quadros), 100 monstros distintos atacando o personagem próprio em sequência mais os disparos de arco próprios, um golpe alimentado a cada quadro (dois a cada 10º), **números na tela 102 a 105 (média 103,4)**, barras 201 em todo quadro, flechas 1 a 2, marcas 1. Então 300 unidades / 100 lutando / 100 números é alcançado.
- O overlay é medido como o `CombatOverlay.LateUpdate` real (um delegate para ele, então `Draw(camera)` mais as quatro chamadas `Graphics.RenderMesh`); a câmera de teste foi marcada `MainCamera` para que seu `UnitSystemCamera()` a encontre. (Uma primeira execução de `Draw` sozinho deu média de 0,94 ms; o LateUpdate dá 1,02 ms.)
- O lado do modelo (entrega de pacotes, `OwnCombat.Tick`, `CombatTimeline.Advance`, os pacotes DAMAGE) vem da execução EditMode: 1.200 quadros de aquecimento e depois 600 medidos, os 100 monstros lutando, 215 a 222 números vivos na timeline (mais de 100, pois o teste do modelo alimenta um golpe e um contragolpe a cada quadro).

## Números (600 quadros cada; ms, média / p95 / máx; bytes mín = máx = 0 salvo indicação)

PlayMode, 300 unidades, 100 lutando, cerca de 103 números (`combat-frames.csv`):

| Parte | Bytes GC | média | p95 | máx |
|---|---|---|---|---|
| `CombatTimeline.Add` (os golpes alimentados, 1 ou 2 por quadro) | 0 | 0.0056 | 0.0095 | 0.0367 |
| `WorldModel.Advance` | 0 | 0.0061 | 0.0121 | 0.0237 |
| `CombatTimeline.Advance` | 0 | 0.0052 | 0.0097 | 0.0204 |
| `WorldPresenter.Sync` (tratamento de movimento; a atualização de unidades da SPEC-0009 não conta no orçamento de combate) | 0 | 0.0088 | 0.0139 | 0.0227 |
| `CombatOverlay.LateUpdate` (meshes de números, barras, marcas, flechas + RenderMesh) | 0 | **1.015** | **1.369** | 4.070 |
| Soma dos acima (os cinco) | 0 | 1.041 | 1.409 | 4.120 |

EditMode, só o modelo (`combat-model-frames.csv`), 100 lutando, 2 pacotes DAMAGE por quadro:

| Parte | Bytes GC | média | p95 | máx |
|---|---|---|---|---|
| Dois pacotes DAMAGE entregues (parse + modelo + timeline) | 0 | 0.0007 | 0.0015 | 0.0146 |
| `WorldModel.Advance` | 0 | 0.0001 | 0.0003 | 0.0064 |
| `OwnCombat.Tick` | 0 | 0.0001 | 0.0002 | 0.0146 |
| `CombatTimeline.Advance` | 0 | 0.0018 | 0.0029 | 0.0222 |

Atualização de combate = Add + Advance + Timeline + Overlay (+ OwnCombat.Tick, 0,0001): cerca de **1,03 ms de média, 1,39 ms p95, 4,1 ms máx** no Editor. Praticamente tudo (mais de 98 %) é a escrita de mesh do overlay; o modelo, a timeline, o combate próprio e o tratamento de movimento do presenter juntos custam menos de 0,03 ms.

## Veredito

- **Zero alocação (FR-12): atendido.** Toda chamada medida alocou 0 B em todos os 600 quadros, nas duas execuções (também os pacotes). `GC.GetAllocatedBytesForCurrentThread` é exato por chamada.
- **Tempo de quadro: acima do guia de 0,5 ms no Editor** (média do overlay 1,02 ms, p95 1,37 ms, um pico de 4,07 ms). O Mono e o Editor o superestimam por um fator desconhecido; um build de player não foi medido. Não marcada; registrado em `BACKLOG.md`.

## Ressalvas

- `frame_gc_bytes_profiler` (o contador do profiler "GC Allocated In Frame", lido após cada quadro) é cerca de 24,9 KB por quadro na execução medida e 24,2 KB numa execução ociosa com o overlay desativado e sem combate (`baseline-empty-frames.csv`): isso é o Editor e o test runner, não a atualização de combate; ele não pode mostrar os 0 B e não foi usado para isso. O contador por chamada é a evidência. Uma captura `.raw` do Profiler de um build de player seria a captura limpa de "0 B por quadro".
- Tempos de chamadas abaixo de 0,01 ms estão perto da resolução do `Stopwatch`; o que importa é a soma.
- A primeira linha de cada execução do PlayMode após um domain reload pode mostrar um pico (aquecimento de shader e pool além de 240 quadros); o máx de 4,07 ms é um quadro assim.
- Sugestão (não feita, fora desta task): um `ProfilerMarker` permanente em torno de `CombatOverlay.LateUpdate`, `CombatTimeline.Advance` e `OwnCombat.Tick` permitiria que uma captura do Profiler de um player mostrasse as partes sem código descartável.
