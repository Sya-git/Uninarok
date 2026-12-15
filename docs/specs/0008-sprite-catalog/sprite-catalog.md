# Catálogo de sprites: o que fica onde em `data/sprite`, `data/palette` e nas tabelas lub

| | |
|---|---|
| **Belongs to** | [SPEC-0008](spec.md) (material de referência, normativo para o seu tópico) |
| **Status** | Draft (levantamento de 2026-11-19) |
| **Data set** | `Uninarok-client/Assets/Editor/GRF Resources~/data` e `…/System` (cliente LATAM, arquivos lub datados de 2025-04 a 2026-10) |
| **Method** | Arquivos lub descompilados com o GRF `Lub.Decompile()`; SPR/ACT lidos com o GRF `Spr`/`Act`; contagem de arquivos e duplicatas MD5 com ferramentas de shell. Apenas ferramentas descartáveis; nada interpreta bytes à mão. |

Status de cada afirmação: **Confirmed** (verificada nos dados), **Candidate** (consistente com os dados, ainda não verificada em um visualizador ou contra o servidor), **Open** (ver spec §7). Fatos sobre os próprios formatos SPR/ACT/PAL (ações, camadas, temporização, duplicatas) estão na [referência da SPEC-0007](../0007-spr-act-pal-sprites/act-reference.md).

Nomes de pastas em coreano: 몬스터 monstro, 인간족 raça humana, 도람족 raça doram, 몸통 corpo, 머리통 cabeça, 머리 cabelo, 몸 corpo (paletas), 남 masculino, 여 feminino, 로브 robe (garment), 악세사리 acessório (headgear), 방패 escudo, 아이템 item, 이팩트 efeito, 검광 luz de espada (rastro da arma), 유저인터페이스 interface do usuário.

---

## 1. Arquivos lub (`data/luafiles514/lua files/`)

Todos os arquivos `.lub` são bytecode Lua 5.1 (cabeçalho `ESC L u a Q`). A classe `Lub` do GRF descompila 367 dos 379; 12 já são Lua em texto puro (o GRF informa "Unrecognized file format (Lua)": leia-os como texto). O GRF decodifica constantes de string com `EncodingService.DisplayEncoding`: code page 949 (coreano) para as tabelas de `luafiles514` e a tabela de escala, UTF-8 para as tabelas de itens (PLAN-0008 §4.1, T0.3). O Mono do Unity fornece o code page 949 por conta própria; `CodePagesEncodingProvider` não está no perfil de API do Unity.

