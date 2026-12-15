# PLAN-0015: Skills

| Implements | [spec.md](spec.md) (SPEC-0015) | Status | Implementing | Audience | Architects, senior devs, AI |
|---|---|---|---|---|---|

> `FR-n` refere-se a `spec.md`. Normativos: [INDEX](../0001-networking-core/Packets/INDEX.md), [CATALOG](../0001-networking-core/Packets/CATALOG.md), [Packet-Implementation.md](../0001-networking-core/Packets/Packet-Implementation.md) (doc de pacote no mesmo commit da struct), [original-client-skill-data.md](../0014-skill-data/original-client-skill-data.md), [combat-reference.md](../0011-combat/combat-reference.md) (cor de cura), [devtools-commands.md](../../devtools-commands.md). Reutilizados sem alteração salvo o §7: [PLAN-0010](../0010-world-session/plan.md) (modelo, sessão, personagem próprio, presenter, cursor, linha de comando dev), [PLAN-0011](../0011-combat/plan.md) (alcance, `OwnCombat`, `CombatTimeline`, `QuadMesh`), [PLAN-0012](../0012-effects/plan.md) (`EffectSystem`; para o FR-16, o contrato de contexto do §4.12 e a chamada do §4.16: `IEffectEntities`, `EffectEnd`, `EffectContext`, `EffectSystem.Play(path, in EffectContext, loop)`, `UsesHits`, `TryGetHitTime`), [PLAN-0013](../0013-audio/plan.md) (`ISoundCentre`, `FakeSoundCentre`, preload), [PLAN-0014](../0014-skill-data/plan.md) §4.2 (`SkillDatabase`).

## 1. Restrições e premissas (satisfaz FR-1 a FR-15)

- Nenhuma biblioteca nova. O código vence o plano numa assinatura; a diferença é anotada antes no §8.
- **Núcleo puro** (PLAN-0010 D1): modelo, regras, movimentos, resultados, momentos, preloads e ganchos em C# puro em `Uninarok.World`, testados sem cena, servidor ou áudio; componentes só desenham e leem input.
- **Todo valor por skill vem de `SkillDatabase`.** O plano só tem valores de engenharia (`SkillSettings`) e dois nomes de regra (D12).
- **Dois tempos** (PLAN-0011 D2): o modelo muda na chegada do pacote; o que é mostrado depois é agendado em `ServerClock.Now`. Tudo na thread principal.
- **Fatos do Hercules** (`Hercules-2026.09/src/map`):

| # | Fato | Onde |
|---|---|---|
| S1 | `0x010F` só no primeiro `LoadEndAck` após conectar ao map server; warp no mesmo map server não reenvia | `clif_parse_LoadEndAck` |
| S2 | Registro `0x010F`/`0x0111`: `id u16, inf i32, level, sp, range2 u16, name 24B, upFlag u8` (37 B); `0x07E1` sem `name`; `0x0441` `id u16` | `clif_playerSkillToPacket` |
| S3 | `inf`: `0x01` ataque, `0x02` chão, `0x04` si mesmo, `0x10` suporte, `0x20` trap; 0 passiva | `skill.h` 103-108 |
| S4 | Pedido fora do alcance é descartado **sem resposta**; pedido andando é retido até `range − 1`; o servidor nunca anda até o alcance | `unit.cpp` 1627-1646 |
| S5 | `0x0B1A` (29): `srcId, dstId u32, x, y u16, skillId u16, element, delayTime u32, disposable u8, attackMT u32`; chão `dstId` 0. S6: cancelamento `0x01B9` (`id u32`) | `clif_useskill`, `clif_skillcastcancel` |
| S7 | `0x01DE` (33): `SKID u16, AID, targetID, startTime, attackMT, attackedMT, damage i32, level, count i16, action i8`; tipo 6 vem como 8; `0x0115` nunca é enviado | `clif_skill_damage` |
| S8 | `0x09CB` (17): `SKID u16, level i32, targetAID, srcAID u32, result i8`; `level` é a quantidade curada só para `AL_HEAL`, `AB_HIGHNESSHEAL`, `SU_TUNABELLY`, `HLIF_HEAL` | `skill.cpp` 6955-6997 |
| S9 | `0x0117` (18): `SKID u16, AID u32, level, x, y i16, startTime u32` | `clif_skill_poseffect` |
| S10 | `0x09CA` (23): `len, AID, creatorAID u32, x, y i16, job i32, radius i8, isVisible, level u8`; remoção `0x0120` (`id u32`); Graffiti `0x01C9` no BACKLOG | `clif_getareachar_skillunit` |
| S11 | Recusa `0x0110` (14): `skillId u16, btype, itemId i32, flag, cause u8`; suprimível por `display_skill_fail` | `clif_skill_fail` |
| S12 | Cooldown `0x043D` (8): `SKID u16, DelayTM u32`; delay pós-cast = `0x0983` ícone 46; ambos só com `display_status_timers` | `skill_blockpc_start_` |
| S13 | Body Relocation move por `0x08D2` (`id u32, x, y i16`); Shadow Jump e knock-back por `0x01FF` | `skill.cpp` 12739-12753 |
| S14 | Sem andar durante `skilltimer`, exceto `FreeCastNormal`/`FreeCastReduced` ou `SA_FREECAST` em skill não-guild; monstros nunca | `unit.cpp` 1233-1244 |
| S15 | `0x0112` (4, `skillId u16`) → `pc_skillup`: exige ponto de skill, skill na árvore e abaixo do máximo; responde `0x010E` (11: `id, lv, sp, range u16, upFlag u8`) e reenvia `0x010F`. `@skpoint <n>` soma pontos; `@allskill` aprende tudo | `clif.cpp` 13397, `pc.cpp` 7320, `atcommand.cpp` 2645, 3424 |

- **Fase 0** (sem código): conferir cada pacote do §4.1 contra `packets_struct.h`, `packets2022_len_main.h` e o servidor local; (sem fixtures gravadas, ver §6.2); registrar `display_status_timers`, `display_skill_fail`, `skill_add_range`, `@showdelay` do servidor do responsável; confirmar `cursors.act` ação 10 e os frames da ação `Cast` (12).

## 2. Arquitetura (satisfaz FR-1 a FR-16)

```mermaid
flowchart LR
    Packets["pacotes (§4.1)"] --> Session["WorldSession"]
    Session --> Skills["OwnSkills, SkillCasts, SkillUnits"]
    Session --> Use["OwnSkillUse"]
    Session --> STL["SkillTimeline"]
    DB["SkillDatabase"] -.-> Use & STL
    STL --> CT["CombatTimeline"]
    STL --> Moments["SkillMoments"] --> FX["ISkillEffects → SkillEffectPlayer"]
    Moments --> Snd["ISoundCentre"]
    Skills --> Pre["SkillPreloads"] --> Snd
    STL -- SkillEvent --> Hooks["testes, HUD"]
    Input["OwnInput + SkillCursor"] --> Use
    Win["Dev: SkillDevWindow, /skill"] --> Use
    Win --> Up["@skpoint + 0x0112"]
    Use --> Out["0x0438, 0x0366, andar"]
```

**Por frame** (`WorldBootstrap.LateUpdate`, ordem 10): `WorldModel.Advance` → `OwnCombat.Tick` → `OwnSkillUse.Tick` → `SkillTimeline.Advance` → `CombatTimeline.Advance` → `WorldPresenter.Sync` → `SkillEffectPlayer.Advance`; depois `CombatOverlay` (950), `CastBarOverlay` (955), `SkillLabelsView` (960). A timeline de skills roda antes da de combate para o movimento aparecer no mesmo frame.

```mermaid
sequenceDiagram
    participant S as Server
    participant T as SkillTimeline
    participant C as CombatTimeline
    participant M as SkillMoments
    S->>T: 0x0B1A Fire Bolt: virar, StartCast, CastStart, preload
    T->>M: casting + aura + lock-on (loop até o fim)
    S->>T: 0x01DE count 5: CastEnd, Used, caster, travelling
    T->>C: AddSkillBlow (acertos em attackMT + i × 200)
    T->>M: before-hit, target, each-hit; gancho Hit por acerto
```

**Golpes alinhados aos objetos** (FR-16, §4.11): quando algum papel por golpe da skill tem uma parte com `UsesHits`, os números ficam retidos e os momentos de acerto passam a ser os de chegada dos objetos do efeito.

```mermaid
sequenceDiagram
    participant S as Server
    participant T as SkillTimeline
    participant C as CombatTimeline
    participant M as SkillMoments
    participant P as SkillEffectPlayer
    S->>T: 0x01DE Fire Bolt count 5
    T->>C: HoldSkillBlow (números retidos, morte segurada)
    T->>M: papéis por golpe, só partes UsesHits, uma vez, hits 5, align
    M->>P: Start (EffectContext: âncora alvo, outra conjurador, hits 5)
    loop cada frame até pronto ou prazo
        T->>M: HitTimes(align)
        M->>P: TryGetHitTime(token, i)
    end
    T->>C: ReleaseSkillBlow(momentos de chegada)
    T->>M: demais partes por golpe e gancho Hit nos mesmos momentos
```

## 3. Assemblies e layout de arquivos (satisfaz FR-1 a FR-15; guarda de dev: FR-3, FR-14)

Caminhos sob `Assets/Scripts/`.

