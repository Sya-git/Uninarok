# PLAN-0010: World Session and Movement

| | |
|---|---|
| **Implements** | [spec.md](spec.md) (SPEC-0010, aprovada 2026-11-21) |
| **Status** | Implemented (revisão 2026-11-30 para o FR-19 da spec, D39, aprovada pelo dono; antes Implemented 2026-11-22; aprovada pelo dono 2026-11-21) |
| **Audience** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define **como**. Os ids de requisito (`FR-n`) referem-se ao `spec.md`. A conexão, o fluxo, os gerenciadores e as regras de pacote são o [PLAN-0001](../0001-networking-core/plan.md) (regras de pacote normativas em [Packet-Implementation.md](../0001-networking-core/Packets/Packet-Implementation.md)); `MapData` é o [PLAN-0005](../0005-gat-map-data/plan.md); as cenas de mapa o [PLAN-0006](../0006-rsw-map-scene/plan.md); `SpriteCatalog` o [PLAN-0008](../0008-sprite-catalog/plan.md); `UnitView`, `UnitLook`, `UnitSystem`, `RoCamera` e `IUnitAssetSource` o [PLAN-0009](../0009-unit-display/plan.md). Este plano adiciona a camada entre eles: **pacotes → um modelo de mundo → views**, mais a entrada do personagem próprio.

## 1. Restrições e premissas

- **Parte da SPEC-0009 já implementada.** As tarefas só começam depois que a 0009 for mesclada; toda chamada de exibição abaixo é um contrato do PLAN-0009 (`UnitView.SetLook/Facing/HeadFacing/Play/PlaceOn`, `RoCamera.Follow`, `AddressablesUnitAssetSource`). Se a implementação da 0009 mudou uma assinatura, o plano segue o código e registra isso em Decisions.
- **Nenhuma biblioteca de terceiros nova.** As cenas de mapa carregam por Addressables (já no projeto, PLAN-0008), a entrada por `com.unity.inputsystem` (manifest), a câmera por Cinemachine (PLAN-0009).
- **O Hercules é a referência** de toda regra (spec §6). Fatos lidos em `Hercules-2026.09/src/map` em 2026-11-21:
  - `path.cpp` `path_search`: A* sobre 8 vizinhos, `MOVE_COST` 10, `MOVE_DIAGONAL_COST` 14, heurística Manhattan ×10 (`heuristic`), uma diagonal só se os dois vizinhos ortogonais e a célula diagonal passam (`chk_dir`), vizinhos empilhados na ordem fixa (+1,−1), (+1,0), (+1,+1), (0,+1), (−1,+1), (−1,0), (−1,−1), (0,−1); heap binário ordenado apenas por `f_cost` (`NODE_MINTOPCMP`); tabela de nós de 32×32 indexada por `(x + y·32) & 1023`, uma colisão aborta a busca (erro de `add_path` → "sem caminho"); caminho de no máximo `MAX_WALKPATH` 32 passos; a célula inicial nunca é verificada; mesmo início e fim dá um caminho vazio.
  - `unit.cpp` `unit_walk_toxy_sub`/`unit_walktoxy`: REQUEST_MOVE anda com a flag 4 (A*, não o easy path); um caminho maior que `max_walk_path` (17, `conf/map/battle/client.conf`) é recusado; com `OFFICIAL_WALKPATH` (definido, `src/config/core.h`) um caminho maior que 14 é recusado quando `path_search_long` (linha reta) falha; NPCs são isentos. O timer de cada passo é `speed` (reto) ou `speed × 14 / 10` (diagonal); **a célula do servidor da unidade muda quando o timer do passo dispara, no fim do passo**.
  - **O easy path ainda existe** (`path_search` com `flag & 1`, a regra da era rAthena): ele vai **primeiro na diagonal, depois em reta**, e falha na primeira célula bloqueada, sem busca. É usado quando `ud->state.walk_easy` está definido: monstros perseguindo um alvo ou andando até um warp (`mob.cpp` `walk_tobl(…, 1, 1)`), pets buscando itens, `unitwalkto` sobre um alvo em scripts, Wink of Charm. Os cliques dos jogadores (flag 4), a caminhada aleatória dos monstros (flags 0 e 8) e a aproximação de ataque (flag 2) usam A*. **Os pacotes de movimento não dizem qual dos dois o servidor usou**, e o cliente original sempre usa A* (comentário em `path.cpp`), então um monstro em perseguição pode ser mostrado em células diferentes das do servidor no meio da caminhada, terminando igual. §4.4 e D11 tratam disso.
  - `clif.cpp` `clif_parse_WalkToXY`: sem caminhada quando morto, sentado (a unidade não pode se mover), vendendo ou em um diálogo de NPC; uma caminhada de uma célula para uma célula que já tem um personagem ou NPC é ignorada (`official_cell_stack_limit` 1, `conf/map/battle/misc.conf`).
  - `clif_move`: uma unidade já conhecida da área anda com **`ZC_NOTIFY_MOVE` 0x0086** (id, move data com subcélula fixa em 8/8, tick do servidor); `unit_walking` 0x09FD só quando uma unidade andando entra à vista ou sua velocidade mudou. O 0x0086 ainda não está no índice de pacotes.
  - Motivos de desaparecimento (`enum clr_type`): 0 fora de vista (também portais de warp, `npc.cpp`), 1 morreu, 2 renascimento/logout (`map.cpp`), 3 teleporte (asa de mosca e de borboleta, `warp` de script para o save point), 4 trick dead.
  - `clif_changemap` 0x0091 (nome do mapa 16 B, x, y), `clif_changemapserver` 0x0AC7 (mapa, x, y, ip, porta, host dns 128 B) para PACKETVER ≥ 20170315; `clif_changed_dir` 0x009C (id, direção da cabeça `ushort`, direção do corpo `byte`); `clif_changelook` 0x01D7 (`ZC_SPRITE_CHANGE2`); `clif_sitting`/`clif_standing` 0x008A com ação 2/3; `clif_slide` 0x01FF; `clif_fixpos` 0x0088; `clif_getareachar_item` 0x009D (id do item 32 bits a partir de 20181121); `clif_dropflooritem` 0x0ADD; `clif_clearflooritem` 0x00A1; `clif_notify_time` 0x007F responde ao heartbeat 0x0360.
- **Coordenadas.** Uma célula do servidor `(x, y)` é a célula `(x, z)` do `MapData` com `z = y`: o PLAN-0005 T8.1 achou o mapa de células idêntico ao do servidor em prontera com essa indexação. Só prontera, izlude e prt_fild08 têm caches de servidor construídos a partir dos dados do cliente (BACKLOG), então todos os testes baseados em mapa usam esses.
- **Verificações da Fase 0** nomeadas neste plano ([tasks.md](tasks.md)): **T0.1** o código mesclado da 0009 (ordens de execução, chamada de snap da câmera); **T0.2** todo pacote do §4.1 contra `packets_struct.h`, `clif.cpp` e uma captura real, mais os ecos do servidor em que este plano se apoia (direção, sentar); **T0.3** fatos de exibição do roBrowser e do cliente original (subcélula do item, velocidade da animação de caminhada, tempo do monstro morto); **T0.4** `/doridori` e `/bangbang` lado a lado com o cliente original; **T0.5** sessões gravadas para reprodução. A medição da D11 precisa do port do pathfinder e roda na **T3.8**. Uma verificação que contradiz este plano interrompe a tarefa; o plano é atualizado primeiro, com uma nota em Decisions.
- **Núcleo puro, componentes finos** (como a D3 do PLAN-0009): o modelo de mundo, o relógio, o pathfinder e as regras do personagem próprio são C# puro, sem `MonoBehaviour` e sem cena, testados em EditMode (FR-18). Os componentes apenas leem o modelo e chamam a exibição da 0009.
- **Um só loop de atualização**, sem `Update` por entidade. Os pacotes quentes e a atualização por frame não alocam nada (FR-17, SPEC-0001 FR-6).

## 2. Arquitetura

Satisfaz FR-1 a FR-19.

```
 Networking (SPEC-0001, extended §4.1, §4.8)          World core (pure, §4.2–4.6)                     World view (§4.7–4.11)
 ───────────────────────────────────────────          ─────────────────────────────                   ────────────────────────
 NetworkClient ─► GeneratedPacketRouter ─► dispatch ─► WorldSession (packet → model ops) ──► WorldModel ◄── WorldPresenter.LateUpdate
                                                          │       ▲                        │ entities by id   │ reads, never writes
 ZoneManager ── HeartbeatAnswered(serverTick, rtt) ─► ServerClock ─┘ Now                  │ Vanished event   ├─► UnitView per unit (0009)
            ── MapChangeOrdered / ServerChangeOrdered                                       │ Advance(now)     ├─► GroundItemView per item
 NetworkFlow ── StateChanged(LoadingMap, InGame…) ──────────────────────────────────────────┼──────────────────┤
     ▲ MapLoaded()                                       HerculesPathfinder ◄── IWalkGrid ◄─ MapData (0005)  └─► RoCamera.Follow = own view
     │                                                        ▲                                    ▲
 MapSceneLoader (Addressables scenes) ◄── WorldBootstrap ─────┼── OwnCharacter (walk / turn / sit rules) ◄── OwnInput (Input System)
                                                              │        │ REQUEST_MOVE, CHANGE_DIRECTION, REQUEST_ACT      ▲ CellPicker + CellCursor
                                                              └────────┘                                                   DevCommandLine (dev)
```

Fluxo de dados por frame: o cliente de rede entrega os pacotes (SPEC-0001 FR-5) → `WorldSession` transforma cada um em uma operação do modelo, usando `ServerClock.Now` para os horários de início de caminhada → `WorldBootstrap.LateUpdate` (antes de `UnitSystemDriver`, §5) chama `WorldModel.Advance(now)` (move os andarilhos ao longo de seus caminhos, completa passos, encerra caminhadas, expira monstros mortos) → `WorldPresenter` sincroniza com sua view toda entidade cuja versão mudou, posiciona todas as views em movimento e cria ou libera views para entidades adicionadas ou removidas. A entrada vai no sentido oposto: `OwnInput` → `OwnCharacter` (verifica com o modelo e o pathfinder) → pacotes; o modelo só muda quando o servidor responde.

## 3. Assemblies e layout de arquivos

Satisfaz FR-14, FR-18 (posicionamento) e a regra de código só de desenvolvimento.

