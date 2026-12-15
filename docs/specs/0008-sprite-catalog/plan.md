# PLAN-0008: Catálogo de Sprites (unidades, equipamentos, itens, efeitos)

| | |
|---|---|
| **Implements** | [spec.md](spec.md) (SPEC-0008, aprovada em 2026-11-20) |
| **Status** | Implemented (2026-11-21; aprovada pelo dono em 2026-11-20) |
| **Audience** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define **como**. Os IDs de requisitos (`FR-n`) referem-se a `spec.md`. Onde cada tabela, pasta e padrão de arquivo fica vem de [sprite-catalog.md](sprite-catalog.md) (normativo para o seu tópico; atualizado no mesmo commit do código que o usa). A conversão de um sprite (sheets, animações, paletas, o jogador) é o [PLAN-0007](../0007-spr-act-pal-sprites/plan.md); as regras de importação compartilhadas (caminhos, origem, ledger, resultados, lote, menu) são o [PLAN-0002](../0002-ro-import-foundation/plan.md). Este plano acrescenta a camada acima deles: **ids e nomes → objetos de jogo → os sprites que a SPEC-0007 já converte**.

## 1. Restrições e premissas

- **Um pacote novo, nenhuma biblioteca de terceiros.** `com.unity.addressables` **4.2.0** é adicionado ao projeto (a versão mais recente do registro no Unity 6000.7.0b7, verificada em T0.1 em 2026-11-20; resolve e compila sem avisos; D13). Os arquivos lub são lidos via GRF (`Lub.Decompile()`, já presente em `GRF.dll`), que devolve código-fonte Lua em texto. Os dados desses arquivos são construtores de tabela Lua simples, então um pequeno leitor desse subconjunto (§4.1) faz parte deste plano.
- **Nada aqui converte pixels ou bytes de ACT.** Toda sheet, animação e paleta vem de `RoSpriteConverter.Convert(ctx, act, spr, options)` e `RoPaletteConverter` da SPEC-0007. Este plano decide *qual ACT é pareado com qual SPR* e *qual objeto de jogo é dono do resultado*.
- **Planejamento puro, escrita no editor.** Um planejador transforma tabelas e a lista de arquivos de origem em um **plano** (dados simples, sem tipos do Unity). A camada de editor executa o plano. Assim, as regras de busca (a parte difícil) são testadas com tabelas e listas de arquivos sintéticas, e a importação é testada com poucos arquivos reais.
- **Em tempo de execução só são necessários assets e Addressables.** As buscas que o jogo usa (id de classe, id de view, id de item, id de skill, id de emote, nome) resolvem a partir de assets que a importação grava, sem lub, GRF ou código de editor (§4.5). Toda referência dentro dos dados do catálogo é uma referência Addressables tipada (`AssetReferenceT<SpriteAnimation>`, `AssetReferenceSprite`, `AssetReferenceTexture2D`, §4.4), então carregar um índice ou uma entrada nunca carrega os sprites que ela nomeia. Layout de bundles, empacotamento e hospedagem remota ficam para a spec posterior de estratégia de carregamento; este plano apenas torna os dados endereçáveis (§4.6).
- **Decidido pelo dono (spec §7):** tabelas próprias pequenas para classe → corpo e id de view de escudo → nome (OQ-1); `Extra5`, `Extra6`, … para animações sem nome (OQ-2; a SPEC-0007 guarda números de animação, não nomes, então isso só fixa a redação do doc, §4.4); ordem de busca de arma e escudo **id de view → id de item → tipo base** (OQ-3); idioma da tabela de itens vindo de uma configuração do projeto, português por padrão (OQ-4, FR-12); a pasta de efeitos inteira por nome (OQ-5); arquivos soltos ignorados com um único aviso (OQ-6).
- Fatos usados (sprite-catalog.md): faixas de id das pastas de unidades (§3.1), padrões de arquivo por categoria (§3.1–§3.10), significados de `ClassNum` (§2.1), as 29 sheets de escudo distintas e 294 sheets de garment (o índice de conteúdo da SPEC-0007 as compartilha, então nada aqui desduplica pixels).
- A direção é `UninarokDirection` (SPEC-0007 plan §1); as ações são endereçadas como `(animation, direction)` por `SpriteAnimation.TryGetAction`.
- Contagens que dimensionam o trabalho (sprite-catalog.md §3): cerca de 95.000 arquivos de sprite, dos quais cerca de 81.000 são ACTs de garment. Tudo roda por categoria (FR-9), e a categoria de garment deve rodar por último, de propósito, e apenas uma vez.

## 2. Arquitetura

Satisfaz FR-1 a FR-12.

```
 System/*.lub, data/luafiles514/**/*.lub                          data/sprite/**, data/palette/**
        │  IRoSource (data) + IRoSource (System)                              │  IRoSource.Enumerate
        ▼                                                                      │
  RoLubReader (GRF adapter) ──► text ──► RoLuaReader (pure, Lua subset) ──► RoLuaValue     Core/Formats, Core/Catalog/Lua
        │                                                                      │
        ▼                                                                      │
  RoCatalogTables (jobs, names, view ids, items, emotes, skills, scales)      │          Core/Catalog/Tables
  + own tables (class-bodies.csv, shield-names.csv)                           │
        └──────────────────────────────┬───────────────────────────────────────┘
                                       ▼
        IRoCatalogPlanner × 12  (monsters, npcs, homunculi, bodies, heads, headgears,
                                 garments, weapons, shields, ground items, skill icons, effects)
                                       ▼
        RoCatalogPlan  = records and entries (key, file pairs, values, fingerprint) + gaps (warnings)   Core/Catalog/Plan
                                       ▼  (editor)
   RoCatalogImporter: plan → jobs → RoBatch ──► RoCatalogEntryConverter ──► ctx.Sprite(act, spr, …)   [SPEC-0007]
                                       │                                  ► RoPaletteConverter       [SPEC-0007]
                                       ▼
        entry assets (bodies, heads, equipment)  +  category index assets  +  Addressables groups (folder entries)
                                       ▼
   runtime (Uninarok.SpriteCatalog): SpriteCatalog.LoadAsync → TryGetUnit / TryFindBody / TryFindHead / TryFindEquipment /
                                     TryGetGroundItem / TryGetSkillIcon / TryGetEmote / TryGetEffect → Load...(handle)
```

Fluxo de dados de `RoImport.Catalog(SpriteCatalogCategory.Monsters)`:

1. **Tabelas.** Carrega apenas as tabelas de que as categorias escolhidas precisam (§4.2), uma vez por execução, memoizadas. Uma tabela que não pode ser lida é um único problema `CorruptFile`/`SourceMissing` e as categorias que dependem dela são puladas; as outras continuam.
2. **Plano.** Cada planejador escolhido enumera suas pastas de origem e as une com as tabelas. O plano lista todo registro a importar e toda lacuna (FR-10). O planejamento não converte nada e não grava nada.
3. **Jobs.** Um job `RoJobKind.CatalogEntry` por registro (caminho `catalog/<category>/<key>`). A ordem é determinística (`RoBatch.Order`). Progresso, cancelamento, checkpoint a cada 200 jobs, ledger e tratamento de erros são do `RoBatch` (PLAN-0002 §4.10).
4. **Job de registro.** Verifica o ledger do catálogo (fingerprint do registro planejado mais os hashes de ACT/SPR). Atual → `Skipped`. Caso contrário, pede à SPEC-0007 cada par ACT/SPR (sheets compartilhadas e puladas pelo ledger lá), grava o asset de entrada quando a categoria tem assets de entrada, registra o ledger.
5. **Índice e endereçamento.** Depois do lote, um segundo lote pequeno (um job por categoria, tipo `CatalogIndex`) monta o asset de índice da categoria a partir do plano e dos caminhos de saída dos registros convertidos. Antes dele, `RoCatalogAddressables.Ensure()` garante que os grupos e entradas de pasta da §4.6 existam. O índice só é reescrito quando seu conteúdo mudou.
6. **Relatório.** `RoCatalogReport`: por categoria, entradas, sheets distintas, ações armazenadas, avisos, tempo (FR-9).

## 3. Assemblies e layout de arquivos

Satisfaz FR-1 a FR-12.

| Path | Contents | Assembly |
|---|---|---|
| `Assets/Scripts/SpriteCatalog/Uninarok.SpriteCatalog.asmdef` | assembly de runtime, referencia `Uninarok.Sprites`, `Uninarok.Networking` (para `AccountSex` e `PlayerJob`), `Unity.Addressables` e `Unity.ResourceManager` | `Uninarok.SpriteCatalog` |
| `Assets/Scripts/SpriteCatalog/` `SpriteRef.cs`, `SpriteAnimationReference.cs`, `PaletteReference.cs`, `BodyEntryReference.cs`, `HeadEntryReference.cs`, `EquipmentEntryReference.cs`, `SpriteRace.cs`, `UnitRecord.cs`, `UnitIndex.cs`, `BodyEntry.cs`, `BodyIndex.cs`, `HeadEntry.cs`, `HeadIndex.cs`, `EquipmentEntry.cs`, `EquipmentIndex.cs`, `ItemSpriteTable.cs`, `GroundItemIndex.cs`, `SkillIconIndex.cs`, `EffectIndex.cs`, `ClassTable.cs`, `PaletteSet.cs`, `SpriteCatalogCategory.cs`, `SpriteCatalogKeys.cs`, `SpriteCatalog.cs` | tipos de dados, índices e a fachada de busca (§4.4, §4.5) | `Uninarok.SpriteCatalog` |
| `Assets/Scripts/Networking/Runtime/Data/PlayerJob.cs` and `docs/data/PlayerJob.md` | o enum compartilhado de classes de jogador, escrito à mão (§4.4.1), ao lado de `AccountSex` | `Uninarok.Networking` |
| `Assets/Editor/RoImport/Core/Formats/RoLubReader.cs` | adaptador GRF para `.lub` | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Core/Catalog/Lua/` | `RoLuaLexer`, `RoLuaReader`, `RoLuaValue` | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Core/Catalog/Tables/` | `RoCatalogTables`, `RoJobTables`, `RoViewIdTables`, `RoItemTable`, `RoEmoteTable`, `RoSkillTable`, `RoMonsterScaleTable`, `RoOwnTables` | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Core/Catalog/Planning/` | `IRoCatalogPlanner`, um planejador por categoria, `RoUnitFolders`, `RoCatalogPlan`, `RoCatalogRecord`, `RoCatalogGap`, `RoFileNames` | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Catalog/Data/class-bodies.csv`, `shield-names.csv` | as tabelas próprias revisadas pelo dono (OQ-1), lidas por `RoOwnTables` | arquivos de dados |
| `Assets/Editor/RoImport/Editor/Catalog/` | `RoCatalogImporter`, `RoCatalogEntryConverter`, `RoCatalogIndexConverter`, `RoCatalogEntryWriter`, `RoCatalogIndexWriter`, `RoCatalogOutputPaths`, `RoCatalogAddressables`, `RoCatalogReport`, `RoImportSettings`, `RoImportSettingsProvider`, `RoCatalogWindow`, `RoCatalogLookupWindow` | `Uninarok.RoImport.Editor` (referencia `Uninarok.SpriteCatalog` e `Unity.Addressables.Editor`) |
| `Assets/Tests/EditMode/RoImport/Catalog/` | testes de planejador, tabela, Lua e importador | `Uninarok.RoImport.Tests` |
| `Assets/Tests/EditMode/SpriteCatalog/` | testes de busca em entradas montadas à mão | novo `Uninarok.SpriteCatalog.Tests` |
| `Assets/Tests/PlayMode/SpriteCatalog/` | um teste de play mode que carrega via Addressables | novo `Uninarok.SpriteCatalog.PlayTests` |

Saídas (raízes do PLAN-0002 §4.5; as animações e sheets ficam onde a SPEC-0007 as coloca, D4):

| Output | Path |
|---|---|
| Assets de entrada | `Art/Imported/catalog/<category>/<key>.asset` (bodies, heads, headgears, garments, weapons, shields) |
| Índice da categoria | `Art/Imported/catalog/<category>/_index.asset` (toda categoria; para units, ground items, skill icons e effects ele também guarda os registros) |
| Configurações do Addressables | `Assets/AddressableAssetsData/` (criado pelo pacote; grupos e entradas de pasta da §4.6) |
| Tabela de itens, tabela de classes (§4.5) | `Art/Imported/catalog/items/_index.asset`, `Art/Imported/catalog/classes/_index.asset` |
| Sheets, animações, paletas | como na SPEC-0007 (`sprite/_sheets/…`, `sprite/<folders>/<name>.asset`, `palette/<folders>/<name>.png`) |
| Ledger | `Assets/Editor/RoImport/Ledger/catalog.json` |

`<category>` é um entre `monsters`, `npcs`, `homunculi`, `bodies`, `heads`, `headgears`, `garments`, `weapons`, `shields`, `ground-items`, `skill-icons`, `effects`; as paletas ficam em `palette/` (a pasta da SPEC-0007 já é uma por categoria). `<key>` é um nome ASCII estável montado a partir de ids (`headgear-0016`, `garment-0001`, `body-0007`, `head-01`).

