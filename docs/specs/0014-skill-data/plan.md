# PLAN-0014: Dados de skills

| Implements | [spec.md](spec.md) (SPEC-0014; plano escrito antes da aprovação a pedido do dono, 2026-12-02; revisado em 2026-12-07 para FR-10 e FR-11, e de novo em 2026-12-07 para FR-10, FR-11, FR-12, §5 e §6; anotado em 2026-12-09 no §4.3 para a SPEC-0019) | Status | Implementing | Audience | Arquitetos, devs sêniores, IA |
|---|---|---|---|---|---|

> Este arquivo define o **como**. `FR-n` refere-se ao `spec.md`. Fatos e seu status: [original-client-skill-data.md](original-client-skill-data.md) (normativo para os fatos; um fato que este plano muda é corrigido lá no mesmo commit). Reaproveitados: fonte, writer, relatório e menu da família de importadores do [PLAN-0002](../0002-ro-import-foundation/plan.md) (§4.2, §4.7, §4.9, §4.11); leitura de lub (`RoLubReader`, `RoLuaReader`, `RoLuaTables`, `RoSkillTable`) e o padrão de subconjunto libconfig (`RoItemDb`) do [PLAN-0008](../0008-sprite-catalog/plan.md) §4.1, §4.2, D21; chaves de efeito (`EffectPath`, `EffectCatalogIndex`, entradas autoradas) do [PLAN-0012](../0012-effects/plan.md) §4.4, §4.7; o catálogo de cues (`SoundCatalog`, `SoundKey.Comparer`, `ISoundLookup`, `SoundCatalogEditor.Load`) e o centro falso do [PLAN-0013](../0013-audio/plan.md) §4.2, §4.11. Revisão 2026-12-07 (FR-10, FR-11): consome do PLAN-0012 o contexto de reprodução (§4.12), as partes por dados (`RoEffectRow`, `RoEffectRowParser`, `RoEffectRowAssets.Build` em memória, `EffectRowData`; §4.13), os procedurais por família (`IEffectProcedure`, `EffectProcedures`, `EffectProcedureParams`; §4.14), o tremor (§4.15) e as decisões D42, D45, D46, D47; referência normativa dos parâmetros: [effect-parameters.md](../0012-effects/effect-parameters.md).

## 1. Restrições e premissas

Satisfaz FR-1, FR-8, FR-9 (e FR-10, FR-11 na revisão de 2026-12-07).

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
- **Fonte da importação mecânica** (FR-11; revisão 2026-12-07): `Tools/refs/rustnarok-client/src/fx/effects.txt` (caminho relativo à raiz do repositório, fora do git; MIT / Apache-2.0, `LICENSE-MIT` e `LICENSE-APACHE` na mesma cópia). Texto UTF-8, uma linha por fato, campos separados por TAB, `#` = comentário; o cabeçalho do arquivo (linhas 1-32) define os tipos. Contagem em 2026-12-07: 5.876 linhas de dados. Tipos lidos (§4.8): `str`, `part`, `ring`, `spr`, `func … quake`, `wav`, `length` (desenho e som, por id de efeito); `hit`, `caster`, `cast`, `struck`, `used`, `ground`, `skill` (relações skill → efeito); `unit` (tipo de unidade de chão → efeito). Tipos só listados como não suportados (FR-11): `misc`, `item`, `status`, `minid`, `facing`, `point`, `swing`, `wdelay`, `unitw`, `unitr`, `area`, `every`, `keep`, `rsm`, `trap`, `skillwav`, `hitwav`, `hitquake`, `skillquake` e qualquer tipo novo. Fatos medidos: 9 linhas `str` com `%d` e sorteio (`firewall%d 1 2`, `firehit%d 1 3`, `meteor%d 1 3`…); 15 linhas `str` com pasta de textura própria; `caster`, `hit` e `unit` repetidos são sobrescritos pelo último no loader do rustnarok (`effects.rs`, `HashMap::insert`; por exemplo `caster 11` nas linhas 2635 e 3416), enquanto `cast`, `struck`, `used`, `ground` e `skill` acumulam (`struck 84 caster 93` aparece duas vezes); 463 linhas `skill` com os papéis `hitEffectId`, `beforeHitEffectId`, `beginCastEffectId`, `successEffectId`, `effectIdOnCaster`, `effectId` (mais os que o parser encontrar, listados). Os ids 12, 16, 17, 24, 31, 54-59, 288, 312, 320 só têm linhas `wav` no arquivo: são desenhados em código no rustnarok (`effects.rs` `Banded`, `prims/burst.rs`, `prims/first.rs`, `prims/balls.rs`, `prims/bolts.rs`).
- **Tipos de unidade de chão.** Os números das linhas `unit` do `effects.txt` são os `UNT_` do rathena; o servidor deste projeto é o Hercules. Os números são o valor que o pacote `ZC_SKILL_ENTRY` leva, então a chave continua sendo o número; a conferência é contra o enum anônimo "The client view ids for land skills" de `Hercules-2026.09/src/map/skill.h` (linha 1653: `UNT_SAFETYWALL = 0x7e` e incrementos implícitos até `UNT_BOOKOFCREATINGSTAR`, depois `UNT_GD_LEADERSHIP = 0xc1`…). Fatos lidos: 126 `UNT_SAFETYWALL`, 127 `UNT_FIREWALL`, 128 `UNT_WARP_WAITING`, 129 `UNT_WARP_ACTIVE`, 261 `UNT_FIRE_RAIN` (= 0x105, como o comentário da linha 1790); as auras de guild 0xc1-0xc4 (193-196) colidem na sequência implícita com `UNT_GROUNDDRIFT_WATER`, `UNT_GROUNDDRIFT_FIRE`, `UNT_DEATHWAVE` e `UNT_WATERATTACK` (o `effects.txt` dá 193 → 641 e 194 → 642, as derivas de chão). Os nomes das notas de `globals/base.csv` (`UNT_WARPPORTAL`, `UNT_PRE_WARPPORTAL`) são do lead, não do Hercules; só o número vale (§4.8).
- **Referência cruzada** (spec §6; revisão FR-12): em caso de dúvida sobre um dado importado (§4.8), extraído (§4.10) ou portado (§4.9) do rustnarok-client, consulta-se o roBrowserLegacy (GPL v3) **só para fatos**; nada dele é copiado (código, tabela ou asset). O resultado entra no `Note` da linha autorada ou no `Doubtful` da entrada, que continuam "a verificar". Nenhum passo do importador o lê.
- **Fontes do rustnarok em Rust** (FR-12): `Tools/refs/rustnarok-client/src/fx/**/*.rs`, a pasta do `effects.txt`. Fatos lidos em 2026-12-07: os testes ficam em itens `#[cfg(test)]` (módulos `mod tests` no fim dos arquivos e também constantes e funções soltas), sem arquivo só de teste; os caminhos aparecem inteiros (`data\\texture\\…`, `data\\sprite\\…`), relativos a `data\texture\` (`effect\\cloud11.tga`) ou só o nome do arquivo, carregado sob `data\texture\effect\` (`aura.rs`, `sky.rs`, `prims/map_looks.rs`); sprites vêm sem extensão; vários caminhos são montados por `format!`.
- **Só thread principal** para toda API Unity (importação, viewer, carga em tempo de execução).

## 2. Arquitetura

Satisfaz FR-1 a FR-9 (e FR-10, FR-11: nós `ETX`, `EFT`, `UNT`, `ERA` e os passos 0 e 2b abaixo).

```mermaid
flowchart TB
  subgraph SRC["Inputs"]
    LUB["client lub files (§1)"]
    CSV["msgstringtable_ml.csv"]
    SDB["Hercules skill_db.conf"]
    AUT["authored CSVs<br/>Assets/Editor/RoImport/Skills/Data/**.csv"]
    SND["SoundCatalog.asset (SPEC-0013)"]
    EFX["effect _index.asset (SPEC-0012)"]
    ETX["rustnarok effects.txt<br/>Tools/refs (fora do git)"]
    SKH["Hercules src/map/skill.h"]
  end
  subgraph CORE["Uninarok.RoImport.Core / Skills (pure)"]
    DEC["RoSkillClientTables<br/>(decode, per file)"]
    MSG["RoMsgStringTable"]
    RDB["RoSkillDb"]
    RCS["RoSkillAuthored (CSV readers)"]
    BLD["RoSkillDataBuilder<br/>merge, resolve ids, cues, paths, coverage"]
    REP["RoSkillDataReport (listing text)"]
    EFT["RoEffectsTxt<br/>(lines, relations, units;<br/>part/ring/spr/quake via RoEffectRowParser)"]
    UNT["RoHerculesUnitTypes"]
  end
  subgraph ED["Uninarok.RoImport.Editor / Skills"]
    IMP["RoSkillDataImporter<br/>menu, write, Addressables"]
    WIN["RoSkillDataWindow (viewer)"]
    ERA["RoEffectRowWriter<br/>RoEffectRowAssets.Build (SPEC-0012),<br/>write, ledger effectrow, index"]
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
  ETX --> EFT
  SKH --> UNT
  EFT --> ERA
  ERA -- "row assets + index" --> EFX
  EFT --> BLD
  UNT --> BLD
  RSF["rustnarok src/fx/**/*.rs<br/>Tools/refs"] --> INV["RoRustPathInventory (FR-12)"]
  INV --> INVMD["docs/specs/0014-skill-data/rustnarok-paths.md"]
  BLD --> CHK["RoSkillVisualCheck (spec §5)"]
  RDB --> CHK
  CHK <--> CHKMD["docs/specs/0014-skill-data/visual-check.md<br/>(resultados do owner)"]