| Assembly | Caminho | Referências | Conteúdo |
|---|---|---|---|
| `Uninarok.World` (novo) | `Assets/Scripts/World/` | `Uninarok.Networking`, `Uninarok.Networking.Core`, `Uninarok.Map`, `Unity.Collections` | `ServerClock`, `IWalkGrid`, `MapDataWalkGrid`, `HerculesPathfinder`, `WalkPath`, `WalkTiming`, `WorldModel`, `Entity`, `EntityKind`, `EntityLook`, `EntityState`, `VanishReason`, `VanishInfo`, `WorldSession`, `OwnCharacter`, `WorldSettings` |
| `Uninarok.World.View` (novo) | `Assets/Scripts/World/View/` | World, `Uninarok.Units`, `Uninarok.CameraRig`, `Uninarok.Map`, `Uninarok.SpriteCatalog`, `Uninarok.Sprites`, `Unity.InputSystem`, Addressables | `WorldBootstrap`, `MapSceneLoader`, `WorldPresenter`, `EntityLookMapping`, `GroundItemView`, `CellPicker`, `CellCursor`, `OwnInput`, `WorldInputActions.inputactions` |
| `Uninarok.World.Dev` (novo) | `Assets/Scripts/World/Dev/` | World, World.View | `WorldDebugView` (IMGUI + linhas de gizmo), `DevCommandLine`. Todo arquivo envolvido em `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` (PLAN-0001 D11) |
| `Uninarok.Networking` (alterado) | `Assets/Scripts/Networking/Runtime/` | — | novos structs de pacote (§4.1) em `Packets/In/Map`, `Packets/Out/Map`; eventos do `ZoneManager` (§4.8); transições de troca de mapa do `NetworkFlow` (§4.8); `DevAutoLoginDriver` (§7) |
| Plugin do Hercules (novo, ferramenta) | `Hercules-2026.09/src/plugins/uninarok_pathdump.c` | Hercules | Escreve caminhos de referência calculados pelo próprio `path->search` do servidor (§4.4, D3). Ferramenta de desenvolvimento, nunca carregada por uma inicialização normal do servidor |
| Testes | `Assets/Tests/EditMode/World/`, `Assets/Tests/PlayMode/World/`, `Assets/Tests/EditMode/Networking/` (novos pacotes) | — | §6 |

Dados e cenas:

- `docs/specs/0010-world-session/fixtures/paths-<map>.bin` (caminhos de referência do plugin, §4.4) e `fixtures/world-*.bin` (sessões gravadas para reprodução, §6), com um `README.md` dizendo como cada um foi feito.
- Grupo Addressables `maps` (novo): cada `Scenes/Maps/<map>.unity` com a chave `map/<map>`, e `<map>.additive.unity` com a chave `map/<map>.additive` quando existe (D5). `RoMapSceneAddressables.Ensure` adiciona ao grupo toda cena de mapa convertida (idempotente): ao fim de cada importação que converteu um mapa nas pastas do projeto (D33), e pelo item de menu `Tools/Ragnarok/Register Map Scenes`.
- `Assets/Settings/World/WorldSettings.asset` (valores das regras do servidor, §4.2).
- Docs de pacote: novos docs em `docs/specs/0001-networking-core/Packets/In/MapServer/` e `Out/MapServer/`, `INDEX.md` regenerado, docs existentes movidos para `implemented`/`verified` (referência normativa, mesmo commit do código).

## 4. Contratos dos componentes

### 4.1 Pacotes

Satisfaz FR-1, FR-4 a FR-9, FR-13, FR-15, FR-16, FR-19.

Os tamanhos abaixo vêm da tabela de comprimentos do Hercules para 20220406 (`fixtures/hercules-packetlen-20220406.json`, lida em 2026-11-21). Cada pacote segue o Packet-Implementation.md (struct, doc, teste de tamanho contra a tabela do Hercules, teste de decodificação com uma captura real onde houver). **Todo ID, tamanho e layout é antes conferido com `packets_struct.h` e `clif.cpp` para o PACKETVER 20220406** (BACKLOG), na T0.2; uma diferença interrompe a tarefa e é escrita aqui em Decisions.

| Direção | ID | Struct (nome do doc) | Hot | Doc novo | Notas |
|---|---|---|---|---|---|
| in | `0x09FE` | `UNIT_NEW_ENTRY` | sim | — | spawn; variável (107 enviados, T0.2); `name` como `FixedString32Bytes` |
| in | `0x09FF` | `UNIT_STAND_ENTRY` | sim | — | unidade parada; carrega `state` (sentado, morto) |
| in | `0x09FD` | `UNIT_MOVE_ENTRY` | sim | — | unidade andando entrando à vista; `UninarokMoveData` + `moveStartTime` |
| in | `0x0086` | `UNIT_MOVE` | sim | sim | `ZC_NOTIFY_MOVE`: id, move data, tick do servidor (16 B) |
| in | `0x0087` | `PLAYER_MOVE` | warm | — | caminhada própria confirmada |
| in | `0x0088` | `UNIT_STOP_MOVE` | sim | — | parada / correção de posição |
| in | `0x01FF` | `UNIT_SLIDE` | warm | sim | `ZC_HIGHJUMP`: id, x, y (10 B) |
| in | `0x0080` | `UNIT_VANISH` | sim | — | id, motivo |
| in | `0x009C` | `UNIT_DIRECTION` | warm | sim | `ZC_CHANGE_DIRECTION`: id, cabeça `ushort`, corpo `byte` (9 B) |
| in | `0x01D7` | `UNIT_LOOK_CHANGE` | warm | sim | `ZC_SPRITE_CHANGE2`: id, tipo de aparência `byte`, valor `int`, valor2 `int` (15 B) |
| in | `0x008A` | `UNIT_ACT` | sim | sim | `ZC_NOTIFY_ACT` (29 B); esta spec lê apenas a ação 2 (sentar) e 3 (levantar); as outras ações são ignoradas aqui e pertencem à spec de combate |
| in | `0x009D` | `ITEM_ENTRY` | sim | sim | item já no chão (19 B, id do item `uint`) |
| in | `0x0ADD` | `ITEM_FALL_ENTRY` | sim | — | item largado |
| in | `0x00A1` | `ITEM_DISAPPEAR` | sim | — | |
| in | `0x0091` | `MAP_CHANGE` | cold | sim | `ZC_NPCACK_MAPMOVE`: nome do mapa 16 B, x, y (22 B) |
| in | `0x0AC7` | `MAP_SERVER_CHANGE` | cold | sim | `ZC_NPCACK_SERVERMOVE`: mapa, x, y, ip, porta, host dns 128 B (156 B); `ip` big-endian, `port` little-endian (comentário em `clif.cpp`) |
| in | `0x00B0` | `PARAMETER_CHANGE` | warm | sim | `ZC_PAR_CHANGE`: var, valor (8 B); esta spec lê apenas `SP_SPEED` (0) |
| out | `0x035F` | `REQUEST_MOVE` | warm | — | |
| out | `0x0361` | `CHANGE_DIRECTION` | warm | — | |
| out | `0x0437` | `REQUEST_ACT` | warm | — | ação 2 sentar, 3 levantar, alvo 0 |

**Resultados da T0.2** (2026-11-22; `src/map/clif.cpp`, `packets_struct.h`, `clif.h`, `map.h` com `PACKETVER` 20220406 main, e a tabela de comprimentos). "Capture": a captura real `Map-20261117-124252.bin` contém o pacote e seus bytes coincidem com o layout.

| ID | Tamanho | Fonte | Captura | Layout após o cabeçalho, notas |
|---|---:|---|---|---|
| `0x09FF` | 108 | `packet_idle_unit`, `clif_set_unit_idle` | sim | como o doc; `state` = `vd->dead_sit`: 0 em pé, 1 morto (também fingir morte), 2 sentado |
| `0x09FE` | 107 | `packet_spawn_unit`, `clif_spawn_unit` | não | como a entrada idle **sem `state`** (uma unidade recém-surgida está em pé) |
| `0x09FD` | 114 | `packet_unit_walking`, `clif_set_unit_walking` | não | sem `state`; `moveStartTime` é o tick do servidor **quando o pacote é enviado** e a origem é a célula do servidor da unidade naquele momento, então o caminho é o resto da caminhada |
| `0x0086` | 16 | `clif_move` | não | id `uint`, move data 6 B, tick `uint` (hora de envio); enviado à área sem a própria unidade |
| `0x0087` | 12 | `clif_walkok` | não | tick `uint`, move data 6 B |
| `0x0088` | 10 | `clif_fixpos` | não | id `uint`, x `ushort`, y `ushort`; área, a unidade incluída |
| `0x01FF` | 10 | `clif_slide` | não | id `uint`, x `ushort`, y `ushort`; área, a unidade incluída |
| `0x0080` | 7 | `clif_clearunit_area` | não | id `uint`, motivo `byte` |
| `0x009C` | 9 | `clif_changed_dir` | não | id `uint`, cabeça `ushort`, corpo `byte`. **`clif_parse_ChangeDir` o envia `AREA_WOS`: o jogador que girou não recebe eco** (D9) |
| `0x01D7` | 15 | `PACKET_ZC_SPRITE_CHANGE`, `clif_sendlook` | sim | id `uint`, tipo `byte`, valor `uint`, valor2 `uint`. Uma troca de escudo é enviada como tipo arma (valor arma, valor2 escudo) |
| `0x008A` | 29 | `clif_sitting`, `clif_standing` | não | id `uint` em 2, ação `byte` em 26; **os outros bytes não são inicializados** (`unsigned char buf[32]`) e devem ser ignorados. Área, o jogador incluído: sentar e levantar ecoam (D9) |
| `0x009D` | 19 | `PACKET_ZC_ITEM_ENTRY` | não | id `uint`, item `uint`, identificado `byte`, x, y, quantidade `ushort`, sub x, sub y `byte` |
| `0x0ADD` | 24 | `packet_dropflooritem` | não | como o doc (quantidade depois da subcélula, ao contrário do `0x009D`) |
| `0x00A1` | 6 | `clif_clearflooritem` | não | id `uint` |
| `0x0091` | 22 | `clif_changemap` | sim | mapa 16 B (`iz_int.gat`), x, y `ushort`. Também enviado para uma troca no **mesmo** mapa, e uma vez logo após `MAP_LOADED` quando um script teleportou o jogador durante o carregamento (`state.rewarp`) |
| `0x0AC7` | 156 | `clif_changemapserver` | não | mapa 16 B, x, y, ip `htonl` (big-endian), porta little-endian, dns 128 B |
| `0x00B0` | 8 | `PACKET_ZC_PAR_CHANGE` | sim | var `ushort`, valor `int`; `SP_SPEED` 0 é a velocidade de caminhada própria |
| out `0x035F`, `0x0361`, `0x0437` | 5, 5, 7 | `packets_shuffle_main.h`, `clif_parse_WalkToXY`, `_ChangeDir`, `_ActionRequest` | - | como os docs; a direção do corpo é armazenada como enviada, nada é recusado |

