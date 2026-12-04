# Revisões a abrir (2026-11-23)

Três prompts para `/sdd-spec NNNN --revise <change>`. Cole o texto sob cada título como a mudança. Os arquivos permanecem sem commit até que o humano aprove cada etapa. A evidência abaixo vem de uma sessão que comparou o cliente com o roBrowserLegacy (`src/DB/Jobs/WeaponAction.js`, `src/DB/Items/EquipmentRules.js`), o código-fonte do servidor Hercules e o editor ao vivo; é uma pista, não o cliente oficial. Reverifique antes de aprovar.

---

## 1. `/sdd-spec 0011 --revise` — animação de ataque: famílias de job e dual wield

**Change request**

A animação de ataque do jogador (FR-4, plan §4.7, `AttackMotions`) está errada para dois grupos de jogadores. Ambos tocam Attack1 ou Attack2 onde se espera Attack2 ou Attack3.

**A. Jobs derivados de uma primeira classe tocam Attack1 para qualquer arma.**
- `AttackMotions` tem linhas apenas para ids de job de primeira classe (0 a 25, Soul Linker 4049, Summoner 4218). `CatalogWeaponTypes.BaseJobOf` retorna o job cujos *sprites* a unidade usa (a tabela de camadas do catálogo), que para um job transcendente, de terceira classe, expandido ou de quarta classe é o seu próprio id (4008, 4054, 4066, 4252 ...). Não existe linha para ele, então o número cai para 1.
- `combat-reference.md` diz "o chamador os mapeia, T5.4". A T5.4 não fez isso.
- O roBrowserLegacy copia a linha da primeira classe para cada job derivado (`duplicateEntry` em `WeaponAction.js`).
- Medido no editor com o `NumberOf` real: 129 ids de job da tabela do roBrowser diferem dos nossos. Grupos, com a linha que cada um deve usar:
  - Knight, Crusader: transcendentes (4008, 4014, 4015, 4022), Rune Knight, Royal Guard, Dragon Knight, Imperial Guard, seus bebês, ids de segunda forma e de montaria.
  - Priest: transcendente, Archbishop, Cardinal.
  - Wizard, Sage: transcendentes, Warlock, Sorcerer, Arch Mage, Elemental Master, Soul Reaper.
  - Blacksmith, Alchemist: transcendentes, Mechanic, Genetic, Meister, Biolo.
  - Hunter, Rogue: transcendentes, Ranger, Shadow Chaser, Windhawk, Abyss Chaser.
  - Assassin: transcendente, Guillotine Cross, Shadow Cross.
  - Monk: transcendente, Sura, Inquisitor.
  - Bard, Dancer: transcendentes, Minstrel, Wanderer, Troubadour, Trouvère.
  - Ninja: Kagerou, Oboro e seus bebês. Gunslinger: Rebellion e seu bebê.
  - Não executados no editor (ids acima de 4300, inferidos da tabela): segundos jobs, Hyper Novice, Spirit Handler, Soul Ascetic, Night Watch, família Druid. Alguns têm linhas próprias no roBrowser (Hyper Novice como Super Novice, Druid, Doram).
- Primeiras classes, pré-transcendentes (4001 a 4007), bebês (4023 a 4045), Soul Linker e Summoner já coincidem.

**B. O dual wield nunca é detectado.**
- `CombatTimeline.AttackNumber` passa sempre `secondHand: false`; seu comentário diz que a segunda mão "espera os tipos de item do catálogo (T5.4)". A T5.4 não fez isso.
- O servidor envia a mão direita em `Look.Weapon` e a mão esquerda em `Look.Shield` (Hercules `clif_get_weapon_view`: o id de visual do item, senão o id do item). Um assassin com duas facas portanto é lido como uma short sword e toca Attack2; a linha da tabela para duas armas (tipos 25 a 30 → Attack3) nunca é usada.
- O roBrowser combina as duas mãos em um tipo (`mountWeapon`, `getDualWieldWeaponType` em `EquipmentRules.js`) e o usa para a animação e para o sprite.
- **Todo caso de mão deve ser tratado** (a família assassin pode usar uma arma em qualquer mão; um escudo só vai na esquerda):

  | Direita (`Look.Weapon`) | Esquerda (`Look.Shield`) | Tipo a usar | Hoje |
  |---|---|---|---|
  | arma | nenhuma | o tipo da arma direita | correto |
  | nenhuma | arma | o tipo da arma esquerda, como se fosse a única (roBrowser: `first = second`); sprite e animação | **errado: mão nua, Attack1, arma não desenhada** (registrado em `combat-dual`, primeira sessão: apenas faca esquerda) |
  | arma | arma | o tipo combinado 25 a 30 (apenas família assassin; outro job mantém o tipo da arma direita) | **errado: apenas a arma direita** |
  | arma | escudo | o tipo da arma direita; o escudo é apenas desenhado | correto |
  | arma de duas mãos | nenhuma | seu tipo | correto |
  | katar | nenhuma | tipo 16: Attack3 para a família assassin (roBrowser: `KATAR` → 2); o sprite é o sprite de katar (os ids de item 1250 a 1260 têm visual 16 na tabela de itens) | correto para um Assassin (verificado no editor: 3); errado para os jobs derivados (revisão A) |
  | nenhuma | escudo | mão nua: Attack1 (família Gunslinger: Attack2); apenas o escudo é desenhado | correto (arma 0 → mão nua); escudo desenhado se seu tipo for Shield |
