# PLAN-0011: Combate

| | |
|---|---|
| **Implementa** | [spec.md](spec.md) (SPEC-0011, aprovada em 2026-11-22; revisão aprovada em 2026-11-23: FR-4 alterado, FR-15 adicionado) |
| **Status** | Implemented (2026-11-23, T9.6; aprovado pelo dono; dono, 2026-11-23: revisão para FR-4 e FR-15: §2 diagrama, §3, §4.6, §4.7, §6.1, §7, §8 D18 e D20 a D27, §9, §10; versão anterior aprovada pelo dono em 2026-11-22) |
| **Público** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define o **como**. Os IDs de requisito (`FR-n`) referem-se a `spec.md`. Pacotes e fluxo estão no [PLAN-0001](../0001-networking-core/plan.md) (regras de pacote normativas em [Packet-Implementation.md](../0001-networking-core/Packets/Packet-Implementation.md)); animações e exibição de unidades no [PLAN-0009](../0009-unit-display/plan.md); o modelo de mundo, o relógio do servidor, o personagem próprio, a seleção (picking) e o presenter no [PLAN-0010](../0010-world-session/plan.md). Este plano acrescenta quatro coisas a eles: **o estado de combate no modelo de mundo**, **as regras de combate do personagem próprio**, **uma timeline que transforma cada golpe em movimentos, números e projéteis**, e **o que desenha tudo isso**.

## 1. Restrições e premissas

- **Parte da SPEC-0010** (mesclada em `main`, `97162719d`). Onde este plano e o código mesclado divergem em uma assinatura, o código vence e a diferença vai em Decisões (como no PLAN-0010 §1).
- **Nenhuma biblioteca de terceiros nova.** O UI Toolkit (`com.unity.modules.uielements`) já está no manifesto.
- **Núcleo puro, componentes finos** (PLAN-0010 D1): alcance, aproximação, timeline, movimento dos números, escolha de projétil e as regras de reinício são C# puro, sem cena. Os componentes leem e desenham.
- **Dois tempos.** O modelo guarda o que o servidor disse, quando disse. A timeline guarda o que é *mostrado*, que vem depois (o momento do acerto é posterior ao pacote do golpe). Nada no modelo espera pela exibição (D2).
- **Fatos do Hercules** (`Hercules-2026.09/src/map`, lido em 2026-11-22) além dos da spec §6:

| # | Fato | Onde | Efeito aqui |
|---|---|---|---|
| H1 | Um ataque também precisa de **linha de visão**: `path_search_long(…, CELL_CHKWALL)` da célula do atacante até a do alvo. Quando falha, o servidor descarta o ataque e **não envia nada** | `unit_attack_timer_sub`, `battle_check_range` | A regra de alcance do cliente a inclui (§4.4); um ataque contínuo que fica em silêncio é pedido de novo (§4.5) |
| H2 | `CELL_CHKWALL` = nem caminhável nem atirável; um penhasco (tipo 5) não bloqueia | `map_getcellp`, `map_gat2cell` | `IWalkGrid.BlocksSight` (§4.4) |
| H3 | O alcance é testado em células inteiras: `(int)(sqrt(dx² + dy²) − 0.0625) ≤ range`, `range + 1` enquanto o alvo anda ou para um pedido que o servidor manteve enquanto o jogador andava (`step_attack`); alvos a mais de 14 células de distância (quadrado) são recusados | `path.cpp` `distance_client`, `battle_check_range` | §4.4 |
| H4 | Um pedido enquanto o jogador anda e fora de `range − 1` é mantido e executado no próximo passo completo, e então testado com `range + 1`. Um pedido de andar apaga um mantido | `unit_attack`, `unit_steptimer`, `unit_walk_toxy` | O cliente pode pedir assim que sua própria célula do servidor estiver no alcance, também enquanto anda, e não envia andar depois do pedido (§4.5) |
| H5 | Um pedido de andar durante o atraso de andar após um golpe (`attack_walk_delay`: o `amotion` do atacante) é **mantido pelo servidor** e executado quando o atraso termina (até 2 s); todo andar aceito interrompe o ataque | `unit_walk_toxy` (flag 4), `unit_stop_attack` | O cliente envia o andar imediatamente e não guarda nada em buffer (§4.5) |
| H6 | Um ataque contínuo termina em silêncio quando: sem linha de visão, peso ≥ 90 %, montado em warg, um status que proíbe atacar. Sem flechas o servidor responde `ZC_ACTION_FAILURE` `0x013B` (tipo 0) | `unit_attack`, `pc_can_attack`, `battle_check_arrows`, `clif_arrow_fail` | Watchdog com limite (§4.5); `0x013B` termina o ataque |
| H7 | Um ataque envia `UNIT_STOP_MOVE` para o jogador primeiro (`clif_fixpos`) quando foi pedido (não nas repetições) | `unit_attack_timer_sub` | Já tratado (SPEC-0010 FR-7); não pode terminar um movimento (§4.6) |
| H8 | O dano é aplicado `amotion` depois do golpe; para atacantes que não são jogadores o `amotion` é limitado a **1.000 ms** ali (uma constante no código), enquanto o pacote carrega o valor sem limite. 268 dos 1.759 monstros de `db/re/mob_db.conf` têm movimento de ataque acima disso (no máximo 2.000 pelo limite do servidor). Nenhum pacote diz quando o dano é aplicado: `DAMAGE` é enviado uma vez, no início do golpe; depois dele só chega o novo HP | `battle_delay_damage`, `mob_db` | Mostrado pelo valor do pacote, não pelo limite (D3); uma morte que chega antes espera (§4.6) |
| H9 | O aviso de morte de um monstro (`UNIT_VANISH` 1) é enviado **250 ms depois** de o dano ter sido aplicado; o de um jogador, imediatamente. Um monstro que parece uma classe de jogador também morre imediatamente, e some (motivo 0) 3 s depois | `mob_dead` (`clearunit_delayed(…, tick + 250)`), `pc_dead` | O movimento de dano de um monstro tem cerca de 250 ms antes de sua morte (§4.6, FR-9) |
| H10 | Cada dano ou cura de um monstro abaixo do HP cheio reenvia `0x09FD` com `maxHP`, `HP`, o golpe mortal com HP 0. Com HP cheio nada é enviado (um monstro curado até o máximo **não** é informado) | `mob_damage`, `mob_heal`, `clif_show_monster_hp_bar` | `HP` é tomado dos três pacotes de entrada (§4.2); limite em §9 |
| H11 | Dano em si mesmo (veneno e outros) é um pacote de dano com origem = alvo, ambos os tempos 0 e frequentemente `count` 0; `@heal` envia dano negativo do mesmo modo; um golpe absorvido é −1 | chamadores de `clif->damage` | Regras do §4.6 para `attackMT` 0, `count` 0 e dano negativo |
| H12 | O reinício responde `CZ_RESTART` 0 com uma troca de mapa; com `ZC_RESURRECTION` quando o warp falha | `pc_respawn` | §4.11 |
| H13 | `0x00B1` nunca é enviado neste PACKETVER: EXP e zeny usam `0x0ACB` | `clif_updatestatus` | Não implementado (§4.1) |

- **Dados do cliente** (GRF extraído, verificado em 2026-11-22): `sprite/이팩트/숫자` (dígitos de 0 a 9 e dois sufixos, 6 × 11 a 13 × 13 px) e `sprite/이팩트/msg` (0 miss, 1 guard, 2 critical, 3 fundo de critical, 4 fundo de lucky, 5 lucky; significados do roBrowserLegacy) estão lá e **já importados** (categoria de efeito); `sprite/npc/skel_archer_arrow` (um quadro, 8 × 61) está lá e ainda não foi importado; `sprite/cursors` ação 5 é o cursor de ataque (lead). **As texturas de janela do prompt de reinício (`esc_*.bmp`) não estão nos dados extraídos** e os textos de seus rótulos não foram encontrados neles (T0.4 pergunta ao dono).
- **roBrowserLegacy** (lido em 2026-11-22: `Entity.js` `onEntityAction`, `Damage.js`, `EntityLife.js`, `WeaponAction.js`, `EquipmentRules.js`, `ArrowFlight.js`, `AttackEffectTable.js`, `Escape.html`) fornece os primeiros valores do §4.6 ao §4.9. São **leads**: cada um é uma configuração ou uma linha de tabela, marcado *(lead)*, e substituído pelo que a filmagem do cliente original mostrar (T0.3). Uma correção é uma mudança de configuração mais uma nota em Decisões, não um redesenho.
- **Verificações da Fase 0** ([tasks.md](tasks.md)): **T0.1** pacotes do §4.1 contra `packets_struct.h`, `clif.cpp` e capturas; **T0.2** a nova saída do plugin (as lutas são gravadas em T1.5, quando os pacotes existirem); **T0.3** medições na filmagem do cliente original feita pelo dono (lista de tomadas no §6.3); **T0.4** prompt de reinício: rótulos, imagens e layout do cliente original. T0.3 e T0.4 dependem do dono e não bloqueiam as fases de código; a fase de evidências não fecha sem elas.

## 2. Arquitetura

Satisfaz FR-1 a FR-14.

```mermaid
flowchart LR
    Packets["pacotes"] --> Session["WorldSession"]
    Session --> Model["WorldModel (Entity: + Hp, MaxHp, TargetId, LastBlow)"]
    Session --> Status["OwnStatus (HP, SP, níveis, EXP, alcance)"]
    Session --> Timeline["CombatTimeline: acertos pendentes → movimentos de unidade, números, projéteis"]
    Tables["AttackMotions, ProjectileRules (tabelas puras)"] --> Timeline
    Session -- "event BlowReceived(in Blow)" --> Hud["HUD de dev"]
    Presenter["WorldPresenter"] -. "lê" .-> Model
    Presenter -. "lê (movimentos)" .-> Timeline
    Overlay["CombatOverlay"] -. "lê (barras)" .-> Status
    Hud -. "lê" .-> Status
    Overlay -. "lê (números, projéteis)" .-> Timeline
    subgraph Input["entrada"]
        OwnInput["OwnInput"] --> Picker["UnitPicker"] --> Combat["OwnCombat (idle / approaching / attacking / fetching)"]
        PromptView["RestartPromptView"] --> Prompt["RestartPrompt (puro)"]
    end
    Combat --> Out1["REQUEST_ACT, STOP_ATTACK, PICKUP_ITEM, REQUEST_MOVE"]
    Prompt --> Out2["RESTART"]
```

Por quadro, em `WorldBootstrap.LateUpdate` (ordem 10, como antes): `WorldModel.Advance(now)` → **`OwnCombat.Tick(now)`** → **`CombatTimeline.Advance(now)`** → `RestartPrompt.Update()` → `WorldPresenter.Sync` (animação base, ou o movimento da timeline quando um está tocando). Depois da câmera (`RoCamera` 50, brain 100) e das unidades (900): **`CombatOverlay` (950)** escreve as malhas de números e barras e posiciona os projéteis com a câmera final.

## 3. Assemblies e organização de arquivos

Satisfaz FR-13 (posicionamento) e a regra de somente-dev.

| Assembly | Caminho | Conteúdo |
|---|---|---|
| `Uninarok.Networking` (alterado) | `Assets/Scripts/Networking/Runtime/Packets/` | pacotes novos (§4.1), `PacketIds` |
| `Uninarok.World` (alterado) | `Assets/Scripts/World/Combat/` | `Blow`, `BlowKind`, `OwnStatus`, `AttackRange`, `OwnCombat`, `CombatTimeline`, `UnitMotion`, `DamageNumber`, `NumberMotion`, `Projectile`, `ProjectileRules`, `AttackMotions`, `IWeaponTypes`, `RestartPrompt`, `CombatSettings` |
| | `Assets/Scripts/World/` | `Entity`, `WorldModel`, `WorldSession`, `OwnCharacter`, `WalkGrid`, `HerculesPathfinder` (adições) |
| `Uninarok.Units` (alterado) | `Assets/Scripts/Units/` | `UnitClock.FitMs`, `UnitView.PlayFor`, `UnitView.PickRect`, tipos de arma em `CompositionTables`; `Rules/JobFamilies.cs`: a tabela de famílias de job do FR-15 (`RowJobOf`, §4.7, D20), o lugar que o PLAN-0009 §4.11 e R16 reservam para ela |
| `Uninarok.World.View` (alterado) | `Assets/Scripts/World/View/Combat/` | `UnitPicker`, `CombatOverlay`, `QuadMesh`, `DamageNumberMesh`, `UnitBarMesh`, `ProjectileView`, `CatalogWeaponTypes`; `OwnInput`, `MouseCursor`, `GroundItemView`, `WorldPresenter`, `WorldBootstrap` (adições) |
| `Uninarok.World.UI` (novo) | `Assets/Scripts/World/UI/` | `RestartPromptView` (UI Toolkit). Referencia `Uninarok.World`, `Uninarok.World.View`, `Unity.InputSystem` |
| `Uninarok.World.Dev` (alterado) | `Assets/Scripts/World/Dev/` | `CombatDebugView`, `/noctrl` em `DevCommandLine` |
| RoImport (alterado) | `Assets/Editor/RoImport/Core/Catalog/Composition/` | tipos de arma nas tabelas de composição (§4.7) |
| Plugin do Hercules (alterado, ferramenta de dev) | `Hercules-2026.09/src/plugins/uninarok_pathdump/` | HP nas linhas de visão e uma linha de status do jogador (§6.2) |
| Testes | `Assets/Tests/EditMode/World/Combat/`, `EditMode/Networking/`, `EditMode/Units/`, `PlayMode/World/` | §6 |

