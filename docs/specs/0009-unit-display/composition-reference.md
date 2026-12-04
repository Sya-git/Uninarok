# Referência de composição: como o cliente monta uma unidade

| | |
|---|---|
| **Belongs to** | [SPEC-0009](spec.md) (material de referência, normativo para o seu tópico) |
| **Status** | Draft (2026-11-22, T0.2) |
| **Data set** | `Uninarok-client/Assets/Editor/GRF Resources~/data/luafiles514/lua files/` (cliente LATAM), descompilado com GRF `Lub.Decompile()` por meio de `RoLubReader` |
| **Other evidence** | as próprias funções de acesso do cliente (`*_f.lub`, citadas abaixo), os dados ACT importados, roBrowserLegacy `EntityRender.js` (outro cliente, chamado aqui de **roBrowser**), Hercules `unit.cpp` |

**Confirmed**: lido nos dados ou na própria função do cliente. **Candidate**: consistente com os dados, ainda não comparado com o visualizador de referência (dono, T8.1). Nada aqui foi comparado com o cliente original nem com o visualizador de referência no T0.2: nenhum dos dois roda do lado do implementador. O dono comparou o conjunto de referência (§7) no T8.1 (2026-11-22): tudo certo. Uma regra ainda marcada como Candidate é uma que esse conjunto não mostra.

Nomenclatura: *file action* = animação × 8 + direção mostrada; *frame* = o "motion" do cliente; *direção mostrada* 0 a 7 = a direção do ACT.

## 1. Direções (FR-6)

| Afirmação | Status | Evidência |
|---|---|---|
| As direções mostradas são 0 frente, 1 frente-esquerda, 2 esquerda, 3 trás-esquerda, 4 trás, 5 trás-direita, 6 direita, 7 frente-direita (esquerda e direita da tela, como o visualizador vê) | Confirmed | `offsetitempos.lub`: `OffsetItemPos.Direction = { FRONT = 0, FRONTLEFT = 1, LEFT = 2, BACKLEFT = 3, BACK = 4, BACKRIGHT = 5, RIGHT = 6, FRONTRIGHT = 7 }`; imagens de corpo (vistas de trás em 4) |
| As direções de rede são 0 Norte, depois anti-horário (1 noroeste, 2 oeste, 4 sul, 6 leste) | Confirmed | Hercules `dirx = {0,-1,-1,-1,0,1,1,1}`, `diry = {1,1,0,-1,-1,-1,0,1}` |
| Na câmera padrão (olhando para o norte) **mostrada = (4 − rede) mod 8** | Confirmed pelas duas linhas acima | uma unidade virada para o sul (4) mostra sua frente (0); oeste (2) mostra esquerda (2); leste (6) mostra direita (6) |
| O giro da câmera é subtraído: **mostrada = (4 − rede − setor) mod 8** | Confirmed (geometria) | uma câmera girada 90° olha para o leste, então uma unidade virada para o sul mostra seu lado direito (6) |

As duas ordens correm em sentidos **opostos**: nenhum offset constante transforma uma na outra (PLAN-0009 D15).

## 2. Tabelas

### 2.1 `datainfo/tb_layer_priority.lub` — prioridade de desenho de headgear (FR-3)

`TB_Layer_Priority`: `Default_Mid = 100`, `Default_Top = 200`, `Default_Bottom = 300`, `Default_Robe = 400`; `Items_List[ACCESSORY_IDs.X] = { Default = n, Direction = { [0..7] = n }, isIgnoreRiding = true }`.

- `Default` de −300 a 404; `Direction` preenchido em 2 itens (valor −100 nas direções de frente 0, 1, 2, 6, 7), vazio em 439; `isIgnoreRiding` em 83. **Confirmed** (forma e contagens).
- Busca (função do cliente): `Direction[direction]` se dado, senão `Default`, senão por camada: 2 inferior, 3 superior, 4 médio, 8 robe. **Confirmed**.
- As partes são desenhadas em prioridade ascendente: médio, superior, inferior, robe, depois itens acima de 400; uma prioridade **negativa** é desenhada atrás do corpo. **Confirmed** para a ordem dos padrões (o roBrowser desenha médio, superior, inferior, robe); **Candidate** para "negativa = atrás do corpo".
- `isIgnoreRiding`: a prioridade do item é ignorada enquanto montado (usa-se o padrão da camada). **Candidate**.