| Assembly | Caminho | Conteúdo |
|---|---|---|
| `Uninarok.Networking` | `Networking/Runtime/Packets/{In,Out}/Map/` | pacotes do §4.1 |
| `Uninarok.World` (+ `SkillData`, `Audio`; D1) | `World/Skills/` | `OwnSkills`, `SkillCasts`, `SkillUnits`, `OwnSkillUse`, `SkillRules`, `SkillTimeline`, `SkillEvent`, `SkillMoments`, `ISkillEffects`, `ISkillStage`, `SkillPreloads`, `SkillSettings` |
| | `World/`, `World/Combat/` | `RangeApproach` (D5); acréscimos em `CombatTimeline`, `Blow`, `OwnCombat`, `WorldSession`, `WorldModel`, `OwnCharacter` |
| `Uninarok.Units` | `Units/` | `UnitClock.Frozen`, `UnitView.PlayFrozen`, fatia em `PlayFor` |
| `Uninarok.World.View` (+ `SkillData`, `Audio`, `Effects`) | `World/View/Skills/` | `SkillEffectPlayer`, `PresenterSkillStage`, `CastBarOverlay`, `SkillCursor`, `SkillUnitMarkers`; mudanças em `OwnInput`, `MouseCursor`, `QuadMesh` |
| `Uninarok.World.UI` (+ `SkillData`) | `World/UI/` | `SkillLabelsView` |
| `Uninarok.World.Dev` (+ `SkillData`) | `World/Dev/` | `SkillDevCommands`, `SkillDevRows`, `SkillDevWindow`, `SkillDebugView` |
| Testes (+ `SkillData`, `Audio`, `Audio.Testing`) | `Assets/Tests/{EditMode,PlayMode}/World/Skills/`, `EditMode/Networking/`, `EditMode/Units/` | §6 |

Também: `Assets/Settings/World/SkillSettings.asset`, `Assets/UI/SkillLabels.uss`, docs em `docs/specs/0001-networking-core/Packets/{In,Out}/MapServer/`, `docs/specs/0015-skills/evidence/`.

## 4. Contratos dos componentes

### 4.1 Pacotes (satisfaz FR-1, FR-2, FR-3, FR-5, FR-6, FR-8, FR-9, FR-11, FR-13)

`readonly struct` com construtor de payload; quentes com `_ZeroAllocation1000Decodes`; `0x0115` recebe nota "nunca enviado" no CATALOG.

| Dir | ID | Struct | Tam. | Quente | Doc | Layout |
|---|---|---|---:|---|---|---|
| in | `0x010F` | `SKILL_LIST` | var | | novo | S2 (aloca, frio) |
| in | `0x0111` / `0x07E1` | `SKILL_ADD` / `SKILL_UPDATE` | 39 / 15 | | novo | S2 |
| in | `0x010E` | `SKILL_LEVEL_UP` | 11 | | novo | S15 |
| in | `0x0441` | `SKILL_REMOVE` | 4 | | novo | `id u16` |
| in | `0x0B1A` | `SKILL_CAST` | 29 | sim | novo | S5 |
| in | `0x01B9` | `SKILL_CAST_CANCEL` | 6 | | novo | `id u32` |
| in | `0x01DE` | `SKILL_DAMAGE` | 33 | sim | novo | S7 |
| in | `0x09CB` | `SKILL_NO_DAMAGE` | 17 | sim | novo | S8 |
| in | `0x0117` | `SKILL_GROUND` | 18 | | novo | S9 |
| in | `0x09CA` | `SKILL_UNIT_ENTRY` | 23 | sim | existe | S10; outro comprimento → aviso |
| in | `0x0120` | `SKILL_UNIT_REMOVE` | 6 | sim | novo | `id u32` |
| in | `0x0110` | `SKILL_REFUSED` | 14 | | novo | S11 |
| in | `0x043D` | `SKILL_COOLDOWN` | 8 | | novo | S12 |
| in | `0x0983` | `STATUS_CHANGE` | 29 | | novo | `index u16, AID u32, state u8, Total, Left, val1..3 i32`; índice 46 próprio (D10); índice 29 de qualquer unidade (D28) |
| in | `0x08D2` | `UNIT_SNAP` | 10 | | novo | S13 |
| out | `0x0438` / `0x0366` | `USE_SKILL_TO_ID` / `_TO_POS` | 10 | | existe | `level, skill u16, target u32` / `level, skill, x, y u16` |
| out | `0x0112` | `UPGRADE_SKILL` | 4 | | novo | `skill u16` (`OwnSkillUse.Learn`) |

### 4.2 Modelo: `OwnSkills`, `SkillCasts`, `SkillUnits` (satisfaz FR-1, FR-5, FR-6, FR-9, FR-11)

```csharp
public enum SkillTarget : byte { Passive, Self, Unit, Ground }                 // de inf (D10)
public readonly struct OwnSkill { public readonly int Id, Level, Sp, Range, Inf; public readonly bool Upgradable; public SkillTarget Target { get; } public bool IsSupport { get; } }
public sealed class OwnSkills {                                               // da sessão; mantida entre mapas
    public int Count { get; } public int Version { get; } public ref readonly OwnSkill this[int i] { get; } public bool TryGet(int skillId, out OwnSkill s);
    public uint DelayUntil { get; } public bool TryGetCooldown(int skillId, out uint until); public bool HasFreeCast { get; }
    internal void Replace(in SKILL_LIST p); internal void Upsert(in OwnSkill s); internal void SetLevel(in SKILL_LEVEL_UP p); internal void Remove(int skillId);
    internal void SetDelay(uint until); internal void SetCooldown(int skillId, uint until); internal void Reset(); }
public struct SkillCast { public uint CasterId, TargetId; public int SkillId, Level, Element, CastMs; public short X, Y; public uint Starts, Ends; public int Generation; public bool Active; }
public sealed class SkillCasts { public ref readonly SkillCast Of(int slot); public bool OwnCasting(uint now); internal void Begin(int slot, in SkillCast c); internal void End(int slot); internal void Clear(); }
public struct SkillUnit { public uint Id, CreatorId; public int UnitType, Radius, Level; public short X, Y; public bool Visible; public int Version; }
public sealed class SkillUnits { public int Count { get; } public ref readonly SkillUnit this[int i] { get; } public bool TryGet(uint id, out int index);
    internal int Upsert(in SKILL_UNIT_ENTRY p); internal bool Remove(uint id, out SkillUnit removed); internal void Clear(); }
```
- **Lista** (FR-1): `SKILL_LIST` substitui; add/update/level-up fazem upsert; remove remove. `Reset` só com novo personagem ou login (S1). Id fora do catálogo: um aviso por id.
- **Delays** (FR-9): `STATUS_CHANGE` 46 próprio → `SetDelay(now + Left)` ou 0; `SKILL_COOLDOWN` → `SetCooldown`; expiram por tempo.
- **Casts** (FR-5, FR-6): `delayTime > 0` → `Begin`; terminam por cancelamento, uso do mesmo lançador, tempo, sumiço/morte ou `EndMap`; novo cast substitui.
- **Unidades** (FR-11): upsert no lugar; ocultas mantidas sem desenho; fora do array de `Entity` (D13); `EndMap` limpa.

### 4.3 Uso próprio: `OwnSkillUse` (satisfaz FR-2, FR-3 uso, FR-7, FR-9)

```csharp
public enum SkillUseState : byte { Idle, Armed, Approaching, Requested }
public enum SkillUseResult : byte { Sent, Armed, Approaching, NotInGame, Dead, Sitting, Casting, Delay, NotLearned, LevelTooHigh, Passive, NotAllowedTarget, NoPath, NoData }
public sealed class OwnSkillUse {
    public SkillUseState State { get; } public int ArmedSkill { get; } public int ArmedLevel { get; } public SkillTarget ArmedTarget { get; }
    public SkillUseResult Choose(int skillId, int level = 0);   // 0 = nível aprendido
    public SkillUseResult UseOnUnit(uint id, bool shift); public SkillUseResult UseOnCell(int x, int y);
    public void Cancel(); public bool WalkLocked(uint now); public void Tick(uint now);
    internal void OnCast(in SKILL_CAST p, uint now); internal void OnUse(uint casterId, int skillId, uint now); internal void OnRefused(in SKILL_REFUSED p, uint now); }
```
- **Bloqueios**: fora do jogo, morto, sentado, `OwnCasting`, delay/cooldown, não aprendida, nível acima, passiva → nada enviado; o resultado diz por quê.
- **Alvo**: si mesmo envia `USE_SKILL_TO_ID` ao próprio id sem tocar o cursor; unidade/chão → `Armed`. `SkillRules.Allows`: ofensiva → monstro vivo; suporte → próprio ou jogador vivo, monstro só com Shift; senão `NotAllowedTarget` e segue armada. Alvo trap → `NotAllowedTarget` (R9).
- **Alcance**: `AttackRange.CanStrike`; fora → `RangeApproach.Walk` (D5); `Tick` pede assim que a célula do servidor entra no alcance, também andando (S4); reanda no máximo a cada `ApproachRepeatMs`.
- **Watchdog** (D4): `Requested` até cast, uso ou recusa do id próprio; silêncio por `ReplyWatchMs` + a última volta medida (`ServerClock.LastRoundTripMs`, D21) → pede de novo ou reaproxima uma célula mais perto; após `ReplyRetries` → `Idle` e uma linha info.
- **Combate**: pedido enviado → `OwnCombat.Cancel()`; caminhada de aproximação → `STOP_ATTACK` se havia pedido de ataque e `OwnCombat.Cancel()` (D21); ataque ou andar do jogador → `OwnSkillUse.Cancel()` só com skill armada ou em aproximação.
- **Armar** (D21): `Choose` de skill de unidade/chão arma também durante cast, delay ou cooldown; esses bloqueios valem no clique (`UseOnUnit`/`UseOnCell`) e no pedido do `Tick`, que espera o fim deles ao alcance.
- **Andar** (FR-7, S14): `OwnCharacter.RequestWalk`/`WalkFor` retornam o novo `WalkRequestResult.Casting` sem enviar nem cancelar nada enquanto `WalkLocked`.
- **Recusa** (FR-9): `Idle`, cast próprio terminado; texto de `SkillDatabase.TryGetRefusal(cause)` ou `"skill failed (cause N)"`; uma linha `Debug.Log` e rótulo sobre o personagem (D17). SP só de `PARAMETER_CHANGE`.
- `SkillRules` (puro): `TargetOf(inf)`, `Allows`, `WalkLocked`, `CasterKindOf` (Doram), `UseHoldMs`.