Dados: `Assets/Settings/World/CombatSettings.asset` (todo valor do §4.5 ao §4.9, as referências de sprite: dígitos, mensagens, flecha); `Assets/UI/RestartPrompt.uxml`, `.uss`, `Assets/UI/GamePanelSettings.asset` (e o tema de que precisa); `Assets/Shaders/World/Overlay.shader` (§4.8); `docs/specs/0011-combat/combat-reference.md` (normativo para valores de exibição: uma linha por valor, com fonte e evidência; atualizado no mesmo commit que `CombatSettings`); `docs/specs/0011-combat/fixtures/` e `evidence/`.

## 4. Contratos dos componentes

### 4.1 Pacotes

Satisfaz FR-1, FR-2, FR-3, FR-5, FR-8, FR-9, FR-10, FR-11, FR-12.

Tamanhos da tabela de comprimentos do Hercules para 20220406. "Visto": quantas vezes nas capturas da SPEC-0010 (`fixtures/world-*.bin`, contadas em 2026-11-22). Cada um é verificado em T0.1 antes de sua struct ser escrita; a documentação muda no mesmo commit.

| Dir | ID | Struct | Tamanho | Quente | Doc | Layout após o ID, notas | Visto |
|---|---|---|---:|---|---|---|---|
| in | `0x08C8` | `DAMAGE` | 34 | sim | existe | source `uint`, target `uint`, tick `uint`, attackMT `int`, attackedMT `int`, damage `int`, isSpDamage `byte`, count `short`, type `byte`, leftDamage `int` (`packet_damage`) | 119 |
| in | `0x008A` | `UNIT_ACT` (alterado) | 29 | morno | existe | acrescenta `TargetId` `uint` em 6, **válido só para a ação 1** (`clif_takeitem`; não inicializado para 2 e 3) | não |
| in | `0x0139` | `ATTACK_TOO_FAR` | 16 | morno | novo | target `uint`, x, y do alvo, x, y próprios `short`, range `short` (`PACKET_ZC_ATTACK_FAILURE_FOR_DISTANCE`) | não |
| in | `0x013A` | `ATTACK_RANGE` | 4 | frio | novo | range `short` | 6 |
| in | `0x013B` | `ACTION_FAILURE` | 4 | frio | novo | type `ushort`: 0 sem munição (H6) | não |
| in | `0x00B0` | `PARAMETER_CHANGE` | 8 | morno | existe | variáveis lidas: 0 velocidade (SPEC-0010), 5 HP, 6 HP máximo, 7 SP, 8 SP máximo, 11 nível base, 55 nível de job | 72 |
| in | `0x0ACB` | `LONG_PARAMETER_CHANGE` | 12 | morno | novo | var `ushort`, value `long`: 1 EXP base, 2 EXP de job, 22 próximo base, 23 próximo job; 20 zeny ignorado | 28 |
| in | `0x0ACC` | `EXP_GAIN` | 18 | morno | novo | id `uint`, amount `long`, var `ushort` (1 base, 2 job), quest `ushort` | 16 |
| in | `0x0148` | `RESURRECTION` | 8 | frio | novo | id `uint`, type `ushort` (sempre 0) | não |
| in | `0x09FD`, `0x09FE`, `0x09FF` | entradas de unidade | – | sim | existem | `MaxHp`, `Hp` já decodificados; −1 = não mostrado | 7 com HP |
| in | `0x0B41` | `ITEM_PICKUP_ACK` | 70 | morno | existe | `Result` ≠ 0 é uma falha; a tabela de resultados vai em sua doc (T0.1) | 1 |
| in | `0x0080`, `0x00A1` | vanish, item sumiu | 7, 6 | sim | existem | inalterados | 422, 69 |
| out | `0x0437` | `REQUEST_ACT` | 7 | morno | existe | constantes novas `Attack` 0, `AttackRepeat` 7 | – |
| out | `0x0118` | `STOP_ATTACK` | 2 | morno | novo | sem payload (`clif_parse_StopAttack`) | – |
| out | `0x0362` | `PICKUP_ITEM` | 6 | morno | existe | id de objeto do item `uint` | – |
| out | `0x00B2` | `RESTART` | 3 | frio | existe | type `byte`: 0 ponto de save (1 nunca é enviado) | – |

`UNIT_HP` (`0x0977`) ganha uma nota em sua doc: nunca enviado neste PACKETVER (H10). `0x00B1` não é implementado (H13).

**Resultados de T0.1** (2026-11-22). Fontes: comprimentos de `src/common/packets/packets2022_len_main.h`; os IDs de cliente para servidor do bloco `PACKETVER == 20220406` de `src/map/packets_shuffle_main.h` (`PACKETVER_RE` e `PACKETVER_ZERO` estão desligados em `mmo.h`); layouts de `packets_struct.h` ou do emissor em `clif.cpp`; amostras: os três `world-*.bin` da SPEC-0010 percorridos pacote a pacote com essa tabela de comprimentos, os três até seu último byte.

| ID | Tamanho (tabela) | Fonte do layout | Layout | Captura | Resultado |
|---|---:|---|---|---|---|
| `0x08C8` | 34 | `packet_damage` (`PACKETVER` ≥ 20131223: `is_sp_damaged` presente; ≥ 20071113: danos `int32`), `clif_damage` | como no §4.1 | 119 em prt_fild08: 118 tipo 0 e um tipo 11, todos no personagem próprio, `attackMT` 912, `attackedMT` 0, damage 0, count 1 | ok |
| `0x008A` | 29 | `clif_takeitem`: id em 2, id do item em 6, ação em 26 = 1; `clif_sitting`, `clif_standing` escrevem só id e ação em um buffer não inicializado | como no §4.1 | nenhuma | ok |
| `0x0139` | 16 | `PACKET_ZC_ATTACK_FAILURE_FOR_DISTANCE` | como no §4.1 | nenhuma | ok |
| `0x013A` | 4 | `PACKET_ZC_ATTACK_RANGE` | como no §4.1 | 6, range 1 (mãos nuas) | ok |
| `0x013B` | 4 | `clif_arrow_fail`: type `uint16` em 2 | como no §4.1 | nenhuma | ok |
| `0x00B0` | 8 | `PACKET_ZC_PAR_CHANGE`, `clif_updatestatus` | vars 0, 5, 6, 7, 8, 11, 55 como no §4.1; o HP de um jogador morto é `get_restart_hp` (spec FR-1) | 72; vars 5 a 8 vistas | ok |
| `0x00B1` | 8 | `clif_updatestatus` o usa para zeny e EXP somente no `#else` de `PACKETVER_MAIN_NUM >= 20170906` | não enviado | nenhuma | ok (H13) |
| `0x0ACB` | 12 | `PACKET_ZC_LONGLONGPAR_CHANGE`; vars 1, 2, 20, 22, 23 | como no §4.1 | 28; vars 1, 2, 22, 23 com valores 0 a 8, 350 e 10 | ok |
| `0x0ACC` | 18 | `clif_displayexp`: id em 2, amount `int64` em 6, var em 14, quest em 16 | como no §4.1 | 16, amount 1, vars 1 e 2, quest 0 | ok |
| `0x0148` | 8 | `clif_resurrection`: id em 2, type 0 em 6 | como no §4.1 | nenhuma | ok |
| `0x09FD`, `0x09FE`, `0x09FF` | variável | SPEC-0010 | inalterados | 186, 35, 184 | ok |
| `0x0B41` | 70 | `PACKET_ZC_ITEM_PICKUP_ACK`: `result` em 33 | códigos de resultado abaixo | 1: poção vermelha (501) × 5, resultado 0 | divergiu da spec §6, agora corrigido (D13) |
| `0x0080`, `0x00A1` | 7, 6 | SPEC-0010 | inalterados | 422, 69 | ok |
| `0x0437` out | 7 | `clif_parse_ActionRequest`, shuffle `packet(0x0437, pActionRequest, 2, 6)`: alvo em 2, ação em 6; ações 0 ataque, 1 pegar, 2 sentar, 3 levantar, 7 contínuo | como no §4.1 | – | ok |
| `0x0118` out | 2 | `clif_parse_StopAttack` | sem payload | – | ok |
| `0x0362` out | 6 | shuffle `packet(0x0362, pTakeItem, 2)` | id de objeto do item em 2 | – | ok |
| `0x00B2` out | 3 | `clif_parse_Restart`: type em 2, 0 respawn, 1 seleção de personagem | como no §4.1 | – | ok |

Resultados de pegar item (`ITEM_PICKUP_ACK.Result`, `clif_additem`): **0** sucesso; em falha o pacote é todo zero exceto `Index` 2 e `result`. **6** vindo de `clif_parse_TakeItem` para toda recusa antes de o item ser entregue: morto, item sumiu ou em outro mapa, escondido e estados semelhantes, não pode agir, longe demais (`check_distance_bl` 2), permissão, loot reservado para outro. De `pc_additem` até `party_share_loot`: **1** item ou quantidade inválidos, **2** excesso de peso, **4** nenhum slot livre no inventário, **5** quantidade máxima, **7** limite de pilha (também itens vinculados).

### 4.2 Modelo: `Entity`, `WorldModel`, `OwnStatus`, `Blow`

Satisfaz FR-1, FR-4 (orientação), FR-7 (valores), FR-9, FR-12.

```csharp
public enum BlowKind : byte { Normal, Critical, LuckyDodge, MultiHit }       // um miss é um golpe sem dano

public readonly struct Blow
{
    public readonly uint AttackerId, TargetId, At;       // At: ServerClock.Now quando o pacote foi tratado
    public readonly int AttackMs, HurtMs, Damage, LeftDamage;
    public readonly short Hits;                          // pelo menos 1
    public readonly BlowKind Kind; public readonly bool Endured; public readonly byte WireType;
    public bool IsMiss { get; }                          // Damage == 0 && LeftDamage == 0 && Kind != LuckyDodge
    public static Blow From(in DAMAGE p, uint now);
}

public struct Entity   // adicionado
{ public int Hp, MaxHp;            // −1: desconhecido
  public uint TargetId;            // quem ele ataca; 0: ninguém
  public Blow LastBlow;            // o último que ele desferiu
  public bool Feigning; }          // Dead por VanishReason.FeignedDeath (Trick Dead)

public sealed class WorldModel    // adicionado
{
    public void SetHp(uint id, int hp, int maxHp);       // hp ou maxHp < 0: desconhecido
    public void Strike(in Blow blow);                    // alvo, último golpe, orientação
    public void ClearTargets(uint targetId);             // todos que o atacam
}

public sealed class OwnStatus     // vive em WorldSession, entre mapas
{
    public long Hp, MaxHp, Sp, MaxSp, BaseExp, JobExp, NextBaseExp, NextJobExp;
    public int BaseLevel, JobLevel, AttackRange;         // AttackRange 1 até o servidor informar
    public int Version { get; }
}
```

- **`Blow.From`**: tipos de pacote 0, 5, 6 e desconhecidos → `Normal` (desconhecido: uma linha de trace); 4 → `Normal` endured; 8 → `MultiHit`; 9 → `MultiHit` endured; 10 → `Critical`; 11 → `LuckyDodge`; 13 → `MultiHit` (D12). `Hits = max(1, count)`. Dano negativo é mantido; a timeline não mostra nada para ele (H11).
- **`Strike`**: define o `TargetId` e o `LastBlow` do atacante; quando atacante e alvo são ambos conhecidos, diferentes, e suas células diferem, o `Facing` do atacante passa a ser `DirectionTo` a célula do alvo (a porta que a SPEC-0010 usa para giros), cabeça reta, um incremento de `Version`. Não interrompe um andar e não move ninguém. Quando um dos dois é desconhecido, a parte do outro ainda é aplicada.
- **HP**: `SetHp` é chamado pelos três tratadores de entrada logo depois de `Upsert`/`UpsertWalking` com os valores do pacote (−1 limpa), e para o id próprio por `PARAMETER_CHANGE` (assim a entidade própria é igual a `OwnStatus`). A morte **nunca** é derivada dele (FR-1). `0x09FD` para uma unidade conhecida continua funcionando como diz o PLAN-0010 (uma entrada reenviada de um monstro parado tem origem = destino e termina como `SameCell`).
- **`OwnStatus`** parte do `CharInfo` selecionado na entrada (HP, SP, níveis, EXP; os valores do próximo nível e o alcance vêm do servidor) e é atualizado por `PARAMETER_CHANGE`, `LONG_PARAMETER_CHANGE`, `ATTACK_RANGE` e pelo alcance em `ATTACK_TOO_FAR`, também antes de o mapa ser carregado. É mantido através de trocas de mapa e zerado onde `WorldSession` zera `_entered`.
- **Morte e vida**: `Vanish(Died)` define `State = Dead`, `Feigning = false`; `Vanish(FeignedDeath)` define `Dead`, `Feigning = true`. `RESURRECTION` → `SetState(id, Standing)`. `Feigning` volta a false sempre que o estado sai de `Dead`. Todo `Vanish` chama `ClearTargets(id)`, e uma unidade que morreu tem seu próprio `TargetId` zerado (FR-9).
- O armazenamento continua sendo o array fixo de structs do PLAN-0010 §4.5; `Entity` cresce cerca de 60 bytes. `ClearTargets` percorre os slots usados (evento raro).

### 4.3 Sessão: tratadores

Satisfaz FR-1, FR-5, FR-8, FR-9, FR-10, FR-11.

`WorldSession` ganha um `PacketHandler<T>` por pacote novo, sob as regras do PLAN-0010 §4.6 (criados uma vez, sem closures). `OnDamage`: `Blow.From` → `Model.Strike` → `Timeline.Add` → `Combat.OnBlow` → `BlowReceived`. `OnAct` com ação 1: `Timeline.AddPickUp(id, itemId)`. `OnTooFar`, `OnActionFailure`, `OnPickupAck` → `OwnCombat`. `OnExpGain` dispara `ExpGained` (somente HUD). Membros novos:

