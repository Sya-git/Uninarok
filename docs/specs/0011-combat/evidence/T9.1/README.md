# Evidência T9.1: verificações ao vivo com um cliente (FR-2, FR-3, FR-10)

2026-11-23, Hercules local (`prt_fild08`, `prontera` para os itens 4 e 5), Play Mode a partir da cena Bootstrap com o auto login de desenvolvimento, um cliente.
O personagem: assassino (job 12), nível base 13, uma faca em cada mão, alcance 1 (um usuário de arco para o item 3).

## Como foi executado
Um script descartável (não mantido) pelo Unity MCP:
- colocou um wrapper de log no lugar do `INetworkClient` de `OwnCombat` e `OwnCharacter`, de modo que todo pacote que eles enviam é escrito com o tempo do servidor e seus campos, e (REQUEST_ACT, PICKUP_ITEM) a célula própria, a célula do alvo e a distância naquele momento (`clientDistance` é `AttackRange.ClientDistance`, `chebyshev` a distância simples em células);
- assinou ATTACK_TOO_FAR, ITEM_PICKUP_ACK, DAMAGE e ACTION_FAILURE no `NetworkClient` real e escreveu seus campos;
- gerou porings com `@monster 1002 n` pela linha de comando de desenvolvimento, andou com o personagem até a distância desejada com `OwnCharacter.RequestWalk`, e chamou `OwnCombat.Attack(id, true)` / `PickUp(id)`, as chamadas que o caminho do clique faz.
O tempo de cada linha é a estimativa do relógio do servidor pelo cliente, em ms. As linhas `REQUEST_MOVE` são as caminhadas de `OwnCharacter` (as caminhadas de posicionamento do script e as caminhadas de aproximação de `OwnCombat`); `GLOBAL_CHAT` é o comando `@`.
Nenhum código do produto foi alterado.

## 1. Um poring a 8 células, atacado 10 vezes (`item1_poring_8_cells.log`)
Cada tentativa: um poring novo (classe 1002, verificada), o personagem numa célula à distância de cliente 8 (`clientDistance=8`, pelo script, alvo parado), `Attack(id, continuous)` -> `Approaching` nas 10, depois o log até o poring morrer.
- Tentativas: 10. Mortos: 10 de 10 (1,4 a 3,1 s do clique até a morte).
- Tentativas com resposta de longe demais: **1** (tentativa 8); demais tentativas: 0. Respostas de longe demais no total: 1. A barra era no máximo uma.
- A tentativa com a resposta (tentativa 8, linhas `ATTEMPT 8`): o poring estava andando quando a primeira requisição foi enviada (célula própria 159,349 andando, alvo 156,349 andando, distância de cliente 2); o servidor respondeu `ATTACK_TOO_FAR` (alvo 155,348, célula própria no servidor 158,349, alcance 1); o cliente andou mais uma vez (`REQUEST_MOVE` 157,348) e o segundo `REQUEST_ACT` à distância 1 acertou. Sem laço: uma resposta, uma requisição a mais.
- Uma tentativa em que o posicionamento a 8 células falhou (monstro 110033550, linha `placement at 8 failed`) foi pulada e não contada.
- A primeira execução a 8 células do mesmo script (não mantida no repositório) levou 10 tentativas com o primeiro monstro à vista e também não mostrou resposta de longe demais; seus monstros não tiveram a classe verificada, então este log é a segunda execução, com classe verificada.

## 2. Um monstro andando, seguido e morto (`item2_walking_monster.log`)
3 execuções, cada uma contra um poring que estava andando quando `Attack(id, true)` foi chamado (`walking=True` na linha inicial), a 3 a 8 células de distância.
- Execução 1: início à distância 3, alvo andando; `REQUEST_MOVE` em direção a ele, `REQUEST_ACT` (type 7) à distância 2, morto após 1,2 s.
- Execução 2: início à distância 8, alvo andando (21 de 25 amostras a 100 ms o tinham andando): o primeiro `REQUEST_MOVE` de aproximação 149,343, um segundo 150,344 (o alvo se moveu: a repetição da aproximação), `REQUEST_ACT` à distância 2 (alvo andando, alcance 1 + 1), dois golpes, morto após 2,4 s.
- Execução 3: início à distância 3; `REQUEST_MOVE`, `REQUEST_ACT` à distância 2, morto após 2,0 s.
- Estado final: os 3 mortos, `OwnCombat.State` Idle, sem resposta de longe demais, sem `STOP_ATTACK`.