### 4.4 `SkillTimeline` (satisfaz FR-4, FR-5, FR-6, FR-8, FR-13)

```csharp
public enum SkillEventKind : byte { CastStart, CastEnd, CastCancel, Used, Hit, GroundUsed, UnitAppeared, UnitRemoved, Refused }
public readonly struct SkillEvent { public readonly SkillEventKind Kind; public readonly uint At, CasterId, TargetId, UnitId; public readonly int SkillId, Level, CastMs, Element, MotionMs, Damage, UnitType, EffectRowSkill;
    public readonly short X, Y, Hits, HitIndex; public readonly byte Cause; public readonly SkillAction MotionUsed; }
public delegate void SkillEventHandler(in SkillEvent e);
public sealed class SkillTimeline {
    public SkillTimeline(SkillSettings settings, int slots, int pending = 2048);
    public void Use(WorldModel model, SkillUnits units, SkillCasts casts, CombatTimeline combat); public void UseData(SkillDatabase db, IJobRows jobs);
    public SkillMoments Moments { get; } public event SkillEventHandler Event; public ReadOnlySpan<OverheadLabel> Labels { get; }
    internal void OnCast(in SKILL_CAST p, uint now); internal void OnCancel(uint id, uint now); internal void OnDamage(in SKILL_DAMAGE p, uint now);
    internal void OnNoDamage(in SKILL_NO_DAMAGE p, uint now); internal void OnGround(in SKILL_GROUND p, uint now); internal void OnUnit(int index, bool appeared, in SkillUnit u, uint now);
    internal void OnRefused(in SKILL_REFUSED p, uint now); internal bool OnPositionJump(uint id, int x, int y, uint now);
    public void Advance(uint now); public void Clear(); }
```
- **Cast** (FR-4, FR-5): virar; com tempo, `SkillCasts.Begin` e `CombatTimeline.StartCast` (jogadores/doram). Num grupo de `SkillMoments`: refs `Casting`, `CastAura(element)` salvo `HideCastAura`, `LockOnEffect` ou `CellMarkerEffect`. Rótulo `"<nome> !!"` só de jogadores sem `HideName`; sem tempo de cast, no pacote de uso (D31: em `BeginUse` quando o uso é anunciado e em `OnGround`; não repete o de um cast com tempo da mesma skill). `KN_AUTOCOUNTER` mantém o uso por `AutoCounterStanceMs` (D12).
- **Revisão 2026-12-10, Cavaleiro (FR-5, FR-8, FR-10; D36 a D39):** skill com `NameOnUse` (SPEC-0014 D47) não põe o rótulo no cast nem marca `_castNamed`, e o uso mostra o nome. A postura do Auto Counter fica **armada** por slot desde o `SKILL_CAST` até `AutoCounterMsPerLevel` × nível (o nível vem do `0x09CB` que chega 100 ms depois; antes dele, `AutoCounterStanceMs`); `OnCancel` sem cast em curso e com a postura armada toca o papel `Interrupted` da skill da postura no lançador e desarma; com cast em curso, toca o `Interrupted` da skill do cast (nenhuma linha o usa hoje) e segue como antes. `SKILL_DAMAGE` com `Count` negativo usa o valor absoluto como número de golpes (hoje o `Clamp` o reduz a 1).
- **Pacote de abertura** (FR-8, D32): `SKILL_DAMAGE` com `Damage == -30000` faz só `BeginUse` e o movimento: sem golpe no combate, sem número, sem `Hit`, sem `ToTarget`/`BeforeHit`/`Target`/`Hit` e sem efeito por golpe.
- **Um uso, dois pacotes** (FR-10, D30): o `Used` de um `SKILL_NO_DAMAGE` e o de um `SKILL_DAMAGE` do mesmo lançador e skill, a menos de `UsedMergeMs` (`SkillSettings`, padrão 200) um do outro, são o mesmo uso: o segundo não toca `Caster` nem anuncia `Used`. Entre pacotes do mesmo tipo continua valendo a chave pelo tick.
- **Fim** (FR-6): em `Ends`, no uso (`CastEnd` antes de `Used`) ou no cancelamento; `EndGroup`; `Release` só em fim normal; cancelamento próprio → uma linha info.
- **Uso** (FR-4, FR-8): movimento de `SkillDatabase.Motion(skill, casterKind)`. `SKILL_DAMAGE` → `Blow.FromSkill` → `AddSkillBlow` (D5); um `Used` por lançador e `startTime`, um `Hit` por alvo. `SKILL_NO_DAMAGE` resultado 1 → movimento, `Used`, papel `Success`, e número verde só com a flag de cura (D16, §4.5). `SKILL_GROUND` → movimento, `GroundUsed`, papel `Ground`. Revisão FR-16: cada papel recebe as duas pontas e os golpes do resultado, e um `SKILL_DAMAGE` cujos papéis por golpe usam golpes é retido e alinhado (§4.11).
- **Fingir de Morto** (FR-4, D28): ícone de estado 29 (`EFST_TRICKDEAD`), de qualquer unidade. Liga por `0x0983` (ou `0x0196` com estado 1, sem `display_status_timers`); desliga por `0x0196` com estado 0, pacote que passa a ser tratado. A pose é a de morto, sem os ganchos de morte; desligar põe a unidade de pé, inclusive a que entrou na visão como morta (byte de estado 1 do pacote de entrada). Enquanto finge, o próprio personagem pode usar só `NV_TRICKDEAD` (para levantar); morto de verdade, nenhuma skill.
- **Cast não congelado** (FR-4, D33): `CombatTimeline.StartCast` recebe o `CastFrozen` da linha; falso toca a ação uma vez, em vez de `PlayFrozen` no frame 0, e quando ela acaba o `WorldPresenter` volta à pose de pé (o último frame do `PickUp` é curvado).
- **Fast move** (S13): com `FastMove`, o próximo `UNIT_SNAP`/`UNIT_SLIDE` do lançador em `FastMoveWindowMs` vira `WorldModel.Glide`; knock-back segue salto.
- **Ganchos** (FR-13): síncronos, em ordem, sem alocação; listener que lança é registrado e os outros rodam. Pendentes e rótulos em arrays fixos; cheio → descarta o mais antigo, um aviso por sessão.

### 4.5 Movimentos em `CombatTimeline` e `Units` (satisfaz FR-4)

```csharp
// MotionKind += Cast, SkillUse; NumberKind += Heal; UnitMotion += SkillAction Action, byte SliceFirst, SliceCount, int PlayMs; UnitClock += bool Frozen, byte SliceFirst, SliceCount
public sealed partial class CombatTimeline { public void StartCast(int slot, SkillAction a, uint starts, int castMs); public void AddSkillBlow(in Blow b, in SkillMotion m, int holdMs);
    public void StartSkillUse(int slot, in SkillMotion m, uint starts, int attackMs, int holdMs); public void AddHeal(uint targetId, int amount, uint at); }
public sealed class UnitView { public void PlayFrozen(PcAnimation a, int frame); public void PlayFor(PcAnimation a, int durationMs, PlayMode mode, byte sliceFirst, byte sliceCount); }
```
- `Skill` → `PcAnimation.Cast`; `Attack` → `Attack1..3` (monstros `Attack`), esticada a `attackMT`; `None` → nada. `Cast` = `PlayFrozen(a, 0)`; `SkillUse` = `PlayFor(OnceHold)` por `max(attackMT, UseHoldMinMs)`, depois `Standby`. Regras de fim do PLAN-0011 §4.6; dano não substitui `Cast`.
- **Número de cura** (FR-8, D16): `NumberKind.Heal` não segue o arco do dano. Medido no vídeo do dono (2026-12-06, 2560x1424; Heal em si mesmo, duas vezes): o número surge no meio do corpo do alvo com cerca de **3 vezes** a altura de um número de dano e espaçamento largo, encolhe até o tamanho normal em cerca de **350 ms**, depois sobe devagar (cerca de 56 px em 1,6 s, ~35 px/s a 2560x1424; em células, a 50 px por célula, `HealRiseSpeed` = 0,7 células/s) e some esmaecendo nos últimos ~400 ms; vida total cerca de **2,3 s**. Um segundo Heal mostra um segundo número enquanto o primeiro ainda sobe. Valores aproximados: ficam em `CombatSettings` (`HealStartScale`, `HealShrinkMs`, `HealRiseSpeed`, `HealLifeMs`, `HealFadeMs`) e em `combat-reference.md`, e o responsável confirma no jogo. O brilho verde em volta do alvo é o efeito da skill (SPEC-0014), não do número.
- `WorldModel.Glide(id, x, y, now, durationMs)`: célula do servidor imediata, posição mostrada linear pelos `Off*`.