| Tabela (global) | Arquivo | Mapeia | Usada para |
|---|---|---|---|
| `jobtbl` | `datainfo/npcidentity.lub` | nome de constante → **job id** de NPCs, monstros, homúnculos, mercenários (`JT_PORING = 1002`) | id de monstro/NPC |
| `JTtbl` | `datainfo/jobidentity.lub` | nome de constante → job id das **classes de jogador** e de alguns NPCs tardios (`JT_KNIGHT = 7`, `JT_4_*` = 10xxx) | id de classe de jogador |
| `JobNameTable` | `datainfo/jobname.lub` | job id → **nome base do sprite** (`[jobtbl.JT_PORING] = "PORING"`); 5.300 entradas | nome de arquivo de monstro/NPC/homun |
| `ReqJobName(id)` | `datainfo/jobname_f.lub` | função de consulta sobre `JobNameTable` | — |
| `ShadowFactorTable` | `datainfo/shadowtable.lub` | job id → escala da sombra (0 = sem sombra) | SPEC-0009 ([composition-reference](../0009-unit-display/composition-reference.md) §2.8) |
| `PCJobNameTable` | `datainfo/pcjobname.lub` | **vazia** neste cliente | — |
| `PCJobNameTableMan`/`Woman` | `datainfo/pcjobnamegender*.lub` | job id do jogador → **nome de exibição** (localizado, não é nome de arquivo) | apenas UI |
| `ACCESSORY_IDs` | `datainfo/accessoryid.lub` | constante → **view id de headgear** (`ACCESSORY_GOGGLES = 1`), 2.859 entradas | id de headgear |
| `AccNameTable` | `datainfo/accname.lub` | view id → **prefixo de arquivo de headgear** (`"_고글"`) | arquivo de headgear |
| `SPRITE_ROBE_IDs` | `datainfo/spriterobeid.lub` | constante → **view id de garment** (`ROBE_WINGS = 1`), 330 ids (1–331, 168 não usados; T2.5) | id de garment |
| `RobeNameTable` (+ `_Eng`), `RobeTopLayer` | `datainfo/spriterobename.lub` | view id de garment → **nome da pasta do garment** (`"천사날개"`); lista de garments na camada superior | pasta de garment; ordem das camadas: SPEC-0009 ([composition-reference](../0009-unit-display/composition-reference.md) §2.2) |
| `Weapon_IDs` | `datainfo/weapontable.lub` | constante → **view id de arma** (0–102 mais expansões nomeadas) | id de arma |
| `WeaponNameTable` | mesmo arquivo | view id de arma → **sufixo do arquivo de arma** (`"_검"`, `"_1207"`) | arquivo de arma |
| `Expansion_Weapon_IDs` | mesmo arquivo | view id específico → **tipo base de arma** (Main Gauche → SHORTSWORD) | fallback quando um sufixo específico não tem arquivo |
| `WeaponHitWaveNameTable` | mesmo arquivo | tipo de arma → som de acerto | spec futura (áudio) |
| `TB_Layer_Priority` | `datainfo/tb_layer_priority.lub` | id de headgear → prioridade de desenho (Default_Top 200, Mid 100, Bottom 300, Robe 400) | SPEC-0009 ([composition-reference](../0009-unit-display/composition-reference.md) §2.1) |
| `_2dlayertoHead_list`, `BigLayerDir_*`, `SmallLayerDir_*`, `LAYER_ALL_TABLE_LIST` | `spreditinfo/*.lub` | por job, sexo, ação e frame: garment atrás ou na frente, garment sob a cabeça | SPEC-0009 ([composition-reference](../0009-unit-display/composition-reference.md) §2.3, §2.4) |
| `SetHeadSprEditInfo(...)` | `ridingspreditinfo/ridingspreditinfo.lub` | por job e ação: correção de offset de cabeça e corpo ao montar | SPEC-0009 ([composition-reference](../0009-unit-display/composition-reference.md) §2.5) |
| `OffsetItemPos` | `offsetitempos/offsetitempos.lub` | por id de headgear, direção, sexo, apenas doram: correção de offset em pixels | SPEC-0009 ([composition-reference](../0009-unit-display/composition-reference.md) §2.6) |
| `transparentItemlist` | `transparentitem/transparentitem.lub` | id de garment → alpha | SPEC-0009 ([composition-reference](../0009-unit-display/composition-reference.md) §2.7) |
| `hatEffectTable` | `hateffectinfo/hateffectinfo.lub` | id de efeito de chapéu → arquivo de efeito STR | fora de escopo (STR) |
| `ET_*`, `EMOTION_ORDERLIST` | `emotion/emotionlist.lub` | emote id (`ET_SURPRISE = 0` … `ET_YUT7 = 87`) | id do emote; a ação sai da tabela da §3.10 |
| `SKID` | `skillinfoz/skillid.lub` | constante → **skill id** (`SM_BASH = 5`); a constante em minúsculas é o nome do arquivo do ícone | ícones de skill (§3.2b) |
| `effectid`, `skilleffectinfo*`, `effecttool/*` | diversos | efeitos de skill (STR/effect tool) | fora de escopo |

**Não estão em nenhum arquivo lub:**

- **Job id do jogador → nome do sprite de corpo** é fixo no executável do cliente (`PCJobNameTable` está vazia). Os nomes são conhecidos pelas pastas (§3.3). Pergunta em aberto OQ-1.
- **View id de escudo → nome do escudo** também não tem tabela; os quatro básicos decorrem do `itemInfo` (§3.7).