- **Tipos de aparência do 0x01D7** (`enum look` em `map.h` do Hercules): 0 base (classe), 1 cabelo, 2 arma (valor = arma, valor2 = escudo), 3 head bottom, 4 head top, 5 head mid, 6 cor do cabelo, 7 cor da roupa, 8 escudo (nunca enviado: incorporado ao 2), 9 sapatos, 10 corpo (uso desconhecido), 11 chão (uso desconhecido), 12 robe, 13 body2 (estilo de costume). Tipos desconhecidos são ignorados em nível trace.
- **Os valores de arma e escudo** são o view id do item quando ele tem um, senão o **id do item** (`clif_get_weapon_view`; a troca de aparência da captura contém 1201, Knife): o mapeamento de aparência (§4.9) os distingue pelo tamanho (D22; SPEC-0008 R6).
- **Andar reseta a cabeça** (`unit_walk_toxy_sub`: `sd->head_dir = 0`): `Walk` de um jogador deixa a cabeça reta.
- **Direção no warp**: `pc_setpos` vira o jogador para o norte a menos que `player_warp_keep_direction` esteja ativo (padrão desligado): D14.
- `objecttype` 0 (PC) também é enviado para monstros, pets e homúnculos que parecem uma classe de jogador (`clif_bl_type`); eles carregam `GID` 0 (o `GID` de um jogador é seu id de personagem), então tipo = jogador exige `objecttype` 0 **e** `GID` diferente de 0, senão monstro.
- **Tipos de entidade** (`objecttype` dos pacotes de entrada, `enum clif_unittype`, `clif_bl_type`): PC 0, NPC 1, item 2, skill 3, desconhecido 4, monstro 5, NPC de evento 6, pet 7, homúnculo 8, mercenário 9, elemental 10; o doc de `UNIT_MOVE_ENTRY` recebe a tabela.
- Os pacotes quentes leem nomes apenas em `FixedString32Bytes` e não mantêm arrays (PLAN-0001 §4.10). `MAP_SERVER_CHANGE` é frio e pode alocar.

### 4.2 Hora do servidor: `ServerClock`

Satisfaz FR-2.

```csharp
namespace Uninarok.World
{
    public sealed class ServerClock
    {
        public ServerClock(IClock local);
        public bool IsSynced { get; }
        public uint Now { get; }                                    // tick estimado do servidor (ms, dá a volta como o uint do servidor)
        public void Start(uint serverTick, long localReceivedMs);   // AUTHENTICATION_ACCEPTED
        public void Sample(uint serverTick, long localSentMs, long localReceivedMs);   // resposta do heartbeat
        public static int Diff(uint a, uint b);                     // a − b com wrap, como DIFF_TICK do Hercules
    }
}
```

- `Now = (uint)(local.NowMs + _offset)`. `Start` define `_offset = serverTick − received` (ida e volta desconhecida, tomada como 0).
- `Sample` calcula `rtt = received − sent` e o offset candidato `serverTick + rtt / 2 − received`. Ele guarda o candidato da **menor ida e volta das últimas 8 amostras** (a resposta menos atrasada é a mais precisa). Um candidato maior é aplicado de imediato (o tempo salta para a frente exatamente pela correção, FR-2). Um menor é aplicado por **slewing**: o offset cai no máximo 0.5 ms por ms decorrido, então `Now` continua subindo à metade da velocidade até alcançar e nunca retrocede.
- O `ZoneManager` lembra o horário local de envio do único heartbeat pendente e dispara `HeartbeatAnswered(serverTick, sentMs, receivedMs)`; uma resposta sem pedido pendente é ignorada. Para sincronizar rápido após a entrada, `ZoneManager.SendMapLoaded` também envia um heartbeat de imediato, e depois mantém o intervalo de 10 s (§7, D6).
- Sem alocação; `IClock` é a interface existente da SPEC-0001 (fakes nos testes).

### 4.3 Grade de caminhada e tempo: `IWalkGrid`, `MapDataWalkGrid`, `WalkTiming`

Satisfaz FR-6, FR-10.

```csharp
public interface IWalkGrid { int Width { get; } int Height { get; } bool IsPassable(int x, int y); }   // false fora dos limites
public sealed class MapDataWalkGrid : IWalkGrid { public MapDataWalkGrid(MapData data); }          // flag Walkable, z = y
public static class WalkTiming
{
    public static int StepMs(int speed, bool diagonal) => diagonal ? speed * 14 / 10 : speed;     // inteiro, como unit.cpp
}
```

`IsPassable` é o `CELL_CHKNOPASS` do Hercules negado: a flag `Walkable` da célula (a D2 do PLAN-0005 usa o `map_gat2cell` do servidor). As unidades não bloqueiam caminhos (o caminho de caminhada do servidor ignora unidades; só a regra de pilha de uma célula do §4.6 usa ocupação).

### 4.4 Busca de caminho: `HerculesPathfinder`

Satisfaz FR-9, FR-10, FR-17.

```csharp
public enum PathResult : byte { Found, SameCell, Blocked, NoPath, TooLong }

public struct WalkPath                         // armazenamento fixo, sem alocação
{
    public const int MaxSteps = 32;            // MAX_WALKPATH
    public int Length; public int StartX, StartY;
    public byte Step(int i);                   // direção 0..7 do passo i (valores de UninarokDirection, walk_choices)
}

public sealed class HerculesPathfinder
{
    public HerculesPathfinder(IWalkGrid grid);                 // é dono de sua tabela de nós e heap: alocados uma vez
    public PathResult Search(int x0, int y0, int x1, int y1, ref WalkPath path);       // path_search, flag 0 (A*)
    public PathResult SearchEasy(int x0, int y0, int x1, int y1, ref WalkPath path);   // path_search, flag 1: diagonal primeiro, depois reta
    public PathResult SearchForUnit(EntityKind kind, int x0, int y0, int x1, int y1, ref WalkPath path);  // regra da D11
    public bool StraightLine(int x0, int y0, int x1, int y1);                         // path_search_long (tipo Bresenham)
    public PathResult SearchWalk(int x0, int y0, int x1, int y1, ref WalkPath path, in WalkRules rules); // + limites
}
public readonly struct WalkRules { public readonly int MaxWalkPath, MaxWalkPathObstructed; }  // 17, 14 (WorldSettings)
```

- **Um port, não uma reimplementação.** `Search` reproduz `path_search` linha a linha: a tabela de nós 32×32 com o mesmo índice (e o mesmo aborto em colisão), o mesmo heap binário (`BHEAP_PUSH2`/`BHEAP_POP2` de `common/db.h`: sift-up no push, o último elemento vai ao topo e sift-down no pop, empates mantêm a ordem do heap, comparador só `f_cost`), a mesma ordem de vizinhos, a mesma regra de quina e limites (`x < xs − 1` etc.), e a reconstrução do caminho pelos pais. `StraightLine` porta `path_search_long`. Qualquer desvio aparece como um caminho diferente no teste de comparação, que é a aceitação (D3).
- `SearchEasy` porta o ramo `flag & 1`: passos de `(sgn dx, sgn dy)` até um eixo ser alcançado, depois reta; a primeira célula bloqueada falha (sem alternativa).
- **Qual caminho para a caminhada de outra unidade** (`SearchForUnit`, D11): jogadores e NPCs usam A*. Para monstros, pets, homúnculos, mercenários e elementais o cliente não pode saber a escolha do servidor; a regra é **A\*, e o easy path só quando o A\* não acha nenhum** (D11: a T3.8 mediu isso contra o easy path primeiro em uma sessão real).
- `SearchWalk` aplica as regras de `unit_walktoxy`: `Blocked` quando o destino não é transitável; `TooLong` quando o caminho excede `MaxWalkPath`, ou `MaxWalkPathObstructed` quando `StraightLine` falha. Os caminhos de NPC não são buscados pelo cliente (NPCs que andam usam o mesmo A* sem limites: `SearchWalk` recebe limites `int.MaxValue` para `EntityKind.Npc`).
- Direções: `walk_choices` dá as direções do Hercules 0 N, 1 NW, 2 W, 3 SW, 4 S, 5 SE, 6 E, 7 NE com y crescendo para o norte, os mesmos valores de `UninarokDirection`.
- **Caminhos de referência (D3).** O plugin `uninarok_pathdump` (API de plugins do Hercules, carregado com `--load-plugin uninarok_pathdump` em um servidor cujo map cache foi reconstruído a partir dos dados do cliente) lê uma semente e uma contagem de pares de sua linha de comando, sorteia células de início transitáveis e células de fim aleatórias a até 20 células (para que "longo demais" e "sem caminho" ocorram), executa o próprio `path->search` (flag 0) e `path->search_long` do servidor, e escreve por par `x0 y0 x1 y1 result len steps[]` tanto para o A* quanto para o easy path em `paths-<map>.bin`. Um segundo modo, o **walk log**, engancha `unit->walk_toxy_sub` (post-hook do HPM) durante uma execução normal do servidor e acrescenta por caminhada `tick id kind walk_easy src dst steps[]` a um arquivo: a verdade de como cada unidade realmente andou, usada pela medição da T3.8 e pelo teste de reprodução do §6. 10,000 pares por mapa de referência; os arquivos são commitados como fixtures de teste com a semente e o commit do servidor em seu README.
- Custo: uma busca toca no máximo 1,024 nós; meta ≤ 50 µs e 0 B por busca (teste de alocação).

### 4.5 Modelo de mundo: `WorldModel`, `Entity`

Satisfaz FR-3 a FR-8, FR-16, FR-17, FR-19.

```csharp
public enum EntityKind : byte { Player, Npc, Monster, Pet, Homunculus, Mercenary, Elemental, Item, Other }
public enum EntityState : byte { Standing, Sitting, Dead }
public enum VanishReason : byte { OutOfSight = 0, Died = 1, LoggedOut = 2, Teleported = 3, FeignedDeath = 4 }
public enum HeadDirection : byte { Straight = 0, Right = 1, Left = 2 }      // valores de fio de 0x009C / 0x0361

public struct EntityLook : IEquatable<EntityLook>      // ids brutos do servidor; mapeados para UnitLook pela view (§4.9)
{ public short Job; public ushort HairStyle; public short HairColour, ClothColour, BodyStyle;
  public int Weapon, Shield; public ushort HeadTop, HeadMid, HeadBottom, Robe; public byte Sex; }

public struct Entity
{
    public uint Id; public EntityKind Kind; public EntityState State;
    public EntityLook Look; public int ItemId, ItemAmount; public bool Identified;   // itens
    public short Speed;                                   // ms por célula reta
    public int CellX, CellY;                              // célula do servidor: muda quando um passo termina (tempo do Hercules)
    public float PosX, PosY;                              // posição mostrada em células (fracionária), para a view
    public UninarokDirection Facing; public HeadDirection Head;
    public bool Walking; public uint WalkStart; public int StepIndex; public uint StepEnds;  // estado do caminho
    public int Version;                                    // incrementado a cada mudança que a view deve aplicar
    public int AnimationVersion;                           // incrementado ao iniciar/parar caminhada, sentar, levantar, morrer (a view retoca)
}

public sealed class WorldModel
{
    public WorldModel(IWalkGrid grid, WorldSettings settings, int capacity = 2048);   // pools alocados uma vez
    public uint OwnId { get; }
    public int Count { get; }
    public ref readonly Entity this[int slot] { get; }
    public bool TryGetSlot(uint id, out int slot);
    public ref readonly WalkPath PathOf(int slot);

    // operações (chamadas por WorldSession; cada uma incrementa Version onde algo mudou)
    public int Upsert(uint id, EntityKind kind, in EntityLook look, short speed, int x, int y,
                      UninarokDirection dir, HeadDirection head, EntityState state);       // nunca dois slots por id
    public void Walk(uint id, int sx, int sy, int dx, int dy, uint startTick, uint now);   // também posiciona no meio da caminhada (FR-4)
    public void Stop(uint id, int x, int y);
    public void Slide(uint id, int x, int y);
    public void Turn(uint id, UninarokDirection body, HeadDirection head);
    public void SetLook(uint id, LookType type, int value, int value2);
    public void SetState(uint id, EntityState state);
    public void SetSpeed(uint id, short speed);
    public void AddItem(uint id, int itemId, bool identified, int x, int y, byte subX, byte subY, int amount);
    public void Vanish(uint id, VanishReason reason, uint now);
    public void Clear();                                                   // troca de mapa, desconexão

    public void Advance(uint now);                                         // por frame, regras do §4.5
    public event Action<VanishInfo> Vanished;                              // anúncio do FR-5
    public int DrainAdded(Span<uint> into); public int DrainRemoved(Span<uint> into);   // para o presenter
}
public readonly struct VanishInfo { public readonly uint Id; public readonly EntityKind Kind; public readonly VanishReason Reason; public readonly int X, Y; }
```

