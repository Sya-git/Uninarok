# SPEC-0037: Guild

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0031](../0031-party-friends-window/spec.md) (menu do jogador), [SPEC-0030](../0030-storage-window/spec.md) (janela de armazém), [SPEC-0022](../0022-chat/spec.md) (chat, comandos `/`), [SPEC-0021](../0021-world-interaction/spec.md) (nomes sobre as unidades), [SPEC-0020](../0020-hotbar/spec.md) (barra de atalhos), [SPEC-0019](../0019-skill-ui/spec.md) (skills), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, input), [SPEC-0010](../0010-world-session/spec.md) (unidades no mundo), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

A guild é a associação permanente de jogadores. Tem líder, até 20 cargos, nível e skills próprios, emblema, chat, armazém, alianças e inimigas. A janela dela reúne tudo em seis abas. Criar uma guild gasta um Emperium.

## 2. Objetivos

1. O jogador cria, entra, administra, sai e desfaz uma guild.
2. Os membros conversam e compartilham o armazém.
3. A guild é reconhecida no mundo pelo nome e pelo emblema.

## 3. Fora de escopo

- Guerra do Emperium, castelos, guardiões e teleporte por bandeira.
- Marcas de membros em mapa.
- Recrutamento e busca de guild.
- Emblema GIF (animado) e o serviço web do servidor que ele exige.
- Clãs do servidor (sistema separado).

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

### Entrar e sair

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | `/guild "nome"` cria a guild; sem guild, `Alt+G` e o botão do menu abrem a caixa que pede o nome. O servidor informa sucesso, nome em uso, já ter guild ou faltar o Emperium. | Sem Emperium aparece o aviso, e nada é criado. | Pendente |
| FR-2 | M | Quem tem permissão convida pelo menu do jogador (SPEC-0031 FR-9) ou por `/guildinvite "nome"`. O convidado aceita ou recusa numa caixa, e quem convidou é avisado. | Aceitar faz o convidado aparecer na lista de membros. | Pendente |
| FR-3 | M | O membro sai pelo botão direito no próprio nome, informando o motivo. Quem tem permissão expulsa outro, também com motivo. A guild é avisada. | O expulso some da lista e aparece nas expulsões. | Pendente |
| FR-4 | M | O líder desfaz a guild pelo botão da janela ou `/breakguild "nome"`, só sem outros membros. A caixa avisa que o armazém da guild se perde. | Com outros membros, o servidor recusa e aparece o aviso. | Pendente |

### Janela

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-5 | M | Com guild, `Alt+G` e o botão `guild` do menu (SPEC-0025) abrem e fecham a janela, com as abas de informações, membros, cargos, skills, expulsões e aviso. Ela segue a SPEC-0018 e usa as imagens do cliente original. Cada aba mostra os dados atuais do servidor. | Trocar de aba não fecha nem move a janela. | Pendente |
| FR-6 | M | **Informações:** nome, nível, líder, membros (total, máximo e online), nível médio, território, gráfico de tendência, EXP, emblema, pontos de taxa, aliadas e inimigas. | Os valores são os do servidor. | Pendente |
| FR-7 | M | **Membros:** retrato, nome, cargo, classe, nível, nota, taxa e contribuição. Online fica destacado e pode ser posto no topo por uma opção, que é lembrada. | Um membro que desconecta perde o destaque sem reabrir a janela. | Pendente |
| FR-8 | M | O líder muda o cargo de um membro e confirma. Pode também passar a liderança pelo botão direito, com confirmação. | Após passar a liderança, os controles de líder somem para o antigo. | Pendente |
| FR-9 | M | **Cargos:** 20 linhas com nome, permissão de convidar, de expulsar, de usar o armazém e taxa de EXP (0 a 50%). Só o líder edita e aplica. | Um cargo sem permissão de convidar não vê o convite no menu. | Pendente |
| FR-10 | M | **Skills:** as skills da guild com ícone, nível e pontos disponíveis, com descrição pelo botão direito (SPEC-0019 FR-10). O líder sobe níveis e usa as ativas pela janela ou pela barra de atalhos. Recusa do servidor mostra o motivo. | Subir um nível gasta 1 ponto. | Pendente |
| FR-11 | M | **Expulsões:** nome e motivo de cada expulsão registrada pelo servidor. | Depois de expulsar, a linha aparece com o motivo digitado. | Pendente |
| FR-12 | M | **Aviso:** título e texto, editados só pelo líder. O aviso aparece no chat quando o servidor o envia (entrada e troca de mapa). | Outro membro reentra no jogo e lê o aviso no chat. | Pendente |