### 4.6 Efeitos e sons: `SkillMoments`, `SkillEffectPlayer`, `SkillUnitMarkers` (satisfaz FR-5, FR-10, FR-11, FR-15; FR-16 no §4.11)

```csharp
public enum SkillPlaceKind : byte { Unit, Cell, Travel }
public readonly struct SkillPlace { public readonly SkillPlaceKind Kind; public readonly uint UnitId, FromId, Launches, Arrives; public readonly short X, Y; }
public interface ISkillEffects { int Start(string asset, in SkillPlace place, in EffectPart part, bool loop); void Stop(int token); }
public interface ISkillStage { bool TryUnit(uint id, out Transform unit); bool TryUnitPosition(uint id, out Vector3 p); Vector3 Cell(int x, int y); }
public sealed class SkillMoments {
    public SkillMoments(SkillSettings s, int pendingParts = 4096, int activeParts = 2048, int groups = 1024);
    public void Use(SkillDatabase db, ISkillEffects effects, ISkillStage stage, ISoundCentre sounds, SoundCategory category);
    public int BeginGroup(); public void StartEffect(int effectId, in SkillPlace place, uint startsAt, int group = -1, bool loop = false);
    public void EndGroup(int group); public void Advance(uint now); public void Clear(); }
public sealed class SkillEffectPlayer : ISkillEffects, IDisposable { public SkillEffectPlayer(Transform root, ISkillStage stage, int carriers = 256); public void Advance(uint now); /* + ISkillEffects */ }
```
- **Papéis** (FR-10), filtrados por nível: `Casting` no início do cast (grupo; sem laço forçado, D29); `Caster` no uso; `ToTarget` como `Travel` chegando no primeiro acerto; `BeforeHit` `BeforeHitLeadMs` antes de cada acerto; `Target`/`Hit` em cada acerto; `FirstHit` só no acerto 0 de cada resultado (revisão 2026-12-10, D36; mesmo lugar e pontas do `Hit`); `Ground` na célula; `Release` no fim normal; `Success` no `0x09CB`; `Interrupted` no lançador, no `0x01B9` (§4.4, D37); `PerBlow` em cada `0x01DE`. `Missing` → nada e uma linha info por id.
- **Partes**: `DelayMs`, `Duplicates` × `DuplicateIntervalMs`, `Loop` até o grupo ou `DurationMs`, `Attached`. **Som** na primeira cópia com `Cue`: `PlayOn` se fixada, senão `PlayAt`, categoria `EffectsCategory`; cada início é um pedido (dedupe é da SPEC-0013); `EndGroup` não para sons.
- **Unidades de chão** (FR-11): visível → grupo com `GroundUnitEffect(type)` em loop; sem efeito → quad de `SkillUnitMarkers` (`QuadMesh`); remoção ou ocultação → `EndGroup`.
  - **Revisão 2026-12-10 (FR-11, D34, D35):** o efeito do tipo começa no modo de unidade (`StartEffect` com `group` e um modo de unidade, no lugar do `loop` forçado): parte com `DurationMs` > 0 toca uma vez e recomeça a cada `DurationMs − UnitRestartLeadMs` (no mínimo um tick), cada cópia acabando no seu `DurationMs`; parte `Once` (SPEC-0014 D39) toca uma vez, sem laço nem recomeço; as demais em laço. `EndGroup` para tudo, cópias em curso incluídas. Tipo com `GroundUnitHidden` (SPEC-0014 D38): nada, nem marcador; o marcador fica para o tipo sem linha.
- **Player**: só API da SPEC-0012 (`Play`, `PlayOn`, `Stop`); travel e fixação com altura por carriers em pool (D6). Escala/direção só com `SetPose` (R7); senão uma linha info por id. `PresenterSkillStage` lê `WorldPresenter.ViewOf` e `MapData.CellCenter`.
- Arrays fixos com listas livres; cheio → descarta o mais novo, um aviso; nada de `List`, closures ou strings em `Advance` (FR-15).
- **Revisão 2026-12-07 (FR-16):** `SkillPlace` passa a carregar as duas pontas e os golpes, `ISkillEffects` ganha `UsesHits` e `TryGetHitTime`, `SkillMoments.StartEffect` ganha um filtro de partes e o registro de alinhamento, e o `SkillEffectPlayer` ganha o modo contexto para partes que se posicionam pelos próprios dados. Contratos no §4.11; o resto desta seção não muda.

### 4.7 `SkillPreloads` (satisfaz FR-12)

```csharp
public sealed class SkillPreloads { public SkillPreloads(ISoundCentre centre, int capacity = 512); public void UseData(SkillDatabase db);
    public void OnMapBegun(OwnSkills own); public void OnSkillsChanged(OwnSkills own); public void OnCastStart(int skillId); public void OnMapEnded(); }
```
- Próprio: cues de todas as partes das skills próprias, do `PerBlow` e de todos os efeitos de unidade de chão (D15), num `List<SoundCue>` reutilizado → um `Preload(list, PreloadScope.Map)`; nova `Version` → novo pedido e `Release` do antigo. Início de cast: cues ainda não mantidos, um pedido por skill por mapa. `OnMapEnded` só esquece handles (a SPEC-0013 libera o escopo Map).

### 4.8 Input, cursor, barras, rótulos (satisfaz FR-2, FR-5, FR-7, FR-9)

- **`OwnInput`**: armada → clique em unidade `UseOnUnit(id, shift)`, em célula `UseOnCell` (só chão), sem andar nem atacar; clique direito sem arrasto ou Esc → `Cancel`. Com bloqueio, clique no chão não muda nada.
- **`SkillCursor`** + `MouseCursor.ShowAction(int)`: armada mostra `TargetCursorAction`; `-1` restaura. Chão armado: oculta o `CellCursor` e toca `CellMarkerEffect` num carrier na célula selecionada. **2026-12-13:** esse marcador ao mirar só toca com `WorldSettings.AimGroundMarker` (desligado); sem ele o `WorldBootstrap` passa `-1` ao `SkillCursor`. O marcador do cast (`SkillTimeline`) não muda.
- **`CastBarOverlay`** (955): `QuadMesh` de 64 barras posicionadas como as de HP (D8), preenchimento `(now − Starts) / CastMs`, constantes da SPEC-0014 lidas a cada frame.
- **`SkillLabelsView`** (960): pool de 32 `Label`s UI Toolkit, texto definido só no início, posição por `style.translate`. Emenda T18.1: a camada (`UI/Skills/SkillLabels.uxml`) e cada rótulo (`SkillLabel.uxml`) são UXML, clonados uma vez ao ligar a vista (campos `LayerTree` e `LabelTree`, ligados na cena); o custo por quadro não muda, pois nada é criado depois do pool.

### 4.9 Sessão e configurações (satisfaz FR-1, FR-13, FR-15)

- `WorldSession` ganha `Skills`, `Casts`, `SkillUnits`, `SkillUse`, `SkillTimeline`, `Preloads`, o evento `SkillEvent` e `UseSkills(SkillSettings settings, SkillDatabase db, ISoundCentre sounds, int slots = 2048)`. `SkillSettings : ScriptableObject`: `ApproachRepeatMs` 200, `ReplyWatchMs` 600, `ReplyRetries` 2, `FastMoveWindowMs` 1000, `LabelPool` 32, `CastBars` 64, `EffectsCategory`, `UnitPlaceholderColour`, `UnitRestartLeadMs` 128 (revisão 2026-12-10: 8 ticks da referência, D34); FR-16: `HitAlignWaitMs` 1000 (prazo para o efeito dar os momentos de chegada, §4.11; valor de engenharia, não por skill).
- Handlers como PLAN-0010 §4.6. `EndMap` → `SkillUse.Cancel`, `Casts.Clear`, `SkillUnits.Clear`, `SkillTimeline.Clear`, `Preloads.OnMapEnded`; `BeginMap` → `SkillTimeline.Use`, `Preloads.OnMapBegun`. `UNIT_SLIDE`/`UNIT_SNAP` consultam `OnPositionJump`; `UNIT_VANISH` termina o cast.
- `WorldBootstrap`: campo `SkillSettings Skills`; `SkillDatabase.LoadAsync()`; falha → `LogError` e só modelo. Marcador de profiler `World.Skills`.

### 4.10 Ferramentas dev (satisfaz FR-3, FR-14)

Tudo em `Uninarok.World.Dev` (`defineConstraints: UNITY_EDITOR || DEVELOPMENT_BUILD`), anexado por `WorldDevTools.Attach`.

```csharp
public struct SkillDevRow { public int SkillId, Learned, Sp, Range; public SkillTarget Target; public bool CanLearn; }
public static class SkillDevRows { public static int Build(SkillDatabase db, int job, OwnSkills own, SkillDevRow[] rows); }  // job + cadeia Parent (D18)
public sealed class SkillDevWindow : MonoBehaviour { public void Toggle(); }                                                // uGUI
```
- **Janela** (FR-3): `/skills` alterna. Linhas de `SkillDevRows` (job de `Entity.Job` do próprio, via `TryGetJob`/`SkillsOf`), reconstruídas quando `OwnSkills.Version` ou o job muda: ícone (`SpriteCatalog.TryGetSkillIcon`), nome, nível aprendido (0 se ausente), SP, alcance, tipo.
  - **Aprender** (D19): habilitado com `Upgradable`; envia `OwnCharacter.Command("@skpoint 1")` e depois chama `OwnSkillUse.Learn(id)`, que envia `UPGRADE_SKILL`, nessa ordem. A janela não envia pacotes. A resposta (`0x010E`, `0x010F`) atualiza a lista.
  - **Usar**: `OwnSkillUse.Choose(id, nível)` com nível de 1 ao aprendido; mostra o resultado na linha.