- **Armazenamento** (FR-17): um array de structs de `capacity` entidades, uma lista livre, um `Dictionary<uint,int>` criado com a capacidade total (sem rehash em jogo), um `WalkPath` por slot, e dois ring buffers de ids adicionados e removidos. Um modelo cheio registra um aviso e ignora a nova entidade (a capacidade 2048 é cerca de 7 vezes o que o `area_size` 14 pode mostrar).
- **Caminhada** (FR-6): `Walk` busca o caminho com `HerculesPathfinder.SearchForUnit` (A* para jogadores, regra da D11 para as outras unidades) a partir da célula de origem do pacote (o cliente faz o que o cliente original faz: o pacote de movimento carrega só as pontas). Se a busca falha, a unidade é colocada no destino de imediato (uma linha de trace): o servidor chegou lá, então o cliente também precisa. O passo `i` dura `WalkTiming.StepMs(speed, step is odd)` (direções ímpares do Hercules são diagonais). `Advance(now)` encontra o passo atual a partir de `now − WalkStart` e define `PosX/PosY` linearmente entre as células do passo, `Facing` para a direção do passo, e `CellX/CellY` para a célula alcançada quando o passo **termina** (a célula do servidor, §1). A chegada encerra a caminhada e incrementa `AnimationVersion` (idle).
- **Entrada no meio da caminhada** (FR-4): `Walk` com um horário de início no passado executa a mesma regra, então uma unidade que entra à vista aparece onde seu caminho diz que ela está em `now`.
- **Nova ordem durante a caminhada:** o novo caminho começa na célula de origem do pacote. A unidade segue de onde seria mostrada naquele momento: sua distância até onde a nova caminhada a coloca (no máximo 1.5 célula para cada lado; mais longe, ela encaixa, D7) é somada à posição e some até zero em `WorldSettings.WalkCorrectionMs` (500), ou até a chegada quando isso vem antes (D36). Uma unidade que já andou entra em ritmo: antes do novo horário de início ela está na linha do primeiro passo, atrás da célula de origem.
- **Stop** encerra a caminhada na célula dada; **slide** move posição e célula de imediato e mantém `Facing` (FR-7).
- **Vanish** (FR-5): os motivos 0, 2, 3 removem de imediato; 1 define `Dead` (incremento de `AnimationVersion`) e, para monstros (e outras unidades que não são jogadores), remove após `WorldSettings.DeadMonsterLingerMs` (padrão 5,000 ms, T0.3, D8; a duração da animação de morte é assunto da view: o presenter segura o último frame, D8); os jogadores ficam `Dead` até uma nova entrada ou um levantar; 4 define `Dead` e mantém a unidade. Todo vanish de um id conhecido dispara `Vanished` uma vez, antes da remoção. Id desconhecido: nada, só trace.
- **Itens** (FR-16): `Kind = Item`, mostrado na célula mais um deslocamento de subcélula. O Hercules sorteia `subx`/`suby` entre 3, 6, 9, 12 (`map.cpp` `map_addflooritem`, `(r & 3) * 3 + 3`). Regra (T0.3): o deslocamento a partir do canto sudoeste da célula é `sub / 12` células, então `sub / 12 − 0.5` a partir do centro (−0.25, 0, 0.25, 0.5); fonte roBrowserLegacy `src/Engine/MapEngine/Item.js` `onItemExistInGround`/`onItemSpamInGround` (`xPos − 0.5 + subX / 12`), não os dezesseis avos do move data. `PosX`/`PosY` o guardam. Um item largado é colocado no chão de imediato (o roBrowser o larga de 5 unidades: o efeito de drop é um não objetivo).
- **Personagem próprio**: `Upsert` com `OwnId = AccountId` na entrada (§4.6). Os pacotes para o id próprio (mudança de aparência, direção, parada, deslize, vanish na morte) passam pelas mesmas operações.

### 4.6 Pacotes para o modelo, personagem próprio: `WorldSession`, `OwnCharacter`

Satisfaz FR-1, FR-4 a FR-9, FR-13, FR-15, FR-16, FR-19.

```csharp
public sealed class WorldSession : IDisposable
{
    public WorldSession(INetworkClient client, NetworkFlow flow, ServerClock clock, WorldSettings settings);
    public WorldModel Model { get; }                  // null até um mapa ser acessado
    public OwnCharacter Own { get; }
    public void BeginMap(MapData map);                // novo modelo sobre esta grade, personagem próprio a partir de SessionContext
    public void EndMap();                             // Model.Clear, os handlers permanecem
}

public sealed class OwnCharacter
{
    public bool CanAct { get; }                                      // vivo, em pé ou sentado, modelo presente
    public WalkRequestResult RequestWalk(int x, int y);              // verifica, depois REQUEST_MOVE
    public void TurnTowards(int x, int y);                           // regra do shift + clique
    public void Doridori(); public void Bangbang();                  // comandos
    public bool ToggleSit(); public bool Sit(); public bool Stand();  // REQUEST_ACT 2 / 3; false quando nada foi enviado
}
public enum WalkRequestResult : byte { Sent, Dead, Sitting, Blocked, NoPath, TooLong, Occupied, SameCell, NotInGame }
```

- **Handlers** (um `PacketHandler<T>` por pacote, criado uma vez, registrado por `Subscriptions` da SPEC-0001 enquanto o fluxo está em `LoadingMap` após a autenticação ou em `InGame`). Cada handler é uma chamada ao modelo; as entradas mapeiam `objecttype` → `EntityKind`, `bodyState`/`healthState`/`action` → `EntityState` (`state` de `UNIT_STAND_ENTRY`: 0 em pé, 1 morto, 2 sentado; as outras duas entradas não carregam nenhum e significam em pé), `headDir` → `HeadDirection`. `UNIT_MOVE`/`UNIT_MOVE_ENTRY`/`PLAYER_MOVE` chamam `Walk` com o tick do servidor do pacote (`PLAYER_MOVE` e `UNIT_MOVE` o carregam; `UNIT_MOVE_ENTRY` seu `moveStartTime`). `PARAMETER_CHANGE` com var 0 define a velocidade própria. Sem trabalho com strings, closures ou LINQ nos handlers (PLAN-0001 §4.10).
- **Personagem próprio na entrada** (FR-1): aparência a partir do `CharInfo` selecionado (`Class`, `Hair`, `HairColor`, `ClothesColor`, `Body`, `Weapon`, `LookShield`, `LookHeadTop/Mid/Bottom`, `LookRobe`, `Sex`), velocidade `DefaultWalkSpeed`, célula e direção a partir de `Context.Entry.Position`, estado `Dead` quando `CharInfo.Hp == 0` (FR-1: entra deitado morto, sem entrada).
- **Regras de caminhada** (FR-9), em ordem: fora do jogo → `NotInGame`; morto → `Dead`; sentado → `Sitting`; mesma célula → `SameCell`; depois `SearchWalk` a partir da **célula do servidor** própria (`CellX/CellY`, que é onde o caminho do servidor começa) → `Blocked`/`NoPath`/`TooLong`; uma caminhada de uma célula para uma célula em que o modelo tem um jogador, NPC ou monstro → `Occupied` (limite de pilha 1); senão envia `REQUEST_MOVE` → `Sent`. Nada além de `Sent` envia um pacote. A caminhada só começa em `PLAYER_MOVE` (sem predição).
- **Regra de giro** (FR-13): direção alvo `t` da célula própria até a célula clicada (`map_calc_dir` do Hercules, portado). Com corpo `b`: `(t − b) mod 8 == 1` → cabeça `Left`, ou corpo `t` com cabeça `Straight` quando a cabeça já está `Left` (D28); `== 7` → o mesmo com `Right`; `== 0` → cabeça `Straight`; `2`, `3` → corpo `t − 1`, cabeça `Left`, e `5`, `6` → corpo `t + 1`, cabeça `Right`: a cabeça olha para `t` (D31); `== 4` → corpo `t`, cabeça `Straight`. Envia `CHANGE_DIRECTION(head, body)`; como o servidor não o ecoa ao remetente (T0.2, D9), o mesmo giro é aplicado ao modelo quando o pacote foi enfileirado; um giro que o servidor envia para o id próprio também é aplicado.
- **`/doridori`**: a cabeça `Right` quando está `Left`, senão `Left`; um `CHANGE_DIRECTION` para cada comando (D32). **`/bangbang`**: corpo um passo no sentido horário, `(b + 7) mod 8`, cabeça Straight. Ambos são conferidos com o cliente original na T0.4 (ordem, passos).
- **Sentar** (FR-19): `ToggleSit` envia `REQUEST_ACT(0, 3)` quando sentado, `(0, 2)` caso contrário; o modelo só muda em `UNIT_ACT` 2/3 para o id próprio. Uma recusa deixa o estado inalterado (o servidor não envia nada). `ToggleSit` é o único ponto de entrada do jogador: Insert (§4.11) e `/sit` (§4.12) o chamam (D39). Ele passa por `Sit()`/`Stand()`, então a verificação `Act` compartilhada (estado, `CanAct`) e o cancelamento de combate ao sentar (`Combat.Cancel()`, SPEC-0011) ficam em um só lugar. `Sit()`/`Stand()` continuam públicos para testes e chamadores futuros; nenhum comando os chama diretamente.
- **Troca de mapa** (FR-15): eventos do `ZoneManager` (§4.8) → `EndMap`; o fluxo vai a `LoadingMap` e o loader roda de novo (§4.7). A posição de entrada própria para o novo mapa é o `(x, y)` do pacote; a direção é norte, ou mantida quando `WorldSettings.WarpKeepsDirection` está ativo (`player_warp_keep_direction` do Hercules, padrão desligado; D14).

### 4.7 Carregamento de mapa: `WorldBootstrap`, `MapSceneLoader`

Satisfaz FR-1, FR-12, FR-15.