### Chat, relações e armazém

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-13 | M | `/gc mensagem`, `/guildchat` ou `$mensagem` falam só com a guild, em cor própria no chat. | Um jogador de fora não recebe. | Pendente |
| FR-14 | S | O chat avisa quando um membro entra ou sai do jogo. | Desconectar um membro gera o aviso nos outros. | Pendente |
| FR-15 | M | O líder propõe aliança ou declara inimiga pelo menu de um jogador de outra guild. A proposta de aliança abre uma caixa de aceitar ou recusar no alvo. | Aceita, cada guild aparece nas aliadas da outra. | Pendente |
| FR-16 | M | O líder remove uma aliada ou inimiga pelo botão direito na aba de informações. Limites e recusas do servidor mostram aviso (até 3 de cada). | Uma quarta aliança é recusada. | Pendente |
| FR-17 | M | O armazém da guild usa a janela e os comportamentos da SPEC-0030 (FR-2 a FR-10, FR-12 e FR-13), com o título e o limite da guild. Abre pela Kafra ou por `@guildstorage` em desenvolvimento. Recusa (sem skill, sem permissão, outro membro usando) mostra o motivo. | Um item guardado por um membro é retirado por outro depois. | Pendente |

### Emblema e mundo

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-18 | M | O líder troca o emblema pelo botão da aba de informações, escolhendo um BMP 24x24 da pasta `Emblem` do jogo; é o único formato aceito. Magenta fica transparente. Arquivo fora do formato é recusado com aviso. Uma recusa do servidor não muda o emblema e mostra o motivo no chat. | O novo emblema aparece em outro cliente sem reentrar. | Pendente |
| FR-19 | M | Sobre os membros de uma guild, o nome mostra também o nome da guild, o cargo e o emblema, no formato do cliente original. | Passar o mouse num membro mostra as três informações. | Pendente |
| FR-20 | M | As bandeiras do mapa aparecem com o emblema da guild que o servidor informa; sem guild, aparece a bandeira sem emblema. | As bandeiras de prontera são desenhadas, sem avisos de unidade desconhecida. | Pendente |
| FR-21 | M | `/emblem` esconde e mostra os emblemas sobre as unidades. A escolha é lembrada. | Com o comando desligado, o nome da guild continua e o emblema some. | Pendente |

## 5. Critérios de sucesso

- Com dois clientes num Hercules local, em build de release: criar, convidar, mudar cargo e aviso, conversar, trocar o emblema, aliar uma segunda guild, expulsar e desfazer.
- Num Hercules local, em build de desenvolvimento: guardar um item no armazém da guild e retirá-lo com o outro personagem.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janela e emblemas parados não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Permissões, taxa máxima, limites de membros (16, mais com a skill de expansão), de aliadas e inimigas (3) e o consumo do Emperium são regras do servidor.
- O armazém da guild exige a skill de expansão dele (100 itens por nível) e permissão no cargo, e um só membro o usa por vez.
- O emblema vai pela conexão de mapa, como BMP de 8 ou 24 bits (Hercules e rAthena). Os dois podem recusar um emblema com transparência demais (limite configurável); o rAthena também pode proibir a troca durante a Guerra do Emperium.
- A proposta de aliança vai ao jogador clicado; o servidor não exige que ele seja o líder da outra guild.
- O cliente original não usa o gráfico de tendência de forma útil (iRO wiki); ele é só exibido.
- As abas e os menus vêm do roBrowserLegacy e da iRO wiki; a bROWiki não respondeu. Os tamanhos máximos do aviso e do motivo de saída o responsável confirma no jogo.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