## 4. Contratos dos componentes

### 4.1 Leitura de arquivos lub: `RoLubReader`, `RoLuaReader`

Satisfaz FR-1 a FR-7, FR-10, FR-12.

```csharp
public static class RoLubReader
{
    // bytes of a .lub (bytecode or plain text); never throws
    public static bool TryRead(RoPath path, byte[] bytes, RoLubEncoding encoding, out string lua, out string reason);
}
public enum RoLubEncoding { Utf8, Cp949 }

public static class RoLuaReader
{
    public static bool TryRead(string lua, RoLuaOptions options, IReadOnlyDictionary<string, RoLuaValue> imports,
                               out RoLuaChunk chunk, out string reason);
}
public sealed class RoLuaOptions { public Func<string, bool> SkipField; }        // skips a field by name while parsing (item descriptions)
public sealed class RoLuaChunk { public IReadOnlyDictionary<string, RoLuaValue> Globals; }
public abstract class RoLuaValue { /* RoLuaNumber, RoLuaString, RoLuaTable (array part + keyed part) */ }
```

- **Adaptador.** O GRF descompila bytecode (`ESC Lua`) para texto; um arquivo já em texto simples (12 de 379) é decodificado como está. A codificação é passada por arquivo porque os arquivos do cliente diferem (`iteminfo_new.lub` e suas cópias de idioma são UTF-8; as tabelas de `data/luafiles514` e as tabelas de itens mais antigas são CP949). A code page 949 vem do Mono do Unity; `CodePagesEncodingProvider` não está disponível no perfil de API do Unity e não é necessário (T2.3). Os membros exatos do GRF e a forma de definir a codificação são fixados por uma **verificação de mapeamento do GRF** (TASKS fase 0), do mesmo modo que o PLAN-0007 §4.1 fixou o mapeamento de SPR/ACT/PAL.
- **Escopo do leitor: o subconjunto que esses arquivos usam**, nada além: atribuições globais (`Name = {…}`, `Name.Field = value`), construtores de tabela (valores posicionais, `name = value`, `[expr] = value`), números (inclusive negativos), strings (com escapes), `true`/`false`/`nil` e **referências** (`jobtbl.JT_PORING`, `SKID.SM_BASH`) resolvidas contra `imports` e globais anteriores do mesmo chunk. Um nome solto que não seja nenhum desses é `nil`, como no Lua do cliente; um campo de nome desconhecido é rejeitado (o Lua também gera erro aí); um `nil` posicional deixa um buraco (D17). Corpos de `function … end` e as chamadas de carga depois dos dados (`main()`, `AddItem(…)`) são **pulados** por contagem balanceada de palavras-chave; não são avaliados. Uma construção desconhecida dentro de uma tabela é um arquivo rejeitado com o número da linha, não uma perda silenciosa.
- **Tabelas grandes.** A tabela de itens tem 14 milhões de caracteres; `SkipField` descarta os campos de descrição e nome de exibição durante a leitura (apenas `identifiedResourceName`, `unidentifiedResourceName` e `ClassNum` são mantidos), então a memória fica pequena.
- **Ordem de importação.** Algumas tabelas nomeiam constantes de outra (`jobname.lub` usa `jobtbl` de `npcidentity.lub`, `accname.lub` usa `ACCESSORY_IDs`). `RoCatalogTables` lê primeiro o arquivo que define e passa seus globais como `imports` (§4.2).
- Os adaptadores nunca lançam exceção (regra do PLAN-0007 §4.1); uma leitura rejeitada é `false` com um motivo, reportada uma vez como `CorruptFile` nomeando o arquivo.

**Verificação de mapeamento do GRF (TASKS T0.3, 2026-11-20).** Membros do GRF usados: `GRF.FileFormats.LubFormat.Lub.IsCompiled(byte[])`, `new Lub((GRF.MultiType)bytes)` e `Lub.Decompile()` (devolve o texto Lua). As constantes de string são decodificadas com **`Utilities.Services.EncodingService.DisplayEncoding`**, então o adaptador a define durante a chamada e restaura o valor anterior em `finally`, como faz `RoActReader`. `EncodingService.Korean` é a code page 949 e a codificação de exibição padrão é 1252, o que decodificaria errado toda string coreana. **T2.3:** `CodePagesEncodingProvider` não está no perfil de API do Unity (CS0103 em `Uninarok.RoImport.Core`); o Mono do Unity fornece a code page 949 por conta própria, então nenhum provider é registrado (o script scratch de T0.3 compilou fora desse perfil).

| File | Bytes | Kind | Encoding | Text (chars) | Known string decoded | Global names (top-level constructs) |
|---|---|---|---|---|---|---|
| `datainfo/npcidentity.lub` | 290,337 | bytecode | CP949 (apenas ASCII) | 139,674 | `JT_PORING = 1002` | `jobtbl = { NAME = n, … }` |
| `datainfo/jobidentity.lub` | 228,752 | bytecode | CP949 (apenas ASCII) | 108,166 | `JT_KNIGHT = 7` | `JTtbl = { … }` |
| `datainfo/jobname.lub` | 377,295 | bytecode | CP949 | 225,809 | `PORING` (167 Hangul; UTF-8 dá 30, errado) | `JobNameTable = { [jobtbl.JT_X] = "NAME", … }` |
| `datainfo/accessoryid.lub` | 178,836 | bytecode | CP949 (apenas ASCII) | 99,525 | `ACCESSORY_GOGGLES = 1` | `ACCESSORY_IDs = { … }` |
| `datainfo/accname.lub` | 256,623 | bytecode | CP949 | 172,864 | `_고글` (UTF-8: não encontrado) | `AccNameTable = { [ACCESSORY_IDs.X] = "_stem", … }` |
| `datainfo/spriterobeid.lub` | 17,897 | bytecode | CP949 (apenas ASCII) | 10,059 | `ROBE_WINGS = 1` | `SPRITE_ROBE_IDs = { … }` |
| `datainfo/spriterobename.lub` | 44,152 | bytecode | CP949 | 50,996 | `천사날개` (UTF-8: não encontrado) | `RobeNameTable`, `RobeNameTable_Eng`, `RobeTopLayer` (lista posicional de referências) |
| `datainfo/weapontable.lub` | 13,007 | bytecode | CP949 | 14,638 | `_검` (UTF-8: não encontrado) | `Weapon_IDs`, `WeaponNameTable`, `Expansion_Weapon_IDs = { [Weapon_IDs.A] = Weapon_IDs.B }`, `WeaponHitWaveNameTable`, `BowTypeList` |
| `emotion/emotionlist.lub` | 18,050 | bytecode | CP949 | 17,346 | `ET_SURPRISE = 0` | `ET_X = n` de nível superior, `MSI_EMOTION_X = n`, `EMOTION_ORDERLIST = {…}`, `EmotionList = {}`, depois chama `InsertEmotionListTable(…)`, `InsertEmotionMsgListTable(…)` (puladas) |
| `skillinfoz/skillid.lub` | 96,570 | bytecode | CP949 (apenas ASCII) | 44,511 | `SM_BASH = 5` | `SKID = { … }` |
| `System/monster_size_effect_new.lub` | 126,556 | bytecode | CP949 (apenas ASCII) | 75,523 | `MonsterSize = 1.2` (408 entradas de 1.x) | `EFFECT = {}`, `EFFECT.EF_X = n` com ponto, `tbl = { [id] = { MonsterSize = f, MonsterEff = { EFFECT.EF_X } } }`, `main = function() … end` |
| `System/iteminfo_new.lub` (português) | 7,308,863 | bytecode | **UTF-8** | 14,179,615 | `빨간포션` (CP949: não encontrado) | `tbl = { [id] = { …DisplayName, …ResourceName, …DescriptionName = {…}, slotCount, ClassNum, costume } }` |
| `System/english/iteminfo_new.lub` | 7,667,154 | bytecode | **UTF-8** | 14,314,903 | `빨간포션` | como acima |
| `System/spanish/iteminfo_new.lub` | 7,851,144 | bytecode | **UTF-8** | 14,697,567 | `빨간포션` | como acima |
| `quest/localquest/local_dewataquest_list.lub` (um dos 12 arquivos em texto simples) | 3,879 | texto simples (`IsCompiled` falso; `Decompile` lança `GrfException: Unrecognized file format`) | bytes CP949 (UTF-8 estrito os rejeita) | — | `데와타` | usa strings longas `[[…]]`; nenhum arquivo em texto simples é uma tabela da §4.2 |

- **Tempo de descompilação:** menos de 0,1 s para cada tabela de `data/`; cerca de 1,6–1,8 s para cada tabela de itens (somente o GRF, antes do nosso leitor).
- **Entrada ruim:** vazio → `IndexOutOfRangeException`; 256 bytes de lixo → `GrfException: Unrecognized file format`; um arquivo de bytecode cortado em 100 bytes → `IndexOutOfRangeException`. Todos são capturados pelo adaptador e viram `false` com o texto da exceção como motivo; `IsCompiled` é falso para lixo e é verificado primeiro para que arquivos em texto simples sigam o caminho de texto.
- **Consequências para o leitor:** o global da tabela de itens é **`tbl`** (não `itemInfo`); atribuições pontilhadas de nível superior (`EFFECT.EF_X = n`), atribuições de função (`main = function() … end`) e chamadas soltas (`InsertEmotionListTable(…)`) ocorrem e são puladas ou aplicadas como diz a §4.1; strings longas `[[…]]` ocorrem apenas em arquivos em texto simples fora da §4.2, então o leitor as rejeita com um número de linha em vez de suportá-las.

### 4.2 Tabelas: `RoCatalogTables`

Satisfaz FR-1 a FR-7, FR-12.

```csharp
public sealed class RoCatalogTables
{
    public static RoCatalogTables Load(IRoSource data, IRoSource system, RoCatalogNeeds needs, RoItemTableLanguage language, RoReport report);
    public RoJobTables Jobs { get; }                // jobtbl, JTtbl, JobNameTable
    public RoViewIdTables ViewIds { get; }          // ACCESSORY_IDs, AccNameTable, SPRITE_ROBE_IDs, RobeNameTable, Weapon_IDs, WeaponNameTable, Expansion_Weapon_IDs
    public RoItemTable Items { get; }               // itemInfo (language of the setting)
    public RoEmoteTable Emotes { get; }             // ET_* ids
    public RoSkillTable Skills { get; }             // SKID constants -> skill id
    public RoMonsterScaleTable Scales { get; }      // monster_size_effect_new.lub
    public RoOwnTables Own { get; }                 // class-bodies.csv, shield-names.csv
}
[Flags] public enum RoCatalogNeeds { None = 0, Jobs = 1, ViewIds = 2, Items = 4, Emotes = 8, Skills = 16, Scales = 32, Own = 64 }
```

| Table | File (data root unless noted) | Encoding | Needed by |
|---|---|---|---|
| `jobtbl` | `luafiles514/lua files/datainfo/npcidentity.lub` | CP949 | monsters, NPCs, homunculi |
| `JTtbl` | `…/datainfo/jobidentity.lub` | CP949 | bodies, heads, classes de equipamento |
| `JobNameTable` | `…/datainfo/jobname.lub` | CP949 | monsters, NPCs, homunculi |
| `ACCESSORY_IDs`, `AccNameTable` | `…/datainfo/accessoryid.lub`, `accname.lub` | CP949 | headgears |
| `SPRITE_ROBE_IDs`, `RobeNameTable` | `…/datainfo/spriterobeid.lub`, `spriterobename.lub` | CP949 | garments |
| `Weapon_IDs`, `WeaponNameTable`, `Expansion_Weapon_IDs` | `…/datainfo/weapontable.lub` | CP949 | weapons |
| `ET_*`, `EMOTION_ORDERLIST` | `…/emotion/emotionlist.lub` | CP949 | effects (emotes) |
| `SKID` | `…/skillinfoz/skillid.lub` | CP949 | skill icons |
| `monster_size_effect_new` | `System/monster_size_effect_new.lub` | CP949 | monsters |
| `item_db` (D21: `Id`, `Type`, `Loc` de cada item) | `RoImportSettings.ItemDbPath` (Hercules `db/re/item_db.conf`) | UTF-8 | o asset da tabela de itens (`ItemSpriteTable.Kinds`) |
| `itemInfo` (global `tbl`, T0.3) | `System/iteminfo_new.lub`, `System/english/iteminfo_new.lub`, `System/spanish/iteminfo_new.lub` | UTF-8 | ground items, headgears, garments, weapons, shields |