```

O inventário (§4.10) e a lista de conferência (§4.11) são comandos de menu próprios: não fazem parte da ordem de importação abaixo.

**Ordem da importação** (uma chamada, `RoImport.SkillData`, editor, thread principal):

1. Decodificar os arquivos do client em ordem de dependência, cada um opcional: `skillid` (`SKID`), `jobinheritlist` (`JOBID`, `JOB_INHERIT_LIST`), `skilltreeview` (importa `JOBID`, `SKID`), as quatro `skillinfolist*` (importam `SKID`), `actorstate` (`ACTOR_STATE`), `effectid` (`EFID`), `skilleffectinfolist` (importa `SKID`, `ACTOR_STATE`, `EFID`), depois o CSV de mensagens. Um arquivo ausente é um aviso `SourceMissing` e uma tabela vazia; um arquivo que depende dele decodifica o que puder e lista o resto como não decodificável (arquivo e chave).
2. Ler o db do servidor, depois cada CSV autorado.
   - **2b (FR-11).** Ler `effects.txt` (`RoEffectsTxt.Load`, §4.8) e o enum de unidades do `skill.h` (`RoHerculesUnitTypes`). Com o arquivo presente: montar em memória um `EffectAsset` por linha `part`/`ring`/`spr`/`func quake` (`RoEffectRowAssets.Build`, PLAN-0012 §4.13), escrever os que mudaram, remover os órfãos do ledger `effectrow`, e reconstruir o índice de efeitos (`RoImportApi.EffectIndex`) **antes** do passo 3, para que `effectKeyExists` e `UsesHits` vejam as chaves novas. Sem o arquivo: um aviso `SourceMissing`, nenhum asset de linha tocado, e o passo 4 não reescreve `EffectTable.asset` nem `SkillEffects.asset` (D16).
3. Construir, nesta ordem (cada passo precisa do anterior): catálogo → tabela de efeitos (nomes para ids, entradas autoradas por cima das importadas, nomes de wav para cues, caminhos de partes verificados) → tabela skill-para-efeito (decodificada, depois importada, depois autorada por cima) → tabela de motions → mensagens → constantes.
4. Calcular a listagem (FR-8), escrever cada um dos seis assets só quando o conteúdo mudou, imprimir o relatório.

## 3. Assemblies e layout de arquivos

Satisfaz FR-1 a FR-9 (e FR-10, FR-11 na tabela da revisão).

| Assembly | Caminho | Conteúdo |
|---|---|---|
| `Uninarok.SkillData` (novo, runtime, todas as plataformas; refs `Uninarok.Audio`, `Unity.Addressables`, `Unity.ResourceManager`) | `Assets/Scripts/SkillData/` | tipos de dados e assets (§4.1), `SkillDatabase` (§4.2), `SkillDataKeys` (endereços); namespace `Uninarok.SkillData` |
| `Uninarok.RoImport.Core` (alterado; + `Uninarok.SkillData`, `Uninarok.Audio`) | `Assets/Editor/RoImport/Core/Skills/` | `RoSkillClientTables` e um leitor por tabela do client, `RoMsgStringTable`, `RoSkillDb`, `RoSkillCsv`, `RoSkillAuthored`, `RoSkillDataBuilder`, `RoSkillDataReport`, `RoSoundKeyLookup` |
| `Uninarok.RoImport.Editor` (alterado; + `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Audio.Editor`) | `Assets/Editor/RoImport/Editor/Skills/` | `RoSkillDataImporter`, `RoSkillDataMenu`, `RoSkillDataWindow`; `RoImportSettings` ganha `SkillDbPath` |
| Dados autorados (feitos à mão, só editor) | `Assets/Editor/RoImport/Skills/Data/` | os CSVs do §4.4 |
| Dados gerados | `Assets/Data/Skills/` | `SkillCatalog.asset`, `SkillMotions.asset`, `EffectTable.asset`, `SkillEffects.asset`, `SkillMessages.asset`, `SkillConstants.asset`; grupo Addressables `skills-data`, uma entrada de pasta, endereço = caminho do projeto |
| Testes | `Assets/Tests/EditMode/RoImport/Skills/` (em `Uninarok.RoImport.Tests`, + `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Audio.Testing`); `Assets/Tests/EditMode/SkillData/` (novo `Uninarok.SkillData.Tests`) | §6 |

Os assets gerados nunca são editados à mão (CLAUDE.md); são reconstruídos a partir das entradas a cada importação.

**Revisão 2026-12-07 (FR-10, FR-11): arquivos novos e alterados.** Nenhum assembly novo; `Uninarok.RoImport.Core` e `.Editor` já referenciam `Uninarok.Effects` (PLAN-0012 §3).

| Assembly | Arquivos |
|---|---|
| `Uninarok.SkillData` | `SkillEnums.cs`: `EffectPartKind` ganha `Part`, `Ring`, `Spr`, `Shake`, `Sound` no fim; `DataSource` ganha `Imported` no fim (§4.1, D14) |
| `Uninarok.RoImport.Core` | novos em `Core/Skills/`: `RoEffectsTxt.cs` (leitor do `effects.txt`, tabelas por id e relações, §4.8), `RoEffectsTxtRevision.cs` (revisão da cópia local), `RoHerculesUnitTypes.cs` (enum de unidades do `skill.h`); alterados: `RoSkillDataBuilder` (entradas importadas, precedência, famílias), `RoSkillDataReport` (seção de importação e de famílias), `RoSkillCsv`/`RoSkillCsvTypes`/`RoSkillAuthored` (tabela `families/`, §4.4), `RoSkillProvenance` (origem importada: linha e revisão) |
| `Uninarok.RoImport.Editor` | novo em `Editor/Skills/`: `RoEffectRowWriter.cs` (escreve os assets de `RoEffectRowAssets.Build`, ledger `effectrow`, aviso de copyright, índice); alterados: `RoSkillDataImporter` (passo 2b), `RoImportSettings` (`EffectsTxtPath`), `RoImportOptions` (`EffectsTxtPath`, `HerculesSkillHPath`), `RoSkillDataWindow` (origem importada, família pendente) |
| `Uninarok.Effects` (código da SPEC-0012, tarefas desta spec, FR-10) | uma classe por família portada em `Playback/Procedures/<Family>Procedure.cs`, seus parâmetros em `Data/EffectProcedureParams.cs`, registro em `EffectProcedures` (§4.9) |
| Dados autorados | `Assets/Editor/RoImport/Skills/Data/families/*.csv` (novo, §4.4); `effects/procedural-<family>.csv` (uma por família, §4.9) |
| Dados gerados | `Art/Imported/effect/texture/effect/_imported/<id>/<n>.<part\|ring\|spr\|shake>.asset` (caminho e chave do PLAN-0012 §3, `KeyFor`) e `Art/Imported/effect/texture/effect/_imported/NOTICE-rustnarok.txt` (texto de `LICENSE-MIT` e `LICENSE-APACHE` da cópia local e a revisão); ledger `Assets/Editor/RoImport/Ledger/effectrow.json` |
| Entradas procedurais | `Data/Effects/Authored/texture/effect/_authored/<family>/<id>.proc.asset` (feitas à mão com o construtor de efeitos autorados da SPEC-0012, como as do PLAN-0012 §4.14) |
| Testes | novos em `Assets/Tests/EditMode/RoImport/Skills/` e `Assets/Tests/EditMode/Effects/` (§6) |

**Revisão FR-12 e spec §5: arquivos novos e alterados** (sem assembly novo, sem biblioteca nova).

| Assembly | Arquivos |
|---|---|
| `Uninarok.RoImport.Core` | novos em `Core/Skills/`: `RoRustSource.cs` (literais de um arquivo Rust), `RoRustPathInventory.cs` (§4.10), `RoSkillVisualCheck.cs` (§4.11); alterado: `RoSkillDb.cs` (`RoServerSkill.Active`, §4.11) |
| `Uninarok.RoImport.Editor` | novos em `Editor/Skills/`: `RoRustPathInventoryTool.cs`, `RoSkillVisualCheckTool.cs`; alterado: `RoSkillDataMenu.cs` (dois menus) |
| Dados autorados | `effects/procedural-arc_per_hit.csv`, `families/arc_per_hit.csv` (§4.9) |
| Documentos versionados | `docs/specs/0014-skill-data/rustnarok-paths.md` (gerado; nunca editado à mão), `docs/specs/0014-skill-data/visual-check.md` (gerado, e o owner edita só as colunas `Resultado` e `Observação`), `docs/devtools-commands.md` §3 (duas linhas) |

## 4. Contratos dos componentes

### 4.1 Dados de runtime

Satisfaz FR-2 a FR-7 (e FR-11: `Imported`, tipos de parte importados).

```csharp
namespace Uninarok.SkillData
{
    public enum DataSource : byte { Data, Server, Lead, Unknown }          // Unknown = placeholder (FR-7)
    public enum SkillLanguage : byte { EnUs, PtBr, EsEs, Ko }              // índice de todo array por idioma; EnUs primeiro (ordem de fallback)
    [Flags] public enum SkillFlags : byte { None = 0, HideName = 1, HideCastBar = 2, HideCastAura = 4, Guild = 8, FreeCastNormal = 16, FreeCastReduced = 32, HealAmount = 64, NameOnUse = 128 }   // NameOnUse: D47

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

    public enum SkillEffectRole : byte { Caster, Target, ToTarget, Ground, Casting, Hit, BeforeHit, Release, Success, FirstHit, Interrupted }   // FirstHit, Interrupted: D44, D45
    [Serializable] public struct SkillEffectRef { public SkillEffectRole Role; public byte Level; public int EffectId; public string Given; }  // Level 0 = todo nível; EffectId -1 = não resolvido, Given = o que foi escrito
    [Serializable] public struct SkillEffectRow
    {
        public int SkillId; public bool NoEffect; public int FirstRef, RefCount;
        public string WaveName, TargetWaveName; public SoundCue Wave, TargetWave;
        public bool LaunchOnUseSkill; public DataSource Source; public bool ToCheck;
    }
    [Serializable] public struct PerBlowRule { public int DefaultEffect; public int[] ExceptSkills; public int[] ExceptEffects; public byte[] DamageTypes; }  // ExceptEffects -1 = nenhum

    [Serializable] public struct SkillMessage { public int Cause; public string CauseName, Key; public string[] Texts; public DataSource Source; public bool ToCheck; }

    public enum SkillConstantKey : byte { CastBarWidth, CastBarHeight, CastBarBorder, CastBarFill, CastBarBack, CastBarBorderColour, CastBarOverHead, SkillNameSeconds, BeforeHitLeadMs, UseHoldMinMs, AutoCounterStanceMs, TargetCursorAction, AutoCounterMsPerLevel }   // AutoCounterMsPerLevel: D45
    [Serializable] public struct SkillConstant { public SkillConstantKey Key; public float Number; public Color32 Colour; public DataSource Source; public bool ToCheck; }
}
```

**Revisão 2026-12-07 (FR-10, FR-11; D14):** os dois enums crescem só no fim (os assets serializam o valor numérico, então nada existente muda):

```csharp
public enum DataSource : byte { Data, Server, Lead, Unknown, Imported }                    // Imported = linha gerada do effects.txt (sempre ToCheck)
public enum EffectPartKind : byte { Str, Sprite, Quad, Cylinder, Model, Procedural, Part, Ring, Spr, Shake, Sound }
// Part/Ring/Spr/Shake: Asset = chave _imported de KeyFor; Duplicates 1, DelayMs 0, DurationMs 0 (o tempo e as cópias estão no asset, PLAN-0012 D42).
// Sound: só som (Asset ""), Wav/Cue e DelayMs da linha `wav`; o runtime não inicia efeito para ela (impacto na SPEC-0015, §7).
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
- **Anotação 2026-12-09 (SPEC-0019):** a SPEC-0019 passa a guardar mais três dados do client, com contratos no [PLAN-0019](../0019-skill-ui/plan.md) §4.1: `bSeperateLv`, `MaxLv`, `_NeedSkillList` e `SpAmount` de `SKILL_INFO_LIST` (só a lista base; `SkillRecord.SeparateLevels`, `MaxLevel`, `FirstNeed`/`NeedCount` sobre `SkillCatalogAsset.Prerequisites`, `FirstSp`/`SpCount` sobre `SkillCatalogAsset.SpAmounts`) e o número do slot de `SKILL_TREEVIEW_FOR_JOB` (`SkillCatalogAsset.SkillSlotsByJob`, paralelo a `SkillIdsByJob`). O `skill_tree.conf` do servidor e o `SPCost` do `skill_db.conf` passam a ser lidos só para a listagem (pré-requisitos, máximos e SP cliente × servidor). O texto acima ("só `SkillName` e `MaxLv`", "lista como decodificada") vale até essa mudança.

### 4.4 Dados autorados: tabelas CSV

Satisfaz FR-2 a FR-7, FR-8 (e FR-10: `families/`; FR-11: precedência sobre o importado).

Uma pasta por tabela em `Assets/Editor/RoImport/Skills/Data/`; todo `*.csv` nela é lido, em ordem ordinal de arquivo, para que os lotes de autoria adicionem seus próprios arquivos e não editem os dos outros (§4.7). Regras de todo arquivo: linha de cabeçalho fixa por tabela, `#` inicia uma linha de comentário, células aparadas, sem vírgula dentro de células, vazio = não informado; toda linha termina com `Source` (`Data|Server|Lead|Unknown`) e `ToCheck` (`1|0`), depois um `Note` opcional. Uma skill é escrita como seu nome de id (`SM_BASH`) ou número; um efeito como seu número ou nome `EF_*`.

| Pasta | Cabeçalho | Notas |
|---|---|---|
| `covered-jobs/` | `Job,Source,ToCheck,Note` | nomes `JT_*` cujas listas devem ser cobertas (§4.7); as 113 `NPC_*` que o db do servidor define são sempre cobertas |
| `flags/` | `Skill,HideName,HideCastBar,HideCastAura,Guild,FreeCastNormal,FreeCastReduced,HealAmount,NameOnUse,Source,ToCheck,Note` | `Skill` pode ser um intervalo `5401-5507` (a regra da aura de cast da nota de referência); flags de servidor vazias = vêm do db; `LG_EXEEDBREAK,,,,,,1,,Server,0` é a única linha de servidor |
| `actor-states/` | `State,Action,Source,ToCheck,Note` | `ST_*` → `SkillAction`; um estado sem linha é listado |
| `motions/` | `Skill,Caster,Cast,CastFrozen,Use,SliceFirst,SliceCount,FastMove,Source,ToCheck,Note` | `Caster` = `player|doram|monster|all`; uma linha de skill `default` por tipo de conjurador dá os padrões do FR-3 |
| `effects/` | `Effect,Name,Part,Kind,Asset,Wav,DelayMs,DurationMs,Loop,Duplicates,IntervalMs,Attached,Height,Scale,Direction,Source,ToCheck,Note` | uma linha por parte, `Part` = ordem; um STR pode aparecer sob vários ids; uma parte quad, cylinder ou procedural nomeia uma entrada autorada da SPEC-0012 (`texture/effect/_authored/<effect>/<part>.<kind>`), feita com o construtor de efeitos autorados da SPEC-0012 como as do warp portal (PLAN-0012 §4.7) na mesma task da linha |
| `skill-effects/` | `Skill,Role,Level,Effect,Source,ToCheck,Note` | `Role` também `none` (sem efeito explícito); várias linhas por papel são permitidas (Bash hit 0 e 1) |
| `globals/` | `Kind,Key,Effect,Source,ToCheck,Note` | `Kind` = `unit` (chave = tipo de unidade de chão), `aura` (chave = elemento), `lockon`, `cellmarker`, `perblow`, `perblow-except` (chave = skill, o efeito pode ser `none`), `perblow-damagetype` (chave = tipo) |
| `refusals/` | `Cause,HerculesName,MsiKey,Source,ToCheck,Note` | causas de `enum useskill_fail_cause` em `src/map/clif.h` do Hercules |
| `constants/` | `Key,Value,Unit,Source,ToCheck,Note` | `Key` = nome de `SkillConstantKey`; cores `#rrggbbaa` |
| `families/` (revisão 2026-12-07, FR-10) | `Effect,Family,Reference,Source,ToCheck,Note` | id (ou intervalo) de efeito → nome de família de procedural (`EffectProcedures`) que o desenha; `Reference` = arquivo do rustnarok (`src/fx/prims/burst.rs`); uma família ainda não registrada torna o id "pendente de <família>" na listagem (§4.9). Não é lida em tempo de execução |

- **Constantes** (FR-7; `constants/base.csv`, escrito pelo lote `base`). Valores sem fato são placeholders para a SPEC-0015 poder desenhar; o dono os ajusta no CSV:

| Chave | Valor | Unidade | Fonte | ToCheck |
|---|---|---|---|---|
| `BeforeHitLeadMs` | 200 | ms | Lead | 1 |
| `UseHoldMinMs` | 400 | ms | Lead | 1 |
| `AutoCounterStanceMs` | 1000 | ms | Lead | 1 |
| `AutoCounterMsPerLevel` | 400 | ms por nível (duração do `SC_AUTOCOUNTER`) | Server | 0 |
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
- **Autorado sobre importado** (FR-11, D15; a mesma regra do D3, agora com três camadas: decodificado < importado < autorado). Chaves: tabela de efeitos por **id de efeito** (qualquer linha autorada de um id substitui todas as partes importadas dele); skill-para-efeito por **(skill, papel)**: `Role` = `none` vale para a skill inteira, e um papel com `Effect` = `none` (`MG_SOULSTRIKE,Caster,,none,…`) ocupa a chave só daquele papel, sem ref, em todos os níveis, anulando o que viria da importação sem tocar os outros papéis (D28). Uma skill que termina sem nenhuma ref responde `NoEffect`; `none` e um efeito no mesmo (skill, papel): vale o efeito, e o caso é listado; `globals` por tipo de unidade (`unit`), por skill (`perblow-except`) e por elemento (`aura`). Cada chave em que os dois lados existem e diferem é listada como divergência (autorado, importado, linha do `effects.txt`) a cada execução, até um dos lados mudar. Aceitar a linha importada é apagar a autorada no CSV (decisão do dono, por linha).
- **Som na precedência por id** (FR-11). A substituição de um id leva junto os sons importados (as linhas `wav` dele), então **a linha autorada declara o som**: `Wav` na parte e, para um segundo som ou um som com atraso, uma linha extra com `Kind` `Sound`, `Asset` vazio, `Wav` e `DelayMs`. O builder não verifica caminho de uma parte `Sound` (hoje `MakePart` lista "no asset path" para todo `Asset` vazio). Um id autorado sem nenhum `Wav` cuja fonte tem linha `wav` aparece na divergência como "autorado sem som" com o nome do wav; o builder nunca copia o som importado.
- **Linhas antigas da fonte** (FR-10, FR-11): um id que o owner reprova (na conferência do §4.11 ou antes) é corrigido só por dados, com linhas autoradas daquele id (em geral um procedural, §4.9). Não há lista de ids "bloqueados" no importador nem teste de id no código.

### 4.5 Builder e listagem: `RoSkillDataBuilder`, `RoSkillDataReport`

Satisfaz FR-2 a FR-8 (e FR-10, FR-11 na revisão de 2026-12-07).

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

Revisão 2026-12-07 (FR-10, FR-11): `Build` ganha dois parâmetros opcionais no fim (chamadores e testes existentes compilam sem mudança):

```csharp
public static RoSkillDataResult Build(RoSkillClientTables client, IReadOnlyList<RoMessageRow> messages, RoSkillDb server,
                                      RoSkillAuthored authored, ISoundLookup sounds, Func<string, bool> effectKeyExists,
                                      IReadOnlyList<RoUseSkillFailCause> causes = null,
                                      RoEffectsTxt imported = null,                       // null = sem fonte (D16)
                                      RoHerculesUnitTypes units = null,                   // null = conferência de unidades pulada, listada
                                      Func<string, bool> familyExists = null);            // EffectProcedures.TryGet; null = nenhuma registrada
public sealed class RoSkillDataResult { /* … */ public bool HasImported; }              // false: o importador não reescreve EffectTable nem SkillEffects
```

- **Catálogo:** todo id de `SKID` mais toda skill só-do-servidor (nomeada pelo seu `Name` do servidor); nomes por idioma das listas de info (lista base = pt-BR); flags: flags de esconder autoradas, `Guild`/`FreeCast*` do servidor vindos do db com as linhas de servidor autoradas por cima. Jobs das tabelas decodificadas, `Covered` da lista; um nome coberto que não é um job decodificado é listado.
- **Tabela de efeitos:** nomes `EF_*` → ids de `EffectIds`; o `Asset` de cada parte é normalizado com `EffectPath.TryNormalize` e verificado com `effectKeyExists` (chaves do índice mais entradas autoradas); cada `Wav` é resolvido uma vez por `sounds` e o cue guardado ao lado de `DelayMs`; sem wav → sem cue; wav desconhecido → sem cue, listado uma vez.
- **Skill-para-efeito:** linhas decodificadas (nomes resolvidos, wavs resolvidos), depois linhas autoradas por cima (§4.4). Um nome não resolvido ou um id sem entrada de efeito continua como ref com `EffectId = -1` / seu id e `Given`, e é listado. Cobertura: toda skill `NPC_*` que o db do servidor define e toda skill que um job coberto lista precisa de uma linha ou `none`; qualquer outra skill sem linha responde `Missing`.
- **Motions:** linhas autoradas (`all` expande para os três tipos) → `beginMotionType` do client pela tabela de estados de ator para Player e Doram (D6) → `Defaults`.
- **Texto da listagem** (`ToText`, determinístico, cultura invariante): contagens de decodificação por arquivo, arquivos ausentes, entradas não decodificáveis; skills sem linha de motion ou efeito por job coberto e para `NPC_*` (uma skill que vários jobs cobertos listam é contada sob cada um); nomes de efeito não resolvidos por skill e papel com contagens de resolvidos/não resolvidos; ids de efeito de skill sem entrada; verificações de efeito (nomes duplicados, nomes sem id, ids usados sem partes, caminhos de partes sem asset, wavs sem cue); estados de ator sem ação; conflitos; linhas de lead ainda a verificar; linhas autoradas malformadas. Cada item uma vez, cada seção com sua contagem.
- **Seção de importação** (FR-11, revisão 2026-12-07): caminho e revisão da fonte (ou "ausente"); contagens por tipo de linha (lidas, usadas); tipos não suportados com contagem e a primeira linha de cada; parâmetros fora da referência e valores não tratados (`EffectRowData.Unhandled`) por nome com contagem; parâmetros de `str`/`wav`/`unit` não suportados (sorteio `%d`, pasta de textura, `once`, `hold`), por id; chaves repetidas na fonte (sobrescritas ou acumuladas, §4.8); divergências autorado × importado (§4.4), incluindo o mesmo efeito de uma skill em dois papéis, um autorado e outro importado (tocaria duas vezes); ids de skill da fonte fora do catálogo; tipos de unidade sem `UNT_` no Hercules e números com dois nomes (§4.8). As contagens de entradas e refs por origem (`Data`, `Imported`, `Lead`, `Server`).
- **Seção de famílias** (FR-10): todo id usado (FR-5 e globais) sem entrada no FR-4 é classificado: "pendente de <família>" (o id está em `families/` e a família não está registrada), "família registrada sem entrada" (falta a linha `procedural-<família>.csv`) ou "sem fonte" (nem `effects.txt`, nem `families/`, nem autorado); agrupado por família com contagem, para que cada família vire uma tarefa. Um id de `families/` cuja família não está registrada mas que **tem** entrada importada (versão antiga reprovada pelo owner) sai na mesma seção como "importado em uso, pendente de <família>".

### 4.6 Editor: importador, viewer, menus

Satisfaz FR-1, FR-8, FR-9 (e FR-11).

- `RoImport.SkillData(RoImportOptions o = null)` e `RoSkillDataImporter.Run`: ordem do §2; sounds = `new RoSoundKeyLookup(SoundCatalogEditor.Load())` (um lookup vazio com um aviso quando não há catálogo); `effectKeyExists` das chaves de `EffectCatalogIndex` mais `t:EffectAsset` em `Data/Effects/Authored`. Assets escritos por `RoAssetWriter.UpsertObject` em `RoOutputPaths.Data(roots, "Skills", …)`, então uma execução sem mudanças não escreve nada (FR-1 "uma segunda execução não muda nada"; D2). Grupo Addressables `skills-data` garantido de forma idempotente, como `SoundAddressables.Ensure`.
- **Só console:** condições esperadas (arquivo ausente, entrada não decodificável) são um `LogWarning` cada (PLAN-0002 §4.9); a listagem é um `Debug.Log` com o `ToText` inteiro. Nada é salvo em disco além dos seis assets.
- Menus (`Tools/Ragnarok/Skills/`): `Import Skill Data` (construir, escrever, imprimir), `Print Skill Data Listing` (construir, imprimir, não escrever nada), `Skill Data Viewer`.
- **Viewer** `RoSkillDataWindow`: abas por tabela; filtro por id, nome, job, fonte, a-verificar; um job mostra seu pai e sua lista; uma skill mostra os jobs que a listam, sua linha de catálogo, seu motion resolvido por tipo de conjurador com a origem, suas refs de efeito com cada parte (asset presente ou não, cue ou não), e o arquivo e linha autorados de cada valor (o builder o guarda, só no lado do editor). Só leitura: edições vão para os CSVs, depois `Import`.
- **Revisão 2026-12-07 (FR-11):** `RoImportSettings.EffectsTxtPath` (padrão `../Tools/refs/rustnarok-client/src/fx/effects.txt`, relativo ao projeto Unity) e `RoImportOptions.EffectsTxtPath`; o `skill.h` é achado como o `clif.h` (`FindClifH`, ancestral do db com `src/map/skill.h`), sobrescrevível por `RoImportOptions.HerculesSkillHPath`. O passo 2b roda dentro de uma `RoImport.Session` (a mesma do `RoBatch`), que dá o `RoImportContext` para `RoEffectRowAssets.Build` e salva os ledgers. `Print Skill Data Listing` lê a fonte e monta os assets em memória, mas não escreve nada (nem assets de linha, nem índice). O viewer mostra, por entrada e ref importada, a linha do `effects.txt` e a revisão; por id pendente, a família que falta.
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

### 4.8 Importação mecânica do `effects.txt`: `RoEffectsTxt`, `RoEffectRowWriter`, `RoHerculesUnitTypes`

Satisfaz FR-11 (e FR-4, FR-5, FR-8). Revisão 2026-12-07.

```csharp
namespace Uninarok.RoImport.Core.Skills
{
    public enum RoEffectsTxtRole : byte { Hit, Caster, Cast, StruckCaster, StruckTarget, UsedCaster, UsedTarget, GroundCell, GroundCaster, Skill }
    public sealed class RoEffectsTxtStr { public int EffectId, Line; public string File, TextureFolder; public bool Attached, Once, Hold; public int RandomFrom, RandomTo; }   // RandomTo 0 = sem sorteio
    public sealed class RoEffectsTxtWav { public int EffectId, Line, DelayMs; public string File; public int RandomFrom, RandomTo; }
    public sealed class RoEffectsTxtRelation { public RoEffectsTxtRole Role; public int SkillId, EffectId, Line; public string SkillWhen; }   // EffectId -1 = nenhum; SkillWhen só em Skill
    public sealed class RoEffectsTxtUnit { public int UnitType, EffectId, Line; public bool Once; }