- **`/skill <id ou nome> [nível]`**: resolve entre as skills próprias por id, `IdName` com ou sem prefixo, ou nome sem espaços, sem diferenciar maiúsculas; ambiguidade lista as opções; imprime o resultado (`"level 11 above learned 10"`).
- **F7** alterna `SkillDebugView` (4 Hz): skills, armada, cast e bloqueio, delays, últimos 20 `SkillEvent`s, recusas, unidades.
- `docs/devtools-commands.md`: `/skill`, `/skills` na §1.7 "Skills (SPEC-0015)", F7 no §2, no mesmo commit.

### 4.11 Contexto dos efeitos e golpes alinhados (satisfaz FR-16; e FR-8, FR-10, FR-13, FR-15)

Consome o PLAN-0012 §4.12 e §4.16 sem mudá-los. O núcleo (`Uninarok.World`) continua sem referência a `Uninarok.Effects`: tudo o que vem da SPEC-0012 passa por `ISkillEffects`, implementado pelo `SkillEffectPlayer` (`World.View`).

```csharp
// Uninarok.World (SkillMoments.cs)
public readonly struct SkillPlace
{
    public readonly SkillPlaceKind Kind;                 // Unit, Cell, Travel (sem mudança)
    public readonly uint UnitId, FromId, Launches, Arrives; public readonly short X, Y;
    // FR-16: UnitId = a âncora (Unit, Travel); FromId = a outra ponta em todos os tipos (0 = nenhuma → a âncora)
    public readonly short Hits;                          // golpes do resultado do servidor; < 1 → 1
    public readonly int Align;                           // ≠ 0: id de alinhamento do resultado retido (só partes UsesHits)
    public SkillPlace(SkillPlaceKind kind, uint unitId = 0, uint fromId = 0, uint launches = 0, uint arrives = 0,
                      short x = 0, short y = 0, short hits = 1, int align = 0);
}
public interface ISkillEffects
{
    int Start(string asset, in SkillPlace place, in EffectPart part, bool loop);
    void Stop(int token);
    bool UsesHits(string asset);                                   // EffectSystem.UsesHits: O(1), sem carregar o asset
    bool TryGetHitTime(int token, int hit, out float seconds);     // EffectSystem.TryGetHitTime; segundos de efeito desde o Start
}
public enum SkillPartFilter : byte { All, HitsOnly, NoHits }
public enum SkillHitTimes : byte { Waiting, Ready, Failed }
public sealed class SkillMoments                                   // só os acréscimos
{
    public void StartEffect(int effectId, in SkillPlace place, uint startsAt, int group = -1, bool loop = false,
                            SkillPartFilter filter = SkillPartFilter.All);
    public bool UsesHits(int effectId);                            // alguma parte com ISkillEffects.UsesHits(asset)
    public SkillHitTimes HitTimes(int align, Span<uint> into);     // into[i] = momento do servidor da chegada do objeto i
    public void Forget(int align);
}

// Uninarok.World (CombatTimeline.cs, código da SPEC-0011)
public sealed partial class CombatTimeline                         // só os acréscimos
{
    public int HoldSkillBlow(in Blow blow, in SkillMotion m, int holdMs, uint deadline);   // > 0: token; 0: sem vaga (mostrado como AddSkillBlow)
    public void ReleaseSkillBlow(int token, ReadOnlySpan<uint> hitAt);                    // vazio: temporização da SPEC-0011
}
```

- **Pontas por papel** (FR-16, "a âncora é o alvo, ou a célula; o conjurador nos papéis no conjurador"). Tudo vem dos ids dos pacotes; nada por skill:

| Papel ou efeito | Tipo | Âncora (`UnitId` ou `X`,`Y`) | Outra (`FromId`) | `Hits` |
|---|---|---|---|---|
| `Casting`, aura de cast, `Release` | Unit | conjurador | alvo do cast (0 se chão) | 1 |
| lock-on | Unit | alvo do cast | conjurador | 1 |
| marcador de célula do cast | Cell | célula do cast | conjurador | 1 |
| `Caster` (uso), `PerBlow` | Unit | conjurador | alvo do pacote (0 se chão ou si mesmo) | `count` do `0x01DE`, senão 1 |
| `ToTarget` | Travel | alvo | conjurador | `count` |
| `BeforeHit`, `Target`, `Hit` | Unit | alvo | conjurador | `count` |
| `Success` | Unit | alvo (ou conjurador sem alvo) | conjurador | 1 |
| `Ground` (cada `0x0117`, como cada meteoro do Meteor Storm, `skill.cpp` 12713/4601) | Cell | célula do pacote | conjurador | 1 |
| efeito de unidade de chão (FR-11) | Cell | célula da unidade | criador | 1 |

- **Uma vez por resultado** (FR-16). Um resultado é um `0x01DE` (um alvo; Magnum Break em 5 monstros são 5 resultados). `SkillTimeline.OnDamage` pergunta `RolesUseHits(skill, level)` (alguma parte dos papéis `ToTarget`, `BeforeHit`, `Target`, `Hit` com `UsesHits`; laço sobre as refs, sem alocar). Não → o caminho atual, só com pontas e `Hits` novos. Sim → o resultado é **retido**:
  1. `token = CombatTimeline.HoldSkillBlow(blow, m, hold, deadline)` com `deadline = first + SkillSettings.HitAlignWaitMs`: o movimento do conjurador começa agora; os números não são agendados ainda, mas o golpe retido conta em `PendingOn` (a morte do alvo espera, PLAN-0011 FR-9).
  2. `align` novo (contador ≠ 0); `ToTarget` agora e `BeforeHit`/`Target`/`Hit` do golpe 0 nos seus momentos de hoje, todos com `SkillPartFilter.HitsOnly`, `Hits = count` e `Align = align`: cada parte `UsesHits` começa **uma vez** com todos os golpes. As partes de `ToTarget` que **não** usam golpes começam no mesmo momento, com `SkillPartFilter.NoHits`, o mesmo `Travel` (do pacote até o primeiro acerto do servidor) e sem `Align`: não esperam a chegada dos objetos (D27).
  3. Um `HeldResult` (array fixo de 256; cheio → caminho atual com um aviso por sessão) guarda token, align, ids, skill, nível, golpes, `first` e o prazo.
  4. `SkillTimeline.Advance`, antes de `_moments.Advance`: para cada retido, `HitTimes(align, stackalloc uint[64])`. `Ready` → esses momentos; `Failed` ou prazo vencido → `now + i × MultiHitGapMs`. Um golpe sem tempo próprio (o efeito tem menos objetos que golpes) usa o anterior + `MultiHitGapMs`; momentos nunca antes de `now` nem fora de ordem.
  5. Com os momentos: `ReleaseSkillBlow(token, momentos)` (números, dano e total saem quando cada objeto chega); `BeforeHit` (momento − lead, nunca antes de `now`), `Target` e `Hit` de cada golpe com `SkillPartFilter.NoHits`; os ganchos `Hit` (FR-13) nesses momentos; `Forget(align)`.
- **`SkillMoments`**: `StartEffect` aplica o filtro por parte (`HitsOnly` só partes `UsesHits`, `NoHits` só as outras). Na cópia 0 de uma parte `UsesHits` com `Align ≠ 0`, guarda (align, token, `now` do início) num array fixo (512; cheio → `Failed` daquele align); `Start` negativo → `Failed`. `HitTimes`: sem registro → `Waiting`; senão `TryGetHitTime(token, i)` para cada golpe, `Ready` quando o golpe 0 responde (o golpe i sem resposta recebe `into[i] = 0`, o marcador de "sem tempo próprio", e a `SkillTimeline` aplica a regra acima; D26), convertido para servidor por `início + segundos × 1000` (o player nunca muda a velocidade; D24). Mais de uma parte `UsesHits` no mesmo resultado: vale a primeira registrada.
- **`CombatTimeline`**: `HoldSkillBlow` guarda o `Blow` num array fixo de golpes retidos (256) e chama `StartSkillUse`; `ReleaseSkillBlow` chama `AddNumbers` com os momentos dados (parte i do multi-hit em `hitAt[i]`, total junto; mão esquerda relativa a `hitAt[0]`); `Advance` solta pelo prazo um retido esquecido, a partir de `now`. `AddSkillBlow(in Blow, in SkillMotion, int)` continua igual. `Clear` esquece os retidos.
- **Sem deslocamento duplicado** (D23). `SkillEffectPlayer.Start` escolhe o modo pelo `EffectPart.Kind` da SPEC-0014, nunca pela skill:
  - `Str`, `Sprite`, `Quad`, `Cylinder`, `Model`: como hoje (carrier de trajeto com lerp no `Travel`, carrier de altura ou `PlayOn` da unidade). Esses tipos não usam a outra ponta nem os golpes.
  - `Procedural` e as partes por dados (`EffectPartKind.Part`, `Ring`, `Spr`, `Shake`, do PLAN-0014 §4.1): **modo contexto**, sem carrier e sem lerp: `EffectSystem.Play(asset, new EffectContext(âncora, outra, hits), loop)` com âncora `EffectEnd.Entity(UnitId)` (Unit, Travel) ou `EffectEnd.At(stage.Cell(X, Y))` (Cell), outra `EffectEnd.Entity(FromId)` ou `default`. O próprio efeito segue a entidade ou faz o trajeto pelos seus dados (`attachedEntity`, `toSrc`/`fromSrc`, família). `HeightOffset` da SPEC-0014 não é somado nesse modo (os dados de posição do efeito o dizem); uma parte com altura ≠ 0 dá uma linha info por asset.
  - O slot do token continua (sem mover o carrier) para `Stop`, `IsActive` e `TryGetHitTime(token, …)` → `EffectSystem.TryGetHitTime(handle, …)`.
