# PLAN-0014: Dados de skills

| Implements | [spec.md](spec.md) (SPEC-0014; plano escrito antes da aprovação a pedido do dono, 2026-12-02) | Status | Implemented | Audience | Arquitetos, devs sêniores, IA |
|---|---|---|---|---|---|

> Este arquivo define o **como**. `FR-n` refere-se ao `spec.md`. Fatos e seu status: [original-client-skill-data.md](original-client-skill-data.md) (normativo para os fatos; um fato que este plano muda é corrigido lá no mesmo commit). Reaproveitados: fonte, writer, relatório e menu da família de importadores do [PLAN-0002](../0002-ro-import-foundation/plan.md) (§4.2, §4.7, §4.9, §4.11); leitura de lub (`RoLubReader`, `RoLuaReader`, `RoLuaTables`, `RoSkillTable`) e o padrão de subconjunto libconfig (`RoItemDb`) do [PLAN-0008](../0008-sprite-catalog/plan.md) §4.1, §4.2, D21; chaves de efeito (`EffectPath`, `EffectCatalogIndex`, entradas autoradas) do [PLAN-0012](../0012-effects/plan.md) §4.4, §4.7; o catálogo de cues (`SoundCatalog`, `SoundKey.Comparer`, `ISoundLookup`, `SoundCatalogEditor.Load`) e o centro falso do [PLAN-0013](../0013-audio/plan.md) §4.2, §4.11.

## 1. Restrições e premissas

Satisfaz FR-1, FR-8, FR-9.

- **Nenhum pacote novo, nenhuma biblioteca de terceiros.** Os arquivos lub passam pelo GRF (`RoLubReader`) e pelo nosso leitor de subconjunto de Lua; só tabelas de dados são lidas, funções de acesso são puladas (o leitor já pula `function … end`).
- **Arquivos do client** (dados de trabalho, à mão; nenhum arquivo GRF é aberto), em `Assets/Editor/GRF Resources~/data/`:
  - `luafiles514/lua files/skillinfoz/`: `skillid.lub`, `skillinfolist.lub`, `skillinfolist_enus.lub`, `_ptbr`, `_eses`, `skilltreeview.lub`, `jobinheritlist.lub`.
  - `luafiles514/lua files/skilleffectinfo/`: `skilleffectinfolist.lub`, `effectid.lub`, `actorstate.lub`.
  - `msgstringtable_ml.csv`, em `Assets/Editor/GRF Resources~/data/msgstringtable_ml.csv` (a raiz de dados, não dentro de `luafiles514`): 4.386 linhas × 10 colunas, toda célula é base64 válido de UTF-8, sem chave duplicada; coluna 0 a chave `MSI_*`, 1 ko (4.379 preenchidas), 2 en (4.371), 7 pt (4.371), 9 es (4.367), as outras vazias; 115 chaves começam com `MSI_USESKILL_FAIL` ou `MSI_SKILL_FAIL`.
  - Não lidos: as cópias antigas em `newskillinfo/`, `skillinfolist_data.lub`, `skillinfo_f.lub`, `skilleffectinfo_f.lub`, `skilldescript.lub`, `skilldelaylist.lub` (D11).
- **Formatos descompilados** (GRF `Lub.Decompile` nos dez lubs, 2026-12-02; a estrutura é lida sem encoding definido):

| Arquivo | Formato | Quantidade | Encoding das strings |
|---|---|---|---|
| `skillid.lub` | `SKID = { NV_BASIC = 1, … }` | 1.806 ids (201 `NPC_*`) | ASCII |
| `jobinheritlist.lub` | `JOBID = { JT_NOVICE = 0, … }`; `JOB_INHERIT_LIST = { [JOBID.JT_SWORDMAN] = JOBID.JT_NOVICE, … }`; `JOB_INHERIT_LIST2` (jobs de 3ª `_H` → não-`_H`, não usado); chamadas `setmetatable` (ignoradas) | 326 ids de job (incl. `_H`, `_B`, 3ª/4ª); 143 filho → pai | ASCII |
| `skilltreeview.lub` | `SKILL_TREEVIEW_FOR_JOB = { [JOBID.JT_NOVICE] = { [0] = SKID.NV_BASIC, [7] = SKID.NV_FIRSTAID }, … }` (chave = slot da árvore, valor = skill); chamadas `JobSkillTab.ChangeSkillTabName(…)` (ignoradas); precisa de `SKID` e `JOBID` como imports | 79 jobs | ASCII |
| `skillinfolist.lub` | `SKILL_INFO_LIST = { [SKID.SM_BASH] = { "SM_BASH", SkillName = "…", MaxLv, SpAmount = {…}, bSeperateLv, AttackRange = {…}, _NeedSkillList = {{SKID.X, n}} }, … }`; idioma base pt-BR (LATAM) | 1.558 skills | Windows-1252 |
| `skillinfolist_enus/_ptbr/_eses.lub` | `SkillInfoList_string = { [SKID.X] = { SkillName = "…" } }` | 1.559 cada | Windows-1252 |
| `skilleffectinfolist.lub` | `SKILL_EFFECT_INFO_LIST = { [SKID.KO_JYUMONJIKIRI] = { beginMotionType = ACTOR_STATE.ST_ATTACK2, waveFileName = "effect\\cru_holy cross.wav", targetWaveFileName, targetEffectNum = 1, targetEffectID = { EFID.EF_X }, onTarget = true, effectNum, effectID = {…}, toTargetEffectNum/ID, groundEffectNum/ID, beginEffectID, LaunchZC_USE_SKILL = true } }` | 66 linhas (3 `NPC_*`, 0 nos jobs cobertos); 67 nomes `EF_*` distintos, todos em `effectid.lub`; estados usados: `ST_ATTACK2`, `ST_NINJAREADY`, `ST_NINJASKILL2` | CP949 (18 nomes de wav com bytes coreanos) |
| `effectid.lub` | `EFID = { EF_BEGINSPELL = 12, EF_BASH = 16, EF_MAGNUMBREAK = 17, … }` | 121 nomes | ASCII |
| `actorstate.lub` | `ACTOR_STATE = { ST_STAND = 0, … }` | 46 estados | ASCII |