    public sealed class RoEffectsTxt
    {
        public static RoEffectsTxt Parse(string text, string revision);       // puro, nunca lança; linhas ruins vão para Problems
        public static RoEffectsTxt Load(string path);                         // null quando o arquivo não existe; revisão por RoEffectsTxtRevision
        public string Revision;                                               // commit da cópia local, ou "unknown"
        public IReadOnlyDictionary<int, IReadOnlyList<RoEffectsTxtStr>> Strs;
        public IReadOnlyDictionary<int, IReadOnlyList<RoEffectRow>> Rows;     // part, ring, spr, quake (RoEffectRowParser.TryParseLine, PLAN-0012 §4.13), Index já atribuído
        public IReadOnlyDictionary<int, IReadOnlyList<RoEffectsTxtWav>> Wavs;
        public IReadOnlyDictionary<int, int> LengthTicks;                    // `length`, ticks de 16 ms
        public IReadOnlyList<RoEffectsTxtRelation> Relations;                 // na ordem do arquivo, já com a regra de repetição aplicada
        public IReadOnlyList<RoEffectsTxtUnit> Units;
        public IReadOnlyDictionary<string, int> LineCounts, UnsupportedCounts;   // por tipo de linha
        public IReadOnlyList<string> Problems;                                // "linha N: motivo"
        public IReadOnlyList<string> Repeated;                                // chaves repetidas na fonte, com a regra aplicada
    }
    public static class RoEffectsTxtRevision { public static string Read(string effectsTxtPath); }   // sobe até a raiz da cópia: .git/HEAD → ref → refs/heads ou packed-refs; senão um REVISION de texto; senão "unknown"
    public sealed class RoHerculesUnitTypes
    {
        public static bool TryRead(string skillH, out RoHerculesUnitTypes units, out string reason);   // o enum "client view ids for land skills"
        public bool TryGetNames(int unitType, out IReadOnlyList<string> names);                     // mais de um nome = colisão
    }
}
namespace Uninarok.RoImport.Editor.Skills
{
    public static class RoEffectRowWriter
    {
        /// Para cada RoEffectRow: RoEffectRowAssets.Build (PLAN-0012) em memória, RoAssetWriter.UpsertObject no caminho do PLAN-0012 §3,
        /// entrada no ledger `effectrow` (origem = "effects.txt#<chave>", hash = texto da linha + revisão + hashes das texturas resolvidas);
        /// remove saídas do ledger cuja chave sumiu; escreve NOTICE-rustnarok.txt; devolve as contagens. write=false: só conta.
        public static RoEffectRowWriteResult Write(RoImportContext ctx, RoEffectsTxt source, bool write);
    }
}
```

- **Leitura** (`RoEffectsTxt.Parse`, test-first): divide por TAB; `part`/`ring`/`spr`/`func … quake` vão para `RoEffectRowParser.TryParseLine` (a precedência e o significado dos parâmetros são do PLAN-0012 §4.13 e da [referência](../0012-effects/effect-parameters.md); este leitor não reinterpreta nenhum). Repetição: `hit`, `caster` e `unit` com a mesma chave → vale a última linha, como no loader do rustnarok (`effects.rs`, `HashMap::insert`); `cast`, `struck`, `used`, `ground`, `skill` acumulam na ordem do arquivo, também como lá (D19). Toda repetição vai para `Repeated`.
- **Tabela de efeitos (FR-4) por id**, origem `Imported`, `ToCheck` 1, na ordem: (1) uma parte `Str` por linha `str`, `Asset` = `texture/effect/<file>.str` normalizado por `EffectPath.TryNormalize`, `Attached` da coluna "segue", `DurationMs` = `length` × 16 quando há `length` para o id; `%d` com sorteio → a variante `RandomFrom` e o sorteio listado (D17); pasta de textura própria, `once`, `hold` → listados por id; (2) uma parte por `RoEffectRow`, `Kind` `Part`/`Ring`/`Spr`/`Shake`, `Asset` = `RoEffectRowParser.KeyFor(row)`, `Duplicates` 1, `DelayMs` 0, `DurationMs` 0, `Loop` falso (PLAN-0012 D42), `Attached` = `attachedEntity` (part, ring) ou a coluna "segue" (spr); (3) som: cada linha `wav` com atraso 0 vai para a primeira parte do id ainda sem wav; as demais (atraso > 0, ou sem parte livre) viram uma parte `Sound` com `Wav` e `DelayMs` da linha; `%d` → a variante `RandomFrom`, listado. O parâmetro `wav=` dentro de uma linha `part`/`ring` não gera som (está em `EffectRowData.Parameters`, PLAN-0012 §4.13): é comparado com as linhas `wav` do id e uma diferença é listada. Wavs resolvem para cues como no FR-4 (`RoSoundKeyLookup`).
- **Relações (FR-5)**, origem `Imported`, `ToCheck` 1; `-1` não gera ref:

| Linha da fonte | Destino |
|---|---|
| `hit <skill> <e1> <e2>` | refs `Hit` e1, e2 (as duas, na ordem; as duas tocam em todo golpe, D32) |
| `struck <skill> caster\|target <e>`, `used <skill> caster <e>` | refs `Caster` / `Target` |
| `used <skill> target <e>` | ref `Success` (D34) |
| `ground <skill> ground\|caster <e>` | refs `Ground` / `Caster` |
| `skill <skill> beforeHitEffectId <e>` | ref `BeforeHit`, **só quando a skill não tem linha `hit`** (mesmo com `-1`), como o rustnarok no dano de skill (`events.rs`) e como o `hitEffectId` (D29) |
| `skill <skill> successEffectId <e>` | ref `Success` |
| `skill <skill> hitEffectId / beginCastEffectId / effectIdOnCaster / effectId / groundEffectId <e>` | `Hit` / `Casting` / `Caster` / `Target` / `Ground`, **só quando** as linhas específicas acima não dão aquele papel para a skill (o cabeçalho: "skills not listed fall back to the skill lines"); para o `hitEffectId` a condição é a skill não ter linha `hit` (D29); o `effectId` só vai para `Target` quando a skill também não tem nenhuma linha `struck`, `used` ou `ground`, de qualquer lado (D30); o `effectId` que vai para `Target` vai também para `Success` (D34); a ordem exata de fallback é fixada no teste a partir de `effects.rs` (`table.skills`), e um `when` desconhecido é listado |
| `cast <skill> <e>` | `12` → nenhuma ref (vale a aura por elemento de `CastAuraByElement`); outro id → ref `Casting`; `-1` → nenhuma ref, e uma divergência listada se a flag `HideCastAura` da skill estiver limpa (a flag é FR-2, autorada; não é escrita pela importação) |
| `caster <skill> <e>` | exceção do padrão por golpe (`PerBlowRule.ExceptSkills`/`ExceptEffects`; `-1` → `none`; `16` = o padrão, nenhuma exceção); as faixas autoradas de `globals/` vencem por skill |
| `unit <tipo> <e> [once]` | `GroundUnits` (tipo → efeito); `once` listado; as linhas `unit` autoradas vencem por tipo |

  Os papéis `ToTarget` e `Release` não vêm da fonte. A cobertura (FR-5) conta uma skill com refs importadas como coberta; as linhas `none` autoradas continuam valendo (§4.4).
- **Tipos de unidade** (`RoHerculesUnitTypes`): lê o enum de `skill.h` com o mesmo estilo de regex do `RoClifFailCauses` (sem compilar C): `NAME = <decimal|0xhex>` fixa o valor, `NAME,` incrementa, comentários `//` e `/* */` ignorados, o enum termina em `};`. A listagem dá, para cada tipo de `unit` da fonte e de `globals/`, o nome Hercules; sem nome → "tipo sem UNT_ no Hercules" (o Hercules nunca o envia; a linha fica, inofensiva); dois nomes → "colisão" (193-196, §1). Conferência, não filtro: a chave continua o número do pacote.
- **Precedência e assets de linha** (FR-11, D22): a regra por id de efeito vale só na tabela do FR-4, no builder. O `RoEffectRowWriter` continua gerando o asset de **toda** linha `part`/`ring`/`spr`/`quake`, inclusive as de ids com linha autorada (as duas `part` do 15, em `_imported/15/`): nenhuma parte da tabela as referencia, e a listagem as conta como "assets de linha sem uso (id autorado)".
- **Erros**: arquivo ausente → `SourceMissing` uma vez e `null` (D16); linha malformada → `Problems` e pulada; nunca lança. `RoEffectRowAssets.Build` com textura ausente dá o placeholder e o `TextureMissing` do PLAN-0012, contado na seção de importação.
- **Idempotência**: `UpsertObject` pula assets idênticos e o ledger pula linhas com o mesmo hash, então uma segunda execução não escreve nada (aceitação do FR-11); o índice só é reescrito quando um asset de linha mudou.

### 4.9 Porte por família e conjunto de verificação

Satisfaz FR-10, FR-11 (e FR-4, FR-8). Revisão 2026-12-07.

**Regra.** Um id que a importação traz (`str`, `part`, `ring`, `spr`, `quake`) é só dado, **a menos que o `effects.txt` o traga numa versão antiga que o owner reprova**. Um id que no rustnarok é código, ou um id reprovado, é portado como **família** de procedural, no contrato do PLAN-0012 §4.14 (`IEffectProcedure`, `EffectProcedureParams` aninhados por `[SerializeReference]`, `Write` puro e sem alocação, D45): uma classe por família em `Uninarok.Effects` (`Playback/Procedures/<Family>Procedure.cs`), parâmetros em `Data/EffectProcedureParams.cs`, registro em `EffectProcedures`; uma entrada `.proc` por id em `Data/Effects/Authored/texture/effect/_authored/<family>/<id>.proc.asset` com os valores da referência em `Doubtful`; as linhas do FR-4 em `effects/procedural-<family>.csv` (`Kind` `Procedural`, `Asset` = a chave `.proc`, `Duplicates` 1, `DelayMs` 0); os ids em `families/<family>.csv`. Nenhum código por skill ou por job: o id e a skill nunca aparecem no código, só nos dados. Uma família nova que precise mudar o contrato do §4.14 pede antes uma revisão do PLAN-0012 (D20).

**Som e ponto de partida** (FR-11, FR-12). Toda linha de `procedural-<family>.csv` declara o som do id (as linhas `wav` do `effects.txt` para ele, com o atraso; §4.4), porque o importado do id é descartado inteiro; isso vale também para as linhas que substituem partes autoradas que já tinham `Wav` (16, 312, 320). Cada porte parte do inventário do FR-12 (`rustnarok-paths.md`, filtrado pelo arquivo de `Reference`) e importa só as texturas e sprites que usar. Um id reprovado cuja família já existe é só dado.

**Papel dos efeitos que viajam do conjurador ao alvo** (D28). Vão no papel `ToTarget`: pela tabela de pontas do PLAN-0015 §4.11 ele ancora no alvo e dá o conjurador como outra ponta, e toca uma vez por resultado; no modo contexto (partes `Procedural` e por dados) o próprio efeito faz o trajeto. O `Caster` que a fonte dá por `struck … caster` é anulado com `Caster,none` (§4.4). Linhas de `skill-effects/mage.csv`:

| Skill | Passa a ser | Desenho |
|---|---|---|
| `MG_SOULSTRIKE` | `ToTarget` 15, `Caster` none (sai `Caster` 15) | `arc_per_hit`: do conjurador ao alvo; usa golpes, então o resultado é retido e os números saem na chegada |
| `MG_FIREBALL` | `ToTarget` 24, `Caster` none (sai `Caster` 24) | `projectile`: do conjurador ao alvo, pelo tempo do próprio efeito |
| `MG_FROSTDIVER` | `ToTarget` 27, `Caster` none (sai `Caster` 27) | `spike_line` (a criar): a linha vai da outra ponta (conjurador) à âncora (alvo); o 28 segue em `Hit` |
| `WZ_JUPITEL` | `ToTarget` 93, `Caster` none (saem `Target` 93 e `BeforeHit` 94) | partes `toSrc`: partem da outra ponta e chegam à âncora. O 94 toca só pelo `Hit` importado (`hit 84 0 94`, D31); o `effectId` 93 não é importado, pois a skill tem `struck` (D30) |

Efeitos que vão do alvo ao conjurador (drenos) ficam como estão. Outra skill com efeito de viagem recebe as mesmas linhas na tarefa da família que a porta, ou quando a conferência do §4.11 a reprovar. Nada disso muda o PLAN-0015; o trajeto certo depende das tarefas do FR-16 dele, ainda abertas.

**Conjunto de verificação (spec §5) e quem cobre:**

| Tipo | Ids | Origem | Quem cobre |
|---|---|---|---|
| STR no alvo / fixo no chão / unidade persistente / chuva com tremor | 89, 113, 25 (+ `unit 127`), 92 (+ `func quake`) | `str`, `length`, `quake`, `wav` | importação (§4.8); as linhas autoradas de 25, 89, 92, 113 em `effects/mage.csv` e `acolyte.csv` são **removidas** pela tarefa de dados (decisão do owner, 2026-12-07) |
| Clarões em círculo / esfera entre unidades | 1, 93, 94 | `part` | importação; desenho e contexto pelo PLAN-0012 §4.12, §4.13 (não há linha autorada desses ids nem do 317) |
| Curva por golpe (Soul Strike) | 15 | as duas `part` são uma versão antiga | família `arc_per_hit`, **SPEC-0012** (`soul_strike.proc`, D58, já implementada); esta spec acrescenta a linha `15,,0,Procedural,texture/effect/_authored/soul_strike/soul_strike.proc,effect/ef_soulstrike.wav,…,Lead,1` em `effects/procedural-arc_per_hit.csv` e o 15 em `families/arc_per_hit.csv`; papel `ToTarget` (acima) |
| Projétil até o alvo | 24 | código (`prims/balls.rs`) | família `projectile`, **SPEC-0012** (entrada `fire_ball.proc`); esta spec só acrescenta a linha do FR-4 e o id em `families/` |
| Queda por golpe | 31 (e 26, Cold Bolt) | código (`prims/bolts.rs`) | família `fall_per_hit`, **SPEC-0012** (`fire_bolt.proc`); a entrada de 26 (mesma família, outros dados, PLAN-0012 §4.14) e as linhas do FR-4 de 26 e 31 são desta spec |
| Cura (faixas que sobem) | 312, 320 | código (`effects.rs` `Banded`) | família `rising_bands`, **SPEC-0012** (`heal_312.proc`, `heal_320.proc`); esta spec troca as linhas autoradas de 312 e 320 em `effects/success.csv` (cilindros e quads de aproximação) pelas entradas `.proc`; 253, 313, 325, 1143, 1144 são entradas desta spec na mesma família |
| Auras de cast | 12, 54-59 | código (`effects.rs` `Banded`, "The turning bands (54–57, 59)") | **esta spec**: entradas `.proc` da família `rising_bands`; se os parâmetros do PLAN-0012 não expressarem os arcos abertos de 315° e a coluna, a tarefa estende `RisingBandsParams` (só acréscimo de campos) com revisão do PLAN-0012 §4.14 no mesmo commit (D20) |
| Efeito em volta do conjurador (Bash) | 16 | código (`prims/burst.rs`: disco e 20 raios; também 82, 121, 215) | **esta spec**: família `burst`; substitui as três partes cylinder autoradas de 16 em `effects/success.csv` |
| Música no executante | 843 (+ aura de cast 441, `wav` 288) | `used 321 caster 843`, `cast 321 441`; o cone é código (`prims/songs.rs`, `Cone`; `effects.rs` perto da linha 3164) | **esta spec**: família `performer_cones` (cones de bolhas), com 841 a 845 como entradas da mesma família (outras músicas e danças). O servidor é renewal: `BA_POEMBRAGI` não cria unidade de chão |
| Em volta do conjurador (Magnum Break) | 17 | código (`prims/first.rs`: dois anéis no chão e cúpula que gira) | **esta spec**: família `layered_parts` (abaixo); substitui as duas linhas cylinder autoradas de 17 em `effects/success.csv` |
| Flecha do ataque básico | — | SPEC-0011 | nada a fazer |

**Verificação em jogo do FR-10 (Mage)**: Frost Diver 27 (linha de espinhos do conjurador ao alvo) e 28 (espinhos no alvo), código em `effects.rs` (`frost_diver`), viram a família `spike_line` dentro do conjunto de verificação (§5 da spec); 0 e 51 já têm linhas autoradas (quads).

**Demais famílias.** Depois do conjunto e da `spike_line`, a seção de famílias da listagem (§4.5) dá os ids pendentes agrupados; cada família entra numa tarefa própria (código, parâmetros, entradas `.proc`, CSVs `families/` e `procedural-<family>.csv`, caso no `EffectProcedureTests`), na ordem do número de ids usados pela tabela de skills que ela resolve. Os candidatos vêm dos módulos `src/fx/prims/*.rs` do rustnarok (um módulo pode ter mais de uma família por comportamento; o nome é do comportamento, nunca da skill). Ids que o rustnarok não desenha ficam "sem fonte" na listagem, sem tarefa.

**Família `layered_parts`** (revisão 2026-12-09, FR-10). Efeitos que o rustnarok monta em código a partir de poucas partes elementares (`prims/first.rs`): ids 11 (Endure), 17 (Magnum Break), 18 (Steal), 21 (Detoxify), 38 (Decrease AGI) e 309 (First Aid). Uma família só, com um tipo de parâmetro que lista as partes (PLAN-0012 §4.14), e uma entrada `.proc` por id; nada é específico de skill. Hoje 11, 18, 21, 38 e 309 só têm som e o 17 é uma aproximação. Cada linha de `procedural-layered_parts.csv` declara o som do id.

**Id sem desenho** (FR-10, FR-8). A seção de famílias da listagem (§4.5) passa a incluir o id usado cujas partes são todas `Sound`, com a mesma classificação dos ids sem entrada (pendente de família, ou "sem fonte" quando o rustnarok também não o desenha).

**Efeito repetido** (revisão 2026-12-09, FR-5). Uma skill não pode tocar o mesmo id duas vezes na mesma unidade e no mesmo momento. Os casos: skill em si mesmo com o id importado em `Caster` e autorado em `Success`, e `Caster` autorado igual ao efeito por golpe. A correção é só de dados: `none` autorado no papel que repete (D28). Skills cujo `Success` cai em outra unidade ficam como estão. Vale também para o chão: o papel `Ground` não repete o efeito da unidade que o servidor põe na mesma célula (Fire Wall, 25). E um papel por golpe não repete no alvo o efeito que já toca no conjurador sem que a referência o faça (Impacto Explosivo, 17); skill cujo GIF não mostra o clarão por golpe ganha exceção em `globals/`.