- Cada categoria declara os `RoCatalogNeeds` que usa; uma execução carrega a união, então "importar só monsters" não lê nenhuma tabela de itens (FR-9).
- **Tabela de itens (FR-12).** O arquivo é escolhido por `RoItemTableLanguage` (português `iteminfo_new.lub`, inglês `english/…`, espanhol `spanish/…`), tomado de `RoImportSettings` a menos que `RoImportOptions.ItemTableLanguage` o substitua (testes, scripts). `RoItemTable` expõe `TryGet(itemId, out RoItemInfo)` com `{ IdentifiedResource, UnidentifiedResource, ClassNum }` e os ids de item ordenados. Apenas esses três campos são mantidos.
- **Tabelas próprias (OQ-1).** `class-bodies.csv`: uma linha por nome de arquivo de corpo de jogador (`BodyName, Job, Race, Kind, BaseJob`, onde `Job` e `BaseJob` são nomes de membros de `PlayerJob`), onde `Kind` é `Base`, `Mount`, `Outfit` ou `Costume<n>`, e `Race` é `Human` ou `Doram`. `shield-names.csv`: `ViewId, Name` (1 `가드`, 2 `버클러`, 3 `쉴드`, 4 `미러쉴드`). São CSV simples ao lado do código, revisados pelo dono, e documentados em sprite-catalog.md §5 (adicionado pela primeira tarefa deste plano). Um primeiro rascunho é gerado uma vez a partir dos nomes de pasta e de `JTtbl`; após a revisão o CSV é a fonte e nada o regenera (são dados, não código gerado).
- Uma tabela ausente ou ilegível é reportada uma vez (`SourceMissing` ou `CorruptFile`, item = arquivo) e toda categoria que precisa dela é pulada com um aviso cada; as outras categorias rodam.
- **T2.9:** `Load` recebe um último parâmetro opcional, a pasta das tabelas CSV próprias (padrão `RoOwnTables.Folder` dentro do projeto), para que os testes possam apontá-lo a uma pasta temporária. `RoCatalogTables.Missing` lista os grupos que não puderam ser lidos e `Has(needs)` diz a um planejador se seus grupos estão carregados; pular uma categoria com seu aviso é responsabilidade do importador (T5.9).

### 4.3 Plano: `RoCatalogPlan` e os planejadores

Satisfaz FR-1 a FR-8, FR-10.

```csharp
// SpriteCatalogCategory is the runtime enum of 4.4 (Core references Uninarok.SpriteCatalog)
public sealed class RoCatalogPlan
{
    public IReadOnlyList<RoCatalogRecord> Records { get; }     // sorted by (category, key)
    public IReadOnlyList<RoCatalogGap> Gaps { get; }           // FR-10, one per (code, item), grouped by category
}
public sealed class RoCatalogRecord
{
    public SpriteCatalogCategory Category; public string Key;      // "monsters", "1002"
    public string Fingerprint;                                  // SHA-256 over the canonical text of this record (§4.7)
    public RoCatalogPair[] Pairs;                               // the sprites to convert
    public RoCatalogValue[] Values;                             // ids, names, scale, palette numbers (a small tagged list)
}
public readonly struct RoCatalogPair { public RoPath Act, Spr; public string Role; }   // Role: "unit", "body:male:human", "garment:7:female", "doram-sheet" …
public readonly struct RoCatalogGap { public RoIssueCode Code; public SpriteCatalogCategory Category; public string Item; public string Message; }

public interface IRoCatalogPlanner
{
    SpriteCatalogCategory Category { get; }
    RoCatalogNeeds Needs { get; }
    void Plan(RoCatalogContext ctx, RoCatalogPlan.Builder plan);
}
public sealed class RoCatalogContext { public IRoSource Data; public RoCatalogTables Tables; /* + file sets */ }
```

- `RoIssueCode` ganha `CatalogNameWithoutFile` (um nome de tabela sem SPR/ACT), `CatalogFileWithoutName` (um arquivo que nenhuma tabela referencia), `CatalogOrphanAct`, `CatalogOrphanSpr` (um do par ausente), `CatalogStrayFile` (pastas e nomes legados ou com erro de grafia, OQ-6). Todos são avisos (FR-10); o relatório os agrupa por categoria (`RoIssue.Referrer` = nome da categoria).
- **Um plano, duas visões dos arquivos.** Cada planejador monta o conjunto de stems de arquivo que espera a partir das tabelas, percorre `IRoSource.Enumerate` de suas pastas uma vez e reporta a diferença nos dois sentidos. Um arquivo é "reivindicado" por exatamente um planejador.
- Regra de pareamento: um ACT e um SPR são pareados pela mesma pasta e nome base (o padrão da SPEC-0007), exceto onde uma regra abaixo escolhe outro SPR (garments, §4.3.5).
- `RoFileNames` guarda os construtores de nome de arquivo de uma linha (`<folder>/<stem>.act`) para que nenhum planejador concatene caminhos à mão.

**4.3.1 Unidades: monsters, NPCs, homunculi (FR-1).** Registros por id de job a partir de `JobNameTable`. A pasta é escolhida por **faixa de id** (`RoUnitFolders`: 45–999 e 10001–19999 → `npc/`; 1001–3999 e 20000+ → `몬스터/`; 6001–6099 → `homun/`), nunca por qual arquivo existe; um id fora de todas as faixas é um aviso `CatalogStrayFile`. Arquivo = `<folder>/<JobNameTable[id]>.spr/.act`. Escala de exibição vinda de `RoMonsterScaleTable` (`MonsterSize`; padrão 1). Nomes sem arquivo (3D `.gr2`, outras regiões) → `CatalogNameWithoutFile`. ACT sem SPR em `몬스터/` (acessórios de pet) → `CatalogOrphanAct`. Política de fallback do registro: `SpriteMissingAction.Fallback` (idle, SPEC-0007 §4.5).

**4.3.2 Bodies (FR-2).** Um registro por classe base (chave = o `PlayerJob` base). As linhas de `class-bodies.csv` dão a cada nome de arquivo de corpo seu id de job, raça e tipo. Os arquivos são `인간족/몸통/<sex>/<name>_<sex>.spr` e `도람족/몸통/<sex>/…`; subpastas `costume_1…4` dão as variantes `Costume<n>`. As paletas são `palette/몸/<name>_<sex>_<colour>.pal` (e `costume_n`, `도람족/body`), listadas por número de cor e anexadas por (variante, sexo). Arquivos que quebram o padrão (armas na pasta de corpo, aspas soltas, pasta `_여`) → `CatalogStrayFile`.

**4.3.3 Heads (FR-3).** Um registro por número de estilo de cabelo: `인간족/머리통/<sex>/<n>_<sex>.spr`, `도람족/머리통/<sex>/…`; paletas `palette/머리/머리<n>_<sex>_<colour>.pal` e as pastas doram.

**4.3.4 Headgears (FR-4).** Um registro por id de view de headgear de `AccNameTable` (stem sem o `_` inicial): `악세사리/<sex>/<sex>_<stem>.spr`, doram `악세사리/<sex>_doram/…`. Slots: (qualquer classe, sexo, humano) e, onde existe um arquivo doram, (qualquer classe, sexo, doram). Ids sem arquivo (itens regionais) → `CatalogNameWithoutFile`; arquivos `<stem>_<sex>` que nenhuma tabela nomeia → `CatalogFileWithoutName`.

**4.3.5 Garments (FR-4).** Um registro por id de view de garment (`RobeNameTable`, **não** `_Eng`), pasta `로브/<folder>/`. Sheets raiz: `<folder>.spr` + `<folder>.act` (comum) e `<folder>_doram.spr` (doram). Para cada `<sex>/<bodyname>_<sex>.act`: a animação é esse ACT e a sheet é o **SPR próprio do job se existir, senão a sheet raiz** (`_doram` para um corpo doram, a partir da tabela de classes). Um SPR de job que é cópia byte a byte da raiz não precisa de caso especial: o índice de conteúdo da SPEC-0007 o mapeia para a sheet da raiz, então "sheets comuns e doram armazenadas uma vez" vale por construção (verificado pelo teste de referência, §6). Um ACT para um nome de corpo que não está na tabela de classes → `CatalogStrayFile`, **um por (nome de corpo, sexo) em todos os garments** (item `sprite/로브/*/<sex>/<body>_<sex>`, o primeiro arquivo na mensagem; T4.9: por arquivo eram 26.107 avisos, em sua maioria corpos de 4ª classe presentes na maioria dos garments), com o seu SPR indo junto.

**4.3.6 Weapons (FR-4, OQ-3).** Um registro por id de view de arma (`Weapon_IDs` / `WeaponNameTable`), mais um registro por **id de item** que tem arquivo próprio (sufixo `_<digits>` não reivindicado por um id de view). Arquivos `인간족/<job>/<job>_<sex><suffix>.spr` e `도람족/<job>/…`; `<job>` é a pasta do job base e o nome da variante de corpo é o prefixo do arquivo, então cada arquivo é um slot (classe, sexo). Os arquivos de rastro (`…<suffix>_검광`, `…광`) são pares extras do mesmo slot com papel `trail`. **Regra de fallback, aplicada na importação para que o tempo de execução continue sendo uma busca simples:** para o slot (classe, sexo) do id de view V, escolhe o primeiro arquivo existente entre: sufixo(V), depois `_<itemId>` (quando o registro é chaveado por item), depois sufixo(`Expansion_Weapon_IDs[V]`) (tipo base). Um slot cujo arquivo escolhido é um fallback registra `FallbackOf = V`.

**4.3.7 Shields (FR-4, OQ-3).** Um registro por id de view de escudo de `shield-names.csv`, mais registros por id de item para arquivos `<id>_방패`. Arquivos `방패/<job>/<job>_<sex>_<name>.spr`. A mesma ordem de busca das armas: nome do id de view, depois nome do id de item. (Mad bunny `매드바니` tem ClassNum 1 e é alcançado pelo seu registro por id de item.)

**4.3.8 Ground items e skill icons (FR-5, FR-7).** Registros estáticos. Ground items: um registro por nome de recurso distinto usado pela tabela de itens (`identified` e `unidentified`), par `아이템/<resource>.spr/.act`; o mapeamento item → registro vai no asset da tabela de itens (§4.5). Recursos sem arquivo → `CatalogNameWithoutFile`; ACT sem SPR e SPR sem ACT na pasta → `CatalogOrphanAct`/`CatalogOrphanSpr`. Skill icons: um registro por entrada de `SKID` cuja constante em minúsculas tem um arquivo `아이템/<name>.spr` (skills de monstro `NPC_*` não têm: contadas, não avisadas individualmente; o relatório dá o total). Ambas as pastas são varridas uma vez e compartilhadas.

**4.3.9 Effects (FR-6, OQ-5).** Um registro por sprite em `이팩트/` por nome (a pasta inteira). `emotion` também é um **conjunto de emotes**: a ação de cada id `ET_*` é a de `RoEffectPlanner.EmoteAction` (**Revisão 2026-12-15**, sprite-catalog.md §3.10): o próprio id a partir de 15; de 0 a 14 as ações do `emotion.act` estão noutra ordem. Carts, falcon, ícones de status e números são encontrados por nome. **Revisão 2026-12-10 (FR-6, D25):** mais os sprites de uma lista explícita do planejador (`RoEffectPlanner.ExtraSprites`, chave = stem, pasta sob `sprite/`), de fora de `이팩트/`, que os efeitos desenham pelo nome. Hoje um: `skel_archer_arrow` (as flechas da Chuva de Flechas, SPEC-0014 D40), com o par de `npc/`, que a SPEC-0011 já converteu (os arquivos de `몬스터/` têm os mesmos bytes), então nenhum asset é convertido de novo. Um extra sem par é `CatalogNameWithoutFile`; um extra com o nome de um sprite de `이팩트/` fica fora (`CatalogStrayFile`). O runtime e o formato do índice não mudam.

**4.3.11 Chaves e papéis (T4.6).** As chaves de registro são os nomes ASCII da §3: units, skill icons por id (`1002`, `5`), ground items e effects pelo seu stem; `body-0007` (valor base de `PlayerJob`), `head-01`, `headgear-0016`, `garment-0001`, `weapon-0001`, `weapon-item-1117`, `shield-0001`, `shield-item-2189` (`RoCatalogKeys`). O papel de um par nomeia seu slot (`RoCatalogRoles`): `body:<Job>:<sex>:<race>:<kind>`, `head:<sex>:<race>`, `headgear:any:<sex>:<race>`, `garment:<Job>:<sex>:<race>` e `garment:any:any:<race>` para o ACT raiz, `weapon:<Job>:<sex>:<race>` com seu `trail:<Job>:<sex>:<race>`, `shield:<Job>:<sex>:<race>`; `<Job>` é o nome do membro de `PlayerJob`, sexo `male`/`female`, raça `human`/`doram`, tipo o `BodyVariantKind`. As paletas são valores `palette:<role>:<colour>` = o caminho do `.pal`; o nome de arquivo de uma variante de corpo é o valor `name:<role>`; um slot de fallback tem o valor `fallback:<role>` = o id de view que ele substitui.
- **Arquivos de arma e escudo (T4.6, a partir dos dados).** As pastas de classe de `인간족/` e `도람족/` são nomeadas segundo variantes de corpo, não jobs base (`페코페코_기사/`, `구페코크루세이더/`, `meister_madogear/`), e o prefixo de um arquivo é o seu nome de corpo: um arquivo é `<BodyName>_<sex><suffix>` onde `<BodyName>` é o mais longo nome de `class-bodies.csv` que casa, seja qual for a pasta em que esteja (`성직자/프리스트_남_1531` é uma arma de priest). Um arquivo cujo prefixo não casa com nenhum nome de corpo (`페코페코기사_남_1185`, `검용병_검`, `wolf_windhawk_남_검광`) é `CatalogFileWithoutName`. `몸통/` e `머리통/` não são pastas de arma.