- **Entidades**: `EffectSystem.Entities` (`PresenterEffectEntities`) é definido pelo `WorldBootstrap` na tarefa da SPEC-0012 (PLAN-0012 §3); esta spec só o usa. Uma entidade que some: a SPEC-0012 termina na última posição conhecida.
- **Som**: sem mudança (§4.6); uma parte `UsesHits` iniciada uma vez toca seu cue uma vez por resultado.
- **Custo** (FR-15): `SkillPlace` continua struct por `in`; arrays fixos; `stackalloc` de no máximo 64 golpes (`MaxHitsPerPacket`); `UsesHits(asset)` é O(1) no índice; nada de strings, `List` ou closures por frame.

## 5. Threading e ciclo de vida (satisfaz FR-15, FR-16)

- Thread principal; handlers de rede já rodam nela. Ordens de execução no §2.
- `OwnSkills` vive com a sessão; casts, unidades, pendentes e grupos pertencem ao mapa (limpos em `EndMap`). `SkillDatabase` carregado e liberado por `WorldBootstrap`.
- Alocação: arrays dimensionados nos construtores (FR-16: resultados retidos, registro de alinhamento, golpes retidos da `CombatTimeline`); `SkillEvent` e `SkillPlace` por `in`. Os momentos de chegada vêm de `EffectSystem.TryGetHitTime` na thread principal, lidos no `SkillTimeline.Advance` (o runtime de efeitos já ticou no frame anterior; um frame de atraso aceito). Permitido: `SKILL_LIST`, o primeiro aviso por id, a lista de preload ao mudar, a janela dev.

## 6. Plano de testes

### 6.1 Testes

EditMode salvo indicação; `SkillDatabase.Create` sobre assets feitos à mão e `FakeSoundCentre`. `NeedsData` = fixtures do §6.2, assets da SPEC-0014 ou catálogo (`[Category("NeedsData")]`, ignorados com mensagem). **Teste primeiro**: pacotes, `OwnSkills`, `SkillRules`, `OwnSkillUse`, `SkillMoments`, `SkillPreloads`, ganchos, `SkillDevRows`.

| Grupo | Cobre | Dados |
|---|---|---|
| Tamanho e decodificação de cada pacote do §4.1; `_ZeroAllocation1000Decodes` dos quentes; `UPGRADE_SKILL` 4 bytes | FR-1, FR-3, FR-15 | amostras NeedsData |
| `OwnSkills_*`: list/add/update/level-up/remove, entre mapas, reset no personagem, delay 46, cooldown, `Version`, aviso único por id | FR-1, FR-9 | — |
| `SkillRules_*` (tabela `inf`, ofensiva/suporte/Shift, Free Cast e guild, `UseHoldMs`, Doram); `OwnCharacter_RequestWalk_CastingLocked_*`, `_FreeCast_Sends` | FR-2, FR-4, FR-7 | — |
| `OwnSkillUse_*`: si mesmo sem armar; bloqueios; Increase AGI próprio/jogador/Shift-monstro e sem Shift nada; chão; cancelar; aproximação; watchdog; envio cancela combate; recusa com texto da tabela | FR-2, FR-9 | — |
| `OwnCombat_*` do PLAN-0011 após `RangeApproach` | FR-2 (regressão) | — |
| `SkillTimeline_Motion_*` (Bash, Fire Bolt, monk, doram, Body Relocation, padrão; frame 0; `max(attackMT, 400)`; Glide), `UnitClock_Frozen_*`, `UnitView_PlayFor_Slice` | FR-4 | — |
| `SkillTimeline_Cast_*` (barra, aura, lock-on, chão, tempo 0, `Hide*`, Auto Counter, nome só de jogador), `_End_*` (cancelamento, `CastEnd` antes de `Used`) | FR-5, FR-6 | — |
| `SkillTimeline_Blow_*` (Bash, Double Strafe, Magnum Break, miss/endure, Increase AGI); `_Heal_GreenNumber`; `NumberMotion_Heal_*` (surge grande, encolhe, sobe devagar, esmaece) | FR-8 | — |
| `SkillMoments_*`: papéis nos momentos (before-hit 200 ms ±1 frame), `PerBlow`, linha ausente, duplicatas, loop, sons (lugar, sem cue, 5 alvos 5 pedidos, `EndGroup` não para som); unidades com efeito ou placeholder; `SkillUnits_*` | FR-10, FR-11 | — |
| `SkillPreloads_*` (carregar mapa, nova versão libera a antiga, cast de monstro, nada aberto após troca) | FR-12 | — |
| `SkillTimeline_Hooks_*` (ordem do Fire Bolt, Fire Wall, listener que lança) | FR-13 | — |
| **Teste primeiro (FR-16)** `SkillTimeline_Context_*`: pontas e `Hits` entregues por papel e por pacote (tabela do §4.11: cast, lock-on, uso, `ToTarget`, por golpe, `Success`, cada `0x0117` do Meteor Storm, unidade de chão); `_UsesHits_StartsOncePerResult` (Fire Bolt nível 5 com parte `UsesHits` falsa: um início com `Hits` 5, não 5; Magnum Break em 5 alvos: 5 inícios); `_UsesHits_NumbersAtArrival` (números e ganchos `Hit` nos momentos de `TryGetHitTime`), `_UsesHits_FallbackAtDeadline`, `_UsesHits_StartFailed_FallsBackNow`, `_FewerObjectsThanHits`, `_HeldFull_UsesServerTiming`; `SkillMoments_Filter_*` e `SkillMoments_HitTimes_*` (`Waiting`/`Ready`/`Failed`, conversão para servidor, cópia 0 só); `CombatTimeline_HoldSkillBlow_*` (sem números até soltar, morte segurada, multi-hit e total nos momentos dados, prazo, `Clear`) | FR-8, FR-10, FR-13, FR-16 | — (fakes com `UsesHits` e `TryGetHitTime` programáveis) |
| PlayMode `SkillEffectPlayer_Context_*`: `Procedural` em `Travel` não usa carrier nem lerp (a posição do objeto da instância é a âncora); `Str` em `Travel` segue com o lerp; `TryGetHitTime` repassado; altura em modo contexto dá uma linha info | FR-16 | `EffectSystem` com contexto (PLAN-0012 §4.12) |
| `Skills_ZeroAllocation_*` estendido com resultados retidos (50 lançadores, partes `UsesHits` falsas) | FR-15, FR-16 | — |
| Manual (evidência): Fire Bolt 5 (5 lanças, cada número na chegada, alvo andando), Fire Ball (do conjurador ao alvo), Soul Strike (uma alma por golpe), Meteor Storm (um meteoro por célula avisada) | FR-16 | servidor local, assets da SPEC-0012/0014 |
| `SkillDevRows_*` (job + pais, nível 0, `CanLearn`), `SkillDevWindow_Learn_SendsSkpointThenUpgrade`, `_Use_CallsChoose`, `SkillDevCommands_*` (parse, resolução) | FR-3 | catálogo NeedsData |
| `SkillDebugView_ListsEventsAsReceived` | FR-14 | — |
| `Skills_ZeroAllocation_300Units50Casting100Numbers` (600 frames após warm-up) | FR-15 | — |
| `WorldSession_SkillReplay_<fixture>` (lista = `@skilllist`, unidades = plugin, ganchos, SP = `@stats`); `SkillDataBinding_SuccessSetComplete` | FR-1, FR-4, FR-9, FR-10, FR-11, FR-13 | NeedsData |
| PlayMode: `SkillEffectPlayer_*`, `CastBarOverlay_*` (linear, constantes, 0 B com 50 barras), `SkillLabelsView_*`, `SkillCursor_*`, `MouseCursor_ShowAction_*` | FR-2, FR-5, FR-10, FR-15 | catálogo NeedsData |
| Build de release: nenhum tipo de `World.Dev`; `/skill` desconhecido | FR-3, FR-14 | build |

### 6.2 Verificação no servidor e evidência

Sem fixtures gravadas (dono, 2026-12-06): os pacotes são conferidos no código do Hercules e no servidor local; o dono fornece capturas quando quiser ou ao achar um erro, e `WorldSession_SkillReplay_*` e `SkillDataBinding_SuccessSetComplete` do §6.1 não são escritos até lá. Evidência (profiler, screenshots) em `evidence/`.

## 7. Migração e compatibilidade

