# PLAN-0015: Skills

| Implements | [spec.md](spec.md) (SPEC-0015; plano escrito antes da aprovação da spec a pedido do responsável, 2026-12-03) | Status | Draft | Audience | Architects, senior devs, AI |
|---|---|---|---|---|---|

> Este arquivo define **como**. `FR-n` refere-se a `spec.md`. Referências normativas: pacotes [INDEX](../0001-networking-core/Packets/INDEX.md), [CATALOG](../0001-networking-core/Packets/CATALOG.md) e [Packet-Implementation.md](../0001-networking-core/Packets/Packet-Implementation.md) (todo doc de pacote do §4.1 é escrito ou alterado no mesmo commit de sua struct); os fatos por trás das tabelas da SPEC-0014: [original-client-skill-data.md](../0014-skill-data/original-client-skill-data.md); valores de exibição do combate (a nova linha de cor de cura): [combat-reference.md](../0011-combat/combat-reference.md); comandos e teclas dev: [devtools-commands.md](../../devtools-commands.md). Reutilizados, sem alteração salvo se o §7 disser o contrário: o modelo de mundo, sessão, personagem próprio, presenter, cursor e linha de comando dev do [PLAN-0010](../0010-world-session/plan.md); regra de alcance, aproximação, `OwnCombat`, `CombatTimeline`, `CombatOverlay` e `QuadMesh` do [PLAN-0011](../0011-combat/plan.md); `EffectSystem` do [PLAN-0012](../0012-effects/plan.md); `ISoundCentre`, `FakeSoundCentre` e escopos de preload do [PLAN-0013](../0013-audio/plan.md); `SkillDatabase` do [PLAN-0014](../0014-skill-data/plan.md) §4.2. Problemas de spec encontrados ao escrever este plano estão listados no §9 (R1 a R9) e precisam de decisão humana antes das tarefas que condicionam.

## 1. Restrições e premissas

Satisfaz FR-1 a FR-21 (regras básicas).

- **Nenhuma biblioteca de terceiros nova.** UI Toolkit, Input System e Addressables estão no manifest.
- **O código vence este plano em uma assinatura** (como PLAN-0010 §1, PLAN-0011 §1): uma diferença é anotada antes no §8.
- **Núcleo puro, componentes finos** (PLAN-0010 D1, PLAN-0011 §1): o modelo de skills, as regras de skills próprias, as escolhas de movimento e resultado, os momentos de efeitos e sons, os preloads e os ganchos são C# puro em `Uninarok.World`, testados sem cena, servidor ou áudio (FR-19). Os componentes apenas desenham e leem input.
- **Todo valor específico de skill vem de `SkillDatabase`** (SPEC-0014): linhas de movimento, linhas de efeito, partes de efeito com seus cues e temporização, textos de recusa, constantes da barra de cast, flags. Este plano não mantém nenhum. Mantém apenas valores de engenharia (tamanhos de pool, tempos de watchdog), em `SkillSettings`, nenhum por skill (D12 lista os dois nomes de regra que mantém).
- **Dois tempos** (PLAN-0011 D2): o modelo muda quando um pacote chega; o que é mostrado depois (fim de cast, momentos de acerto, partes de efeito, sons de parte) é agendado no relógio do servidor (`ServerClock.Now`, `ServerClock.Diff`).
- **Apenas thread principal** para tudo, API Unity incluída (§5).
- **Fatos do Hercules** (`Hercules-2026.09/src/map`, lido em 2026-12-03) além dos do spec §6:

| # | Fato | Onde | Efeito aqui |
|---|---|---|---|
| S1 | A lista de skills `0x010F` é enviada apenas quando `sd->state.connect_new` está definido: o primeiro `LoadEndAck` após conectar a um map server. Um warp dentro do mesmo map server **não envia nova lista** | `clif_parse_LoadEndAck` (`clif.cpp` 11405-11408) | A lista é mantida entre mapas de um mesmo map server (D3; problema de spec R1) |
| S2 | Registros de `0x010F`, `0x0111`: `id u16, inf i32, level u16, sp u16, range2 u16, name 24B, upFlag u8` (37 bytes; a variante `level2` é apenas RE/Zero). `0x07E1`: `id u16, inf i32, level u16, sp u16, range2 u16, upFlag u8`. Remoção `0x0441`: `id u16`. Skills além de 8.192 bytes e `WE_CALLPARTNER` vêm como `0x0111` + `0x07E1` logo após a lista | `clif_playerSkillToPacket`, `clif_skillinfoblock`, `clif_skillinfo`, `clif_deleteskill`; `packets_struct.h` `SKILLDATA` | §4.1, §4.2 |
| S3 | O tipo de alvo é o conjunto de bits de `inf`: `0x01` ataque (unidade, ofensiva), `0x02` chão, `0x04` si mesmo, `0x10` suporte (unidade), `0x20` alvo trap; 0 passiva. O pedido de uma skill de si mesmo é forçado sobre o lançador pelo servidor | `skill.h` 103-108; `clif_useSkillToIdReal` 13571 | §4.2 `SkillTarget` (D11) |
| S4 | Fora do alcance, um pedido de skill é **descartado sem resposta** (nem `0x0139`, nem `0x0110`); um pedido feito andando e fora de `range − 1` é mantido e executado no próximo passo (como H4 da SPEC-0011). O servidor nunca anda um jogador até o alcance da skill | `unit_skilluse_id2` (`unit.cpp` 1627-1646), `unit_skilluse_pos2` | Watchdog de resposta em vez de uma resposta de muito longe (D4; problema de spec R2) |
| S5 | Início de cast `0x0B1A` (29): `srcId, dstId u32, x, y u16, skillId u16, element u32, delayTime u32, disposable u8, attackMT u32` (`attackMT` sempre 0). Casts no chão têm `dstId` 0; casts em si mesmo têm `dstId` = `srcId` | `clif_useskill`; `packets_struct.h` 3953 | §4.1, §4.3 |
| S6 | O cancelamento de cast é `ZC_DISPEL 0x01B9` (`id u32`) | `clif_skillcastcancel` | FR-10 |
| S7 | Dano de skill `0x01DE` (33): `SKID u16, AID, targetID, startTime u32, attackMT, attackedMT i32, damage i32, level i16, count i16, action i8`. O tipo 6 é sempre enviado como 8 (multi-hit). **`0x0115` nunca é enviado** (`clif_skill_damage2` está sob `#if 0`) | `clif_skill_damage` (`clif.cpp` 5923-5982, 5986) | `Blow.FromSkill` (§4.4); `0x0115` não implementado (problema de spec R4) |
| S8 | Uso sem dano `0x09CB` (17): `SKID u16, level i32, targetAID, srcAID u32, result i8`. `level` é a **quantidade de cura** para `AL_HEAL`, `AB_HIGHNESSHEAL`, `SU_TUNABELLY`, `HLIF_HEAL` (também Sanctuary, enviado como `AL_HEAL`), o nível da skill para toda outra skill | `clif_skill_nodamage`; `skill.cpp` 6955-6997 | Números de cura precisam de um fato por skill que a SPEC-0014 não tem (problema de spec R3) |
| S9 | Uso no chão `0x0117` (18): `SKID u16, AID u32, level, x, y i16, startTime u32` | `clif_skill_poseffect` | FR-5, FR-14 chão |
| S10 | Entrada de unidade de skill `0x09CA` (variável, 23 enviados): `len, AID, creatorAID u32, x, y i16, job i32 (tipo de unidade), RadiusRange i8, isVisible u8, level u8`; Graffiti usa `0x01C9` (não tratado, BACKLOG); remoção `ZC_SKILL_DISAPPEAR 0x0120` (`id u32`) | `clif_getareachar_skillunit`, `clif_skill_delunit`; `packets_struct.h` 1457 | FR-15 |
| S11 | Recusa `0x0110` (14): `skillId u16, btype i32, itemId i32, flag u8, cause u8`. `display_skill_fail` pode suprimi-las; `SKILLINTERVAL` é enviado apenas com `@showdelay` ligado (padrão ligado) | `clif_skill_fail` | FR-13 |
| S12 | Cooldown por skill `0x043D` (8): `SKID u16, DelayTM u32`, apenas com `display_status_timers`. O **delay pós-cast** (`canact_tick`) é enviado como mudança de status `0x0983` com o ícone `SI_POSTDELAY` (46), `Total`/`Left` = o delay, também apenas com `display_status_timers` | `skill_blockpc_start_`; `skill_castend_id` 6618-6626; `clif_status_change_sub`; `db/constants.conf` | O §4.1 lê `0x0983` apenas para o ícone 46 (D10; problema de spec R4) |
| S13 | Body Relocation move o lançador com `ZC_HIGHJUMP` (`clif->snap`, `0x08D2`: `id u32, x, y i16`); Shadow Jump com `0x01FF` (slide); knock-back com `0x01FF` | `skill.cpp` 12739-12753 | Fast move (§4.4); `0x08D2` adicionado (problema de spec R4) |
| S14 | Bloqueio de andar: `unit_can_move` recusa enquanto `skilltimer` corre, exceto `LG_EXEEDBREAK`, uma skill com `FreeCastNormal`/`FreeCastReduced`, ou `SA_FREECAST` aprendida para uma skill que não é de guild; monstros nunca | `unit.cpp` 1233-1244 | FR-11 (§4.3) |

- **Configurações do servidor que mudam o que o cliente vê** (verificadas no T0.4 no servidor do responsável): `display_status_timers` (S12), `display_skill_fail` (S11), `skill_add_range` (folga de alcance no fim do cast), `@showdelay`. Com `display_status_timers` desligado nenhum delay é conhecido antes de uma recusa; o plano então mostra apenas a recusa (FR-13 "o servidor envia").
- **Fase 0** ([tasks.md](tasks.md)): **T0.1** todo pacote do §4.1 contra `packets_struct.h`, `clif.cpp`, a tabela de comprimentos `packets2022_len_main.h` e uma captura; **T0.2** as gravações do §6.2 e as linhas do plugin; **T0.3** `sprite/cursors.act` ação 10 (frames, tempo de frame, hot spot) como o cursor de alvo (FR-4), e a contagem de frames da ação `Cast` (12) em três corpos; **T0.4** as configurações do servidor acima. T0.2 e T0.4 precisam do servidor do responsável; as fases de código não esperam por elas.