**4.3.10 Palettes.** A categoria Palettes planeja todo `.pal` em `palette/`; os planejadores de body e head planejam apenas as paletas dos seus próprios registros, e ambos passam por `RoPaletteConverter` e pelo mesmo ledger, então uma paleta é convertida uma vez.

### 4.4 Entradas e dados de runtime: `Uninarok.SpriteCatalog`

Satisfaz FR-1 a FR-7, FR-8.

```csharp
public enum SpriteCatalogCategory { Monsters, Npcs, Homunculi, Bodies, Heads, Headgears, Garments, Weapons, Shields, GroundItems, SkillIcons, Effects, Palettes }
public enum SpriteRace { Human, Doram }          // sex is AccountSex (SEX_FEMALE, SEX_MALE; Uninarok.Networking.Data); player class is PlayerJob (section 4.4.1)

// Typed Addressables references. Concrete subclasses, because Unity cannot serialize a generic field. A reference holds a GUID
// (and for a sprite the sub-asset name); holding it loads nothing and makes no hard dependency.
[Serializable] public sealed class SpriteAnimationReference : AssetReferenceT<SpriteAnimation> { public SpriteAnimationReference(string guid) : base(guid) { } }
[Serializable] public sealed class PaletteReference         : AssetReferenceTexture2D          { public PaletteReference(string guid) : base(guid) { } }
[Serializable] public sealed class BodyEntryReference       : AssetReferenceT<BodyEntry>       { public BodyEntryReference(string guid) : base(guid) { } }
[Serializable] public sealed class HeadEntryReference       : AssetReferenceT<HeadEntry>       { public HeadEntryReference(string guid) : base(guid) { } }
[Serializable] public sealed class EquipmentEntryReference  : AssetReferenceT<EquipmentEntry>  { public EquipmentEntryReference(string guid) : base(guid) { } }
// static sprites use the package's AssetReferenceSprite as is: the GUID of the sheet and the sub-asset name ("f12", SPEC-0007 section 4.2)

// What SPEC-0007 produced for one sprite: an animation, or a static sprite (SPEC-0007 FR-11). One of the two is set.
[Serializable] public struct SpriteRef
{
    public SpriteAnimationReference Animation;
    public AssetReferenceSprite Still;
    public bool IsEmpty { get; }                                       // neither reference has a valid key
    public AsyncOperationHandle<SpriteAnimation> LoadAnimation();      // Addressables.LoadAssetAsync<SpriteAnimation>(Animation.RuntimeKey); the caller owns the handle
    public AsyncOperationHandle<Sprite> LoadStill();                    // Addressables.LoadAssetAsync<Sprite>(Still.RuntimeKey)
}

[Serializable] public struct UnitRecord { public int JobId; public string Name; public SpriteRef Sprite; public float Scale; }     // monster/NPC ids are plain ints: not PlayerJob

public sealed class BodyEntry : ScriptableObject
{
    public PlayerJob BaseJob;
    public BodyVariant[] Variants;
    public bool TryGetVariant(PlayerJob job, AccountSex sex, out BodyVariant variant);   // the variant of that job (mount, outfit) or the base one
    [Serializable] public struct BodyVariant { public string Name; public PlayerJob Job; public SpriteRace Race; public BodyVariantKind Kind; public AccountSex Sex; public SpriteRef Sprite; public PaletteSet Palettes; }
}
public enum BodyVariantKind { Base, Mount, Outfit, Costume1, Costume2, Costume3, Costume4 }

public sealed class HeadEntry : ScriptableObject
{
    public int Style;
    public HeadVariant[] Variants;      // (sex, race) -> sprite + hair palettes
    public bool TryGetVariant(AccountSex sex, SpriteRace race, out HeadVariant variant);
}

[Serializable] public struct PaletteRef { public int Colour; public PaletteReference Palette; }
[Serializable] public struct PaletteSet { public PaletteRef[] Colours; }                   // sorted by Colour

public sealed class EquipmentEntry : ScriptableObject
{
    public EquipmentKind Kind;          // Headgear, Garment, Weapon, Shield
    public int ViewId;                  // -1 when keyed by item id only
    public int ItemId;                  // 0 when keyed by view id
    public string Name;
    public EquipmentSlot[] Slots;
    public SpriteAnimationReference[] Trails;   // weapons only, parallel to Slots (empty array for other kinds; a slot without a trail has an empty reference)
    public bool TryResolve(PlayerJob job, AccountSex sex, ClassTable classes, out SpriteAnimationReference animation, out SpriteAnimationReference trail);   // O(1) after the first call (below)
    [Serializable] public struct EquipmentSlot { public bool AnyClass; public PlayerJob Job; public AccountSex Sex; public SpriteRace Race; public int FallbackOf; public SpriteAnimationReference Animation; }   // FallbackOf: the view id this slot stands in for, -1 when none. Animation only: every equipment sprite is animated (104 actions), so no `Still` reference is stored (D16)
}
```

- **Resolução (FR-4).** `EquipmentEntry.TryResolve(job, sex, …)` devolve, em ordem: o slot para exatamente (job, sexo); senão o slot `AnyClass` para (sexo, a raça do job); senão o slot humano `AnyClass` para o sexo. (`AnyClass` é uma flag, não o job 0, porque `JOB_NOVICE` é 0.) A animação encontrada é a dessa classe, já ligada à sheet correta (o pareamento foi decidido na importação, §4.3.5). Nunca recorre a outra *ação*: uma ação vazia ou ausente não desenha nada, imposto por `SpriteMissingAction.DrawNothing`, que os chamadores colocam em todo ator de equipamento; as unidades (`UnitRecord`) usam `Fallback` (FR-4, SPEC-0007 §4.5).
- **Custo de busca (D16).** `TryResolve` é O(1): na primeira chamada uma entrada monta dois `Dictionary<int,int>` não serializados (chave `(job, sex)` → slot, chave `(race, sex)` → slot any-class) e a cadeia de três passos acima vira até três leituras de dicionário. Eles vivem e morrem com a entrada carregada (descarregar a entrada os libera). `BodyEntry` e `HeadEntry` têm no máximo algumas dezenas de variantes e as varrem linearmente.
- **Referências tipadas, sem strings (D3, D13).** Toda referência nos dados do catálogo é uma referência Addressables tipada a um asset por GUID. Um asset de catálogo, portanto, não tem dependência forte do que aponta: carregar um índice ou uma entrada carrega aquele único asset e nenhum sprite, animação ou textura, e um slot só é carregado quando um chamador pede (§4.5). O catálogo não decide bundles, empacotamento ou hospedagem remota; isso fica para a spec posterior de estratégia de carregamento.
- **Números salvos (T5.7, D12).** `BodyEntry`, `HeadEntry` e `EquipmentEntry` também carregam `StoredActions` e `SheetCount`, gravados pelo importador, para que uma execução que pula uma entrada atual reporte os mesmos números (§4.7).
- **Nomes de animações extras (OQ-2).** A SPEC-0007 guarda animações por número; o doc (sprite-catalog.md §3.1) nomeia as animações das unidades e dá `Extra5`, `Extra6`, … para o resto. Nada é guardado aqui para os nomes.

#### 4.4.1 `PlayerJob` (enum compartilhado)

```csharp
namespace Uninarok.Networking.Data { public enum PlayerJob : short { JOB_NOVICE = 0, JOB_SWORDMAN = 1, /* … */ JOB_KNIGHT = 7, JOB_KNIGHT2 = 13, /* … */ JOB_SUMMONER = 4218 /* … */ } }
```

- **Por que um enum.** `BodyEntry`, a tabela de classes e os slots de equipamento são chaveados pela classe do jogador, que o servidor envia como `short` (`CharInfo.Class`). Um tipo nomeado é mais legível e testável que um número solto e substitui o texto `JobConstant` nas tabelas próprias.
- **Escrito à mão**, como `AccountSex` e os enums de `SpriteAction`, em `Uninarok.Networking.Data`, documentado em `docs/data/PlayerJob.md` no mesmo formato de `docs/data/AccountSex.md` (tipo, tipo subjacente `short`, fonte dos valores, uma linha de tabela por membro). A fonte dos valores são os três cabeçalhos do enum `e_class` do Hercules (`mmo.h`): `src/common/class.h`, `class_hidden.h` e `class_special.h` (`JOB_ENUM_VALUE(NAME, id, …)`, 172 ids de jogadores, incluindo formas montadas como `KNIGHT2 = 13`, as classes específicas de sexo como `BARD = 19`, e dois marcadores de faixa; D18); os nomes dos membros seguem os nomes do protocolo como faz `AccountSex` (`JOB_<NAME>`).
- **Somente jogadores.** Os ids de monstro, NPC, homúnculo e mercenário (`UnitRecord.JobId`, `JobNameTable`) continuam `int`: são outro espaço de ids.
- **Fora do enum:** qual classe é a base de uma montaria ou roupa (isso é a coluna `BaseJob` de `class-bodies.csv`, §4.2).
- Um teste (`PlayerJobTests`, `NeedsData`) compara o enum com o `JTtbl` do cliente e com `class-bodies.csv` (todo nome de job é interpretado). **T2.9:** o `JTtbl` do cliente não tem 13 dos ids: `REBELLION` 4215 e `SUMMONER` 4218 (só as formas baby estão lá), os placeholders `DUMMY` do Hercules 4219, 4221, 4230–4237 e `BABY_STAR_GLADIATOR2` 4238. O teste afirma essa lista exata, então qualquer outra diferença falha.

### 4.5 Índices e a fachada de busca: `SpriteCatalog`, `SpriteCatalogKeys`

Satisfaz FR-1 a FR-7.

```csharp
public sealed class UnitIndex : ScriptableObject { public int[] JobIds; public UnitRecord[] Records; public bool TryGet(int jobId, out UnitRecord r); }   // sorted, binary search
public sealed class BodyIndex : ScriptableObject { public PlayerJob[] Jobs; public BodyEntryReference[] Entries; }       // sorted: every job of every variant -> its class entry
public sealed class HeadIndex : ScriptableObject { public int[] Styles; public HeadEntryReference[] Entries; }          // sorted by style
public sealed class EquipmentIndex : ScriptableObject
{
    public EquipmentKind Kind;
    public int[] ViewIds; public EquipmentEntryReference[] ByView;       // sorted: records keyed by view id
    public int[] ItemIds; public EquipmentEntryReference[] ByItem;       // sorted: records keyed by item id (weapon/shield files named by item id)
}
public sealed class ItemSpriteTable : ScriptableObject                              // from the item table of the chosen language
{
    public int[] ItemIds; public int[] ViewIds; public byte[] Kinds;                // ClassNum and what it means (headgear/garment/weapon/shield/none)
    public int[] GroundSlot; public int[] UnidentifiedGroundSlot;                  // index into GroundItemIndex.Resources, -1 none
}
public sealed class GroundItemIndex : ScriptableObject { public string[] ResourceNames; public SpriteRef[] Resources; }          // one per resource: items sharing a sprite share it
public sealed class SkillIconIndex : ScriptableObject { public int[] SkillIds; public SpriteRef[] Icons; }
public sealed class EffectIndex : ScriptableObject
{
    public string[] Names; public SpriteRef[] Effects;                                // by name (sorted)
    public SpriteRef EmoteSet; public int[] EmoteIds; public int[] EmoteActions;      // the emote sprite and the action of each emote id
}
public sealed class ClassTable : ScriptableObject { /* PlayerJob -> race, base job, body name; from class-bodies.csv */ }

public static class SpriteCatalogKeys      // the fixed addresses of the assets nothing else references; the importer and the runtime share them
{
    public static string Index(SpriteCatalogCategory category);                       // "Assets/Art/Imported/catalog/<category>/_index.asset"
    public static string Items();                                                      // the ItemSpriteTable
    public static string Classes();                                                    // the ClassTable
}

public sealed class SpriteCatalog     // facade; lookups on loaded indices are synchronous, loading is Addressables
{
    public static AsyncOperationHandle<SpriteCatalog> LoadAsync(params SpriteCatalogCategory[] categories);   // loads those categories' index assets (and the class and item tables when needed)
    public void Release();                                                                                     // releases what LoadAsync loaded

    // single-sprite categories: the index holds the record
    public bool TryGetUnit(int jobId, out UnitRecord unit);
    public bool TryGetGroundItem(int itemId, bool identified, out SpriteRef sprite);
    public bool TryGetSkillIcon(int skillId, out SpriteRef icon);
    public bool TryGetEmote(int emoteId, out SpriteRef emoteSet, out int action);
    public bool TryGetEffect(string name, out SpriteRef effect);

    // entry categories: the index finds the entry's reference, the entry loads, then the entry resolves synchronously
    public bool TryFindBody(PlayerJob job, out BodyEntryReference entry);
    public bool TryFindHead(int style, out HeadEntryReference entry);
    public bool TryFindEquipment(EquipmentKind kind, int viewId, int itemId, out EquipmentEntryReference entry);
    public bool TryFindEquipmentByItem(int itemId, out EquipmentKind kind, out EquipmentEntryReference entry);
    public AsyncOperationHandle<BodyEntry> LoadBody(BodyEntryReference entry);
    public AsyncOperationHandle<HeadEntry> LoadHead(HeadEntryReference entry);
    public AsyncOperationHandle<EquipmentEntry> LoadEquipment(EquipmentEntryReference entry);
    public ClassTable Classes { get; }
}
```