## 2. Pasta `System` do cliente (`GRF Resources~/System/`)

Os arquivos lub aqui são do próprio cliente, fora do GRF. Mesmo descompilador; **a codificação do texto difere por arquivo** (abaixo), então o leitor precisa receber a codificação por arquivo.

### 2.1 itemInfo — Confirmed

| Arquivo | Itens | Id máx. | Codificação do texto | Idioma |
|---|---:|---:|---|---|
| `iteminfo_new.lub` | 17.482 | 1.220.004 | UTF-8 | Português (Brasil) |
| `english/iteminfo_new.lub` | 17.906 | 1.220.004 | UTF-8 | Inglês |
| `spanish/iteminfo_new.lub` | 17.905 | 1.220.004 | UTF-8 | Espanhol |
| `iteminfo_new_.lub`, `iteminfo_sak.lub`, `System/iteminfo.lub` | 16.035–16.712 | 1.220.000 | CP949 | cópias antigas |
| `itemInfo.lub` | 0 | — | — | stub vazio |
| `itemInfo.lua` (texto) | — | — | CP949 | cópia antiga |
| `iteminfo_f.lub` | — | — | — | carregador: `main()` chama `AddItem(...)` para cada entrada |

Campos de `tbl[itemId]` (todos os itens têm os seis primeiros):

| Campo | Significado | Uso |
|---|---|---|
| `identifiedResourceName` | nome de recurso em coreano; **sprite no chão** `아이템/<name>.spr` (17.079 de 17.482 encontrados) e o nome do ícone do item | consulta de item no chão |
| `unidentifiedResourceName` | o mesmo, para um item não identificado | consulta de item no chão |
| `identifiedDisplayName`, `unidentifiedDisplayName`, `…DescriptionName` | nome e descrição localizados | UI (spec futura) |
| `slotCount` | slots de carta | UI |
| `ClassNum` | **view id** de um equipamento visível: arma → `Weapon_IDs`, headgear → `ACCESSORY_IDs` (2.873 itens batem exatamente com `AccNameTable`), garment → `SPRITE_ROBE_IDs`, escudo → 1 `가드`, 2 `버클러`, 3 `쉴드`, 4 `미러쉴드`. 0 = nada visível. 5.044 itens têm um | consulta de equipamento |
| `costume` | item de costume (2.253) | spec futura |
| `EffectID` | id de efeito de chapéu (1.110 itens, `hatEffectTable`) | fora de escopo (STR) |

Exemplos: 501 Poção Vermelha → `빨간포션`, ClassNum 0; 1201 Faca → `나이프`, ClassNum 1 (espada curta, sufixo `_단검`); 1207 Main Gauche → ClassNum 31 (sufixo `_1207`); 2220 Chapéu → ClassNum 16 (headgear); 2101 Vembrassa → `가드`, ClassNum 1.

**Sprites por item id (Confirmed para os arquivos, owner T7.5 2026-11-21; Open em relação ao servidor).** Alguns arquivos de arma e escudo são nomeados por item id: `_1530` (Mjolnir, ClassNum 8) e `28901_방패` (ClassNum 1). O cliente parece tentar primeiro o arquivo por item id e cair no nome do ClassNum; decisão (OQ-3): view id primeiro, depois item id, depois tipo base. O owner verificou os arquivos resolvidos no visualizador de referência (T7.5: item 1201, escudo 2189); se os pacotes de aparência do servidor enviam o view id ou o item id continua **Open** até esses pacotes serem implementados (plan R6).

### 2.2 Outras tabelas de System

