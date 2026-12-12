# SPEC-0032: Status e visuais de estado

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0024](../0024-game-menu-options/spec.md) (opção de efeitos), [SPEC-0022](../0022-chat/spec.md) (mensagens do servidor), [SPEC-0018](../0018-ui-windows/spec.md) (interface, input), [SPEC-0015](../0015-skills/spec.md) (momentos de skill), [SPEC-0014](../0014-skill-data/spec.md) (tabela de efeitos por id), [SPEC-0013](../0013-audio/spec.md) (sons), [SPEC-0012](../0012-effects/spec.md) (efeitos), [SPEC-0010](../0010-world-session/spec.md) (unidades no mundo), [SPEC-0009](../0009-unit-display/spec.md) (desenho do personagem), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

O jogador precisa ver o que está acontecendo com ele e com os outros. Os status do próprio personagem aparecem como ícones com tempo restante. No mundo, cada estado muda o visual da unidade: gelo, pedra, estrelas de atordoamento, esconderijo, auras, músicas. O servidor também pede efeitos prontos, como o de subir de nível.

## 2. Objetivos

1. O jogador sabe quais status tem e quanto falta para acabarem.
2. O jogador reconhece o estado de qualquer unidade à vista só de olhar.
3. Todo efeito que o servidor pede aparece.

## 3. Fora de escopo

- Efeitos de usar skills (SPEC-0015).
- Pose de Fingir de Morto (SPEC-0015 FR-4).
- Carrinho, falcão e montaria no mundo.
- Visuais de status de classes 3ª e 4ª.
- Troca de corpo por fantasia ou transformação (casamento, Natal, verão, monstro).
- Clima e efeitos de mapa (SPEC-0006).
- Efeitos de chapéu e de pegadas.
- Telas de refino e de fabricação.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Cada status do próprio personagem que tem ícone nos dados do cliente aparece em uma coluna no lado direito da tela, na ordem de chegada. Quando a coluna enche, abre outra à esquerda. O ícone some quando o servidor encerra o status. | Tomar Bênção e Aumentar Agilidade mostra dois ícones; quando acabam, somem. | Pendente |
| FR-2 | M | Mouse sobre o ícone mostra o tooltip do cliente: nome, descrição e, se o status tem duração, o tempo restante em contagem regressiva. Os textos seguem o idioma padrão do catálogo de skills (SPEC-0014). | O tooltip da Bênção conta os segundos para baixo; o do Carrinho não mostra tempo. | Pendente |
| FR-3 | S | Ícone com duração mostra o tempo passando sobre a própria imagem. Renovar o status reinicia a contagem. | Relançar Bênção volta o ícone ao começo. | Pendente |
| FR-4 | M | Os estados de uma unidade são mostrados desde que ela entra à vista, continuam após troca de mapa e somem quando o servidor os encerra ou a unidade morre. Valem para jogadores, monstros e NPCs. | Chegar perto de um jogador já congelado o mostra congelado. | Pendente |
| FR-5 | M | Petrificando: a unidade escurece. Petrificada: fica cinza e com a animação parada. Congelada: pose parada, azulada, dentro do bloco de gelo, que quebra ao sair. | Frost Diver em um poring mostra o gelo; bater nele o quebra. | Pendente |
| FR-6 | M | Atordoada: estrelas girando sobre a cabeça. Dormindo: o sinal de sono sobre a cabeça. | Um monstro atordoado por Bash mostra as estrelas até se recuperar. | Pendente |
| FR-7 | M | Envenenada: corpo arroxeado. Amaldiçoada: corpo escuro avermelhado e o sinal de maldição. Silenciada: o balão `...` sobre a cabeça. Os estados se somam. | Uma unidade envenenada e silenciada mostra a cor e o balão. | Pendente |
| FR-8 | M | Cego: a tela do próprio jogador escurece, menos em volta do personagem. | Com cegueira, o mapa distante não é visível; curar restaura. | Pendente |
| FR-9 | S | Alucinação distorce a tela do próprio jogador enquanto durar. | A tela volta ao normal quando o status acaba. | Pendente |
| FR-10 | M | Escondido, camuflado por Cloaking, Chase Walk ou invisível: a unidade não é desenhada, nem sua sombra, e não pode ser alvo do clique. Camuflagem de Ranger a deixa quase transparente. Voltar restaura o visual. | Usar Hiding some com o personagem nos dois clientes; usar de novo o traz de volta. | Pendente |
| FR-11 | S | Quem tem o status de ver o invisível (carta Maya Purple) vê as unidades escondidas como silhueta escura. | Com a carta, um ladino escondido aparece em preto. | Pendente |
| FR-12 | M | Buffs com visual próprio no cliente original pintam o corpo ou repetem um efeito na unidade enquanto durarem. Inclui Adrenaline Rush, Over Thrust, Two-Hand Quicken, Energy Coat e Fúria Interior. | Um espadachim com Two-Hand Quicken fica tingido nos dois clientes até o fim. | Pendente |
| FR-13 | M | Músicas e danças: cada unidade afetada repete o efeito da música ou dança enquanto o status dela durar. | Sob Poem of Bragi, o efeito fica em quem a recebeu e para quando o status acaba. | Pendente |
| FR-14 | M | Sight mostra a chama girando em volta da unidade. Ruwach mostra a luz girando. Ambos duram o tempo do status. | Usar Sight mostra a chama girando; ela some ao acabar. | Pendente |
| FR-15 | M | Confinamento mostra as mãos de sombra nos dois personagens. As esferas espirituais do Monge giram em volta dele, na quantidade que o servidor informa. | Invocar 3 esferas mostra 3; gastar uma deixa 2. | Pendente |
| FR-16 | M | Entrar em um estado toca o som dele, quando o cliente original tem um. | Congelar e libertar um monstro toca os dois sons. | Pendente |
| FR-17 | M | Subir de nível de base ou de classe mostra o efeito e o som do cliente sobre quem subiu, inclusive nas variantes de Super Aprendiz e Taekwon. | Outro jogador que sobe de nível mostra o anjo para quem está perto. | Pendente |
| FR-18 | M | Os avisos visuais tipados do servidor (sucesso e falha de refino e de farmácia) mostram o efeito correspondente sobre a unidade. | `@refine` na linha de comando dev mostra o efeito de refino. | Pendente |
| FR-19 | M | Um pedido do servidor de tocar um efeito por id o toca na unidade indicada, com o valor extra quando houver, e um pedido de remoção o encerra. Id sem efeito na tabela é ignorado, com um aviso por id. | `@effect` com um id conhecido toca o efeito; com um id desconhecido, só o aviso. | Pendente |
| FR-20 | M | As mensagens que o servidor envia sobre um estado (por exemplo, ação recusada por causa dele) aparecem no chat. Ganhar ou perder um status não gera linha no chat. | Uma recusa do servidor aparece no chat uma vez; tomar Bênção não escreve nada. | Pendente |
| FR-21 | S | Jogadores e homúnculos no nível da aura (base 99 ou mais, no padrão do servidor) mostram sob os pés a aura de nível máximo do cliente original, desde que entram à vista e na hora em que chegam ao nível. Escondidos não a mostram. Com os efeitos desligados (SPEC-0024 FR-8), ela não é desenhada. | Levar um personagem ao nível 99 faz a aura aparecer nos dois clientes; usar Hiding a esconde. | Pendente |