## 2. Arquitetura

Satisfaz FR-1 a FR-21.

```mermaid
flowchart LR
    Packets["pacotes de skill (§4.1)"] --> Session["handlers de WorldSession"]
    Session --> Skills["SkillState: OwnSkills, SkillCasts, SkillUnits (modelo)"]
    Session --> Use["OwnSkillUse (regras próprias)"]
    Session --> STL["SkillTimeline (movimentos, resultados, momentos)"]
    DB["SkillDatabase (SPEC-0014)"] -.-> Use
    DB -.-> STL
    STL --> CT["CombatTimeline (SPEC-0011): + movimentos Cast, SkillUse, números de cura"]
    STL --> Moments["SkillMoments: partes de efeito, sons de parte"]
    Moments --> FX["ISkillEffects"]
    Moments --> Snd["ISoundCentre (SPEC-0013)"]
    Pre["SkillPreloads"] --> Snd
    Skills --> Pre
    STL -- "SkillEvent (FR-16)" --> Hooks["listeners: testes, HUD"]
    subgraph View["Uninarok.World.View / .UI"]
        Player["SkillEffectPlayer : ISkillEffects (EffectSystem, carriers)"]
        Stage["PresenterSkillStage : ISkillStage"]
        Bars["CastBarOverlay (QuadMesh)"]
        Labels["SkillLabelsView (UI Toolkit)"]
        Input["OwnInput + SkillCursor"]
    end
    FX -.implements.-> Player
    Input --> Use
    Use --> Out["USE_SKILL_TO_ID 0x0438, USE_SKILL_TO_POS 0x0366, REQUEST_MOVE"]
    Bars -. read .-> Skills
    Labels -. read .-> STL
```

**Por frame**, em `WorldBootstrap.LateUpdate` (ordem 10): `WorldModel.Advance(now)` → `OwnCombat.Tick(now)` → **`OwnSkillUse.Tick(now)`** → **`SkillTimeline.Advance(now)`** (fins de cast, ganchos de acerto, inícios de partes de efeito, sons de parte, tudo devido até `now`) → `CombatTimeline.Advance(now)` → `RestartPrompt.Update()` → `WorldPresenter.Sync` → **`SkillEffectPlayer.Advance(now)`** (move os carriers para as posições mostradas). Depois da câmera e das unidades: `CombatOverlay` (950) e **`CastBarOverlay` (955)**, **`SkillLabelsView` (960)**. `SkillTimeline.Advance` roda antes de `CombatTimeline.Advance` para que um movimento que ele inicia neste frame seja mostrado neste frame.

**Fluxo de dados de um Fire Bolt** (FR-7, FR-8, FR-12, FR-14, FR-16, FR-20):

```mermaid
sequenceDiagram
    participant S as Server
    participant W as WorldSession
    participant T as SkillTimeline
    participant C as CombatTimeline
    participant M as SkillMoments
    S->>W: 0x0B1A cast (src, dst, skill, element, delay)
    W->>T: OnCast: SkillCasts.Begin, virar lançador, movimento StartCast, gancho CastStart
    T->>M: papel casting + aura + lock-on (em loop até o fim do cast)
    T->>T: preload dos cues da skill (FR-21)
    Note over T: em At + delay: gancho CastEnd, efeitos de casting param, papel release
    S->>W: 0x01DE dano (count 5)
    W->>T: OnSkillDamage: gancho Used, papel caster, papel travelling (chega no acerto)
    T->>C: AddSkillBlow (movimento SkillUse, números em attackMT + i × 200)
    T->>M: papel before-hit em acerto − 200, papéis target e each-hit em cada acerto
    Note over T: em cada momento de acerto: gancho Hit
```

## 3. Assemblies e layout de arquivos

Satisfaz FR-1 a FR-21 (posicionamento), FR-2, FR-17 (guarda de dev).

| Assembly | Caminho | Conteúdo |
|---|---|---|
| `Uninarok.Networking` (alterado) | `Assets/Scripts/Networking/Runtime/Packets/In/Map/`, `.../Out/Map/` | os pacotes do §4.1; `PacketIds` |
| `Uninarok.World` (alterado; **+ refs `Uninarok.SkillData`, `Uninarok.Audio`**, D1) | `Assets/Scripts/World/Skills/` | `OwnSkills`, `OwnSkill`, `SkillTarget`, `SkillCasts`, `SkillCast`, `SkillUnits`, `SkillUnit`, `SkillEvent`, `OwnSkillUse`, `SkillTimeline`, `SkillMoments`, `ISkillEffects`, `ISkillStage`, `SkillPreloads`, `SkillRules`, `SkillSettings` |
| | `Assets/Scripts/World/Combat/` | `RangeApproach` (extraído de `OwnCombat`, D9); `CombatTimeline`, `Blow`, `OwnCombat`, `CombatSettings` (acréscimos) |
| | `Assets/Scripts/World/` | `WorldSession`, `WorldModel` (`Glide`), `OwnCharacter` (bloqueio de andar), `Entity` (sem alteração) |
| `Uninarok.Units` (alterado) | `Assets/Scripts/Units/` | `UnitClock.Frozen`, `UnitView.PlayFrozen`, fatia de frames de `UnitView.PlayFor` (§4.5) |
| `Uninarok.Effects` (alterado apenas se R7 for decidido "sim") | `Assets/Scripts/Effects/Playback/` | `EffectSystem.SetPose` (§4.7, D7) |
| `Uninarok.World.View` (alterado; **+ refs `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Effects`**) | `Assets/Scripts/World/View/Skills/` | `SkillEffectPlayer`, `PresenterSkillStage`, `CastBarOverlay`, `SkillCursor`, `SkillUnitMarkers`; `OwnInput`, `MouseCursor`, `WorldPresenter`, `WorldBootstrap`, `QuadMesh` (público, D8) (mudanças) |
| `Uninarok.World.UI` (alterado; + `Uninarok.SkillData`) | `Assets/Scripts/World/UI/` | `SkillLabelsView` (UI Toolkit) |
| `Uninarok.World.Dev` (alterado; + `Uninarok.SkillData`) | `Assets/Scripts/World/Dev/` | `SkillDevCommands` (`/skill`, `/skills`), `SkillListView`, `SkillDebugView` (F7) |
| Testes | `Assets/Tests/EditMode/World/Skills/` (`Uninarok.World.Tests`, + `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Audio.Testing`); `EditMode/Networking/`; `EditMode/Units/`; `PlayMode/World/Skills/` (`Uninarok.World.PlayTests`, mesmos acréscimos) | §6 |
| Plugin do Hercules (ferramenta dev) | `Hercules-2026.09/src/plugins/uninarok_pathdump/` | linhas de unidades de skill e linhas de SP e delay próprios (§6.2) |

Dados: `Assets/Settings/World/SkillSettings.asset` (§4.10; referenciado por `WorldBootstrap.Skills`); `Assets/UI/SkillLabels.uss` (rótulos); docs de pacotes em `docs/specs/0001-networking-core/Packets/In/MapServer/` e `Out/MapServer/`; `docs/specs/0015-skills/fixtures/` e `evidence/`; linhas de `docs/devtools-commands.md` (§4.11).

## 4. Contratos dos componentes

### 4.1 Pacotes

Satisfaz FR-1, FR-3, FR-4, FR-5, FR-7, FR-10, FR-12, FR-13, FR-15, FR-16.

Tamanhos de `packets2022_len_main.h`; cada um conferido no T0.1 antes de sua struct ser escrita; seu doc é escrito no mesmo commit (regras do Packet-Implementation.md: `readonly struct`, construtor de payload, sem alocação para pacotes quentes).

| Dir | ID | Struct | Tamanho | Quente | Doc | Layout após o ID |
|---|---|---|---:|---|---|---|
| in | `0x010F` | `SKILL_LIST` | var | frio | novo | `len u16`, registros de 37 (S2); aloca seu array de registros (frio, como `INVENTORY_LIST_NORMAL`) |
| in | `0x0111` | `SKILL_ADD` | 39 | frio | novo | um registro (S2) |
| in | `0x07E1` | `SKILL_UPDATE` | 15 | frio | novo | `id, inf, level, sp, range, upFlag` |
| in | `0x0441` | `SKILL_REMOVE` | 4 | frio | novo | `id u16` |
| in | `0x0B1A` | `SKILL_CAST` | 29 | sim | novo | S5 |
| in | `0x01B9` | `SKILL_CAST_CANCEL` | 6 | morno | novo | `id u32` |
| in | `0x01DE` | `SKILL_DAMAGE` | 33 | sim | novo | S7 |
| in | `0x09CB` | `SKILL_NO_DAMAGE` | 17 | sim | novo | S8 |
| in | `0x0117` | `SKILL_GROUND` | 18 | morno | novo | S9 |
| in | `0x09CA` | `SKILL_UNIT_ENTRY` | var (23) | sim | existe | S10; fixo de 23 verificado, outros comprimentos rejeitados com um aviso |
| in | `0x0120` | `SKILL_UNIT_REMOVE` | 6 | sim | novo | `id u32` |
| in | `0x0110` | `SKILL_REFUSED` | 14 | morno | novo | S11 |
| in | `0x043D` | `SKILL_COOLDOWN` | 8 | frio | novo | `skill u16, ms u32` |
| in | `0x0983` | `STATUS_CHANGE` | 29 | morno | novo | `index u16, AID u32, state u8, Total i32, Left i32, val1..3 i32`; apenas o índice 46 (`SI_POSTDELAY`) para o id próprio é usado (D10) |
| in | `0x08D2` | `UNIT_SNAP` | 10 | morno | novo | `id u32, x, y i16` (S13) |
| out | `0x0438` | `USE_SKILL_TO_ID` | 10 | morno | existe | `level u16` em 2, `skill u16` em 4, `target u32` em 6 |
| out | `0x0366` | `USE_SKILL_TO_POS` | 10 | morno | existe | `level` em 2, `skill` em 4, `x` em 6, `y` em 8 |