```csharp
public OwnStatus Status { get; }  public OwnCombat Combat { get; }  public CombatTimeline Timeline { get; }  public RestartPrompt Restart { get; }
public delegate void BlowHandler(in Blow blow);
public event BlowHandler BlowReceived;  public event Action<int, long> ExpGained;  public event Action<uint, byte> PickupAnswered;  public event Action<uint> TooFarAnswered;
```

### 4.4 Regra de alcance: `AttackRange`, `IWalkGrid.BlocksSight`

Satisfaz FR-3, FR-10, FR-13.

```csharp
public interface IWalkGrid { /* … */ bool BlocksSight(int x, int y); }     // nem caminhável nem atirável; true fora do mapa
public sealed class HerculesPathfinder { /* … */ public bool LineOfSight(int x0, int y0, int x1, int y1); }
public static class AttackRange
{
    public static int ClientDistance(int dx, int dy);       // (int)max(0, sqrt(dx²+dy²) − 0.0625), em double como em path.cpp
    public static bool CanStrike(HerculesPathfinder paths, int ax, int ay, int tx, int ty, int range, bool targetWalks);
    public static bool CanPickUp(int ax, int ay, int ix, int iy);            // max(|dx|, |dy|) ≤ 2
}
```

- `CanStrike` = `ClientDistance ≤ range + (targetWalks ? 1 : 0)`, e ou `max(|dx|, |dy|) < 2` (sem verificação de visão, como `battle_check_range`) ou `max(|dx|, |dy|) ≤ 14` e `LineOfSight` (a porta existente de `path_search_long` com `BlocksSight` no lugar de "não passável"; ela e `StraightLine` compartilham um único laço) (H1 a H3). `LineOfSight` mantém a regra de borda do servidor: uma célula fora do mapa ou em sua última linha ou coluna nunca bloqueia a visão (`map_getcellp` responde false ali para `CELL_CHKWALL`); uma grade sem células não tem visão alguma (D15).
- Ambas as células são `CellX/CellY` do modelo: células do servidor (spec FR-3). `UnknownWalkGrid.BlocksSight` é true e não tem células, então sem dados de mapa só alvos adjacentes estão no alcance (D15).

### 4.5 Combate próprio: `OwnCombat`, mudanças em `OwnCharacter`

Satisfaz FR-2, FR-3, FR-8 (entrada), FR-10, FR-13, FR-16 (o alvo marcado).

```csharp
public enum CombatState : byte { Idle, Approaching, Attacking, Fetching }
public enum AttackResult : byte { Sent, Approaching, NotInGame, Dead, Sitting, NotAttackable, NoPath }

public sealed class OwnCombat
{
    public CombatState State { get; }  public uint TargetId { get; }  public bool Continuous { get; }
    public bool NoCtrl { get; set; }                             // /noctrl: cliques simples são contínuos
    public AttackResult Attack(uint id, bool continuous);        // clique em um monstro
    public bool PickUp(uint itemId);                             // clique em um item
    public void Cancel();                                        // sentar, troca de mapa, morte: esquece, não envia nada
    public void Tick(uint now);
    internal void OnBlow(in Blow blow, uint now);  internal void OnTooFar(in ATTACK_TOO_FAR p, uint now);
    internal void OnActionFailure(int type);       internal void OnPickupAnswer(int result, uint now);
}
```

- **Atacável** (FR-2): `Kind == Monster` e não `Dead`. Jogadores, NPCs, pets, homúnculos, mercenários, elementais, itens e o personagem próprio não são (não-objetivos da spec). Personagem próprio morto ou sentado, fora do jogo, alvo sumido → nada é enviado.
- **`Attack`**: no alcance (§4.4) → envia `REQUEST_ACT(id, continuous ? 7 : 0)`, estado `Attacking`; senão, aproxima. Pedir de novo para o alvo atual com o mesmo tipo enquanto `Attacking` não envia nada; outro tipo (simples → contínuo) envia.
- **Aproximação**: A* da célula do servidor própria até a célula do alvo; o destino é a **primeira célula daquele caminho a partir da qual `CanStrike`** vale para um alvo parado (então alcance 9 para a 9 de distância). Um pedido de andar interno com as regras de `CheckWalk` (comprimento, célula ocupada: então a próxima célula do caminho é tentada; longo demais: a célula anterior mais distante do caminho que o servidor aceita, D16) que não cancela o ataque. Nenhuma célula utilizável → `NoPath`, `Idle`.
- **`Tick` durante `Approaching`**: alvo sumido ou morto → `Idle`. `CanStrike` agora (célula do servidor própria, também enquanto ainda anda, H4) → envia o pedido, `Attacking`, sem novo andar. Caso contrário, pede um novo andar quando a célula do alvo mudou ou o andar próprio terminou, no máximo a cada `ApproachRepeatMs` (200).
- **Longe demais** (`0x0139` para o alvo atual): → `Approaching` de novo, com um alcance uma célula mais estrito para esse alvo (`_caution`, no máximo `range − 1`, volta a 0 no próximo golpe próprio), de modo que uma divergência sobre uma célula não possa girar em um só ponto (D4). Para um golpe simples o pedido também é repetido, até acertar ou o jogador fazer outra coisa.
- **Golpe próprio no alvo** (`OnBlow`, atacante = id próprio): `_caution = 0`, o silêncio recomeça. Um ataque simples (`Continuous` false) → `Idle` depois do seu golpe.
- **Watchdog** (H1, H6): `Attacking` e nenhum golpe próprio por `max(AttackSilenceMs (1.500), 2 × último AttackMs + 500)`: no alcance → pede de novo; fora do alcance ou sem linha de visão → aproxima; após `AttackRetries` (3) seguidas sem golpe → `Idle`, uma linha de info.
- **Sem munição** (`0x013B` tipo 0) → `Idle`, uma linha de info.
- **Clique no chão** durante `Approaching`, `Attacking` ou `Fetching`: quando `CheckWalk` dá `Sent`, envia `STOP_ATTACK` primeiro se um pedido de ataque está pendente, depois `REQUEST_MOVE`, estado `Idle`; o servidor executa o andar quando seu atraso de andar termina (H5). Um clique que não pode andar não muda nada. Isto é `OwnCharacter.RequestWalk`, o andar do jogador.
- **Pegar item** (FR-10): `CanPickUp` e não andando → envia `PICKUP_ITEM`; senão anda até a primeira célula do caminho a até duas células, `Fetching`; quando esse andar termina no alcance → envia. O andar deve ter terminado porque o servidor testa sua própria célula uma vez e não mantém nada (ao contrário dos ataques, H4). Uma resposta com `Result` ≠ 0 enquanto o item ainda está lá: na primeira vez, pede mais uma vez após `PickupRetryMs` (400; um passo de lag); depois, uma linha de info com o código. Sucesso não precisa de nada: o servidor remove o item.
- **Alvo marcado** (FR-16, D29): `uint MarkedTarget(uint now)` responde o id do monstro que mostra a marca, ou 0. Todo `Attack` aceito o define (estado `Approaching` ou `Attacking`, desde o clique), então ele acompanha `TargetId` enquanto o ataque está ativo. Um ataque **contínuo** o mantém até o estado sair de `Approaching`/`Attacking` por qualquer motivo (alvo morto ou sumido, desistência por silêncio, sem munição, clique no chão, sentar, morte própria, troca de mapa, outro alvo). Um ataque **simples** o mantém depois do seu próprio golpe, quando o estado vai para `Idle`, até o momento do acerto desse golpe (`blow.At + AttackMs`) mais `TargetMarkSingleMs` (primeiro valor 0; a filmagem mostra a marca saindo entre 0,12 s antes e 0,4 s depois do número, três amostras, `evidence/T0.3/README.md`), então 0; sem golpe ainda (aproximando) ela fica; um clique no chão, um sentar, a morte, uma troca de mapa ou um novo `Attack` a limpam imediatamente. Só monstros são marcados (a regra de atacável acima).
- **Ataque simples concluído** (D38): `uint SingleDoneTarget` é o monstro cujo ataque simples terminou com seu próprio golpe enquanto o estado ainda é `Idle` depois dele; qualquer outra ação (`Attack`, `PickUp`, `Cancel`, todo caminho até `Idle`) o limpa. O segurar (hold) de `OwnInput` o lê (§4.10).
- **Morte, troca de mapa, desconexão** → `Cancel`. Um pedido de **sentar** → `Cancel` (o servidor interrompe o ataque, `clif_parse_ActionRequest`).
- Os pedidos de `OwnCharacter` já recusam enquanto morto (SPEC-0010); `OwnInput` acrescenta: enquanto morto, sem cursor de célula, sem cursor de ataque, sem picking.

### 4.6 Timeline: `CombatTimeline`

Satisfaz FR-4, FR-5, FR-6 (o quê e quando), FR-9, FR-10 (movimento), FR-12, FR-13, FR-14 (quando), FR-15 (o número de ataque que ela guarda).

```csharp
public enum MotionKind : byte { None, Attack, Hurt, PickUp, Standby }
public struct UnitMotion { public MotionKind Kind; public uint Starts; public int DurationMs; public int Version; public byte AttackNumber; }

public enum NumberKind : byte { Normal, Critical, Miss, Lucky, Total }
public struct DamageNumber { public uint Starts; public uint TargetId; public int Value; public NumberKind Kind; public bool OnPlayer; public float X, Y; }

public struct Projectile { public uint Launches, Arrives; public uint AttackerId, TargetId; public float FromX, FromY, ToX, ToY; public ProjectileKind Kind; }

public sealed class CombatTimeline
{
    public CombatTimeline(CombatSettings settings, int slots, int hits = 1024, int numbers = 512, int projectiles = 128);
    public void Use(WorldModel model);  public IWeaponTypes Weapons { get; set; }  public IJobRows Jobs { get; set; }   // §4.7
    public void Add(in Blow blow);  public void AddPickUp(uint id, uint itemId, uint now);
    public void Advance(uint now);
    public ref readonly UnitMotion MotionOf(int slot);
    public bool HoldsDeath(int slot, uint now);          // FR-9: um acerto que veio antes do aviso de morte ainda não é mostrado
    public ReadOnlySpan<DamageNumber> Numbers { get; }  public ReadOnlySpan<Projectile> Projectiles { get; }
    public void Clear();
}
```

- **Armazenamento**: arrays alocados uma vez; acertos pendentes, números e projéteis são arrays compactos com remoção por troca (swap); `UnitMotion` por slot do modelo com a `Generation` do slot (um slot reutilizado não tem movimento). Cheio: a entrada mais antiga é descartada, um aviso por sessão.
- **Momento do acerto** (FR-4, D3): `At + AttackMs`, para todo atacante. Para um golpe com projétil, o que o cliente original espera: a chegada do projétil (§4.7). `AttackMs ≤ 0` (H11): imediatamente.
- **Movimento de ataque** em `At`, quando o atacante é conhecido, está vivo, difere do alvo e `AttackMs > 0`: `Attack`, `DurationMs = AttackMs`, `AttackNumber` de `AttackMotions` pela linha do job e ambas as mãos (§4.7, FR-15), calculado uma vez em `At` a partir do visual que o modelo tem então. Substitui qualquer movimento que esteja tocando (FR-4: um novo golpe o reinicia). Depois de um ataque ou de um dano, um jogador fica em `Standby` por `StandbyMs` *(lead: até fazer outra coisa; medido em T0.3; 0 o desliga)* (D11).
- **A cada momento de acerto**: o número começa (tipo, valor, a posição mostrada do alvo então), e o alvo toca `Hurt` por `HurtMs`, a menos que: sem dano, endured, lucky dodge, `HurtMs ≤ 0`, a morte do alvo já mostrada. Um hurt substitui um movimento de ataque, standby ou pickup. O andar continua por baixo: o modelo não é tocado, então uma unidade andando mantém sua posição no caminho e mostra seu andar de novo quando o hurt termina.
- **Quais números** (FR-5):

| Golpe | Números (tempo após o momento do acerto) |
|---|---|
| Normal | valor (0) |
| Critical | valor como critical (0) |
| sem dano, não lucky | miss (0), **sobre o atacante** (a unidade que errou), branco se for monstro, vermelho se for jogador (D31); nenhum número quando o atacante não está no modelo, e ele nem fere nem segura uma morte |
| Lucky dodge | lucky (0), sobre o alvo (a unidade que desviou) |
| Multi-hit, `n` acertos | `n` números, o `i`-ésimo em `i × MultiHitMs` com mão esquerda, `i × MultiHitNoLeftMs` sem (100 e 200, D36; filmagem C, D32); com cada parte um `Total` com a soma acumulada, **somente quando o alvo não é jogador** (D28); as partes são `Normal` (branco em monstro, vermelho em jogador) |
| segunda mão (`LeftDamage` > 0), qualquer tipo | seu próprio número em `LeftHandMs` (350 depois da primeira parte, confirmado pela filmagem C); para um multi-hit com totais, um último `Total` com a soma acumulada mais a segunda mão (D32) |
| damage < 0 | nada (H11; curas são da SPEC-0012) |

  Divisão de um multi-hit: cada acerto `damage / n`, o resto no último, de modo que sempre somam o dano do golpe (FR-5); um total menor que `n` mostra um número (e nenhum total). Cada acerto dividido inicia seu próprio hurt. **Um total por unidade na tela** (D32): quando um `Total` é mostrado, o que já está sobre aquela unidade é removido (um número novo, então cresce de novo); um total mais antigo, ou no mesmo momento menor, que o mostrado é descartado, de modo que o último valor é sempre o dano inteiro do golpe, segunda mão incluída.