- **Custo de busca (D16).** Os arrays acima são a forma serializada (ordenados, para que o arquivo seja determinístico e possa ser buscado por busca binária). `SpriteCatalog.LoadAsync` monta um `Dictionary<int,int>` (id → posição) para cada índice carregado e para o `ItemSpriteTable`, uma vez, de modo que todo `TryGet…`/`TryFind…` é O(1) sem alocação. O tamanho é pequeno (cerca de 24 bytes por elemento, mais 100 bytes fixos): units, NPCs e homúnculos cerca de 130 KB juntos, a tabela de itens cerca de 420 KB; as referências guardadas nas entradas pesam muito mais (risco R10).
- **Ordem de busca de equipamento (OQ-3).** `TryFindEquipment(kind, viewId, itemId, …)`: o registro chaveado por `viewId`; se ausente, o registro chaveado por `itemId`; se ausente, o tipo base já foi incorporado ao registro na importação (§4.3.6). Uma arma é, portanto, encontrada para um id de view cujo arquivo próprio está ausente apenas pelo seu registro de id de item ou pelo seu tipo base, como o dono decidiu. Essa ordem fica registrada como Candidate até ser verificada contra os pacotes de aparência do servidor (spec §6).
- **Por id de item (FR-4).** `TryFindEquipmentByItem(itemId, …)` usa `ItemSpriteTable` (`Kinds`, `ViewIds`) e depois `TryFindEquipment`. Item 1201 (Faca, ClassNum 1) → id de view de arma 1 → short sword para um swordman; 2220 → id de view de headgear 16.
- **Ground items (FR-5).** `ItemSpriteTable.GroundSlot[i]` indexa `GroundItemIndex.Resources`; os nomes identified e unidentified normalmente resolvem para um único recurso. Item 501 → `빨간포션`.
- **Emotes (FR-6).** `TryGetEmote` devolve o sprite do emote e a ação do emote (`ET_SURPRISE = 0` → 0; a tabela é a da §4.3.9) por meio de `EmoteIds`/`EmoteActions`; o chamador toca `(action)` como animação não direcional.
- **Carregamento e liberação.** Os handles vêm do Addressables, carregados com o `RuntimeKey` da referência; quem chama `LoadAnimation`, `LoadStill`, `LoadBody`, `LoadHead` ou `LoadEquipment` é dono desse handle e o libera (`Addressables.Release`), e nenhum código depende do handle que uma referência guarda internamente (vários chamadores podem carregar a mesma referência). `SpriteCatalog.Release()` libera apenas os assets de índice e tabela que `LoadAsync` carregou. Uma falha em `TryFind…`/`TryGet…` é `false`, nunca uma exceção; um carregamento que falha é o status de falha do handle.
- `SpriteCatalogKeys` existe apenas para os três tipos de asset que nenhum outro asset referencia (os índices, a tabela de itens, a tabela de classes); todo o resto é alcançado por uma referência tipada.
- **Adições de T3.2** (nenhum comportamento novo, apenas nomes para o que os itens acima já exigem): `SpriteCatalog.MissingActionOf(category)` devolve o `SpriteMissingAction` que um ator dessa categoria usa (units `Fallback`, todo o resto `DrawNothing`, §4.4); `internal static SpriteCatalog Create(indices, items, classes)` monta a fachada sobre assets já em memória e é o que `LoadAsync` chama quando seus handles completam (os testes o usam, sem carga via Addressables); `SpriteCatalogKeys.Folder(category)` dá o nome da pasta da §3. `ClassTable` são arrays paralelos ordenados por job (`Jobs`, `Races`, `BaseJobs`, `BodyNames`) com `TryGet(job, out race, out baseJob)` e `RaceOf(job)` (`Human` para um job que ela não lista), que `EquipmentEntry.TryResolve` usa no passo any-class. `UnitIndex` carrega sua `Category`, então uma fachada une os índices de unidades que carrega. `PaletteSet.TryGet(colour, out palette)` lê as cores ordenadas.

### 4.6 Layout de saída e escritores: `RoCatalogOutputPaths`, `RoCatalogEntryWriter`, `RoCatalogIndexWriter`

Satisfaz FR-8, FR-9.

- `RoCatalogOutputPaths.Entry(category, key)` e `Index(category)` constroem os caminhos da §3 por meio do `RoOutputPaths` do PLAN-0002 (então as mesmas regras de colisão e de "caminho reservado" se aplicam). `Art/Imported/catalog/**/*.asset` é coberto pela regra LFS existente `Art/Imported/**/*.asset`.
- Os assets de entrada são gravados no lugar por `RoAssetWriter` (GUID mantido, PLAN-0002 §4.7). Os assets de entrada são **de propriedade do ledger** (uma fonte = um registro). Os assets de índice são gravados pelo passo de índice, reescritos apenas quando seu conteúdo (ids ordenados, nomes, chaves) mudou; são de propriedade de uma entrada do ledger com chave `catalog/<category>/_index` e o fingerprint da categoria do plano como seu hash.
- "Nenhuma sheet de imagem é duplicada" (FR-8) é consequência de D2 (as sheets só vêm do índice de conteúdo da SPEC-0007) e é verificada pelo teste de referência (caminhos de sheet distintos = hashes de SPR distintos).
- **Addressables (`RoCatalogAddressables`, D13).** O asset de configurações do pacote é criado se ausente. `Ensure()` é idempotente e cria **entradas de pasta** (uma entrada para uma pasta inteira, cujos assets são endereçáveis pelo seu próprio caminho de projeto) nestes grupos, e nada mais:

  | Group | Folder entry (address = project path) |
  |---|---|
  | `catalog-<category>` (12) | `Assets/Art/Imported/catalog/<category>` |
  | `catalog-tables` | `.../catalog/items`, `.../catalog/classes` |
  | `sprite-sheets` | `Assets/Art/Imported/sprite/_sheets` |
  | `sprites-monster`, `-npc`, `-homun`, `-human`, `-doram`, `-garment`, `-headgear`, `-shield`, `-item`, `-effect` | `Assets/Art/Imported/sprite/<folder>` para as pastas espelhadas (`몬스터`, `npc`, `homun`, `인간족`, `도람족`, `로브`, `악세사리`, `방패`, `아이템`, `이팩트`) |
  | `palettes` | `Assets/Art/Imported/palette` |

  As entradas de pasta mantêm pequena a contagem de grupos e significam que nenhuma marcação por asset é jamais gravada (cerca de 100.000 assets tornariam o asset de configurações e toda operação do editor lentos). **As sheets ficam em seu próprio grupo de propósito**: uma animação depende da sheet que desenha, e uma sheet compartilhada por animações em grupos diferentes precisa ser uma entrada explícita, ou cada bundle carregaria sua própria cópia dela. `sprites-human` guarda bodies, heads e weapons juntos porque `인간족/` os mistura; uma divisão mais fina é uma decisão de empacotamento para a spec de estratégia de carregamento. Os grupos usam os schemas padrão do pacote; modo de pack, compressão e hospedagem não são definidos aqui.
- **Endereços e referências.** O endereço de todo asset em uma entrada de pasta é o seu caminho de projeto, e as referências tipadas da §4.4 apontam para assets por **GUID** (`AssetDatabase.AssetPathToGUID` do caminho de saída que a SPEC-0007 reporta, nenhum asset carregado); a referência de um sprite estático acrescenta o nome de sub-asset da sheet (`f0`). Apenas os índices e as duas tabelas são alcançados por endereço (`SpriteCatalogKeys`, p. ex. `Assets/Art/Imported/catalog/monsters/_index.asset`).
- **Verificação.** `RoCatalogAddressables.Verify(plan)` (executada ao fim de uma importação e por um teste) confirma que toda referência gravada em um índice ou entrada tem uma chave válida, resolve para um asset existente dentro de uma das entradas de pasta acima (`FindAssetEntry` no seu GUID) e, para um sprite, que o nome de sub-asset existe na sheet; uma referência que não cumpre isso é um aviso `CatalogStrayFile` que a nomeia.
- **Caminhos reservados.** `Art/Imported/catalog/` entra nos caminhos gerados reservados do PLAN-0002 §4.8, então assets feitos à mão em outros lugares permanecem intocados.

### 4.7 Importador e ledger: `RoCatalogImporter`, `RoCatalogEntryConverter`, `RoCatalogIndexConverter`

Satisfaz FR-9, FR-10, FR-12 (usa SPEC-0002 FR-5, FR-6).

```csharp
public enum RoJobKind { /* … */ CatalogEntry, CatalogIndex }                                // PLAN-0002 enum gains two kinds
public sealed class RoCatalogOptions { public SpriteCatalogCategory[] Categories; public RoItemTableLanguage? ItemTableLanguage; }
public sealed class RoCatalogReport
{
    public IReadOnlyList<RoCategoryReport> Categories { get; }
    public RoReport Report { get; }
    public string Summarize();                              // one block per category
}
public sealed class RoCategoryReport { public SpriteCatalogCategory Category; public int Entries, Sheets, Actions, Warnings; public TimeSpan Time; public bool Skipped; }

// RoImport gains:
public static RoCatalogReport Catalog(SpriteCatalogCategory[] categories, RoImportOptions options = null);
public static RoCatalogReport CatalogAll(RoImportOptions options = null);
public sealed class RoCatalogEntryConverter : IRoConverter { /* RoJobKind.CatalogEntry; Handles(catalog/…) */ }
public sealed class RoCatalogIndexConverter : IRoConverter { /* RoJobKind.CatalogIndex */ }
```

- **Execução.** `RoCatalogImporter.Run`: carrega as tabelas para a união de `Needs`, monta o plano apenas para as categorias escolhidas, reporta suas lacunas uma vez (`RoReport.Warn`, deduplicado por (code, item)), executa o lote de entradas, executa o lote de índices, monta `RoCatalogReport`. O plano é passado aos conversores por `RoImportOptions.CatalogPlan` (interno) e alcançado a partir de `RoImportContext.CatalogPlan`.
- **Job de entrada.** Caminho `catalog/<category>/<key>`. Ele busca seu registro no plano e então:
  1. verificação de ledger com `SourceHash` = fingerprint do registro, `Rules` = `RoCatalogEntryConverter.RulesVersion`, dependências = os hashes de ACT/SPR (e PAL) dos seus pares (um sprite alterado reconverte seu registro);
  2. para cada par `ctx.Sprite(act, spr, options)` (paletas solicitadas para bodies e heads: `RoSpriteOptions.Palettes`) e `ctx.Palette` para arquivos de paleta; a SPEC-0007 pula o que está atual e compartilha sheets;
  3. um par que falha torna-se `Failed` para este registro com o problema da SPEC-0007 (um problema, nenhuma entrada parcial; FR-10 continua a execução);
  4. grava o asset de entrada (categorias de entrada) ou nada (categorias inline), registra a entrada no ledger.
- **Fingerprint.** SHA-256 do texto canônico do registro (categoria, chave, valores, pares com papéis) mais `RulesVersion`. Tudo o que deriva de uma tabela lub (escala, id de view, nomes, o idioma de item escolhido) está dentro do texto, então uma mudança de tabela ou configuração reimporta exatamente os registros que ela toca, sem dependência de ledger de arquivos fora da raiz de dados (a pasta `System` é uma segunda fonte, §4.2).
- **Job de índice.** Um por categoria escolhida. As referências vêm dos caminhos de saída e nomes de sprite que a SPEC-0007 reportou para os registros da categoria (mantidos em uma pequena tabela de strings por execução; o GUID é lido do caminho, nenhum asset é carregado), então nenhum asset é carregado para montar um índice. Ele grava o índice, executa `RoCatalogAddressables.Ensure()`/`Verify` e, após a última categoria, atualiza as tabelas de itens e de classes. Palettes não têm índice.
- **Números por categoria (FR-9).** `Entries` = registros; `Sheets` = texturas de sheet distintas entre as animações/sprites referenciados; `Actions` = soma das ações armazenadas (deduplicadas) das animações referenciadas; `Warnings` = as lacunas da categoria mais os problemas; `Time` = tempo real de seus jobs. Um registro pulado por estar atual contribui com os números salvos no seu asset de entrada (`StoredActions`, `SheetCount`; para categorias inline, no asset de índice), de modo que uma segunda execução reporta os mesmos números.
- **Ordem e independência (FR-9).** As categorias nunca dependem das saídas umas das outras: bodies e heads solicitam suas próprias paletas (§4.3.10), então importar monsters não toca equipamento e importar equipamento depois de monsters não reimporta nada atual.
- **Menu e janela.** `Tools/Ragnarok/Import Catalog…` abre `RoCatalogWindow`: uma caixa de seleção por categoria, "All", "Force", **Import**, a tabela de resultados por categoria. `Tools/Ragnarok/Catalog/<category>` tem um item por categoria e `…/All`. Ambos chamam apenas `RoImport.Catalog` (PLAN-0002 §4.11: UI e caminhos de código não podem diferir).