`0x0115` recebe uma nota no catálogo: nunca enviado nesta versão (S7). Pacotes quentes: testes `_ZeroAllocation1000Decodes` como na SPEC-0011.

### 4.2 Modelo de skills: `OwnSkills`, `SkillCasts`, `SkillUnits`

Satisfaz FR-1, FR-7 (estado de cast), FR-10, FR-13 (delays), FR-15.

```csharp
namespace Uninarok.World
{
    public enum SkillTarget : byte { Passive, Self, Unit, Ground }                 // de inf (S3, D11)
    public readonly struct OwnSkill
    {
        public readonly int Id, Level, Sp, Range, Inf; public readonly bool Upgradable;
        public SkillTarget Target { get; }      // Ground > Self > Unit (ataque, suporte, trap) > Passive
        public bool IsSupport { get; }          // inf & 0x10
    }
    public sealed class OwnSkills                                                 // de WorldSession, mantido entre mapas (D3)
    {
        public int Count { get; }  public int Version { get; }                    // Version sobe a cada mudança (FR-21)
        public ref readonly OwnSkill this[int index] { get; }
        public bool TryGet(int skillId, out OwnSkill skill);
        public uint DelayUntil { get; }                                           // fim do delay pós-cast, hora do servidor; 0 nenhum
        public bool TryGetCooldown(int skillId, out uint until);
        public bool HasFreeCast { get; }                                          // definido por OwnSkillUse a partir do catálogo (D12)
        internal void Replace(in SKILL_LIST p); internal void Upsert(in OwnSkill s); internal void Remove(int skillId);
        internal void SetDelay(uint until); internal void SetCooldown(int skillId, uint until); internal void Reset();
    }

    public struct SkillCast { public uint CasterId, TargetId; public int SkillId, Level, Element, CastMs; public short X, Y; public uint Starts, Ends; public int Generation; public bool Active; }
    public sealed class SkillCasts                                                // por slot do modelo (array fixo, verificado por geração)
    {
        public SkillCasts(int slots);
        public ref readonly SkillCast Of(int slot);
        public bool OwnCasting(uint now);                                         // cast próprio com tempo de cast em andamento
        internal void Begin(int slot, in SkillCast cast); internal void End(int slot); internal void Clear();
    }

    public struct SkillUnit { public uint Id, CreatorId; public int UnitType, Radius, Level; public short X, Y; public bool Visible; public int Version; }
    public sealed class SkillUnits                                                // por mapa; endereçamento aberto id → índice, capacidade fixa
    {
        public SkillUnits(int capacity = 1024);
        public int Count { get; } public ref readonly SkillUnit this[int index] { get; }
        public bool TryGet(uint id, out int index);
        internal int Upsert(in SKILL_UNIT_ENTRY p); internal bool Remove(uint id, out SkillUnit removed); internal void Clear();
    }
}
```

- **Lista de skills** (FR-1): `SKILL_LIST` substitui a lista; `SKILL_ADD` e `SKILL_UPDATE` fazem upsert (nível, SP, alcance, inf, upgradable enviados); `SKILL_REMOVE` remove. Nomes e ícones nunca são armazenados; `OwnSkillUse` confere cada novo id uma vez contra `SkillDatabase.TryGetSkill` e registra **um aviso por id ausente** (`[Skills] skill id N is not in the skill catalog`). Mantida entre mapas de um mesmo map server (S1, D3); `Reset` quando `WorldSession` reinicia `_entered` (novo personagem, login). Uma troca de map server envia uma nova lista, que a substitui.
- **Delays** (FR-13): `STATUS_CHANGE` índice 46 para o id próprio com `state` 1 → `SetDelay(now + Left)`, `state` 0 → `SetDelay(0)`; `SKILL_COOLDOWN` → `SetCooldown(skill, now + ms)`. Terminados por tempo (sem subtração no cliente de nada mais).
- **Casts** (FR-7, FR-10): `SKILL_CAST` com `delayTime > 0` → `Begin` no slot do lançador (`Ends = now + delay`); terminado por `SKILL_CAST_CANCEL`, por um pacote de uso do mesmo lançador (`SKILL_DAMAGE`, `SKILL_NO_DAMAGE`, `SKILL_GROUND`, `UNIT_SNAP` de um fast move), por tempo, pelo sumiço ou morte do lançador, por `EndMap`. Um novo cast substitui um antigo.
- **Unidades de skill** (FR-15): a entrada faz upsert no lugar (uma entrada reenviada atualiza célula, visibilidade, nível); a remoção apaga; `EndMap` limpa. Unidades ocultas (`isVisible` 0) são mantidas e não desenhadas. Não são entidades do array de unidades de `WorldModel` (seriam selecionadas e desenhadas como unidades, D13); vivem ao lado dele no `SkillUnits` do mapa, de propriedade de `WorldSession` junto com o modelo.
- `WorldModel.Checksum` não muda; `SkillUnits.Checksum()` existe para os testes de replay.

### 4.3 Uso de skill próprio: `OwnSkillUse`, bloqueio de andar

Satisfaz FR-2 (escolha), FR-3, FR-4, FR-5, FR-11, FR-13.

```csharp
public enum SkillUseState : byte { Idle, Armed, Approaching, Requested }
public enum SkillUseResult : byte { Sent, Armed, Approaching, NotInGame, Dead, Sitting, Casting, Delay, NotLearned, LevelTooHigh, Passive, NotAllowedTarget, NoPath, NoData }

public sealed class OwnSkillUse
{
    public SkillUseState State { get; }  public int ArmedSkill { get; }  public int ArmedLevel { get; }  public SkillTarget ArmedTarget { get; }
    public SkillUseResult Choose(int skillId, int level = 0);       // FR-2..FR-5: si mesmo → pede agora; unidade/chão → Armed; 0 = nível aprendido
    public SkillUseResult UseOnUnit(uint id, bool shift);           // clique em uma unidade enquanto Armed (FR-4)
    public SkillUseResult UseOnCell(int x, int y);                  // clique em uma célula enquanto Armed (Ground) (FR-5)
    public void Cancel();                                           // clique direito, Esc, sentar, morte, troca de mapa: desarma, não envia nada
    public bool WalkLocked(uint now);                               // FR-11
    public void Tick(uint now);
    internal void OnCast(in SKILL_CAST p, uint now); internal void OnUse(uint casterId, int skillId, uint now);
    internal void OnRefused(in SKILL_REFUSED p, uint now);
}
```

- **Disponibilidade** (FR-3, FR-4 "nenhum pedido que o servidor recusaria"): fora do jogo, morto, sentado, cast próprio em andamento (`SkillCasts.OwnCasting`), delay pós-cast ou cooldown da skill em andamento (`OwnSkills.DelayUntil`, `TryGetCooldown`), nível 0 → nada é enviado, o resultado diz por quê. Um nível acima do aprendido é recusado (`LevelTooHigh`); uma skill passiva é recusada (`Passive`).
- **Si mesmo** (FR-3): `Choose` envia `USE_SKILL_TO_ID(level, skill, ownId)` de imediato; o cursor nunca é tocado.
- **Unidade** (FR-4): `Choose` → `Armed`. `UseOnUnit`: alvo permitido por `SkillRules.Allows(skill, kind, isOwn, shift)`: ofensiva (bit de ataque de `inf`) → um monstro vivo; suporte (`inf & 0x10`) → o personagem próprio ou outro jogador vivo, um monstro apenas com `shift`; qualquer outra coisa → `NotAllowedTarget`, ainda armada. Skills com alvo trap não têm alvo clicável nesta spec (unidades de skill não são selecionadas) e respondem `NotAllowedTarget` (R9).
- **Alcance e aproximação** (FR-4, FR-5): `AttackRange.CanStrike(pathfinder, célula própria, célula do alvo, alcance da skill, targetWalks)` (SPEC-0011 §4.4, o `battle_check_range` do servidor, S4). No alcance → enviar. Senão `RangeApproach.Walk(...)` (D9): a mesma regra de caminho de `OwnCombat` (primeira célula do caminho A* da qual um alvo parado está no alcance; ocupada → a próxima; longo demais → a célula aceita mais distante anterior), estado `Approaching`; `Tick` envia assim que a célula própria do servidor está no alcance, também enquanto anda (S4), e anda de novo quando o alvo se moveu ou o andar terminou, no máximo a cada `SkillSettings.ApproachRepeatMs`. Alvo ausente ou morto → `Idle`.
- **Watchdog de resposta** (D4, S4; substitui a "resposta de muito longe" da spec, R2): depois de um pedido o estado é `Requested` até o servidor responder pelo id próprio com um cast (`SKILL_CAST`), um uso (`SKILL_DAMAGE`, `SKILL_NO_DAMAGE`, `SKILL_GROUND`) ou uma recusa (`SKILL_REFUSED`). Sem resposta dentro de `SkillSettings.ReplyWatchMs` (primeiro valor 600; o T0.2 mede o round trip): no alcance → pedir mais uma vez; fora do alcance → aproximar com um alcance uma célula mais estrito para esse alvo (`caution`, como PLAN-0011 D4); depois de `SkillSettings.ReplyRetries` (2) → `Idle`, uma linha info. Assim um alvo nunca é recusado por distância mais de uma vez (spec §5).
- **Interação com combate**: um pedido de skill enviado chama `OwnCombat.Cancel()` (o servidor para o ataque, `unit.cpp` 1650); `OwnCombat.Attack` e um andar no chão chamam `OwnSkillUse.Cancel()` quando uma skill está armada ou em aproximação.
- **Bloqueio de andar** (FR-11, S14): `WalkLocked(now)` é true enquanto o cast próprio com tempo de cast corre, a menos que: as flags de catálogo da skill tenham `FreeCastNormal` ou `FreeCastReduced`; ou `OwnSkills.HasFreeCast` e a skill não seja `Guild`. `OwnCharacter.RequestWalk` e `WalkFor` retornam o novo `WalkRequestResult.Casting` sem enviar enquanto bloqueado; `RequestWalk` então não muda nada (sem cancelar combate, sem cancelar cast). Com o bloqueio desligado o andar é enviado e as posições vêm do servidor como sempre. `LG_EXEEDBREAK` é coberto pela linha de flags autorada da SPEC-0014 (PLAN-0014 D12). Monstros nunca são bloqueados pelo cliente (suas posições são as do servidor).
- **Recusas** (FR-13): `SKILL_REFUSED` para o personagem próprio → `Idle`, nada armado, o cast próprio (se houver) terminado; texto = `SkillDatabase.TryGetRefusal(cause)` e então `Text(message, preferred)`, senão `"skill failed (cause N)"`; uma linha info `Debug.Log` `[Skills] <skill name>: <text>`; o texto é mostrado sobre o personagem próprio por `SkillLabelsView` (D17, R6) e listado pelo HUD. O SP nunca é tocado pelo cliente (FR-13): `OwnStatus` o toma de `PARAMETER_CHANGE` como hoje.
- **Regras como funções puras** (`SkillRules`, teste primeiro): `TargetOf(inf)`, `Allows(...)`, `WalkLocked(...)`, `CasterKindOf(EntityKind, job, IJobRows)` (Doram = job da linha 4218, PLAN-0011 §4.7), `UseHoldMs(attackMs, minMs)`.