- Novas refs de assembly do §3; `AudioArchitectureTests` e `SkillDataArchitectureTests` seguem válidos.
- Código implementado alterado, uma tarefa cada, testes existentes como guarda: `MotionKind`, `NumberKind`, `UnitMotion`, `WalkRequestResult.Casting`, `RangeApproach`, `OwnCharacter.RequestWalk`/`WalkFor`, `OwnInput`, `MouseCursor.ShowAction`, `QuadMesh` público, `WorldModel.Glide`, `UnitClock`/`UnitView`, `CombatSettings.NumberHeal` (com `combat-reference.md`), `WorldBootstrap.Skills`.
- `EffectSystem.SetPose` só se R7 for aceito (nota no PLAN-0012 §8). Nenhum asset gerado é reconstruído.
- **FR-16 (revisão 2026-12-07)**, código já implementado que muda, uma tarefa cada, testes existentes como guarda:
  - `SkillPlace` (campos `Hits`, `Align` no fim do construtor; `FromId` passa a ser a outra ponta em todo tipo): chamadas com parâmetros nomeados nos testes continuam compilando.
  - `ISkillEffects` (+ `UsesHits`, `TryGetHitTime`): `FakeSkillEffects` (`SkillMomentsKit.cs`) e `CountingEffects` (`SkillZeroAllocationTests.cs`) ganham as implementações (padrão: false).
  - `SkillMoments.StartEffect` (filtro opcional), registro de alinhamento; `SkillTimeline` (`StartRoles` com filtro, `StartCastEffects`, `BeginUse`, `OnDamage`, `PerBlowEffect`, `OnNoDamage`, `OnGround`, `OnUnit`, `Advance`); `SkillSettings.HitAlignWaitMs` e o asset `Settings/World/SkillSettings.asset`.
  - `CombatTimeline` (SPEC-0011): `HoldSkillBlow`, `ReleaseSkillBlow`, `AddNumbers` com momentos dados, `PendingOn` contando retidos, `Clear`; `AddSkillBlow` sem mudança de comportamento (`CombatTimelineTests` como guarda).
  - `SkillEffectPlayer.Start`/`Advance` (modo contexto); `SkillEffectPlayer_TravelArrivesAtTarget` continua válido (tipo STR).
- Depende de código ainda não feito de outras specs: `EffectSystem.Play(path, in EffectContext, loop)`, `UsesHits`, `TryGetHitTime` e `PresenterEffectEntities` (PLAN-0012 §4.12, §4.14, §4.16); os tipos de parte por dados e `Sound` em `EffectPartKind` (PLAN-0014 §4.1 e §4.8). As tarefas do FR-16 vêm depois dessas.

## 8. Decisões

| # | Decisão | Rejeitado | Por quê |
|---|---|---|---|
| D1 | Núcleo em `Uninarok.World`, view em `World.View`/`World.UI` | Assemblies `Uninarok.Skills(.View)` | Usa internos de `OwnCharacter`, `OwnCombat`, `CombatTimeline` e presenter |
| D4 | Watchdog de resposta | Esperar resposta "muito longe" | O servidor não responde (S4) |
| D5 | Golpes por `CombatTimeline.AddSkillBlow`; aproximação por `RangeApproach` extraído de `OwnCombat` | Segundo sistema de números; cópia da aproximação | Uma aparência e uma regra de alcance, sem alocação |
| D6 | Trajeto e altura por carriers em pool | API "travel" na SPEC-0012 | `PlayOn` já segue um transform |
| D7 | Escala/direção por `EffectSystem.SetPose`, só se R7 aceito | Ignorar em silêncio; renderer próprio | A API atual não aplica esses dados |
| D8 | Barras em `QuadMesh`; texto em `Label`s UI Toolkit | Barras em UI Toolkit; texto em sprites | 0 B/frame e pixel exato (PLAN-0011 D6); texto precisa de fonte |
| D10 | Delay de `0x0983` ícone 46, cooldown de `0x043D`; tipo de alvo pelos bits `inf` | Calcular pelo banco; tabela na SPEC-0014 | É o que o servidor envia; predição fora de escopo |
| D12 | `SA_FREECAST` e `KN_AUTOCOUNTER` por `IdName` | Ids numéricos; flags novas na SPEC-0014 | São regras, não valores de exibição |
| D13 | Unidades de skill fora de `Entity` | Slots de `Entity` | Entidades seriam selecionadas e atacadas |
| D15 | Preload inclui todos os efeitos de unidade de chão | Preload na primeira aparição | A SPEC-0014 não mapeia skill → tipo de unidade; a tabela é pequena |
| D16 | Número de cura só com flag `HealAmount` da SPEC-0014, com movimento próprio (`NumberMotion` do `Heal`: surge grande, encolhe, sobe devagar, esmaece) | Todo `level` de `0x09CB`; lista no código; mesmo tamanho e arco do dano | S8; lista seria valor por skill; o vídeo do dono (2026-12-06) mostra um feedback diferente do dano |
| D17 | Texto de recusa sobre o personagem, com os rótulos | Linha de comando dev; chat | Visível em todo build; chat fora de escopo |
| D18 | Janela dev: job + cadeia `Parent`, uGUI, aberta por `/skills` | Só o job atual; UI Toolkit; hotkey | Swordsman também tem skills de novice; segue as views dev existentes |
| D19 | Aprender = `@skpoint 1` + `0x0112`, só com `Upgradable` | Só `0x0112`; `@allskill`; contar pontos pelo `PARAMETER_CHANGE` | Funciona com personagem novo, por linha, sem gastar ponto em skill bloqueada |
| D20 | (T1.2) Duas exceções às regras de Packet-Implementation, só nestes pacotes: `SKILL_UNIT_ENTRY` chama `NetLog.Warn` no construtor quando o payload não tem 19 bytes (mais bytes: decodifica o começo; menos: lança `PacketFormatException`); `SKILL_LIST`/`SKILL_ADD` expõem `Name` como `string` (frios, convertido por `WireText`, como `OWN_MESSAGE`) | Aviso no handler; `FixedString128Bytes` no registro | Só o construtor vê o comprimento do payload (§4.1 "outro comprimento → aviso"); o nome é lido uma vez por login e só a UI dev o usa; o caminho normal continua sem alocar |
| D21 | (T3.1, auditoria) Três correções locais ao §4.3: **(a)** a janela do watchdog é `ReplyWatchMs + max(0, LastRoundTripMs)`; **(b)** a caminhada de aproximação de uma skill termina o ataque em curso (`STOP_ATTACK` se pedido, `OwnCombat.Cancel()`); **(c)** `Choose` arma durante cast/delay/cooldown e o bloqueio vale no clique | Janela fixa de 600 ms; só o pedido enviado cancela o combate; bloquear também o armar | (a) com volta acima de 600 ms o pedido repetido chega depois do aceito: skill instantânea usada duas vezes (SP, gemas) ou recusa `SKILLINTERVAL` falsa (`clif_parse_UseSkillToPosSub`, `unit_skilluse_id2`); (b) `unit_walk_toxy` chama `stop_attack` no servidor, e o `OwnCombat` que seguisse "atacando" reaproximaria e pediria ataque, apagando o pedido retido (`stop_stepaction`); (c) `OwnCharacter_RequestWalk_CastingLocked_DoesNotCancelArmedSkill` arma durante o cast, e o servidor só confere no pedido |
| D22 | (T7.2) D16 troca o teste `NumberMotion_Heal_SameSizeAndArcAsADamageNumber_Green` por `NumberMotion_Heal_Green_BothOwners` (só a cor) e a vida do `Heal` em `CombatTimeline_AddHeal_ShowsAtItsMoment_GreenAndHoldsNoDeath` passa a ser `HealLifeMs`: ambos afirmavam o arco e a vida do dano; `HealRiseSpeed` é em células/s (0,7 = ~35 px/s a 2560x1424, 50 px por célula, como o miss em `combat-reference.md`); `HealHeight` (1 célula) é um campo a mais | Manter as asserções antigas; px/s em `CombatSettings` | Consequência de D16, não enfraquecimento; `NumberMotion` trabalha em células |
| D23 | (Revisão 2026-12-07, novo FR-16) Modo de reprodução escolhido pelo `EffectPart.Kind`: STR, sprite, quad, cilindro e modelo seguem com carriers (D6); procedural e partes por dados tocam com `EffectContext` (âncora, outra ponta, golpes) e sem carrier, de modo que o trajeto é só o do efeito (PLAN-0012 §4.16) | Contexto para todos os tipos com âncora = carrier; carrier de trajeto também para procedurais; uma coluna "faz o próprio trajeto" na tabela da SPEC-0014 | Com o carrier o objeto da instância andaria do conjurador ao alvo e o procedural ainda desenharia seu trajeto: deslocamento em dobro; os tipos antigos não leem a outra ponta, e mudar o caminho deles quebraria o que já funciona; o tipo já está no dado, uma coluna repetiria o que o asset sabe |
| D24 | (Revisão 2026-12-07, FR-16) Resultado com parte `UsesHits` é retido: o efeito começa uma vez com os golpes do pacote, e números, partes por golpe restantes e ganchos `Hit` saem nos momentos de `TryGetHitTime` (convertidos por início + segundos), com prazo `HitAlignWaitMs` e volta à temporização da SPEC-0011 | Iniciar a parte uma vez por golpe; números na temporização do servidor e só o efeito alinhado; calcular os momentos a partir dos dados no pacote (o asset pode ainda carregar) | O FR-16 pede um início por resultado e números na chegada; só a instância do efeito conhece seus tempos (PLAN-0012 D47 só dá `UsesHits` sem carregar); o prazo evita um número perdido quando o asset falha |
| D25 | (Revisão 2026-12-07, FR-16) Golpes retidos dentro da `CombatTimeline` (`HoldSkillBlow`/`ReleaseSkillBlow`), contando para segurar a morte | Guardar o `Blow` só na `SkillTimeline` e chamar `AddSkillBlow` depois | O pacote de morte chega logo após o dano; sem um golpe pendente a morte apareceria antes da chegada do objeto (PLAN-0011 FR-9) |
| D26 | (Owner, 2026-12-08, FR-16) Em `HitTimes`, um golpe sem tempo próprio recebe `into[i] = 0`; a `SkillTimeline` aplica "anterior + `MultiHitGapMs`" | A `SkillMoments` preencher o momento, recebendo o intervalo do multi-hit | A regra fica num só lugar e as assinaturas não mudam |
| D27 | (Owner, 2026-12-08, FR-10/FR-16) Num resultado retido, as partes de `ToTarget` sem `UsesHits` (projétil STR, som de lançamento) começam no pacote, com o tempo do servidor | Começá-las junto dos números, no `Release` (visual e som atrasados); descartá-las | O lançamento sai na hora, como numa skill comum; a chegada pode não coincidir com a dos objetos, o mesmo tipo de diferença que o R18 aceita |
| D28 | (Owner, 2026-12-09, FR-4) Do `STATUS_CHANGE` o cliente passa a tratar também o ícone 29 (Fingir de Morto), só para a pose; nenhum outro visual de status | Sistema geral de visuais de status (fora de escopo); usar o byte de estado do pacote de entrada (não cobre quem já está à vista) |
| D29 | (Revisão 2026-12-09, FR-5) Refs `Casting` tocam sem laço forçado; aura, lock-on e marcador continuam em laço, e parte marcada `Loop` dura até o fim do cast | Manter o laço (repete o clarão de um tiro de Disparo Violento); um papel novo só para isso |
| D30 | (Revisão 2026-12-09, FR-10) Juntar o uso por janela só entre tipos de pacote diferentes | Tirar o tick da chave (engoliria usos rápidos repetidos); não anunciar `Used` no sem-dano (skills só de suporte ficariam sem efeito) |
| D31 | (Revisão 2026-12-09, FR-5) O nome da skill sem tempo de cast sai no uso | Sair no pacote de cast com tempo 0: Identificar Item e Comércio passariam a mostrar nome |
| D32 | (Revisão 2026-12-09, FR-8) Reconhecer a abertura pelo dano -30000 | Lista de skills no cliente: o servidor decide quem usa a abertura |
| D33 | (Revisão 2026-12-10, FR-4) Usar o `CastFrozen` que a tabela de motion já guarda | Regra por skill no código; tocar a pose no uso (o GIF se abaixa no começo) |
| D34 | (Revisão 2026-12-10, FR-11) Na unidade de chão, a duração de uma parte é o período de recomeço (menos `UnitRestartLeadMs`), como o `length` do rustnarok ("on a ground unit it starts again 8 ticks before that") | Laço nativo da parte (o STR da Fire Wall tem keys além do `length` e tocaria o que a referência corta); ignorar a duração |
| D35 | (Revisão 2026-12-10, FR-11) O tipo sem desenho vem do dado (`GroundUnitHidden`, SPEC-0014 D38) | 0x86 fixo no código; tirar o marcador de todo tipo sem efeito |
| D36 | (Revisão 2026-12-10, Cavaleiro, FR-10) `FirstHit` é um papel tocado no acerto 0, com o mesmo caminho do `Hit` (alinhamento do §4.11 incluído) | Filtro "primeiro golpe" por parte do efeito (o mesmo efeito toca em todo golpe em outras skills) |
| D37 | (Revisão 2026-12-10, Cavaleiro, FR-10) O contra-ataque é o `0x01B9` com a postura armada; a janela é a duração do `SC_AUTOCOUNTER` (400 ms × nível, SPEC-0014 FR-7) | Janela de `AutoCounterStanceMs` (1 s perde o contra-ataque no nível 3 ou mais); ler o ícone de estado (visual de status, fora de escopo); detectar pelo ataque normal seguinte do cavaleiro (não traz id de skill) |
| D38 | (Revisão 2026-12-10, Cavaleiro, FR-5) Nome no uso pela flag `NameOnUse` (SPEC-0014 D47) | Tirar o nome de todo cast sem barra |
| D39 | (Revisão 2026-12-10, Cavaleiro, FR-8) Contagem negativa vale o seu valor absoluto em golpes, com a mesma divisão do número que a positiva: o Hercules manda o dano total sem multiplicar ("negative values just show number of hits", `skill_db.conf`) | Um golpe (hoje; o GIF mostra três números); repetir o dano cheio em cada número (somaria três vezes o dano que o alvo perde) |
| D40 | (Revisão 2026-12-10, Cavaleiro, segunda, FR-10) `Struck` (SPEC-0014 D50) toca no `OnDamage`, no momento do pacote, no alvo, uma vez por resultado (com contagem -3, um); resultado retido também (é parte que não usa golpes, filtro `NoHits` no pacote) | No acerto 0 como o `FirstHit` (é o atraso de 570 ms da Brandir Lança) |
| D41 | (Revisão 2026-12-10, Cavaleiro, terceira, FR-4) O primeiro anúncio de um uso (`BeginUse`, com dano ou sem) vira o lançador para o alvo, como o `OnCast`; o rustnarok faz o mesmo no `SkillUsed` (`caster.face(cell)`). Causa: Perfurar e Estocada não têm cast, então o lançador ficava virado para onde estava | Virar só no golpe de combate (a SPEC-0011 não vira o atacante); virar em todo pacote (um uso em área viraria para cada alvo) |