```csharp
public sealed class WorldBootstrap : MonoBehaviour   // em Bootstrap.unity, ao lado do cliente de rede e do DevAutoLogin
{
    public RoCamera CameraRig;                      // instância do prefab do rig do PLAN-0009
    public WorldSettings Settings;
    // É dono de: ServerClock, WorldSession, MapSceneLoader, WorldPresenter, AddressablesUnitAssetSource (D12), UnitLoader, OwnInput.
    public Material UnitMaterial;                   // sprite_unit.mat (UnitView.Create)
}

public sealed class MapSceneLoader
{
    public enum Result : byte { Loaded, MissingScene, Failed }
    public void Load(string mapName, Action<Result, MapRoot> done);     // descarrega antes o mapa anterior
}
```

- O `WorldBootstrap` escuta `NetworkFlow.MapLoadRequested` (D15: primeira entrada, troca de mapa ou um novo servidor de mapa); ele pega `Context.Map.MapName` sem o sufixo `.gat` e carrega `map/<name>` e `map/<name>.additive` (se registrado) de forma **aditiva** por Addressables, mantendo o Bootstrap carregado. Quando a cena está carregada ele encontra seu `MapRoot`, chama `WorldSession.BeginMap(root.Data)`, cria a view própria, define `RoCamera.Follow` para ela e encaixa a câmera (§4.10), depois chama `Flow.MapLoaded()`. O Hercules então envia a área (ordem do FR-1).
- **Cena ausente** (FR-1): a chave não está no catálogo → um `LogWarning` nomeando o mapa; a sessão continua com um modelo sobre uma grade vazia (o `IWalkGrid` do tamanho de que o servidor precisa é desconhecido, então uma "grade desconhecida" que recusa todo pedido de caminhada própria), `Flow.MapLoaded()` ainda é chamado para que o servidor mantenha a sessão, e nada é desenhado.
- **Prazo**: a SPEC-0001 já falha o fluxo se o carregamento excede `MapLoadSeconds`.
- `MapSceneLoader` é o único código que carrega ou descarrega cenas de mapa. Descarregar libera os handles do Addressables.

### 4.8 Mudanças de rede: `ZoneManager`, `NetworkFlow`

Satisfaz FR-2, FR-15.

```csharp
// ZoneManager (adicionado)
public event Action<uint, long, long> HeartbeatAnswered;       // tick do servidor, ms local de envio, ms local de recebimento
public event Action MapChangeOrdered;                          // MAP_CHANGE: nome em Context.Map e Context.Entry atualizados antes
public event Action MapServerChangeOrdered;                    // MAP_SERVER_CHANGE: endpoint em Context.Map e Entry atualizados antes
```

- `MAP_CHANGE`: o `ZoneManager` escreve o novo nome de mapa em `Context.Map` (mesmo host e porta) e um novo `Context.Entry` (tick = 0 independente do `ServerClock`, posição do pacote, direção anterior), dispara `MapChangeOrdered`. O `NetworkFlow` (em `InGame`) para o heartbeat, define `_authenticated = true`, inicia o prazo `MapLoadSeconds` e entra em `LoadingMap`. `MapLoaded()` então envia `MAP_LOADED` de novo e volta a `InGame`, como na primeira entrada.
- `MAP_SERVER_CHANGE`: o `ZoneManager` guarda o novo endpoint (IP de big-endian, porta como escrita, nome do mapa, host DNS) e dispara `MapServerChangeOrdered`. O `NetworkFlow` (em `InGame`) desconecta a conexão de mapa atual em silêncio, reativa o `ZoneManager`, `BeginConnecting(ConnectingToMap)` e conecta ao novo endpoint; `REQUEST_ENTER_MAP` com a mesma conta, personagem e código de autenticação segue como na primeira entrada (o servidor de personagens já entregou a sessão, `chrif_changemapserver` do Hercules). A partir daí o caminho da primeira entrada roda inalterado.
- Ambas as transições são novas arestas da máquina de estados da SPEC-0001 e recebem testes de máquina de estados com a conexão simulada (SPEC-0001 FR-20). As desconexões em `InGame` continuam indo para `Disconnected`.

### 4.9 Modelo para views: `WorldPresenter`, `EntityLookMapping`, `GroundItemView`

Satisfaz FR-3, FR-4 a FR-8, FR-16, FR-17.

```csharp
public sealed class WorldPresenter
{
    public WorldPresenter(UnitLoader loader, Material unitMaterial, Transform root, MapData map);   // D12; map nulo: não desenha nada
    public void Sync(WorldModel model);        // por frame após Advance; não aloca nada em regime estável
    public UnitView ViewOf(uint id);           // view própria para a câmera, view de depuração
    public void ReleaseAll();
}
public static class EntityLookMapping { public static UnitLook ToUnitLook(EntityKind kind, in EntityLook look); }
```

- **Somente leitura** (FR-3): o presenter nunca chama uma operação do modelo. Por frame: drena os ids removidos → devolve suas views a um pool (um pool de `UnitView` e um de `GroundItemView`, pré-aquecidos a 64 cada, ampliados sob demanda; uma view que volta ao pool é limpa antes, D13); drena os ids adicionados → pega uma view do pool; para cada slot cuja `Version` difere da cópia da view: `SetLook` se a aparência mudou (FR-8 via FR-9 da 0009), `Facing`, `HeadFacing`; se `AnimationVersion` mudou: `Play` walk (loop) / idle (loop) / sit (loop) / dead (uma vez e mantém). Toda entidade andando ou movida recebe `UnitView.PlaceOn(map, position)` com `position` vinda de `PosX/PosY` (origem do `MapData`, tamanho da célula e sinal da linha, §1; altura de `TryGetHeight`).
- **Velocidade da animação de caminhada**: a velocidade do relógio da `UnitView` é ajustada para que o ciclo de caminhada combine com a velocidade de caminhada (T0.3: roBrowserLegacy `src/Renderer/Entity/EntityRender.js` `getAnimationDelay`: `act.delay / 150 * walk.speed`; seu ramo mais novo guiado por distância dá `delay × speed / 170`, a mesma regra com outra constante. 150 é `WorldSettings.WalkAnimationSpeed`; cliente original: conferência do dono na T9.1). `UnitView.Speed` é o gancho (T0.1: ele multiplica o tempo do frame, 2 toca à metade da velocidade, então o ciclo de caminhada é `Speed = walk speed / 150`); toda outra animação toca a 1.
- **Mapeamento de aparência**: jogadores (`Kind == Player`, ou qualquer tipo cujo id de classe seja uma classe de jogador, FR-2 da 0009) recebem um `UnitLook` de jogador (classe, sexo, cabelo, cores, headgears, robe, view ids de arma/escudo, estilo de corpo); todos os outros tipos `UnitLook.ForJob(job)`. Pets, homúnculos, mercenários e elementais são mostrados pelo id de classe (não objetivo: sem controle).
- **Itens no chão**: `GroundItemView` é um pequeno componente com um `SpriteActor` conduzido (PLAN-0007), ou um `SpriteRenderer` quando o `SpriteRef` do catálogo é estático (T0.1), mostrando o sprite de chão de `SpriteCatalog.TryGetGroundItem(itemId, identified)`; um item sem sprite registra um aviso por id de item e não mostra nada. Os itens ficam no chão (mesma orientação para a câmera e colocação no chão das unidades, D7 do PLAN-0009).
- **Visuais de desaparecimento**: nenhum nesta spec; o presenter apenas remove. `WorldModel.Vanished` é o gancho da spec de efeitos.

### 4.10 Seguir com a câmera

Satisfaz FR-12.

O `WorldBootstrap` define `RoCamera.Follow` para o transform da `UnitView` própria após `BeginMap` e chama `RoCamera.SnapToTarget()` (PLAN-0009 §4.7, D13, tarefa T6.5 do TASKS-0009: construída com a câmera na SPEC-0009) para que o primeiro frame após uma troca de mapa já mostre o personagem.

### 4.11 Entrada: `CellPicker`, `CellCursor`, `OwnInput`

Satisfaz FR-9, FR-11, FR-13, FR-19.

```csharp
public sealed class CellPicker
{
    public CellPicker(MapData map);
    public bool TryPick(Ray ray, out int x, out int y);     // célula do chão sob o raio, alturas incluídas
}
public sealed class CellCursor : MonoBehaviour { public void Show(int x, int y); public void Hide(); }
public sealed class MouseCursor : MonoBehaviour { public SpriteAnimation Animation; public MouseCursorKind Kind { get; set; } }
public sealed class OwnInput : MonoBehaviour { /* ações do Input System: Walk (botão esquerdo), Turn (shift + esquerdo), Sit (Insert) */ }
```

- **Seleção** (FR-11): percorre o raio pela grade de células em sua projeção xz (DDA sobre as células, a mais próxima primeiro); para cada célula, intersecta o raio com os dois triângulos da célula (alturas dos cantos, regra da diagonal da D11 do PLAN-0005); o primeiro acerto é a célula. Um raio que não acerta nada retorna false. Só o `MapData` é usado, sem colliders (modelos como pontes não são células transitáveis a menos que o GAT diga que são). Não aloca nada.
- **Cursor**: uma malha de quad construída uma vez com as quatro alturas de canto da célula sob o ponteiro, elevada 0.01 u, com o `grid.tga` do cliente (D29). Mostrado só sobre uma célula transitável (`IWalkGrid.IsPassable`); oculto quando o ponteiro não está sobre nenhuma célula. **Cursor do mouse**: `MouseCursor` toca o `sprite/cursors` do cliente (ação 0; ação 13 sobre uma célula não transitável), cada frame uma textura de cursor construída uma vez com a origem do ACT como seu hotspot, nos tempos de frame do ACT (o dobro deles para a ação 0; D34).
- **Caminhada** (FR-9): pressionar → `RequestWalk(cell)`; enquanto segurado, de novo a cada `WorldSettings.HoldRepeatMs` (500) e quando a célula sob o ponteiro muda, mas não enquanto `OwnCharacter.IsWalkingTo` aquela célula (D36). **Giro**: shift + pressionar → `TurnTowards(cell)`, sem caminhada. **Sentar**: Insert → `ToggleSit`. A câmera fica com o botão direito e a roda (PLAN-0009), então os mapas não colidem; quando a linha de comando de desenvolvimento tem foco, a entrada do jogo fica desligada.

### 4.12 Ferramentas de desenvolvimento: `WorldDebugView`, `DevCommandLine`

Satisfaz FR-13, FR-14, FR-19, FR-20.

- `DevCommandLine`: Enter abre um campo de texto IMGUI de uma linha na parte inferior da tela; os comandos `/doridori`, `/bangbang`, `/sit` chamam `OwnCharacter` (`/sit` → `ToggleSit`, como o Insert: senta quando em pé, levanta quando sentado; **não existe `/stand`**, D39); um comando desconhecido imprime uma linha. Uma tabela de comandos, para que specs posteriores adicionem os seus.
- `/drop` (FR-20, D35): `DevInventory` guarda o que `INVENTORY_LIST_NORMAL`, `INVENTORY_LIST_EQUIP` (sem o que está vestido), `ITEM_PICKUP_ACK` e `DROP_ITEM_ACK` dizem, por índice de inventário, desde a conexão; `OwnCharacter.DropItem(index, amount)` envia `DROP_ITEM` quando o personagem pode agir. Nada é retirado antes de o servidor dizer. `DevMessages` mostra as respostas do servidor às linhas `@` e `#` (D38).
- `WorldDebugView` (F9 alterna): lista de entidades (id, tipo, célula, estado, andando), a estimativa da hora do servidor e sua última ida e volta; no mapa, o caminho próprio como linhas e a célula do servidor própria como um quadrado (linhas `GL` em `OnRenderObject`, sem alocação).
- Ambos são removidos na compilação dos builds de release (§3).