- **Movimento e animação base**: o presenter mostra o movimento enquanto um toca, senão a animação base do PLAN-0010 §4.9. Um andar que *começa* enquanto um movimento de ataque, pickup ou standby toca o termina; um hurt não é terminado por um andar. Um jogador que está andando quando o movimento acaba volta ao andar, sem `Standby` (D11 vale só parado). Sentar e morrer terminam todo movimento, a morte sujeita a `HoldsDeath`. `Stop` e mudanças de orientação não terminam nada (H7).
- **Morte depois do acerto** (FR-9): `Vanish(Died)` muda o modelo imediatamente. `HoldsDeath(slot)` é true enquanto um acerto adicionado antes do aviso de morte está pendente, e até `HurtBeforeDeathMs` depois do momento desse último acerto para unidades que não são jogadores (250, H9; 0 para jogadores; T0.3). O presenter continua mostrando o hurt até ser false, então toca a morte. Não atrasa nem o modelo nem o tempo de remoção. Com um monstro lento o aviso pode vir até 1 s antes do momento do acerto (H8): o número, o hurt e a morte são então mostrados nessa ordem, e a barra de HP cai antes deles, como o servidor a envia.
- **Movimento de pegar item** (FR-10): somente jogadores, `PickUp` uma vez em sua própria velocidade, voltado para o item quando sua célula difere. Monstros que pegam loot não têm essa animação.
- **Um alvo ou atacante que não está no modelo**: nenhum número sem alvo; o movimento do conhecido ainda toca.

### 4.7 Regras de movimento de ataque e de projétil: `AttackMotions`, `ProjectileRules`, `IWeaponTypes`

Satisfaz FR-4 (qual animação: a que o FR-15 escolhe), FR-13, FR-14, FR-15. Revisado em 2026-11-23 para o FR-15 (D20 a D23; D18 substituído).

```csharp
// Uninarok.World (puro)
public interface IWeaponTypes { int TypeOf(int job, int right, int left); }      // ambas as mãos que o servidor envia (Look.Weapon, Look.Shield) → um tipo 0..30
public interface IJobRows     { int RowJobOf(int job); byte RowSexOf(int job, byte sex); }   // substitui IJobBases.BaseJobOf (D20); RowSexOf: D24
public static class AttackMotions
{   public static int NumberOf(int rowJob, byte sex, int weaponType);               // 1..3: PcAnimation Attack1..3; secondHand removido (D21)
    public static float HitFrameOf(int rowJob, byte sex, int weaponType); }         // o quadro de acerto do movimento, em quadros de 24 ms a 432 ms

// Uninarok.Units (puro, classe existente do PLAN-0009 §4.11, estendida)
public static class JobFamilies
{   public const int Taekwon = 4046;                                                // o job de linha da família Taekwon e Star Gladiator
    public static int RowJobOf(int job);                                            // o id de job cuja linha de ataque `job` usa; o próprio `job` quando não há
    public static byte RowSexOf(int job, byte sex);                                 // masculino para a família Soul Reaper (D24); `sex` nos demais
    public static bool IsAssassinFamily(int job); }                                 // agora RowJobOf(job) == 12 (mesmas respostas para todo id de PlayerJob)

// Uninarok.World.View (existente, alterado)
public sealed class CatalogWeaponTypes : IWeaponTypes, IJobRows
{   public int TypeOf(int weapon);                                                  // inalterado: um valor como mão direita (testes, trace)
    public int TypeOf(int job, int right, int left);                                // HandsOf(job, right, left).WeaponType; valores desconhecidos registrados uma vez
    public HandsResult HandsOf(int job, int right, int left);                       // inalterado: WeaponHands.Of (PLAN-0009 §4.11)
    public int RowJobOf(int job);                                                   // JobFamilies.RowJobOf; BaseJobOf removido
    public byte RowSexOf(int job, byte sex); }                                      // JobFamilies.RowSexOf
public enum ProjectileKind : byte { None, Arrow, Other }
public static class ProjectileRules
{   public static ProjectileKind Of(EntityKind kind, int job, int weaponType);
    public static int FlightMs(float cells);
    public static void Times(in Blow blow, bool player, float cells, float hitFrame, out uint launches, out uint arrives, out bool numberWaits); }
```

```mermaid
flowchart LR
    Blow["Blow (DAMAGE)"] --> Add["CombatTimeline.Add"]
    Add -- "Look.Job, Look.Weapon, Look.Shield" --> Types["IWeaponTypes.TypeOf(job, right, left)"]
    Types -- "CatalogWeaponTypes" --> Hands["WeaponHands.Of: Right / Left por SpriteCatalog.TryGetItemView, depois Combine"]
    Add -- "Look.Job" --> Rows["IJobRows.RowJobOf(job)"]
    Rows -- "CatalogWeaponTypes" --> Families["JobFamilies.RowJobOf"]
    Rows -- "RowSexOf(job, sex)" --> Number
    Hands -- "tipo de arma 0..30" --> Number["AttackMotions.NumberOf(rowJob, rowSex, type)"]
    Families -- "job de linha" --> Number
    Number -- "1..3" --> Motion["UnitMotion.AttackNumber"]
    Hands -- "tipo de arma" --> Proj["ProjectileRules.Of, HitFrameOf"]
```

- **Tipo de arma de um valor.** O importador escreve o `Expansion_Weapon_IDs` do `weapontable.lub` do cliente (id de visual → tipo base), que `RoViewIdTables` já lê, em `CompositionTables` (dois arrays paralelos ordenados). Um valor ≥ 500 é um item → seu id de visual (`ItemSpriteTable`, PLAN-0010 D22) → tipo base; senão id de visual → tipo base; desconhecido → 0 (mão nua). Inalterado; `CatalogWeaponTypes.TypeOf(int)` continua fazendo isso através de `WeaponHands.Right`.
- **Ambas as mãos** (FR-15 "Hands", D21). A timeline pergunta `Weapons.TypeOf(e.Look.Job, e.Look.Weapon, e.Look.Shield)` com o id de job do **servidor**. `CatalogWeaponTypes` responde `WeaponHands.Of(job, right, left, catalog, tables).WeaponType`: a regra do PLAN-0009 §4.11, definida lá uma vez e compartilhada com a exibição de unidades, de modo que o movimento e a arma desenhada não podem divergir. Nada de novo é escrito para as mãos: o tipo do valor esquerdo é o da tabela de itens (`SpriteCatalog.TryGetItemView(item, out EquipmentKind kind, out int viewId)`, dentro de `WeaponHands.Left`), um valor esquerdo abaixo de 500 é um id de visual de escudo (ambíguo, conta como escudo), um item que a tabela não tem ou de outro tipo é `Unknown` e conta como vazio. O tipo resultante para cada caso do FR-15:

| Direita / esquerda (valores do servidor) | Resultado de `WeaponHands` | Tipo para o movimento | Exemplo (job de linha → número) |
|---|---|---|---|
| arma / nenhuma | `Right` | tipo direito | Assassin, faca (1) → 2 |
| nenhuma / arma (item do tipo arma) | `Left` | tipo esquerdo, como única arma (também desenhada, SPEC-0009) | Assassin, faca na mão esquerda → 2, não 1 |
| arma / arma, família assassin | `Both` | `CombinedType`: 25 a 30 | Assassin Cross, duas facas → 25 → 3 |
| arma / arma, outro job, ou sem par | `Right` | tipo direito | Swordman, duas facas → 1 → 2 |
| arma / escudo (item do tipo escudo, ou um id de visual < 500) | `Right` | tipo direito | como arma / nenhuma |
| arma de duas mãos / nenhuma | `Right` | seu tipo | Knight, espada de duas mãos (3) → 2 |
| katar / qualquer coisa | `Right` | 16 | Assassin, Guillotine Cross → 3 |
| nenhuma / escudo | `None` | 0 | mão nua → 1; família Gunslinger → 2 |
| nenhuma / nenhuma | `None` | 0 | mão nua |

  O teste `IsAssassinFamily` dentro de `Combine` é respondido pela tabela de famílias abaixo, então um job assassin derivado (qualquer id cujo job de linha é 12) recebe os tipos de duas armas. Um escudo nunca muda o tipo, então nunca muda o movimento. Desenhar a segunda arma ao lado da primeira não é feito (spec FR-15; PLAN-0009 `LeftNotDrawn`).
- **Famílias de job** (FR-15, D20). `JobFamilies.RowJobOf(job)` em `Uninarok.Units` (onde o PLAN-0009 §4.11 e R16 colocam as famílias; `Uninarok.World` não pode referenciar `Uninarok.Units`, então a timeline o alcança por `IJobRows`, implementado por `CatalogWeaponTypes`). Dados: pares `(job, rowJob)` ordenados de `ushort`, little endian, como `ReadOnlySpan<byte>` (sem campo estático: sem aviso UAL), busca binária, sem alocação. Cada entrada também leva um byte de flags (bit 0: a linha é a masculina para qualquer sexo, D24). Ids até 4242 são do Hercules (`src/common/class.h`, `class_hidden.h`); ids acima disso não estão no Hercules 2026.09 nem em `PlayerJob` e são copiados do roBrowserLegacy sem teste (aceito pelo dono, 2026-11-23, D27) (`DB/Jobs/JobConst.js` e as cópias `WeaponAction[JobId.X] = WeaponAction[JobId.Y]` de `DB/Jobs/WeaponAction.js`), cada um com seu nome de constante em um comentário. A tarefa lê o roBrowserLegacy de novo para eles; a tabela abaixo é normativa para os ids do Hercules:

| Job de linha | Ids de job mapeados a ele |
|---|---|
| 0 Novice | 4001, 4023 |
| 1 Swordman, 2 Mage, 3 Archer, 4 Acolyte, 5 Merchant, 6 Thief | high (4002 a 4007) e baby (4024 a 4029) de cada |
| 7 Knight | 4008, 4030, 4054, 4060, 4096; Dragon Knight (acima de 4242) |
| 13 Knight em peco (linhas iguais às de 7) | 4014, 4036, 4080, 4081, 4088 a 4095, 4109 |
| 14 Crusader | 4015, 4037, 4066, 4073, 4102; Imperial Guard |
| 21 Crusader em peco (sem linha para o tipo 9) | 4022, 4044, 4082, 4083, 4110: **cada um mapeado para 21 ou 14 exatamente como a cópia em `WeaponAction.js` do roBrowserLegacy** (dono, 2026-11-23, D25); a tarefa registra a escolha de cada id em `combat-reference.md` |
| 8 Priest | 4009, 4031, 4057, 4063, 4099; Cardinal |
| 9 Wizard | 4010, 4032, 4055, 4061, 4097; Arch Mage |
| 16 Sage | 4017, 4039, 4067, 4074, 4103; Elemental Master |
| 10 Blacksmith | 4011, 4033, 4058, 4064, 4086, 4087, 4100, 4112; Meister |
| 18 Alchemist | 4019, 4041, 4071, 4078, 4107; Biolo |
| 11 Hunter | 4012, 4034, 4056, 4062, 4084, 4085, 4098, 4111; Windhawk |
| 17 Rogue | 4018, 4040, 4072, 4079, 4108; Abyss Chaser |
| 12 Assassin | 4013, 4035, 4059, 4065, 4101; Shadow Cross |
| 15 Monk | 4016, 4038, 4070, 4077, 4106; Inquisitor |
| 19 Bard | 4020, 4042, 4068, 4075, 4104; Troubadour |
| 20 Dancer | 4021, 4043, 4069, 4076, 4105; Trouvere |
| 23 Super Novice | 4045, 4190, 4191; Hyper Novice |
| 24 Gunslinger | 4215, 4228, 4229; Night Watch |
| 25 Ninja | 4211, 4212, 4222, 4223, 4224; seus quartos jobs |
| 4049 Soul Linker | 4227 |
| 4218 Summoner (Doram) | 4220; Spirit Handler |
| 4046 Taekwon: `Attack2` para toda arma | 4046, 4047, 4048, 4225, 4226, 4238, 4239, 4241; Sky Emperor e suas variantes |
| 9 Wizard, linha **masculina** para qualquer sexo (`RowSexOf`) | Soul Reaper 4240, 4242; Soul Ascetic (acima de 4242) (dono, 2026-11-23, D24) |
| sem linha: `Attack1` | 4050 Gangsi, 4051 Death Knight (spec: deliberadamente); 4052 Dark Collector, 22 Wedding, 26 Xmas, 27 Summer e os demais jobs de traje (dono, 2026-11-23: normalmente não atacam, D26); qualquer id não listado |

  Segundos trajes, variantes montadas e baby acima de 4242 seguem o job de que são variante. Druid e seus jobs recebem **linhas próprias** em `AttackMotions` do roBrowserLegacy (FR-15: "com sua própria linha onde houver uma"); seus ids mapeiam para si mesmos ou para a linha Druid como o roBrowserLegacy os copia. A tabela é a mesma para a exibição: `IsAssassinFamily(job)` passa a ser `RowJobOf(job) == 12`, o que mantém sua resposta para todo id que `PlayerJob` tem (os seis ids do PLAN-0009 §4.11) e acrescenta os ids assassin acima de 4242 (PLAN-0009 R16).