### 4.4 Timeline de skills: `SkillTimeline`

Satisfaz FR-6, FR-7, FR-8, FR-9, FR-10, FR-12, FR-14, FR-16.

```csharp
public enum SkillEventKind : byte { CastStart, CastEnd, CastCancel, Used, Hit, GroundUsed, UnitAppeared, UnitRemoved, Refused }
public readonly struct SkillEvent
{
    public readonly SkillEventKind Kind; public readonly uint At;               // hora do servidor para a qual o evento é anunciado
    public readonly int SkillId, Level; public readonly uint CasterId, TargetId; public readonly short X, Y;
    public readonly int CastMs, Element, MotionMs, Damage; public readonly short Hits, HitIndex;
    public readonly uint UnitId; public readonly int UnitType; public readonly byte Cause;
    public readonly SkillAction MotionUsed; public readonly int EffectRowSkill;  // HUD (FR-17)
}
public delegate void SkillEventHandler(in SkillEvent e);

public sealed class SkillTimeline
{
    public SkillTimeline(SkillSettings settings, int slots, int pending = 2048);
    public void Use(WorldModel model, SkillUnits units, SkillCasts casts, CombatTimeline combat);
    public void UseData(SkillDatabase db, IJobRows jobs);                       // db nulo: apenas modelo, um aviso
    public SkillMoments Moments { get; }
    public event SkillEventHandler Event;                                        // FR-16
    public ReadOnlySpan<OverheadLabel> Labels { get; }                           // FR-9 nomes, FR-13 texto de recusa
    internal void OnCast(in SKILL_CAST p, uint now);  internal void OnCancel(uint id, uint now);
    internal void OnDamage(in SKILL_DAMAGE p, uint now);  internal void OnNoDamage(in SKILL_NO_DAMAGE p, uint now);
    internal void OnGround(in SKILL_GROUND p, uint now);  internal void OnUnit(int index, bool appeared, in SkillUnit u, uint now);
    internal void OnRefused(in SKILL_REFUSED p, uint now);  internal bool OnPositionJump(uint id, int x, int y, uint now);
    public void Advance(uint now);  public void Clear();
}
```

- **Início de cast** (FR-6, FR-7, FR-8, FR-9): lançador conhecido → ele se vira para a célula do alvo ou da célula (`Model.Turn`, `OwnCharacter.DirectionTo`), como o `Strike` do PLAN-0011 vira. `delayTime > 0`: `SkillCasts.Begin`; para jogadores e dorams `CombatTimeline.StartCast(slot, motion.Cast, now, delay)` (frame 0 mantido durante todo o cast, FR-6; monstros não mantêm pose). Gancho `CastStart`. Aparência de cast por `SkillMoments`: as refs `Casting` da linha da skill, mais a aura de cast `CastAura(element)` a menos que `HideCastAura`, mais `LockOnEffect` na unidade alvo ou `CellMarkerEffect` na célula alvo, todos em loop e terminados no fim do cast ou cancelamento. Rótulo de nome (FR-9): apenas jogadores, não `HideName`, `"<DisplayName> !!"` por `SkillNameSeconds`; para uma skill sem tempo de cast o rótulo começa em seu pacote de uso. Preload no início do cast (FR-21, §4.8).
- **Barra de cast** (FR-7): sem estado próprio; `CastBarOverlay` desenha todo `SkillCast` ativo com `CastMs > 0` cuja skill não seja `HideCastBar`, preenchimento = `(now − Starts) / CastMs`.
- **Auto Counter** (FR-8, D12): um uso da skill cujo `IdName` de catálogo é `KN_AUTOCOUNTER` mantém seu movimento de uso por `AutoCounterStanceMs` (constante da SPEC-0014) em vez de `UseHoldMs`, e nunca mostra barra (sua linha define `HideCastBar`).
- **Fim de cast** (FR-10): em `Ends` (por `Advance`), ou antes, no pacote de uso do lançador (então `CastEnd` é disparado antes de `Used`), ou no cancelamento (`CastCancel`). Barra, pose de cast, aura, lock-on, marcador e efeitos de casting terminam então (`SkillMoments.EndGroup`); o papel `Release` começa em um fim normal. Um cancelamento próprio: uma linha info `Debug.Log`.
- **Uso** (FR-6, FR-12): movimento = `SkillDatabase.Motion(skill, casterKind)` (nunca falha; linha padrão quando não há). `SKILL_DAMAGE` → `Blow.FromSkill(p, now)` (mesmos tipos de `Blow.From`, S7) → `Model.Strike` (alvo, direção) → `CombatTimeline.AddSkillBlow(blow, motion, holdMs)`: o lançador toca `SkillUse` (ação de uso uma vez; `Attack` esticada para `attackMT` com o número de ataque do job como na SPEC-0011; outras no próprio ritmo; uma fatia quando `SliceCount > 0`; mantida até `max(attackMT, UseHoldMinMs)`; `None` → sem movimento), números e danos exatamente como um golpe da SPEC-0011 (acerto em `At + attackMT`, parte `i` em `+ i × MultiHitNoLeftMs`, dividido como no FR-5, miss, endure; sem projétil). Um gancho `Used` por lançador por `startTime` do pacote (uma skill de área envia um pacote por alvo: `Used` uma vez, `Hit` por alvo). `SKILL_NO_DAMAGE` com `result` 1 → movimento `SkillUse` do lançador (`attackMT` 0 → manter `UseHoldMinMs`), gancho `Used`, papel `Success` no alvo; números de cura (verdes, mesmo tamanho e arco, `NumberKind.Heal`) apenas para skills marcadas como skills de quantidade de cura (**condicionado por R3**). `SKILL_GROUND` → movimento do lançador, gancho `GroundUsed`, papel `Ground` na célula (FR-5, FR-14).
- **Fast move** (FR-6, FR-12, S13): quando a linha de movimento do lançador tem `FastMove`, o próximo `UNIT_SNAP` ou `UNIT_SLIDE` desse lançador dentro de `SkillSettings.FastMoveWindowMs` de seu cast ou uso é mostrado com `WorldModel.Glide(id, x, y, now, durationMs)` (célula do servidor de imediato, posição mostrada movendo-se durante o tempo do movimento de uso) em vez de um salto. O knock-back (`UNIT_SLIDE` de um alvo) permanece um salto para a célula do servidor (SPEC-0010).
- **Ganchos** (FR-16): disparados de forma síncrona, em ordem de evento, com ids do servidor, a partir do handler de pacote (início de cast, cancelamento, usada, uso no chão, unidade surgida e removida, recusada) ou de `Advance` (fim de cast por tempo, cada acerto em seu momento de acerto). Sem alocação (struct `in`). Um listener que lança exceção é registrado e os outros ainda rodam.
- **Armazenamento**: ganchos de acerto pendentes e rótulos em arrays fixos com remoção por troca; cheio → o mais antigo é descartado, um aviso por sessão (como `CombatTimeline`).

### 4.5 Movimentos em `CombatTimeline`, `Units` e o presenter

Satisfaz FR-6.

```csharp
// Uninarok.World (CombatTimeline.cs, acréscimos)
public enum MotionKind : byte { None, Attack, Hurt, PickUp, Standby, Cast, SkillUse }       // Cast, SkillUse acrescentados
public struct UnitMotion { /* existente */ public SkillAction Action; public byte SliceFirst, SliceCount; public int PlayMs; }  // PlayMs 0: ritmo próprio
public enum NumberKind : byte { Normal, Critical, Miss, Lucky, Total, Heal }                // Heal acrescentado
public sealed partial class CombatTimeline
{
    public void StartCast(int slot, SkillAction action, uint starts, int castMs);
    public void AddSkillBlow(in Blow blow, in SkillMotion motion, int holdMs);
    public void StartSkillUse(int slot, in SkillMotion motion, uint starts, int attackMs, int holdMs);
    public void AddHeal(uint targetId, int amount, uint at);
}
// Uninarok.Units
public struct UnitClock { /* … */ public bool Frozen; public byte SliceFirst, SliceCount; }
public sealed class UnitView { public void PlayFrozen(PcAnimation a, int frame); public void PlayFor(PcAnimation a, int durationMs, PlayMode mode, byte sliceFirst, byte sliceCount); }
```