| Tabela | Arquivo | Mapeia | Usada para |
|---|---|---|---|
| `tbl[mobId] = { MonsterSize, MonsterEff }` | `monster_size_effect_new.lub` (e o antigo `monster_size_effect.lub`) | id de monstro → **escala de exibição** (por exemplo 1,2) e ids de efeitos anexados (`EFFECT.EF_*`) | escala do monstro: esta spec; efeitos: spec futura |
| `mapTbl` (+ `_data`, `_enUS`, …) | `mapInfo*.lub` | arquivo de mapa → nome de exibição, fundo de carregamento, aviso de entrada | spec futura (mapas/UI) |
| `mapNPCInfoTable` | `Towninfo.lub` | cidade → marcadores de NPC (nome, x, y, tipo) | spec futura (minimapa) |
| quests, conquistas, dicas, presença, evolução de pet, aeronave | `OngoingQuestInfoList*`, `achievement_list`, `tipbox*`, `CheckAttendance`, `PetEvolutionCln`, `PrivateAirplane_true` | UI e dados de jogo | fora de escopo |
| `CmdOnOffList`, `SetupMSG` | `LuaFiles514/OptionInfo`, `MsgString` | opções do cliente e seus textos | fora de escopo |

## 3. Categorias de sprite (`data/sprite/`)

As contagens são de arquivos SPR; "unique" conta conteúdos de SPR distintos (MD5).

| Pasta | SPR | Unique | ACT | Categoria |
|---|---:|---:|---:|---|
| `몬스터/` | 1.493 | 1.322 | 1.522 | monstros (e ACTs de acessórios de pet, §3.1) |
| `npc/` | 1.282 | 1.190 | 1.282 | NPCs |
| `homun/` | 21 | — | 21 | homúnculos (`lif`, `filir`, …) e mercenários (`mer_*`) |
| `인간족/몸통/` | ~548 | — | 548 | corpos de jogador humano |
| `인간족/머리통/` | 85 | — | 85 | cabeças humanas (estilos de cabelo) |
| `인간족/<job>/` | ~5.300 | — | — | armas humanas por job |
| `도람족/` | 50 | — | 50 | corpos, cabeças e armas de doram |
| `로브/` | 60.438 | **294** | 80.963 | garments (3,9 GB de ACT) |
| `악세사리/` | 4.812 | 2.830 | 4.810 | headgears |
| `방패/` | 1.320 | **29** | 1.319 | escudos por job |
| `아이템/` | 9.778 | 8.783 | 10.200 | itens no chão |
| `이팩트/` | 225 | — | 234 | efeitos de sprite, emotes, carrinhos, falcão, ícones de status, números de dano |
| `book/`, `item/` | 28 | — | 28 | animação de UI de livro; balas e munição |
| `sprite/`, `texture/`, `몸통/`, `악세서리/`, `여/`, `아이템/몸통`, `아이템/악세사리` | ~30 | — | — | cópias perdidas ou legadas (OQ-6) |

### 3.1 Monstros, NPCs, homúnculos, mercenários — Confirmed

- **Id:** um job id de `jobtbl` (`npcidentity.lub`). **Nome do arquivo:** `JobNameTable[id]` (`jobname.lub`), sem diferenciar maiúsculas de minúsculas.
- **Pasta por faixa de id** (verificado contra todos os 5.300 nomes):

| Faixa de id | Pasta |
|---|---|
| 45–999, 10001–19999 | `npc/` |
| 1001–3999, 20000+ | `몬스터/` |
| 6001–6099 (homúnculos, mercenários) | `homun/` |

- 194 nomes existem tanto em `npc/` quanto em `몬스터/` (151 idênticos byte a byte, 43 diferentes): a **faixa de id decide**, nunca a presença do arquivo.
- 319 nomes não têm SPR: modelos 3D Granny (`*.gr2`, por exemplo `Guildflag90_1.gr2`) e sprites de outras regiões. Cada um recebe um aviso de "missing".
- 29 ACTs em `몬스터/` não têm SPR (`poring_책가방.act`, `deviruchi_젖꼭지.act`, …): **acessórios de pet**. Fora de escopo; ignorados com um aviso.
- **Ações** (contagens em todos os arquivos): monstros são em sua maioria 40 (5 animações × 8), depois 64, 8, 48, 56, 72, 10, 16, 1. NPCs são em sua maioria 8 (1 animação × 8), alguns 40. Homúnculos 64 ou 56. Layout em [SpriteAction](../../data/SpriteAction.md).