### 4.8 Configurações: `RoImportSettings` (FR-12)

Satisfaz FR-12.

```csharp
public enum RoItemTableLanguage { Portuguese, English, Spanish }
[FilePath("ProjectSettings/UninarokRoImport.asset", FilePathAttribute.Location.ProjectFolder)]
public sealed class RoImportSettings : ScriptableSingleton<RoImportSettings>
{
    public RoItemTableLanguage ItemTableLanguage = RoItemTableLanguage.Portuguese;
    public static string ItemTableFile(RoItemTableLanguage language);      // iteminfo_new.lub | english/… | spanish/…
}
// SettingsProvider "Project/Uninarok/Ragnarok Import": a dropdown for the language
```

- **Posicionamento (T2.6).** `RoItemTableLanguage` fica em `Uninarok.RoImport.Core` (`Core/Catalog/Tables/RoItemTable.cs`), ao lado de `RoItemTable`, para que o leitor puro de tabelas possa recebê-lo; `RoItemTable.FileName(language)` o mapeia para o arquivo em `System/`, e `RoImportSettings.ItemTableFile` (editor, T5.1) devolve o mesmo valor.

- A configuração vive no projeto (versionada em `ProjectSettings/`), então um clone novo usa a mesma tabela do resto da equipe; um projeto novo (sem arquivo) usa português. `RoImportOptions.ItemTableLanguage` a substitui para uma execução (testes, scripts).
- Mudar o idioma muda o conteúdo da tabela de itens e, portanto, os fingerprints dos registros que dependem dela (ground items, headgears, garments, weapons, shields) e o `ItemSpriteTable`; as conversões de sprite da SPEC-0007 permanecem intactas.

### 4.9 Pré-visualização de busca: `RoCatalogLookupWindow` (FR-11, should)

Satisfaz FR-11.

- `Tools/Ragnarok/Catalog Lookup…`: um popup de modo (id de job, id de item, id de view + tipo, id de skill, id de emote, nome de efeito), as entradas que o modo precisa (classe, sexo, raça para equipamento), um botão **Resolve** que chama `SpriteCatalog`, e o resultado aberto no `RoSpritePreviewWindow` da SPEC-0007 (controles de animação, direção e velocidade reutilizados). Para um resultado estático mostra o sprite. Somente editor; precisa que o catálogo já esteja importado, e avisa se não estiver.

## 5. Threading e ciclo de vida

Satisfaz FR-9.

- Importação: thread principal, síncrona, dentro do `RoBatch` (PLAN-0002 §4.10); o planejamento é puro e aloca suas tabelas uma vez por execução. A tabela de itens é interpretada com `SkipField`, então seu conjunto de trabalho são os três campos mantidos por item (cerca de 17.500 itens), não os 14 MB de texto. O trabalho de pixels é da SPEC-0007 e limitado lá.
- Memória ao longo de ~20.000 jobs: os registros guardam caminhos, não objetos; o checkpoint a cada 200 jobs salva os ledgers e descarrega assets não usados (PLAN-0002 §4.10); o passo de índice não carrega nada.
- Cancelar para após o job atual e salva os ledgers; executar as mesmas categorias de novo retoma porque os registros concluídos são `Skipped` (FR-9).
- Runtime: `TryGet...`/`TryFind...` são leituras de dicionário O(1) síncronas sobre índices já carregados por `SpriteCatalog.LoadAsync` (dicionários construídos uma vez no carregamento, D16); carregar um sprite, animação ou entrada é uma operação do Addressables e completa na thread principal (API do Unity na thread principal, CLAUDE.md §2). A fachada é uma instância que guarda seus handles, sem estado estático.
- Domain reload: o importador não mantém estado estático além de constantes (sem necessidade de `AutoStaticsCleanup`).

## 6. Plano de testes

Satisfaz todos os FR. NUnit EditMode. Os testes que dependem de dados são `[Category("NeedsData")]`; o resto monta tabelas e listas de arquivos em código.

| Test class | FR | Checks |
|---|---|---|
| `RoLuaReaderTests` | 1–7 | tabelas, tabelas aninhadas, chaves `[ref.Name] = "x"`, números negativos, escapes, referências a imports, `function … end` e `main()` pulados, `SkipField`, construção desconhecida → rejeitada com número de linha |
| `RoLubReaderTests` (`NeedsData`) | 1–7 | um arquivo de bytecode e um de texto simples lidos com os tamanhos registrados e uma string coreana conhecida em cada codificação; lixo e entrada vazia devolvem false, nunca lançam exceção |
| `RoCatalogTablesTests` (`NeedsData`) | 1–7, 12 | contagens registradas pelo levantamento (`JobNameTable` 5.300; `Weapon_IDs`; `SKID` 1.806; itens 17.482 em português, 17.906 em inglês); tabela ausente → um problema e as categorias dependentes puladas |
| `RoUnitPlannerTests` | 1, 10 | faixas de id escolhem a pasta; um nome em ambas as pastas resolve por faixa; `.gr2`/nome ausente → um aviso; ACT sem SPR → aviso de órfão; escala padrão 1 |
| `RoBodyPlannerTests`, `RoHeadPlannerTests` | 2, 3, 10 | linhas da tabela de classes → variantes (montaria, roupa, costume, doram); paletas por número de cor; nomes soltos ignorados com um aviso |
| `RoEquipmentPlannerTests` | 4, 10 | slots de sexo/doram de headgear; sheet raiz de garment vs SPR próprio vs `_doram`; ordem sufixo de arma → id de item → tipo base (OQ-3); pares de rastro; nomes de escudo; registros por id de item; arquivos não referenciados reportados |
| `RoStaticPlannerTests` | 5, 6, 7, 10 | itens que compartilham um recurso compartilham um registro; identified vs unidentified; skill icon por `SKID` em minúsculas; effects por nome; conjunto de emotes |
| `EquipmentEntryTests`, `SpriteCatalogTests` (`Uninarok.SpriteCatalog.Tests`; a fachada é montada a partir de índices em memória, sem carga via Addressables) | 4, 5, 6, 7 | slot exato de classe vence any-class doram, que vence any-class humano; `AnyClass` não é o job 0 (um slot de Novice e um slot any-class não colidem); ação ausente não desenha nada; unidade recorre ao fallback; id de item → tipo e id de view; slot de chão; ação de emote = id; uma falha devolve false; buscas após o carregamento não alocam nada; os dicionários da entrada são construídos uma vez |
| `RoCatalogImporterTests` | 8, 9, 10, 12 | origem sintética: uma categoria importa apenas suas próprias sheets; segunda execução `Skipped`; uma segunda categoria reutiliza uma sheet compartilhada; tabela ou configuração alterada muda apenas os fingerprints dependentes; um par com falha faz falhar um único registro; números do relatório por categoria (iguais na segunda execução); as entradas caem nas pastas da §3 |
| `RoCatalogAddressablesTests` | 8 | `Ensure` cria os grupos e entradas de pasta da 4.6 e é idempotente; toda referência em um índice ou entrada sintético tem uma chave válida e resolve dentro de uma entrada de pasta; a referência de sprite estático carrega o GUID da sheet e o nome de sub-asset; uma referência pendente é um aviso |
| `PlayerJobTests` (`NeedsData`) | 2 | todo membro de `PlayerJob` existe no `JTtbl` do cliente com o mesmo id; todo nome de job em `class-bodies.csv` é interpretado; a tabela de doc de `PlayerJob.md` lista todo membro |
| `SpriteCatalogPlayTests` (`Uninarok.SpriteCatalog.PlayTests`, play mode, Addressables com o play mode script Asset Database) | 1 | `LoadAsync(Monsters)` e então Poring 1002 → `LoadAnimation` devolve a animação; `Release()` não deixa handles abertos |
| `RoImportSettingsTests` | 12 | padrão português; cada idioma mapeia para o seu arquivo; a opção de substituição vence a configuração |
| `RoCatalogReferenceTests` (`NeedsData`) | 1–7, 10 | as buscas de aceitação da spec §4: Poring 1002 na escala 1; corpos de novice masculino, knight em peco feminino, summoner masculino; estilo de cabelo 1 masculino; garment com 178 classes: caminhos de sheet distintos = hashes de SPR distintos, animação correta para um knight e um summoner; item 1201 → short sword para um swordman; item 501; emote 0; cart por nome; skill 5 (Bash); chapéu do item 2220; uma execução completa lista cada lacuna uma vez |

**Conjunto de referência e contagens (TASKS T0.4).** As constantes de `RoCatalogReferenceTests` e dos testes de tabela `NeedsData`: unidade `8W_SOLDIER` (105 → `npc/`, 2245 → `몬스터/`); Poring 1002; garment `천사날개` (SPR próprio de `기사_남`, sheet raiz de `abyss_chaser_남`, SPR próprio de `summoner_남`, 178/188 ACTs de classe); arquivo de arma por id de item `인간족/검사/검사_남_1117` (item 1117); item 1201 → `_단검`; arquivo de escudo por id de item `방패/검사/검사_남_2189_방패` (item 2189); contagens `JobNameTable` 5.300, `SKID` 1.806, `Weapon_IDs` 103, `ACCESSORY_IDs` 2.859, `SPRITE_ROBE_IDs` 330, itens 17.482 (pt) / 17.906 (en) / 17.905 (es). A lista completa está no início de tasks.md.

**Verificações manuais** (evidência de PR, Unity MCP ou dono): cada busca de aceitação por `RoCatalogLookupWindow` contra o visualizador de referência; uma importação completa por categoria com os números do relatório registrados (o dono define a meta de memória de textura a partir deles, spec §5); a janela de projeto mostra uma pasta por categoria.

## 7. Migração e compatibilidade

- Nada é apagado. `PlayerJob` (código e `docs/data/PlayerJob.md`) é novo, ao lado de `AccountSex`; `AccountSex` é reutilizado como está. `RoJobKind` ganha `CatalogEntry` e `CatalogIndex`; `RoIssueCode` ganha os cinco códigos da §4.3; `RoImportOptions` ganha `ItemTableLanguage`, `SystemSource` (padrão: a pasta `System` ao lado da raiz de dados) e um `CatalogPlan` interno. `Uninarok.RoImport.Editor` referencia `Uninarok.SpriteCatalog` e `Unity.Addressables.Editor`; `com.unity.addressables` é adicionado a `Packages/manifest.json` (D13); `RoArchitectureTests` passa a incluir os novos asmdefs em suas verificações (o assembly de runtime não pode referenciar o importador, e `Uninarok.RoImport.Core` não pode referenciar `UnityEditor`).
- A SPEC-0007 é usada como está: `RoSpriteConverter.Convert(ctx, act, spr, options)` e `RoPaletteConverter` são seus pontos de entrada documentados para "uma spec posterior (agrupamento por objeto de jogo, importação por categoria)" (PLAN-0007 §7). Nenhuma mudança em suas saídas.
- O ledger ganha `catalog.json`. As saídas de `Art/Imported/catalog/` usam a regra LFS existente para `.asset`. `ProjectSettings/UninarokRoImport.asset` e `Assets/AddressableAssetsData/` são versionados.
- Os assets de entrada e índice são gerados: nunca editados à mão (CLAUDE.md §2). As duas tabelas próprias são dados (CSV) e são editadas à mão e revisadas pelo dono.

## 8. Decisões

