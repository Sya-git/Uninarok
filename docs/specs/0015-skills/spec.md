# SPEC-0015: Skills

| | |
|---|---|
| **Status** | Implementing |
| **Created** | 2026-11-23 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0014](../0014-skill-data/spec.md) (catálogo, movimentos, efeitos, recusas, barra de cast), [SPEC-0012](../0012-effects/spec.md) (efeitos por caminho), [SPEC-0013](../0013-audio/spec.md) (centro de áudio), [SPEC-0011](../0011-combat/spec.md) (golpes, números, alcance), [SPEC-0010](../0010-world-session/spec.md) (modelo de mundo, cursor, linha de comando dev), [SPEC-0009](../0009-unit-display/spec.md) (ações), [SPEC-0001](../0001-networking-core/spec.md) (pacotes), [SPEC-0008](../0008-sprite-catalog/spec.md) (sprites) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md), [Original client skill data](../0014-skill-data/original-client-skill-data.md) |
| **Plan** | [plan.md](plan.md) |
| **Tasks** | [tasks.md](tasks.md) |

## 1. Por quê

Depois da SPEC-0011 o jogador só ataca com a arma, e o cliente ignora toda skill: o Fire Bolt de um monstro causa dano que ninguém vê, um cast de dois segundos parece um personagem congelado, uma Fire Wall bloqueia um caminho invisível. Esta spec é o **comportamento** que une os dados da SPEC-0014, os efeitos da SPEC-0012 e os sons da SPEC-0013: movimento do lançador, cursor, barra de cast, regras de cast, resultados e o momento em que cada efeito e som começa.

## 2. Objetivos

1. O personagem próprio conhece suas skills como o servidor as envia e as usa em uma unidade, em si mesmo ou em uma célula.
2. Toda skill à vista (próprios, outros jogadores, monstros) mostra movimento, barra de cast, resultados, efeitos e sons nos momentos que o servidor e os dados da SPEC-0014 dão.
3. Todo valor específico de skill vem da SPEC-0014, nunca do código desta spec. O comportamento é conferido contra o Hercules e testes offline; a aparência, pelo responsável no jogo.

## 3. Fora de escopo

- Dados de skills (catálogo, movimentos, efeitos, recusas, constantes da barra de cast): SPEC-0014. Importação e reprodução de efeitos: SPEC-0012. Regras do centro de áudio: SPEC-0013. Esta spec só os usa.
- Pacotes de efeito do servidor (efeito em unidade por id, level up, refine): BACKLOG.
- Árvore de skills, pontos de skill, barra de atalhos e descrições de skills em UI de jogo; visuais de status (exceto a pose de Fingir de Morto, FR-4); chat.
- Casts por item, menus de seleção (Abracadabra, Auto Spell), combos, spirit spheres, homúnculo, mercenário, pet, PvP e GvG.
- Predição no cliente de cast, delay ou dano: o cliente mostra o que o servidor envia.

## 4. Requisitos

Prioridade: **M** = deve, **S** = deveria. Status: **Pendente** (sem código), **Implementando** (há tarefa aberta), **Implementado** (tarefas concluídas, falta a aceitação), **Concluído** (aceito pelo owner; só ele marca). "Somente dev" = presente apenas no editor e em builds de desenvolvimento, atrás da guarda de dev do projeto, e ausente de builds de release.