### 2.2 `datainfo/spriterobename.lub` `RobeTopLayer` — garments na camada superior (FR-3)

Uma lista de view ids de garment, lida por `IsTopLayer(RobeID)`.

- Ela **não** põe o garment sobre o corpo em toda direção: desenhado sobre o corpo de frente, a mochila do aventureiro (view 2) e a bolsa de urso (60) cobrem o peito (imagem composta do T0.2). A regra 3 do PLAN-0009 §4.5 estava errada (D16).
- Regra **Candidate** usada: quando o §2.3 põe o garment na frente, um garment listado é desenhado acima de todo headgear; outro assume a prioridade de robe (400). Só para vistas de trás: ver §2.3.

### 2.3 `spreditinfo/_new_biglayerdir_{male,female}.lub` — garment atrás ou na frente (FR-3)

`_New_BigLayerDir_M/F[jobId][fileAction] = { frames }`. Função do cliente `_New_DrawOnTop(robe, sex, job, action, motion)`: o garment fica **por cima, a menos que seu quadro esteja listado**, caso em que fica atrás. **Confirmed** (o texto da função).

- A herança de job (`LAYER_ALL_TABLE_LIST` em `_new_2dlayerdir_f.lub`: baby, high, riding, outfit → job base) é aplicada primeiro. **Confirmed**.
- Um job sem tabela, ou uma ação não listada, fica por cima no cliente. **Confirmed** (texto). Um job **sem** tabela usa aqui o padrão do §3 (atrás quando de frente), de modo que um garment nunca cobre um peito para uma classe que o cliente não lista.
- Tamanho: `GetLayerSizeType` retorna `LAYER_BIG` para todo garment (`LayerSizeTypeList` tem uma entrada, também big): as tabelas `smalllayerdir` nunca são lidas. **Confirmed**; só as tabelas big são importadas (D16).
- Na frente do corpo, mas a vista mostra o rosto: o garment fica **sob a cabeça** (D26). Direções 0, 1, 7 e 6, exceto em idle, walk e sit, onde 6 é um lado puro como 2. Toda outra animação tem dois grupos de vistas, 0, 1, 6, 7 (frente) e 2 a 5 (atrás), e as linhas das tabelas se repetem dentro de cada grupo. **Confirmed** pelo dono para o acolyte (Attack2, quadros 5 a 8); **Candidate** para as outras classes (as mesmas linhas).
- Sexo: `SEX_FEMALE = 0`, `SEX_MALE = 1`, como `AccountSex`. **Confirmed**.

### 2.4 `spreditinfo/_2dlayer_headtobody.lub` — garment sob a cabeça (FR-3)

19.801 linhas `{ sex, job, garment view id, file action, frame }`, a última um terminador `{10,0,0,0,0}`; 19.009 distintas com ele. Jobs: só 0 (novice) e 4218 (summoner); garments 1–21 e 23–25; as ações são as direções de costas (3, 4, 5, e 2 a 5 para pick up, standby, attack, hurt e cast). **Confirmed** (forma: cada faixa de valores só cabe naquela coluna).

Significado usado: nesses quadros o garment é desenhado acima do corpo mas **sob a cabeça**. **Candidate** (pelo nome: a camada 2D vai do nível da cabeça ao nível do corpo). É o garment que se move, não a cabeça (D16).

### 2.5 `ridingspreditinfo/ridingspreditinfo.lub` — correções de montaria (FR-4)

Chama `SetHeadSprEditInfo(job, firstAction, lastAction, firstMotion, lastMotion, x, y)` e `SetBodySprEditInfo(...)`, mais `SetBodySprEditInfo_THIEFS()` / `_ACOLYTES()`, cujos corpos (`_f.lub`) chamam `SETA` (y 15), `SETB` (y 5 a 15) e `SETC` (y 10) para uma lista de jobs. Os jobs são tanto os ids de montaria (4124 Poring novice, 4142 Cerberus rogue) quanto os ids de classe (0 novice, 17 rogue), então se aplicam a unidades montadas. **Confirmed** (colunas, pelo texto do setter).