- **Número de ataque** *(lead: `WeaponAction.js`, 0 a 2 → `Attack1` a `Attack3`)*: linhas compactas (job de linha, sexo ou qualquer, tipo de arma → número) no código como dados `ReadOnlySpan<byte>` (sem objeto estático mutável, então sem aviso UAL). A timeline chama `NumberOf(Jobs?.RowJobOf(job) ?? job, Jobs?.RowSexOf(job, sex) ?? sex, type)` com o tipo de ambas as mãos (`RowSexOf` lê um flag da mesma entrada da tabela de famílias, então custa uma consulta); as linhas de duas armas 25 a 30 são achadas pelo próprio tipo combinado, então `secondHand` sai (D21). Linhas novas: job 4046 com arma `AnyWeapon` (0xFF) → 2, casada depois das linhas exatas (D22); as linhas Druid. Linha ausente → `Attack1`. Unidades que não são jogadores sempre tocam `Attack`. Sem catálogo ainda (`Weapons` e `Jobs` nulos) todo tipo é 0 e o job vale por si: nenhuma unidade é desenhada antes do catálogo também (`WorldBootstrap.UseAssets` define ambos e cria o presenter), então nada visível depende disso.
- **Um tipo por golpe.** `Add` calcula o tipo de ambas as mãos uma vez e o passa a `AttackNumber`, `HitFrameOf` e `ProjectileRules.Of` (hoje `AddProjectile` lê só a mão direita). Para um projétil isso não muda nada na prática (um arco é de duas mãos; 25 a 30 não têm projétil), e os três não podem divergir.
- **Doc de referência** (mesmo commit do código de `JobFamilies` e `AttackMotions`): `combat-reference.md`, seção "Attack animation": a regra "the caller maps them, T5.4" é substituída pela tabela de famílias acima com os ids acima de 4242 e seus nomes do roBrowserLegacy; a família Taekwon `Attack2` (observado pelo dono, 2026-11-23); Gangsi, Death Knight, Dark Collector e os jobs de traje sem linha; as linhas Druid; "with two weapons" passa a ser a tabela de mãos acima, apontando para `composition-reference.md` "Hands" (PLAN-0009) para a regra em si; a família Soul Reaper na linha do Wizard masculino (dono, 2026-11-23) e a linha de cada id de Crusader montado como o roBrowserLegacy a copia; os ids acima de 4242 marcados "copied from roBrowserLegacy, not run" (aceito pelo dono, 2026-11-23).
- **Projétil por atacante** *(lead: spec §6)*: jogadores com tipos de arco → `Arrow`; monstros e mercenários por uma lista de ids de job → `Arrow`; os outros monstros dessa tabela → `Other`: **sem sprite aqui, mas os momentos de lançamento e acerto são calculados e guardados** para a SPEC-0013. Todo o resto → `None`. Armas de fogo, armas de arremesso, chicotes e instrumentos são `None` até T0.3 dizer outra coisa.
- **Tempos** *(lead: `ArrowFlight.js`; confirmado pela filmagem B)*: voo `192 ms × min(1, cells / 8)`, no mínimo 1 ms, `cells` a distância entre as posições mostradas no lançamento: por quanto tempo a flecha é desenhada. Jogador: lançamento em `At + hitFrame × 24 × AttackMs / 432` (quadro de acerto 6; 4 para o chicote, D35), o número em lançamento + `FlightMs` (192) **qualquer que seja a distância** (`ProjectileRules.NumberAt`, D33). Monstro: lançamento no momento do acerto, o número não espera. O lançamento é calculado, não tomado do evento `atk` do sprite, então é o mesmo sem assets (FR-13).
- **Voo**: da posição mostrada do atacante à do alvo no lançamento; não segue um alvo em movimento (filmagem B); linear no tempo, ambas as pontas a `ProjectileHeight` acima do chão (1 célula, consistente com a filmagem B). Um projétil para cada golpe, também em um multi-hit.

### 4.8 Desenho: `CombatOverlay`, números, barras, projéteis

Satisfaz FR-6, FR-7, FR-12, FR-14, FR-16.

```csharp
public sealed class CombatOverlay : MonoBehaviour      // [DefaultExecutionOrder(950)], criado por WorldBootstrap
{ public void Use(WorldSession session, WorldPresenter presenter, CombatSettings settings); public void Clear(); }
sealed class QuadMesh : IDisposable                    // um Mesh dinâmico sobre NativeArrays de capacidade fixa
{ public void Begin(); public void Quad(in Vector3 a, in Vector3 b, in Vector3 c, in Vector3 d, in Rect uv, Color32 colour); public void End(); }
public static class NumberMotion                       // puro, em Uninarok.World
{ public static NumberPose At(NumberKind kind, float t, CombatSettings settings); }   // deslocamento em células, escala, alfa; t 0..1
```

- **Uma malha cada** para dígitos, sprites de mensagem e barras: vértices em `NativeArray`s persistentes, escritos com `Mesh.SetVertexBufferData` e `SetSubMesh`, validação e recálculo de bounds desligados (bounds grandes fixos). Nada por número ou por barra é um GameObject (D6). Capacidade: 512 números de no máximo 10 dígitos, 512 barras.
- **Dígitos** vêm dos sprites da animação `숫자` (quadro = dígito), mensagens de `msg`; UVs e tamanhos em pixels dos retângulos dos sprites e da textura da folha, lidos uma vez. Espaçamento 2 px *(lead)*. Um número é disposto centralizado, no plano voltado para a câmera, `pixels / PixelsPerUnit × scale` de tamanho, então dá zoom com o mundo como um sprite *(T0.3: tamanho de mundo ou de tela)*.
- **Movimento** *(lead: `Damage.js`; corrigido pela filmagem em T9.3, D32, D34)*: normal e critical 1.500 ms, escala 4 → 1 suave (smooth-step) ao longo de `NumberShrinkMs` (400) e depois 1, derivando `3.1 · sin(π t / 2)` células para +x (desacelerando) e 4 para −y ao longo da vida, altura `2 + 5 · sin(−π/2 + π(0.5 + 1.5 t))`, alfa `1 − t`; miss ao longo de 1.500 ms, escala 0,5, subindo a velocidade constante de 0,4 a 3,5 células, sobre a unidade que errou (D31); lucky ao longo de 800 ms, escala 0,5, subindo 7 a partir de 3,5 (`LuckyMs`, `LuckyHeight*`: o lead, mantido); total 2.500 ms, acima do alvo, escala crescendo de 0,6 a 1,5 em 100 ms a cada atualização. Cores: em monstro branco; em jogador vermelho; critical (0.9, 0.9, 0.15) sobre o fundo critical de `msg`; o `Total` do multi-hit no mesmo amarelo-esverdeado, `NumberTotal` (D28); miss e lucky são as imagens de `msg`. Cada um é uma linha de `combat-reference.md`, com sua medição.
- **Efeito de acerto** (filmagem A, B): o original mostra um arco de corte branco curvo com faíscas no alvo no momento do acerto. É um efeito de acerto, **da SPEC-0013** (efeitos de acerto são um não-objetivo desta spec); nada é desenhado para ele aqui.
- **Marca de alvo** (FR-16, D29): um quad do sprite da marca sobre a unidade que `OwnCombat.MarkedTarget(now)` nomeia, em sua própria malha pequena (sua imagem está na folha de cursors, não na folha `msg`). Posicionada como uma barra: a partir da posição projetada da unidade, a `TargetMarkHeight` pixels de tela acima do topo do sprite **parado** da unidade (não do quadro que ela toca: a filmagem mostra a marca ficando parada enquanto um Roween se empina), em pixels inteiros, tamanho constante em pixels de tela. Primeiros valores da filmagem (`evidence/T0.3/README.md`, um zoom): um diamante facetado branco apontando para baixo, cerca de 22 × 15 px, cerca de 66 px acima do topo parado; ela **flutua como a ação 3 de `cursors.act` do original** (D30): 21 quadros de 100 ms, 0 a 10 px de sprite para baixo e de volta (`TargetMarkBobFrames`, 15 px de tela no ponto mais baixo = `TargetMarkBobPixels`, período `TargetMarkBobMs` 2.100), tocada a partir do tempo do servidor, o y da filmagem indo de 514 a 529 a 515. Oculta quando a unidade não é mostrada ou está morta. A imagem é o quadro 6 de `sprite/cursors` (T11.2). Todos são linhas de `combat-reference.md`.
- **Ordem**: depois das unidades, sem teste de profundidade, o mais novo sobre o mais antigo *(lead; T0.3)*.
- **Barras** (FR-7): sob os pés, em pixels inteiros, tamanho constante em pixels de tela *(lead: `EntityLife.js`: 60 × 5 para HP, 60 × 9 com SP; moldura `#10189c`, vazia `#424242`, HP próprio `#10ef21`, abaixo de 25 % `#ff0000`, SP `#1863de`, monstro `#ff00e7`, abaixo de 25 % `#ffff00`; 0,5 abaixo dos pés)*. Os cantos são calculados em pixels de tela a partir dos pés projetados e desprojetados à frente do plano próximo (near plane), então giro, inclinação e zoom não precisam de mais nada. Quais unidades: o personagem próprio sempre, a partir de `OwnStatus`; um monstro que é mostrado, não morto, com `0 < Hp < MaxHp`.
- **Projétil**: `ProjectileView`, um objeto em pool com um `SpriteActor` conduzido (`skel_archer_arrow`), girado no plano da câmera ao longo de seu voo na tela, posicionado a cada quadro a partir de `CombatTimeline.Projectiles`; 32 criados antecipadamente.
- **Shader** `Uninarok/Overlay`: textura × cor de vértice, alpha blend, `ZTest` e fila como propriedades do material (Always, Transparent+200), `ZWrite Off`.

### 4.9 Unidades: `UnitClock.FitMs`, `UnitView.PlayFor`, `PickRect`; presenter

Satisfaz FR-2 (picking), FR-4, FR-9, FR-10.

```csharp
public struct UnitClock { /* … */ public int FitMs; }                     // 0: o tempo de quadro próprio do corpo × Speed
public sealed class UnitView { /* … */ public void PlayFor(PcAnimation animation, int durationMs, PlayMode mode); public Rect PickRect { get; } }
```

- **`FitMs`**: enquanto > 0 um quadro dura `FitMs / FrameCount` da ação mostrada, qualquer que seja o tempo de quadro do arquivo e a direção (a contagem pode diferir entre direções); `Play` o define como 0. Assim um ataque dura exatamente `attackMT`, ±1 quadro (FR-4).
- **Presenter**: por slot ele guarda a última `UnitMotion.Version` vista. Mudou: `Attack` → `PlayFor(Attack1..3, DurationMs, OnceHold)` (não-jogadores pelo mapeamento existente para `Attack`); `Hurt` → `PlayFor(Hurt, …)`; `PickUp` → `Play(PickUp, OnceHold)` e, quando a animação termina, `Play(Idle)` (o movimento não tem duração no `CombatTimeline`); `Standby` → `Play(Standby)`; `None` → a animação base (`Animate`). Enquanto um movimento toca, mudanças de `AnimationVersion` são anotadas e não tocadas (§4.6 diz quando um movimento termina). `Dead` é tocado quando `HoldsDeath` é false. Ainda somente leitura (SPEC-0010 FR-3).
- **`PickRect`**: o retângulo das camadas do corpo do quadro mostrado, no plano do pivô (unidades Unity), atualizado só em `Compose`; vazio quando nada é mostrado. `GroundItemView` recebe o mesmo.

### 4.10 Entrada: `UnitPicker`, `OwnInput`, `MouseCursor`, `/noctrl`

Satisfaz FR-2, FR-8, FR-10, FR-12.

```csharp
public sealed class UnitPicker
{ public float MinPx { get; set; } public bool TryPick(WorldPresenter presenter, WorldModel model, Camera camera, Vector2 pointer, out uint id); }   // a unidade ou item mais próximo sob o ponteiro (D19)
```

- **Picking**: para cada view mostrada, o raio contra o plano do seu pivô (que está voltado para a câmera), o ponto dentro de `PickRect` (tomado como de pelo menos `PickMinPx` (24) de largura e altura); vence o acerto mais próximo da câmera. O personagem próprio nunca captura o ponteiro; outros jogadores e NPCs capturam (um jogador na frente de um monstro o esconde: um clique em um jogador nunca ataca). Visuais invisíveis e unidades mortas não contam. Cerca de 300 testes raio-plano para a posição do ponteiro do quadro; sem alocação.
- **Ponteiro sobre** um monstro: cursor de ataque (ação 5 de `cursors`), sem cursor de célula; sobre um item, um jogador ou um NPC: como o chão abaixo dele, então um clique em um jogador ou NPC ainda anda, como hoje.
- **Botão esquerdo**: pressionar em um monstro → `Combat.Attack(id, continuous: ctrl pressionado ou NoCtrl)`; ainda pressionado após `HoldAttackMs` (300; T0.3) em um clique simples → `Attack(id, true)` quando o combate ainda tem esse monstro como `TargetId` ou como `SingleDoneTarget` (seu golpe simples já voltou, D38), e não é contínuo; outra ação no meio (sentar, morte, outro alvo) não é desfeita. Soltar o botão não interrompe um ataque contínuo *(T0.3)*. Pressionar em um item → `Combat.PickUp(id)`. Shift mantém seu significado da SPEC-0010 (girar). Fora isso, as regras de chão da SPEC-0010; um segurar que começou em um monstro nunca anda.
- Novas ações de entrada em `WorldInputActions`: `AttackModifier` (ctrl), `Menu` (Esc). O ctrl + arrastar com o botão direito da câmera é outro botão.
- **`/noctrl`** em `DevCommandLine` alterna `Combat.NoCtrl` e imprime o novo estado; dura a sessão.

### 4.11 Morte e reinício: `RestartPrompt`, `RestartPromptView`

Satisfaz FR-8.

```csharp
public sealed class RestartPrompt                      // puro
{
    public bool IsOpen { get; }                         // personagem próprio morto (não feigning) e sua morte mostrada, não fechado, nenhuma resposta aguardada
    public event Action Changed;
    public void Update(uint now);                       // a cada quadro, a partir do estado do próprio modelo
    public void ToggleByEscape();                       // somente enquanto morto
    public void Close();  public bool ReturnToSavePoint();   // envia RESTART(0) uma vez, depois espera
}
```

- Abre quando a entidade própria é `Dead`, não `Feigning`, e `HoldsDeath` é false (também quando o personagem entra no mapa morto), fecha quando ela está de pé (ressurreição, respawn no novo mapa) ou sai do jogo. Depois de `ReturnToSavePoint` fica oculto e espera; sem troca de mapa nem ressurreição dentro de `RestartTimeoutMs` (3.000) ele abre de novo.
- **View**: UI Toolkit (`UIDocument`, `RestartPrompt.uxml`/`.uss`), em todo build (não no assembly Dev), um objeto de cena no Bootstrap. Dois botões com os rótulos e a ordem de T0.4. Esc é ignorado enquanto a linha de comando de dev está aberta. Se o dono conseguir extrair as imagens `esc_*.bmp`, janela e botões as usam através do importador; se não, USS simples no mesmo tamanho e layout (D8).
- Enquanto morto, `OwnInput` não envia nada; a câmera e as ferramentas de dev continuam funcionando.