| ID | Pri | Status | Requisito | Aceitação |
|---|---|---|---|---|
| FR-1 | M | Implementado | **Lista de skills:** o personagem próprio mantém cada skill que o servidor dá (id, nível, SP, alcance, tipo de alvo, upgradável), da lista inicial e de todo add, update e remoção. Nome e ícone vêm do catálogo da SPEC-0014. A lista é mantida ao trocar de mapa (o servidor só a envia ao conectar). | Reproduzir uma sessão gravada de swordsman dá a lista de `@skilllist`; aprender uma skill a adiciona; um id fora do catálogo aparece por id, com um aviso. |
| FR-2 | M | Implementado | **Usar uma skill:** o tipo de alvo decide. *Si mesmo* (Endure, Hiding, …): usada de imediato, sem mudar o cursor. *Unidade* ou *chão*: arma o cursor de alvo da SPEC-0014; o clique em um alvo válido pede a skill, com o marcador de célula (SPEC-0014) para chão; clique direito ou Esc cancela. Skill de suporte aceita o próprio personagem e outros jogadores, e monstros só com Shift. Fora do alcance, o personagem anda até o alcance e então pede. Nada é enviado se o servidor recusaria (morto, sentado, lançando, em delay, nível acima do aprendido, passiva). | `/skill endure` envia sem mudar o cursor; Bash em um poring a 6 células anda até ele e acerta; Increase AGI no próprio personagem, em outro jogador e com Shift em um monstro envia um pedido cada, sem Shift em um monstro não envia nada; durante o delay nada é enviado; Fire Wall armada mostra o marcador seguindo a célula e o clique envia um pedido de chão. |
| FR-3 | M | Implementado | **Interface dev de skills** (somente dev): uma janela lista todas as skills do job do personagem (catálogo da SPEC-0014), mostrando nome, ícone, nível aprendido, SP, alcance e tipo; cada linha permite **aprender** a skill (subir de nível pelo servidor, ou o comando de GM necessário) e **usá-la** como no FR-2, em qualquer nível aprendido. O comando `/skill <id ou nome> [nível]` faz o mesmo uso pela linha de comando. | Com um swordsman novo, a janela lista suas skills; aprender Bash a faz aparecer na lista do FR-1 e usá-la envia o pedido; `/skill bash 11` com nível 10 é recusado; em build de release a janela e `/skill` não existem. |
| FR-4 | M | Implementando | **Movimento do lançador:** a ação vem da tabela skill→movimento da SPEC-0014 (cast, uso, estado especial, fast-move). No cast, a ação de cast fica congelada no frame 0 durante todo o tempo; no uso, a ação toca uma vez e se mantém até `max(attackMT, 400)` ms, depois volta a idle; ação "attack" é esticada para `attackMT`; fast-move leva o lançador à célula alvo. Monstros não mantêm pose de cast. Skill sem linha usa a linha padrão. **Fingir de Morto:** enquanto o servidor mantiver esse estado numa unidade à vista (a própria ou outra), ela fica na pose de morto, sem som nem efeito de morte e sem ser tratada como morta; no fim do estado ela volta a ficar de pé. | Offline, as linhas de Bash, Fire Bolt, monk, doram e Body Relocation dão a ação, o frame e a manutenção descritos; editar uma linha da SPEC-0014 muda o movimento sem mudar código. Usar Fingir de Morto deita o personagem e usar de novo o levanta; outro jogador vê o mesmo, inclusive quem entra na visão durante o estado. |
| FR-5 | M | Implementando | **Cast:** para todo cast à vista com tempo de cast, o lançador se vira para o alvo, mostra a barra de cast (constantes da SPEC-0014) enchendo linearmente durante o tempo do servidor, a aura de cast do elemento e o lock-on ou marcador de célula no alvo. Não mostram nada: cast com tempo 0, ou skill cuja linha oculta a barra ou a aura. Para jogadores, o nome da skill aparece sobre o lançador como "nome !!", exceto skills de nome oculto (Hiding, …) e monstros. Auto Counter mostra a postura pelo tempo da SPEC-0014, sem barra. A aura, o lock-on e o marcador ficam até o fim do cast; os efeitos do papel *casting* tocam uma vez (os marcados em laço seguem até o fim do cast). | Fire Bolt nível 5 mostra barra, aura de fogo e lock-on pelo tempo do servidor (±1 frame) e "Fire Bolt !!"; cast de monstro mostra a barra e nenhum nome; Heal (tempo 0) não mostra barra. Disparo Violento mostra o clarão do início uma só vez. |
| FR-6 | M | Implementado | **Fim do cast:** barra, pose, aura e lock-on terminam quando a skill dispara ou o servidor cancela (dano, stun, Cast Cancel, alvo ausente). Um cancelamento próprio é registrado uma vez em nível info. | Um cast interrompido por um golpe termina tudo no pacote de cancelamento. |
| FR-7 | M | Implementado | **Sem andar durante o cast:** com cast próprio em andamento, nenhum pedido de andar é enviado e um clique no chão não anda nem cancela, a menos que o personagem tenha Free Cast ou as flags de free-cast da skill no catálogo o permitam (skills de guild ignoram Free Cast). | Durante um Fire Bolt o clique no chão não envia nada; com Free Cast aprendida envia um andar. |
| FR-8 | M | Implementado | **Resultados:** o golpe de uma skill (alvo único ou cada alvo de uma área) aparece como um golpe da SPEC-0011 com o movimento do FR-4: número e dano no momento de acerto, multi-hit, miss e endure; knock-back e fast-move terminam na célula do servidor. Cura mostra a quantidade como número **verde** com movimento próprio, diferente do número de dano: aparece grande (cerca de 3 vezes o tamanho de um número de dano), encolhe até o tamanho normal em cerca de 350 ms, sobe devagar sobre o alvo por cerca de 2 s e some esmaecendo; só skills com a flag de quantidade de cura da SPEC-0014 mostram esse número. Skill sem dano toca só movimento e efeitos. | Bash mostra número na temporização da SPEC-0011; Double Strafe dois números e o total; Magnum Break um número por monstro; Heal um número verde grande que encolhe, sobe devagar e esmaece (e Increase AGI nenhum); Increase AGI só movimento e efeitos. |
| FR-9 | M | Implementado | **Estado próprio e recusas:** o SP vem do servidor (nunca subtraído pelo cliente); os delays pós-cast e por skill enviados pelo servidor são mantidos até terminarem. Uma skill recusada mostra a mensagem da tabela de recusas da SPEC-0014, registrada uma vez em nível info, e não deixa nada armado ou lançando. | Lançar sem SP suficiente dá uma linha com o texto da tabela e nenhuma barra; o HUD dev mostra o delay contando para baixo. |
| FR-10 | M | Implementando | **Efeitos e sons nos momentos:** para cada papel da tabela skill→efeito da SPEC-0014, o efeito começa no momento e lugar certos: *casting* no início do cast; *caster* no uso, no lançador; *travelling* do lançador ao alvo, chegando no acerto; *before hit* 200 ms antes de cada acerto; *target* e *each hit* em cada acerto; *ground* na célula; *release* no fim do cast; *success* quando o servidor confirma um uso sem dano; mais o efeito por golpe do lançador. Cada parte usa seu atraso, duração e fixação da SPEC-0014 e toca seu sound cue uma vez pelo centro de áudio, no lugar do efeito (ou na unidade, se fixada). Skill sem linha não toca nada e registra uma linha info por id. O papel *caster* toca uma vez por uso, mesmo que o servidor mande pacote com dano e sem dano para o mesmo uso. | Fire Bolt inicia casting, travelling e um efeito e som de acerto por bolt; "before hit" começa 200 ms (±1 frame) antes do acerto; cast cancelado termina os efeitos de casting; Magnum Break em 5 monstros pede 5 vezes o cue (o dedupe é da SPEC-0013). Magnum Break mostra a cúpula uma só vez, com ou sem alvos. |
| FR-11 | M | Implementado | **Unidades de skill de chão:** toda unidade que o servidor coloca (Fire Wall, traps, …) é uma entidade do modelo, atualizada no lugar e removida quando o servidor a remove ou o mapa muda. Unidades ocultas são mantidas e não desenhadas. Uma unidade visível toca o efeito que a SPEC-0014 dá para seu tipo, ou um marcador simples se não houver. | Uma Fire Wall cria uma unidade desenhada por célula e some na remoção; uma trap não detectada não mostra nada. |
| FR-12 | M | Implementado | **Preload de sons:** ao carregar um mapa e quando a lista de skills muda, são pré-carregados os cues dos efeitos que as skills do personagem podem iniciar; no início de um cast de qualquer unidade, os cues dessa skill ainda não mantidos. Os pedidos pertencem ao mapa atual e são liberados na troca de mapa ou quando substituídos. | Entrar em um mapa com Bash e Magnum Break registra um pedido de preload com seus cues; após a troca de mapa nenhum pedido fica aberto. |
| FR-13 | M | Implementado | **Ganchos de evento:** início, fim e cancelamento de cast, skill usada, acerto (por alvo), uso no chão, unidade de skill surgida e removida são anunciados em ordem, com ids do servidor, para o FR-10 e para os testes. | Um listener recebe para um Fire Bolt gravado: início, fim, usada e um acerto por bolt, nessa ordem. |
| FR-14 | S | Implementado | **HUD de debug de skills** (somente dev): skills próprias, skill armada, estado de cast e de bloqueio de andar, delays, últimos 20 eventos de skill, recusas e unidades de skill à vista. | Durante uma luta o HUD lista cada evento com os valores dos pacotes; em release não existe. |
| FR-15 | M | Implementado | **Custo:** com 300 unidades à vista, 50 lançando e 100 números na tela, a atualização de skills não aloca nada por frame e nenhum nome de som é buscado ao tocar uma parte. O tempo de frame é medido e reportado. | Captura do profiler dessa carga mostra 0 B de GC por frame. |
| FR-16 | M | Implementado | **Contexto dos efeitos de skill:** ao iniciar um efeito (FR-10), a skill entrega à SPEC-0012 (FR-13) as **entidades**, não só posições: a âncora é o alvo (ou a célula; o conjurador nos papéis "no conjurador"), a outra entidade é a outra ponta (conjurador ou alvo), mais o número de golpes do resultado do servidor. Assim cada efeito pode seguir quem os dados mandam. Um efeito que já cria um objeto por golpe é iniciado uma vez por resultado, não uma vez por golpe, e seus objetos chegam junto com os números de dano. Tudo vem do mapeamento de dados; nenhum código é específico de uma skill. | Em jogo: Fire Bolt de nível 5 mostra 5 lanças, cada número saindo quando uma chega, e as lanças acompanham o alvo que anda; Fire Ball sai do conjurador e explode no alvo; Soul Strike mostra uma alma por golpe; Meteor Storm toca um meteoro em cada célula que o servidor avisa; teste offline das entidades e golpes entregues por pacote. |