**Lock-on e marcador de célula** (revisão 2026-12-09, FR-10). Os ids globais 60 (`EF_LOCKON`) e 513 (`EF_GROUNDSAMPLE`) não têm entrada, e todo cast com alvo fica sem o anel. São quadrados deitados no chão: o 60 segue o alvo, gira e alterna a cor, com `lockon128.tga` (anel com um quadrado, desenhado duas vezes em giros opostos, o que forma a estrela dos GIFs; escolha do owner em 2026-12-09, porque `magic_target.tga` é o círculo de runas do cast no chão); o 513 fica na célula, gira e pulsa, com `magic_target.tga`. Entram na família `layered_parts` com um tipo de parte novo, `GroundDecal` (meia largura, giro por tick, cor por idade; PLAN-0012 §4.14). O tamanho do marcador por skill e nível, como o rustnarok faz, fica fora.

**Bênção** (revisão 2026-12-09, FR-10). O 42 só tem som: o rustnarok desenha em código (`effects.rs`, `BLESSING_*`) quatro anjos (`sprite\이팩트\축복`), um brilho (`alpha_down.tga`) e faíscas (`particle6`). Entra como entrada da família `layered_parts`; se a parte `Billboard` não animar sprite, o tipo é estendido (PLAN-0012 §4.14). Os valores de escala (altura dos anjos, meia largura do brilho, tamanho das faíscas) vêm do GIF do browiki, medidos em proporção à altura do personagem, e não do rustnarok, cujos valores ficaram fora de escala no preview (decisão do owner, 2026-12-09); os ritmos (ticks, quadros, alpha, pulso) seguem o rustnarok.

**Aqua Benedicta** (revisão 2026-12-09, FR-10). O 39 também só tem som: o rustnarok desenha em código (`prims/first.rs`, `HOLY_WATER`) a garrafa, um sprite (`sprite\이팩트\성수뜨기`) acima dos pés que troca de quadro a cada dois ticks. Entra como entrada da família `layered_parts`, como o 42, com a mesma regra de escala pelo GIF (decisão do owner, 2026-12-09).

**Cura** (revisão 2026-12-09). A referência escolhe o efeito pela quantidade curada (7, 312, 313, 325). Aqui o uso sem dano toca **sempre** o 312 (verde), autorado, qualquer que seja a quantidade (owner, 2026-12-09).

**Cavalo-de-Pau** (revisão 2026-12-09, FR-10). O `cartrevolution.str` do 170 só tem os raios e o anel vermelho; o rustnarok desenha em código (`prims/first.rs`, `CART_REVOLUTION`) a cúpula e o anel amarelo. O 170 ganha uma linha autorada com as duas partes: o str existente e uma entrada `layered_parts`, na escala do GIF.

**Ladrão** (revisão 2026-12-10, FR-5, FR-10).
- **308 e 310** não têm entrada na tabela de efeitos. Entram como linhas autoradas desenhadas em código: a areia (310) na família `layered_parts` (`prims/first.rs`, `SPRINKLE_SAND`); a pedra (308) voando do lançador ao alvo (`effects.rs`, `STONE_FLING`, `prims::throw`).
- **Arremessar Pedra:** o 308 está hoje em `Caster` (importado) e `BeforeHit` (autorado); fica um papel só, o que leva a pedra até o alvo, e o outro vira `none`.
- **Envenenar:** o `Hit 20` autorado esconde o acerto importado; escolher entre os efeitos 0, 1 e 20 pelo GIF.
- **Esconderijo:** `Success` 16 (o clarão do GIF; o rustnarok não toca, vale o GIF).
- **Recuar:** `FastMove` = 1, para o recuo deslizar (PLAN-0015 §4.4).

**Pendentes das primeiras classes** (revisão 2026-12-10, FR-4, FR-5, FR-10; D35 a D42). As nove reprovadas do commit `173a9da2f`, menos `NV_FIRSTAID` (o owner trata). Onde o GIF e o rustnarok divergem, vale o GIF (D35). Causas conferidas no código:

| Skill | Causa | Correção |
|---|---|---|
| Impacto Explosivo | a linha autorada `SM_MAGNUM,Hit,,49`; apagá-la traria de volta o `hit 7 49 -1` importado | `SM_MAGNUM,Hit,,none`; o `Caster` 17 fica. O teste de referência passa a exigir nenhum `Hit` |
| Escudo Mágico | a unidade 126 toca o 315 (STR `safetywall`, que a fonte marca `once`) em laço; as paredes são código (`effects.rs`, `Banded` 315: três paredes rosa, altura 34/37/40 RO, raio 3,6/3,3/3,0, `alpha_down` `#FF59B6` aditivo, até a unidade sair) | linha autorada do 315: o STR com `Loop` = `once` e o som `ef_glasswall`, mais a entrada `rising_bands/315.proc` (`Wall`, como o 320, três passadas); o que `RisingBandsParams` não expressar (topo que ondula sem esmaecer) entra só por campos novos (D20). Escala pelo GIF |
| Rajada Congelante | a linha autorada `MG_FROSTDIVER,Hit,,51`: o 51 é o quad `coldhit/ice.quad`, bloco comentado na referência | apagar só essa linha; o `Hit` 28 autorado continua e segura o papel. O 51 não muda (D37) |
| Bolas de Fogo | `projectile` não dá tempo de chegada (`UsesHits` falso), e o golpe sai no `attackMT` | `fire_ball.proc` ganha `HitOnArrival` (PLAN-0012 §4.14, revisão 2026-12-10): o 24 passa a usar golpes, o resultado é retido (PLAN-0015 §4.11) e o 49, o 1 e o número saem na chegada da última bola. O 308 não muda |
| Barreira de Fogo | `SkillMoments` encerra o laço da unidade no `DurationMs` (640 ms do `length 25 40`) | comportamento (SPEC-0015 FR-11, PLAN-0015 D34); nenhum dado |
| Tempestade de Raios | `Target` 30 do `struck 21 target 30`, tocado em cada golpe de cada alvo; e o quadrado da 0x86 | `MG_THUNDERSTORM,Target,,none` (D36): fica a tempestade do `Ground` 30, uma, como no GIF; 0x86 sem desenho (abaixo) |
| Escudo Sagrado | as oito células 0x86 viram o quadrado laranja | 0x86 sem desenho (abaixo) |
| Portal | as partes 1 e 2 importadas do 317 (cilindros de raio 0,6 e 0,8, `alphaMax` 0,3, `fade` em 25 s) ficam quase apagadas | linha autorada do 317 (D42): os anéis 0 e 3 pelos assets importados (`_imported/317/0.ring`, `3.ring`) com os dois sons, e a coluna num cilindro autorado `_authored/warp_portal/column.cylinder` (`ring_blue`, raio do anel de dentro, altura, alpha e atraso de cerca de 300 ms medidos no GIF) |
| Chuva de Flechas | as flechas são código no rustnarok (`arrows.rs`, `game.rs` `arrow_shower`) e os nomes `ef_arrow_projectile`/`ef_arrow_shower_target` não têm id; e o quadrado da 0x86 | ids autorados (D40): 100001 na célula (papel `Ground`: oito flechas às células em volta) e 100002 no alvo (papel `ToTarget`: uma flecha ao alvo e oito às células em volta), entradas da família `projectile` com os campos novos de pontos em volta, espera e ação por direção (D41; sprite `data\sprite\몬스터\skel_archer_arrow`, espera 432 ms, passos de 24 ms, sobe 10/20 RO); 0x86 sem desenho. `AC_DOUBLE` não muda (a flecha dele é da SPEC-0011) |

- **Tipo sem desenho** (FR-5, D38): `globals/` ganha `unit,134,none` (`UNT_DUMMYSKILL`, 0x86, "These show no effect on the client" no `skill.h` do Hercules). `GroundUnits` passa a guardar o `none` (`EffectId` -1) em vez de descartá-lo, e `SkillDatabase` ganha `bool GroundUnitHidden(int unitType)`; `GroundUnitEffect` continua -1 para os dois casos. Muda o FR-11 da SPEC-0015 (marcador só para tipo sem linha).
- **Parte uma vez** (FR-4, D39): a coluna `Loop` de `effects/` aceita `once`; `EffectPart` ganha `bool Once` no fim (os assets serializam por nome, nada existente muda). O `str … once` importado continua só listado.
- **Ids autorados** (FR-4, D40): ids a partir de 100000 em `effects/`, com o nome do client na `Note`; um teste garante que nenhum colide com o `effectid.lub`.

**Golpe padrão** (revisão 2026-12-10, segunda; FR-4, FR-10; D43). O owner apontou na Chuva de Flechas que o golpe 0 (`EF_HIT1`) aparece como um quadrado difuso: a linha autorada `0,,0,Quad,…/_authored/hit1/flash.quad` de `effects/success.csv` é uma aproximação. O client o desenha em código (rustnarok `effects.rs`, `HitSpark`): um anel (`texture\effect\ring_blue.tga`) que voa do alvo e quatro faíscas (`sprite\이팩트\particle1`) com rastro, 50 ticks de 16 ms. No GIF da Chuva de Flechas (quadro 20) é o anel branco grosso sob o número.
- **Família**: `hit_spark` da SPEC-0012 (PLAN-0012 §4.14, D62, D63). Nenhuma das oito famílias atende só com campos (D43).
- **Dados**: entradas `_authored/hit_spark/0.proc` e `180.proc` (`ring_blue.tga`, `particle1`; faíscas brancas no 0 e `#141414` no 180), escala pelo GIF quando a da referência sair fora; linhas do 0 e do 180 em `effects/procedural-hit_spark.csv`, sem som (o `effects.txt` não tem `wav` para eles); sai a linha do 0 de `success.csv` e o asset `_authored/hit1/flash.quad`; os dois ids em `families/hit_spark.csv`.
- **EF_HITDARK (180)**: entra porque `NPC_DARKNESSATTACK` já o usa em `Hit` (`skill-effects/npc-1.csv`), hoje sem linha no FR-4.
- **Quem toca o 0**: só o papel `Hit` de skills com dano. Primeiras classes e noviço: `SM_BASH`, `MG_NAPALMBEAT`, `MG_SOULSTRIKE`, `MG_THUNDERSTORM`, `MC_MAMMONITE`, `AC_DOUBLE`, `AC_SHOWER`, `AC_CHARGEARROW`, `AL_HOLYLIGHT`, `TF_SPRINKLESAND`, `TF_THROWSTONE` (as outras com `Hit 0` não causam dano).
- **Ataque básico** (SPEC-0011): não toca efeito de golpe. A referência toca o 0 em todo golpe com dano (`main.rs`, `attack_sparks`; mais o 1 no crítico). Fica como está, no item do BACKLOG "Efeitos da SPEC-0011 que sobraram".

**Cavaleiro** (revisão 2026-12-10, terceira; FR-2, FR-5, FR-7, FR-10; D44 a D49). As sete reprovadas do commit `53145bff8`. Vale o GIF (D35). Causas conferidas no código, no `effects.txt` e no Hercules:

| Skill | Causa | Correção |
|---|---|---|
| Perfurar | linha `Hit 147` (Lead); o GIF mostra só o anel do 0, e só no primeiro dos 1 a 3 golpes | `Hit none`, `FirstHit 0` (D44) |
| Brandir Lança | o `cast 57 144` importado vira `Casting` (toca no começo do cast); o `caster 57 144` vira exceção do por golpe (mais um 144 por alvo); o nome sai no cast | `Casting none`; `perblow-except,KN_BRANDISHSPEAR,none` em `globals/`; `Target none` e `FirstHit 70` (com a contagem -3 da SPEC-0015 FR-8, o `Target` tocaria três clarões; o GIF mostra um); `NameOnUse` (D47) |
| Estocada | sem `Hit`; o GIF mostra o anel do 0 em cada alvo | `Hit 0` |
| Lança Bumerangue | o 80 só tem som: as lanças são código (`balls.rs` `spear_boomerang`) | entrada `_authored/projectile/80.proc` da família `projectile`, só campos existentes: sprite `data\sprite\이팩트\창` (no catálogo), `LaunchTicks` 0/4/8/12, voo de 15 ticks, sobe 15 RO, alpha 254/180/130/80, some a 3 unidades da mira, `HitOnArrival`; linha do 80 com a parte procedural e quatro partes `Sound` `ef_fireball` a 0, 64, 128 e 192 ms (os `wav 80`); `ToTarget 80` e `Hit none` (D46) |
| Contra-Ataque | linha `none`; o 131 é do contra-ataque, que chega como `0x01B9` do cavaleiro e um ataque normal (`battle.cpp`, `clif->skillcastcancel`) | `Interrupted 131` (D45); constante `AutoCounterMsPerLevel` = 400 (Server) |
| Impacto de Tyr | linha `Hit 1` (Lead) vence o `hit 62 0 73` (o 73 não tem desenho); a linha autorada do 149 traz `_enemy_hit_normal1`, que o `effects.txt` só dá ao 150; o nome sai no cast | `Hit none`, `FirstHit 0`; sai a linha do 149 de `effects/swordman.csv` (a importação traz o STR sem som, D48); `NameOnUse` |
| Avanço Ofensivo | linha `none` e uso `Skill`; a referência põe o 1001 na lista `ATTACK` | `Hit 0` e `Hit 1` no lugar do `none`; `motions/swordman.csv`: uso `Attack` |

- **Papéis novos** (FR-5, D44, D45): `SkillEffectRole` ganha `FirstHit` e `Interrupted` no fim do enum (os assets guardam o valor). Só linhas autoradas os usam; a importação não os gera (D44).
- **Flag** (FR-2, D47): `SkillFlags.NameOnUse` e a coluna `NameOnUse` em `flags/*.csv`, ligada em `KN_BRANDISHSPEAR` e `KN_BOWLINGBASH` (rustnarok `overhead.rs`, `CALLED_ON_LANDING`).
- **Golpe por arma** (D49): o crescente branco entra como `Hit 0` (ou `FirstHit 0`) só nas skills cujo GIF o mostra. A regra geral do client (golpe por tipo de arma em toda skill de arma) **não é coberta** por esta spec.
- **Brandir Lança, números**: a contagem -3 é comportamento (SPEC-0015 FR-8), nenhum dado.
- **SPEC-0012**: o 80 não muda o contrato de `projectile`; a lista de entradas do PLAN-0012 §4.14 (e o D59, `HitOnArrival` ligado) ganha o 80.

**Bruxo** (revisão 2026-12-10, quarta; FR-4, FR-5, FR-10; D54 a D58). As doze reprovadas do commit `7b9f0a0e0`. Vale o GIF (D35). Seis causas são gerais e voltam em outras classes.

| Causa | Skills | Correção |
|---|---|---|
| O `Target` toca em cada golpe | Ira de Thor, Meteoros, Fúria da Terra, Coluna de Pedra, Coluna de Fogo, Supernova | só dados (D54): `Target none` nas seis; o efeito fica no `Ground` (Ira de Thor 90, Meteoros 92, Fúria da Terra 142, que o Hercules manda com a posição) ou passa a `FirstHit` (Coluna de Pedra 79; Coluna de Fogo 96 e 97, com `Hit none`); a Supernova já tem `Caster 62` |
| Auras de terra e vento trocadas | as de terra e vento | `globals`: `aura,2` = 56 e `aura,4` = 57 (rustnarok `main.rs`, `CAST_AURAS`) |
| Golpe 12 cobre o conjurador | Júpiter, Supernova, Congelar, Coluna de Pedra | comparar o `12.proc` com o `bloom` da referência (`effects.rs`) e com os GIFs, e acertar alpha e duração; Explosão Protetora: o GIF não mostra nada, `perblow-except,1006,none` |
| Efeito sem desenho (só som, tremor ou fora da tabela) | Barreira de Gelo 74, Coluna de Pedra 79, Fúria da Terra 142, Supernova 62, Esfera d'Água 117, Coluna de Fogo 138 | portar da referência para as famílias que existem (D55) |
| O 51 é um quadrado branco | Congelar, Nevasca | o 51 passa a procedural: estilhaços e fumaça da referência (`effects.rs`, `COLD_HIT`) (D56) |
| Marcador de célula de tamanho fixo | skills de chão em área | largura pela área da skill (D57) |

Só da skill: Congelar tem `Caster 28` e `Success 28`, que o GIF não mostra (`none` nos dois); os riscos brancos que se abrem do conjurador são procurados na referência. No golpe de Júpiter, conferir o 94 contra o estouro azul e branco do GIF. O anel dos Meteoros e a neve da Nevasca são rejulgados depois das correções gerais.

**Caçador** (revisão 2026-12-10, quinta; FR-4, FR-5, FR-10; D59 a D63). As treze reprovadas do commit `47d4aab42`. Vale o GIF (D35). Causas conferidas no código, no Hercules e no rustnarok:

| Causa | Skills | Correção |
|---|---|---|
| A armadilha não tem modelo; o client põe o marcador quadrado | as 10 armadilhas | modelo por tipo de unidade (D59): rustnarok `effects.txt`, linhas `rsm` (143 `트랩03_3`, 144 `트랩02`, 145 `트랩01`, 147 `트랩03`, 148 `트랩03_6`, 149 `트랩03_4`, 150 `트랩03_5`, 151 `트랩03_2`, 152 `트랩04`, 153 `트랩05`, todos em `외부소품`) |
| O disparo chega como troca de aparência da unidade (`skill_unit_onplace_timer`, `clif->changetraplook`) e o client ignora | Atordoante, Sonífera, Luminosa, Mina, Explosiva, Congelante, Instalar Armadilha | a unidade muda de tipo; indo para 0x8C, toca o efeito de disparo do tipo antigo na célula (D60): linhas `trap` do rustnarok (143→106, 149→139, 150→99, 151→108, 152→107). A Atordoante vai para 0x88 (136), que já tem o efeito 97 |
| A explosão sai no monstro; no GIF sai da armadilha | Mina, Explosiva, Congelante | `Hit none` nas armadilhas com linha de disparo: o efeito toca uma vez, pela troca (D60) |
| Aura de cast e estouro 16 que o GIF não mostra | Atordoante, Mina, Explosiva, Ataque Aéreo | `HideCastAura` e `Casting none` (D61) |
| Efeito fora da tabela (a referência desenha em código) | Ataque Aéreo 115, Alerta 119, Luminosa 99 | portar para `layered_parts` (`prims/blitz.rs`, `prims/first.rs` `DETECTING` e `FLASHER_FX`) (D62) |
| Falta o risco de golpe | Ataque da Fera | `HT_POWER,Hit,,1` |