### 4.12 HUD de dev: `CombatDebugView`

Satisfaz FR-11.

F10 alterna. Um overlay de texto uGUI atualizado quatro vezes por segundo (como `WorldDebugView`, PLAN-0010 D26), ao lado dele: HP, SP, níveis, EXP, alcance próprios; estado de combate, id do alvo e seu HP; os últimos 20 golpes (atacante, alvo, dano + esquerdo, tipo, acertos, `attackMT`, `attackedMT`) de `WorldSession.BlowReceived` em um anel; as últimas respostas de longe-demais, respostas de pegar item e ganhos de EXP. Assembly Dev: fora dos builds de release.

## 5. Threading e ciclo de vida

- Somente thread principal. Ordem por quadro no §2. Valores: `OwnInput.Update` 0, `WorldBootstrap.LateUpdate` 10, `RoCamera` 50, brain 100, `UnitSystemDriver` 900, `CombatOverlay` 950, `SpriteSystemDriver` 1000.
- `OwnStatus`, `OwnCombat`, `CombatTimeline` e `RestartPrompt` pertencem a `WorldSession` e vivem tanto quanto ela. `EndMap` → `Combat.Cancel`, `Timeline.Clear`; números e projéteis do mapa antigo vão com ele.
- `CombatOverlay` possui suas malhas e arrays nativos e os libera em `OnDestroy`. Sem estáticos.
- Sprites de números, mensagens e flecha são referências diretas de `CombatSettings` (como os cursors, PLAN-0010 D29): pequenos e sempre necessários.

## 6. Plano de testes

### 6.1 Testes

EditMode salvo indicação em contrário. `NeedsData`: precisa de mapas importados, do catálogo ou das fixtures, senão é ignorado com uma mensagem.

| Teste | Cobre |
|---|---|
| Testes de tamanho e decodificação de todo pacote do §4.1 (amostras reais onde vistos); `_ZeroAllocation1000Decodes` para `DAMAGE`, `PARAMETER_CHANGE`, `LONG_PARAMETER_CHANGE` | FR-1, FR-5, FR-12 |
| `Blow_From_EachWireType`, `_CountZeroIsOneHit` | FR-5 |
| `WorldModel_Strike_TargetFacingLastBlow`, `_SetHp_FromEachEntry`, `_VanishClearsTargets`, `_FeignedDeathIsNotDeath`, `_ZeroHpDoesNotKill` | FR-1, FR-9 |
| `OwnStatus_FromCharInfoThenUpdates`, `_FakeHpWhileDead_StaysDead`, `_KeptAcrossMaps` | FR-1 |
| `AttackRange_ClientDistance_Table` (valores calculados com a fórmula de `path.cpp`), `_WalkingTargetOneMore`, `_WallBlocks_CliffDoesNot`, `_CanPickUp`; `LineOfSight_MatchesServer_<map>` (um flag acrescentado às fixtures de caminho pelo plugin) — `NeedsData` | FR-3, FR-10, FR-13 |
| `OwnCombat_Click_SendsSingle`, `_CtrlHoldNoCtrl_SendContinuous`, `_PlayerNpcOwn_SendNothing`, `_SittingOrDead_SendNothing`, `_GroundClick_StopsThenWalks` | FR-2 |
| `OwnCombat_Approach_StopsAtRange1And9`, `_TargetMoves_WalksAgain`, `_AsksWhileWalkingOnceInRange`, `_TooFar_ApproachesAgainAndCloser`, `_Silence_AsksAgainThenGivesUp`, `_TargetDies_Idle`, `_NoAmmo_Idle` | FR-3 |
| `OwnCombat_PickUp_WalksWithinTwoThenAsks`, `_FailureRetriedOnce`, `_FailureReportedOnce` | FR-10 |
| `OwnCombat_Mark_ContinuousStaysSingleExpires`, `_ClearedByGroundClickSitDeathTargetGone`, `_OnlyAttackableMonster` | FR-16 |
| `CombatTimeline_AttackLasts500_HitAt500_Hurt300`, `_EnduredHasNumberNoHurt`, `_MissNoHurt`, `_WalkKeepsPosition`, `_NewBlowRestarts`, `_SlowMonster1320_HitAt1320`, `_SelfDamage` | FR-4 |
| `CombatTimeline_Kinds` (cada linha da tabela do §4.6), `_DoubleAttack300_150_150_300`, `_DualWield_TwoNumbers`, `_SplitAlwaysSums` (1 a 100 acertos) | FR-5 |
| `CombatTimeline_DeathHeldUntilHit` (também um aviso em 1.000 para um acerto em 1.320), `_MonsterHurt250`, `_OwnDeath`, `_PickUpMotion` | FR-9, FR-10 |
| `ProjectileRules_Players`, `_Monsters`, `_FlightTimes_2_5_9`, `_NumberWaits`; `AttackMotions_Rows` (alterado: sem `secondHand`, as linhas 25 a 30 consultadas com o tipo combinado) | FR-4, FR-14 |
| **Revisão 2026-11-23 (FR-15), test-first.** `JobFamilies_RowJobOf_Table` (EditMode/Units; guiado por tabela sobre todo id de `class.h` e `class_hidden.h` e os ids do roBrowserLegacy acima de 4242: o job de linha esperado; Gangsi 4050, Death Knight 4051, Dark Collector 4052, Wedding 22, Xmas 26, Summer 27 e um id não listado → eles mesmos; cada id de Crusader montado → a linha que o roBrowserLegacy copia), `JobFamilies_RowSexOf_SoulReaperMale` (4240, 4242 e Soul Ascetic com qualquer sexo → masculino; todo outro id mantém seu sexo), `JobFamilies_IsAssassinFamily_EveryIdAndNotRogue` (estendido com os ids assassin acima de 4242) | FR-15 |
| `AttackMotions_JobFamilies_EveryWeaponType` (guiado por tabela: para cada id derivado e cada tipo de arma 0 a 30 e ambos os sexos, `NumberOf(RowJobOf(id), …)` é igual ao número de sua linha de primeira classe; Hyper Novice como Super Novice, as linhas Druid e Doram as suas próprias), `_TaekwonFamily_Attack2EveryWeapon` (4046, 4047, 4048, 4225, 4226, 4238, 4239, 4241 e os ids acima de 4242), `_SoulReaper_MaleWizardRowEitherSex`, `_NoRowJobs_Attack1` (Gangsi, Death Knight, Dark Collector, Wedding, Xmas, Summer) | FR-15 |
| `AttackMotions_Hands_EachCase` (um caso por linha da tabela de mãos do §4.7, através do `WeaponHands.Combine` puro com `Hand`s sintéticas, então sem catálogo: faca só à esquerda → 2 e `WeaponSource.Left`; duas facas para 12, 4013, 4059 → 3; duas facas para um swordman → 2; katar para Assassin 12 e Guillotine Cross 4059 → 3; escudo com a mão direita vazia → 1, Gunslinger → 2; arma de duas mãos), `_ShieldNeverChangesMotion` (todo job de linha × tipo de arma direita: arma / escudo é igual a arma / nenhuma) | FR-15 |
| `CatalogWeaponTypes_TypeOf_BothHands_IsHandsOf` (substitui as linhas `_BaseJobOf` do teste existente), `_LeftShieldViewId_IsShield` (id de visual esquerdo 1, que seria lido como uma espada curta, deixa o tipo direito), `_RowJobOf_IsJobFamilies` — `NeedsData` (catálogo e tabelas de composição) | FR-15 |
| `CombatTimeline_AttackNumber_BothHandsAndRowJob` (`IWeaponTypes` e `IJobRows` falsos: a timeline passa o job do servidor, `Look.Weapon` e `Look.Shield`, e o job de linha e o sexo de linha; o mesmo tipo chega a `ProjectileRules`) | FR-15 |
| `WorldSession_CombatReplay_DualWield` (`combat-dual`: reproduzido em uma sessão com a timeline e o `CatalogWeaponTypes` real; os movimentos de ataque do próprio assassin são `Attack2` enquanto só a mão esquerda segura uma faca, `Attack3` quando ambas as mãos seguram facas, e esses golpes carregam `LeftDamage`) — `NeedsData` (fixture e catálogo) | FR-5, FR-15 |
| `NumberMotion_Table` (pose em tempos fixos contra `combat-reference.md`) | FR-6 |
| T9.3: `CombatTimeline_MissNoHurt` (miss sobre o atacante, D31), `_LuckyOverTheDodgingUnit`, `_DoubleAttackNoLeftHand300_150_150_300`, `_DoubleAttackWithLeftHand_PartsAt0And100` (D36) e `_DoubleAttackDualWield_TotalIncludesLeftHand` (total acumulado, D32), `_SplitAlwaysSums` (com segunda mão); `ProjectileRules_NumberWaits` (lançamento + 192, D33); `AttackMotions_HitFrame_BowSixWhipFour` (D35) | FR-5, FR-6, FR-14 |
| `UnitClock_FitMs_LastsExactly_AnyFrameCount`; `UnitView_PlayFor_DirectionChangeKeepsTime` | FR-4 |
| `RestartPrompt_OpensOnDeath`, `_CloseThenEsc`, `_SendsOnce`, `_ResurrectionCloses`, `_FeignedDeathDoesNotOpen`, `_TimeoutReopens` | FR-8 |
| `WorldSession_CombatReplay_<capture>` (luta em um modelo, sem cena: HP, SP, níveis, EXP próprios e o HP de todo monstro danificado são iguais às linhas do servidor, §6.2) — `NeedsData` | FR-1, FR-13 |
| `Combat_ZeroAllocation_100Fighting` (sessão e timeline, 600 quadros após o aquecimento) | FR-12 |
| `CombatDebugView_ListsBlowsAsReceived` | FR-11 |
| PlayMode: `CombatOverlay_TargetMark_AboveHeadAtFourTurns`, `_OnlyOneMark`, `_HiddenWhenDead` (e `CombatOverlay_ZeroAllocation_100Numbers300Units` inclui uma marca) | FR-12, FR-16 |
| PlayMode: `CombatOverlay_ZeroAllocation_100Numbers300Units`, `_BarsFollowAtFourTurns`, `_BarHiddenAtFullAndWhenDead`; `WorldPresenter_PlaysMotionThenBase`, `_DeathAfterHurt`; `UnitPicker_NearestUnit_PlayerHidesMonster`; `RestartPromptView_TwoButtons` | FR-2, FR-4, FR-6 a FR-9, FR-12 |
| Verificação de release: nenhum tipo de `Uninarok.World.Dev` em um build de release; o prompt está lá | FR-8, FR-11 |

### 6.2 Fixtures (T0.2, T1.5)

`docs/specs/0011-combat/fixtures/combat-*.bin` com o tee de captura (como o PLAN-0010 T0.5), um README com como cada uma foi feita, verificado quanto a credenciais: **(a)** 20 mortes em prt_fild08 com uma adaga (normal, critical, miss, multi-hit), HP próprio caindo e se enchendo, um level up; **(b)** morte própria, `@raise`, morte de novo, reinício; **(c)** um usuário de arco com e sem flechas, uma resposta de longe-demais; **(d)** dual wield; pegar loot próprio e reservado; um segundo cliente visto lutando e pegando itens (o loot reservado e o segundo cliente são gravados à parte como **(e)**, T1.6, D14). O plugin `uninarok_pathdump` escreve, ao lado de suas linhas de visão, HP e HP máximo de cada monstro e uma linha `S` por segundo com HP, SP, níveis e EXP do jogador: a verdade do servidor com a qual o teste de replay compara (e com `@stats` e `@exp` digitados no fim).

### 6.3 Filmagem de referência do cliente original (dono, T0.3)

1920 × 1080, 60 fps, visão padrão, como para o PLAN-0010 D37. Tomadas: **1** dez golpes normais em um poring (trajetória, tamanho, cor e tempo dos números; hurt; barra; pose após o ataque); **2** criticals; **3** misses nas duas direções (sobre quem são mostrados); **4** dano próprio; **5** double attack (lugares e tempos das partes e do total); **6** dual wield; **7** ataques rápidos, muitos números; **8** uma morte (último número, hurt, morte); **9** morte própria e o prompt, Esc, fechar; **10** barras de HP em vários zooms e com HP baixo; **11** arco a 2, 5 e 9 células; **12** um esqueleto arqueiro; **13** um ataque cada com arma de fogo, arma de arremesso, chicote, instrumento; **14** clique, segurar e soltar em um monstro; um jogador parado na frente de um monstro; um clique no chão logo após um golpe; **15** pegar um item; **16** um monstro mais lento que 1 s (Medusa, 1.320 ms): quando seu ataque termina, quando o número e o hurt começam, quando o HP próprio cai; **17** a marca de alvo: um clique em um monstro parado e em um andando, um ataque contínuo até a morte, um ataque simples e por quanto tempo a marca fica, um clique no chão enquanto ela aparece (imagem, tamanho, altura, flutuação, tempo). Filmagens que o dono já tem (2026-11-22, `C:\Users\catdo\Videos\Captures`): `Ragnarok 2026-11-22 22-32-58.mp4` (acolyte sem arma; ataques cancelados ao andar, misses de monstro, dano próprio: tomadas 1, 3, 4, 14, 17), `... 22-39-21.mp4` (dancer com arco em Roween a várias distâncias: tomada 11), `... 22-41-02.mp4` (dancer com chicote: tomada 13), `... 22-47-07.mp4` (Archbishop atingido por Medusa, a maioria das skills e ataques erra: tomadas 3, 4, 16). Faltam: dual wield, dos YouTube Shorts que o dono nomeou (assassin cross com katar, critical, alta velocidade de ataque contra Tao Gunka, cerca de 0:42 de `3uhR2cXSJ0A`; critical de katar, 188 aspd, `11XUFSB_bLg`; adaga dupla, 172 aspd, com o double attack que corrige nosso timing, `Y3VDwW-GuDM`): tomadas 5, 6 e o timing do FR-5. Eles não são guardados no repositório; o dono fornece os arquivos para extração de quadros. Valores medidos vão para `combat-reference.md` com os números dos quadros; os quadros são guardados em `evidence/`.

