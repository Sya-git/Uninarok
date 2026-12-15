# SPEC-0019: Janela de skills

| | |
|---|---|
| **Status** | Implemented |
| **Emenda** | 2026-12-11, três revisões visuais do responsável, aprovada em 2026-12-11 |
| **Created** | 2026-12-06 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0018](../0018-ui-windows/spec.md) (janelas, aparência, input), [SPEC-0015](../0015-skills/spec.md) (lista de skills, uso), [SPEC-0014](../0014-skill-data/spec.md) (catálogo), [SPEC-0010](../0010-world-session/spec.md) (sessão, cursor), [SPEC-0008](../0008-sprite-catalog/spec.md) (ícones), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Em build de release ninguém aprende nem usa uma skill: só as ferramentas dev da SPEC-0015 fazem isso. Esta spec dá ao jogador a janela de skills.

## 2. Objetivos

1. O jogador vê, aprende e usa suas skills em build de release.

## 3. Fora de escopo

- Comportamento e aparência das janelas: SPEC-0018.
- Regras de uso, alcance, delay e recusa: SPEC-0015.
- Barra de atalhos: SPEC-0020.
- Reiniciar a distribuição de pontos no servidor: o Resetar só descarta pedidos ainda não aplicados.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído). FR-1, FR-8 e FR-9 foram emendados em 2026-12-11 e passaram a Implementado após a aprovação do responsável em 2026-12-11.

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | `Alt+S` abre e fecha a janela de skills; sair do jogo a fecha. Ela tem uma grade de 7 colunas, com abas como no cliente original: a aba 1 traz as skills de novice e da 1ª classe; a aba 2, as das classes seguintes (2ª e transcendida); a aba "Etc", as skills que o servidor envia e não estão na árvore do job (por exemplo, dadas por carta). Cada skill ocupa o espaço que o cliente original lhe dá. O espaço mostra o nome acima (cortado na largura do espaço), o ícone e o nível aprendido abaixo (vazio se 0). Skill não aprendida tem o ícone em cinza. O ícone de uma skill que o cliente guarda só como animação (por exemplo Habilidades Básicas) mostra o primeiro quadro. A moldura é a do cliente moderno: corpo branco com listras cinza-claras, borda dupla arredondada cinza, barra de título azul-clara com o ícone redondo azul à esquerda e rodapé de 32 px (peças da skin base: valem para todas as janelas). Medidas, fontes e cores seguem as capturas 1:1 do responsável: grade com cerca de 561 px de largura e espaços de cerca de 80 px; nome e nível na altura de texto da captura; nível em cinza escuro, só o escolhido menor que o aprendido em rosa. O rodapé diz `Pontos de Habilidade: N`. | Um swordsman vê, na aba 1, as skills de novice e de swordsman nos espaços do cliente. Teleport de uma carta aparece em "Etc". Com a janela aberta ao lado da captura de referência, a moldura, as fontes e as medidas são as mesmas, e Habilidades Básicas mostra o ícone. `SkillWindow.uxml`, `SkillCell.uxml` e `SkillRow.uxml` abrem no UI Builder. | Emendado (T9.1) |
| FR-2 | M | A janela mostra os pontos de skill que o servidor envia, sem calculá-los. Lista e pontos se atualizam sem reabrir. | Após aprender, o valor é igual ao de `@stats`. | Implementado |
| FR-3 | M | Enquanto há pontos, a skill que pode subir tem o fundo em azul. Clicar nela soma um nível pendente (`+1` em vermelho ao lado da skill) e gasta um ponto do rodapé, que passa a mostrar os pontos restantes, os pendentes em vermelho e o total (`0(1) / 1`). Clicar numa skill cinza (com pré-requisito faltando) soma os níveis pendentes que faltam nos pré-requisitos e nela, desde que os pontos bastem. O botão Aplicar pede ao servidor cada nível pendente (`0x0112`); o botão Resetar descarta os pendentes. Os dois ficam desabilitados sem pendentes. O nível só muda com a resposta do servidor. Fechar a janela (Esc ou X) descarta os pendentes. | Com 0 pontos nenhuma skill fica azul. Com 1 ponto, clicar em Diminuir Agilidade mostra `+1`; Aplicar gera um só pedido; Resetar o remove sem enviar nada. | Implementado |
| FR-4 | M | Algumas skills permitem escolher um nível menor que o aprendido, conforme os dados do cliente. Nelas, a janela tem setas para escolher de 1 ao aprendido, começando no aprendido. As outras usam sempre o aprendido, sem setas. O nível escolhido é lembrado entre sessões, por personagem; ao entrar no jogo, é limitado ao nível que o servidor diz estar aprendido. | Fire Bolt tem as setas. Endure e Warp Portal não. Com Fire Bolt aprendida no 5 e escolhida no 3, ao reentrar ela continua no 3; se o servidor diz 2, fica no 2. | Implementado |
| FR-5 | M | Duplo clique numa skill ativa aprendida a usa no nível escolhido, como na SPEC-0015. Passivas não têm uso. Os cliques do duplo clique também valem como no FR-3 (tenta subir a skill se há pontos): é o comportamento do cliente original, mantido por ora. | Endure é usada na hora. Fire Bolt com nível 3 escolhido arma o cursor e lança o 3. | Implementado |
| FR-6 | M | Com o mouse sobre uma skill, aparece o nome completo. Se ela tem pré-requisitos, a skill e cada pré-requisito (cumprido ou não) ficam em vermelho, com o nível necessário ao lado, no lugar do azul, até o mouse sair. Os pré-requisitos vêm dos dados do cliente. | Sobre Diminuir Agilidade, ela, Aumentar Agilidade e Curar ficam vermelhas, cada pré-requisito com o nível necessário. | Implementado |
| FR-7 | S | Se um pré-requisito ainda não adquirido está em outra aba, o título dessa aba também fica vermelho durante o hover. | Sobre uma skill de 2ª classe que precisa de uma da 1ª, a aba 1 fica vermelha. | Implementado |
| FR-8 | S | No canto inferior esquerdo da janela aparece o personagem atual, sentado, com a aparência que ele tem no jogo. O personagem fica sentado olhando para baixo e à direita (sudeste na tela, como na referência). Quando o mouse sai de nenhuma skill e passa para uma skill, ele faz um único `/doridori` (cabeça para a esquerda, para a direita, e volta reta) e para; ficar com o mouse na skill não repete o giro. A cabeça, com cabelo e cobertura, aparece inteira, sem corte no alto da área. Só o personagem da janela se mexe: o do mapa não muda e nenhum pacote é enviado. O personagem é desenhado em escala 1:1 (1 pixel do sprite = 1 pixel da interface): corpo de cerca de 49 × 70 px, a cerca de 6 px da borda esquerda, com os pés dentro do rodapé, a cerca de 12 px da borda inferior. | Ao passar o mouse de Curar para Teleporte, a cabeça do personagem da janela gira; o personagem no mapa não se move. Ao lado da captura de referência, o personagem tem o mesmo tamanho e a mesma posição. | Implementado |
| FR-9 | M | O botão de minimizar da barra de título alterna a janela entre a grade e uma lista; apertar de novo volta à grade. A lista é uma coluna rolável, uma skill por linha: ícone, nome (cinza se não aprendida), nível (`Nv :9`) e `Passiva` nas passivas, ou o SP do nível escolhido (`Sp : 25`) nas ativas aprendidas. A skill que pode subir tem um botão `Lv UP`; a que permite escolher nível tem as setas (`Nv : 5 / 5`). Rodapé, Aplicar, Resetar, pontos pendentes, hover e duplo clique valem como na grade. Medidas da captura 1:1 do responsável: janela de cerca de 332 × 405 px; linhas com cerca de 30 px de passo e ícone de 24 × 24; `Nv : 3 / 3` e `Sp : 65` em colunas com vão claro entre elas; barra de rolagem fina e clara; rodapé de 32 px com `Pontos de Habilidade: N`; Aplicar e Resetar de cerca de 58 × 18 px. | Em Curar aprendida no 5, a lista mostra `Nv : 5 / 5` com setas e `Sp : 25`. Minimizar de novo volta à grade. Ao lado da captura de referência da lista, a moldura, as fontes, as colunas, a barra e os botões têm o mesmo tamanho. | Implementado |
| FR-10 | M | Clique com o botão direito numa skill (grade ou lista) abre a janela de descrição dela: título com o nome da skill e o texto de descrição dos dados do cliente (nível máximo, pré-requisitos, tipo, descrição e a tabela por nível). Há uma janela de descrição só: outro clique direito troca o conteúdo. Ela é arrastável e fecha com `Esc` e pelo X; aberta pela janela de skills, fecha junto com ela. Um botão de relógio na janela abre a janela "Informação de Conjuração": o nome da skill e, por nível, a conjuração fixa e variável e a espera pós-conjuração e recarga, em segundos, do banco de skills do servidor. Ela é arrastável, fecha com `Esc`, pelo X e junto com a de descrição. Sem esses dados, o botão fica desabilitado. Skill sem descrição mostra só o nome. A janela mostra o rodapé da skin (borda arredondada de baixo) e o botão é o relógio do cliente original, antes do X. A janela de conjuração também mostra o rodapé da skin. | Clique direito em Teleporte mostra "Nível máximo: 2", "Pré-requisitos: Revelação 1", "Tipo: Ativa", a descrição e as linhas `[Nv 1]` e `[Nv 2]` com o SP. Fechar a janela de skills fecha a de descrição. O relógio em Aumentar Agilidade mostra 10 níveis com fixa 0.2s, variável 0.8s e recarga 0s. | Emendado (T9.4) |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: um novice sobe de nível, aprende skills pela janela e as usa.
- O responsável confirma o visual no jogo, com a janela ao lado das capturas de referência (moldura, fontes, tamanho do personagem, ícone de Habilidades Básicas).
- Os testes rodam sem servidor.
- Com a janela aberta e parada, a interface não gera lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406 (Hercules). Interface em UI Toolkit.
- A interface não envia nem recebe pacotes: mostra o estado do jogo e repassa os pedidos do jogador.
- Na troca de mapa o servidor não reenvia os pontos de skill (`clif.cpp`, `connect_new`).
- Os dados de skills do cliente dão a escolha de nível (`bSeperateLv`), o espaço de cada skill (`skilltreeview.lub`), os pré-requisitos (`_NeedSkillList`) e o SP por nível (`SpAmount`). O texto de descrição de cada skill vem de `skilldescript.lub`. Os tempos de conjuração não estão no cliente: vêm do `db/re/skill_db.conf` do Hercules, gravados no catálogo na importação. O catálogo da SPEC-0014 ainda não guarda nenhum dos cinco; esta spec os acrescenta.
- As ferramentas dev da SPEC-0015 continuam como estão.
- Fonte (família): mantém-se a do projeto; a de referência é uma fonte de pixel (tipo Gulim/Tahoma) e a escolha da família fica com o responsável (plan P8).
- `Alt+S` no editor do Unity abre o menu Services do Windows antes do Input System; em build funciona. Ignorado por decisão do responsável (BACKLOG).

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