### 3.2 Itens no chão — Confirmed

- `아이템/<resource name>.spr` + `.act`; os nomes são em coreano (`사과`) ou em inglês (`c_divine_phoenix`).
- **Uma ação, uma direção** (1.439 de 1.440 amostrados); normalmente um frame, uma camada, sem âncoras.
- 60 ACTs sem SPR e 6 SPR sem ACT (erros de digitação como `bs_enchntedstone`): órfãos, um aviso cada.
- **Consulta por item id:** `itemInfo[id].identifiedResourceName` (ou `unidentifiedResourceName`), §2.1; 17.079 de 17.482 itens têm sprite no chão. 7.491 nomes de recurso distintos, então muitos itens compartilham um sprite.

### 3.2b Ícones de skill — Confirmed

- Os ícones estáticos de skill são SPR na mesma pasta dos itens no chão: `아이템/<skill name>.spr`, `<skill name>` = a constante `SKID` em minúsculas (`SKID.SM_BASH = 5` → `아이템/sm_bash.spr`), de `luafiles514/lua files/skillinfoz/skillid.lub`.
- 1.295 das 1.806 entradas de `SKID` têm ícone; o restante são em sua maioria skills de monstro (`NPC_*`), que não têm.
- Uma ação, um frame, como os itens no chão. São encontrados por skill id, não por item id.
- Ícones de item para a UI (`texture/유저인터페이스/item`, `collection`, `illust`) são texturas BMP, não sprites; essas pastas estão vazias nesta exportação e pertencem a uma spec de UI.

### 3.3 Corpos de jogador — Confirmed

- `인간족/몸통/<sex>/<jobname>_<sex>.spr`, sex = `남` ou `여`. Doram: `도람족/몸통/<sex>/<jobname>_<sex>.spr`.
- `<jobname>` é coreano para os jobs clássicos (`초보자` novice, `기사` knight, `페코페코_기사` knight on peco) e inglês para os mais novos (`cardinal`, `inquisitor`). Variantes são nomes separados: montarias (`<job>_riding`, `사자…`, `타조…`, `켈베로스…`, `…알파카`, `…멧돼지`, `…포링`), roupas (`결혼` casamento, `산타`, `여름` verão, `한복`, `턱시도`, `옥토버패스트`), `_h` (alternativa transcendente), `madogear1/2`, `frog_*`.
- Subpastas `costume_1` … `costume_4` guardam estilos de corpo alternativos (`arch_mage_남_1.spr`): 102 arquivos por sexo.
- Alguns arquivos quebram o padrão (`rebellion_남_권총.spr` armas na pasta de corpo, `로드나이트_남''.spr`, pasta `_여`): reportados, não importados (OQ-6).
- **Corpos contêm apenas o corpo.** A cabeça é um sprite separado (§3.4).
- **104 ações** (13 animações × 8 direções), uma camada por frame, **uma âncora** por frame (o ponto de encaixe da cabeça), sem frames true-colour.

### 3.4 Cabeças (estilos de cabelo) — Confirmed

- `인간족/머리통/<sex>/<n>_<sex>.spr`, n = número do estilo de cabelo. Doram: `도람족/머리통/<sex>/`.
- 104 ações; **duas camadas por frame**, a primeira é sempre o índice vazio −1; uma âncora por frame.
- As cores de cabelo são paletas (§3.9).

### 3.5 Headgears — Confirmed para 79 %