## 7. Migração e compatibilidade

- `IWalkGrid` ganha um membro: `MapDataWalkGrid` (de `MapCellFlags.Shootable`), `UnknownWalkGrid` e as grades de teste acompanham.
- `UNIT_ACT` ganha um campo e `REQUEST_ACT` constantes; seus tamanhos permanecem.
- `CompositionTables` ganha dois arrays: o asset das tabelas de composição é reconstruído uma vez (`Tools/Ragnarok/Catalog/Composition`), nenhum sprite é convertido de novo. `sprite/npc/skel_archer_arrow` é convertido com o importador como está.
- `WorldModel.Checksum` inclui os novos campos.
- Revisão 2026-11-23 (FR-15): `IWeaponTypes.TypeOf(int)` passa a ser `TypeOf(int job, int right, int left)`; os fakes de teste que o implementam (`ProjectileRulesTests.SameTypes`, `WorldPresenterPlayTests.BowWeapons`) acompanham. `IJobBases.BaseJobOf` passa a ser `IJobRows.RowJobOf` e `RowSexOf`; `CatalogWeaponTypes.BaseJobOf` e suas duas asserções em `CatalogWeaponTypesTests` saem; `WorldBootstrap.UseAssets` continua definindo `timeline.Jobs = types`. `AttackMotions.NumberOf` perde `secondHand`. `JobFamilies.IsAssassinFamily` mantém suas respostas para todo id de `PlayerJob`, então os testes de mãos da SPEC-0009 continuam válidos. Nenhum asset é reconstruído.
- Os testes de entrada da SPEC-0010 continuam válidos: sem unidade sob o ponteiro nada muda.
- A árvore de trabalho contém importações não commitadas de int_land e iz_int e uma mudança de pacote (2026-11-22); elas não fazem parte desta spec e ficam fora de seus commits.

## 8. Decisões

| # | Escolhido | Rejeitado | Por quê |
|---|---|---|---|
| D1 | Valores de combate em `Entity`, `OwnStatus` ao lado do modelo, `OwnCombat` para a intenção do personagem próprio | Um mundo de combate separado indexado por id | Um dono por fato (PLAN-0010 D1); o status próprio sobrevive a um mapa, o modelo não |
| D2 | O modelo muda quando o pacote chega; uma timeline separada guarda o que é mostrado depois | Atrasar pacotes ou mudanças do modelo até o momento do acerto | O estado do servidor deve continuar testável e imediato (alcance, morte, HUD); só a exibição espera |
| D3 | Momento do acerto só pelo pacote: `attackMT`, para todo atacante, como diz o FR-4 | `min(attackMT, 1.000)` para atacantes que não são jogadores (primeiro rascunho): o momento em que o Hercules aplica o dano (H8) | Pergunta do dono, 2026-11-22: o limite é uma constante dentro do servidor que nenhum pacote carrega, então copiá-lo amarra o cliente ao código de um servidor, para 15 % dos monstros. O cliente original também não o conhece. Um limite próprio do cliente é possível (o roBrowserLegacy tem 864 ms) e é medido com a tomada 16; então é um valor de `CombatSettings` |
| D4 | Após uma resposta de longe-demais o cliente se aproxima uma célula a mais para esse alvo | Tentar de novo na mesma célula; prever a célula do servidor | Não pode entrar em laço, custa no máximo um passo; previsão é um não-objetivo |
| D5 | O cliente reage a respostas de longe-demais e ao silêncio, não à sua própria ideia de que o alvo de um ataque em andamento se afastou | Andar assim que o modelo diz fora do alcance | Um pedido de andar encerra o ataque do servidor; a resposta do servidor vem dentro de um intervalo de ataque e nunca está errada |
| D6 | Números e barras são duas ou três malhas dinâmicas | `SpriteRenderer`/`SpriteActor` por dígito; elementos de UI Toolkit ou uGUI por número e barra | 100 números e 300 barras a 0 B por quadro (FR-12); mover elementos de UI a cada quadro custa escritas de layout e estilo. A regra do UI Toolkit (spec §6) é para UI de jogo como o prompt; o dono confirmou as malhas (2026-11-22) |
| D7 | Movimento de ataque, quadro de acerto e listas de projétil são tabelas no código com um documento de referência | Ler do evento `atk` do sprite em tempo de execução | Testável sem assets (FR-13) |
| D8 | Prompt de reinício em UI Toolkit, com as imagens do cliente se o dono as extrair, senão simples no mesmo layout | Esperar pelas imagens | As imagens não estão nos dados extraídos; os rótulos e o comportamento são o que o FR-8 pede |
| D9 | `0x013B` é tratado embora a lista de pacotes da spec não o nomeie | Deixar o watchdog descobrir | FR-2: nenhum pedido que o servidor recusaria; sem isso um arqueiro sem flechas pede três vezes |
| D10 | Picking pelo retângulo do corpo no plano do pivô, o mais próximo da câmera | Alpha test; colliders | Sem física, sem leituras de textura; conferido com o original (tomada 14) |
| D11 | Pose `Standby` dos jogadores após um ataque ou um hurt | Voltar a idle imediatamente | Objetivo 2 ("como o cliente original mostra"); um ajuste o desliga se T0.3 mostrar outra coisa |
| D12 | Tipo de pacote 13 (critical multi-hit) mostrado como multi-hit | Ignorá-lo | O Hercules 2026.09 só o tem entre as ações de pedido e nunca o envia para um ataque básico |
| D13 | (T0.1) Todo resultado de pegar item ≠ 0 é uma falha; seu código é registrado em nível info como recebido | Tratar só 6 como falha, como a spec §6 dizia primeiro (corrigido pelo dono após T0.1) | Falhas de `pc_additem` chegam ao cliente com seu próprio código (2 excesso de peso, 4, 5, 7) através de `party_share_loot`; 6 cobre só as recusas antes disso. O FR-10 não muda: o §4.1 já diz "`Result` ≠ 0 é uma falha" |
| D14 | (T1.5) O segundo cliente da fixture (d) e o loot reservado são uma captura própria, (e) | Esperar com (a) a (d) até que um segundo jogador possa ser iniciado | O segundo jogador é o jogador do Multiplayer Play Mode do dono e precisa do dono; (a) a (d) bastam para o replay de T2.4, e (e) só é necessária para as verificações ao vivo de T9.2 |
| D15 | (T3.1) `LineOfSight` aplica as bordas do servidor por si mesma (fora e a última linha e coluna: sem parede) e é false em uma grade vazia; `BlocksSight` é consultada só dentro; sem verificação de visão abaixo de uma distância quadrada de 2 | `BlocksSight` true fora decidindo as bordas (primeiro rascunho) | `map_getcellp` retorna `cellchk == CELL_CHKNOPASS` fora, false para `CELL_CHKWALL`, então o primeiro rascunho recusaria linhas ao longo das bordas que o servidor aceita; `battle_check_range` retorna true para células adjacentes antes da verificação de caminho. `UnknownWalkGrid` permite só alvos adjacentes (sem células, sem visão), o que o servidor também aceita |
| D16 | (T3.3) Quando a primeira célula no alcance está mais longe que um andar que o servidor aceita, a aproximação anda até a célula anterior mais distante do caminho que ele aceita, e pede de novo quando esse andar termina | Recusar o ataque como `NoPath`; andar até a célula do alvo | O plano não dizia; um alvo a 15 a 30 células à vista é comum para um arco, e o próximo pedido de andar vem dentro de `ApproachRepeatMs` |
| D17 | (T4.9) `WorldSession.UseCombat(CombatSettings)` cria a timeline e dá a `OwnCombat` seus valores; até ser chamado `Timeline` é null e `OwnCombat` usa os mesmos valores como padrões. A sessão alimenta a timeline: `Use` a cada mapa, dano, e `UNIT_ACT` 1, que também vira um jogador parado para o item | Um parâmetro `CombatSettings` no construtor da sessão | O construtor é usado pelo bootstrap da SPEC-0010 e por todo teste de sessão; os testes que não precisam de exibição continuam funcionando sem mudança |
| D18 | **Substituído por D20 e D21 (revisão 2026-11-23).** (T5.4) `CombatTimeline.Jobs` (`IJobBases`, implementado por `CatalogWeaponTypes`) mapeia jobs baby, high e transcendentes para o job de seus sprites (`LAYER_ALL_TABLE_LIST`) antes de `AttackMotions` ser consultado; a segunda mão ainda não é distinguida (o id de visual de um escudo é lido como um tipo de arma) e o dual wield toca a linha de uma arma até T9.3 verificar a fixture (d) | Um membro `BaseJob` em `IWeaponTypes`; ler o valor do escudo como uma segunda arma | Sem isso um lord knight toca `Attack1`; o valor do escudo é ambíguo neste PACKETVER e precisa da captura de dual wield para ser resolvido |
| D19 | (T7.1) `UnitPicker.TryPick` recebe a câmera e a posição de tela do ponteiro em vez de um raio | Um raio sozinho | O plano de cada view está voltado para a câmera, e `PickMinPx` está em pixels de tela: ambos precisam da câmera, que um raio não carrega |

**Revisão 2026-11-23** (revisão da spec: FR-4 alterado para apontar ao FR-15, FR-15 adicionado; status do plano de volta a Draft). O que mudou: o §4.7 escolhe o número de ataque pela linha da família do job e por ambas as mãos; a timeline passa o job do servidor e ambos os valores de mão; a tabela de famílias entra em `JobFamilies`; testes e `combat-reference.md` acompanham. Por quê: D18 mapeava jobs para seu job de **sprite** (`LAYER_ALL_TABLE_LIST`), o que nunca transforma um terceiro ou quarto job em sua primeira classe (um rune knight tem sprites próprios, então tocava `Attack1`), e lia só a mão direita (`secondHand` sempre false), então uma faca só à esquerda tocava `Attack1` e duas facas nunca tocavam a linha de duas armas. `combat-reference.md` dizia "the caller maps them, T5.4"; T5.4 ligou o mapeamento de sprite no lugar.

| # | Escolhido | Rejeitado | Por quê |
|---|---|---|---|
| D20 | A tabela de famílias é `JobFamilies.RowJobOf` em `Uninarok.Units`, alcançada pela timeline através de `IJobRows` (implementado por `CatalogWeaponTypes`); `IsAssassinFamily` é derivada dela | (a) Manter `BaseJobOf` (o job de sprite); (b) a tabela dentro de `AttackMotions` em `Uninarok.World`; (c) `Uninarok.World` referenciando `Uninarok.Units` | (a) dá o job de sprite, não o da linha (veja acima); (b) `WeaponHands` em `Uninarok.Units` precisa da família assassin também para a arma desenhada, e duas cópias de uma lista de família divergiriam (PLAN-0009 §4.11 e R16 reservam `JobFamilies` para isso); (c) coloca Addressables e a exibição de unidades sob o núcleo puro (D1 do PLAN-0010) |
| D21 | Ambas as mãos por `IWeaponTypes.TypeOf(job, right, left)` = `WeaponHands.Of(…).WeaponType`; `AttackMotions` recebe o tipo resultante, com as linhas 25 a 30 achadas pelo próprio tipo | `NumberOf(…, secondHand)` só com o tipo direito (como implementado); decodificar a mão esquerda na timeline | `secondHand` não consegue expressar uma arma só à esquerda nem um escudo que não deve contar, e adivinhava pares a partir do tipo direito; a regra das mãos existe uma vez (PLAN-0009 D31, D32: tipos de item por `TryGetItemView`) e a exibição a usa, então movimento e arma desenhada concordam por construção |
| D22 | Família Taekwon e Star Gladiator: uma linha curinga (job 4046, qualquer arma → 2); Gangsi e Death Knight: sem linha | Copiar uma linha por tipo de arma; seguir o roBrowserLegacy (sem linha: `Attack1`) | A spec fecha OQ-1 com a observação do dono (`Attack2` para toda arma); uma linha diz exatamente isso |
| D23 | Um tipo de ambas as mãos por golpe para o movimento, o quadro de acerto e o projétil | Manter só a mão direita para `ProjectileRules` | Um valor não pode discordar de si mesmo; nenhum caso de projétil muda (arcos são de duas mãos) |
| D24 | (Dono, 2026-11-23) Soul Reaper (4240, 4242) e Soul Ascetic usam a linha Wizard, variante **masculina** para qualquer sexo: `RowSexOf` a partir de um flag da entrada da família | A linha Sage (o FR-15 também lista Soul Reaper sob Sage); a linha Soul Linker; o que o roBrowserLegacy copiar; a linha Wizard pelo sexo da própria unidade | Resposta do dono à questão da spec desta revisão (o FR-15 nomeava duas famílias cujas linhas diferem). Um flag na mesma entrada da tabela mantém uma consulta e uma fonte; uma tabela de sexo separada seria uma segunda lista para manter em dia |
| D25 | (Dono, 2026-11-23) Ids de Crusader montado (4022, 4044, 4082, 4083, 4110) tomam a linha 21 ou 14 exatamente como o roBrowserLegacy copia cada um | Sempre 21; sempre 14 | Resposta do dono; a escolha por id e sua fonte vão em `combat-reference.md`; uma correção pela filmagem é uma mudança de tabela |
| D26 | (Dono, 2026-11-23) Dark Collector, Wedding, Xmas, Summer (e os demais jobs de traje): sem linha, `Attack1` pelo padrão | Uma linha por traje copiada do job usado antes | Resposta do dono: normalmente não atacam; o padrão já dá `Attack1`, então nenhum dado é acrescentado |
| D27 | (Dono, 2026-11-23) Ids acima de 4242 são copiados do roBrowserLegacy e aceitos sem teste | Deixá-los de fora até um servidor enviá-los | O dono aceita o risco (spec §6); eles são marcados no código e em `combat-reference.md`, e corrigidos como qualquer lead |
| D28 | (Dono, 2026-11-23) Multi-hit: partes brancas sobre um monstro e vermelhas sobre um jogador; o `Total` só sobre um alvo que não é jogador, no amarelo-esverdeado do número critical (`NumberTotal` em `CombatSettings`, padrão (0.9, 0.9, 0.15)) | Um total sobre um jogador também; um total branco | O dono viu o cliente: o total é amarelo-esverdeado, um acerto em um jogador mostra as partes sozinhas em vermelho. Timeline: nenhum `Total` para um alvo jogador; overlay: cor por tipo. Tarefa T9.7 |
| D29 | (Dono, 2026-11-23) A marca de alvo do FR-16: `OwnCombat.MarkedTarget(now)` e um quad no overlay de combate; um ataque simples a mantém por `TargetMarkSingleMs` após seu golpe, um ataque contínuo até parar | Desenhá-la só a partir de `TargetId` (um ataque simples a perderia imediatamente); um marcador no nível da unidade no presenter | `TargetId` só é definido enquanto o ataque dura, então o tempo do ataque simples precisa de estado em `OwnCombat`; o overlay já desenha imagens sobre as unidades em 950. Sprite e valores vêm da filmagem (T11.2) |
| D30 | (acompanhamento de T11.2, coordenador, 2026-11-23) A marca flutua como a ação 3 de `cursors.act`, a partir de uma tabela de quadros, não um seno; os primeiros valores 0 px / 1.000 ms estavam errados | Sem flutuação (lido de 0,3 s de filmagem); um seno de 9 px | A trilha de `mark_track_22-32-58.json` sobre um poring parado: y 514 em 4,6 a 5,0 s, 527 a 529 em 5,45 a 5,86 s, 515 em 6,66 s, uma flutuação de cerca de 15 px a cada 2,1 s, igual aos 10 px de sprite da ação x 1,5. `TargetMarkBobPixels` 15 é esses 10 px escalados pela razão de tamanho 22 x 15 / 14 x 10 (1,5) |