- **Pais** (`JOB_INHERIT_LIST`): Dancer ← Archer; `JT_TAEKWON` ← Novice; `JT_STAR`, `JT_LINKER` ← Taekwon; `JT_GUNSLINGER`, `JT_NINJA`, `JT_SUPERNOVICE` ← Novice; `JT_NOVICE_H` e as demais primeiras classes `_H` ← seu job base.
- **Hercules** `Hercules-2026.09/db/re/skill_db.conf` (libconfig) é lido para `Id`, `Name` e três booleanos dentro de `SkillInfo: { … }`: `Guild`, `FreeCastNormal`, `FreeCastReduced` (`GuildOnly` é uma flag de alvo, não esta). Nenhuma skill deste db marca flag de free cast; `LG_EXEEDBREAK` é fixada no servidor (`unit.cpp` 1236-1242, 1879, 2040; `skill.cpp` 6446, 12088), então é uma linha de flag autorada, `FreeCastReduced`, fonte Server (§4.4). O leitor ainda lê as duas flags, testado em um fragmento montado no teste.
- **Jobs com lista** (79): `JT_NOVICE`, `JT_SUPERNOVICE`, as seis primeiras classes, as treze segundas classes clássicas, `JT_TAEKWON`, `JT_STAR`, `JT_LINKER`, `JT_GUNSLINGER`, `JT_NINJA`, treze segundas classes transcendentes (`JT_KNIGHT_H`, `_PRIEST_H`, `_WIZARD_H`, `_BLACKSMITH_H`, `_HUNTER_H`, `_ASSASSIN_H`, `_CRUSADER_H`, `_MONK_H`, `_SAGE_H`, `_ROGUE_H`, `_ALCHEMIST_H`, `_BARD_H`, `_DANCER_H`), depois jobs de terceira e quarta classe, `JT_SUPERNOVICE2`, `JT_REBELLION`, `JT_KAGEROU`, `JT_OBORO`, `JT_DO_SUMMONER`, `JT_STAR_EMPEROR`, `JT_SOUL_REAPER`. Nenhuma primeira classe `_H` e nenhum high novice tem lista. Uma lista `_H` contém só as skills **novas** daquele job (Knight_H 8 contra Knight 12).
- **Db do servidor:** 1.170 skills (3 fora de `SKID`), 16 com `Guild: true` (corrigido de 18, D13), 113 `NPC_*` (todas em `SKID`; as outras 88 `NPC_*` do client não estão no servidor e ficam fora da cobertura). O `enum useskill_fail_cause` de `clif.h` tem 88 causas; 70 mapeiam por nome (`USESKILL_FAIL_X` → `MSI_USESKILL_FAIL_X`); 18 não: `LEVEL`, `STUFF_INSUFFICIENT`, `SKILLINTERVAL`, `MONEY` (candidata `MSI_SKILL_FAIL_MONEY`), `THIS_WEAPON` (candidata `MSI_USESKILL_FAIL_NOT_SUITABLE_WEAPON`), `REDJAMSTONE`, `BLUEJAMSTONE`, `MANUAL_NOTIFY`, `EXPLOSIONSPIRITS`, `HP_TOOMANY`, `NEED_ROYAL_GUARD_BANDING`, `NEED_EQUIPPED_WEAPON_CLASS`, `NEED_MORE_BULLET`, `COINS`, `MSG`, `GC_WEAPONBLOK_ON`, `EMPTY_SERVANTWEAPON`, `NO_SPACE_BEHIND_THE_TARGET`.
- **Wavs.** O dono colocou wavs em `Assets/Data/Audio/` (2026-12-02). Os cues resolvem contra o que o `SoundCatalog` tiver na importação; um nome que ele não conhece não guarda cue e é listado (FR-8). A resolução de cues também é testada com o centro falso (aceitação do FR-4).
- **Assets de efeito.** `Art/Imported/effect/_index.asset` existe (SPEC-0012); as entradas de efeito autoradas hoje são as três do warp portal e o modelo da armadilha.
- **Só thread principal** para toda API Unity (importação, viewer, carga em tempo de execução).

## 2. Arquitetura

Satisfaz FR-1 a FR-9.

```mermaid
flowchart TB
  subgraph SRC["Inputs"]
    LUB["client lub files (§1)"]
    CSV["msgstringtable_ml.csv"]
    SDB["Hercules skill_db.conf"]
    AUT["authored CSVs<br/>Assets/Editor/RoImport/Skills/Data/**.csv"]
    SND["SoundCatalog.asset (SPEC-0013)"]
    EFX["effect _index.asset (SPEC-0012)"]
  end
  subgraph CORE["Uninarok.RoImport.Core / Skills (pure)"]
    DEC["RoSkillClientTables<br/>(decode, per file)"]
    MSG["RoMsgStringTable"]
    RDB["RoSkillDb"]
    RCS["RoSkillAuthored (CSV readers)"]
    BLD["RoSkillDataBuilder<br/>merge, resolve ids, cues, paths, coverage"]
    REP["RoSkillDataReport (listing text)"]
  end
  subgraph ED["Uninarok.RoImport.Editor / Skills"]
    IMP["RoSkillDataImporter<br/>menu, write, Addressables"]
    WIN["RoSkillDataWindow (viewer)"]
  end
  subgraph RT["Uninarok.SkillData (run time)"]
    AS["6 generated assets<br/>Assets/Data/Skills/*.asset"]
    DB["SkillDatabase (lookups)"]
  end
  LUB --> DEC
  CSV --> MSG
  SDB --> RDB
  AUT --> RCS
  DEC --> BLD
  MSG --> BLD
  RDB --> BLD
  RCS --> BLD
  SND -. "ISoundLookup (no warnings)" .-> BLD
  EFX -. "key exists?" .-> BLD
  BLD --> REP
  BLD --> IMP
  IMP --> AS
  REP -- "console only" --> IMP
  AS --> DB
  DB --> C15["SPEC-0015"]
  BLD --> WIN
```

**Ordem da importação** (uma chamada, `RoImport.SkillData`, editor, thread principal):

1. Decodificar os arquivos do client em ordem de dependência, cada um opcional: `skillid` (`SKID`), `jobinheritlist` (`JOBID`, `JOB_INHERIT_LIST`), `skilltreeview` (importa `JOBID`, `SKID`), as quatro `skillinfolist*` (importam `SKID`), `actorstate` (`ACTOR_STATE`), `effectid` (`EFID`), `skilleffectinfolist` (importa `SKID`, `ACTOR_STATE`, `EFID`), depois o CSV de mensagens. Um arquivo ausente é um aviso `SourceMissing` e uma tabela vazia; um arquivo que depende dele decodifica o que puder e lista o resto como não decodificável (arquivo e chave).
2. Ler o db do servidor, depois cada CSV autorado.
3. Construir, nesta ordem (cada passo precisa do anterior): catálogo → tabela de efeitos (nomes para ids, nomes de wav para cues, caminhos de partes verificados) → tabela skill-para-efeito → tabela de motions → mensagens → constantes.
4. Calcular a listagem (FR-8), escrever cada um dos seis assets só quando o conteúdo mudou, imprimir o relatório.

## 3. Assemblies e layout de arquivos

Satisfaz FR-1 a FR-9.