- **Id:** view id de headgear (`ACCESSORY_IDs`); **prefixo:** `AccNameTable[id]` sem o `_` inicial.
- **Arquivo:** `악세사리/<sex>/<sex>_<stem>.spr` (2.266 de 2.859 ids encontrados). Doram: `악세사리/<sex>_doram/<sex>_<stem>.spr` (85 ids têm arquivo doram; os demais usam o arquivo humano).
- 593 ids não têm arquivo (itens regionais): aviso, ignorados.
- **Consulta por item id:** `itemInfo[id].ClassNum` é o view id do headgear (§2.1).
- A pasta também tem arquivos `<stem>_<sex>.spr` que `AccNameTable` não referencia (algumas dezenas de arquivos); são reportados como não referenciados.
- 104 ações (algumas 1 ou 40), uma camada, uma âncora (encaixa na âncora da cabeça). 109 arquivos têm frames true-colour.
- Os arquivos masculino e feminino costumam ser idênticos (4.812 SPR, 2.830 unique).

### 3.6 Garments — Confirmed

- **Id:** view id de garment (`SPRITE_ROBE_IDs`, = `itemInfo[id].ClassNum`); **pasta:** `RobeNameTable[id]` (`천사날개`). Use `RobeNameTable`, não `RobeNameTable_Eng` (nomes em inglês que não batem com as pastas).
- **Layout:** `로브/<folder>/<sex>/<jobname>_<sex>.act` por job, usando os **nomes de job de corpo** da §3.3 (um arquivo por job, montaria e roupa).
- Na raiz da pasta: `<folder>.spr` + `<folder>.act` (sheet comum) e normalmente `<folder>_doram.spr` (sheet doram).
- **20.901 ACTs de job não têm SPR próprio.** Eles usam a sheet da raiz (`<folder>.spr`, ou `<folder>_doram.spr` para jobs doram): verificado em `천사날개`, onde cada ACT de job indexa apenas as 9 imagens da sheet da raiz.
- Onde existe um SPR de job, ele é quase sempre uma **cópia byte a byte** da sheet da raiz (`천사날개`: 139 de 178 SPR de job idênticos à raiz; todo `로브/`: 60.438 SPR, 294 distintos).
- Os **ACTs** de job **não são cópias** (80.963 ACT, 66.897 distintos): cada job se move de forma diferente, então a animação é por item × job × sexo, enquanto a sheet de imagem é compartilhada.
- 104 ações, uma camada, uma âncora.

### 3.7 Escudos — Confirmed

- `방패/<job>/<job>_<sex>_<name>.spr`, name é um tipo de escudo (`가드` guard, `버클러` buckler, `쉴드` shield, `미러쉴드` mirror shield, `매드바니`) ou `<item id>_방패` (`2189_방패`).
- **Consulta por item id:** `itemInfo[id].ClassNum` 1 `가드`, 2 `버클러`, 3 `쉴드`, 4 `미러쉴드` (Confirmed para os escudos básicos 2101–2108). Nenhuma tabela lub guarda esta lista: é uma pequena tabela feita à mão (OQ-1).
- Os arquivos por item id (`28901_방패`, `2189_방패`, `460020_방패`) e `매드바니` pertencem a itens cujo ClassNum é 1: decisão (OQ-3): view id primeiro, depois item id, depois tipo base.
- 1.320 SPR, **29 distintos**: uma sheet por escudo, o ACT difere por job.

### 3.8 Armas — Confirmed

- `인간족/<job>/<job>_<sex><suffix>.spr`; doram `도람족/<job>/`. `<suffix>` = `WeaponNameTable[view id]`: um tipo (`_검` espada, `_단검` adaga, `_롯드` rod, `_활` arco, `_카타르_카타르` katar, empunhadura dupla `_단검_검`) ou um item id (`_1207`).
- `…<suffix>_검광.spr` e `<job>_<sex>_검광.spr` são o **rastro da arma** ("luz de espada") desenhado durante ataques; as variantes `…광` (`도끼광`, `권총광`) idem.
- **Consulta por item id:** `itemInfo[id].ClassNum` é o view id da arma (§2.1). Id específico desconhecido → `Expansion_Weapon_IDs[id]` dá o tipo base a tentar em seguida. Arquivos por item id como `_1530` (Mjolnir, ClassNum 8) sugerem que o item id é tentado cedo; decisão (OQ-3): view id primeiro, depois item id, depois tipo base.
- Os nomes de pasta de arma são o job base (`검사` swordman, `inquisitor`); montarias reusam a pasta do job (`페코페코_기사` é sua própria pasta).
- 104 ações; frames sem arma têm índice de camada −1; escala e tint estão definidos em todo arquivo amostrado.