- `SkillAction` → animação: `Skill` → `PcAnimation.Cast` (12); `Attack` → `Attack1..3` por `AttackMotions` (jogadores) / `Attack` (monstros); `Attack1..3`, `PickUp`, `Standby`, `Idle` → os mesmos nomes; `None` → sem movimento. Monstros mapeiam por `UnitAnimations.ToUnit` como hoje.
- Movimento `Cast`: `PlayFrozen(action, 0)`: o relógio não avança (FR-6, aceitação "±1 frame"), até o movimento terminar. `SkillUse`: `PlayFor(…, PlayMs, OnceHold, slice)`; o movimento dura `DurationMs` (a manutenção), então jogadores vão para `Standby` como depois de um ataque (PLAN-0011 D11) e os demais para a animação base.
- Regras de fim sem alteração (PLAN-0011 §4.6): um andar que começa termina `Cast` e `SkillUse` (um andar do servidor durante um free cast mostra o andar), sentar e morrer os terminam, um dano não substitui um `Cast` (o original mantém a pose; verificação do responsável em T6).
- `WorldModel.Glide(uint id, int x, int y, uint now, int durationMs)`: como `Stop`, mas a posição mostrada se move linearmente de onde estava mostrada até a nova célula durante `durationMs`, pelos campos `Off*` existentes (PLAN-0010 D36).

### 4.6 Momentos de efeitos e sons: `SkillMoments`, `ISkillEffects`, `ISkillStage`

Satisfaz FR-8, FR-14, FR-15, FR-18, FR-20.

```csharp
public enum SkillPlaceKind : byte { Unit, Cell, Travel }
public readonly struct SkillPlace { public readonly SkillPlaceKind Kind; public readonly uint UnitId, FromId; public readonly short X, Y; public readonly uint Launches, Arrives; }
public interface ISkillEffects                                            // World.View: SkillEffectPlayer; testes: FakeSkillEffects
{
    int Start(string asset, in SkillPlace place, in EffectPart part, bool loop);   // token, −1 nenhum
    void Stop(int token);
}
public interface ISkillStage                                              // World.View: PresenterSkillStage; testes: FakeSkillStage
{
    bool TryUnit(uint id, out Transform unit);
    bool TryUnitPosition(uint id, out Vector3 position);
    Vector3 Cell(int x, int y);
}
public sealed class SkillMoments
{
    public SkillMoments(SkillSettings settings, int pendingParts = 4096, int activeParts = 2048, int groups = 1024);
    public void Use(SkillDatabase db, ISkillEffects effects, ISkillStage stage, ISoundCentre sounds, SoundCategory effectsCategory);
    public int BeginGroup();                                            // um grupo: a aparência de casting de um cast, uma unidade de skill
    public void StartEffect(int effectId, in SkillPlace place, uint startsAt, int group = -1, bool loop = false);
    public void EndGroup(int group);                                    // para suas partes; partes não iniciadas são descartadas
    public void Advance(uint now);  public void Clear();
    public int PendingCount { get; }  public int ActiveCount { get; }
}
```

- **Papéis para momentos** (FR-14), a partir de `SkillDatabase.GetSkillEffects(skill, out row)` e `Refs(row)` filtrados por nível (`Level` 0 = todo nível): `Casting` → no início do cast, no lançador (ou na unidade ou célula alvo quando a ref o diz pelo `Attached` de sua parte), no grupo do cast, em loop, terminado no fim do cast ou cancelamento; `Caster` → no uso, no lançador; `ToTarget` → no uso, `Travel` do lançador ao alvo, `Arrives` = o primeiro momento de acerto; `BeforeHit` → `BeforeHitLeadMs` antes de cada momento de acerto, no alvo; `Target` e `Hit` → em cada momento de acerto, em cada alvo; `Ground` → na célula de um uso no chão; `Release` → em um fim de cast normal, no lançador; `Success` → em um `SKILL_NO_DAMAGE` com resultado 1, no alvo. O efeito por golpe do lançador (`PerBlow`, PLAN-0014 §4.1): em cada `SKILL_DAMAGE` de um lançador, `DefaultEffect` no lançador a menos que a skill esteja em `ExceptSkills` (então sua entrada de `ExceptEffects`, −1 nenhum) e apenas para os `DamageTypes` listados. `Missing` → nada toca e uma linha info por id de skill (`[Skills] no effect row for skill N`); `NoEffect` → nada, sem linha.
- **Partes**: cada parte de `Parts(entry)` começa em `startsAt + DelayMs`, `Duplicates` vezes com `DuplicateIntervalMs` de intervalo; `Loop` toca em loop até seu grupo terminar (ou `DurationMs` quando > 0); `Attached` a coloca na unidade, senão na posição do lugar quando começa. `Asset` vai para `ISkillEffects.Start` como a chave da SPEC-0012 (PLAN-0014 D4); escala, altura e direção são passadas na parte (§4.7).
- **Sons de parte** (FR-20): quando a **primeira** cópia de uma parte começa (não suas duplicatas, não ciclos de loop), `part.Cue != null` → um one-shot de `ISoundCentre`, categoria `SkillSettings.EffectsCategory`: attached → `PlayOn(cue, unitTransform, …)` (`ISkillStage.TryUnit`), senão `PlayAt(cue, position, …)` (o centro da célula, ou a posição da unidade para uma parte colocada em uma unidade quando começa). Sem cue → sem chamada. Cada início é um pedido: um acerto de área em 5 monstros faz 5 pedidos nesse frame, unidos pelo dedupe por cue da SPEC-0013, nunca aqui. `EndGroup` para efeitos, nunca sons (os one-shots da SPEC-0013 não têm handle). O cue vem apenas da linha; nenhum nome é buscado quando uma parte toca (FR-18).
- **Unidades de chão** (FR-15): uma unidade visível surgindo → um grupo, `StartEffect(GroundUnitEffect(type), Cell, now, group, loop: true)`; remoção → `EndGroup`. Sem efeito (`−1`) → `SkillUnitMarkers` desenha o quad placeholder (D13). A visibilidade ligando ou desligando inicia ou termina o grupo.
- **Armazenamento** (FR-18): inícios de partes pendentes, partes ativas e grupos são arrays fixos com listas livres; um array cheio descarta o pedido mais novo com um aviso por sessão. Sem `List`, sem closures, sem strings construídas em `Advance`.

### 4.7 View: `SkillEffectPlayer`, `PresenterSkillStage`, `SkillUnitMarkers`

Satisfaz FR-14, FR-15, FR-18.

```csharp
public sealed class SkillEffectPlayer : ISkillEffects, IDisposable       // Uninarok.World.View
{
    public SkillEffectPlayer(Transform root, ISkillStage stage, int carriers = 256);
    public int Start(string asset, in SkillPlace place, in EffectPart part, bool loop);
    public void Stop(int token);
    public void Advance(uint now);                                        // move carriers de trajeto e de deslocamento
}
```

- **Posicionamento** apenas com a API da SPEC-0012 (`EffectSystem.Play`, `PlayOn`, `Stop`): uma parte de célula → `Play(asset, Cell + up × HeightOffset)`; uma parte attached com `HeightOffset` 0 → `PlayOn(asset, unit)`; uma parte attached com altura, e toda parte `Travel` → `PlayOn(asset, carrier)` onde o carrier é um `Transform` vazio em pool movido a cada frame por `Advance` (attached: posição da unidade + altura; travel: linear da posição mostrada do lançador à do alvo entre `Launches` e `Arrives`, então parado) (D6). Os carriers são criados uma vez (warm-up) e reutilizados.
- **Escala e direção**: `EffectSystem` não tem nenhuma das duas (segue uma posição, não uma rotação). Elas são aplicadas apenas por `EffectSystem.SetPose(handle, scale, yawDegrees)` se R7 for decidido "adicionar" (uma mudança aditiva na SPEC-0012, D7); caso contrário não são aplicadas e são listadas uma vez por id de efeito em nível info.
- `PresenterSkillStage`: `TryUnit` = `WorldPresenter.ViewOf(id)?.transform`; `Cell` = `MapData.CellCenter(x, y)`; sem mapa → a última posição da unidade ou `Vector3.zero` (sons ainda pedidos, os testes falsos do FR-19 não o usam).
- `SkillUnitMarkers`: um `QuadMesh` de quads planos, um por unidade visível sem efeito, em sua célula, cor `SkillSettings.UnitPlaceholderColour`, em todo build (FR-15).

### 4.8 Preloads de sons: `SkillPreloads`

Satisfaz FR-21.

```csharp
public sealed class SkillPreloads
{
    public SkillPreloads(ISoundCentre centre, int capacity = 512);
    public void UseData(SkillDatabase db);
    public void OnMapBegun(OwnSkills own);                        // enquanto o mapa carrega (WorldSession.BeginMap, fluxo em LoadingMap)
    public void OnSkillsChanged(OwnSkills own);                   // Version mudou: um novo pedido, o substituído liberado
    public void OnCastStart(int skillId);                         // qualquer lançador: cues dessa skill ainda não mantidos
    public void OnMapEnded();                                     // esquece seus handles: a SPEC-0013 encerrou o escopo Map
}
```

- **Pedido próprio**: os cues de toda parte de todo id de efeito que as linhas das skills próprias nomeiam (todos os papéis, todos os níveis), o padrão por golpe e os efeitos de exceção, e os efeitos de unidades de chão (**superconjunto, todos os tipos de unidade, até R5 ser decidido**), sem duplicatas, em um único `List<SoundCue>` reutilizável, um `Preload(list, PreloadScope.Map)`. Uma nova versão da lista → um novo pedido, então `Release` do substituído (FR-21).
- **Início de cast**: os cues das linhas dessa skill que não estão no conjunto mantido → um `Preload(..., Map)`; o conjunto mantido (`HashSet<SoundCue>` com capacidade reservada) cresce; no máximo um pedido por skill por mapa.
- **Fim do mapa**: a SPEC-0013 libera todo pedido de escopo Map em `EndMapScope` (`WorldSoundBinding` em `MapChanged(null)`); `OnMapEnded` limpa os handles e o conjunto mantido, de modo que nenhum pedido desta spec fica aberto e nada é liberado duas vezes. Um cue não pré-carregado simplesmente toca (regra de primeira reprodução da SPEC-0013).
- Construir a lista só aloca quando a lista muda ou uma skill é lançada pela primeira vez em um mapa; nunca por frame (FR-18).

### 4.9 Input, cursor, barras, rótulos

Satisfaz FR-4, FR-5, FR-7, FR-9, FR-13 (texto mostrado).