| Assembly | Caminho | Conteúdo |
|---|---|---|
| `Uninarok.SkillData` (novo, runtime, todas as plataformas; refs `Uninarok.Audio`, `Unity.Addressables`, `Unity.ResourceManager`) | `Assets/Scripts/SkillData/` | tipos de dados e assets (§4.1), `SkillDatabase` (§4.2), `SkillDataKeys` (endereços); namespace `Uninarok.SkillData` |
| `Uninarok.RoImport.Core` (alterado; + `Uninarok.SkillData`, `Uninarok.Audio`) | `Assets/Editor/RoImport/Core/Skills/` | `RoSkillClientTables` e um leitor por tabela do client, `RoMsgStringTable`, `RoSkillDb`, `RoSkillCsv`, `RoSkillAuthored`, `RoSkillDataBuilder`, `RoSkillDataReport`, `RoSoundKeyLookup` |
| `Uninarok.RoImport.Editor` (alterado; + `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Audio.Editor`) | `Assets/Editor/RoImport/Editor/Skills/` | `RoSkillDataImporter`, `RoSkillDataMenu`, `RoSkillDataWindow`; `RoImportSettings` ganha `SkillDbPath` |
| Dados autorados (feitos à mão, só editor) | `Assets/Editor/RoImport/Skills/Data/` | os CSVs do §4.4 |
| Dados gerados | `Assets/Data/Skills/` | `SkillCatalog.asset`, `SkillMotions.asset`, `EffectTable.asset`, `SkillEffects.asset`, `SkillMessages.asset`, `SkillConstants.asset`; grupo Addressables `skills-data`, uma entrada de pasta, endereço = caminho do projeto |
| Testes | `Assets/Tests/EditMode/RoImport/Skills/` (em `Uninarok.RoImport.Tests`, + `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Audio.Testing`); `Assets/Tests/EditMode/SkillData/` (novo `Uninarok.SkillData.Tests`) | §6 |

Os assets gerados nunca são editados à mão (CLAUDE.md); são reconstruídos a partir das entradas a cada importação.

## 4. Contratos dos componentes

### 4.1 Dados de runtime

Satisfaz FR-2 a FR-7.

```csharp
namespace Uninarok.SkillData
{
    public enum DataSource : byte { Data, Server, Lead, Unknown }          // Unknown = placeholder (FR-7)
    public enum SkillLanguage : byte { EnUs, PtBr, EsEs, Ko }              // índice de todo array por idioma; EnUs primeiro (ordem de fallback)
    [Flags] public enum SkillFlags : byte { None = 0, HideName = 1, HideCastBar = 2, HideCastAura = 4, Guild = 8, FreeCastNormal = 16, FreeCastReduced = 32, HealAmount = 64 }

    [Serializable] public struct SkillRecord
    {
        public int Id; public string IdName; public string[] Names;        // Names[(int)SkillLanguage], "" quando ausente
        public bool HasIcon;                                                // ícone: SpriteCatalog.TryGetSkillIcon(Id) (SPEC-0008)
        public SkillFlags Flags; public DataSource HideSource; public bool HideToCheck;   // Guild/FreeCast* são Server (db ou autorado)
    }
    [Serializable] public struct JobRecord { public int Job; public string Name; public int Parent; public int FirstSkill, SkillCount; public bool Covered; }   // Name = constante JOBID; Parent -1 = nenhum; skills indexam SkillIdsByJob

    public enum CasterKind : byte { Player, Doram, Monster }
    public enum SkillAction : byte { None, Skill, Attack, Attack1, Attack2, Attack3, PickUp, Idle, Standby }
    public enum MotionOrigin : byte { Authored, ClientState, Default }
    [Serializable] public struct SkillMotion
    {
        public SkillAction Cast; public bool CastFrozen;                    // congelado no frame 0
        public SkillAction Use; public byte SliceFirst, SliceCount;         // SliceCount 0 = ação inteira
        public bool FastMove; public MotionOrigin Origin; public DataSource Source; public bool ToCheck;
    }

    public enum EffectPartKind : byte { Str, Sprite, Quad, Cylinder, Model, Procedural }
    public enum EffectDirection : byte { None, CasterFacing, TowardTarget }
    [Serializable] public struct EffectPart
    {
        public EffectPartKind Kind; public string Asset;                    // chave de catálogo da SPEC-0012 (EffectPath canônico)
        public string Wav; public SoundCue Cue; public int DelayMs;          // Wav como autorado; Cue resolvido na importação, null quando não há
        public int DurationMs; public bool Loop; public byte Duplicates; public int DuplicateIntervalMs;
        public bool Attached; public float HeightOffset, Scale; public EffectDirection Direction;
    }
    [Serializable] public struct EffectEntry { public int Id; public string Name; public int FirstPart, PartCount; public DataSource Source; public bool ToCheck; }

    public enum SkillEffectRole : byte { Caster, Target, ToTarget, Ground, Casting, Hit, BeforeHit, Release, Success }
    [Serializable] public struct SkillEffectRef { public SkillEffectRole Role; public byte Level; public int EffectId; public string Given; }  // Level 0 = todo nível; EffectId -1 = não resolvido, Given = o que foi escrito
    [Serializable] public struct SkillEffectRow
    {
        public int SkillId; public bool NoEffect; public int FirstRef, RefCount;
        public string WaveName, TargetWaveName; public SoundCue Wave, TargetWave;
        public bool LaunchOnUseSkill; public DataSource Source; public bool ToCheck;
    }
    [Serializable] public struct PerBlowRule { public int DefaultEffect; public int[] ExceptSkills; public int[] ExceptEffects; public byte[] DamageTypes; }  // ExceptEffects -1 = nenhum

    [Serializable] public struct SkillMessage { public int Cause; public string CauseName, Key; public string[] Texts; public DataSource Source; public bool ToCheck; }

    public enum SkillConstantKey : byte { CastBarWidth, CastBarHeight, CastBarBorder, CastBarFill, CastBarBack, CastBarBorderColour, CastBarOverHead, SkillNameSeconds, BeforeHitLeadMs, UseHoldMinMs, AutoCounterStanceMs, TargetCursorAction }
    [Serializable] public struct SkillConstant { public SkillConstantKey Key; public float Number; public Color32 Colour; public DataSource Source; public bool ToCheck; }
}
```

Os seis assets são `ScriptableObject`s que guardam arrays ordenados desses tipos (catálogo por id, mais jobs por id e `SkillIdsByJob`; linhas de motion por (skill, conjurador) mais `Defaults[3]`; entradas de efeito por id, partes e nomes `EF_*` → id; linhas skill-para-efeito por skill, refs, tipos de unidade de chão → efeito, `CastAuraByElement[10]`, `LockOnEffect`, `CellMarkerEffect`, `PerBlowRule`; mensagens por causa; constantes por chave). Arrays ordenados mantêm os arquivos serializados determinísticos.

### 4.2 Fachada de consulta: `SkillDatabase`

Satisfaz FR-2 a FR-7 (a API que a SPEC-0015 consome).

