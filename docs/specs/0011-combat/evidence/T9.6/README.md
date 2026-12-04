# Evidência T9.6: a execução do §5 da spec

2026-11-23, Hercules local (login, char, map), Play Mode a partir de `Assets/Scenes/Bootstrap.unity` com o auto login de desenvolvimento (conta `testeAdmin`, slot 1: DevHero, char 150005, Novice, base 99, job 3, 1012 HP, mãos nuas, alcance de ataque 1), um cliente.

## Como foi executado
`driver.cs` (nesta pasta; executado pelo `script-execute` do Unity MCP, ligado a `EditorApplication.update`, não faz parte do produto) conduziu o cliente pelas chamadas que o mouse faz:
- um monstro: `OwnCombat.Attack(id, continuous: true)` (o que `OwnInput` chama num ctrl-clique ou botão mantido); o monstro vivo mais próximo a cada vez;
- um item: `OwnCombat.PickUp(id)` (o que `OwnInput` chama num clique de item), para cada item que caiu a até 4 células da célula do monstro morto;
- o prompt de morte: um `NavigationSubmitEvent` enviado ao botão `save-point` de `RestartPromptView` (seu handler `clicked`, `RestartPrompt.ReturnToSavePoint`);
- comandos do servidor: `OwnCharacter.Command` (o caminho da linha de comando de desenvolvimento, SPEC-0010 FR-13/FR-20).
Escreveu `run.log` (cada golpe próprio, resposta de longe demais, resposta de pickup, ganho de EXP, mensagem do servidor, fase e contagens de unidades) e `targets.tsv` (uma linha por alvo). `end-check.log` e `end-check-2.log` são as duas verificações de status após a execução (abaixo). Nenhum código do produto foi alterado.

Dados de teste: o save point do DevHero foi definido em SQL para `prontera` 156,191 antes da execução (era `iz_int` 18,27, dentro da área OnTouch de `startpoint`); o usuário de login de desenvolvimento do editor e o slot da cena foram definidos para a execução e devolvidos depois (`testeAdmin2`, slot 0; a cena não foi salva).

## Passos
1. No jogo em prt_fild08 em 112,179 (linha `IN GAME`); status inicial HP 1012/1012, SP 110/110, base 99 exp 30, job 3 exp 2.
2. 20 monstros mortos com ataque contínuo (naturais, e porings gerados com `@monster 1002 3` quando nenhum estava a até 14 células): 20 de 20 mortos, nenhum abandonado, nenhum reclicado (`reclicks` 0: o ataque contínuo foi até a morte todas as vezes).
3. 26 itens caíram ao lado deles; 26 coletados, 0 falhas (`PICKUP_ACK` resultado 0 todas as vezes; os itens saem do modelo).
4. `@monster 1039 1` (Baphomet): o personagem morreu 1,1 s depois (`OWN DEAD`); o prompt de restart foi exibido (`view.Shown` true, prompt aberto) 2 s depois; o evento do botão de save point devolveu o personagem a prontera 156,191, em pé, prompt fechado (`RESPAWNED`).
5. `@stats`, `@exp`, `@killmonster2 prt_fild08` (limpeza do Baphomet e dos porings gerados), 6 contagens de unidades com 1 s de intervalo.

## Critérios