### 3.9 Paletas (`data/palette/`) — Confirmed

| Pasta | Arquivos | Padrão | Uso |
|---|---:|---|---|
| `머리/` | 749 | `머리<style>_<sex>_<colour>.pal` | cor de cabelo para a cabeça `<style>` |
| `몸/` (+ `costume_1..4`) | 3.375 | `<jobname>_<sex>_<colour>.pal` | cor de roupa para o corpo `<jobname>` |
| `도람족/머리`, `도람족/body` | 340 | mesmos padrões | doram |

Uma paleta substitui a tabela de 256 cores de um SPR indexado; o índice 0 é transparente.

### 3.10 Efeitos e emotes (`이팩트/`) — Confirmed (owner, T7.5, 2026-11-21)

- Efeitos de sprite simples: `emotion.spr` (98 ações, uma por emote, sem direções: a ação é o id `ET_*` a partir de 15; de 0 a 14 as ações estão noutra ordem: ids 0 a 14 → ações 0, 1, 2, 3, 5, 6, 7, 8, 9, 10, 12, 11, 13, 14, 4, **Confirmed** em 2026-12-15 pelos desenhos e pela janela de emotes do cliente original), carrinhos (`손수레1..8`, `마도카트`, …), falcão e lobo (`매`, `windhawk_wolf`), status (`status-sleep`, `status-stun`), números de dano (`숫자`, `newnumber*`), armadilhas, firewall, `shield`, e assim por diante.
- As contagens de ações variam (1, 8, 5, 16, 98 …); muitos usam frames true-colour e várias camadas.
- Os efeitos de skill ficam em sua maioria em arquivos STR (`data/texture/effect`), fora de escopo.
- Fora de `이팩트/`, a categoria de efeitos tem só os extras da lista do planejador (PLAN-0008 D25): `npc/skel_archer_arrow` (8 ações, uma por direção; igual a `몬스터/skel_archer_arrow`), a flecha da Chuva de Flechas.

## 4. Consequências para a importação (insumo para o plano)

1. **Deduplicar imagens por conteúdo.** Calcular o hash do SPR (depois de aplicada a paleta); sheets idênticas são importadas uma vez. Garments passam de 60.438 SPR para 294 sheets, escudos de 1.320 para 29.
2. **Equipamento = imagens compartilhadas, animações por classe.** Um item de equipamento tem uma sheet comum, uma sheet doram e ocasionais sheets por classe; as animações (ACT) são por classe e sexo e são a maior parte dos dados (3,9 GB de ACT de garment).
3. **Deduplicar ações** dentro de um arquivo (e, onde for barato, ACTs idênticos entre arquivos): cerca de metade de todas as ações são repetições.
4. **As consultas precisam das tabelas lub** da §1, do `itemInfo` (§2.1) e de duas pequenas tabelas feitas à mão (nomes de job de jogador, nomes de escudo; OQ-1).
5. **A escala de exibição do monstro** vem de `monster_size_effect_new.lub` (§2.2).
6. **Tolerar lacunas:** animações ausentes, SPR ausente (sheet da raiz compartilhada), órfãos, nomes regionais sem arquivos.

## 5. Tabelas próprias (`Uninarok-client/Assets/Editor/RoImport/Catalog/Data/`)