```csharp
public enum SkillEffectAnswer : byte { Found, NoEffect, Missing }
public sealed class SkillDatabase
{
    public static AsyncOperationHandle<SkillDatabase> LoadAsync();     // os seis assets por endereço (SkillDataKeys)
    public static SkillDatabase Create(SkillCatalogAsset c, SkillMotionAsset m, EffectTableAsset e,
                                       SkillEffectAsset s, SkillMessageAsset g, SkillConstantsAsset k);   // testes, editor
    public void Release();

    public bool TryGetSkill(int skillId, out SkillRecord skill);
    public string DisplayName(int skillId, SkillLanguage preferred = SkillLanguage.EnUs);   // preferido, EnUs, PtBr, EsEs, Ko, IdName
    public bool TryGetJob(int job, out JobRecord record);
    public ArraySegment<int> SkillsOf(in JobRecord record);             // a lista própria do job (visão da árvore de skills)
    public SkillMotion Motion(int skillId, CasterKind caster);          // nunca falha: linha própria, senão estado do client, senão o padrão do conjurador
    public SkillEffectAnswer GetSkillEffects(int skillId, out SkillEffectRow row);
    public ArraySegment<SkillEffectRef> Refs(in SkillEffectRow row);
    public bool TryGetEffect(int effectId, out EffectEntry entry);      // false = "ausente"
    public bool TryGetEffect(string efName, out EffectEntry entry);
    public ArraySegment<EffectPart> Parts(in EffectEntry entry);
    public int GroundUnitEffect(int unitType);                          // -1 = nenhum
    public int CastAura(int element); public int LockOnEffect { get; } public int CellMarkerEffect { get; }
    public PerBlowRule PerBlow { get; }
    public bool TryGetRefusal(int cause, out SkillMessage message);
    public string Text(in SkillMessage message, SkillLanguage preferred = SkillLanguage.EnUs);
    public SkillConstant Constant(SkillConstantKey key);
}
```

- Os dicionários (id → índice) são construídos uma vez em `Create`; as consultas são leituras de dicionário e devolvem structs ou segmentos de array. O "avisar uma vez por id de skill" para `Missing` é comportamento da SPEC-0015, não daqui.
- As partes de efeito guardam a chave da SPEC-0012 como string; a SPEC-0015 as toca por `EffectSystem`/`EffectCatalog.TryResolve` (com cache da SPEC-0012).

### 4.3 Decodificação do client: `RoSkillClientTables`, `RoMsgStringTable`, `RoSkillDb`

Satisfaz FR-1, FR-2, FR-5, FR-6.

```csharp
public sealed class RoSkillClientTables
{
    public static RoSkillClientTables Load(IRoSource data, RoSkillDecodeLog log);   // §2 passo 1; nunca lança
    public RoSkillTable Skid;                                            // existente (PLAN-0008)
    public IReadOnlyDictionary<int, RoSkillInfo> Info;                   // SKID → MaxLv e nomes por idioma (outros campos não mantidos)
    public IReadOnlyDictionary<string, int> JobIds;                      // JOBID
    public IReadOnlyDictionary<int, int> JobParent;                      // JOB_INHERIT_LIST
    public IReadOnlyDictionary<int, int[]> TreeByJob;                    // SKILL_TREEVIEW_FOR_JOB
    public IReadOnlyDictionary<string, int> ActorStates, EffectIds;      // ACTOR_STATE, EFID
    public IReadOnlyList<RoSkillEffectInfo> EffectList;                  // SKID, beginMotionType, wavs, ids por papel (nomes), LaunchZC_USE_SKILL
}
public sealed class RoSkillDecodeLog { public void Decoded(string file, int count); public void Missing(string file); public void Undecodable(string file, string key, string reason); }
public static class RoMsgStringTable { public static bool TryRead(string text, RoSkillDecodeLog log, out IReadOnlyList<RoMessageRow> rows, out string reason); }   // mantém MSI_USESKILL_FAIL*, MSI_SKILL_FAIL*
public sealed class RoSkillDb { public static bool TryRead(string text, out RoSkillDb db, out string reason); public IReadOnlyList<RoServerSkill> Skills; }   // Id, Name, Guild, FreeCastNormal, FreeCastReduced
```

- **Encodings por arquivo** (tabela do §1): `RoLubEncoding` ganha `Cp1252` (`Encoding.GetEncoding(1252)`); as quatro listas de info de skills são lidas como `Cp1252`, `skilleffectinfolist.lub` como `Cp949`, os arquivos ASCII como `Cp949` (como o PLAN-0008 lê `skillid.lub`). Os nomes de wav decodificados são normalizados para Unicode NFC, a forma que `SoundKey` compara (unidades de código UTF-16, NFC; PLAN-0013 §4.2); barra, caixa e `.wav` são tratados por `SoundKey.Comparer`.
- Só os globais da tabela do §1 são lidos; `JOB_INHERIT_LIST2`, `setmetatable` e as chamadas `JobSkillTab.ChangeSkillTabName` são puladas pelo leitor. Em `SKILL_INFO_LIST` só o nome de id posicional, `SkillName` e `MaxLv` são mantidos. Os nomes da lista base são pt-BR; um nome `_ptbr`, quando presente, vence.
- Os valores `EF_*` da lista de efeitos de skills são mantidos aqui como nomes; o builder os resolve por `EffectIds` (FR-5).
- **CSV de mensagens** (D8): lido direto com `System.IO` como texto UTF-8, dividido em `,` (base64 não tem vírgula), cada célula não vazia por `Convert.FromBase64String` e depois UTF-8; colunas 2 → EnUs, 7 → PtBr, 9 → EsEs, 1 → Ko. Uma célula ruim é uma entrada não decodificável (chave, coluna).
- **Recusas:** as 70 causas de mesmo nome são geradas pelo importador (fonte Server para a causa, Data para a chave); as linhas autoradas de `refusals/` cobrem as outras 18 (Lead, a verificar) ou as deixam listadas sem mapeamento.
- **Db do servidor** (D9): regex por linha sobre o texto sem comentários e scripts, como `RoItemDb`; caminho de `RoImportSettings.SkillDbPath` (padrão `../Hercules-2026.09/db/re/skill_db.conf`), sobrescrevível em `RoImportOptions`. Ausente → um aviso `SourceMissing`, flags limpas, sem linhas só-do-servidor.
- **Tabela de jobs:** uma linha por `JOBID` que tem lista ou pai: nome, pai de `JOB_INHERIT_LIST`, sua própria lista de skills de `SKILL_TREEVIEW_FOR_JOB` como decodificada (sem mesclar com a lista do pai, sem profundidade nem tier). O estado "coberto" de um job vem só da lista autorada de jobs cobertos (§4.4).

### 4.4 Dados autorados: tabelas CSV

Satisfaz FR-2 a FR-7, FR-8.

Uma pasta por tabela em `Assets/Editor/RoImport/Skills/Data/`; todo `*.csv` nela é lido, em ordem ordinal de arquivo, para que os lotes de autoria adicionem seus próprios arquivos e não editem os dos outros (§4.7). Regras de todo arquivo: linha de cabeçalho fixa por tabela, `#` inicia uma linha de comentário, células aparadas, sem vírgula dentro de células, vazio = não informado; toda linha termina com `Source` (`Data|Server|Lead|Unknown`) e `ToCheck` (`1|0`), depois um `Note` opcional. Uma skill é escrita como seu nome de id (`SM_BASH`) ou número; um efeito como seu número ou nome `EF_*`.