## 5. Threading e ciclo de vida

- Apenas a thread principal. Os pacotes chegam pelo dispatch por frame da SPEC-0001.
- Ordem por frame: dispatch de rede (`NetworkClient`, cedo) → `OwnInput.Update` → `WorldBootstrap.LateUpdate`: `OwnCharacter.Tick`, `WorldModel.Advance(clock.Now)`, `WorldPresenter.Sync` → `RoCamera` / Cinemachine brain → `UnitSystemDriver` → `SpriteSystemDriver` (PLAN-0009 §5). Valores (T0.1, do código mesclado): `NetworkClient.Update` −100 (bombeia e despacha); `OwnInput.Update` 0; **`WorldBootstrap.LateUpdate` 10**; `RoCamera.LateUpdate` 50 (suaviza seu alvo até `Follow`, então a view deve ser posicionada antes dele); `CinemachineBrain.LateUpdate` 100; `UnitSystemDriver.LateUpdate` 900; `SpriteSystemDriver.LateUpdate` 1000. `WorldDebugView` desenha depois de todos eles (`OnRenderObject`).
- Tempos de vida: o `WorldBootstrap` vive com o Bootstrap; um `WorldModel` por mapa (criado em `BeginMap`, limpo em `EndMap` e em `Disconnected`/`Failed`); views em pool entre mapas. Os handlers registrados por `Subscriptions` são liberados com `WorldSession.Dispose` (SPEC-0001 FR-9).
- Estáticos: nenhum em World. `AddressablesUnitAssetSource` é de propriedade do `WorldBootstrap` (PLAN-0009 §5).

## 6. Plano de testes

EditMode salvo indicação em contrário. Os testes `NeedsData` precisam dos mapas/catálogo importados e são ignorados com uma mensagem sem eles.

| Teste | Cobre |
|---|---|
| `ServerClock_Offset5s_Rtt50To200_WithinHalfRttPlus10`, `_MonotonicOver10Minutes`, `_LowerCorrectionSlews`, `_Wraps` (`IClock` falso, servidor simulado) | FR-2 |
| `HerculesPathfinder_MatchesServer_<map>` (10,000 pares de fixture para cada um de prontera, izlude, prt_fild08; passo a passo, códigos de resultado incluídos) — `NeedsData` | FR-10 |
| `HerculesPathfinder_EasyPath_MatchesServer_<map>` (mesmas fixtures), `SearchForUnit_WalkLog_<capture>` (parcela reproduzida ≥ o valor que a T3.8 registra) — `NeedsData` | FR-6, FR-10 |
| `HerculesPathfinder_CornerRule`, `_SameCell`, `_NodeCollisionAborts`, `_Limits17And14`, `_ZeroAllocation1000Searches` | FR-10, FR-17 |
| `WalkTiming_200Straight5_Is1000ms`, `_OneDiagonal_Is1080ms`; `WorldModel_Walk_ArrivesAtServerTime`, `_ServerCellChangesAtStepEnd`, `_MidWalkEntryAppearsOnPath` | FR-4, FR-6 |
| `WorldModel_UpsertTwice_OneEntity`, `_NewOrderWhileWalking_NoSnapWithinOneCell`, `_Stop_SnapsAndIdles`, `_Slide_KeepsFacing` | FR-4, FR-6, FR-7 |
| `WorldModel_Vanish_<Reason>_<Kind>` (5 motivos × monstro/jogador), `_UnknownId_Ignored`, `_RaisesVanishedOnce` | FR-5 |
| `WorldModel_SetLook_EachLookType`, `_Turn`, `_SitStand` | FR-8, FR-19 |
| `WorldModel_ZeroAllocation_300Walkers` (Advance ao longo de 600 frames após o aquecimento) | FR-17 |
| `WorldSession_Replay_<capture>` (sessão real gravada alimentada pelo router em um modelo, sem cena; o conjunto final de entidades e as células são iguais à lista de "quem está aqui" da captura; toda parada/movimento posterior encontra sua unidade a até uma célula) | FR-3, FR-4, FR-6, FR-18 |
| `WorldSession_ViewlessEntitiesStillUpdate` | FR-3 |
| `OwnCharacter_RequestWalk_<Result>` (cada resultado; só `Sent` envia), `_TurnTowards_8Neighbours`, `_Doridori_Sequence`, `_Bangbang_Clockwise`, `_Sit_TogglesOnConfirmOnly`, `_DeadOnEntry_NoInput` | FR-1, FR-9, FR-13, FR-19 |
| `DevToolsTests.Commands_CallTheOwnCharacter` (`Tests/EditMode/World/DevToolsTests.cs`; atualizado pela D39, test-first: `/sit` envia `REQUEST_ACT` 2; após o eco de `UNIT_ACT` 2 para o id próprio, `/sit` de novo envia `REQUEST_ACT` 3; `/stand` dá a linha de comando desconhecido e não envia nada) | FR-13, FR-19 |
| `NetworkFlow_MapChange_LoadingMapThenInGame`, `_MapServerChange_Reconnects`, `ZoneManager_HeartbeatAnswered_RttFromSendTime` | FR-2, FR-15 |
| Testes de tamanho e de decodificação de pacote para todo pacote do §4.1 (regras do PLAN-0001) | FR-4 a FR-9, FR-15, FR-16, FR-19 |
| `CellPicker_PrtFild08Slope_4Turns_MinMaxTilt` (PlayMode, `NeedsData`: a célula selecionada é igual à célula cujos triângulos contêm o acerto do raio calculado de forma independente) | FR-11 |
| `WorldPresenter_ReadsOnly` (checksum do modelo inalterado por `Sync`), `_ZeroAllocationSteadyState` (PlayMode) | FR-3, FR-17 |

Verificações manuais em um Hercules local (evidência em `docs/specs/0010-world-session/evidence/`): entrada em prontera (FR-1); caminhada de 10 células com a visão de depuração e `@where` (FR-9, FR-14); cursor em prt_fild08 (FR-11); câmera após um warp (FR-12); shift + clique, comandos e sentar vistos de um segundo cliente (FR-13, FR-19); warp sul e, com dois servidores de mapa, uma troca de servidor (FR-15); uma poção largada (FR-16); a captura de profiler de 300 unidades (FR-17, por `@monster` e bots de desenvolvimento ou uma captura reproduzida); a caminhada de cinco minutos do §5 da spec.

## 7. Migração e compatibilidade

- **`DevAutoLoginDriver`**: sua ação `LoadingMap → Flow.MapLoaded()` é removida; o `WorldBootstrap` a chama depois que a cena carrega. Para execuções sem mundo (o `NetworkProbe`), uma flag serializada `completeMapLoadWithoutWorld` (padrão `false`, definida no objeto de cena do probe) mantém o comportamento antigo.
- **Heartbeat na entrada** (D6): um `HEARTBEAT_REQUEST` extra logo após `MAP_LOADED`. Os testes de keepalive da SPEC-0001 que contam heartbeats recebem o extra; o FR-14 da SPEC-0001 ("a cada 10 s") continua valendo para o intervalo.
- **Cena Bootstrap**: ganha o `WorldBootstrap`, o rig de câmera do PLAN-0009 e uma configuração de entrada sem EventSystem. O item do BACKLOG sobre `DevAutoLogin` ausente nos players de release também vale para os filhos de desenvolvimento do `WorldBootstrap`; não corrigido aqui.
- **Docs de pacote** passam de `documented` para `implemented`/`verified`; o `INDEX.md` é regenerado.
- `RoCamera.SnapToTarget` foi movido para o PLAN-0009 (D13, TASKS-0009 T6.5) em 2026-11-21; este plano apenas o chama.

## 8. Decisões

