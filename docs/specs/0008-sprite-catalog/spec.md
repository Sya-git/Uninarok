# SPEC-0008: Catálogo de Sprites (unidades, equipamentos, itens, efeitos)

| | |
|---|---|
| **Status** | Implemented (2026-11-21) |
| **Created** | 2026-11-19 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0007](../0007-spr-act-pal-sprites/spec.md) (conversão de um sprite) |
| **Reference** | [sprite-catalog.md](sprite-catalog.md) (qual tabela mapeia o quê, onde fica cada categoria), [SpriteAction](../../data/SpriteAction.md) |
| **Plan** | [plan.md](plan.md) |
| **Tasks** | [tasks.md](tasks.md) |

## 1. Por quê

O servidor fala em ids: o job id de um monstro, a classe e o sexo de um jogador, o item id ou view id de um equipamento. Os arquivos do cliente têm nomes em coreano, espalhados em pastas por categoria, e ligados a esses ids por tabelas lub e pela tabela de itens do cliente. Sem um catálogo o jogo não consegue mostrar o que o servidor envia. Os dados também são muito repetitivos (60.438 SPR de garment são 294 sheets distintas; uma sheet serve a todas as classes enquanto a animação muda por classe), então o catálogo precisa agrupar por objeto de jogo, não por arquivo. A importação precisa poder rodar por categoria porque uma execução completa cobre cerca de 95.000 arquivos de sprite.

## 2. Objetivos

1. Encontrar todo sprite que o jogo mostra a partir do que o servidor envia, com os fallbacks do cliente.
2. Uma entrada de catálogo por objeto de jogo (um monstro, um garment, um estilo de cabelo), não por arquivo.
3. Importar uma categoria, várias ou tudo, com um relatório claro.

## 3. Não objetivos

- Converter SPR/ACT/PAL (SPEC-0007).
- Compor um personagem (ordem das camadas, offsets, correções de montaria), efeitos STR e de chapéu, acessórios de pet, monstros 3D (Granny), nomes e descrições de itens na UI, sombras: as tabelas ficam documentadas na referência para specs futuras.

## 4. Requisitos