- **Arma ou escudo na mão esquerda:** decidir pelo tipo (kind) do item na tabela de itens (`TryGetItemView` → kind Weapon ou Shield), como o roBrowser faz por faixa de id de item. Um valor esquerdo pequeno (um id de visual) é ambíguo: tratá-lo como escudo, como o comentário de `CombatTimeline` já alerta. Pares e a tabela de combinação: short sword + short sword 25, sword + sword 26, axe + axe 27, short sword + sword 28 (qualquer ordem), short sword + axe 29, sword + axe 30.

**Esperado após a mudança**
- Todo id de job que o roBrowser lista toca a animação da linha de sua primeira classe para cada tipo de arma (usar o roBrowser como pista, verificar contra as observações do dono).
- Um jogador da família assassin com duas armas toca Attack3; com uma arma na mão direita, como hoje; com uma arma apenas na mão esquerda, o ataque dessa arma sozinha (Attack2 para uma faca), não Attack1; um escudo na mão esquerda nunca muda o ataque.
- Testes para cada linha da tabela de mãos, incluindo um katar (Attack3, assassin e um job assassin derivado), um escudo com a mão direita vazia (Attack1) e um valor esquerdo que é um id de visual de escudo.
- Testes: um teste orientado por tabela sobre as famílias de job (id derivado → número esperado para cada tipo de arma), um teste de dual wield alimentado pela captura `combat-dual`, e `combat-reference.md` atualizado na mesma mudança.
- Fora de escopo: o sprite da segunda mão (revisão 2).

**Questão em aberto a levar ao dono:** Taekwon, Star Gladiator, Gangsi e Death Knight também não têm linha no roBrowser (Attack1). Manter como está?

---

## 2. `/sdd-spec 0009 --revise` — sprite de dual wield e cores transcendentes

**Change request**

**A. O sprite de dual wield mostra uma arma.**
- `UnitLoader` carrega `Look.Shield` como um `EquipmentKind.Shield`. Um item de arma na mão esquerda é reportado como "is a Weapon" e não é desenhado. A mão direita carrega o sprite de arma única.
- **Casos de mão** (mesma tabela da revisão 1): apenas arma direita, **apenas arma esquerda (a arma esquerda é desenhada como a única arma, com o sprite de arma única do seu tipo)**, duas armas (sprite combinado), arma e escudo (ambos desenhados). Um escudo só vai na mão esquerda. Qual valor esquerdo é arma e qual é escudo vem do tipo (kind) do item, não do número.
- O catálogo já tem os sprites combinados (sufixo como `_단검_검`, tipos de arma 25 a 30; sprite-catalog.md §3.8). O compositor precisa do tipo combinado a partir das duas mãos (short sword + short sword = 25, sword + sword = 26, axe + axe = 27, short sword + sword = 28, short sword + axe = 29, sword + axe = 30) e deve escolher o sprite por ele, para um job da família assassin.
- A janela do compositor Unity provavelmente mostra duas lâminas porque o tipo combinado é digitado diretamente como o id de visual da arma; isso não reflete o que o servidor envia.
- Compartilhar a regra "duas mãos → tipo combinado" com a revisão 1 (um só lugar, usado pelo combate e pelo loader).