| # | Escolhido | Rejeitado | Por quê |
|---|---|---|---|
| D1 | Um `WorldModel` em C# puro (array de structs por slot, mapa id → slot) em que só o `WorldSession` escreve; as views o leem a cada frame por números de versão | Pacotes roteados para `MonoBehaviour`s de entidade; eventos por mudança | FR-3 da spec (roadmap do dono): um só dono, testável sem cena, sem tráfego de delegates por mudança; as versões fazem o custo de sincronização ser proporcional às mudanças. |
| D2 | O cliente calcula caminhos para toda unidade que anda com o mesmo A* do servidor, a partir das duas pontas do pacote | Interpolação em linha reta; pedir caminhos ao servidor | Os pacotes carregam só as pontas (como para o cliente original); uma linha reta corta paredes e se afasta da célula do servidor. |
| D3 | Portar `path_search` linha a linha (incluindo sua tabela de nós 32×32 e heap) e prová-lo com caminhos despejados por um plugin do Hercules que executa o código do próprio servidor | Um A* "limpo" com os mesmos custos; comparar com o roBrowser | Empates e a colisão da tabela de nós decidem os caminhos reais; só a função do próprio servidor é uma referência confiável, e um plugin a executa no mesmo map cache. |
| D4 | A célula do servidor muda no fim de um passo; a posição mostrada interpola | A célula muda no meio do passo | Combina com `unit_walk_toxy_timer`; o pedido de caminhada própria deve começar onde o caminho do servidor começa. |
| D5 | Cenas de mapa por um grupo Addressables `maps`, carregadas de forma aditiva ao lado do Bootstrap | Lista de cenas das build settings; uma cena por mapa carregada isoladamente | O projeto já entrega conteúdo por Addressables (PLAN-0008); o aditivo mantém vivos os objetos de rede e câmera entre trocas de mapa. |
| D6 | Um heartbeat logo após `MAP_LOADED`, depois a cada 10 s; menor RTT de 8 amostras; saltos para a frente, slew para trás 0.5 ms/ms | Só o heartbeat de 10 s; média das amostras | As caminhadas que chegam nos primeiros 10 s precisam de um relógio medido; a amostra menos atrasada é a mais precisa; o slewing mantém o tempo monotônico (FR-2). |
| D7 | Uma nova ordem de caminhada a até uma célula da posição mostrada começa dali; mais longe, encaixa | Sempre encaixar na origem do pacote; sempre andar até a origem primeiro | Evita saltos visíveis em reordenações normais sem esconder dessincronizações reais. |
| D8 | Monstros mortos ficam `DeadMonsterLingerMs` (5,000 ms) e depois são removidos; a view toca a morte uma vez e mantém | Remover quando a animação termina (o modelo dependeria da view); 1,500 ms (primeiro valor) | Mantém o modelo independente dos dados de animação. T0.3: o `remove()` de roBrowserLegacy `src/Renderer/Entity/Entity.js` dá a um não jogador morto `remove_delay` 5000, durante o qual ele some em fade linear (`EntityRender.js` `renderLayer`); o fade é da spec de efeitos. Candidato até o dono ver o cliente original (T9.1); uma configuração. |
| D9 | O **sentar** próprio muda o modelo só no eco do servidor (`UNIT_ACT`); os **giros** próprios são locais ao enviar (T0.2: `clif_parse_ChangeDir` envia `AREA_WOS`, sem eco, e nunca recusa) | Mudança local ao enviar para ambos; esperar um eco dos giros | Os outros veem o que o servidor aceitou; um sentar recusado continua em pé (FR-19). Um giro nunca é recusado, então o que é enviado é o que o servidor tem. |
| D10 | Seleção de célula nos triângulos do `MapData`, sem colliders | Raycast de física na malha do chão | A transitabilidade vive no `MapData`; sem configuração de física para as cenas de mapa; exato em rampas. |
| D11 | Outras unidades não jogadoras: **A\***, o easy path só quando o A\* não acha nenhum. T3.8, walk log de uma sessão real em prt_fild08 (2,763 caminhadas de monstros, 365 delas easy): o A\* reproduz 2,760 (99.89 %), todas menos 3 das easy, a no máximo 1 célula de diferença; "easy path primeiro" 2,722 (98.52 %), a no máximo 2 células de diferença; jogadores 273 de 273 | Easy path primeiro (o primeiro padrão); sempre A\* sem alternativa; mudar o servidor para que as perseguições usem A\* (flag de `walk_tobl`) ou para que os pacotes de movimento carreguem o caminho | Os pacotes não dizem qual algoritmo rodou. Em terreno aberto os dois concordam em uma perseguição; onde diferem os andarilhos são mais. Uma mudança de servidor está fora desta spec (o dono planeja mudanças de servidor depois, não objetivos da spec) e tornaria a regra desnecessária. |
| D12 | (T0.1) As views são feitas com `UnitView.Create(UnitLoader, Material, parent, name)`, então o presenter recebe um `UnitLoader`; o `AddressablesUnitAssetSource` não é construído diretamente mas pelo assíncrono `AddressablesUnitAssetSource.LoadAsync`, que recebe uma lista opcional de categorias extras do catálogo (itens no chão). O `WorldBootstrap` o inicia uma vez e o presenter é criado quando o mapa e a fonte estão ambos lá | Construtor com `IUnitAssetSource`; um segundo catálogo para os itens | Segue o código mesclado da SPEC-0009 (regra do §1); sua lista de categorias não tem itens no chão, e um catálogo basta. A sessão não espera o catálogo: o modelo roda sem views (FR-3) |
| D13 | (T0.1) `UnitView.Clear()` é adicionado ao componente da SPEC-0009: libera as partes, esquece a aparência e não mostra nada | Pôr uma view em pool como está; destruir e criar views | Uma view em pool mantém sua aparência antiga até a próxima ser carregada (`SetLook`), então uma view reutilizada mostraria a unidade anterior por um momento, e o pool manteria seus assets retidos |
| D14 | (T0.2) Após uma troca de mapa o personagem próprio olha para o norte (`WorldSettings.WarpKeepsDirection` falso, `player_warp_keep_direction` padrão do Hercules) | Manter a direção (§4.6 como escrito primeiro) | `pc_setpos` define `UNIT_DIR_NORTH`, e o pacote de movimento não tem direção: os outros veem norte |
| D15 | (T2.2) `NetworkFlow.MapLoadRequested`: um evento que significa "carregue `Context.Map`, depois chame `MapLoaded`", disparado após `AUTHENTICATION_ACCEPTED` e a cada troca de mapa (também uma que chega em `LoadingMap`) | O `WorldBootstrap` juntando `StateChanged(LoadingMap)` com `Zone.Authenticated` (§4.7) | Na primeira entrada o estado muda antes de o servidor aceitar, em uma troca de mapa depois; uma segunda troca durante o carregamento não muda estado algum. Um evento cobre os três |
| D16 | (T2.4) `completeMapLoadWithoutWorld` também fica ligado quando o player é iniciado como probe (`NetworkProbe.IsRequested`) | Defini-lo no objeto de cena do probe (§7) | O probe não tem objeto de cena: ele se cria em tempo de execução no Bootstrap, onde a flag deve estar desligada para uma execução normal |
| D17 | (T3.1) `Uninarok.World.Dev` é só de desenvolvimento por sua define constraint do asmdef (`UNITY_EDITOR || DEVELOPMENT_BUILD`), como a D21 do PLAN-0009 | `#if` em todo arquivo de desenvolvimento (§3) | Uma constraint exclui o assembly inteiro e evita o aviso `UAC0009` de `DEVELOPMENT_BUILD` no código |
| D18 | (T3.4) O plugin é uma pasta, `src/plugins/uninarok_pathdump/` (`.cpp` e `CMakeLists.txt`), e substitui ele mesmo as funções de interface que observa (`unit->walk_toxy_sub`); também pode dar direitos a uma conta de teste (`--uninarok-gm`) e registra a cada segundo o que cada jogador tem à vista | Um arquivo `.c` (§3); um post-hook do HPM (§4.4) | Este Hercules compila plugins como pastas C++, e seu plugin `HPMHooking` não é compilado; as views são o estado do servidor de que os testes de reprodução precisam (T0.5), e os personagens de desenvolvimento começam em um mapa sem cena |
| D19 | (T4.1) O presenter encontra entidades adicionadas e removidas por slot (`SlotLimit`, `IsUsed`, `Entity.Generation`, que muda sempre que um slot recebe outra entidade); `UpsertWalking` para 0x09FD e `RemoveItem` para 0x00A1 | Dois ring buffers de ids (`DrainAdded`, `DrainRemoved`, §4.5); `Upsert` e depois `Walk` | O presenter percorre os slots de qualquer forma; um ring estoura enquanto nada é desenhado (FR-3). `Upsert` poria uma unidade conhecida de volta na célula de onde a caminhada começa; um item saindo não é um vanish de unidade (sem motivo, sem anúncio) |
| D20 | (T6.2) O presenter vive tanto quanto o `WorldBootstrap` (seu mapa é uma propriedade) e recebe as configurações; a cena de mapa carregada se torna a cena ativa; o Bootstrap perde sua própria câmera e luz direcional | Um presenter por mapa (construtor do §4.9 com `MapData`); os objetos do Bootstrap ao lado do rig e do mapa | As views são mantidas em pool entre mapas (§5). Uma cena de mapa traz sua luz e configurações de ambiente, que só contam na cena ativa; uma segunda câmera e luz se somariam a elas |
| D21 | (T7.2) O cursor tem seu próprio shader pequeno, `Uninarok/CellCursor`: cores de vértice e um viés de profundidade de 0.4 unidade em direção à câmera, como a D7 do PLAN-0009; ele desenha antes das unidades e suas sombras | Só a elevação de 0.01 unidade (§4.11) | A malha do chão é dividida em 2 × 2 células e a célula sobre sua própria diagonal, então metade de uma célula inclinada ficava sob o chão (visto em prt_fild08, célula 158,198) |
| D22 | (T6.3) Um valor de arma ou escudo de 500 ou mais é passado como id de item, um menor como view id | O valor como ambos (nota da T0.2 no §4.1) | Visto ao vivo: o 1201 da Knife como view id é procurado só pela view e pelo sprite do próprio item, e ele não tem; por item o catálogo resolve tipo e kind. Views de arma terminam em 102, views de escudo em 4, os itens começam em 501 |
| D23 | (T0.5) O único `MAP_CHANGE` para o mesmíssimo mapa e célula da entrada que o Hercules envia após `AUTHENTICATION_ACCEPTED` (`pc_authok`, "login-without-aura glitch"; toda captura real o tem) é descartado pelo `ZoneManager`; não após uma troca de servidor de mapa, onde ele não é enviado | Carregar o mapa de novo (só a D15) | Nada se move no servidor. Chegando após `MAP_LOADED` ele esvaziaria o mundo, e o segundo `MAP_LOADED` não é respondido (`clif_parse_LoadEndAck` retorna quando o jogador está no mapa): o cliente não veria nada. Ele também perdia a direção da entrada e, em um mapa que carrega de imediato, o estado de morto |
| D24 | (T6.5) A view do personagem próprio é mantida, carregada e oculta, de um mapa ao seguinte (`WorldPresenter.ForgetOwn` ao fim da sessão) | Pô-la em pool como toda view (D13) | Visto ao vivo: o primeiro frame após o warp sul tinha a câmera no lugar e nenhum personagem, porque seus assets foram carregados de novo (FR-12) |
| D25 | (T6.6) A ida a um segundo servidor de mapa é verificada apenas pela conexão simulada | Dois servidores de mapa na máquina local, como diz a T6.6 | Este Hercules tem um servidor de mapa: seu char-server guarda um único `mmo_map_server` e nada chama `clif->changemapserver`, então o pacote nunca é enviado. O dono aceitou o teste simulado por ora (2026-11-22, FR-15): a ida **não** foi executada com dois servidores de mapa reais |
| D26 | (T8.2) O `WorldDebugView` escreve seu texto em um overlay uGUI, atualizado quatro vezes por segundo | IMGUI (`OnGUI`) | Visto ao vivo: o IMGUI alocava 2.7 KB por frame e não podia ser lido sobre o mapa |
| D27 | (T6.3) O estilo de cabelo do servidor é o id do cliente, não o número do arquivo da cabeça: o `EntityLookMapping` mapeia os ids 0 a 12 por sexo com a tabela do cliente (`HairIndexTable` do roBrowserLegacy); os demais, e os de um doram, são o número do arquivo (o 0 de um doram é 1) | Estilo = número do arquivo, como o catálogo é indexado (SPEC-0008 FR-3) | Visto pelo dono: um personagem com estilo 0 não tinha cabeça. A tabela vem só do roBrowser, então os ids 1 a 12 devem ser comparados com o cliente original (T9.1) |
| D28 | (T5.4, T0.4) Um segundo shift + clique no lado da cabeça gira o corpo para lá (FR-13 como alterado) | Só a cabeça, em qualquer número de cliques | O dono comparou com o cliente original |
| D29 | (T8.3) O cursor de célula é o `grid.tga` do cliente só em células transitáveis, tingido 50,240,160 a 0.6 (`GridSelector` do roBrowserLegacy; o arquivo é branco); o `sprite/cursors` é convertido com o importador como está e referenciado pela cena Bootstrap | Cores de vértice dizendo se uma caminhada é possível (primeira versão); desenhar o cursor em um canvas | O dono comparou com o cliente original (FR-11 como alterado). Um cursor de hardware não fica um frame atrás do mouse |
| D30 | (T8.4) No editor, um player do Multiplayer Play Mode com a tag `login:<account>` entra como essa conta com a senha guardada | Uma conta de `EditorPrefs` para todo player; uma segunda janela de credenciais | Dois clientes em um editor para a T9.1. `CurrentPlayer` está no módulo multiplayer da engine, então nenhum pacote é necessário para compilar |
| D31 | (T5.4, T0.4) Shift + clique a dois ou três passos do corpo gira a cabeça para a célula e o corpo um passo antes dela; só a direção oposta (quatro passos) gira ambos (FR-13 como alterado) | O corpo até a célula e a cabeça reta (primeira regra) | O dono comparou com o cliente original: corpo sul, um clique no leste dá o corpo sudeste e a cabeça leste; corpo oeste, cabeça sudoeste, um clique no leste dá ambos leste |
| D32 | (T5.4, T0.4) `/doridori` é um giro de cabeça a cada comando, esquerda e direita alternando, e a cabeça fica; ele segue do próprio estado da cabeça, então nada é mantido entre comandos (`Tick` e `DoridoriStepMs` foram removidos) | Os três passos espaçados 200 ms para um comando (primeira regra); Straight → Left → Right → Straight, um a cada comando (segunda) | O dono comparou com o cliente original, duas vezes |
| D33 | (T6.1) Uma importação que converte um mapa (ou o encontra atual) registra as cenas de mapa quando termina; uma execução em outras pastas (testes) não | Só o item de menu (primeira versão); um `AssetPostprocessor` (a arquitetura de importação os proíbe, SPEC-0002) | O dono importou int_land e o cliente não o encontrou: o segundo passo não era conhecido. `SaveAssets` já roda ali; a varredura é uma vez por execução, não por mapa |
| D34 | (T8.3) Um cursor que cabe em 32 x 32 é desenhado em um quadrado desse tamanho e é um cursor de hardware; um maior ("não pode andar" é 43 x 43) é um cursor de software em seu próprio tamanho. A ação 0 toca à metade da velocidade do ACT (100 ms por frame), a ação 13 à do ACT (100 ms) **Substituída em 2026-12-13 pela D15 da 0021:** todo cursor é de hardware, reduzido na mesma proporção. | O tamanho próprio dos frames como cursor de hardware (primeira versão); um cursor de software para ambos | O dono viu o cursor esticado para os lados e pelo menos duas vezes rápido demais. Medido: o Unity faz todo cursor de hardware 32 x 32 (uma textura 22 x 31, uma 32 x 32 e uma 64 x 64 dão todas um cursor Windows 32 x 32), então o nosso de 22 x 32 era 1.45 vez largo demais. As velocidades são as do roBrowserLegacy (`CursorManager`, `delayMult` 2 e 1) |
| D35 | (T8.5) `/drop` nomeia o item por id: uma lista só de desenvolvimento do inventário é mantida a partir de quatro pacotes | Nomear o slot do servidor; só os itens recebidos desde que o cliente iniciou | O dono precisa de itens largados antes de o combate existir, como se arrastados do inventário. Os pacotes são também os da spec de inventário; a lista é descartada com ele |
| D36 | (T3.6, T7.3) O que o cliente e o servidor diferem em uma nova ordem de caminhada é absorvido em 500 ms, a partir de onde a unidade seria mostrada então; um botão segurado não pede de novo a célula para a qual anda | Do lugar mostrado até a próxima célula dentro do primeiro passo (primeira versão da D7) | O dono sentiu cada pedido repetido como um tranco. Medido no servidor local: a cada nova ordem o servidor inicia a caminhada 25 a 57 ms depois que o cliente tem a unidade naquela célula (seus timers rodam até 50 ms atrasados, `TIMER_MIN_INTERVAL`, e cada passo soma o seu), então o primeiro passo era andado a 0.6 a 0.85 da velocidade após um frame a 0.0 a 0.4; agora 0.84 a 1.11 em todo frame da mesma caminhada |
| D37 | (T6.4) Um item largado (`ITEM_FALL_ENTRY`) começa 1.95 célula acima do chão, sobe a 3.2 células/s e cai a 37.5 células/s² (ponto mais alto 2.09 células em 0.085 s, no chão em 0.42 s), no relógio do servidor; um que já estava ali (`ITEM_ENTRY`) não. Sua sombra é `UnitShadow` (pública desde então) a 0.4 e fica no chão. Tudo em `WorldSettings`. **Uma animação para um drop de jogador e de monstro** | O item de imediato no chão (primeira versão); a queda de 5 células a velocidade constante do roBrowserLegacy e sua sombra de 0.25 (segunda versão); duas animações | Medido quadro a quadro nos vídeos do dono do cliente original (1920 x 1080, 60 fps, visão padrão: uma célula tem 51 pixels, como a nossa). Dois drops do inventário: 64 a 66 px acima do chão quando visto pela primeira vez, 69.1 e 69.3 px no ponto mais alto (0.07 a 0.09 s depois), no chão após 0.40 a 0.42 s, gravidade 1,237 e 1,269 px/s². A erva verde de um monstro: ponto mais alto 71 px, no chão 0.35 s depois disso; seu início está atrás do número de dano, mas a parte que aparece também sobe (`evidence/t6.4-original-drop-monster-start.png`, primeiros frames da segunda fileira). O servidor envia o mesmo pacote para ambos e nada que os distinga. A sombra tem 21 px de largura, a de um jogador 52 px (a nossa em escala 1: 51) |
| D38 | (T8.6) A linha de comando de desenvolvimento envia as linhas `@` e `#` como `GLOBAL_CHAT` e mostra `OWN_MESSAGE`; sua própria linha devolvida significa que o servidor tomou o comando como chat | Só comandos do cliente original | O dono precisa de itens para largar. O chat em si fica de fora (não objetivo). O texto é ASCII até a spec de chat |
| D39 | (Revisão da spec 2026-11-30, FR-19) `/sit` chama `OwnCharacter.ToggleSit`, o método que o Insert já chama (`OwnInput`); o comando `/stand` é removido. Sem mudança em `OwnCharacter`: `ToggleSit` já escolhe `Stand()` ou `Sit()` pelo estado do modelo, e `Sit()` mantém o cancelamento de combate | `/sit` → `Sit()` e `/stand` → `Stand()` (primeira versão, T8.1); um novo toggle em `DevCommandLine` lendo o estado ele mesmo; manter `/stand` como alias | O dono comparou com o cliente original: `/sit` alterna e `/stand` não existe. Um toggle para tecla e comando evita que divirjam; a verificação de estado e o cancelamento ficam em `OwnCharacter` |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| Um layout de pacote difere em 20220406 dos docs (precedente do BACKLOG) | A T0.2 confere cada pacote em `packets_struct.h`/`clif.cpp` e em uma captura real antes de qualquer handler ser escrito |
| Os mapas de células do cliente e do servidor diferem em um mapa | Os testes usam os três mapas com caches reconstruídos; item do BACKLOG para o resto |
| Monstros andam com um caminho que o servidor achou de outro jeito (easy path nas perseguições, confirmado em `mob.cpp`; corte da perseguição) | O destino do pacote já inclui o corte; regra da D11, medida com o walk log na T3.8; uma divergência é limitada (mesmas pontas) e corrigida pelo próximo pacote de parada ou movimento. Removê-la de vez exige uma mudança de servidor (D11, alternativa rejeitada) |
| O erro do relógio faz as caminhadas começarem tarde | Sincronização na entrada (D6); testes do FR-2; a visão de depuração mostra a ida e volta |
| O plugin não pode ser compilado na configuração Windows do dono | Alternativa: um programa de console compilando `path.cpp` com um `map_data` de stub lido do mesmo `.mcache`; mesmo formato de saída |
| Manias conhecidas de posição do lado do servidor: a tabela de nós do A* (32×32) aborta alguns caminhos válidos (FIXME em `path.cpp`); uma mudança de velocidade no meio da caminhada é reenviada como uma entrada completa de unidade andando (`clif_move`); o knock-back é uma parada mais um deslize (`clif_blown`); a célula do servidor fica atrás da posição mostrada por até um passo (D4) | O port reproduz o aborto (o cliente recusa os mesmos cliques que o servidor recusaria); entradas para um id conhecido atualizam no lugar (FR-4); parada e deslize são o FR-7; verificações de alcance contra a célula do servidor são assunto da spec de combate |
| Os contratos de exibição da 0009 mudam durante sua implementação | §1: seguir o código, registrar em Decisions |
| Os números de tipo de aparência do 0x01D7 diferem do doc | A T0.2 lê `enum look` e escreve a tabela |