- **`OwnInput`** (alterado): `OwnSkillUse` é alcançado por `World.Session.SkillUse`. Enquanto `Armed`: pressionar esquerdo em uma unidade → `UseOnUnit(id, shift held)` (Shift não gira mais enquanto armada); em uma célula para uma skill de chão → `UseOnCell`; em uma célula para uma skill de unidade → nada; o andar e o ataque não são executados. Pressionar o botão direito ou a ação `Menu` (Esc) → `Cancel` (a câmera mantém seu arrasto direito: pressionar e soltar sem arrastar cancela; T6 confere). Não armada: sem alteração, mais o FR-11: um clique no chão durante um cast bloqueado não muda nada (`RequestWalk` retorna `Casting`).
- **`SkillCursor`** (World.View): armada → `MouseCursor.ShowAction(Constant(TargetCursorAction))` no tempo de frame próprio dessa ação (T0.3 confirma a ação 10); `ShowAction(-1)` restaura o tipo que o input define. Skill de chão armada: o `CellCursor` de andar é ocultado e o `CellMarkerEffect` toca em loop em um carrier movido para a célula selecionada (seleção do SPEC-0010 FR-11); parado ao desarmar.
- **`MouseCursor`** (alterado): `Kind` permanece; `ShowAction(int action)` mostra qualquer ação de `cursors.act`; o cache de frames cresce até a contagem de ações do ACT.
- **`CastBarOverlay`** (World.View, ordem 955): um `QuadMesh` (quads de fundo, preenchimento e borda por barra, 64 barras), posicionado como as barras de HP da SPEC-0011 (cabeça projetada: `UnitView.StandingTop`, `CastBarOverHead` px acima dela, pixels inteiros, tamanho de tela constante), tamanhos e cores de `CastBarWidth`, `CastBarHeight`, `CastBarBorder`, `CastBarFill`, `CastBarBack`, `CastBarBorderColour`, lidos a cada frame (uma constante editada aparece de imediato no editor, FR-7).
- **`SkillLabelsView`** (World.UI, UI Toolkit, ordem 960): um pool de 32 `Label`s no painel do jogo, texto definido apenas quando um rótulo começa (nome da skill `"<name> !!"`, texto de recusa), posicionado a cada frame sobre a cabeça projetada da unidade por `style.translate`; oculto quando a unidade não é mostrada. Estilo em `SkillLabels.uss`.

### 4.10 Ligação à sessão e configurações

Satisfaz FR-1, FR-16, FR-18, FR-19.

```csharp
public sealed partial class WorldSession
{
    public OwnSkills Skills { get; }                    // entre mapas (D3)
    public SkillCasts Casts { get; }  public SkillUnits SkillUnits { get; }  public OwnSkillUse SkillUse { get; }
    public SkillTimeline SkillTimeline { get; }  public SkillPreloads Preloads { get; }
    public event SkillEventHandler SkillEvent;          // = SkillTimeline.Event (FR-16)
    public void UseSkills(SkillSettings settings, SkillDatabase db, ISoundCentre sounds, int slots = 2048);   // depois de UseCombat
}
[CreateAssetMenu(menuName = "Uninarok/World/Skill Settings")]
public sealed class SkillSettings : ScriptableObject
{ public int ApproachRepeatMs = 200, ReplyWatchMs = 600, ReplyRetries = 2, FastMoveWindowMs = 1000;
  public SoundCategory EffectsCategory; public Color32 UnitPlaceholderColour = new Color32(255, 255, 255, 96);
  public int LabelPool = 32, CastBars = 64; }
```

- Os handlers seguem o PLAN-0010 §4.6 (criados uma vez, sem closures, `Model == null` → nada). Os novos pacotes são assinados com os outros em `Subscribe`. `EndMap` → `SkillUse.Cancel`, `Casts.Clear`, `SkillUnits.Clear`, `SkillTimeline.Clear` (para todo grupo), `Preloads.OnMapEnded`; `BeginMap` → `SkillTimeline.Use(...)`, `Preloads.OnMapBegun(Skills)`.
- `UNIT_SLIDE` e o novo `UNIT_SNAP` consultam `SkillTimeline.OnPositionJump` primeiro (fast move); `UNIT_VANISH` termina o cast da unidade.
- `WorldBootstrap`: novo campo `SkillSettings Skills`; em `Start`, `SkillDatabase.LoadAsync()`; em caso de sucesso `Session.UseSkills(Skills, db, SoundSystem.Centre)` e as partes de view são criadas (`SkillEffectPlayer`, `CastBarOverlay`, `SkillUnitMarkers`, `SkillCursor`); em caso de falha um `LogError` (um erro real: os dados estão ausentes) e as skills rodam apenas como modelo. `OnDestroy` → `db.Release()`. Marcador de profiler `World.Skills` em torno da parte de skills de `LateUpdate` (FR-18).

### 4.11 Ferramentas dev: `/skill`, `/skills`, HUD de skills

Satisfaz FR-2, FR-17.

- Tudo em `Uninarok.World.Dev` (assembly `defineConstraints: UNITY_EDITOR || DEVELOPMENT_BUILD`), anexado por `WorldDevTools.Attach` como os outros, de modo que um build de release não tem nenhum tipo deles (FR-2, verificação de release do FR-17).
- **`/skill <id ou nome> [nível]`** (`SkillDevCommands`, `DevCommandLine.AddWithArguments`): resolve entre as skills **próprias** por id, por `IdName` com ou sem seu prefixo (`MG_FIREBOLT`, `firebolt`), ou pelo nome de exibição em inglês com espaços removidos, sem diferenciar maiúsculas (`increaseagi`); ambiguidade lista as correspondências. Então `OwnSkillUse.Choose(id, level)` e imprime o resultado (`LevelTooHigh` → `"level 11 above learned 10"`, `Passive` → `"passive skill"`). Nenhuma hotkey escolhe uma skill (FR-2).
- **`/skills`** alterna `SkillListView` (linhas de texto e ícone em uGUI como as outras views dev): nome, ícone (`SpriteCatalog.TryGetSkillIcon`), nível, SP, alcance, tipo.
- **F7** alterna `SkillDebugView` (atualizada quatro vezes por segundo, como `CombatDebugView`): skills e níveis próprios, skill armada e estado, bloqueio de cast e de andar, delay e cooldowns contando para baixo, os últimos 20 `SkillEvent`s (lançador, skill, alvo ou célula, dano, acertos, tempo de cast, tempos de movimento, linha de movimento e de efeito usadas), as últimas recusas, unidades de skill à vista (R8: F7 segue a "próxima tecla livre" do §2 de `devtools-commands.md`; se o responsável ler o FR-2 como "nenhuma tecla dev", vira `/skillhud`).
- `docs/devtools-commands.md`: `/skill`, `/skills` em uma nova §1.7 "Skills (SPEC-0015)", F7 no §2, no mesmo commit de seu código.

## 5. Threading e ciclo de vida

Satisfaz FR-18, FR-19.

- Apenas thread principal; os handlers de rede já rodam na thread principal (PLAN-0001). Ordem por frame no §2. Ordens de execução: `OwnInput` 0, `WorldBootstrap.LateUpdate` 10, `RoCamera` 50, brain 100, `UnitSystemDriver` 900, `CombatOverlay` 950, `CastBarOverlay` 955, `SkillLabelsView` 960, `SpriteSystemDriver` 1000; `EffectSystemDriver` mantém seu próprio `LateUpdate`.
- Propriedade: `OwnSkills` vive enquanto a sessão (reiniciado com `_entered`); `SkillCasts`, `SkillUnits`, os itens pendentes da timeline e os grupos dos momentos pertencem ao mapa atual e são limpos por `EndMap`. `SkillDatabase` é carregado uma vez por `WorldBootstrap` e liberado em seu `OnDestroy`.
- Alocação (FR-18): arrays dimensionados uma vez nos construtores (capacidades de `SkillSettings`); `SkillEvent` é passado `in`; rótulos definem texto apenas no início; listas de preload são reutilizadas. Alocações permitidas: decodificação de `SKILL_LIST` (frio), o primeiro aviso por id, a lista de preload própria quando a lista de skills muda.
- Efeitos iniciados por esta spec param com seu grupo, no fim do mapa (`SkillTimeline.Clear` → `EndGroup` de todo grupo) e quando o mundo é destruído; `EffectSystem` mantém suas próprias regras de vida.

## 6. Plano de testes

### 6.1 Testes

EditMode salvo se marcado. `NeedsData` = as fixtures do §6.2, os assets gerados da SPEC-0014 ou o catálogo (`[Category("NeedsData")]`, ignorados com uma mensagem quando ausentes). Os testes usam `SkillDatabase.Create` sobre assets construídos à mão (sem Addressables) e `FakeSoundCentre` (sem dispositivo de áudio). **Teste primeiro** (escritos falhando na tarefa antes do código, mesclados no mesmo commit como a regra do responsável do PLAN-0014 permite): decodificações de pacotes, `OwnSkills`, `SkillRules`, `OwnSkillUse`, `SkillMoments`, `SkillPreloads`, a ordem dos ganchos.