Também: o Ataque Aéreo troca `Target 115` e `Hit 115` (50 inícios em 5 alvos) por `FirstHit 115` (D54). A placa da Armadilha Escorregadia (69) confere: a diferença de altura anotada antes era da câmera do render. A mensagem da Mensagem Secreta (`ZC_TALKBOX_CHATCONTENTS`) e o falcão ficam fora (D63).

**Sacerdote** (revisão 2026-12-10, sexta; FR-4, FR-5, FR-10; D64 a D68). As nove reprovadas do commit `039a8c1e2`. Vale o GIF (D35). O Lex Aeterna foi rejulgado: com fundo verde as cores conferem (o avermelhado era do fundo cinza do render) e sobra só o tempo.

| Causa | Skills | Correção |
|---|---|---|
| A figura do começo é o 83, ligado só ao golpe | Santuário | `Ground 83` e `Target none` (D64) |
| O `Target 113` toca em cada golpe (40 vezes) | Magnus | `Target none` e `Ground 113`, como o rustnarok toca na célula (D64) |
| Caixas de luz sem dado (319 e 318) | Santuário, Magnus | portar `prims/ground.rs`: Magnus `ring_red.tga`, branca, aditiva, alpha 30, 50 de altura, meia-largura 5; Santuário `alpha_down.tga`, `#EBFFEB`, alpha 120, 16 de altura, 2,5. Duram enquanto a unidade (D65) |
| Efeito de código sem desenho | Esconjurar (82) | portar `prims/burst.rs`, `turn_undead` (disco que fecha, cinco raios, anel no chão) para a família `burst` (D65) |
| Sombra escura no chão sem origem conhecida | Lex Divina, Esconjurar | investigar; sem dado nem código de referência, parar e perguntar |
| Tempo e camadas do STR | Aspersio (anel branco, brilhos do fim), Lex Aeterna (anel e espadas 200 ms antes) | investigar o STR do GRF contra o importado; o fator 1,25 (D66 do PLAN-0012) fica, a 1,0 os dois pioram. Sem causa no client, a diferença é registrada na lista (D66) |
| Aura de cast difere do GIF | Kyrie, Magnificat, Santuário | nada: vale o elemento que o servidor manda (D67); a aura deixa de contar como defeito |
| Efeito que o GIF não mostra | Retardar Veneno | nada: o 136 fica (D68) |

**Ferreiro** (revisão 2026-12-10, sétima; FR-4, FR-5, FR-10; D69 a D71). As quatro reprovadas do commit `233a39387`. A observação "a referência também não desenha" estava errada: o rustnarok desenha o 98 e o 128 em código.

| Causa | Skills | Correção |
|---|---|---|
| 98 é só som na tabela | Adrenalina Pura | portar `prims/burst.rs` `ADRENALINE` (20 raios, 80 ticks, giro constante a partir do tick 40) e `prims/first.rs` `ADRENALINE_RUSH` (quatro brilhos girando) como partes do 98 (D69) |
| Linha `none` (STR citado sem id) | Adrenalina Concentrada | `Target 98`, o mesmo desenho: o GIF é igual (D69) |
| 128 é só som na tabela | Força Violenta | portar o anel de `burst.rs` `over_thrust` (o mesmo do Sonic Blow) (D70) |
| A linha autorada descarta o tremor importado (`_imported/102/0.shake`) | Martelo de Thor (e Ira de Thor, 90) | a linha autorada troca as partes visuais e mantém as partes `Shake` importadas do mesmo id (D71) |

As cores de estado (Adrenalina Concentrada, Força Violenta) e as estrelas de atordoamento ficam fora (visual de estado).

**Mercenário** (revisão 2026-12-10, oitava; FR-4, FR-5, FR-10; D72 a D76). As seis reprovadas do commit `31adabe70`. Vale o GIF (D35). Fatos conferidos no log do render, no Hercules e no rustnarok.

| Causa | Skills | Correção |
|---|---|---|
| O 143 está no `Target` e toca em cada um dos 8 golpes | Lâminas Destruidoras | `Target none` e `Struck 143`: uma vez, no pacote (D72) |
| 121 sem dado | Lâminas Destruidoras | o anel do `burst.rs` do Sonic Blow, o mesmo da T26.2 (D72) |
| `Target 124` não toca em skill de chão; `Ground 171` repete o efeito da unidade | Névoa Tóxica | `Target none` e `Ground 124`, como o rustnarok (D73) |
| 171 sem dado | Névoa Tóxica | portar os sopros violeta de `prims/walls.rs` (sprite `particle3`), um a cada 5 ticks, enquanto a unidade existe (D73) |
| 125 sem dado | Envenenar Arma, Explosão Tóxica | portar `prims/first.rs` `ENCHANT_POISON`: um brilho a cada 5 ticks até o tick 245, vida 40, 250 ticks (D74) |
| 123 sem dado | Tocaia | portar o trem de espinhos de `prims/stone.rs` (um a cada 3 ticks, 6 unidades, 250 ticks) para `spike_line` (D75) |
| 600 sem dado; `Caster 600` e `BeforeHit 600` lançariam duas facas | Faca Envenenada | portar o arremesso de `prims/throw.rs` (`베넘나이프.bmp`) para `projectile`; `BeforeHit none` (D75) |
| O pacote de dano com nível -2 toca o efeito do alvo | Explosão Tóxica | com nível -2 o papel `Target` da skill não começa (SPEC-0015 FR-10); o número continua (D76) |
| 122, 132 (risco e clarão do golpe) e o tom vermelho no conjurador, sem código de referência | Lâminas Destruidoras, Tocaia | investigar; sem dado nem referência, parar e perguntar |

**Templário** (revisão 2026-12-10, nona; FR-4, FR-5, FR-10; D77 a D82). As dez reprovadas do commit `78fa040c2`. Vale o GIF (D35). Fatos conferidos no log do render, no Hercules e no rustnarok.

| Causa | Skills | Correção |
|---|---|---|
| 222, 252 e 336 sem dado | Aura Sagrada, Escudo Refletor, Bloqueio | portar os quatro muros de `prims/walls.rs` (preto no 222, amarelo no 252) e a esfera de `prims/guard.rs` (336) (D77) |
| Os tubos de luz do 248 são feitos em código, fora do `providence.str` | Divina Providência | portar os tubos de `prims/walls.rs`, mantendo o str na mesma fileira de dados (D77) |
| 226 sem dado | Crux Magnum | portar a cruz de `prims/walls.rs` (quatro arcos e as barras), onde o conjurador estava (D77, D80) |
| O 245 está no `Target`: toca por golpe e só no acerto | Crux Divinum | `Target none` e `Struck 245` (D78) |
| O escudo do 249 não existe; o `BeforeHit` da tabela não tem id | Escudo Bumerangue | portar `prims/boomerang.rs` (`shield_boomerang.bmp`, ida, volta e três cópias) para `projectile`, só no `Caster 249`; `Target none` (D79) |
| `Target 226` toca a cruz em cada alvo | Crux Magnum | `Target none`, como o rustnarok (`struck 254 caster 226`) (D80) |
| 246 e 251 saem mais altos que no GIF | Punição Divina, Redenção | medir antes no palco calibrado; se a causa for a leitura ou o desenho do str, é geral: parar e perguntar (D81) |
| 599 é um clarão no corpo do boneco, e o client não tem tinta de corpo | Submissão | desenhar a capacidade e levar ao owner antes de implementar; serve também ao tom vermelho do Sonic Blow (T27.4) (D82) |

**Monge** (revisão 2026-12-10, décima; FR-4, FR-5, FR-10; D83 a D88). As nove reprovadas do commit `e4452a017`. Vale o GIF (D35). Fatos conferidos no log do render, nos GIFs quadro a quadro, no Hercules e no rustnarok.

| Causa | Skills | Correção |
|---|---|---|
| `MO_BALKYOUNG` sem linha em `motions`: cai no padrão `Skill` (pose de cast). O GIF mostra o ataque com soqueira (igual ao `Attack3`, que é o número do ataque da soqueira) | Punhos Intensos | linha `Use = Attack`; falta também o `Hit 0` (D83) |
| 262, 273 e 330 no `Target` repetem por golpe; o 263 está no conjurador | Combo Quádruplo, O Último Dragão | no pacote (`Struck`), como o rustnarok: `struck 272 target 262, 263, 273` e `struck 273 target 263, 330` (D84) |
| 261, 264, 265, 267 e 330 sem dado | Corpo Fechado, Fúria Interior, Impacto Psíquico, Disparo de Esferas, O Último Dragão | portar do rustnarok: fitas do 261, faíscas do 264, risco do 267, esfera do 265 (em `projectile`) e o tremor do 330 (D85) |
| As cortinas do 253 sobem, adensam e duram mais que no GIF | Absorver Esferas | ajustar altura, alfa e duração pelo GIF (D86) |
| 254 e 514 sem dado nem referência; riscos do efeito 1 longos; 328 com ideogramas no meio da tela e sem a luz no monge | Corpo Fechado, Punhos Intensos, Disparo de Esferas, Punho de Asura | investigar; sem origem, parar e perguntar (D87) |
| Depois do quadro de uma perna só, o GIF mostra um bote que o dado (`Skill` parado no quadro 4) não descreve | Impacto Psíquico, Disparo de Esferas | conferir no `UnitView` o que o dado produz e comparar quadro a quadro antes de mudar (D88) |

**Sábio** (revisão 2026-12-11, décima primeira; FR-4, FR-5, FR-10; D89, D90). As dez reprovadas do commit `1d51cf1ba`. Vale o GIF (D35). Fatos conferidos nos renders, no log, no Hercules e no rustnarok.

| Causa | Skills | Correção |
|---|---|---|
| 225 e 236 a 242 sem dado: o chão e o conjurador não desenham nada. O rustnarok desenha em código (`prims/sage.rs`): no conjurador, quatro fitas em meia-lua que giram, abrem e somem em 110 ticks; em cada célula, um anel que abre em ciclo de 65 ticks (239 a 241) ou um quadrado deitado, aditivo, que respira (242) | Vulcão, Dilúvio, Furacão, Proteger Terreno | portar os valores para famílias existentes: anéis e fitas em `rising_bands`, quadrado em `layered_parts`; a parte de célula dura enquanto a unidade existe (D89) |
| Duas auras no cast: o papel `Casting` já é uma aura (54 a 57) e o `StartCastEffects` toca também a do elemento. O rustnarok toca uma só (`cast_aura`) | as quatro Mudanças Elementais; fora da classe, toda skill com `Casting` 12 ou 54 a 59 (Ninja, Fúria Interior, Punho de Asura, `CH_SOULCOLLECT`) | `HideCastAura` nos `flags` dessas skills, só dado (D90) |
| Aura de terra e vento trocada | Encantar com Ventania e com Terremoto, Furacão | já planejada na T23.1 |

**Arruaceiro** (revisão 2026-12-11, décima segunda; FR-4, FR-5, FR-10; D91 a D95). As seis reprovadas do commit `81d3e0f01`. Vale o GIF (D35). Fatos conferidos nos renders, nos GIFs quadro a quadro, no Hercules e no rustnarok.

| Causa | Skills | Correção |
|---|---|---|
| 274, 275 e 276 sem desenho (274 e 275 só com som, 276 sem linha). O rustnarok desenha em código: 120 moedas `#FAFA9B` (`prims/shards.rs`), 80 faíscas `#8282FA` e 80 riscos `#41B8F0` com `lens2.tga` (`prims/monk.rs`). Cada um tem atraso próprio de 0,3 a 0,65 s, o mesmo do GIF | Afanar, Apunhalar, Ataque Surpresa | portar para famílias existentes (D91) |
| 602 é o alvo piscando em vermelho e tremendo, e o client não tem tinta de corpo | Confinamento | entra na mesma proposta do 599 (T28.6). As mãos de sombra (604) são visual de estado (EFST 200 e 201): `docs/specs/BACKLOG.md` (D92) |
| `RG_CLOSECONFINE` sem linha em `motions`: cai na pose de cast. O GIF mostra o ataque com adaga | Confinamento | linha `Use = Attack` (D93) |
| O texto do chão vem do pacote da unidade, e o client não o desenha; não há referência no rustnarok | Graffiti | levantar o pacote e a fonte, propor ao owner antes de código (D94) |
| Pose ou instante da ação diferem do GIF: agachado no Graffiti; ataque 0,45 s depois dos números no Ataque Surpresa | Graffiti, Ataque Surpresa | comparar no `UnitView` antes de mudar (D95) |
| O anel do golpe 0 sai de perfil quando o alvo está a leste; no GIF aparece aberto, de frente | Rapto | causa geral (PLAN-0012 D63): levar ao owner com as imagens, sem mudar aqui (D95) |

Os estilhaços do 227 não entram: no GIF eles não aparecem antes do teletransporte (D91).

**Aura de cast por skill** (revisão 2026-12-11, décima terceira; FR-5, FR-10; D96). Causa geral, vista no Alquimista, no Bardo e na Odalisca: o client toca a aura do elemento em quase todo cast, e o rustnarok escolhe a aura por skill (`Table::cast_aura` e a coluna `cast` do `effects.txt`).

| O `cast` da skill na referência | O que o client faz | Exemplos |
|---|---|---|
| 12 (aura do elemento) ou sem divergência no GIF | fica como está; a cor segue o elemento do servidor (D68) | a maioria |
| um efeito próprio (16, 58, 342, 441) | `HideCastAura` e papel `Casting` com esse efeito | 233 (16), 306, 308, 311 e 1010 (58), 317 e 319 a 322 (441), 247, 325 e 327 a 330 (342) |
| nenhum | `HideCastAura` | 229, 1011 |

O 342 não tem desenho: entra em `rising_bands`, como o 58 e o 441. As classes já conferidas são levantadas pela mesma regra, e só mudam onde o GIF confirma.

**Alquimista** (revisão 2026-12-11, décima terceira; FR-4, FR-5, FR-10; D96 a D99, D104). As vinte reprovadas do commit `8a118e575`. Vale o GIF (D35).

| Causa | Skills | Correção |
|---|---|---|
| Frascos arremessados sem dado (298, 299 e os da Demonstração Ácida e do Arremesso de Poção Menor); o 541 está no *antes do golpe*, que não toca sem dano | Terror Ácido, Arremessar Poção, Poção de Fúria, Arremesso de Poção Menor, Demonstração Ácida | partes em `projectile`; o 541 passa para *sucesso* (D97) |
| 300 só com som; o que vem depois do 220 e o estouro roxo da Demonstração Ácida sem desenho | Revestimentos, Proteção Total, Poção de Fúria, Demonstração Ácida | portar para famílias existentes (D98) |
| Nuvens de ícones 573 a 575 sem desenho (a referência desenha 320 ícones em código) | Alquimia do Entardecer 1 a 3 | família existente que sirva; sem ela, parar e perguntar (D98) |
| Alvo tingido (500 e o vermelho da Poção de Fúria) | Proteção Total, Poção de Fúria | capacidade de tinta de corpo (D82, D99) |
| `CR_SLIMPITCHER` sem linha em `motions` | Arremesso de Poção Menor | linha `Use = Attack` |
| Chama cerca de 1,2x maior que no GIF | Demonstração | medir no palco antes de mudar (D104) |
| Aura de cast onde o GIF mostra outra coisa | Demonstração, Esfera Marinha, Ressuscitar Homúnculo | D96 |

**Bardo e Odalisca** (revisão 2026-12-11, décima terceira; FR-4, FR-5, FR-10; D96, D99 a D104). As reprovadas dos commits `c2ce3580d` (16) e `8849562d4` (8). Vale o GIF (D35). Fatos conferidos nos renders, no `effects.txt`, no rustnarok e no Hercules.

| Causa | Skills | Correção |
|---|---|---|
| Aura do elemento junto da aura própria, ou no lugar dela | as canções, as danças, os conjuntos do Bardo e a Piscadela | D96 |
| 840 sem desenho; `BA_DISSONANCE` e `DC_UGLYDANCE` sem o 843 no conjurador | Crepúsculo Sangrento, Beijo da Sorte, Dança Cigana, Dissonância, Dança do Ventre | linha do 840 em `performer_cones` e `Caster 843`, só dado (D100) |
| Sem efeito por golpe: falta o arco e as faíscas no alvo | Flecha Melódica, Estilingue | `Hit 0` (D101) |
| 606, 607 e 848 sem desenho; o rustnarok desenha em código (`prims/monk.rs`, `prims/songs.rs`) | Voz Dolorosa, Piscadela, Aquecimento | portar para famílias existentes; o piscar do 848 entra no D82 (D102) |
| Brilho colorido no corpo depois dos cones (279, 281, 282, 284 a 289, 291, 293 e 294), que a referência em código não desenha | canções, danças e conjuntos | tinta de corpo, com os valores medidos no GIF (D103) |
| Pose: a Odalisca fica agachada no Escândalo; o instrumento erguido dura mais no GIF | Escândalo, Dissonância, Crepúsculo Sangrento | seguir o GIF (D105 a D107) |

A fala de Piada Congelante e de Escândalo é chat (`docs/specs/BACKLOG.md`). Os riscos, o piscar e o texto SLOW sobre o inimigo são visual de estado, fora do escopo.

**Animação do conjurador** (revisão 2026-12-11, décima quarta; FR-4, FR-5, FR-10; D105 a D107). O owner decidiu: seguir o GIF. O palco de preview foi corrigido para repetir o client (fatia, prontidão e motion de cast) e as poses das classes 2 já conferidas foram comparadas de novo.

| Causa | Skills | Correção |
|---|---|---|
| Depois do uso, o client corta a ação em `max(ataque, 400 ms)` e põe o personagem em prontidão; no GIF a ação toca inteira e volta à pose parada | todas as skills de jogador | D105 |
| O GIF segura o último quadro | canções, danças, conjuntos, `CR_ACIDDEMONSTRATION`, `CR_SLIMPITCHER` | D106 |
| Não há animação no GIF | `CR_AUTOGUARD`, `CR_REFLECTSHIELD`, `CR_DEFENDER`, `CR_SPEARQUICKEN`, `CR_SHRINK`, `BD_ADAPTATION` | `Use` `None` (D107) |
| O GIF mostra o cast e volta à pose parada, sem a ação de uso | `CR_DEVOTION`, `CR_PROVIDENCE` | `Use` `None` (D107) |
| O GIF segura o primeiro quadro | `BD_ENCORE`, `BA_FROSTJOKER`, `DC_SCREAM`, `BA_PANGVOICE` | fatia de um quadro (D107) |
| O GIF não tem pose de cast | `DC_WINKCHARM`, `BA_PANGVOICE` | `Cast` `None` (D107) |