| Pasta | Cabeçalho | Notas |
|---|---|---|
| `covered-jobs/` | `Job,Source,ToCheck,Note` | nomes `JT_*` cujas listas devem ser cobertas (§4.7); as 113 `NPC_*` que o db do servidor define são sempre cobertas |
| `flags/` | `Skill,HideName,HideCastBar,HideCastAura,Guild,FreeCastNormal,FreeCastReduced,HealAmount,Source,ToCheck,Note` | `Skill` pode ser um intervalo `5401-5507` (a regra da aura de cast da nota de referência); flags de servidor vazias = vêm do db; `LG_EXEEDBREAK,,,,,,1,,Server,0` é a única linha de servidor |
| `actor-states/` | `State,Action,Source,ToCheck,Note` | `ST_*` → `SkillAction`; um estado sem linha é listado |
| `motions/` | `Skill,Caster,Cast,CastFrozen,Use,SliceFirst,SliceCount,FastMove,Source,ToCheck,Note` | `Caster` = `player|doram|monster|all`; uma linha de skill `default` por tipo de conjurador dá os padrões do FR-3 |
| `effects/` | `Effect,Name,Part,Kind,Asset,Wav,DelayMs,DurationMs,Loop,Duplicates,IntervalMs,Attached,Height,Scale,Direction,Source,ToCheck,Note` | uma linha por parte, `Part` = ordem; um STR pode aparecer sob vários ids; uma parte quad, cylinder ou procedural nomeia uma entrada autorada da SPEC-0012 (`texture/effect/_authored/<effect>/<part>.<kind>`), feita com o construtor de efeitos autorados da SPEC-0012 como as do warp portal (PLAN-0012 §4.7) na mesma task da linha |
| `skill-effects/` | `Skill,Role,Level,Effect,Source,ToCheck,Note` | `Role` também `none` (sem efeito explícito); várias linhas por papel são permitidas (Magnum Break hit 49 e 17) |
| `globals/` | `Kind,Key,Effect,Source,ToCheck,Note` | `Kind` = `unit` (chave = tipo de unidade de chão), `aura` (chave = elemento), `lockon`, `cellmarker`, `perblow`, `perblow-except` (chave = skill, o efeito pode ser `none`), `perblow-damagetype` (chave = tipo) |
| `refusals/` | `Cause,HerculesName,MsiKey,Source,ToCheck,Note` | causas de `enum useskill_fail_cause` em `src/map/clif.h` do Hercules |
| `constants/` | `Key,Value,Unit,Source,ToCheck,Note` | `Key` = nome de `SkillConstantKey`; cores `#rrggbbaa` |

- **Constantes** (FR-7; `constants/base.csv`, escrito pelo lote `base`). Valores sem fato são placeholders para a SPEC-0015 poder desenhar; o dono os ajusta no CSV:

| Chave | Valor | Unidade | Fonte | ToCheck |
|---|---|---|---|---|
| `BeforeHitLeadMs` | 200 | ms | Lead | 1 |
| `UseHoldMinMs` | 400 | ms | Lead | 1 |
| `AutoCounterStanceMs` | 1000 | ms | Lead | 1 |
| `TargetCursorAction` | 10 | número da ação em `sprite/cursors.act` | Lead | 1 |
| `CastBarWidth` | 60 | px de tela | Unknown (placeholder) | 1 |
| `CastBarHeight` | 6 | px de tela | Unknown (placeholder) | 1 |
| `CastBarBorder` | 1 | px de tela | Unknown (placeholder) | 1 |
| `CastBarFill` | `#40C040FF` | cor | Unknown (placeholder) | 1 |
| `CastBarBack` | `#202020C0` | cor | Unknown (placeholder) | 1 |
| `CastBarBorderColour` | `#000000FF` | cor | Unknown (placeholder) | 1 |
| `CastBarOverHead` | 16 | px de tela acima do topo da cabeça | Unknown (placeholder) | 1 |
| `SkillNameSeconds` | 3 | s | Unknown (placeholder) | 1 |

- **Regra de mapeamento de recusas** (FR-6): as 18 causas sem chave de mesmo nome (§1) ganham uma linha autorada só onde o texto em inglês de uma chave mantida diz claramente a mesma coisa (`MONEY` → `MSI_SKILL_FAIL_MONEY`, `THIS_WEAPON` → `MSI_USESKILL_FAIL_NOT_SUITABLE_WEAPON`; Lead, ToCheck 1). Toda outra causa fica sem mapeamento e é listada; sem adivinhar.
- **Regra de mesclagem** (FR-8, D3): por chave, um valor autorado vence um decodificado. Onde ambos existem e diferem (uma linha de motion contra o `beginMotionType` do client, um papel skill-efeito contra a linha decodificada, um nome decodificado contra um autorado), o valor autorado é usado e o par é listado como conflito a cada execução até um dos lados mudar. Dados decodificados nunca são escritos de volta em um CSV, então uma nova decodificação não pode tocar uma linha autorada.
- Chaves duplicadas entre arquivos: vence o primeiro arquivo em ordem ordinal, os outros são listados. Uma célula malformada é listada com arquivo e linha; a linha é pulada.

### 4.5 Builder e listagem: `RoSkillDataBuilder`, `RoSkillDataReport`

Satisfaz FR-2 a FR-8.

```csharp
public sealed class RoSkillDataBuilder
{
    public static RoSkillDataResult Build(RoSkillClientTables client, IReadOnlyList<RoMessageRow> messages, RoSkillDb server,
                                          RoSkillAuthored authored, ISoundLookup sounds, Func<string, bool> effectKeyExists);
}
public sealed class RoSkillDataResult { /* o conteúdo dos seis assets (arrays simples), RoSkillDataReport Report */ }
public sealed class RoSkillDataReport { public string ToText(); public int ToCheckRows; public int MissingInCovered; /* + as contagens do FR-8 */ }
public sealed class RoSoundKeyLookup : ISoundLookup { public RoSoundKeyLookup(SoundCatalog catalog); }   // dicionário sobre Keys/Cues com SoundKey.Comparer; sem aviso, sem arquivo em Library (D5)
```