Nenhum lub mapeia uma classe de jogador para o nome do seu arquivo de corpo, nem um view id de escudo para o nome do seu arquivo (OQ-1). Dois pequenos arquivos CSV ao lado do importador as guardam. Elas são **dados, não código gerado**: um primeiro rascunho foi escrito uma vez a partir dos nomes das pastas de corpo e de `PlayerJob` (TASKS-0008 T2.8), o owner o revisa e, a partir daí, o CSV é a fonte e é editado à mão. `RoOwnTables` lê ambos (PLAN-0008 §4.2).

Formato dos dois arquivos: UTF-8, uma linha de cabeçalho, linhas que começam com `#` são comentários (o rascunho marca linhas a revisar com `# note:`), sem aspas (nenhum valor contém vírgula). Uma linha malformada rejeita o arquivo, informando o número da linha.

**`class-bodies.csv`**: `BodyName,Job,Race,Kind,BaseJob`, uma linha por nome de arquivo de corpo e raça.

| Coluna | Significado |
|---|---|
| `BodyName` | o nome do arquivo sem sexo e extensão: `페코페코_기사` para `인간족/몸통/남/페코페코_기사_남.spr` |
| `Job` | o `PlayerJob` que o servidor envia para este corpo (`JOB_KNIGHT2`) |
| `Race` | `Human` (`인간족/`) ou `Doram` (`도람족/`) |
| `Kind` | `Base`, `Mount` (uma montaria de classe com id próprio, como o knight on peco, ou uma montaria de todas as classes que mantém o id da classe, como `사자기사`), `Outfit` (um corpo alternativo da classe: os corpos `_h`, `무희바지`, `턱시도`, `cart_summoner`) ou `Costume1`…`Costume4` |
| `BaseJob` | a classe cuja entrada de catálogo guarda o corpo (`JOB_KNIGHT` para o knight on peco) |

Os estilos de costume vêm das pastas `costume_1`…`costume_4`, não deste arquivo: um corpo de `costume_1/` usa a linha do seu nome com o kind `Costume1`. Arquivos que quebram o padrão `<name>_<sex>.spr` (armas na pasta de corpo, `로드나이트_남''`, o `가드_남_1` numerado, os mercenários `검용병`) não são linhas; o planejador os reporta como perdidos (OQ-6).

Fora do rascunho (sem `PlayerJob`, portanto sem linha; o planejador os reporta como arquivos que nenhuma tabela referencia): os corpos de 4ª classe (`dragon_knight`, `meister`, `shadow_cross`, `arch_mage`, `cardinal`, `windhawk`, `imperial_guard`, `biolo`, `abyss_chaser`, `elemetal_master`, `inquisitor`, `troubadour`, `trouvere`, `sky_emperor`, `soul_ascetic`, `shinkiro`, `shiranui`, `night_watch`, `hyper_novice`, `spirit_handler` e suas formas `_riding`, `_chicken`, `madogear`, `드래곤나이트`, `인퀴지터`), porque o Hercules 2026.09 não tem 4ªs classes (PLAN-0008 D18); e `구페코크루세이더`, `마도아머`, `성제융합`, `성투사`, `성투사2`, `여름2`, `옥토버패스트`, `운영자`, `운영자2`, `한복`, `dancer_b_riding`.

**`shield-names.csv`**: `ViewId,Name`: 1 `가드`, 2 `버클러`, 3 `쉴드`, 4 `미러쉴드` (os escudos básicos de `방패/<job>/<job>_<sex>_<name>.spr`). O view id de um escudo é o `ClassNum` do seu item, os mesmos ids do `ViewSprite` do Hercules (1 Guard, 2 Buckler, 3 Shield, 4 Mirror Shield, 5 livros; verificado em T2.8). O view 5 não tem arquivo em `방패/` (livros não são desenhados como escudo). Todo outro sprite de escudo é um arquivo nomeado por item id (`2189_방패`, `28901_방패`, `28902_방패`, `28942_방패`, `28945_방패`, `28946_방패`, `460020_방패`) ou por nome de recurso (`매드바니`, item 2189), alcançado por registros de item id (§3.7).