**Candidate, não aplicado** (D17): os valores contradizem nossos corpos de montaria. `(novice, action 4, frames 0–2, y 35)` moveria a cabeça 35 px em um corpo cujas âncoras estão certas (Poring novice action 4: (11, −78), (−10, −78), (11, −78), os mesmos 4 a 5 px acima das do novice comum como nas outras direções); os corpos Cerberus já chegam de 10 a 28 px abaixo da origem, e 15 a mais os afundariam. As chamadas diretas são importadas e o compositor pode aplicá-las, desligadas por padrão até o dono ver o que o cliente original faz com elas. As duas chamadas de grupo não levam argumentos (seus corpos são ignorados, D4) e são contadas como uma nota.

### 2.6 `offsetitempos/offsetitempos.lub` — offsets de headgear (FR-4)

`AddOffsetForDoram(viewId, direction, { x =, y = } [, sex])`: sex 1 masculino, 2 feminino, ausente ambos. Função do cliente: a primeira linha que casa; x, y em pixels, y para baixo. **Confirmed**. **Só doram**; não há tabela para humanos. `AddUppingBottomItem(viewId [, near, far])`: chamadas sem valores: headgears inferiores desenhados mais altos para dorams. **Candidate, não usado** (a ordem que ele muda não é conhecida).

### 2.7 `transparentitem/transparentitem.lub` — garments transparentes

122 linhas `{ id, a, b, c }` e um terminador. Os ids são view ids de **garment**, não de headgear (1 a 120; as únicas linhas além de `255, 255, 25500` são 21 *Blue Fairy Wing* `255, 255, 2000`, 36 *Gold Butterfly Wing* e 38 *Pink Butterfly Wing* `100, 200, 25500`). **Candidate**: o alpha pulsa entre a e b ao longo de c; a média é usada como alpha constante (a pulsação pertence à spec de efeitos, D18).

### 2.8 `datainfo/shadowtable.lub` — escala da sombra (FR-11)

`ShadowFactorTable[jobtbl.X | JTtbl.X] = scale`; 987 linhas, 67 zeros, as demais de 0.2 a 5; `ReqshadowFactor` retorna −1 para um job não listado = padrão 1. **Confirmed**. As primeiras classes baby têm 0.75, as segundas e terceiras classes baby **0.82**; montarias 1.5 a 2; fabre 0.5; NPC de warp 0; planta vermelha 0.

Classes baby: a escala do **corpo** é 0.8 (roBrowser `EntityView`: tamanho 4 onde outras classes têm 5; **Confirmed** pela imagem de comparação de tamanho do dono, 2026-11-22), e a da sombra é a desta tabela vezes essa (o roBrowser desenha a sombra no tamanho da entidade). Os 0.75 e 0.82 da tabela são só fatores de sombra. Classes baby, high e transcendentes tomam seus sprites do job base de `LAYER_ALL_TABLE_LIST` (§2.3).

### 2.9 Sprite de sombra

`sprite/shadow.spr` + `.act` na raiz da pasta de sprites, **não** em `이팩트/`, então o catálogo não tem um efeito com esse nome (D12 corrigido, D20). A importação Composition o converte e guarda sua referência. O roBrowser o esconde quando sentado ou morto (**Candidate**, seguido).

### 2.10 `datainfo/weapontable.lub` `Expansion_Weapon_IDs` — tipo base de arma (SPEC-0011 FR-4, FR-14)

`Expansion_Weapon_IDs[view id específico] = view id do tipo base` (Main Gauche → short sword), lido com as tabelas de view id do catálogo (PLAN-0008). Guardado como dois arrays paralelos ordenados por view id; `CompositionTables.WeaponTypeOf` responde um id listado com seu tipo base, um tipo base (0 a 30) com ele mesmo e qualquer outra coisa com 0, mão nua (PLAN-0011 4.7). Adicionado pelo T4.6 da SPEC-0011.

## 3. Ordem padrão (sem tabela necessária)

De trás para a frente. **Confirmed** pelo dono no conjunto de referência (T8.1); do roBrowser (o cliente a fixa no código).