- **Catálogo:** todo id de `SKID` mais toda skill só-do-servidor (nomeada pelo seu `Name` do servidor); nomes por idioma das listas de info (lista base = pt-BR); flags: flags de esconder autoradas, `Guild`/`FreeCast*` do servidor vindos do db com as linhas de servidor autoradas por cima. Jobs das tabelas decodificadas, `Covered` da lista; um nome coberto que não é um job decodificado é listado.
- **Tabela de efeitos:** nomes `EF_*` → ids de `EffectIds`; o `Asset` de cada parte é normalizado com `EffectPath.TryNormalize` e verificado com `effectKeyExists` (chaves do índice mais entradas autoradas); cada `Wav` é resolvido uma vez por `sounds` e o cue guardado ao lado de `DelayMs`; sem wav → sem cue; wav desconhecido → sem cue, listado uma vez.
- **Skill-para-efeito:** linhas decodificadas (nomes resolvidos, wavs resolvidos), depois linhas autoradas por cima (§4.4). Um nome não resolvido ou um id sem entrada de efeito continua como ref com `EffectId = -1` / seu id e `Given`, e é listado. Cobertura: toda skill `NPC_*` que o db do servidor define e toda skill que um job coberto lista precisa de uma linha ou `none`; qualquer outra skill sem linha responde `Missing`.
- **Motions:** linhas autoradas (`all` expande para os três tipos) → `beginMotionType` do client pela tabela de estados de ator para Player e Doram (D6) → `Defaults`.
- **Texto da listagem** (`ToText`, determinístico, cultura invariante): contagens de decodificação por arquivo, arquivos ausentes, entradas não decodificáveis; skills sem linha de motion ou efeito por job coberto e para `NPC_*` (uma skill que vários jobs cobertos listam é contada sob cada um); nomes de efeito não resolvidos por skill e papel com contagens de resolvidos/não resolvidos; ids de efeito de skill sem entrada; verificações de efeito (nomes duplicados, nomes sem id, ids usados sem partes, caminhos de partes sem asset, wavs sem cue); estados de ator sem ação; conflitos; linhas de lead ainda a verificar; linhas autoradas malformadas. Cada item uma vez, cada seção com sua contagem.

### 4.6 Editor: importador, viewer, menus

Satisfaz FR-1, FR-8, FR-9.

- `RoImport.SkillData(RoImportOptions o = null)` e `RoSkillDataImporter.Run`: ordem do §2; sounds = `new RoSoundKeyLookup(SoundCatalogEditor.Load())` (um lookup vazio com um aviso quando não há catálogo); `effectKeyExists` das chaves de `EffectCatalogIndex` mais `t:EffectAsset` em `Data/Effects/Authored`. Assets escritos por `RoAssetWriter.UpsertObject` em `RoOutputPaths.Data(roots, "Skills", …)`, então uma execução sem mudanças não escreve nada (FR-1 "uma segunda execução não muda nada"; D2). Grupo Addressables `skills-data` garantido de forma idempotente, como `SoundAddressables.Ensure`.
- **Só console:** condições esperadas (arquivo ausente, entrada não decodificável) são um `LogWarning` cada (PLAN-0002 §4.9); a listagem é um `Debug.Log` com o `ToText` inteiro. Nada é salvo em disco além dos seis assets.
- Menus (`Tools/Ragnarok/Skills/`): `Import Skill Data` (construir, escrever, imprimir), `Print Skill Data Listing` (construir, imprimir, não escrever nada), `Skill Data Viewer`.
- **Viewer** `RoSkillDataWindow`: abas por tabela; filtro por id, nome, job, fonte, a-verificar; um job mostra seu pai e sua lista; uma skill mostra os jobs que a listam, sua linha de catálogo, seu motion resolvido por tipo de conjurador com a origem, suas refs de efeito com cada parte (asset presente ou não, cue ou não), e o arquivo e linha autorados de cada valor (o builder o guarda, só no lado do editor). Só leitura: edições vão para os CSVs, depois `Import`.
- **Guarda de dev** (D10): os três são código só de editor (em `Uninarok.RoImport.Editor`, `includePlatforms: [Editor]`), então nenhum build os contém; nenhum comando in-game é adicionado. `docs/devtools-commands.md` §3 ganha duas linhas (o viewer, o menu de listagem) na mesma task do código.

### 4.7 Volume de autoria

Satisfaz FR-2 a FR-7 (dados), §5 critérios de sucesso da spec.

**Jobs cobertos** (39; o arquivo `covered-jobs/`, escrito pelo lote `base`): `JT_NOVICE`, `JT_SUPERNOVICE`; as seis primeiras classes; as treze segundas classes clássicas (Bard e Dancer separados); os treze jobs transcendentes `_H` do §1 (jobs comuns com listas próprias); `JT_TAEKWON`, `JT_STAR`, `JT_LINKER`; `JT_GUNSLINGER`; `JT_NINJA`. Não cobertos: jobs de terceira e quarta classe, `JT_SUPERNOVICE2`, `JT_REBELLION`, `JT_KAGEROU`, `JT_OBORO`, `JT_DO_SUMMONER`, e as 88 `NPC_*` do client que o servidor não tem (suas skills respondem `Missing` a menos que exista uma linha).

Tamanhos (contados em 2026-12-02 nas listas decodificadas, sem duplicatas entre lotes na ordem das tabelas): a união das 39 listas cobertas é de **452 skills**, mais as **113** `NPC_*` do servidor; 565 no total. O número de ids de efeito que elas usam só é conhecido conforme as linhas são autoradas (aproximadamente 200 a 300). Nenhuma skill coberta tem linha decodificada de skill-efeito (as 66 linhas da lista do client são skills mais novas e 3 `NPC_*`), então toda linha coberta é autorada. Toda linha é Lead, `ToCheck 1`, escrita a partir da nota de referência e do roBrowserLegacy como fatos (nada copiado), e revisada pelo dono no viewer. Os lotes são cortados **por linha de evolução**, para que as skills que uma linha compartilha e seus efeitos sejam autorados juntos; cada lote escreve seu próprio arquivo em toda pasta de tabela que toca (`<folder>/<batch>.csv`).

| Lote | Conteúdo |
|---|---|
| `success` | o conjunto do §5 da spec: Bash, Magnum Break, Fire Bolt, Fire Wall, Double Strafe, Heal, Increase AGI, Endure e a unidade warp portal: flags de catálogo, motions, linhas skill-efeito, todo id de efeito que usam com todas as partes, e as entradas autoradas da SPEC-0012 (quad, cylinder) de que essas partes precisam, feitas com o construtor de efeitos autorados da SPEC-0012 |
| `base` | lista de jobs cobertos; globais (padrão por golpe 16, suas exceções e tipos de dano, casos de `EF_BEGINSPELL`, aura de cast por elemento, lock-on, marcador de célula, tipos de unidade de chão); padrões de motion por tipo de conjurador; mapeamento de estados de ator; recusas; constantes; a linha de flag de servidor de `LG_EXEEDBREAK` |
| `novice` | 3: `JT_NOVICE` |
| `swordman` | 50: Swordman 10, Knight 12, Crusader 19, Lord Knight (`JT_KNIGHT_H`) 8, Paladin (`JT_CRUSADER_H`) 4 |
| `mage` | 64: Magician 14, Wizard 14, Sage 25, High Wizard 6, Professor 8 |
| `archer` | 64: Archer 7, Hunter 19, Bard 19, Dancer 19, Sniper 4, Clown 6, Gypsy 6 |
| `acolyte` | 53: Acolyte 15, Priest 19, Monk 17, High Priest 4, Champion 4 |
| `merchant` | 63: Merchant 11, Blacksmith 24, Alchemist 20, Whitesmith 5, Creator 3 |
| `thief` | 48: Thief 10, Assassin 12, Rogue 21, Assassin Cross 5, Stalker 4 |
| `taekwon` | 62: Taekwon 17, Star Gladiator 18, Soul Linker 27 |
| `gunslinger-ninja-supernovice` | 45 novas: Gunslinger 22, Ninja 23; as 49 do Super Novice são em maioria skills de primeira classe já cobertas (linhas separadas, uma task) |
| `npc` | as 113 `NPC_*` do servidor, duas tasks de cerca de 57 |