As skills de 1ª classe e as classes ainda não conferidas não foram olhadas nesta passada; a pose entra na conferência de cada uma.

### 4.10 Inventário de caminhos do rustnarok: `RoRustSource`, `RoRustPathInventory`

Satisfaz FR-12 (apoia FR-10). Ferramenta de editor, offline.

```csharp
namespace Uninarok.RoImport.Core.Skills
{
    public readonly struct RoRustLiteral { public readonly string Raw, Value; public readonly int Line; public readonly bool IsFormatTemplate; }
    public static class RoRustSource { public static IReadOnlyList<RoRustLiteral> Literals(string text); }   // puro, nunca lança; sem comentários e sem itens #[cfg(test)]

    public enum RoRustPathKind : byte { Texture, Sprite }
    public sealed class RoRustPath { public RoRustPathKind Kind; public RoPath Path; public IReadOnlyList<string> Files; }   // Files relativos a src/fx, '/', ordem ordinal
    public sealed class RoRustPattern { public string Pattern; public IReadOnlyList<string> Files; }                          // Pattern = o texto do literal como está escrito
    public sealed class RoRustPathInventory
    {
        public static RoRustPathInventory Build(IEnumerable<(string File, string Text)> sources);
        public IReadOnlyList<RoRustPath> Paths; public IReadOnlyList<RoRustPattern> Patterns;
        public static bool IsPresent(RoRustPath path, IRoSource data);
        public string ToMarkdown(string revision, IRoSource data);                                                            // determinístico: sem data, ordem ordinal, '\n'
    }
}
namespace Uninarok.RoImport.Editor.Skills
{
    public static class RoRustPathInventoryTool { public static void Run(RoImportOptions options = null, string outputPath = null); }   // menu Tools/Ragnarok/Skills/Update Rustnarok Path Inventory
}
```

- **Entrada:** todo `*.rs` sob a pasta de `EffectsTxtPath` (§4.6), recursivo; revisão por `RoEffectsTxtRevision.Read` (§4.8). Nenhuma configuração nova.
- **Literais** (`RoRustSource`, um leitor léxico mínimo, não um parser de Rust): reconhece comentários de linha e de bloco (aninhados), strings com escapes, strings cruas `r"…"`/`r#"…"#`, char e lifetime, e a profundidade de `()[]{}`. Depois de um `#[cfg(test)]`, descarta o item seguinte inteiro: até o `;` em profundidade zero, ou até o `}` que fecha o primeiro `{` do item (cobre `mod tests`, constantes e funções soltas). É isso que tira `a.bmp`. `IsFormatTemplate` = primeiro argumento de `format!` com `{`.
- **Caminho fixo** (fora de modelo `format!`), sobre o valor sem escapes:
  1. termina em `.tga`, `.bmp`, `.png`, `.jpg`, `.spr` ou `.act` (sem diferenciar maiúsculas) **e tem nome antes da extensão** (uma extensão solta é fragmento);
  2. ou começa com `data\sprite\`, sem extensão e sem terminar em `\` (sprite).
  Todo o resto é fragmento e fica de fora (prefixos terminados em `\`, nomes sem extensão como `lullaby\melody_a` ou os de `aura_look`, wav, str, rsm).
- **Forma canônica** (`RoPath`, que já ignora caixa, barra e forma Unicode): `data\…` como está; um caminho de imagem relativo que começa com `effect\` vai para `texture/…`; os demais nomes de imagem vão para `texture/effect/…` (a raiz da busca da SPEC-0012, onde os carregadores da fonte os procuram). Sprite: sem extensão (`.spr` e `.act` do mesmo nome são uma entrada). A deduplicação é pela forma canônica.
- **Presença** (a mesma busca da SPEC-0012, só existência por `IRoSource.TryGetFile`, sem abrir arquivo do RO): textura = o arquivo daquele caminho, como `RoEffectTextureLookup` para nomes com extensão; sprite = `.act` **e** `.spr`, como `RoEffectDataCheck`.
- **Caminhos montados:** todo modelo `format!` que começa com `data\texture\` ou `data\sprite\`, ou termina numa das extensões acima, entra na seção à parte, como escrito, com os arquivos de origem. Nenhum valor é substituído nem adivinhado (os nomes passados a ele, como os de `weather.rs`, não são compostos). Modelos de `data\model\` e `.str` ficam de fora.
- **Saída** `docs/specs/0014-skill-data/rustnarok-paths.md`: cabeçalho (arquivo gerado, comando, origem rustnarok-client MIT / Apache-2.0, commit completo, contagens), tabela `Caminho | Presente (sim/não) | Origem`, tabela `Padrão | Origem`. Sem ids de efeito e sem números de linha. Só escreve quando o conteúdo muda. Não cria nem altera asset.
- **Erros:** sem a cópia local, ou sem a raiz de dados de trabalho (marcaria tudo como ausente), um `LogWarning` e nada muda. Um `.rs` ilegível aborta com o nome do arquivo, sem escrever um inventário parcial.
- **Dev-only:** assembly só de editor (D10), ausente de qualquer build; linha em `docs/devtools-commands.md` §3 no mesmo commit.

### 4.11 Lista de conferência visual: `RoSkillVisualCheck`

Satisfaz o critério "Conferência visual" do spec §5 (apoia FR-10, FR-11; usa FR-2, FR-5).

```csharp
namespace Uninarok.RoImport.Core.Skills
{
    public sealed class RoVisualCheckRow { public int Id; public string IdName, NameEnUs, NamePtBr, Job, Effects, Result, Note; }
    public sealed class RoVisualCheckFile { public bool Ok; public string Text; public IReadOnlyList<string> NotApproved, Problems; }
    public static class RoSkillVisualCheck
    {
        public static IReadOnlyList<RoVisualCheckRow> Rows(RoSkillDataResult data, RoSkillDb server);     // puro
        public static RoVisualCheckFile Merge(IReadOnlyList<RoVisualCheckRow> rows, string existingText);  // puro; existingText null = primeira vez
    }
}
namespace Uninarok.RoImport.Editor.Skills
{
    public static class RoSkillVisualCheckTool { public static void Run(RoImportOptions options = null, string path = null); }   // menu Tools/Ragnarok/Skills/Update Visual Check List
}
```

- **Quais skills:** a união das listas dos jobs cobertos (tabela de jobs, FR-2), cada skill uma vez, filtrada por **ativa**. As `NPC_*` não entram (o §5 diz "dos jobs cobertos").
- **Ativa** (D25): o bloco `SkillType` do `skill_db.conf` tem `Enemy`, `Place`, `Self` ou `Friend` verdadeiro; sem o bloco, ou só `Passive`, é passiva (a própria documentação do db dá `Passive` como padrão). `RoServerSkill` ganha `bool Active` como último parâmetro opcional do construtor, lido como o bloco `SkillInfo`. Uma skill coberta que não está no db é incluída e citada no console (não some em silêncio). Ver o problema de redação do spec §6 no §9.
- **Formato** (`docs/specs/0014-skill-data/visual-check.md`): cabeçalho com instruções, valores aceitos e contagens por resultado; uma tabela `Id | IdName | Nome (en-US) | Nome (pt-BR) | Job | Efeitos | Resultado | Observação`, ordenada pelo primeiro job coberto que lista a skill (ordem de `covered-jobs/`) e depois por id. `Efeitos` = ids por papel (`Caster 15; Hit 0, 1`) ou `sem efeito`, mais `PorGolpe <id>` quando a regra por golpe (`PerBlowRule`) não anula a skill, para apontar o id reprovado sem esquecer o que toca por golpe. O `PorGolpe` só toca se a skill causar dano; o cabeçalho do arquivo diz isso. O pt-BR ajuda a achar a página no browiki; nenhum link é inventado. Os GIFs da conferência ficam na cópia local `docs/specs/0014-skill-data/gifs/<IdName>.gif` (origem em `gifs/index.csv`), consultada no lugar do site.
- **Resultados:** `não conferida` (inicial), `aprovada`, `reprovada`, `sem GIF`, `fora do escopo`. `Observação` diz o que difere ou o motivo (e, com parte do visual fora do escopo, qual parte). `reprovada` ou `fora do escopo` sem observação é listado.
- **Preservação** (`Merge`): a chave é o id; `Resultado` e `Observação` são copiados como escritos e as demais colunas são refeitas. Linha anotada cuja skill saiu do conjunto vai para a seção "Fora da lista atual" (e volta se a skill voltar). Linha de tabela malformada, id repetido ou resultado desconhecido: `Ok` falso, as linhas são citadas no console e **o arquivo não é escrito**, para nunca perder anotação. `|` dentro da observação se escreve `\|`. Mesma entrada → mesmo texto.
- **Fechamento:** o comando imprime as contagens e cada skill não `aprovada` com seu resultado e observação (`NotApproved`). O fechamento da spec roda o comando; havendo qualquer não aprovada, **para e pergunta ao owner** com essa lista. Registrar no BACKLOG não as aceita. Nenhum teste da suíte falha por causa de resultados pendentes (D26).
- **Erros:** sem o db do servidor não há como saber o que é ativa: um `LogWarning` e nada muda.
- **Reprovação:** corrigida por id (§4.4, §4.9), reimportada e conferida de novo; o owner muda o `Resultado`.
- **Dev-only:** assembly só de editor (D10); linha em `docs/devtools-commands.md` §3 no mesmo commit.

## 5. Threading e ciclo de vida

Satisfaz FR-1, FR-9 (e FR-10, FR-11).

- Importação, listagem e viewer: thread principal do editor, síncronos; um build completo são alguns arquivos pequenos (sem lote, sem ledger, sem barra de progresso; a exceção da revisão de 2026-12-07 é o ledger `effectrow` dos assets de linha, D2).
- Revisão 2026-12-07 (FR-11): o passo 2b continua síncrono na thread principal; com algumas centenas de assets de linha, roda numa `RoImport.Session` com `LockReloadAssemblies` e salva ledger e assets no fim (sem lotes de 200: são poucos). Os procedurais portados (FR-10) seguem as regras de thread e alocação do PLAN-0012 §4.14 e §5.
- FR-12 e spec §5: os dois comandos (§4.10, §4.11) são síncronos na thread principal do editor, sem sessão de importação e sem ledger.
- Runtime: `SkillDatabase.LoadAsync` termina na thread principal; as consultas são leituras de dados construídos em `Create` e não guardam estado estático.

## 6. Plano de testes

Satisfaz FR-1 a FR-9 (e FR-10, FR-11 na tabela da revisão). EditMode NUnit. `NeedsData` = os arquivos reais do client, o db do servidor e os CSVs commitados (`[Category("NeedsData")]`). **Teste primeiro:** leitores de CSV, tabela de mensagens, leitor do db do servidor, regras do builder, fachada. Decisão do dono (2026-12-03): as tasks fundem implementação e testes num commit só (sem `[Ignore]` pendente); a T1.2/T1.3 e a T2.1/T2.2 já saíram test-first.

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

**Revisão 2026-12-07 (FR-10, FR-11).** `NeedsRefs` = precisa da cópia local `Tools/refs/rustnarok-client` (fora do git; `[Category("NeedsRefs")]`, como no PLAN-0012).

| Classe de teste | FR | Verificações | Dados |
|---|---|---|---|
| `RoEffectsTxtTests` | 11 | texto sintético: cada tipo de linha cai na sua tabela; `-1` sem ref; `hit`/`caster`/`unit` repetidos → a última vence e vai para `Repeated`; `struck` repetido acumula; `%d` com sorteio → `RandomFrom/To`; `once`/`hold`/pasta de textura lidos; tipo desconhecido → `UnsupportedCounts`; linha malformada → `Problems` com o número, nunca lança; `part`/`ring`/`spr`/`quake` delegados ao `RoEffectRowParser` com `Index` por (id, tipo) | — |
| `RoEffectsTxtRevisionTests` | 11 | pasta temporária com `.git/HEAD` → ref → `refs/heads/x`; com `packed-refs`; HEAD destacado; arquivo `REVISION`; nada → `unknown` | — |
| `RoHerculesUnitTypesTests` | 11 | enum sintético: valor explícito decimal e hex, incremento implícito, comentários, colisão com dois nomes | — |
| `RoHerculesUnitTypesReferenceTests` | 11 | o `skill.h` real: 126 `UNT_SAFETYWALL`, 127 `UNT_FIREWALL`, 128 `UNT_WARP_WAITING`, 129 `UNT_WARP_ACTIVE`, 261 `UNT_FIRE_RAIN`, colisão em 193 | NeedsData |
| `RoSkillDataBuilderImportTests` | 4, 5, 8, 10, 11 | `RoEffectsTxt` sintético: partes `Str` (variante `RandomFrom`, `length` × 16), `Part`/`Ring`/`Spr`/`Shake` com `KeyFor`, `Duplicates` 1 e `DelayMs` 0, `wav` atraso 0 na primeira parte e atraso > 0 como `Sound`; tabela de relações do §4.8 papel por papel, fallback de `skill`, `cast 12` sem ref, `caster` como exceção do padrão por golpe; autorado vence por id de efeito, por (skill, papel), `none` pela skill, `unit` por tipo, e cada divergência listada uma vez; origem `Imported` e `ToCheck`; `imported` null → `HasImported` falso; seção de famílias: pendente, registrada sem entrada, sem fonte | — |
| `RoEffectRowWriterTests` | 11 | raízes temporárias e fonte sintética: um asset por linha no caminho do PLAN-0012 §3; segunda execução 0 escritos; linha removida da fonte → asset órfão removido pelo ledger; `NOTICE-rustnarok.txt` escrito; `write=false` não escreve nada | — |
| `SkillDataImportTests` (estendido) | 11 | sem a cópia local: aviso `SourceMissing`, nenhum asset de linha tocado, `EffectTable.asset` e `SkillEffects.asset` iguais byte a byte; duas execuções com a fonte não mudam nenhum asset | — e NeedsRefs |
| `EffectsTxtReferenceTests` | 10, 11 | o arquivo real com os CSVs commitados: contagens por tipo registradas na listagem; Fire Wall 25, Storm Gust 89, Meteor Storm 92 (com `Shake`), Magnus 113, Jupitel 93 e 94, hit 1 e warp portal 317 têm entradas `Imported`, sem linha autorada, cujas chaves existem no índice depois do passo 2b; **id 15:** a entrada é exatamente uma parte `Procedural` com a chave `soul_strike.proc` e o wav `effect/ef_soulstrike`, nenhuma chave `_imported/15/`, a divergência listada, e os assets `_imported/15/` gerados; refs finais do conjunto Mage (Napalm Beat, Soul Strike, Cold Bolt, Frost Diver, Fire Ball, Fire Bolt): 15, 24 e 27 só em `ToTarget`, sem ref `Caster` e sem `BeforeHit` importado, 26 e 31 só em `Target`; Jupitel com o 93 só em `ToTarget` e o 94 só em `Hit`; 0 tipos ou parâmetros não listados. Pré-requisito de dados: as linhas autoradas de 25, 89, 92 e 113 já removidas e a do 15 já criada | NeedsRefs, NeedsData |
| `RoSkillDataBuilderImportTests` (som e precedência) | 4, 11 | id autorado e importado: só as partes autoradas, nenhum som importado; linha `Sound` autorada com `Asset` vazio não é listada como sem caminho; o cue do wav autorado resolve com o centro falso; "autorado sem som" listado; `families/` pendente em id com entrada importada | — |
| `RoSkillDataBuilderImportTests` (papéis) | 5, 11 | papel com `Effect` none anula só aquele papel importado (também refs repetidas da fonte) e mantém os outros; só papéis none e nada importado → `NoEffect`; none e efeito no mesmo papel → vale o efeito, listado; `beforeHitEffectId` e `hitEffectId` não entram quando há linha `hit` (inclusive `-1`) e entram quando não há; `effectId` não entra em `Target` quando há linha `struck`, `used` ou `ground` (também só `caster`) e entra quando não há nenhuma; mesmo efeito em dois papéis listado | — |
| `RoRustSourceTests` | 12 | texto Rust sintético: literal em comentário ignorado; string crua; chave dentro de string ou char não confunde a profundidade; `#[cfg(test)]` em `mod`, em `const` com `;` dentro de colchetes e em `fn` descarta só o item; modelo de `format!` marcado | — |
| `RoRustPathInventoryTests` | 12 | fontes sintéticas e `IRoSource` falso: extensão solta, prefixo e nome sem extensão fora; as três formas de caminho dão uma entrada só com as duas origens; sprite exige `.act` e `.spr`; modelos na seção à parte como escritos; duas gerações dão o mesmo texto; nenhum número de efeito na saída | — |
| `RoRustPathInventoryReferenceTests` | 12 | a cópia real: contém `ring_blue.tga`, as seis `불화살*.tga` e `thunder_center.bmp`/`thunder_ball_a..f.bmp`, cada uma com origem e presença; `a.bmp` ausente; a seção de padrões não está vazia; mostra a revisão; sem a pasta, aviso e nenhum arquivo escrito | NeedsRefs, NeedsData |
| `RoSkillDbTests` (estendido) | §5 | `SkillType` com `Enemy`/`Place`/`Self`/`Friend` → ativa; sem bloco ou só `Passive` → passiva | — |
| `RoSkillVisualCheckTests` | §5 | dados sintéticos: só ativas dos jobs cobertos, uma vez cada; sem `NPC_*`; regerar mantém `Resultado` e `Observação` e atualiza as outras colunas; skill que sai vai para "Fora da lista atual" e volta; linha malformada, id repetido ou resultado desconhecido → `Ok` falso; `NotApproved` traz tudo que não é `aprovada` | — |
| `EffectProcedureTests` (estendido, `Uninarok.Effects.Tests`) | 10 | um caso por família portada por esta spec (`burst`, variantes de aura do `rising_bands`, `performer_cones`, `spike_line`, e cada família seguinte): contagem de quads e lotes por tick, forma fechada igual à simulação por tick da referência reescrita no teste, `Write` duas vezes igual, sem alocação | — |
| `ProcedureAssetTests` (estendido) | 10 | toda entrada `.proc` desta spec: família registrada, `Params` do tipo, texturas presentes, `Doubtful` preenchido | NeedsData |
| `SkillDataReferenceTests` (estendido) | 10 | a listagem mostra 0 ids sem entrada para o conjunto Mage do FR-10 e, para os demais, cada um com sua família ou "sem fonte" | NeedsData, NeedsRefs |