| Facing | Ordem |
|---|---|
| Frente e lados (0, 1, 2, 6, 7) | sombra, (escudo em 2), garment, headgears abaixo de 0, corpo, cabeça, médio, superior, inferior, arma, rastro, escudo |
| Costas (3, 4, 5) | sombra, escudo, headgears abaixo de 0, corpo, cabeça, médio, superior, inferior, garment, arma, rastro |

- Escudo: atrás do corpo nas direções 2 a 5, senão por último.
- Arma e rastro: depois da cabeça em toda direção (BACKLOG: de frente a espada fica na frente da cabeça).
- Garment: atrás nas direções 0, 1, 2, 6, 7; na frente em 3, 4, 5, até o §2.3 dizer outra coisa para o job.

## 4. Anexação (FR-4)

Cabeça: posta em `bodyAnchor − headAnchor` (âncora 0 do quadro mostrado de cada um). Headgears: o mesmo com a própria âncora 0 (a âncora da cabeça cai sobre a do corpo uma vez posta a cabeça). Garment, arma, rastro e escudo não têm anexação: são desenhados na origem da unidade. **Confirmed** pelo T7.1 da SPEC-0007 (cabeça) e pelo roBrowser (headgears).

## 5. Quadros (FR-5, FR-8)

| Regra | Status | Evidência |
|---|---|---|
| Em idle e sit o corpo, a cabeça, as armas e os escudos têm 3 quadros, um por facing da cabeça (reto, direita, esquerda): o quadro **é** o facing da cabeça | Confirmed para as contagens (61 de 61 corpos, 42 de 42 cabeças, toda arma e escudo amostrados); qual dos quadros 1 e 2 é a direita: dono, T8.1 | âncoras; o roBrowser retorna `headDir` |
| Headgears e garments animados têm 24 ou 48 quadros idle: três grupos, um por facing da cabeça, tocados dentro do grupo | Candidate | 28 de 189 headgears e 1 de 28 garments amostrados; o roBrowser divide a contagem por 3 |
| Dentro de um grupo o quadro segue o tempo de quadro idle do corpo | Decision (FR-5: o relógio do corpo) | — |
| Toda outra animação: quadro do corpo, módulo a contagem de quadros da própria parte | Candidate (R2) | o roBrowser dá a volta; as contagens de walk concordam em todo arquivo amostrado |

## 6. Job ids desenhados como nada (FR-2)

- NPC de warp 45, NPC oculto 111, NPC de warp oculto 139 (45 e 111 compartilham o sprite placeholder `1_ETC_01`). **Candidate** (FR-2 da spec; nomes `JT_WARPNPC`, `JT_HIDDEN_NPC`, `JT_HIDDEN_WARP_NPC`).
- Todo job id cujo nome de sprite é `INVISIBLE` (monstros ocultos 2337, 2343, 2495, 2536, 20395, 20562, …). Nomes **Confirmed**. `JT_HIDDEN_TEST` (3296) tem o sprite do Poring e é mostrado.

## 7. Conjunto de referência

| Membro | Ids |
|---|---|
| Novice masculino | `JOB_NOVICE` 0 |
| Swordsman masculino, conjunto completo | `JOB_SWORDMAN` 1; estilo de cabelo 2, cor do cabelo 3; item de headgear superior 2220 (view 16), item de headgear inferior 2218 flu mask (view 8); garment view 1 (`천사날개`); item de espada 1101 (view 2); item de escudo 2101 (view 1) |
| Knight no peco feminino | `JOB_KNIGHT2` 13 |
| Summoner masculino (doram) | `JOB_SUMMONER` 4218 |
| Monstros | Poring 1002 (72 ações), Lunatic 1063 (64 ações) |
| NPC de cidade | Kafra 117 (`4_F_KAFRA1`, 16 ações) |
| Verificações de sombra | NPC de warp 45, planta vermelha 1078, fabre 1007 |

## 8. Resultado da importação

`Tools/Ragnarok/Catalog/Composition` nos dados completos (T1.4, 2026-11-22): `Created 1, Warnings 0` em 8,6 s, depois `Skipped 1` em 3,6 s; `composition.asset` tem 0,7 MB (texto).

