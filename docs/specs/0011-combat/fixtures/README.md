# Fixtures da SPEC-0011

## Lutas gravadas: `combat-*.bin`, `combat-*.server.txt` (T1.5, FR-1, FR-13)

O que o map server enviou ao personagem de desenvolvimento `Boneco3` (conta 2000000, uma conta de teste do servidor local, grupo 99 durante a sessão por meio do plugin), gravado com o capture tee da SPEC-0001 (`UNINAROK_NET_TRACE`) em 2026-11-22 e 2026-11-23: os bytes recebidos de uma conexão de mapa cada, desde o primeiro byte. Um script descartável no editor enviou as requisições (ataque, caminhada, pickup, equipar, restart, comandos de GM); não foi mantido.

Servidor: `Hercules-2026.09/` deste repositório, `PACKETVER` 20220406, renewal, executado com `bin/map-server.exe --load-plugin uninarok_pathdump --uninarok-walklog <file> --uninarok-gm 2000000` (plugin conforme o SPEC-0011 T0.2).

| Arquivo | Sessão |
|---|---|
| `combat-fight` | (a) prt_fild08, gatuno (base 1, job 1 no início) com uma faca e AGI, LUK e DEX aumentados: 20 porings mortos com ataque contínuo (críticos, ataques duplos: wire type 8), nível base 2 e níveis de job 2 a 4 alcançados por EXP; depois AGI e DEX reduzidos, mais 5 porings, a faca retirada, mais 5, LUK reduzido, hornets: erros próprios (15), acertos e erros de hornets no personagem, HP de 53 até 20, depois 90 s de descanso com o HP regenerando até 35; `@killmonster` no final. 30 mortes de monstros no total |
| `combat-death` | (b) prt_fild08: `@kill` (morte própria), `@raise` (revivido no lugar), 4 lobos gerados que nunca alcançaram o personagem, `@kill` de novo, depois `RESTART` 0: uma troca de mapa para o save point (int_land 77,101) com 2 HP. Um primeiro `RESTART` foi enviado em pé e ignorado pelo servidor |
| `combat-bow` | (c) prt_fild08, arqueiro: um arco que falhou ao equipar no nível base 3 (o alcance continua 1, duas respostas de longe demais com alcance 1, um `ACTION_FAILURE` type 3 para as flechas), depois `@blvl 10` (para a base 13), arco e flechas equipados (`ATTACK_RANGE` 5), uma resposta de longe demais a 8 células, porings mortos a 1, 3 e 5 células, as flechas retiradas e um ataque respondido com `ACTION_FAILURE` type 0 |
| `combat-dual` | (d) prt_fild08, assassino: primeiro um equipar da mão direita que falhou (só a faca esquerda, 6 mortes sem dano de segunda mão; os porings saquearam seus drops), depois duas facas novas em ambas as mãos: lunatics mortos com dano de segunda mão (`leftDamage`, também em multi-hits), um pickup a 6 células recusado (resultado 6), três drops próprios coletados (resultado 0), mais um recusado (resultado 6) |

O segundo cliente do plano §6.2 (d), outro personagem visto lutando e coletando, e o loot reservado para outro jogador, são gravados separadamente em T1.6.

`<name>.server.txt` é o walk log do plugin para o tempo daquela sessão, cortado em blocos inteiros: uma vez por segundo `S tick account hp max_hp sp max_sp base_level job_level base_exp job_exp next_base_exp next_job_exp` (o status do próprio personagem como o servidor o tem), depois `A tick account map x y`, as linhas `U id type class x y walking state [hp max_hp]` do que está à vista (hp e max_hp para monstros), `E count`; e linhas `W ...` de cada caminhada iniciada (formato em `docs/specs/0010-world-session/fixtures/README.md`). A última linha `S` é a verdade do servidor ao fim da sessão; para um monstro, o `hp` de sua última linha `U` é o seu HP.

Nenhum arquivo contém o nome da conta nem a senha (ambos pesquisados em 2026-11-23, no editor, sem imprimir nenhum dos dois).