**Test-first** (revisão): `RoEffectsTxt.Parse`, `RoHerculesUnitTypes`, `RoEffectsTxtRevision`, as regras de importação do builder, `RoRustSource`, `RoRustPathInventory`, `RoSkillVisualCheck.Merge`, e cada família de procedural (o teste da família antes da classe, como no PLAN-0012).

**Manual (dono):** no jogo, com o Mage (Napalm Beat, Soul Strike, Cold Bolt, Frost Diver, Fire Ball, Fire Bolt): aura no cast e efeito no conjurador, alvo ou célula, sem placeholder e sem "is not in the effect table" no log (FR-10); o conjunto de verificação no preview da SPEC-0012 (pastas `_imported/<id>/` e entradas `.proc`); a conferência de cada linha de `visual-check.md` contra os GIFs da cópia local `gifs/<IdName>.gif` (§4.11; depende da SPEC-0015).

## 7. Migração e compatibilidade

- Só adições. `RoLubEncoding` ganha `Cp1252` (chamadores existentes inalterados); `RoImportSettings` ganha `SkillDbPath`; `RoImportOptions` ganha a sobrescrita `SkillDbPath`; `Uninarok.RoImport.Core`/`.Editor` ganham as referências do §3; `RoArchitectureTests` recebe o novo assembly. O código das SPEC-0012 e SPEC-0013 é usado como está.
- Os lotes de autoria adicionam entradas autoradas da SPEC-0012 em `Assets/Data/Effects/Authored/texture/effect/_authored/` com o construtor de efeitos autorados da SPEC-0012 (PLAN-0012 §4.7, como as do warp portal); dados, não código. O lote `success` adiciona as de que seu conjunto precisa; qualquer outro asset de parte ausente é listado (FR-8).
- **Revisão 2026-12-07 (FR-10, FR-11):**
  - `DataSource` e `EffectPartKind` crescem só no fim: os seis assets existentes leem igual; o `SkillDataTypesTests` e o `RoSkillCsv` (que aceita os nomes de `EffectPartKind` na coluna `Kind`) não mudam de comportamento, e os novos nomes passam a ser aceitos.
  - `RoSkillDataBuilder.Build` ganha parâmetros opcionais no fim; `RoSkillDataResult` ganha `HasImported` (padrão verdadeiro quando `imported` não é null). Chamadores existentes compilam sem mudança.
  - **Impacto na SPEC-0015 (código implementado):** `SkillMoments.StartCopy` (`Assets/Scripts/World/Skills/SkillMoments.cs`) chama `_effects.Start(p.Part.Asset, …)` para toda parte; uma parte `Sound` (Asset vazio) precisa só tocar o som, sem iniciar efeito, senão o player da SPEC-0012 toca o placeholder. As partes `Part`/`Ring`/`Spr`/`Shake` são tocadas por chave como as outras (`SkillEffectPlayer`), mas o contexto de duas pontas e golpes (PLAN-0012 §4.16) é da SPEC-0015 FR-16. Nenhuma dessas mudanças é feita aqui; ficam para o plano da SPEC-0015.
  - `RoImportSettings.EffectsTxtPath`, `RoImportOptions.EffectsTxtPath` e `HerculesSkillHPath` são acréscimos. O ledger `effectrow.json` é novo; os assets `_imported/` são novos (não há saída anterior).
  - Os CSVs autorados existentes não mudam por esta revisão de plano; as tarefas de dados (troca de 16, 312, 320 por `.proc`, e a retirada das linhas superadas por decisão do dono) editam linhas próprias.
  - `docs/devtools-commands.md`: o importador e a listagem já estão listados; o FR-12 e o spec §5 acrescentam duas linhas (§4.10, §4.11).
- **Revisão FR-11, FR-12 e spec §5 (código já implementado que muda):** `RoSkillDataBuilder.MakePart` (parte `Sound` sem caminho); `RoServerSkill`/`RoSkillDb` (`Active`, parâmetro opcional no fim; as flags não mudam); `RoSkillDataMenu` (dois menus). Os assets de runtime não mudam de formato. `soul_strike.proc` (SPEC-0012) é usado como está.
  - `RoSkillDataBuilder` (skill-para-efeito): hoje um papel com `Effect` none marca a skill inteira como sem efeito, e ao lado de outros efeitos é listado como problema; passa a valer por papel (D28). O CSV já aceita a notação, nenhum CSV commitado a usa, e o caso existente `SkillEffects_NoneIsAnExplicitNoEffect_AndNoneBesideRefsIsListed` continua válido.
  - Dados: as linhas de `skill-effects/mage.csv` do §4.9. Até as tarefas do FR-16 da SPEC-0015, o player atual move todo `ToTarget` por um carrier, e o trajeto desses efeitos não é o final.

## 8. Decisões

| # | Decisão | Rejeitado |
|---|---|---|
| D1 | Dados autorados como CSVs pequenos (uma pasta por tabela, um arquivo por lote) em `Assets/Editor/RoImport/Skills/Data/`; os dados de runtime são seis assets gerados, reconstruídos a cada importação | ScriptableObjects editados no inspector (diffs YAML, difíceis de autorar em lotes, a decodificação teria de escrever neles); JSON (verboso para ~1.500 linhas planas); um asset único mesclado e editável (nova decodificação e edições colidem) |
| D2 (revisada 2026-12-07) | Sem ledger para os seis assets: o build é determinístico e o writer pula assets idênticos. **Revisão (FR-11):** os assets de linha `_imported/` (centenas, em `Art/Imported`, a área que o PLAN-0002 só deixa tocar com ledger) ganham o ledger `effectrow`, que também remove os órfãos quando uma linha some da fonte | Um ledger por entrada (uma dúzia de arquivos pequenos; o build inteiro é rápido); para os assets de linha, sem ledger (um asset de linha removida da fonte ficaria para sempre e o PLAN-0012 §3 atribui o ledger a esta spec) |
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
| D33 (owner, 2026-12-09) | Efeitos compostos de partes elementares em código viram uma família `layered_parts` com a lista de partes nos parâmetros; id só com som conta como sem desenho | Uma família por id (seis códigos quase iguais); aproximar com quad e cylinder (foi o que reprovou o 17) |
| D34 (owner, 2026-12-09) | `used … target` importa como `Success`; o `effectId` sem `struck`/`used`/`ground` vai para `Target` e `Success` (um toca com dano, o outro sem; nunca os dois no mesmo pacote) | Autorar `Success` skill por skill (o problema volta a cada classe); o cliente tocar `Target` no pacote sem dano (Provocar e Petrificar tocariam em dobro) |

**Revisão 2026-12-07 (revisão da spec: FR-10 reescrito para porte por família, FR-11 novo, conjunto de verificação no §5).** Seções editadas: cabeçalho, §1, §2, §3, §4.1, §4.4, §4.5, §4.6, §4.8 (nova), §4.9 (nova), §5, §6, §7, D2, §9, §10. Aprovado pelo owner em 2026-12-07 com: Bragi pelo cone no executante (843), Frost Diver no conjunto, linhas autoradas de 25, 89, 92 e 113 removidas, aura de cast por elemento mantida. O visual de status das músicas (877) vai para o BACKLOG.

| # | Decisão | Rejeitado |
|---|---|---|
| D14 | `DataSource.Imported` e os tipos de parte `Part`, `Ring`, `Spr`, `Shake`, `Sound` acrescentados no fim dos enums; a linha e a revisão da fonte ficam no `RoSkillProvenance` (viewer), não nos assets | Marcar importadas como `Lead` (FR-11 pede a origem por linha; não separaria o que é revisão do dono do que é gerado); guardar a linha do `effects.txt` no asset de runtime (só o editor a usa) |
| D15 | Precedência em três camadas (decodificado < importado < autorado), chave por id de efeito no FR-4 e por (skill, papel) no FR-5; `none` autorado vale pela skill; aceitar o importado é apagar a linha autorada | Mesclar partes autoradas e importadas do mesmo id (cada id viraria uma mistura sem dono; tempo dobrado entre linhas de lugares diferentes); importado vence (apagaria em silêncio o trabalho dos lotes da Fase 7, contra o FR-11) |
| D16 | Sem a cópia local, nenhum asset de linha é tocado e `EffectTable`/`SkillEffects` não são reescritos; os outros quatro assets seguem normais | Um instantâneo commitado das linhas lidas (seria commitar o conteúdo do arquivo-fonte, que o FR-11 manda deixar fora do git); reconstruir as duas tabelas sem o importado (apagaria o que já foi gerado, contra o FR-11) |
| D17 | `str`/`wav` com `%d` e sorteio usam a variante `RandomFrom` e o sorteio é listado como não suportado | Um campo de variantes em `EffectPart` (mudaria o contrato que a SPEC-0015 consome; a escolha por toque é comportamento dela); uma parte por variante (tocaria todas juntas) |
| D18 | `wav` com atraso 0 vai para a primeira parte livre do id; os demais viram partes `Sound` | Guardar todo som como parte `Sound` (dobraria as partes e desalinharia os cues já autorados); descartar os sons com atraso (o FR-4 guarda o atraso do som) |
| D19 | Repetições da fonte seguem o loader do rustnarok: `hit`, `caster`, `unit` → a última; `cast`, `struck`, `used`, `ground`, `skill` acumulam; tudo listado | Primeira vence (divergiria da referência que o dono vê rodando); recusar repetidos (perderia o Jupitel, `struck 84 caster 93` duas vezes) |
| D20 | O código das famílias portadas fica em `Uninarok.Effects`, no contrato do PLAN-0012 §4.14, em tarefas desta spec, uma por família; estender os parâmetros de uma família existente (`RisingBandsParams`) é só acréscimo e revisa o PLAN-0012 no mesmo commit | Um assembly de procedurais desta spec (o `EffectProcedures` e o `AuthoredPart` são da SPEC-0012; duplicaria o registro); uma família por skill (proibido pelo FR-10) |
| D21 | Tipos de unidade conferidos contra o enum do `skill.h` do Hercules só na listagem; a chave é o número do pacote | Filtrar tipos sem `UNT_` no Hercules (perderia dados inofensivos); traduzir números rathena → Hercules por nome (os nomes divergem entre os servidores, por exemplo 128/129; o número é o que o client entende, e onde o Hercules não o tem a listagem mostra) |

**Revisão 2026-12-07, segunda (revisão da spec: FR-11 e FR-10 alterados, FR-12 novo, conferência visual no §5, referência cruzada no §6).** O que mudou: a precedência por id de efeito passa a incluir o som e o id 15 sai da importação; ids reprovados viram procedural; há um inventário gerado e uma lista de conferência. Seções editadas: cabeçalho, §1, §2, §3, §4.4, §4.5, §4.8, §4.9, §4.10 (nova), §4.11 (nova), §5, §6, §7, §8, §9, §10.

| # | Decisão | Rejeitado |
|---|---|---|
| D22 | Os assets de linha continuam gerados para ids com linha autorada (o 15 incluído); a precedência é só da tabela | Pular esses ids no writer (ele passaria a depender dos CSVs; autorar ou apagar uma linha criaria e removeria assets; o preview deixaria de mostrar a versão antiga ao lado da autorada) |
| D23 | O inventário é código C# de editor, com um leitor léxico mínimo de Rust, reusando `RoPath`, `IRoSource` e `RoEffectsTxtRevision` | Script Python ou PowerShell (dependência de ambiente nova e a busca da SPEC-0012 reimplementada); um parser de Rust (`syn`: toolchain e biblioteca novas); regex linha a linha (não descarta os itens de teste com segurança) |
| D24 | Nomes soltos que alimentam um `format!` não são compostos; o inventário mostra o modelo como escrito | Interpretar os carregadores (`load`, `sprite`, `effect_sprite`) para montar caminhos (adivinha valores, contra o FR-12) |
| D25 | "Ativa" vem do `SkillType` do `skill_db.conf`, que o importador já lê | `SpAmount` das listas de info do client (há ativas sem custo de SP e não é um tipo); lista escrita à mão (envelhece e erra); tipo enviado em tempo de execução (só as skills aprendidas por um personagem) |
| D26 | A lista de conferência é um Markdown que o owner edita, mesclado por id; o fechamento é um passo de processo com a lista impressa | CSV (pior de ler e revisar no diff); marcar no Skill Data Viewer (mais UI para o mesmo dado); teste que falha com pendências (a suíte ficaria vermelha durante toda a conferência) |
| D27 | Um id reprovado é corrigido só por linhas autoradas daquele id | Lista de ids ignorados no importador, ou preferência por tipo de linha (código ou regra paralela ao D15; o FR-11 manda decidir por id e só por dados) |
| D28 (owner, 2026-12-07) | Efeitos que viajam do conjurador ao alvo vão em `ToTarget`; `Effect` = `none` por papel anula o importado daquele papel. Revisa o D15, em que só o `none` da skill inteira anulava | Mudar as pontas do papel `Caster` no PLAN-0015 (o `Caster` é usado por efeitos no próprio conjurador e por drenos); o importador traduzir `struck … caster` para `ToTarget` (a lista de efeitos de viagem está no código do rustnarok, não no `effects.txt`) |
| D29 (owner, 2026-12-07) | `beforeHitEffectId` só é importado quando a skill não tem linha `hit`, como o `hitEffectId` e como o rustnarok | Importar sempre (o objeto tocaria duas vezes, em `Caster`/`Target` e em `BeforeHit`) |
| D30 (owner, 2026-12-07) | `effectId` só vai para `Target` quando a skill não tem linha `struck`, `used` nem `ground`, como o rustnarok (`events.rs` só lê o `effectId` no dano sem `struck`, no uso sem `used` e na skill de chão sem `ground`). Ajusta o D28: a Jupitel não precisa de `Target` none | Importar sempre que `Target` estiver livre e anular skill a skill com `Target` none (o efeito tocaria duas vezes onde ninguém anulasse) |
| D31 (owner, 2026-12-07) | A linha autorada `WZ_JUPITEL,BeforeHit,,94` é apagada; o 94 toca só pelo `Hit` importado | Manter a autorada (o 94 tocaria em `BeforeHit` e em `Hit`); `Hit` autorado repetindo o importado |
| D32 (owner, 2026-12-07) | Por ora o segundo efeito de uma linha `hit` toca em todos os golpes (no rustnarok, só no primeiro); se ficar ruim na conferência visual (§4.11), corrige-se depois | Pedir à SPEC-0015 um efeito só no primeiro golpe e mudar `SkillEffectRef` agora |

**Revisão 2026-12-09 (conferência visual de aprendiz e espadachim: FR-10 e §5).** Seções editadas: §4.9, §4.11, §8 (D33).

**Revisão 2026-12-10 (pendentes das primeiras classes: FR-4, FR-5, FR-10).** Seções editadas: §4.9, §8 (D35 a D42), §10.

| # | Decisão | Rejeitado |
|---|---|---|
| D35 (owner, 2026-12-10) | Onde o GIF e o rustnarok divergem, vale o GIF. Impacto Explosivo perde o golpe 49 (`Hit` none); o 17 no conjurador fica | Manter o 49 como a referência (o GIF mostra o alvo limpo) |
| D36 | Tempestade de Raios: `Target` none autorado; o papel `Target` continua tocando em cada golpe | O `Target` vindo de `struck` tocar uma vez por pacote, como o rustnarok (`events.rs`): mudaria o Relâmpago, aprovado com um raio por golpe (passaria a um por pacote), e mais de 30 skills ainda não conferidas; Lanças de Fogo e de Gelo (usam golpes), Chutar Areia e Curar (um golpe) não mudariam |
| D37 | Rajada Congelante deixa de tocar o 51. **Emenda (2026-12-21, dono):** o 51 passa a só som, como a referência (o quad `ice.tga` é um bloco comentado no roBrowserLegacy e saía como retângulo opaco); Lanças de Gelo, Congelar e Nevasca ficam sem desenho no hit até a T23.5 trazer estilhaços e fumaça (D56) | O 51 continuar o quad: desenhava um retângulo opaco que a referência não desenha |
| D38 | O tipo sem desenho é dado (`unit,134,none`), e `GroundUnits` guarda o `none` | 0x86 fixo no código; tirar o marcador de todo tipo sem efeito (esconderia os tipos ainda sem linha, que o marcador mostra) |
| D39 | Parte "uma vez" por `Loop` = `once` e `EffectPart.Once`; o `once` importado segue listado | Coluna nova em todo `effects/*.csv`; importar o `once` (na fonte, só o 315 o usa numa unidade, e ele passa a ser autorado) |
| D40 | Efeito que o client só nomeia por texto recebe id autorado a partir de 100000 | Nome como chave (os papéis guardam número); um id livre do client (colidiria com um id futuro do `effectid.lub`) |
| D41 | As flechas da Chuva de Flechas são entradas da família `projectile`, estendida só por campos (pontos em volta da âncora, espera, ação por direção) | Família nova (mesmo comportamento: objeto que voa da outra ponta a um ponto); código por skill (o FR-10 proíbe) |
| D42 | Portal: a coluna é um cilindro autorado (tipo da SPEC-0012) e os anéis 0 e 3 reusam os assets importados | Subir o `alphaMax` dos assets `_imported` (gerados; a importação os reescreve); a coluna na família `rising_bands` (é um cilindro parado) |

**Revisão 2026-12-10, segunda (golpe padrão: FR-4, FR-10).** Seções editadas: §4.9, §8 (D43), §10.

| # | Decisão | Rejeitado |
|---|---|---|
| D43 | O golpe padrão (0) e o escuro (180) são entradas da família nova `hit_spark` da SPEC-0012 (PLAN-0012 D61, D62), com o anel indo do alvo para onde o alvo está virado (PLAN-0012 D63) | Só campos numa família existente: nenhuma desenha um anel em pé que anda num rumo, nem faíscas com rastro sorteadas em volta desse rumo (`layered_parts` sorteia de 0 a 360°, `fall_per_hit` tem anel deitado); ajustar o quad autorado (continua um quadrado); deixar o 180 sem linha (`NPC_DARKNESSATTACK` já o usa) |

**Revisão 2026-12-10, quarta (Cavaleiro, segunda: FR-4, FR-5).** Seções editadas: §8 (D50 a D53), §10; tarefas da Fase 20. O código do momento do `Struck` é da SPEC-0015 (PLAN-0015 D40).

**Revisão 2026-12-10, terceira (Cavaleiro: FR-2, FR-5, FR-7, FR-10).** Seções editadas: §4.9, §8 (D44 a D49), §10.