| Teste | Cobre | Dados |
|---|---|---|
| Tamanho e decodificação de cada pacote do §4.1 com uma amostra real onde capturada; `_ZeroAllocation1000Decodes` para `SKILL_CAST`, `SKILL_DAMAGE`, `SKILL_NO_DAMAGE`, `SKILL_UNIT_ENTRY`, `SKILL_UNIT_REMOVE` | FR-1, FR-7, FR-12, FR-15, FR-18 | amostras NeedsData |
| `OwnSkills_ListAddUpdateRemove`, `_KeptAcrossMapsResetOnCharacter` (D3), `_DelayFromPostDelayStatus`, `_CooldownEndsOnTime`, `_VersionBumps` | FR-1, FR-13 | — |
| `OwnSkillUse_MissingCatalogId_WarnsOnce` | FR-1 | — |
| `SkillRules_TargetOfInf_Table` (0, 1, 2, 4, 16, 32 e misturas), `_Allows_OffensiveSupportShift`, `_WalkLocked_FlagsFreeCastGuild` (FreeCastNormal, FreeCastReduced, Free Cast aprendida, guild com e sem flag, a partir de um catálogo construído à mão; editar a flag inverte a resposta), `_UseHoldMs`, `_CasterKind_DoramRow` | FR-3, FR-4, FR-6, FR-11 | — |
| `OwnSkillUse_Self_SendsOnceNoArm`, `_Self_DuringDelayCastSitDead_SendsNothing`, `_Choose_LevelTooHighAndPassive_Refused`, `_Unit_Arms`, `_IncreaseAgi_OwnOtherPlayerShiftMonster_OneEach_NoShiftNothing`, `_Ground_SendsCell`, `_Cancel_Disarms` | FR-2, FR-3, FR-4, FR-5 | — |
| `OwnSkillUse_Approach_StopsAtSkillRange`, `_AsksWhileWalkingOnceInRange`, `_Silence_AsksAgainThenStricterThenIdle`, `_TargetDies_Idle`, `_SendCancelsCombat`, `_AttackCancelsArmed` | FR-4 | — |
| `OwnCombat_*` (todo o PLAN-0011 §6.1, sem alteração) após a extração de `RangeApproach` | FR-4 (regressão) | — |
| `OwnCharacter_RequestWalk_CastingLocked_SendsNothingKeepsCast`, `_FreeCast_Sends` | FR-11 | — |
| `OwnSkillUse_Refused_TableTextInfoOnceNothingArmed` (causa SP → "Not Enough SP" de um asset de mensagem construído à mão) | FR-13 | — |
| `SkillTimeline_Motion_FromRows` (Bash, Fire Bolt, uma linha de monk, uma linha de doram, Body Relocation, linha padrão; editar uma linha muda o resultado), `_CastFrozenFrame0ForCastTime`, `_UseHeldMaxAttackMt400`, `_AttackStretchedToAttackMt`, `_NoUseActionIdle`, `_MonsterNoCastPose`, `_FastMove_GlidesToServerCell` | FR-6 | — |
| `SkillTimeline_CastStart_TurnsBarAuraLockOn`, `_CellMarkerForGround`, `_ZeroCastTime_NoBar`, `_HideCastBarHideCastAura`, `_AutoCounter_StanceNoBar`, `_Name_PlayerOnly_NotHidden_Seconds` | FR-7, FR-8, FR-9 | — |
| `SkillTimeline_Cancel_EndsBarPoseAuraLockOn_OwnInfoOnce`, `_UseEndsCast_CastEndBeforeUsed` | FR-10, FR-16 | — |
| `SkillTimeline_Blow_SpecTiming` (Bash: número e dano em `attackMT`), `_DoubleStrafe_TwoNumbersThenTotal`, `_MagnumBreak_NumberOnEach`, `_Miss_Endure`, `_IncreaseAgi_MotionAndEffectsOnly`; `_Heal_GreenNumber` (**condicionado por R3**) | FR-12 | — |
| `SkillMoments_Roles_AtTheirMoments` (casting, caster, travelling chega no acerto, before-hit 200 ms ±1 frame, target, each hit, ground, release, success), `_PerBlowRule`, `_MissingRow_NothingAndOneLine`, `_CancelEndsCastingAtOnce`, `_Duplicates_Interval`, `_Loop_UntilGroupEnd` | FR-8, FR-14 | — |
| `SkillMoments_PartSound_DelayPlaceOneShotEffectsCategory` (cue em 300 ms ±1 frame), `_Attached_PlayOn`, `_NoCue_NoCall`, `_DuplicateAndLoop_NoRepeat`, `_FiveTargets_FiveRequestsOneFrame`, `_EndGroup_DoesNotStopSound` | FR-20 | — |
| `SkillPreloads_MapLoad_OneRequestOwnSkills`, `_LearnSkill_NewRequestReleasesOld`, `_MonsterCastStart_PreloadsNotHeld`, `_MapChange_NoneOpen` | FR-21 | — |
| `SkillUnits_UpsertInPlace_RemoveOnPacketAndMapChange_HiddenKeptNotDrawn`, `SkillMoments_Unit_EffectOrPlaceholder` | FR-15 | — |
| `SkillTimeline_Hooks_FireBoltOrder` (início de cast, fim de cast, usada, um acerto por bolt nos momentos dos FR-7 e FR-12), `_FireWall_GroundUsedAndOneAppearPerUnit`, `_ListenerThrows_OthersRun` | FR-16 | — |
| `WorldSession_SkillReplay_<fixture>` (cada fixture em uma sessão sem cena: lista final de skills = a do plugin / `@skilllist`; unidades de skill no fim = as do plugin; sequência de ganchos de um Fire Bolt; SP = `@stats`) | FR-1, FR-13, FR-15, FR-16, FR-19 | NeedsData |
| `SkillDataBinding_SuccessSetComplete` (as skills do conjunto de sucesso da spec §5 resolvem movimento, linhas de efeito, partes com assets e cues nos assets reais da SPEC-0014) | FR-6, FR-14, FR-20 | NeedsData |
| `Skills_ZeroAllocation_300Units50Casting100Numbers` (sessão, uso próprio, timeline de skills, momentos com efeitos falsos e `FakeSoundCentre`, 600 frames após o warm-up, `GC.GetAllocatedBytesForCurrentThread`) | FR-18 | — |
| `UnitClock_Frozen_DoesNotAdvance`, `UnitView_PlayFor_Slice` | FR-6 | — |
| `MouseCursor_ShowAction_AnyAction`; `SkillDevCommands_ParseIdNameLevel`, `_ResolvesByIdNameAndDisplayName` | FR-2, FR-4 | — |
| PlayMode: `SkillEffectPlayer_TravelArrivesAtTarget`, `_HeightCarrierFollowsUnit`, `_StopEndsEffect`; `CastBarOverlay_BarOverHeadFillsLinearly_ConstantsApplied`; `SkillLabelsView_NameOverCaster`; `SkillCursor_ArmedShowsTargetActionThenRestores`, `_GroundMarkerFollowsCell`; `CastBarOverlay_ZeroAllocation_50Bars` | FR-4, FR-5, FR-7, FR-9, FR-14, FR-18 | catálogo NeedsData |
| Verificação de release (como SPEC-0011): nenhum tipo de `SkillDevCommands`, `SkillListView`, `SkillDebugView` em um build de release; `/skill` é um comando desconhecido ali | FR-2, FR-17 | build |
| `SkillDebugView_ListsEventsAsReceived` | FR-17 | — |

### 6.2 Fixtures e evidência (T0.2)

`docs/specs/0015-skills/fixtures/skills-*.bin` gravadas com o capture tee (PLAN-0010 T0.5), README com como cada uma foi feita, verificado quanto a credenciais: **(a)** swordsman: mortes com Bash e Magnum Break, Endure, uma recusa por SP, `@skilllist`; **(b)** mage: Fire Bolt (cast, um cast cancelado por um golpe), Fire Wall com suas unidades e sua remoção, um level-up aprendendo Fire Bolt no meio da sessão; **(c)** acolyte: Heal em si mesmo, Increase AGI em si mesmo, em um segundo jogador e em um monstro; **(d)** archer: Double Strafe; **(e)** um monstro lançando (prt_fild08 ou um mapa que o responsável escolher); **(f)** um warp para outro mapa do mesmo map server (S1). O plugin `uninarok_pathdump` adiciona uma linha `K` por unidade de skill à vista (id, tipo, célula, visível) e o SP próprio e `canact_tick` em sua linha `S`. Evidência: capturas do profiler (FR-18), screenshots para a verificação visual do responsável (spec §5) em `evidence/`.

## 7. Migração e compatibilidade

- `Uninarok.World` ganha referências a `Uninarok.SkillData` e `Uninarok.Audio`; `Uninarok.World.View` a `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Effects`; `Uninarok.World.UI` e `Uninarok.World.Dev` a `Uninarok.SkillData`; os assemblies de teste a `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Audio.Testing`. `AudioArchitectureTests` (Audio não referencia World) e `SkillDataArchitectureTests` permanecem válidos: as novas referências apontam no outro sentido.
- Código existente alterado (implementado pelas SPEC-0009 a SPEC-0011): `MotionKind`, `NumberKind` recebem valores acrescentados (switches com default continuam funcionando; `WorldPresenter.Motion` e `NumberMotion.LifeMs` recebem casos); `UnitMotion` recebe campos; `WalkRequestResult` recebe `Casting` acrescentado; a aproximação de `OwnCombat` vai para `RangeApproach` sem mudança de comportamento (seus testes são a guarda); `OwnCharacter.RequestWalk`/`WalkFor` verificam o bloqueio; `OwnInput` roteia cliques armados; `MouseCursor` ganha `ShowAction`; `QuadMesh` torna-se público; `WorldModel` ganha `Glide`; `UnitClock`, `UnitView` ganham os modos congelado e de fatia; `CombatSettings` ganha `NumberHeal` (uma linha de `combat-reference.md`, mesmo commit); `WorldBootstrap` ganha o campo `Skills` e o carregamento do banco.
- `EffectSystem.SetPose` apenas se R7 for decidido "sim" (o PLAN-0012 recebe uma nota no §8 nesse commit).
- Nenhum asset gerado é reconstruído; os dados da SPEC-0014 são lidos como estão. Cena Bootstrap: `WorldBootstrap.Skills` aponta para o novo `SkillSettings.asset`.

## 8. Decisões