Os números por job são a lista própria de cada job; o total de um lote conta uma skill uma vez e deixa de fora as skills que um lote anterior cobre. Uma task por lote (maior 64), sem divisão adicional.

Em cada task de lote: linhas skill-efeito ou `none` para toda skill que os jobs do lote listam (uma skill que um lote anterior já cobre é deixada de lado), linhas de motion só onde diferem do padrão, flags de esconder, e os ids de efeito que introduz (um id que um lote anterior autorou é reutilizado, não repetido), com qualquer entrada autorada da SPEC-0012 de que uma parte precise. Done when a listagem mostra 0 linhas faltando para os jobs do lote.

## 5. Threading e ciclo de vida

Satisfaz FR-1, FR-9.

- Importação, listagem e viewer: thread principal do editor, síncronos; um build completo são alguns arquivos pequenos (sem lote, sem ledger, sem barra de progresso).
- Runtime: `SkillDatabase.LoadAsync` termina na thread principal; as consultas são leituras de dados construídos em `Create` e não guardam estado estático.

## 6. Plano de testes

Satisfaz FR-1 a FR-9. EditMode NUnit. `NeedsData` = os arquivos reais do client, o db do servidor e os CSVs commitados (`[Category("NeedsData")]`). **Teste primeiro:** leitores de CSV, tabela de mensagens, leitor do db do servidor, regras do builder, fachada. Decisão do dono (2026-12-03): as tasks fundem implementação e testes num commit só (sem `[Ignore]` pendente); a T1.2/T1.3 e a T2.1/T2.2 já saíram test-first.

| Classe de teste | FR | Verificações | Dados |
|---|---|---|---|
| `RoSkillLubMappingTests` | 1 | todo arquivo do client do §1 decodifica com o encoding do §1; as contagens da tabela do §1 (1.806 ids, 326 jobs, 143 pais, 79 árvores, 1.558 e 3 × 1.559 nomes, 66 linhas de efeito, 121 nomes de efeito, 46 estados); 452 skills cobertas; Windows-1252: `skillinfolist.lub` `NV_BASIC` `SkillName` = "Habilidades Básicas" (byte 0xE1 = á) e `skillinfolist_enus.lub` `NV_BASIC` = "Basic Skill"; CP949: `skilleffectinfolist.lub` linha `KO_SETSUDAN` `targetWaveFileName` = `effect\T_전기.wav` (bytes C0 FC B1 E2 = 전기; escrito `\\` no texto descompilado); CSV de mensagens 4.386 linhas, 115 mantidas | NeedsData |
| `RoSkillClientTablesTests` | 1, 2, 5 | Lua sintético: listas de info por idioma, tabela de jobs (pai, lista própria, sem mesclar), estados de ator, linhas da lista de efeitos (nomes, wavs, `LaunchZC_USE_SKILL`); um arquivo ausente → um `Missing`, o resto continua; uma linha não decodificável listada com arquivo e chave | — |
| `RoMsgStringTableTests` | 6 | CSV sintético: base64 e mapeamento de colunas, só as duas famílias de chave mantidas, célula ruim listada | — |
| `RoSkillDbTests` | 2 | um fragmento de `skill_db.conf` montado no teste: `Guild`, `FreeCastNormal`, `FreeCastReduced` dentro de `SkillInfo` ligam as flags; `GuildOnly` ignorada | — |
| `RoSkillCsvTests` | 2–8 | cabeçalhos, comentários, intervalos, as duas notações de skill e de efeito, célula malformada listada com arquivo:linha, duplicata entre arquivos (o primeiro vence, listada) | — |
| `RoSkillDataBuilderTests` | 2–8 | autorado sobre decodificado com conflito listado; ordem de motion (autorado, estado do client, padrão) por tipo de conjurador; nomes para ids; não resolvido mantido com `Given`; cobertura por job coberto e `NPC_*`, contagens de `none`, uma skill que só um job não coberto lista → `Missing`, nome coberto que não é job listado; linha de flag de servidor autorada sobre o db; com nomes do `FakeSoundCentre`: um wav conhecido a 300 ms guarda seu cue e 300 ms, sem wav sem cue, wav desconhecido sem cue e listado uma vez; caminho de parte sem asset listado; seções e contagens do texto da listagem | — |
| `SkillDatabaseTests` | 2–7 | fachada sobre assets montados à mão: ordem de fallback de nomes, padrão de motion quando não há linha, `Found`/`NoEffect`/`Missing`, efeito por id e por nome, texto de recusa por idioma, fonte da constante | — |
| `SkillDataImportTests` | 1, 8 | raízes de saída temporárias: a segunda execução não escreve nada; um arquivo esperado removido → termina e o lista uma vez; uma edição de CSV muda a consulta; uma edição de wav ou atraso muda o cue ou o atraso; uma linha autorada sobrevive e o conflito é impresso | NeedsData |
| `SkillDataReferenceTests` | 1–7 | os valores de aceitação da spec: nomes de Bash em cada idioma e guild limpa, Emergency Call guild ligada, Exceed Break `FreeCastReduced` (Server), Hiding esconder nome; a tabela de jobs tem os jobs do §1 com seus pais (Knight → Swordman, Star Gladiator → Taekwon) e a lista do Knight contém Bowling Bash; motions de Bash/Fire Bolt (jogador, doram, monstro)/Body Relocation/Raging Trifecta/uma skill mais nova; `EF_BASH` = 16; as partes do 321 todas têm assets; dois ids que compartilham um STR; Magnum Break, Storm Gust; recusa de SP "Not Enough SP" e cada idioma; constantes todas com fonte; 0 faltando entre `NPC_*` e os jobs cobertos; uma skill de terceira classe responde `Missing`; skills dos critérios de sucesso completas | NeedsData |
| `RoSkillDbReferenceTests` | 2 | `GD_EMERGENCYCALL` guild; `SM_BASH` não; as causas do CSV de recusas iguais aos nomes e números de `clif.h` | NeedsData |
| `SkillDataArchitectureTests` | 9 | `Uninarok.SkillData` referencia só Audio e Addressables; viewer, menus e importador estão em assemblies só de editor | — |

Manual: o dono revisa as linhas dos critérios de sucesso no viewer (spec §5).

## 7. Migração e compatibilidade