## 5. Critérios de sucesso

- Com dois clientes num Hercules local, em build de release: aplicar atordoamento, sono, veneno, silêncio, congelamento, petrificação, esconderijo, Sight, uma música e um buff, e subir de nível. Os dois clientes mostram o mesmo.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Ícones parados e 100 unidades com estados não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- O servidor decide quem tem cada estado, a duração e o bloqueio de ações. O cliente não prevê nada.
- Os estados chegam de duas formas: opções da unidade (corpo, saúde, efeito e virtude) e início ou fim de status por id. Duração `9999` significa sem tempo.
- Ícones, nomes e descrições vêm das tabelas de status do cliente; os efeitos, da tabela da SPEC-0014 e dos assets da SPEC-0012.
- Aura (FR-21): para as outras unidades o servidor limita o nível enviado ao nível da aura (`max_lv` e `aura_lv`, 99 por padrão, iguais em Hercules e rAthena). Para o próprio personagem vale o nível real. Por isso há uma só aura, a do nível 99; as de níveis mais altos ficam fora.
- Incerto (FR-21): a variante das classes transcendentes e a aura no homúnculo (o roBrowserLegacy a desenha).
- As cores, sons e sinais dos FR-5 a FR-12 vêm do roBrowserLegacy (só fatos); o responsável os confirma no jogo.
- Incerto: se o próprio jogador vê o personagem escondido (FR-10) como sumido (roBrowserLegacy) ou translúcido.
- Incerto: a lista exata de buffs e de status com efeito repetido nas classes 1ª e 2ª; o plano a fecha contra os dados do cliente.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|