| # | Decisão | Rejeitado | Por quê |
|---|---|---|---|
| D1 | O núcleo de skills (modelo, regras próprias, timeline, momentos, preloads) em `Uninarok.World`, que ganha referências a `SkillData` e `Audio` | Um novo assembly `Uninarok.Skills` com ganchos em `WorldSession`, `WorldBootstrap`, `OwnInput` e no presenter | O combate já vive ali (PLAN-0011 D1); as regras de skill chamam internos de `OwnCharacter`, `OwnCombat`, `CombatTimeline` e a ordem de frame; um assembly separado precisa de quatro novos pontos de extensão sem ganho de isolamento. `SkillData` e `Audio` não dependem de nada do mundo, então não há ciclo |
| D2 | Partes de view em `World.View` e `World.UI` | Um assembly `Uninarok.Skills.View` | `QuadMesh`, o presenter, `OwnInput` e `MouseCursor` estão ali; sem internos entre assemblies |
| D3 | A lista de skills própria é mantida entre mapas de um mesmo map server, reiniciada com o personagem | Esvaziada a cada troca de mapa (texto do FR-1 da spec) | O Hercules envia a lista apenas na conexão (S1); esvaziá-la deixaria sem skills após um warp. Problema de spec R1 |
| D4 | Um watchdog de resposta (`ReplyWatchMs`, tentativas, cautela de uma célula) para skills fora do alcance | Esperar uma resposta "muito longe" (texto do FR-4 da spec) | O Hercules não envia nenhuma para skills (S4). Problema de spec R2 |
| D5 | Golpes de skill reutilizam números, danos e totais de `CombatTimeline` por `AddSkillBlow` | Um segundo sistema de números para skills | O FR-12 pede a temporização e a divisão da SPEC-0011; um único dono dos números mantém uma aparência e um caminho sem alocação |
| D6 | Partes travelling e partes attached com altura tocam em transforms carrier em pool movidos a cada frame | Uma nova API "travel" na SPEC-0012 | `EffectSystem.PlayOn` já segue um transform; a SPEC-0012 deixa o trajeto para a SPEC-0015 (seu FR-6) e o §6 pede sua reprodução sem alteração |
| D7 | Escala e direção de parte por um `EffectSystem.SetPose` aditivo, **apenas se o responsável concordar (R7)**; senão não aplicadas e listadas | Ignorá-las em silêncio; um renderer próprio | São dados da SPEC-0014 que a spec diz que devem aparecer; a API existente não consegue aplicá-los |
| D8 | Barras de cast como um `QuadMesh` como as barras de HP da SPEC-0011 (`QuadMesh` tornado público); nomes e texto de recusa como rótulos UI Toolkit em pool | Barras como elementos UI Toolkit; nomes como sprites de estilo dígito | Barras: PLAN-0011 D6 (0 B por frame, posicionamento em pixels, confirmado pelo responsável); texto precisa de uma fonte, que o UI Toolkit dá (spec §6) com texto definido apenas no início |
| D9 | `RangeApproach` extraído de `OwnCombat` e compartilhado | Uma cópia em `OwnSkillUse` | Uma regra para "andar até o alcance" (o FR-4 diz a distância do FR-3 da SPEC-0011) |
| D10 | Delay pós-cast da mudança de status `0x0983` ícone 46; cooldowns de `0x043D` | Calcular delays a partir do banco de skills (predição, um não-objetivo); aprender apenas com recusas | São os delays que o servidor envia (S12) |
| D11 | Tipo de alvo dos bits `inf` do servidor | Uma tabela da SPEC-0014 | O FR-1 lista o tipo de alvo entre o que o servidor dá; a SPEC-0014 não tem tal campo |
| D12 | Dois nomes de regra no código, resolvidos pelo `IdName` do catálogo quando a lista ou um uso é tratado: `SA_FREECAST` (regra de andar do Hercules, S14) e `KN_AUTOCOUNTER` (o FR-8 o nomeia) | Ids numéricos no código; uma flag da SPEC-0014 para cada | São regras do servidor e da spec, não valores de exibição por skill; uma flag seria uma mudança na SPEC-0014 para dois nomes |
| D13 | Unidades de skill ao lado do modelo (`SkillUnits`), placeholder como um quad plano | Unidades como slots de `Entity`; o placeholder de `EffectSystem` | Entidades são selecionadas, desenhadas e atacadas como unidades; o placeholder de efeito avisa por chave |
| D14 | Lista dev atrás de `/skills`, HUD em F7 | Uma hotkey para a lista; HUD em um comando | O FR-2 proíbe hotkeys para escolher skills; `devtools-commands.md` dá a cada HUD a próxima tecla (R8) |
| D15 | O preload próprio inclui os cues de todo efeito de unidade de chão até R5 ser decidido | Não pré-carregar nenhum deles | A SPEC-0014 não tem mapa skill → tipo de unidade; a tabela é pequena; um superconjunto mantém verdadeiro o "nenhum carregamento descartado" do FR-21 |
| D16 | Números de cura esperam por uma flag de quantidade de cura da SPEC-0014 (R3) | Tratar todo `level` de `0x09CB` como quantidade; uma lista no código | S8: o campo é o nível para toda outra skill; uma lista no código seria um valor por skill |
| D17 | Um texto de recusa é mostrado sobre o personagem próprio com os rótulos de nome, por `SkillNameSeconds` | A mensagem da linha de comando dev (somente dev); uma linha de chat (não-objetivo) | O FR-13 pede que seja mostrado em todo build e a spec não tem janela de chat (R6) |

## 9. Riscos

| # | Risco | Mitigação |
|---|---|---|
| R1 | **Problema de spec (FR-1)**: "esvaziada na troca de mapa" perde a lista após um warp (S1) | D3; o texto do FR-1 da spec precisa de revisão; a fixture (f) prova |
| R2 | **Problema de spec (FR-4)**: não existe resposta "muito longe" para skills (S4); o servidor não anda até o alcance | D4; a aceitação "uma resposta de muito longe o faz se aproximar de novo" é lida como "silêncio"; precisa de revisão da spec |
| R3 | **Problema de spec (FR-12)**: a quantidade de cura está em `0x09CB` apenas para skills de cura (S8); a SPEC-0014 não tem flag para distingui-las | Tarefas de números de cura condicionadas; proposta: a SPEC-0014 adiciona `SkillFlags.HealAmount` (autorada para `AL_HEAL`, `AB_HIGHNESSHEAL`, `SU_TUNABELLY`, `HLIF_HEAL`) |
| R4 | **Problema de spec (§6 pacotes)**: `0x0115` nunca é enviado; o delay pós-cast é `0x0983` ícone 46, não `0x043D` (cooldown por skill); Body Relocation move com `0x08D2`; remoções são `0x0441`, `0x0120`, `0x01B9` | O §4.1 implementa o que o servidor envia; o §6 da spec precisa da lista corrigida |
| R5 | **Problema de spec (FR-21)**: "efeitos de unidades de chão dessas skills" precisa de um mapa skill → tipo de unidade que a SPEC-0014 não tem | Superconjunto D15; o responsável decide entre o superconjunto, um mapa da SPEC-0014, ou preload na primeira aparição |
| R6 | **Lacuna de spec (FR-13)**: onde o texto de recusa é mostrado em um build de release não é dito | D17; o responsável confirma |
| R7 | **Decisão**: `EffectPart.Scale` e `Direction` não podem ser aplicados com a API da SPEC-0012, que o §6 da spec diz ser usada sem alteração | D7: o responsável decide sobre o `EffectSystem.SetPose` aditivo |
| R8 | **Decisão**: FR-2 "não há hotkeys dev" vs F7 para o HUD | D14; o responsável confirma ou o HUD vai para `/skillhud` |
| R9 | Skills com alvo trap (`inf` 0x20: Remove Trap, Spring Trap) não têm alvo clicável nesta spec | Responder `NotAllowedTarget`; o responsável pode movê-las explicitamente para o BACKLOG |
| R10 | Mudar código implementado (SPEC-0009 a SPEC-0011): extração da aproximação, roteamento de `OwnInput`, tipos de movimento, `UnitClock` | Cada mudança em sua própria tarefa com os testes existentes como guarda (§6.1) |
| R11 | Valores Lead (`TargetCursorAction` 10, `UseHoldMinMs`, `BeforeHitLeadMs`, placeholders da barra de cast) parecem errados no jogo | São dados da SPEC-0014: o responsável edita o CSV, sem mudança de código; T0.3 confere o ACT do cursor |
| R12 | `display_status_timers` ou `display_skill_fail` desligado em um servidor: nenhum delay, nenhuma recusa chega ao cliente | T0.4 registra os valores do responsável; o cliente ainda mostra o que chega; o watchdog encerra um pedido silencioso |
| R13 | Muitas partes de efeito ainda não têm asset da SPEC-0012 (PLAN-0014 R2) | Caminhos desconhecidos tocam o placeholder da SPEC-0012 com um aviso por chave; o conjunto de sucesso tem seus assets (lote `success` do PLAN-0014) |

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | 1 (S1, S2), 4.1, 4.2, 4.10, 6.1, 6.2, D3, D11, R1 |
| FR-2 | 3, 4.3, 4.11, 6.1, D14, R8 |
| FR-3 | 1 (S3), 4.3, 6.1, D11 |
| FR-4 | 1 (S4), 4.1, 4.3, 4.9, 6.1, D4, D9, R2, R9 |
| FR-5 | 4.1, 4.3, 4.4, 4.9, 6.1 |
| FR-6 | 4.4, 4.5, 6.1, D12 |
| FR-7 | 1 (S5), 4.1, 4.2, 4.4, 4.9, 6.1, D8 |
| FR-8 | 4.4, 4.6, 6.1, D12 |
| FR-9 | 4.4, 4.9, 6.1, D8 |
| FR-10 | 1 (S6), 4.1, 4.2, 4.4, 6.1 |
| FR-11 | 1 (S14), 4.3, 6.1, D12 |
| FR-12 | 1 (S7, S8, S13), 4.1, 4.4, 4.5, 6.1, D5, D16, R3 |
| FR-13 | 1 (S11, S12), 4.1, 4.2, 4.3, 4.9, 6.1, D10, D17, R6 |
| FR-14 | 2, 4.4, 4.6, 4.7, 6.1, D6, D7 |
| FR-15 | 1 (S10), 4.1, 4.2, 4.6, 4.7, 6.1, 6.2, D13 |
| FR-16 | 2, 4.4, 4.10, 6.1 |
| FR-17 | 3, 4.11, 6.1, D14, R8 |
| FR-18 | 4.6, 4.8, 4.10, 5, 6.1 |
| FR-19 | 1, 4.6, 4.10, 5, 6.1, 6.2 |
| FR-20 | 4.6, 6.1 |
| FR-21 | 4.8, 4.10, 6.1, D15, R5 |