| # | Decision | Alternatives rejected |
|---|---|---|
| D1 | Planejar primeiro, gravar depois: os planejadores são puros e produzem um `RoCatalogPlan`; o editor apenas o executa | Planejadores que chamam o conversor diretamente (regras não testáveis sem o Unity e 18 GB de dados) |
| D2 | Sheets e animações vêm apenas da SPEC-0007 (índice de conteúdo, assets por ACT); este plano escolhe os pares. Um SPR de job igual à raiz é deduplicado pelo hash de conteúdo, sem código especial | Uma sheet própria do catálogo por equipamento (duplica 60.438 sheets de garment); comparar bytes de SPR no planejador |
| D3 (dono, 2026-11-20) | As referências dentro dos dados do catálogo são **referências Addressables tipadas**: `AssetReferenceT<SpriteAnimation>`, `AssetReferenceSprite` (GUID mais nome de sub-asset) e `AssetReferenceTexture2D`, e `AssetReferenceT<Entry>` para entradas, cada uma como subclasse concreta (o Unity não serializa um campo genérico); o carregamento é `Addressables.LoadAssetAsync(reference.RuntimeKey)` e o chamador é dono do handle | Strings de endereço (fracas: presas a um caminho, sem checagem de tipo, sem validação no editor); `ComponentReference<T>` dos samples do Addressables (aceita apenas um prefab com um componente); `LazyLoadReference` (retirada pelo dono); referências diretas a objetos (carregar um índice carregaria todo sprite) |
| D4 | As animações mantêm os caminhos espelhados da SPEC-0007 (`sprite/<game folder>/…`); as pastas do catálogo guardam entradas e índices | Uma substituição de pasta de saída por categoria em `RoSpriteConverter` (altera a SPEC-0007 e quebra a propriedade do ledger quando o mesmo ACT também é convertido pelo comando de pasta); o custo é que `인간족/` guarda bodies, heads e weapons juntos |
| D5 | Registros inline para categorias de sprite único (units, ground items, skill icons, effects); assets de entrada apenas para bodies, heads e equipamento, cujas entradas guardam muitos slots | Um ScriptableObject por registro em todo lugar (cerca de 15.000 assets minúsculos sem benefício); tudo inline (um índice de garment guardaria 80.000 referências) |
| D6 | O job unitário é um registro; um segundo lote pequeno monta os índices | Um job por categoria (sem checkpoint nem retomada dentro de uma categoria de 1.500 monstros); montar o índice dentro do último job de entrada (a ordenação por caminho não é confiável) |
| D7 | Texto lub interpretado por um pequeno leitor próprio do subconjunto de Lua que os arquivos usam, entrada vinda de `Decompile` do GRF | Um interpretador Lua (MoonSharp/NLua): uma nova dependência para arquivos só de dados (CLAUDE.md §2); regex sobre o texto (quebra com aninhamento) |
| D8 | O idioma da tabela de itens é uma configuração do projeto (`ScriptableSingleton`, em `ProjectSettings/`), substituível por execução; português por padrão (dono) | Um valor de `EditorPrefs` (por máquina, não compartilhado); uma constante |
| D9 | O fallback de arma e escudo (específico → id de item → tipo base) é resolvido na importação, então a busca em runtime é uma simples procura de slot | Resolver a cadeia em runtime (precisa das tabelas lub no jogo) |
| D10 | Ordem de busca **id de view → id de item → tipo base** (dono, OQ-3) | Id de item primeiro (a ordem provável do cliente; mantida como a alternativa documentada até os pacotes de aparência do servidor serem verificados) |
| D11 | A identidade da entrada são ids e nomes das tabelas, não nomes de arquivo; um arquivo irresolúvel é um aviso (FR-10) | Entradas montadas varrendo pastas (as pastas de unidades misturam arquivos de NPC e monstro; a faixa de id precisa decidir, FR-1) |
| D12 | Números por categoria salvos nas entradas e índices, para que uma segunda execução reporte os mesmos números | Recalcular carregando toda animação a cada execução |
| D13 (dono, 2026-11-20) | O Addressables é o mecanismo de carregamento em runtime; o pacote é adicionado com este plano, os grupos guardam **entradas de pasta** (nunca uma entrada por asset), as sheets vivem em seu próprio grupo | Entradas por asset (cerca de 100.000 entradas: asset de configurações e editor lentos); sem grupo explícito de sheets (cada bundle carregaria uma cópia de uma sheet compartilhada); decidir o layout de bundles aqui (spec posterior) |
| D14 (dono, 2026-11-20) | `PlayerJob : short` é um enum compartilhado em `Uninarok.Networking.Data`, **escrito à mão** (como `AccountSex` e os enums de `SpriteAction`) e documentado em `docs/data/PlayerJob.md`; valores de `class.h`/`class_hidden.h` do Hercules; protegido por um teste contra o `JTtbl` do cliente | Um enum gerado e um gerador (dono: não); ids `int` simples (sem tipo, sem nomes nas tabelas próprias); um enum para jogadores e monstros (espaços de id diferentes) |
| D15 (dono, 2026-11-20) | Sexo é o `AccountSex` existente; o assembly do catálogo referencia `Uninarok.Networking`. `SpriteRace` (Human, Doram) é novo e fica no catálogo | Um `SpriteSex` paralelo (um segundo enum para o mesmo valor do protocolo); extrair os enums compartilhados para um assembly neutro agora (revisitar se o acoplamento incomodar) |
| D16 (dono, 2026-11-20) | As buscas são O(1) em runtime: dicionários construídos uma vez quando um índice é carregado e de forma preguiçosa quando uma entrada de equipamento resolve pela primeira vez; os slots de equipamento guardam apenas `SpriteAnimationReference` (sem `Still`), o rastro da arma é um array paralelo vazio para outros tipos | Busca binária e varreduras lineares (baratas, mas não O(1)); `SpriteRef` em todo slot (dois objetos de referência por slot, cerca de 300 bytes, metade sem uso); um array denso por id (apenas `PlayerJob` é denso o bastante) |
| D17 (T2.2, 2026-11-20) | Um nome desconhecido solto em um valor é `nil` e um `nil` posicional deixa um buraco, a semântica de Lua com que o cliente roda: `monster_size_effect_new.lub` linha 3253 tem `MonsterEff = { EF_LEVEL99_RED }` (sem o prefixo `EFFECT.`), que o cliente lê como uma lista de efeitos vazia. Um campo de nome desconhecido (`jobtbl.JT_X` sem `jobtbl`) continua sendo rejeitado com a sua linha | Rejeitar o arquivo (um deslize nos dados do cliente derrubaria a tabela inteira de escala de monstros); resolver o nome contra outras tabelas (adivinhação) |
| D18 (T2.8, 2026-11-20) | `PlayerJob` toma seus valores dos três cabeçalhos de `e_class` do Hercules (`class.h`, `class_hidden.h`, `class_special.h`): 172 membros. O plano nomeava apenas os dois primeiros (154), o que deixava de fora as classes específicas de sexo (`BARD`, `DANCER`, `CLOWN`, `GYPSY`, `MINSTREL`, `WANDERER`, `KAGEROU`, `OBORO` e suas formas baby e `_T`) de que os bodies precisam. O Hercules 2026.09 não tem 4ª classes, então os bodies de 4ª classe do cliente não têm `PlayerJob` e são listados como sem correspondência pela tabela de classes | Manter 154 (os bodies de bard, dancer e outros ficariam sem classe); adicionar as 4ª classes do `JTtbl` do cliente (não são ids do Hercules, D14) |
| D25 (dono, revisão 2026-12-10, SPEC-0014 T17.4) | A categoria Effects inclui, além de `이팩트/`, os sprites de uma **lista explícita** de extras no planejador, cada um pelo seu stem e com o par da pasta em que a SPEC-0007 já o converte: `skel_archer_arrow` de `npc/` (as flechas da família `projectile`, SPEC-0012, acham sprites só por `SpriteCatalog.TryGetEffect`). A menor mudança: o runtime, o índice e as referências não mudam | Catalogar a pasta de monstros inteira (centenas de registros sem uso); o par de `몬스터/` (o mesmo arquivo convertido duas vezes); uma busca do efeito em outras categorias no runtime (muda o contrato de `EffectSpriteAnimations`) |
| D24 (dono, T7.6, 2026-11-21) | A meta de memória de textura da spec §5 é o catálogo **como importado**: sheets RGBA32, no máximo uma sheet 4096 por sprite (32 MB), 6,8 GB para as 15.247 sheets em disco (§9). O orçamento do que está residente em runtime (os sprites em tela) é medido e definido pela SPEC-0009 (exibição de unidades) | Um limite por sheet agora com compressão depois (656 sheets acima de 4 MB); um formato de GPU comprimido antes de fechar (uma mudança de spec e uma reimportação completa) |
| D23 (dono, T7.3, 2026-11-21) | Um body cujas paletas de roupa o cliente nomeia diferentemente do seu arquivo (`summoner` → `묘족`, `크루세이더` → `크루`, …; 90 de 370 variantes) fica **sem paleta** por enquanto: a §4.3.2 mantém o casamento nome da paleta = nome do body, e as paletas sem correspondência permanecem na categoria Palettes | Uma tabela de nomes de paleta feita à mão agora (o mapeamento está no executável do cliente, vários pares são incertos e precisam de revisão do dono: BACKLOG) |
| D22 (T7.2, 2026-11-21) | Um SPR sem o seu ACT (skill icons `bs_skintemper` 109 e `ht_falcon` 127, effect `bluemsg`) é um aviso `CatalogOrphanSpr` e **não gera registro**, como dizem a §4.3.8 e FR-10; os planejadores de skill icon e effect o haviam planejado como um registro still que o conversor de entrada então falhava (nota de T5.6), o que quebrou "nenhuma falha" nos dados reais. O conversor mantém sua verificação como proteção | Converter um SPR isolado em um `Still` (a SPEC-0007 converte apenas pares ACT/SPR: um novo caminho de conversão para três arquivos); manter a falha (contradiz FR-10) |
| D21 (dono, T5.8, 2026-11-20) | O **tipo** de um item (`ItemSpriteTable.Kinds`) vem do banco de itens do servidor, Hercules `db/re/item_db.conf` (`Type`, `Loc`): `IT_WEAPON` → weapon; `IT_ARMOR` com `EQP_SHIELD` → shield, senão com uma localização de cabeça (`EQP_HEAD_TOP/MID/LOW`, `EQP_HELM`, `EQP_COSTUME_HEAD_*`) → headgear, senão com `EQP_GARMENT`/`EQP_COSTUME_GARMENT` → garment; qualquer outra coisa (shadow gear, cartas, consumíveis) → none. A tabela de itens do cliente não tem tipo e um id de view sozinho é ambíguo (o id de view 1 é uma arma e um headgear). O arquivo é lido por um pequeno leitor de subconjunto libconfig no Core (`RoItemDb`, apenas `Id`, `Type`, `Loc`); seu caminho é uma configuração do projeto (`RoImportSettings.ItemDbPath`, padrão `../Hercules-2026.09/db/re/item_db.conf` a partir do projeto Unity, o checkout deste repositório), substituível por execução (`RoImportOptions.ItemDbPath`). Um arquivo ausente é um único aviso `SourceMissing` e o tipo de todo item é none | Um CSV próprio de faixas de id (as faixas têm exceções); tipos apenas para arquivos por id de item (item 2220 → chapéu falharia, FR-4); o id de view sozinho (ambíguo) |
| D20 (T4.9, 2026-11-20) | Um slot de equipamento é (job, sexo, raça) (§4.4); quando vários nomes de body da tabela de classes o compartilham (o body de classe `기사`, sua roupa `기사_h`, a montaria de todas as classes `사자기사`, todos `JOB_KNIGHT`), o slot toma o arquivo da linha **Base**, senão a primeira linha na ordem da tabela; os outros não são planejados e são contados em um único resumo `CatalogStrayFile` por categoria (item `<category>: shared slots`), não um aviso cada | Um tipo no slot de equipamento (altera a §4.4 e a busca em runtime, que recebe apenas job e sexo do servidor); um aviso por arquivo descartado (milhares, a maioria roupas) |
| D19 (T3.1, 2026-11-20) | O assembly de runtime `Uninarok.SpriteCatalog` usa o namespace **`Uninarok.Catalog`**: um tipo `SpriteCatalog` dentro de um namespace `Uninarok.SpriteCatalog` faz todo chamador em `Uninarok.*` que escreve `SpriteCatalog` esbarrar em CS0118 (o nome resolve primeiro para o namespace). `EquipmentKind` é `byte` com `None = 0` antes de `Headgear, Garment, Weapon, Shield`, então um valor padrão não significa nada e `ItemSpriteTable.Kinds` guarda o enum como está | Namespace `Uninarok.SpriteCatalog` com a fachada renomeada (o nome público do plano mudaria); `EquipmentKind` sem `None` (um slot ou item padrão seria lido como um headgear) |

## 9. Riscos