**B. As classes transcendentes mostram as cores das classes normais (relato do dono, causa não verificada).**
- Hipótese a confirmar ou rejeitar: um job high ou transcendente que não tem corpo próprio é desenhado com o corpo e as paletas do seu job base (`UnitLoader.SpriteJob`, `Palette`), então as cores de roupa e cabelo vêm do conjunto de paletas do job base.
- Verificar como o roBrowser e o cliente oficial escolhem a paleta para jobs transcendentes e high (nome do arquivo de paleta por job, um deslocamento, ou um conjunto separado), e quais ids de job são afetados (primeiras classes high 4001 a 4007, transcendentes 4008 a 4022, jobs de terceira classe, bebês).
- Relatar a causa antes de propor um requisito; se a causa for dado (o catálogo não tem as paletas), dizê-lo.

**Esperado após a mudança**
- Um assassin com duas facas mostra ambas as armas em todas as direções e ataques, e seu ataque toca Attack3 (com a revisão 1).
- Um assassin com uma faca apenas na mão esquerda mostra essa faca; com uma faca e um escudo, mostra ambos; com um katar mostra apenas o sprite do katar; com apenas um escudo (mão direita vazia) mostra apenas o escudo.
- Os presets do compositor (revisão 3) armazenam a mão esquerda como arma ou escudo.
- Uma classe transcendente mostra suas próprias cores para cada índice de cor de roupa e cabelo; evidência por screenshot do compositor.

---

## 3. `/sdd-spec 0009 --revise` — presets no compositor Unity (`RoUnitComposerWindow`)

**Change request**

Adicionar presets nomeados à janela do compositor, para que um visual possa ser salvo e recuperado em vez de refeito à mão. Exemplos a suportar: swordsman com uma adaga, swordsman com uma lança, novice com um cajado; também assassin com duas mãos para dual wield (precisa do campo de arma da mão esquerda da revisão 2).

**O que um preset guarda:** tudo que a janela define para a unidade: job, sexo, estilo e cor de cabelo, cor de roupa, estilo de corpo, os três acessórios de cabeça, vestimenta (garment), arma (id de visual ou id de item), escudo ou arma da mão esquerda (id de visual ou id de item), além da animação, direção e quadro que a janela mostra (decidir quais destes pertencem).

**Behaviour**
- Escolher um preset em uma lista: a janela mostra esse visual na hora.
- Salvar o visual atual como um novo preset (nome), sobrescrever o selecionado, renomear, excluir.
- Os presets sobrevivem a uma reinicialização do editor e a um domain reload.
- Um preset que se refere a algo que o catálogo não tem mais carrega o que for possível e avisa uma vez; não falha.
- Nenhuma mudança no código de runtime: apenas editor. Nenhuma biblioteca de terceiros nova.

**Perguntas para o dono (colocar nas questões em aberto da spec):**
1. Compartilhado com a equipe (arquivos no repositório) ou por usuário (sem commit)?
2. Um preset inclui a animação, a direção e o estado de reprodução, ou apenas o visual?
3. Um conjunto inicial fixo (os três exemplos acima) distribuído com o repositório?

---

## 4. Nota do BACKLOG (não é uma revisão) — itens do servidor que o cliente LATAM não tem

Não é um bug do cliente. A tabela de itens importada é a do cliente LATAM; o servidor carrega `db/re/item_db.conf` mais `db/item_db2.conf` (build renewal, `ENABLE_RENEWAL` ON), que contêm itens que o cliente LATAM não lista. Medido em 2026-11-23: 128 das 1.064 armas de `item_db.conf` estão ausentes da tabela importada (exemplos: katars 1272, 1283, 1286, 1288, 1298, 28002; Claymore 1190; Muramasa 1177; lanças 1423, 1424, 1427), e itens de `item_db2.conf` como 1998 (Jeramiah's Jur) e 1999 (Zed's Staff) também estão ausentes. O dono confirma que esses itens não existem na LATAM.

O que acontece se um deles for equipado alguma vez (um comando de GM, uma conta de teste): a arma é lida como mão nua e não é desenhada. Isso coincide com o que o cliente LATAM real também não poderia mostrar.

Nota para o backlog, uma linha: `Hercules-2026.09/db/re/item_db.conf` e `db/item_db2.conf`: itens que a tabela do cliente LATAM não lista (cerca de 12% das armas); não entregá-los a jogadores, ou aceitar a mão nua. Uma possível verificação na importação: listar os itens do servidor sem entrada na tabela do cliente.

Os katars na tabela do cliente usam todos o visual 16 (85 de 85, incluindo as séries 28000 e 610000), então a animação e o sprite de katar não precisam de mudança.