## 10. Rastreabilidade

| FR | Seções do plano | Testes / evidência |
|---|---|---|
| FR-1 | 4.1, 4.6, 4.7 | `OwnCharacter_DeadOnEntry_NoInput`; entrada manual em prontera; teste do aviso de cena ausente (PlayMode) |
| FR-2 | 4.2, 4.8 | `ServerClock_*`, `ZoneManager_HeartbeatAnswered_*` |
| FR-3 | 2, 4.5, 4.9 | `WorldSession_Replay_*`, `_ViewlessEntitiesStillUpdate`, `WorldPresenter_ReadsOnly` |
| FR-4 | 4.1, 4.5, 4.6 | `WorldModel_MidWalkEntryAppearsOnPath`, `_UpsertTwice_OneEntity` |
| FR-5 | 4.5, 4.9 | `WorldModel_Vanish_*` |
| FR-6 | 4.3, 4.5, 4.9 | `WalkTiming_*`, `WorldModel_Walk_*`, teste de reprodução |
| FR-7 | 4.5 | `WorldModel_Stop_*`, `_Slide_*` |
| FR-8 | 4.1, 4.5, 4.9 | `WorldModel_SetLook_*`, `_Turn`, `_SitStand` |
| FR-9 | 4.4, 4.6, 4.11 | `OwnCharacter_RequestWalk_*`; caminhada manual de 10 células |
| FR-10 | 4.4 | `HerculesPathfinder_MatchesServer_*`, `HerculesPathfinder_*` |
| FR-11 | 4.11 | `CellPicker_PrtFild08Slope_*`; verificação manual do cursor |
| FR-12 | 4.7, 4.10 | verificação manual da câmera após um warp |
| FR-13 | 4.6, 4.11, 4.12 | `OwnCharacter_TurnTowards_*`, `_Doridori_*`, `_Bangbang_*`; verificação com segundo cliente |
| FR-14 | 4.12 | manual; o build de release não contém nenhum tipo `Uninarok.World.Dev` |
| FR-15 | 4.6, 4.7, 4.8 | `NetworkFlow_MapChange_*`, `_MapServerChange_*`; warp manual |
| FR-16 | 4.1, 4.5, 4.9 | testes de pacote de item; drop manual |
| FR-17 | 4.4, 4.5, 4.9 | testes `_ZeroAllocation*`; captura de profiler com 300 unidades |
| FR-18 | 1, 3, 6 | a suíte EditMode e o teste de reprodução |
| FR-19 | 4.1, 4.6, 4.11, 4.12, D39 | `OwnCharacter_Sit_TogglesOnConfirmOnly`, `DevToolsTests.Commands_CallTheOwnCharacter` (`/sit` alterna, sem `/stand`); verificação com segundo cliente |
| FR-20 | 4.6, 4.12 | `Drop_SendsTheSlotTheServerNamed`, testes de decodificação de pacote; verificação ao vivo |