## 9. Riscos

| # | Risco | Mitigação |
|---|---|---|
| R3 | **Resolvido** (FR-8): número verde exige saber quais skills enviam quantidade (S8); a SPEC-0014 não tinha flag | `SkillFlags.HealAmount` na SPEC-0014 (T7.2a); o movimento do número de cura é próprio (D16, T7.2) |
| R7 | **Decisão**: escala/direção exigem `EffectSystem.SetPose` (mudança na SPEC-0012) | Padrão: não aplicar |
| R9 | Skills com alvo trap não têm alvo clicável | `NotAllowedTarget`; ou BACKLOG |
| R10 | Mudanças em código das SPEC-0009 a 0011 | Uma tarefa por mudança, testes como guarda |
| R12 | `display_status_timers`/`display_skill_fail` desligados | Mostrar o que chega; watchdog encerra pedidos mudos |
| R13 | Partes sem asset da SPEC-0012; valores Lead da SPEC-0014 errados no jogo | Placeholder da SPEC-0012; editar o CSV, sem código |
| R14 | `@skpoint` exige conta GM no servidor dev | Botão só com `Upgradable` |
| R15 | (resolvido, 2026-12-07) `duplicate=-1` é uma cópia por golpe (PLAN-0012 D46): a Soul Strike declara `UsesHits` | — |
| R16 | (FR-16) Os tipos de parte por dados e `Sound` entram em `EffectPartKind` só com a implementação do PLAN-0014. Uma parte `Sound` tem asset vazio e tocaria o placeholder | A tarefa do modo contexto depende dos tipos; `SkillMoments.StartCopy` não chama o efeito para uma parte `Sound` (só o cue), coberto por teste |
| R17 | (FR-16) Relógio do efeito (tempo do Unity) e relógio do servidor divergem; asset que demora a carregar atrasa os números até `HitAlignWaitMs` | Conversão uma vez por resultado, alinhada ao início real; prazo curto com volta à temporização da SPEC-0011; medir no jogo e ajustar `HitAlignWaitMs` |
| R18 | **Resolvido** (2026-12-10): a Fire Ball dá a chegada como momento do golpe (`HitOnArrival`, PLAN-0012 D59), e o resultado é retido como os demais que usam golpes | — |

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | 1 (S1, S2), 4.1, 4.2, 4.9, 6.1, 6.2 |
| FR-2 | 1 (S3, S4), 4.1, 4.3, 4.8, 6.1, D4, D5, D10, R9 |
| FR-3 | 1 (S15), 3, 4.1, 4.3, 4.10, 6.1, D18, D19, R14 |
| FR-4 | 4.4, 4.5, 6.1, D12, D28, D41 |
| FR-5 | 1 (S5), 4.1, 4.2, 4.4, 4.6, 4.8, 6.1, D8, D29, D38 |
| FR-6 | 1 (S6), 4.1, 4.2, 4.4, 6.1 |
| FR-7 | 1 (S14), 4.3, 4.8, 6.1, D12 |
| FR-8 | 1 (S7, S8, S13), 4.1, 4.4, 4.5, 4.11 (números retidos), 6.1, D5, D16, D24, D25, D39, R3 |
| FR-9 | 1 (S11, S12), 4.1, 4.2, 4.3, 4.8, 6.1, D10, D17 |
| FR-10 | 2, 4.4, 4.6, 4.11 (pontas por papel, filtro de partes), 6.1, D6, D7, D23, D30, D36, D37, D40, R7, R13 |
| FR-11 | 1 (S10), 4.1, 4.2, 4.6, 6.1, 6.2, D13, D34, D35 |
| FR-12 | 4.7, 4.9, 6.1, D15 |
| FR-13 | 2, 4.4, 4.9, 4.11 (ganchos `Hit` nos momentos alinhados), 6.1 |
| FR-14 | 3, 4.10, 6.1 |
| FR-15 | 4.6, 4.7, 4.11 (custo), 5, 6.1 |
| FR-16 | 2 (golpes alinhados), 4.4, 4.6, 4.9 (`HitAlignWaitMs`), 4.11, 5, 6.1 (`SkillTimeline_Context_*`, `_UsesHits_*`, `SkillMoments_Filter_*`/`_HitTimes_*`, `CombatTimeline_HoldSkillBlow_*`, `SkillEffectPlayer_Context_*`, manual), 7, D23, D24, D25, R15, R16, R17, R18 |