### Nenhum ataque recusado por distância mais de uma vez por alvo: aprovado
| Respostas de longe demais | Alvos |
|---|---|
| 0 | 17 |
| 1 | 3 (#6 lunatic, #10 e #16 porings; cada um respondido por mais uma caminhada e requisição, depois a morte) |
| 2 ou mais | 0 |

### A última barra de cada monstro é igual ao seu HP: aprovado
A barra é desenhada a partir de `Hp`/`MaxHp` do modelo (`CombatOverlay.DrawBars`, vivo e `0 < Hp < MaxHp`); `lastBar` é esse valor no último quadro em que a barra foi desenhada. Esperado: o HP máximo do servidor (`db/re/mob_db.conf`) menos o dano de cada golpe próprio exceto o que mata (ninguém mais os atingiu).

| Classe | HP máx (mob_db / cliente) | Alvos | Dano por golpe | Última barra | Esperado |
|---|---|---|---|---|---|
| 1002 Poring | 60 / 60 | 13 | 50 | 10/60 | 60 − 50 = 10 |
| 1007 Fabre | 72 / 72 | 4 | 44 | 28/72 | 72 − 44 = 28 |
| 1063 Lunatic | 55 / 55 | 1 | 46 | 9/55 | 55 − 46 = 9 |
| 2398 Little Poring | 40 / 40 | 2 | 50 (um golpe) | sem barra (HP cheio até a morte) | sem barra |

Todas as 20 linhas de `targets.tsv` concordam; todo HP que o cliente viu terminou em 0.

### HP, SP e EXP próprios iguais aos do servidor: aprovado, com uma nota
| Quando | Cliente (`OwnStatus`) | Servidor |
|---|---|---|
| após as 20 mortes, antes da morte | HP 1012/1012, SP 110/110, job 7 exp 163/205, base 99 exp 786 | `@stats` HP 1012, MaxHp 1012, SP 110, MaxSp 110, nível de job 7 |
| 5 s após o respawn | HP 506/1012, SP 110/110 | `@stats` Hp 1012 (ver a nota) |
| após `@heal -337 -23`, depois `@save` | HP 675/1012, SP 87/110, job 7 exp 163/205, base 99 exp 786 | `@stats` Hp 675, MaxHp 1012, Sp 87, MaxSp 110; `@exp` "Job Level: 7 (79.512%)" = 163/205; SQL `char` após `@save`: hp 675, sp 87, base_exp 786, job_exp 163 |
| após o logout | (último valor do cliente antes de parar) | SQL `char`: base 99, job 7, base_exp 786, job_exp 163, online 0 |

EXP: 30 + 756 base, 2 → 163 job (3 → 7) a partir das linhas `EXP_GAIN`; os valores do cliente são exatamente iguais ao SQL.

Nota sobre a linha do respawn: `@stats` imprime `sd->status.hp`, que o Hercules copia do HP vivo só quando salva o personagem (`pc_makesavestatus`, `pc.cpp` 705/718). Um novice renasce com metade do HP (`status_get_restart_hp`, `status.cpp` 1406: máx 1012 / 2 = 506, também o HP que o servidor mostra enquanto morto, `display_fake_hp_when_dead`), e o cliente então recebeu as atualizações de regeneração do servidor 530, 554. Então `@stats` estava desatualizado ali; com um save antes (`@save`, que chama `chrif->save`) `@stats` e o SQL são iguais ao cliente, como mostra a terceira linha.

### Nenhuma unidade deixada para trás: aprovado
28 verificações (início, após cada morte e seu loot, antes da morte, 6 após o respawn): entidades do modelo = unidades exibidas (`WorldPresenter.ShownCount`) + itens exibidos (`ItemCount`) = objetos `UnitView` ativos + `GroundItemView` ativos, todas as vezes (`COUNT ... OK`, 0 divergências). Após o respawn em prontera: 11 unidades, 0 itens, estável por 6 s.

## Achado (não é um critério do §5; em `BACKLOG.md`)
Dois alvos (#2 e #14, porings gerados por `@monster` e atacados onde estavam) tinham a célula **0,0** no modelo quando morreram. O Hercules reenvia `ZC_NOTIFY_MOVEENTRY` após cada dano para atualizar o HP (`mob.cpp` 2467 a 2471, SPEC-0011 H10) com `ud->to_x, ud->to_y` como destino (`clif_set_unit_walking`, `clif.cpp` 1431), que é 0,0 para um monstro que nunca andou. `WorldModel.Walk` não encontra caminho ali e coloca a unidade no destino ("the server got there, so the client must too"), então tal monstro salta para a célula 0,0 após o primeiro golpe (fora de vista) enquanto o servidor ainda o tem no lugar; o ataque continuou e o matou, e sua barra e loot não foram vistos em seu lugar. Um monstro que parou antes de um destino antigo andaria até lá. A correção altera a regra de caminhada do modelo da SPEC-0010 (uma move entry de unidade conhecida), então não é feita aqui.

## O que ficou
DevHero está em prontera 156,191 (save point prontera 156,191), HP 747/1012 no logout, base 99, job 7; os 26 itens coletados estão em seu inventário. Os monstros de prt_fild08 foram mortos com `@killmonster2` (os naturais renascem). O Play Mode foi parado; o usuário de login de desenvolvimento do editor e o slot do Bootstrap voltaram como estavam.
