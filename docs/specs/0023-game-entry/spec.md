# SPEC-0023: Entrada no jogo

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0001](../0001-networking-core/spec.md) (conexão, fluxo, pacotes), [SPEC-0002](../0002-ro-import-foundation/spec.md) (imagens), [SPEC-0006](../0006-rsw-map-scene/spec.md) (mapas), [SPEC-0009](../0009-unit-display/spec.md) (desenho do personagem), [SPEC-0010](../0010-world-session/spec.md) (entrada no mapa), [SPEC-0016](../0016-music/spec.md) (música), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

É o caminho do jogador até o mapa. Ele informa usuário e senha, escolhe o servidor, digita o PIN quando pedido, e escolhe, cria ou exclui um personagem. Telas de carregamento e mensagens de erro acompanham o caminho, com a aparência do cliente original.

## 2. Objetivos

1. O jogador entra no jogo sem ferramentas de desenvolvimento.
2. O jogador administra os personagens da conta.
3. Toda falha mostra o motivo e deixa o jogador em uma tela da qual ele pode continuar.

## 3. Fora de escopo

- Criar conta, trocar senha e trocar e-mail.
- Renomear personagem, serviços pagos, compra de slot e troca de aparência na seleção.
- Menu do `Esc`, voltar à seleção a partir do jogo e opções (SPEC-0024).
- Replay e captcha.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Emendado (implementado e alterado depois, com a nova forma no texto), Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | A tela de login mostra o fundo e a janela do cliente original, com `Usuário`, `Senha` (oculta), `Salvar ID`, conectar e sair. `Tab` troca de campo e `Enter` conecta. Usuário ou senha com menos de 4 caracteres mostram um aviso, sem enviar. A tela é um asset UXML/USS (`Login.uxml` e `Front.uss`), que se vê e se ajusta no UI Builder; o código só liga eventos, dados e estado. | Um login válido por teclado leva à lista de servidores. `Login.uxml` abre no UI Builder com o visual simples da tela. | Emendado (T5.10) |
| FR-2 | M | `Salvar ID` lembra só o usuário, neste computador. | Reabrir o jogo traz o usuário preenchido e a senha vazia. | Implementado |
| FR-3 | M | A senha, o PIN e a data de nascimento nunca são gravados nem escritos em log. O campo da senha é limpo após cada tentativa. | Depois de um login, nenhum arquivo ou log do jogo contém a senha. | Implementado |
| FR-4 | M | Login recusado mostra a mensagem do cliente para o motivo (senha errada, conta inexistente, bloqueada até uma data, servidor cheio etc.) e volta ao login, sem nova tentativa automática. | Senha errada mostra o aviso e permite digitar de novo. | Implementado |
| FR-5 | S | O endereço do servidor de login é configurável sem recompilar o jogo. | Trocar o endereço muda o servidor acessado. | Implementado |
| FR-6 | M | A lista de servidores mostra o nome e a lotação ou estado de cada um. Escolhe-se por duplo clique ou `Enter`. Cancelar volta ao login. A tela e a linha são assets UXML/USS (`ServerList.uxml`, `ServerRow.uxml`, `Front.uss`); o código só liga eventos, dados e estado. | A lista de um Hercules local mostra o servidor e leva aos personagens. `ServerList.uxml` abre no UI Builder com o visual simples da tela. | Emendado (T5.11) |
| FR-7 | M | Quando o servidor pede o PIN, uma janela o recebe por 4 cliques em botões numéricos, em ordem embaralhada. PIN errado mostra um aviso. Após 3 erros o jogador é desconectado. O cliente pergunta ao servidor o estado do PIN; sem PIN ativo, ou sem resposta, segue sem a janela. A janela tem o desenho do cliente original (fundo, teclado 3 x 3 mais uma tecla, "Resetar", campos que mostram só asteriscos, "Confirmar", "Trocar" e "Sair"). Sair volta ao login. Uma resposta atrasada do servidor não troca o que a janela já pede. | Com o PIN ligado, os personagens só ficam utilizáveis após o PIN certo. `Pin.uxml` abre no UI Builder com a janela completa. | Emendado (T5.15) |
| FR-8 | M | O servidor pode pedir a criação de um PIN (digitado duas vezes) ou a troca de um vencido (antigo, novo e repetição). Quando o servidor pede o PIN, o jogador também pode trocá-lo pelo botão "Trocar". PIN recusado por ser fraco mostra o motivo. | Uma conta sem PIN cria um e o usa no próximo login. | Emendado (T5.15) |
| FR-9 | M | A seleção mostra os slots em uma grade de 5 × 3 por página, com setas de página. Cada personagem aparece com sua aparência e nome. O número de slots vem do servidor; slot que a conta não pode usar aparece trancado. A tela e a célula são assets UXML/USS (`CharacterSelect.uxml`, `CharacterSlot.uxml`, `Front.uss`); o código só liga eventos, dados e estado. | Uma conta com 9 slots mostra os demais trancados. `CharacterSelect.uxml` abre no UI Builder com o visual simples da tela. | Emendado (T5.12) |
| FR-10 | M | O painel mostra, do personagem selecionado: mapa, classe, nível, EXP, HP, SP e os 6 atributos. | Os valores são iguais aos do servidor. | Implementado |
| FR-11 | M | Setas e clique selecionam. Duplo clique, `Enter` ou o botão de iniciar entram no jogo. O último personagem escolhido volta selecionado. `Esc` pergunta antes de voltar ao login. | Reabrir a seleção marca o mesmo personagem. | Implementado |
| FR-12 | S | Um personagem com permissão de mudança de slot, dada pelo servidor, pode ser movido para um slot vazio ou trocado com outro, após confirmação. Falha mostra um aviso. | O personagem continua no slot novo após reentrar. Sem permissão, a opção não aparece. | Implementado |
| FR-13 | M | Clicar num slot vazio abre a criação: raça (Humano ou Doram), sexo, estilo e cor do cabelo, com o personagem desenhado e girável. A criação oferece os estilos e cores das imagens do cliente original. | Cada escolha muda o desenho na hora. `Creation.uxml` abre no UI Builder com o visual simples da tela; o código só liga eventos, dados e estado. | Emendado (T5.13) |
| FR-14 | M | A criação pede o nome (4 a 23 caracteres) e não distribui atributos: o personagem nasce com 1 em cada um, como Aprendiz (ou Invocador, se Doram). Recusa do servidor (nome em uso, símbolo proibido, slot inválido, criação negada) mostra o motivo e mantém as escolhas. Cancelar volta à seleção. | O personagem criado aparece no slot escolhido e entra no jogo. | Implementado |
| FR-15 | M | Excluir agenda a exclusão, após confirmação. O slot mostra quanto falta e permite cancelar. Um personagem agendado não entra no jogo. Recusa (grupo, guild ou outro motivo) mostra o motivo. | Cancelar devolve o personagem ao normal. | Implementado |
| FR-16 | M | Vencido o prazo, a exclusão definitiva pede a data de nascimento da conta (6 dígitos, `AAMMDD`). Data errada ou outra recusa mostra o motivo, e nada é excluído. | Com a data certa, o slot fica vazio. | Implementado |
| FR-17 | M | Entrar no jogo e trocar de mapa mostram uma tela de carregamento do cliente original, escolhida ao acaso, com barra de progresso. Ela some com o mapa pronto. | Um warp mostra a tela e depois o mapa novo completo. `Loading.uxml` abre no UI Builder. | Emendado (T5.16) |
| FR-18 | M | Queda de conexão, expulsão, login duplicado, servidor fechado ou tempo esgotado, em qualquer tela ou no jogo, mostram um aviso com o motivo. Confirmar leva ao login, sem janelas, sons ou unidades da sessão anterior. | Fechar o servidor no meio do jogo mostra o aviso e depois o login. | Implementado |
| FR-19 | M | Login, lista de servidores, PIN, seleção e criação tocam a música de login, sem reiniciar ao passar de uma tela a outra. Ao entrar no mapa ela dá lugar à música dele (SPEC-0016 FR-4). | A música de login toca desde a primeira tela e sai em fade na entrada. | Implementado |
| FR-20 | S | O auto-login de desenvolvimento (SPEC-0001 FR-15), quando configurado, continua pulando as telas, só no editor e em builds de desenvolvimento (ausente do release). | Sem configuração, um build de desenvolvimento para na tela de login. | Implementado |
| FR-21 | S | Os botões das telas antes do mapa tocam o som de botão do cliente original. | Clicar em um botão do login toca o som. | Implementado |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador faz login, cria um personagem, entra no jogo, reabre o jogo, agenda, cancela e conclui uma exclusão (com prazo curto no servidor) e passa pelo PIN ligado.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Telas paradas não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit. Imagens, mensagens e música vêm dos dados do cliente.
- Credenciais de desenvolvimento nunca são commitadas e não existem em build de release (CLAUDE.md).
- Slots, prazo de exclusão (24 h por padrão), restrições de exclusão, caracteres do nome, PIN e mapa inicial são do servidor. Por padrão, o Hercules traz o PIN desligado e 12 slots, e o rAthena o PIN ligado e 15 slots. O mapa inicial é `iz_int` (no rAthena há variantes), que precisa estar convertido (SPEC-0006).
- A criação não envia atributos neste `PACKETVER`. Os 48 pontos iniciais são gastos no jogo.
- Dados de personagem, criação, mudança de slot e lista por página dependem da versão (BACKLOG): cada pacote é conferido com o Hercules e com captura real.
- A confirmar com o cliente original: música de login (`01.mp3`), arranjo da grade e quantidade de estilos na criação. O botão de verificar nome duplicado fica de fora: o Hercules não mostra um pacote para ele.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
| 2026-12-13 | Correção pós-implementação: o pedido de criação de PIN do rAthena é atendido, e uma resposta atrasada não troca o passo do PIN. | FR-7, FR-8 |