- Só adições. `RoLubEncoding` ganha `Cp1252` (chamadores existentes inalterados); `RoImportSettings` ganha `SkillDbPath`; `RoImportOptions` ganha a sobrescrita `SkillDbPath`; `Uninarok.RoImport.Core`/`.Editor` ganham as referências do §3; `RoArchitectureTests` recebe o novo assembly. O código das SPEC-0012 e SPEC-0013 é usado como está.
- Os lotes de autoria adicionam entradas autoradas da SPEC-0012 em `Assets/Data/Effects/Authored/texture/effect/_authored/` com o construtor de efeitos autorados da SPEC-0012 (PLAN-0012 §4.7, como as do warp portal); dados, não código. O lote `success` adiciona as de que seu conjunto precisa; qualquer outro asset de parte ausente é listado (FR-8).

## 8. Decisões

| # | Decisão | Rejeitado |
|---|---|---|
| D1 | Dados autorados como CSVs pequenos (uma pasta por tabela, um arquivo por lote) em `Assets/Editor/RoImport/Skills/Data/`; os dados de runtime são seis assets gerados, reconstruídos a cada importação | ScriptableObjects editados no inspector (diffs YAML, difíceis de autorar em lotes, a decodificação teria de escrever neles); JSON (verboso para ~1.500 linhas planas); um asset único mesclado e editável (nova decodificação e edições colidem) |
| D2 | Sem ledger: o build é determinístico e o writer pula assets idênticos | Um ledger por entrada (uma dúzia de arquivos pequenos; o build inteiro é rápido) |
| D3 | O autorado vence por chave; um valor decodificado diferente é listado a cada execução | Decodificado vence (dados mais novos do client apagariam trabalho de revisão em silêncio); perguntar interativamente |
| D4 | As partes de efeito guardam a string de chave da SPEC-0012 | Um `EffectRef` (índice por catálogo carregado, não estável) ou uma referência de asset (a SPEC-0012 endereça efeitos por chave) |
| D5 | Cues resolvidos na importação por `RoSoundKeyLookup` sobre as chaves do catálogo | `SoundCatalog.TryResolve` (loga um aviso e escreve o arquivo de nomes ausentes em Library para cada wav desconhecido na importação); guardar só nomes (o FR-4 proíbe consulta ao tocar) |
| D6 | `SkillAction` próprio; `Attack` = o ataque do próprio conjurador (regra de arma da SPEC-0011 para jogadores, o ataque do monstro para monstros); estados do client valem só para jogadores e dorams | `PcAnimation` (sem valor "ataque de arma"; acopla a `Uninarok.Units`) |
| D7 (revisada 2026-12-02, dono) | Cobertura a partir de uma lista autorada de jobs cobertos sobre uma tabela de jobs decodificada (nome, pai, lista própria); sem campo de grupo, sem regra de profundidade; lotes de autoria cortados por linha de evolução. Revisão: substitui o desenho de grupo de job por profundidade após a revisão da spec dos FR-2, FR-5, FR-8 | Um grupo de job por profundidade em `JOB_INHERIT_LIST` (colocava Gunslinger, Ninja e a linha Taekwon em tiers a que não pertencem; rejeitado pelo dono); listas por prefixo |
| D12 (2026-12-02, dono) | `LG_EXEEDBREAK` é uma linha de flag autorada `FreeCastReduced`, fonte Server; o leitor do db é testado em um fragmento montado no teste | Ler `unit.cpp` (código, não dado); deixar a flag limpa (o servidor deixa andar) |
| D8 (dono, 2026-12-02) | `msgstringtable_ml.csv` lido direto com `System.IO` e base64 e UTF-8 do .NET. A regra "arquivos RO só por GRF" não se aplica: esta é uma tabela de texto do client extraída à mão, não um formato binário do RO, e o GRF não tem leitor de CSV | Um leitor GRF (não existe para CSV) |
| D9 | Db do servidor lido para cinco campos com o padrão de regex do `RoItemDb` | Um parser libconfig completo |
| D10 | Viewer e listagem só de editor; nenhum comando in-game | Um comando em build de dev (sem arquivos do client em um build, não poderia listar problemas de decodificação) |
| D11 | Só `skillinfoz/` e `skilleffectinfo/` são lidos | A cópia antiga `newskillinfo/` (desatualizada) |
| D13 (2026-12-03, correção) | O db tem 16 skills com `Guild: true` dentro de `SkillInfo`, não 18: um `grep -c "Guild: true"` dá 18 porque conta a linha 63 (a documentação do campo, `Guild: true/false`) e a linha 40860 (`//		Guild: true`, comentada). O leitor, que ignora comentários e só lê dentro de `SkillInfo`, está certo; o número do plano e o teste `Fr2_ThePlanCounts_HoldForTheDb` foram corrigidos para 16 | Manter 18 e fazer o leitor contar comentários e documentação |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| O leitor de subconjunto de Lua encontra uma construção destes arquivos que ele rejeita (formatos do §1: slots `[0] =`, `{{SKID.X, n}}` aninhado, chamadas depois dos dados) | Testes do leitor em texto sintético com cada formato, depois `RoSkillLubMappingTests` nos arquivos reais; um arquivo rejeitado informa a linha |
| Muitas partes de efeito clássicas são quads ou cylinders sem entrada autorada da SPEC-0012 ainda | Cada lote constrói as entradas de que suas linhas precisam com o construtor de efeitos autorados da SPEC-0012; o resto é listado |
| Jobs expandidos fora da lista coberta (`JT_SUPERNOVICE2`, `JT_REBELLION`, `JT_KAGEROU`, `JT_OBORO`, `JT_DO_SUMMONER`) | Suas skills respondem `Missing` e são contadas; adicionar um job é uma linha de CSV mais um lote |
| Nomes de wav que o catálogo de sons não tem (wavs ausentes, divergências de nome como prefixos de pasta) | Os cues resolvem contra o que o `SoundCatalog` tiver; nomes não resolvidos são listados uma vez com sua contagem; uma reimportação depois que o catálogo muda os preenche |
| Linhas de lead erradas para as clássicas | Toda linha `ToCheck`, contagem impressa; revisão do dono no viewer e no jogo (SPEC-0015) |
| Volume de autoria (565 skills, aproximadamente 200–300 ids de efeito) | Lotes do §4.7, um arquivo cada, cada um fechado pela contagem da sua listagem |

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | 1, 2, 4.3, 4.6, 5, 6, D8, D11 |
| FR-2 | 1, 4.1, 4.2, 4.3, 4.4, 4.5, 4.7, 6, D7, D9, D12 |
| FR-3 | 4.1, 4.2, 4.4, 4.5, 4.7, 6, D6 |
| FR-4 | 4.1, 4.2, 4.4, 4.5, 4.7, 6, D4, D5 |
| FR-5 | 4.1, 4.2, 4.3, 4.4, 4.5, 4.7, 6, D7 |
| FR-6 | 4.1, 4.2, 4.3, 4.4, 6, D8 |
| FR-7 | 4.1, 4.2, 4.4, 4.7, 6 |
| FR-8 | 2, 4.4, 4.5, 4.6, 6, D2, D3, D7 |
| FR-9 | 3, 4.6, 5, 6, D10 |