**Correções de T9.3** (2026-11-23, da filmagem de T0.3 `evidence/T0.3/measured-A.md`, `-B.md`, `-C.md` e das decisões do dono de 2026-11-23; todo valor é uma linha de `combat-reference.md`).

| # | Escolhido | Rejeitado | Por quê |
|---|---|---|---|
| D31 | (Dono, 2026-11-23) Um miss é mostrado **sobre o atacante** (a unidade que errou), tingido como um número sobre ela (branco sobre um monstro, vermelho sobre um jogador); lucky continua sobre o alvo. Um miss pendente nem fere nem segura a morte de ninguém | Sobre o alvo (primeira versão: o plano não dizia qual dos dois) | Filmagem A: o miss de um monstro flutua para cima em branco a partir do monstro, o miss próprio em vermelho a partir do personagem próprio (cerca de 6 amostras; também C). Texto da spec FR-5/FR-6 alterado |
| D32 | (Dono, 2026-11-23) Multi-hit: partes separadas por `MultiHitMs` 100; o `Total` é uma **soma acumulada** desde a primeira parte, um número novo a cada parte e com o número da segunda mão, substituindo o que está sobre aquela unidade; termina igual ao dano do golpe de ambas as mãos. Não sobre um jogador (D28), nenhum para um golpe sem multi-hit dividido. `TotalMs` 2.500, escala 0,6 → 1,5 em 100 ms a cada atualização | Um total com a última parte (primeira versão); atualizar o valor de um total no lugar no overlay | Filmagem C: 549, 1098, depois 1261 com a mão esquerda, cada um um número pequeno novo que cresce, o antigo sumido; partes 6 quadros afastadas (2 amostras). Um número novo por atualização mantém o overlay inalterado (ele lê os números da timeline) e reinicia o crescimento sozinho; a substituição é uma varredura dos números quando um total aparece (raro). Texto da spec FR-5 alterado |
| D33 | O número da flecha de um jogador em **lançamento + `FlightMs` (192 ms) qualquer que seja a distância** (`ProjectileRules.NumberAt`); a flecha ainda é desenhada de lançamento a lançamento + voo | Lançamento + voo (como implementado: um alvo próximo recebia seu número até 170 ms cedo demais) | Filmagem B: 11 quadros (185 ms) do primeiro quadro da flecha ao número a 1,2, 5,3, 7,1 e 13 células; o texto do §4.7 do plano já dizia lançamento + 192, o código e a linha de referência não |
| D34 | Movimento de número e miss da filmagem A: escala 4 → 1 suave (smooth-step) ao longo de `NumberShrinkMs` 400, depois 1; deriva em x 3,1 células, `sin(π t / 2)` (desacelerando); miss 1.500 ms subindo a velocidade constante de 0,4 a 3,5 células; lucky mantém o lead (800 ms, 3,5 → 7) em ajustes próprios (`LuckyMs`, `LuckyHeightStart`, `LuckyHeightEnd`). O sinal da deriva, o arco de altura, o alfa e o intervalo das barras continuam leads | Escala 4 → 0 ao longo da vida, deriva linear de 4 (lead); mudar o lucky junto com o miss | Duas ou mais amostras claras para cada mudança (escala: 1 curva completa e 6 tamanhos finais; deriva: um número de monstro e um de jogador; miss: 2). Lucky tem uma amostra (0,55 s, sem subida), então mantém seu lead, que precisa de ajustes próprios agora que o miss muda. A amplitude do arco não pode ser convertida (uma célula de altura não é mensurável separada de uma célula de chão) |
| D35 | `AttackMotions.HitFrameOf` dá 4 para o chicote (tipo 14), 6 nos demais | 6 para todos (lead) | Filmagem B: o número do chicote 84 ms depois de ele se desenrolar em `attackMT` cerca de 380 (2 amostras); o 5,8 do arco confirma 6. Só o lançamento de um projétil lê o quadro de acerto, então nada visível muda hoje; o número antecipado do chicote contra o momento de acerto do FR-4 fica para a spec (BACKLOG) |
| D36 | O intervalo entre as partes de um multi-hit depende da segunda mão: `MultiHitMs` (100) quando o golpe tem `LeftDamage` > 0, novo `MultiHitNoLeftMs` (200) quando não tem. O total acumulado de D32 e `LeftHandMs` não mudam. Cada parte dividida inicia seu próprio hurt no tempo do seu número, então o hurt segue o novo intervalo sem mais mudanças | 100 para todo multi-hit (D32, T9.3) | roBrowserLegacy `Entity.js` `onEntityAction`: as partes em `attackMT` e `+C/2` (100) com mão esquerda, `+C` (200) sem (`C_MULTIHIT_DELAY` 200). A filmagem C só tem amostras de dual wield (100); o valor sem esquerda é do lead, **sem amostra de filmagem**. Os intervalos são constantes, não escalados pela velocidade de ataque |
| D37 | (Dono, 2026-11-23) T9.4 descartada: sem comparação lado a lado com o cliente original; a evidência são nossas capturas de tela conferidas com as medições da filmagem de T0.3 | Filmar ambos os clientes nos mesmos golpes | O cliente original conecta ao servidor original; adaptar um para o Hercules dá trabalho demais para o ganho |
| D38 | (Bug do dono, 2026-11-24) O segurar do FR-2 também transforma em contínuo um ataque simples cujo golpe já voltou: `OwnCombat.SingleDoneTarget`, lido por `OwnInput` ao lado de `TargetId` | Verificar o segurar só em `TargetId` (como antes); atrasar o pedido simples até o segurar ser decidido | No alcance o golpe volta antes de `HoldAttackMs` (300) e o ataque simples vai a `Idle`, limpando `TargetId`, então o segurar não enviava nada (relato do dono: clicar e segurar nunca atacava sem fim; ctrl clique e `/noctrl` funcionavam). Atrasar o primeiro golpe tornaria lento todo clique simples; um sentar, morte ou outro alvo no meio ainda o limpa |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| A filmagem contradiz vários leads | Todo valor de exibição é um ajuste ou uma linha de tabela; `combat-reference.md` é a lista única; a fase de evidências mede de novo |
| Os números ou barras do original não escalam como suposto (mundo ou tela) | Ambos os posicionamentos passam por uma função por malha (§4.8); decidido pelas tomadas 1 e 10 |
| Um monstro curado até o máximo mantém uma barra (H10: não informado) | O cliente mostra o último informe; a barra some no próximo informe ou quando a unidade sai. Apenas skills de cura. Escrito na doc do pacote; aceito pelo dono, FR-7 alterado (2026-11-22) |
| Cliente adiantado em relação ao servidor em até um passo (PLAN-0010 D36) gera respostas de longe-demais | H4 (o servidor mantém um pedido feito enquanto anda), D4; o critério de sucesso é medido na execução de 20 mortes |
| Entrada do UI Toolkit ao lado do pacote Input System (sem EventSystem no Bootstrap) | Verificado primeiro na tarefa do prompt com um botão em um painel vazio; alternativa: um EventSystem no Bootstrap, registrado aqui. **Verificado (T7.5, Unity 6000.7):** o painel recebe o mouse e o teclado do Input System sem um EventSystem, com dispositivos simulados (`RestartPromptView_TwoButtons`) e com eventos enfileirados nos dispositivos reais no jogo; nenhuma alternativa necessária |
| O `attack_walk_delay` ou `delay_battle_damage` do servidor alterado por configuração | Spec §6: padrões assumidos só onde nada é enviado; ambos só movem o que é mostrado |
| Formas de valor de arma (id de visual ou id de item) erradas para algumas armas | PLAN-0010 D22 vale até agora; armas desconhecidas recuam para mão nua e registram uma linha de trace por valor |
| (FR-15) Uma arma da mão esquerda que a tabela de itens não tem conta como vazia (`Unknown`), então toca o movimento da arma direita ou de mão nua | Mesma regra da exibição (PLAN-0009 §4.11), registrada uma vez por valor; o replay `combat-dual` verifica as facas da captura |

## 10. Rastreabilidade

| FR | Seções do plano | Testes / evidência |
|---|---|---|
| FR-1 | 4.1, 4.2, 4.3 | `WorldSession_CombatReplay_*`, `OwnStatus_*`, `WorldModel_ZeroHpDoesNotKill` |
| FR-2 | 4.1, 4.5, 4.9, 4.10 | `OwnCombat_Click_*` e seguintes; `UnitPicker_*`; verificação ao vivo |
| FR-3 | 4.1, 4.4, 4.5 | `AttackRange_*`, `OwnCombat_Approach_*`; 10 tentativas ao vivo, arco ao vivo |
| FR-4 | 4.2, 4.6, 4.7 (o movimento que o FR-15 escolhe), 4.9 | `CombatTimeline_*`, `UnitClock_FitMs_*`, `AttackMotions_Rows` |
| FR-5 | 4.2, 4.6 | `Blow_From_*`, `CombatTimeline_Kinds` |
| FR-6 | 4.6, 4.8 | `NumberMotion_Table`; as medições de T0.3 (tomadas 1 a 7) |
| FR-7 | 4.2, 4.8 | `CombatOverlay_Bars*`; as medições de T0.3 (tomada 10) |
| FR-8 | 4.1, 4.5, 4.10, 4.11 | `RestartPrompt_*`, `RestartPromptView_*`; verificação ao vivo, build de release |
| FR-9 | 4.2, 4.6, 4.9 | `CombatTimeline_Death*`, `WorldPresenter_DeathAfterHurt`; segundo cliente |
| FR-10 | 4.1, 4.4, 4.5, 4.6, 4.10 | `OwnCombat_PickUp_*`; verificação ao vivo, segundo cliente |
| FR-11 | 4.3, 4.12 | `CombatDebugView_*`; verificação ao vivo; o build de release não contém tipo de dev |
| FR-12 | 4.2, 4.6, 4.8, 4.10 | `Combat_ZeroAllocation_*`, `CombatOverlay_ZeroAllocation_*`; captura do profiler |
| FR-13 | 3, 4.4 a 4.7, 6 | a suíte EditMode e o teste de replay |
| FR-14 | 4.6, 4.7, 4.8 | `ProjectileRules_*`; as medições de T0.3 (tomadas 11 a 13) |
| FR-15 | 3, 4.6, 4.7 (tabela de mãos, tabela de famílias, doc de referência), 7, 8 (D20 a D27) | `JobFamilies_RowJobOf_Table`, `JobFamilies_RowSexOf_SoulReaperMale`, `JobFamilies_IsAssassinFamily_*`, `AttackMotions_JobFamilies_*`, `_TaekwonFamily_*`, `_SoulReaper_*`, `_NoRowJobs_Attack1`, `AttackMotions_Hands_*`, `_ShieldNeverChangesMotion`, `CatalogWeaponTypes_TypeOf_BothHands_*`, `_LeftShieldViewId_IsShield`, `CombatTimeline_AttackNumber_*`, `WorldSession_CombatReplay_DualWield`; `combat-reference.md` "Attack animation" |
| FR-16 | 4.5, 4.8, 8 (D29) | `OwnCombat_Mark_*`, `CombatOverlay_TargetMark_*`; as medições de T0.3 (tomada 17) |