## 5. Critérios de sucesso

- Em um Hercules local (prt_fild08) com swordsman, mage, acolyte e archer: usar Bash, Magnum Break, Fire Bolt, Fire Wall, Double Strafe, Heal, Increase AGI e Endure. Nenhuma skill é recusada por distância mais de uma vez por alvo, toda barra dura o tempo do servidor, nenhum andar é enviado durante um cast sem Free Cast, o SP próprio é igual a `@stats`, e nenhuma unidade de skill permanece após sua remoção. Um monstro lançando mostra barra, dano e efeitos.
- Todo movimento, efeito, som, texto de recusa e valor de barra vem da SPEC-0014: editar uma linha muda o que é mostrado sem mudar código.
- Testes offline (sem servidor, cena ou áudio, usando o centro falso da SPEC-0013 e sessões gravadas) cobrem lista de skills, regra de alcance, movimento, cast, bloqueio de andar, resultados, momentos de efeito, sons, preload e ordem dos ganchos.
- O responsável confirma movimentos, barras, efeitos e sons no jogo por screenshots em `evidence/`; nada é comparado com o cliente original.
- Um build de release não contém a interface dev, o comando `/skill` nem o HUD.

## 6. Premissas e restrições

- Regras vêm do Hercules (`skill.cpp`, `unit.cpp`, `clif.cpp`, `battle.cpp`, `db/re/skill_db.conf`); comportamento por skill, dos dados da SPEC-0014. roBrowserLegacy é só pista.
- Esta spec não adiciona tabela, importação ou decodificação própria; usa SPEC-0012, SPEC-0013 e SPEC-0014 como estão.
- Pacotes para PACKETVER 20220406, cada um conferido no plano contra `packets_struct.h` e `clif.cpp`, com docs na mesma mudança.
- UI do jogo em UI Toolkit. Código somente dev (FR-3, FR-14) fica sob `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, e seus comandos e teclas entram em `docs/devtools-commands.md`.

## 7. Perguntas em aberto

Nenhuma.

## 8. Revisões
<!-- Só após a primeira aprovação. Uma linha por revisão; ids de FR nunca são renumerados. -->
| Date | Change | FRs affected |
|---|---|---|
| 2026-12-06 | O feedback do número de cura mudou de "mesmo tamanho e arco do dano" para movimento próprio (grande, encolhe, sobe devagar, esmaece), medido no vídeo `Ragnarok 2026-12-06 21-59-27.mp4` do dono; a flag `HealAmount` entra na SPEC-0014 (R3). | FR-8 |
| 2026-12-07 | Novo FR-16: entidades do conjurador e do alvo e número de golpes entregues aos efeitos (SPEC-0012 FR-13), para projéteis e efeitos de um objeto por golpe. | FR-10, FR-16 (novo) |
| 2026-12-09 | Pose de Fingir de Morto enquanto o estado durar (reprovada na conferência visual da SPEC-0014); coluna Status nos requisitos. | FR-4, §3 |
| 2026-12-09 | Conferência visual com o mago: o papel *casting* toca uma vez em vez de em laço; o papel *caster* não repete quando o uso chega em dois pacotes. | FR-5, FR-10 |