| # | Decisão | Rejeitado |
|---|---|---|
| D44 | Papel novo `FirstHit`: toca só no primeiro golpe de cada resultado de dano (Perfurar e Impacto de Tyr mostram um anel para 2 ou 3 golpes; Brandir Lança, um clarão). É o que a segunda coluna do `hit` do rustnarok faz ("the second only with the first hit"). A importação continua mapeando as duas colunas para `Hit` | Coluna nova em toda linha de `skill-effects/`; manter `Hit` (um anel por golpe; a Rajada de Flechas, aprovada, mostra um por golpe, então depende da skill); mapear agora a segunda coluna do `hit` para `FirstHit` (muda 23 linhas importadas, a maioria não conferida) |
| D45 | Papel novo `Interrupted` para o 131 do Contra-Ataque: o gatilho é o `0x01B9` que o Hercules manda só no contra-ataque (os outros cancelamentos exigem cast em curso) | `Release` no cancelamento (é o fim normal do cast, FR-10 da SPEC-0015); `Success` (o `0x09CB` chega 100 ms depois do uso, 500 ms antes do contra-ataque do GIF); papel no golpe do contra-ataque (chega como ataque normal, sem id de skill); código por skill no handler, como o roBrowserLegacy (o FR-10 proíbe) |
| D46 | As lanças da Lança Bumerangue são a entrada 80 da família `projectile`, só com campos existentes, no papel `ToTarget` (como a Fire Ball) | Id autorado (D40) para `ef_spear_projectile`: o rustnarok desenha as lanças no próprio 80; manter no papel `Hit` (as lanças sairiam com o número, não antes); família nova |
| D47 | Flag `NameOnUse` em `flags/` | Derivar de `HideCastBar` (só coincide hoje nas duas skills); lista de ids no código, como o rustnarok |
| D48 | Sai a linha autorada do 149; o STR vem da importação, sem som | Manter `_enemy_hit_normal1` (vem do roBrowserLegacy; o `effects.txt` o dá só ao 150) |
| D49 | O golpe 0 entra só nas skills cujo GIF o mostra; a regra geral de golpe por arma fica fora | `Hit 0` em toda skill de arma (a Lança Bumerangue não o mostra; o ataque básico também não toca, BACKLOG da SPEC-0011) |
| D50 | (revisão 2026-12-10, quarta, conferência do Cavaleiro, segunda) Papel novo `Struck` (golpe recebido) no fim do enum: toca no alvo quando o pacote de dano chega, uma vez por resultado, sem esperar o `attackMT`. É o `struck` do rustnarok (`events.rs`: `play_effect_hits(..., Instant::now(), ...)` no pacote). A Brandir Lança troca `FirstHit 70` por `Struck 70`: no GIF o 70 começa com o uso (o nosso, 570 ms depois, no número: o quadro +900 nosso era o +330 do GIF). A importação continua sem gerá-lo | Tocar todo `FirstHit` no pacote (o anel do Perfurar sai com o número no GIF); atrasar o 70 por dado (o `attackMT` varia) |
| D51 | Anel dourado do golpe: entrada autorada `100003` (id D40) da família `hit_spark`, cópia do 0 com `ring_yellow.tga` (textura do GRF; sobre o chão claro dá a chama dourada de miolo branco dos GIFs). `KN_PIERCE` `FirstHit 100003`, `KN_SPEARSTAB` `Hit 100003`. Fonte: GIFs (Perfurar quadros 24 a 28, Estocada 30 e 31); Golpe Fulminante, Mammonita e Impacto de Tyr mostram o anel azul-branco. Nenhuma referência dá a regra (o rustnarok usa sempre `ring_blue`; o roBrowserLegacy escolhe por arma só o som): a regra geral por arma (lança?) fica no BACKLOG | Pintar o anel do 0 (mudaria as aprovadas); regra por tipo de arma sem fonte |
| D52 | `KN_CHARGEATK` perde o `Hit 0`: o crescente dos quadros 24 a 28 é o rastro da espada antes do acerto; fica o `Hit 1` | Manter (o GIF não mostra o anel no acerto) |
| D53 | O 80 da Lança Bumerangue perde o `HitOnArrival` (no GIF o número sai com o uso, quadro 13, não depois da última lança) e sobe `RiseCells` 1,4 (0,7 u, meio do pilar, onde a lança aparece nos quadros 13 a 17) em vez de 3 (15 RO do rustnarok, acima da cabeça) | Manter a referência (o GIF a desmente); família nova para a lança que desce |
| D54 | `Target` que se repete por golpe se resolve por dado: `none`, com o efeito em `Ground` ou `FirstHit` | Fazer o `Target` tocar uma vez por pacote no código (as flechas das skills Bolt contam com um por golpe) |
| D55 | Efeitos de código do Bruxo entram nas famílias existentes: 74, 79 e 142 em `spike_line`; 62 em `layered_parts`; 117 em `projectile`; 138 em `rising_bands`. Só campos novos quando faltar | Famílias novas; STR ou quad aproximado |
| D56 | O 51 deixa de ser o quad de gelo (revê a D37, que só o tirou da Rajada Congelante) | Manter o quad e tirar o `Hit 51` das duas skills (o GIF mostra estilhaços) |
| D57 | A largura do marcador vem de uma linha `castarea` em `globals/` (chave = skill, `Effect` = largura em células = 2 × raio + 3, raio do nível 10 de `ground_areas.txt` do rustnarok); sem linha, a de hoje. O `SKILL_CAST` não traz o nível | Ler o `skill_db` do Hercules em tempo de execução; um valor por nível |
| D58 | Visual de estado fica fora: chamas do Sight, esfera da Explosão Protetora (601), gelo do estado Congelado (BACKLOG) | Tratar nesta fase |
| D59 | Modelo da armadilha: tabela nova `unit-models/` (`Unit,Model,Source,ToCheck,Note`), o builder guarda a referência ao prefab que o importador de modelos já gera, e a vista instancia com pool. Tipo com modelo não tem marcador. O modelo fica até a unidade sair; a animação do prefab fica no primeiro quadro e toca uma vez quando a armadilha dispara | Desenhar o RSM pelo `EffectKind.Model`; Addressables por caminho em tempo de execução |
| D60 | A troca de aparência (`UNIT_LOOK_CHANGE`) de uma unidade de skill muda o tipo no modelo; indo para 0x8C toca o efeito de `trap` (linha `globals/`, chave = tipo antigo) na célula; indo para outro tipo, toca o efeito do tipo novo. As armadilhas de dano perdem o `Hit` | Manter o `Hit` no alvo (as que não causam dano nunca tocariam) |
| D61 | Armadilhas e Ataque Aéreo não mostram aura nem estouro no cast (o rustnarok toca o 16 no cast; o GIF não) | Seguir o rustnarok (D35 manda o GIF) |
| D62 | 115, 99 e 119 entram em `layered_parts`; só campos novos quando faltar | Famílias novas |
| D63 | Mensagem da caixa e falcão vão para o BACKLOG (chat/interface e visual de opção) | Tratar nesta fase |
| D64 | Skill de chão toca o STR na célula (`Ground`), não em cada acerto: 83 no Santuário, 113 no Magnus | Manter no `Target` e limitar a repetição no código |
| D65 | Caixas 318 e 319 e o estouro 82 entram nas famílias existentes; campos novos só quando faltarem | Famílias novas; quad aproximado |
| D66 | O fator de velocidade dos STRs continua 1,25 | 1,0 para as skills do Sacerdote (testado: atrasa o Aspersio e o Lex Aeterna) |
| D67 | A aura de cast segue o elemento que o servidor manda, mesmo diferente do GIF (owner, 2026-12-10) | Fixar por skill a aura do GIF |
| D68 | Retardar Veneno mantém o 136, como a referência em código (owner, 2026-12-10) | Sem efeito, como no GIF |
| D69 | O desenho da Adrenalina é do efeito 98 e serve às duas skills | STR `ef_bs_adrenaline2`, citado sem id e não importado |
| D70 | O 128 ganha o anel; o som fica como está | Efeito novo fora da tabela |
| D71 | Linha autorada mantém o `Shake` importado do mesmo id (regra geral) | Autorar uma linha `Shake` por efeito |
| D72 | Sonic Blow: 143 no pacote (`Struck`), anel no 121 | Limitar no código a repetição por golpe |
| D73 | Névoa Tóxica: 124 na célula do uso; 171 só na unidade | Manter 171 nos dois |
| D74 | O 125 vira partes em família existente, para as duas skills que já o citam | STR substituto |
| D75 | Espinhos em `spike_line`, faca em `projectile` | Famílias novas |
| D76 | Nível -2 no pacote de dano quer dizer sem animação no alvo (comentário do Hercules em `skill.cpp`) | `perblow` ou exceção por skill: o mesmo nível vale para outras skills em área |
| D77 | Efeitos feitos em código pelo rustnarok viram partes em famílias existentes; se nenhuma servir, parar e perguntar | STR substituto |
| D78 | Crux Divinum: 245 no pacote (`Struck`), como o 143 (D72) | Limitar no código a repetição por golpe |
| D79 | Bumerangue: um voo só, saindo do conjurador | `Caster` e `Target` juntos (dois escudos) |
| D80 | Crux Magnum: a cruz uma vez, no conjurador; o 16 por golpe fica | Tirar também o 16 sem ver diferença no GIF, onde a luz o cobre |
| D81 | Medir a altura dos str antes de corrigir | Deslocar o 246 e o 251 à mão |
| D82 | Tinta de corpo é uma capacidade única, decidida com o owner | Imitar o clarão com um sprite por cima |
| D83 | Punhos Intensos usa a ação de ataque da arma; o GIF vale sobre a tabela, que não tem a skill | Fixar `Attack3` (erra com outra arma) |
| D84 | Efeitos de combo uma vez por pacote | Limitar no código a repetição por golpe |
| D85 | Partes em famílias existentes; sem família que sirva, parar e perguntar | STR substituto |
| D86 | O GIF vale sobre as alturas do rustnarok no 253 | Manter os 60 de altura |
| D87 | Investigar antes de dar dado ao 254 e ao 514 | Efeito substituto |
| D88 | Pose só muda depois de comparar no `UnitView` do client, não no palco de teste | Trocar já para `Attack` |
| D89 | Áreas do Sábio portadas do rustnarok para famílias existentes; sem família que sirva, parar e perguntar | STR substituto; família nova sem consultar o owner |
| D90 | Skill cujo papel `Casting` já é aura recebe `HideCastAura` (fica só a do `Casting`) | `Casting none` (a aura passaria a depender do elemento no servidor); lista de ids de aura no código do `SkillTimeline` |
| D91 | Portar 274, 275 e 276 do rustnarok para famílias existentes; sem família que sirva, parar e perguntar. O 227 fica sem desenho | STR substituto; portar o 227, que o GIF não mostra |
| D92 | O 602 usa a tinta de corpo do D82; o 604 é visual de estado, do BACKLOG | tocar o 604 no uso, sem o estado que o encerra |
| D93 | `RG_CLOSECONFINE` com `Attack` em `motions` | manter a pose `Skill` |
| D94 | Texto do Graffiti: proposta ao owner antes de código | desenhar um texto fixo ou uma textura no lugar |
| D95 | Pose e anel só mudam depois de comparar no client e, o anel, falar com o owner | ajustar o anel só para o Rapto |
| D96 | A aura de cast segue o `cast` do rustnarok por skill, só em dado (`HideCastAura` e `Casting`); 12 continua sendo a aura do elemento do servidor (D68) | Tabela de aura no código; cor da aura pelo GIF |
| D97 | Frascos arremessados em `projectile`; o 541 no papel *sucesso* | Fazer o *antes do golpe* tocar sem dano |
| D98 | 300, o resto do 220 e as nuvens 573 a 575 portados para famílias existentes; sem família que sirva, parar e perguntar | STR substituto |
| D99 | 500, o vermelho da Poção de Fúria e o piscar do 848 entram na tinta de corpo do D82 | Sprite colorido por cima |
| D100 | 840 em `performer_cones` e 843 nas duas skills que não o têm, só dado | Família nova |
| D101 | `Hit 0` em `BA_MUSICALSTRIKE` e `DC_THROWARROW` | Golpe padrão automático para toda skill com dano |
| D102 | 606, 607 e 848 portados do rustnarok para famílias existentes | STR substituto |
| D103 | O brilho depois dos cones é desenhado como no GIF, pela tinta de corpo do D82 (owner, 2026-12-11: seguir o GIF), com cor, instante e duração medidos nele | Imitar com um sprite; deixar sem brilho |
| D104 | Escala só muda depois de medir no palco ou comparar no `UnitView`; a animação segue o GIF (D105 a D107) | Ajustar o dado direto pela imagem |
| D105 | Depois do uso de uma skill, a ação toca até o fim. A pose seguinte (parada ou prontidão) varia por skill e é pesquisada uma a uma antes do código (owner, 2026-12-11: Heal, Increase AGI e Blessing voltam à parada; Kyrie Eleison, a confirmar, fica em prontidão). Muda o FR-4 da SPEC-0015, emendado junto com o código | Uma só pose para todas as skills (sempre prontidão, D11, ou sempre parada) |
| D106 | Coluna nova em `motions`: tempo que o último quadro fica; sem limite nas canções, danças e conjuntos (até andar ou outra ação), medido no GIF nos arremessos | Prender a pose ao estado da apresentação no servidor |
| D107 | Animação por skill é só dado em `motions` (`Cast`, `Use`, fatia), tirada do GIF; a tabela de referência serve de apoio | Pose padrão por job no código |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| O leitor de subconjunto de Lua encontra uma construção destes arquivos que ele rejeita (formatos do §1: slots `[0] =`, `{{SKID.X, n}}` aninhado, chamadas depois dos dados) | Testes do leitor em texto sintético com cada formato, depois `RoSkillLubMappingTests` nos arquivos reais; um arquivo rejeitado informa a linha |
| Muitas partes de efeito clássicas são quads ou cylinders sem entrada autorada da SPEC-0012 ainda | Cada lote constrói as entradas de que suas linhas precisam com o construtor de efeitos autorados da SPEC-0012; o resto é listado |
| Jobs expandidos fora da lista coberta (`JT_SUPERNOVICE2`, `JT_REBELLION`, `JT_KAGEROU`, `JT_OBORO`, `JT_DO_SUMMONER`) | Suas skills respondem `Missing` e são contadas; adicionar um job é uma linha de CSV mais um lote |
| Nomes de wav que o catálogo de sons não tem (wavs ausentes, divergências de nome como prefixos de pasta) | Os cues resolvem contra o que o `SoundCatalog` tiver; nomes não resolvidos são listados uma vez com sua contagem; uma reimportação depois que o catálogo muda os preenche |
| Linhas de lead erradas para as clássicas | Toda linha `ToCheck`, contagem impressa; revisão do dono no viewer e no jogo (SPEC-0015) |
| Volume de autoria (565 skills, aproximadamente 200–300 ids de efeito) | Lotes do §4.7, um arquivo cada, cada um fechado pela contagem da sua listagem |
| (FR-11) As 221 linhas `none` e as ~437 refs autoradas dos lotes da Fase 7 vencem a importação (D15) e escondem o que ela traz | A seção de divergências lista cada caso; a tarefa de dados remove as linhas dos ids do aceite do FR-11 (owner, 2026-12-07); as demais, por linha, quando o owner pedir |
| (FR-11) O `cast` do rustnarok diz que skills não listadas mostram 16 no cast, enquanto o nosso modelo aplica a aura por elemento a todo cast sem `HideCastAura` | Não importado como regra; listado; decisão do dono (pode pedir revisão da spec) |
| (FR-11) Sorteio `%d` de STR e wav reduzido à primeira variante (D17) | Listado por id; um pedido de sorteio por toque é comportamento da SPEC-0015 |
| (FR-11) A cópia local muda de revisão e reescreve muitos assets de uma vez | A revisão aparece na listagem e no `NOTICE`; o diff dos assets é revisado no commit; o ledger remove os órfãos |
| (FR-10) O visual de status das músicas (`status 72 877` no Bragi) precisa de efeitos por status, fora de escopo (SPEC-0015 §3) | BACKLOG |
| (FR-10) Uma família precisa de algo que o contrato do PLAN-0012 §4.14 não tem | Revisão do PLAN-0012 antes da tarefa (D20) |
| (FR-10) Partes `Sound` e partes de duas pontas dependem de mudanças na SPEC-0015 já implementada (§7) | Listadas como impacto; até lá uma parte `Sound` pode tocar o placeholder; a tarefa da SPEC-0015 é pré-requisito da verificação em jogo do FR-10 |
| (spec §5) A estimativa de "cerca de 200" skills ativas é baixa: dos 452 skills dos jobs cobertos, só 157 têm linha `none` hoje | A lista gerada dá o número real; o esforço de conferência é do owner |
| (FR-12) O leitor léxico de Rust não é um parser: um atributo como `#[cfg(any(test, …))]` ou um módulo de teste em arquivo separado passaria | Não há caso hoje; `RoRustPathInventoryReferenceTests` falha se `a.bmp` aparecer; o diff do inventário é revisado no commit |

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | 1, 2, 4.3, 4.6, 5, 6, D8, D11 |
| FR-2 | 1, 4.1, 4.2, 4.3, 4.4, 4.5, 4.7, 4.9, 6, D7, D9, D12, D47 |
| FR-3 | 4.1, 4.2, 4.4, 4.5, 4.7, 6, D6 |
| FR-4 | 4.1, 4.2, 4.4, 4.5, 4.7, 4.8, 4.9, 6, D4, D5, D14, D15, D17, D18, D39, D40, D43, D51, D53 |
| FR-5 | 4.1, 4.2, 4.3, 4.4, 4.5, 4.7, 4.8, 4.9, 6, 7, D7, D15, D19, D28 a D32, D35 a D38, D44, D45, D48, D49, D50 a D52 |
| FR-6 | 4.1, 4.2, 4.3, 4.4, 6, D8 |
| FR-7 | 4.1, 4.2, 4.4, 4.7, 4.9, 6, D45 |
| FR-8 | 2, 4.4, 4.5, 4.6, 4.8, 4.9, 6, D2, D3, D7, D15 |
| FR-9 | 3, 4.6, 5, 6, D10 |
| FR-10 | 1, 2, 3, 4.4, 4.5, 4.9, 4.10, 4.11, 5, 6, 7, 9, D20, D27, D35, D41, D42, D43, D46, D49 |
| FR-11 | 1, 2, 3, 4.1, 4.4, 4.5, 4.6, 4.8, 4.9, 5, 6, 7, 9, D2, D14 a D19, D21, D22, D27 a D32 |
| FR-12 | 1, 2, 3, 4.9, 4.10, 5, 6, 7, 9, D23, D24 |
| spec §5 (conferência visual) | 2, 3, 4.11, 5, 6, 7, 9, D25, D26 |