## 3. Um arco para no alcance do servidor (`item3a_bow_range5.log`, `item3b_bow_range9.log`)
Feito como arqueiro: `@job 11`, o arco (1701) e flechas (1750) equipados com um pacote de equipar descartável (0x0998), depois o alcance do servidor lido de `OwnStatus.AttackRange` (ATTACK_RANGE).
- `item3a`: só o arco, alcance do servidor **5**. Três porings colocados a 11, 11 e 14 células: o primeiro `REQUEST_ACT` foi enviado à distância de cliente **5** todas as vezes (a célula própria fica a 6 células do alvo no eixo x, `chebyshev=6`), 0 respostas de longe demais, mortos (DAMAGE com dano de flecha de cerca de 130).
- `item3b`: o número 9 da spec. `@skpoint 20`, depois Owl's Eye 3 e Vulture's Eye 4 por pacotes de skill-up: o servidor enviou alcance **9** (5 + 4). Três porings colocados a 12, 12 e 13 células: o primeiro `REQUEST_ACT` foi enviado à distância de cliente **9** (execuções 1 e 3, alvo parado, `chebyshev=10`) e **10** (execução 2, o poring estava andando, alcance + 1); 0 respostas de longe demais, sem laço de requisição, mortos todas as vezes. A distância de cliente é a regra do servidor (`distance_client`, circular menos 0,0625), então 10 células simples num eixo é distância 9.
- O banco de dados do Hercules não tem o comando `@skill`; o alcance 9 foi alcançado com pontos de habilidade.

## 4. Um NPC da cidade e o próprio personagem nunca são atacados (`item4_npc_and_own_never_attacked.log`)
Em prontera (`@warp prontera 156 191`) 10 NPCs estavam à vista (classes 92, 99, 105, 700 e 722; nenhum Kafra entre eles, nenhuma das classes é um sprite de Kafra que eu pudesse nomear, então "um NPC da cidade" é o que foi testado). Para cada NPC, para o próprio personagem (id 2000000), para o id 0 e para um id desconhecido: `Attack(id, false)` e `Attack(id, true)`.
- 13 alvos x 2 chamadas: todos `NotAttackable`, `OwnCombat.State` permaneceu `Idle`.
- Pacotes enviados no log durante tudo isso: **0 REQUEST_ACT, 0 REQUEST_MOVE** (a linha `RESULT item4`).
- Não exercitado: o caminho real do clique (`OwnInput.Step` com um pressionar do mouse). Lido no código: `OwnInput` chama `Attack` apenas para `EntityKind.Monster`; um clique num NPC ou no próprio personagem é um clique de caminhada (`Ask`), não um ataque.

## 5. Uma poção a 6 células, coletada (`item5_potion_6_cells.log`)
Em prontera: `@item 501 3`, `/drop 501 1` (o comando de desenvolvimento), o item caiu na célula do personagem (objeto 5631 em 157,192), o personagem andou até uma célula à distância simples 6 (própria 157,186) e `OwnCombat.PickUp(item)` foi chamado. 3 execuções:
- Execução 1 (6 células em linha reta): `PickUp()` true, estado `Fetching`, uma caminhada até 157,190 (2 células do item), depois `PICKUP_ITEM` enviado com a célula própria 157,190 parado; o servidor respondeu resultado **6** (recusado, como com uma célula de servidor desatualizada), o cliente pediu de novo 400 ms depois (`PickupRetryMs`), resposta resultado **0** (itemId 501, amount 1), o item saiu do modelo 0,8 s após a chamada.
- Execução 2: o mesmo, uma primeira recusa (resultado 6) e a segunda requisição com resultado 0; sumiu após 0,8 s.
- Execução 3: um `PICKUP_ITEM`, resultado 0, sumiu após 0,5 s.
- Nas 3 a requisição foi enviada só depois que a caminhada terminou a até 2 células; o item foi removido e a contagem de poções no inventário de desenvolvimento permaneceu 4 (3 do `@item` mais a que estava no inventário; cada uma largada foi coletada de novo).
- O resultado 6 numa requisição enviada logo após o fim da caminhada (2 de 3 execuções) é a latência para a qual serve a nova tentativa do plano (D13); precisou de uma requisição extra cada vez, sem segunda falha.

## O que ficou
O personagem foi devolvido como assassino (`@job 12`, uma faca em cada mão, `prt_fild08` 102,298, nível base 13). No lado do servidor, os pontos de Owl's Eye e Vulture's Eye do item 3 e a mudança de `@skpoint` permanecem nos dados do personagem de desenvolvimento, e 4 poções vermelhas e o arco com flechas estão em seu inventário. O Play Mode foi parado; nada foi criado na cena nem nas configurações.