| Risk | Mitigation |
|---|---|
| R1 Volume de garments: cerca de 81.000 ACT → igual número de assets de animação, de longe a maior importação | Categoria isolada (garments por último, uma vez); o ledger da SPEC-0007 a torna retomável; a execução registra tempo e tamanhos; deduplicar ACTs idênticos entre arquivos continua uma opção posterior (sprite-catalog.md §4) |
| R2 O leitor do subconjunto Lua perde uma construção em uma tabela ainda não lida | Um teste por tabela nos arquivos reais (`NeedsData`); um arquivo rejeitado nomeia a linha; a fase 0 lê toda tabela da §4.2 antes de qualquer planejador ser escrito |
| R3 O `Decompile` do GRF falha ou decodifica errado um arquivo (367 de 379 descompilam; as codificações diferem por arquivo) | A verificação de mapeamento do GRF registra a codificação de cada arquivo; arquivos em texto simples são lidos diretamente; uma tabela que falha pula apenas as categorias que precisam dela |
| R4 Addressables no Unity 6000.7 beta: a versão do pacote; se uma referência tipada por **GUID** funciona para um asset endereçável apenas por uma **entrada de pasta**; referências a **sub-assets** (`AssetReferenceSprite` com `f0`) dentro dessa entrada; o play mode do asset database | Um spike da fase 0 antes de os tipos de dados serem escritos: adicionar o pacote, criar uma entrada de pasta, criar uma `SpriteAnimationReference` e uma `AssetReferenceSprite` a partir de GUIDs de assets dentro dela, carregar ambas no editor e em um teste de play mode (a sheet da animação vem do grupo `sprite-sheets`, uma cópia); alternativas: uma entrada explícita para cada asset referenciado (mais entradas, apenas para o que é referenciado), ou guardar um sprite estático como uma animação de um quadro **Resultado do spike (T0.2, 2026-11-20, Addressables 4.2.0): funciona, nenhuma alternativa necessária.** Apenas entradas de pasta (uma por pasta, quatro grupos); `FindAssetEntry(guid, true)` encontra cada filho com endereço = caminho de projeto. Referências montadas a partir de GUIDs de filhos de pasta (subclasse `AssetReferenceT<SpriteAnimation>`, `AssetReferenceSprite` com `SubObjectName = "f1"`, `AssetReferenceTexture2D`) têm chaves válidas (a chave do sprite é `<guid>[f1]`) e carregam no editor (`WaitForCompletion`, play mode script *Use Asset Database*) e em um teste de play mode; o carregamento do sub-asset devolve `f1`. Duas animações em grupos diferentes compartilham uma sheet: `CheckBundleDupeDependencies` não reporta duplicata com a pasta de sheets em seu próprio grupo, e reporta a sheet copiada nos dois bundles quando essa entrada é removida (então o grupo `sprite-sheets` é obrigatório). Nota: `AssetReferenceSprite.editorAsset` devolve o primeiro sprite, não o sub-asset; `Verify` (§4.6) deve conferir o nome do sub-asset contra os sprites da sheet, não por `editorAsset`. |
| R9 Custo de editor do Addressables com ~100.000 assets sob entradas de pasta (build de grupo, analyze, content update) | Existem apenas entradas de pasta (D13); o catálogo nunca constrói bundles; as configurações são tocadas uma vez por importação e salvas uma vez |
| R10 Memória das referências guardadas: toda `AssetReference` é um objeto gerenciado com sua string GUID (cerca de 150 bytes). Garments guardam cerca de 81.000 slots (cerca de 14 MB se toda entrada fosse carregada de uma vez, cerca de 45 KB para uma entrada de 245 slots); os dicionários acrescentam cerca de 1,9 MB para todos os garments e cerca de 420 KB para a tabela de itens (estimativas por contagem, não medidas) | As entradas carregam uma de cada vez e liberam seus dicionários com elas; os slots são só de animação (D16); o spike da fase 0 mede uma entrada de garment de 245 slots no Profiler e o dono decide a partir do número (uma forma de referência mais compacta é a alternativa) **Medido (T0.2, `GC.GetTotalMemory` sobre 400 entradas sintéticas):** uma entrada de 245 slots com seus dois dicionários tem **85 KB** (355 B por slot: o objeto de referência, sua string GUID e o slot), cerca do dobro da estimativa; um `Dictionary<int,int>` de 245 chaves ocupa 11 KB disso. Toda entrada de garment carregada de uma vez seria cerca de 29 MB (81.000 slots). Uma entrada de cada vez continua pequena; o dono decide se uma forma de referência mais compacta é necessária. |
| R5 As tabelas de classe e escudo são feitas à mão e podem estar erradas para bodies raros | Revisão do dono (OQ-1); arquivos sem correspondência são avisos, não falhas; a janela de busca torna visível um pareamento errado |
| R6 Id de view versus id de item (OQ-3) pode não corresponder ao que o servidor envia | Registrado como Candidate; um único lugar para mudar (§4.3.6, §4.5); revisitar quando os pacotes de aparência forem implementados |
| R7 Tempo e memória de uma execução completa (~95.000 arquivos de sprite, 14 MB de texto de itens) | Execuções por categoria; tabela de itens interpretada com `SkipField`; checkpoints de 200 jobs; o relatório registra o tempo por categoria; o dono define a meta de textura a partir dos números (spec §5) |
| R8 As lacunas são numerosas (319 nomes de unidades sem arquivos, 593 ids de headgear, órfãos) e afogam os problemas reais | Um aviso por lacuna, agrupado por categoria no resumo, e as contagens por categoria no relatório |

**Medido, T7.2 (R7; dados reais do cliente em português, 2026-11-20/21, Unity 6000.7.0b7).** Uma categoria por execução; o tempo é o da primeira execução (todos `Created`), a segunda execução é toda `Skipped` com 0 falhas.

| Category | Entries | Distinct sheets | Stored actions | Warnings | First run | Second run |
|---|---|---|---|---|---|---|
| Monsters | 3,856 | 1,274 | 27,532 | 211 | 926.6 s (com o bug de memo de T7.2; 52.2 s para terminar) | 48.3 s |
| NPCs | 1,097 | 1,031 | 4,838 | 130 | 811.7 s | 9.2 s |
| Homunculi | 21 | 21 | 633 | 3 | 25.4 s | 0.7 s |
| Ground items | 7,196 | 6,802 | 23 | 463 | 4,083.7 s | 56.5 s |
| Skill icons | 1,293 | 1,233 | 5 | 308 | 432.3 s | 3.5 s |
| Effects | 224 | 177 | 794 | 11 | 112.2 s | 1.1 s |
| Headgears | 2,266 | 2,769 | 259,462 | 747 | 994.9 s (retomada após a perda da GPU abaixo: 400 já `Skipped`) | 24.8 s |
| Shields | 11 | 24 | 8,583 | 471 | 83.2 s | 1.7 s |
| Bodies (T7.3) | 61 | 347 | 21,857 | 192 | 302.0 s | 2.0 s |
| Heads (T7.3) | 42 | 104 | 6,007 | 1 | 168.6 s | 1.9 s |
| Palettes (T7.3) | 4,464 | – | – | 0 | 324.9 s | 16.5 s |
| Weapons (T7.3) | 184 | 1,173 | 38,978 | 2,406 | 510.3 s | 2.2 s |
| Garments (T7.4) | 222 | 243 | 1,739,745 | 1,236 | 6,607.2 s (+ 150.8 s para os 4 quebrados após a D16 da SPEC-0007) | 49.6 s |

- **Garments (T7.4, R1, R9).** 28.824 slots → 28.682 assets de animação em `sprite/로브/`, em 243 sheets distintas (RGBA32, 39,6 M pixels, **151,5 MB** de memória de textura no editor, `Profiler.GetRuntimeMemorySizeLong`); as 294 sheets do levantamento são a pasta inteira, o catálogo usa apenas os slots que a tabela de classes mantém (D20 descarta 24.443 arquivos compartilhados). Heap gerenciado após a execução: 3,3 GB. Addressables com toda categoria importada: `GetAllAssets` com pastas expandidas lista **267.868 entradas em 58,8 s** (custo único de editor quando uma janela ou build expande todos os grupos); cada grupo sozinho é reunido em ≤ 1,3 s (`sprite-sheets` 220.109 assets incl. sub-assets de sprite, `sprites-garment` 28.468).
- **Garments quebrados do cliente (T7.4, dono 2026-11-21).** Seis ACTs do cliente apontam além do seu SPR; o dono os conferiu em um visualizador de referência (quadros ausentes, pick up não desenha nada, caminhada errada) e decidiu importá-los **quebrados, como o cliente os mostra**: essas camadas não desenham nada (SPEC-0007 FR-8 revisão 4, sua D16), um aviso `SpriteIndexOutOfRange` por arquivo na execução que o converte (uma execução pulada não o repete). `c_guardian_angelwing` e `lop_bunny_cloak` (garments 138, 169): `마도기어_여` 372 de 456 camadas e `신페코크루세이더_h_여` 364, contra o SPR compartilhado de 9 imagens (sem SPR próprio: quase toda animação exceto idle e attack 1 fica em branco); `c_evil_scythe` e `c_sakura_wing` (garments 79, 83): `kagerou_여` 16 camadas em pick up e cast (imagens 7–8 de um SPR de 7 imagens).

- Uma execução que cria milhares de texturas em uma única sessão do editor pode perder o dispositivo de GPU: a primeira execução de headgears terminou em `d3d12: Device removed (887a0005)` ao enviar uma sheet de 128 × 128, e o Unity fechou. O ledger fez a nova execução retomar (os headgears já gravados foram `Skipped`). Garments (R1) é a maior execução desse tipo: se recorrer, executá-los em partes ou iniciar o editor com `-force-d3d11`.
- O salvamento do ledger de ground items falhou uma vez com `IOException` 1224 (`spritesheets.json` mapeado por outro processo); a nova execução passou. Não reproduzido desde então.

- **Memória de textura (T7.6, spec §5).** Cada sheet contada uma vez pela pasta do seu primeiro SPR; RGBA32 (4 bytes por pixel, sem mipmaps) mais o índice de 8 bits das 566 sheets prontas para paleta:

| Category | Sheets | Texture memory |
|---|---|---|
| Monsters | 1,274 | 3,546 MB |
| Bodies | 489 | 1,664 MB |
| Headgears | 2,766 | 818 MB |
| NPCs | 940 | 223 MB |
| Effects | 172 | 191 MB |
| Garments | 242 | 147 MB |
| Weapons | 1,186 | 120 MB |
| Homunculi | 19 | 46 MB |
| Ground items and skill icons | 8,031 | 34 MB |
| Heads | 104 | 13 MB |
| Shields | 24 | 0.4 MB |
| **Total** | **15,247** | **6,801 MB** |

  Por sheet: mediana 4 KB, 90 % ≤ 1 MB, 99 % ≤ 8 MB; 34 sheets de 16 MB ou mais, a maior com 32 MB (2048 × 4096, monstros grandes como `knight_of_abyss2`, `firepit`). Apenas as sheets dos sprites exibidos são carregadas. Meta definida pelo dono: D24.

## 10. Rastreabilidade

Todos os testes passam em 2026-11-21 (T7.6): 348 testes EditMode do catálogo, da importação de sprites e do catálogo de runtime, 0 falhas, 0 pulados (os `NeedsData` com dados reais incluídos), e o PlayMode `SpriteCatalogPlayTests`. Evidência das verificações do dono: `evidence/t7.5-review.md`.

| FR | Plan sections | Tests | Evidence |
|---|---|---|---|
| FR-1 | 4.1, 4.2, 4.3.1, 4.4, 4.5, 6 | `RoUnitPlannerTests`, `RoJobTablesTests`, `SpriteCatalogTests`, `SpriteCatalogPlayTests`, `RoCatalogReferenceTests` (Poring, um nome em ambas as pastas) | T7.5 linhas 1; §9 monsters, NPCs, homunculi |
| FR-2 | 4.2, 4.3.2, 4.4, 4.5, 6 | `RoBodyPlannerTests`, `BodyEntryTests`, `PlayerJobTests`, `RoCatalogReferenceTests` (três bodies) | T7.5 linhas 2–4; D23 |
| FR-3 | 4.3.3, 4.4, 4.5, 6 | `RoHeadPlannerTests` (em `RoBodyPlannerTests.cs`), `HeadEntryTests`, `RoCatalogReferenceTests` (cabelo 1) | T7.5 linha 5 |
| FR-4 | 4.3.4, 4.3.5, 4.3.6, 4.3.7, 4.4, 4.5, 6 | `RoEquipmentPlannerTests`, `RoViewIdTablesTests`, `RoItemDbTests`, `EquipmentEntryTests`, `RoCatalogReferenceTests` (2220, 2189, 1201, asas de anjo) | T7.5 linhas 6–9, 14 |
| FR-5 | 4.3.8, 4.5, 6 | `RoStaticPlannerTests`, `RoItemTableTests`, `RoCatalogReferenceTests` (501) | T7.5 linha 10 |
| FR-6 | 4.3.9, 4.5, 6, D25 | `RoStaticPlannerTests` (effects, emotes, extras), `RoCatalogReferenceTests` (emote 0, cart 1, a flecha da Chuva de Flechas) | T7.5 linhas 11–12; índice de emote Confirmed |
| FR-7 | 4.3.8, 4.5, 6 | `RoStaticPlannerTests` (skill icons), `RoCatalogReferenceTests` (skill 5) | T7.5 linha 13 |
| FR-8 | 3, 4.6, 6 | `RoCatalogOutputPathsTests`, `RoCatalogAddressablesTests`, `RoCatalogReferenceTests` (sheets distintas = hashes de SPR distintos) | T7.5 linha 15; §9 garments |
| FR-9 | 2, 4.7, 5, 6 | `RoCatalogPipelineTests`, `RoCatalogEntryConverterTests`, `RoCatalogImporterTests`, `RoSpriteConverterTests` | §9: toda segunda execução toda `Skipped` |
| FR-10 | 4.3, 4.7, 6 | `RoCatalogPlanTests`, os testes de planejador, `RoCatalogReferenceTests` (cada lacuna uma vez, por categoria) | §9 avisos por categoria; D22 |
| FR-11 | 4.9, 6 | `RoCatalogImporterTests` (janela de busca) | T7.5 (toda linha por `RoCatalogLookupWindow`) |
| FR-12 | 4.2, 4.8, 6 | `RoImportSettingsTests`, `RoCatalogTablesTests`, `RoLuaReaderTests`, `RoLubReaderTests`, `RoSmallTablesTests`, `RoOwnTablesTests` | T5.8 configuração de idioma da tabela de itens |