| Tabela | Linhas |
|---|---:|
| Prioridades de headgear | 568 (2 com direções, 83 ignoradas enquanto montado) |
| `RobeTopLayer` | 226 |
| Trocas de camada | 15.482 em 284 tabelas (job, sex); 192 jobs herdados |
| Head to body | 3.936 linhas (sex, job, garment, action) com máscaras de quadro |
| Head edits / body edits | 20 / 4 chamadas diretas |
| Offsets de headgear de doram | 135 |
| Garments transparentes | 2 |
| Escalas de sombra | 987, das quais 67 são 0 |
| Job ids ocultos | 27: 45, 111, 139 e 24 ids `INVISIBLE` |
| Sombra no chão | `sprite/shadow`, estática (um quadro), `sprite/_sheets/0d/shadow_0dbb9009.png` |
| Tipos base de arma | 72 (view ids 31 e acima; SPEC-0011 T4.6, reconstruído em 2026-11-23: `Updated 1, Warnings 0`) |

`JOBID` é definido em `skillinfoz/jobinheritlist.lub` e `pcJobTbl` em `admin/pcidentity.lub`; `JTtbl` também deve responder às constantes de NPC (`JTtbl.JT_EDDGA3` na tabela de sombras).

## 9. Mãos (FR-17)

A regra das duas mãos é `Uninarok.Units.WeaponHands` (PLAN-0009 §4.11, D31 a D34), definida uma vez: o loader chama `WeaponHands.Of` diretamente, o combate a chama por `CatalogWeaponTypes.HandsOf` (SPEC-0011 FR-15). É uma decisão da spec, não algo lido nos dados do cliente. O servidor envia a mão direita no campo da arma e a mão esquerda no campo do escudo, cada uma o `ViewSprite` do item quando tem, senão seu item id (SPEC-0009 §6).

### 9.1 Classificação de uma mão (`Right`, `Left`)

| Valor | Mão direita | Mão esquerda |
|---|---|---|
| 0 | nenhuma | nenhuma |
| 1 a 499 (um view id) | arma do tipo `CompositionTables.WeaponTypeOf(value)` | escudo desse view id (ambíguo, contado como escudo: §9.3) |
| 500 ou mais, tipo na tabela de itens `Weapon` | arma do tipo `WeaponTypeOf(view id do item)` | arma do tipo `WeaponTypeOf(view id do item)` |
| 500 ou mais, tipo na tabela de itens `Shield` | desconhecida (um escudo só vai na mão esquerda) | escudo do view id do item |
| 500 ou mais, qualquer outro tipo, ou fora da tabela de itens | desconhecida | desconhecida |

O tipo de um item id vem de `SpriteCatalog.TryGetItemView` (a tabela de itens do cliente), nunca do número (D32). Sem catálogo ou sem tabelas de composição (ainda não carregados), todo item id é desconhecido e todo tipo é 0. Uma mão desconhecida conta como vazia para o tipo e é listada como ausente pelo loader (FR-1). `Right`, `Left` e `Of` não alocam nada e não lançam nada; as buscas são buscas binárias.

### 9.2 As duas mãos juntas (`Combine`)

`job` é o job id da aparência, não seu job base de sprite. A família assassin é `JobFamilies.IsAssassinFamily`, que é `RowJobOf(job) == 12` desde o T10.2 da SPEC-0011 (tabela de famílias em `docs/specs/0011-combat/combat-reference.md`, "Job families"): 12, 4013, 4035, 4059, 4065, 4101, e os ids acima de 4242 copiados do roBrowserLegacy (não executado): 4254 SHADOW_CROSS, 4267 SHADOW_CROSS_RIDING, 4334 GUILLOTINE_CROSS_2ND.

| Direita | Esquerda | Tipo de arma | Arma desenhada de | Escudo desenhado |
|---|---|---|---|---|
| arma | nenhuma | tipo da direita | Right | não |
| nenhuma | arma | tipo da esquerda | Left (seu sprite de arma única, D33) | não |
| arma | arma, família assassin, `CombinedType ≠ 0` | 25 a 30 | Both (a entrada combinada) | não |
| arma | arma, qualquer outro job, ou sem par combinado | tipo da direita | Right, arma esquerda não desenhada | não |
| arma | escudo | tipo da direita | Right | sim |
| katar (tipo 16) | qualquer | 16 | Right (o sprite do katar sozinho) | não |
| nenhuma | escudo | 0 | nenhuma | sim |
| nenhuma / desconhecida | nenhuma / desconhecida | 0 | nenhuma | não |