Prioridade: **M** = must, **S** = should.

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Monstros, NPCs, homúnculos e mercenários: uma entrada por job id com seu sprite e a escala de exibição da tabela de monstros do cliente. A pasta segue as faixas de id do cliente, não a presença de um arquivo. | Poring (1002) retorna seu sprite na escala 1; um id cujo nome existe tanto na pasta de NPC quanto na de monstro retorna aquele que sua faixa de id seleciona. |
| FR-2 | M | Corpos de jogador: uma entrada por classe, com sprites por sexo, raça (humano, doram) e variante (montaria, roupa, estilo de costume) e as paletas de roupa da classe. | Novice masculino, cavaleiro em peco feminino e summoner masculino retornam seus corpos; uma paleta de roupa se aplica. |
| FR-3 | M | Cabeças: uma entrada por estilo de cabelo, por sexo e raça, com suas paletas de cabelo. | O estilo 1 masculino retorna sua cabeça; uma paleta de cabelo se aplica. |
| FR-4 | M | Equipamento: uma entrada por equipamento visível (headgear, garment, arma com seu rastro, escudo), encontrada por view id e por item id. Uma entrada guarda a sheet de imagem para classes comuns, a sheet para doram, sheets opcionais por classe e as animações por classe e sexo. Pedir uma classe e um sexo retorna a sheet dessa classe se houver, senão a sheet de doram ou a comum, junto com a animação dessa classe; uma animação de classe ausente cai em fallback como no cliente (arma: tipo específico → tipo base). Equipamento nunca cai em fallback para outra ação: uma ação vazia ou ausente não desenha nada (uma arma fica oculta durante a caminhada). Unidades (monstros, NPCs) caem em fallback para idle. | Um garment usado por 178 arquivos de classe guarda suas sheets comum e doram uma única vez e retorna a animação certa para um cavaleiro e para um summoner; o item 1201 (Faca) retorna a arma de espada curta para um espadachim. |
| FR-5 | M | Itens no chão: encontrados por item id (identificado e não identificado) e por nome de recurso; itens que compartilham um recurso compartilham uma entrada. | O item 501 mostra a poção vermelha no chão. |
| FR-6 | M | Efeitos simples: emotes por emote id; outros sprites de efeito (carrinhos, falcão, status, números) por nome. | O emote 0 toca "surprise"; o carrinho 1 aparece. |
| FR-7 | M | Ícones de skill: encontrados por skill id; estáticos (um frame). | A skill 5 (Bash) mostra seu ícone. |
| FR-8 | M | Saída organizada: as entradas são agrupadas em uma pasta por categoria (monstros, NPCs, homúnculos, corpos, cabeças, headgears, garments, armas, escudos, itens no chão, ícones de skill, efeitos, paletas), com as sheets de imagem compartilhadas mantidas separadas das entradas. | O projeto mostra uma pasta por categoria; nenhuma sheet de imagem é duplicada. |
| FR-9 | M | Importação por categoria: o menu de importação oferece cada categoria isoladamente, qualquer seleção de categorias e tudo. Uma execução importa apenas o que precisa da SPEC-0007 (sheets compartilhadas convertidas uma vez, mesmo entre categorias) e reporta por categoria: entradas, sheets, ações, avisos, tempo. | Importar apenas monstros não toca em equipamentos; importar equipamentos depois de monstros não reutiliza dados obsoletos e não reimporta nada que já esteja atual. |
| FR-10 | M | Lacunas são avisos, não falhas: um nome de tabela sem arquivo, um arquivo que nenhuma tabela referencia, um ACT ou SPR órfão, uma pasta legada perdida geram um aviso cada; o restante continua. | Uma execução completa termina e lista cada lacuna uma vez, agrupada por categoria. |
| FR-11 | S | Pré-visualização de consulta: no editor, informar um id (job id, item id, view id + classe + sexo) e ver a entrada resolvida tocar. | Informar o item 2220 com cavaleiro masculino mostra o chapéu sozinho. |
| FR-12 | M | Escolha da tabela de itens: uma configuração do projeto seleciona o idioma da tabela de itens que alimenta as consultas de itens no chão e de equipamentos (português, inglês ou espanhol). Português é o padrão. | Com a configuração em inglês, o item 501 é resolvido pela tabela em inglês; um projeto novo usa português. |

## 5. Critérios de sucesso

- As consultas de referência (aceitação de FR-1 a FR-6) resolvem para os arquivos que o cliente original usa.
- Uma importação completa termina; por categoria registra entradas, sheets distintas, ações armazenadas, avisos e tempo, e a memória de texturas fica dentro de uma meta que o owner define a partir desses números.

## 6. Premissas e restrições

- Ids e nomes vêm das tabelas lub do GRF e da tabela de itens `System` do cliente, lidas pela biblioteca de GRF; o documento de referência lista todas as tabelas usadas.
- A tabela de itens (`itemInfo`) vem em três idiomas; apenas seus nomes de recurso e view ids são usados aqui. Português é o padrão, escolhido por uma configuração do projeto (FR-12).
- Para armas e escudos o view id vence, depois o item id, depois o tipo base (OQ-3). Isto fica registrado como Candidate até ser verificado com os pacotes de aparência do servidor.
- A direção do sprite é a direção de rede (`UninarokDirection`).

## 7. Perguntas em aberto

Todas resolvidas em 2026-11-20.

| # | Pergunta | Decisão |
|---|---|---|
| OQ-1 | Classe → nome do arquivo de corpo e view id de escudo → nome não estão em nenhum lub. | Manter nossas próprias tabelas pequenas nos documentos de dados compartilhados, construídas a partir dos nomes de pasta e do `itemInfo`, revisadas pelo owner. |
| OQ-2 | Nomes para as animações extras de monstros com 48–72 ações. | `Extra5`, `Extra6`, … |
| OQ-3 | O item id vence o view id para arquivos de arma/escudo nomeados por item id? | View id primeiro, depois item id, depois tipo base. |
| OQ-4 | Qual tabela de itens? | Uma configuração do projeto escolhe o idioma; português por padrão (FR-12). |
| OQ-5 | Sprites de efeito no escopo. | A pasta de efeitos inteira, por nome. |
| OQ-6 | Arquivos perdidos ou legados. | Ignorados, um aviso cada. |