Tipos combinados, em qualquer ordem: short sword (1) + short sword 25, sword (2) + sword 26, axe (6) + axe 27, short sword + sword 28, short sword + axe 29, sword + axe 30 (sprite-catalog §3.8).

### 9.3 Por que um valor esquerdo pequeno é um escudo (R14)

**Confirmed** nas tabelas do Hercules no repositório (`Hercules-2026.09/db/`, 2026-11-23, T10.4): nenhuma arma tem `ViewSprite`, então o servidor sempre envia o item id da arma (500 ou mais), e um valor esquerdo abaixo de 500 só pode ser o view id de um escudo.

| Tabela | Entradas ativas | Entradas `IT_WEAPON` | Armas com `ViewSprite` | Entradas com `ViewSprite` (qualquer tipo) |
|---|---:|---:|---:|---:|
| `db/re/item_db.conf` | 13.182 | 1.064 | 0 | 2.282 |
| `db/pre-re/item_db.conf` | 7.311 | 708 | 0 | 803 |
| `db/item_db2.conf` | 0 (seus 38 exemplos estão comentados, nenhum é arma) | 0 | 0 | 0 |

Método: um script que remove comentários `/* */` e `//`, divide cada tabela em suas entradas `{ … }` de nível superior, e conta entradas com `Type: "IT_WEAPON"` e uma linha `ViewSprite:`. Exemplo do lado do escudo: o item 2101 Guard é `IT_ARMOR` com `ViewSprite: 1`, então o valor esquerdo 1 é Guard. Se a própria tabela de itens de um servidor algum dia der a uma arma um `ViewSprite` pequeno, essa arma na mão esquerda aparece como escudo.

### 9.4 O que o loader desenha (`UnitLoader.Player`, T10.6)

`UnitLook.RightValue` é `WeaponItem` quando dado, senão `Weapon`; `LeftValue` é `ShieldItem` quando dado, senão `Shield` (um item id diz o tipo). O loader chama `WeaponHands.Of(JobId, RightValue, LeftValue, …)` e desenha:

| Arma desenhada de | Parte da arma |
|---|---|
| Right | `Equipment(Weapon, look.Weapon, look.WeaponItem)`, com seu rastro |
| Left | o sprite de arma única do item esquerdo (`hands.Left.ViewId`, `look.ShieldItem`), com seu rastro |
| Both | a entrada combinada do tipo 25 a 30 (`TryFindEquipment(Weapon, WeaponType, 0)`), resolvida para job e sexo com o fallback de job base, com seu rastro |

A parte do escudo só é desenhada quando `DrawShield`; senão o slot do escudo fica vazio. A linha da arma de `LoadReport` termina com `[HandsResult.Describe()]` (mão direita e esquerda, tipo, `left weapon not drawn` quando for o caso); esta é uma linha encontrada, não um aviso. Uma mão desconhecida é uma linha ausente no seu slot (direita: Weapon, esquerda: Shield) com seu motivo: `right item N is a Headgear`, ou `left item N is not in the catalog`. `LoadReport.Hands` carrega o `HandsResult`.

## 10. Presets iniciais

Os quatro presets iniciais do compositor do FR-18 (`Assets/Scripts/Units/Editor/Presets/UnitComposerStarterPresets.json`, plan §4.12) usam estes item ids. Verificados contra `db/re/item_db.conf` em 2026-11-23:

| Item id | `AegisName` / `Name` | `Type` | Usado por |
|---:|---|---|---|
| 1201 | Knife | `IT_WEAPON` | "Swordsman, dagger" (direita), "Assassin, two knives" (direita e esquerda) |
| 1401 | Javelin | `IT_WEAPON` | "Swordsman, spear" (direita) |
| 1601 | Rod | `IT_WEAPON` | "Novice, rod" (direita) |

As classes são valores de `PlayerJob`: Novice 0, Swordsman 1, Assassin 12 (todos masculinos). Campos não indicados pelo plan mantêm os padrões do compositor: `UnitJob` 0 (não usado para um jogador), `BodyStyle` 0, `ClothColour` 0; estilo de cabelo 2 e cor do cabelo 3 como padrões da janela.
