# Relatório do teste de carga: Hercules × rAthena

| | |
|---|---|
| **Data** | 2026-12-09 |
| **PACKETVER** | 20220406 nos dois |
| **Máquina** | Intel i5-14600KF, 64 GB, Windows 11. Servidor, banco (MariaDB 13.0.2) e bots na mesma máquina |
| **Ferramenta** | `Tools/LoadBot` |

## 1. Resumo

| Cenário | Hercules | rAthena |
|---|---|---|
| Todos na mesma tela, andando | cerca de **1750** | cerca de **1750 a 2000** |
| Mesma tela, andando e usando skill de área | cerca de **1250 a 1500** | cerca de **1750 a 2000** |
| Espalhados em 8 cidades | **3900 ou mais** | **3900 ou mais** |

"Aguenta" quer dizer: todos entraram e o ping p99 ficou até cerca de 200 ms.

- **Em CPU os dois são parecidos.** O rAthena foi melhor com muitas skills na mesma tela.
- **Em rede o rAthena gasta de 3 a 6 vezes mais.** Numa tela com 1000 jogadores: 116 contra 21 MB/s (cerca de 0,93 contra 0,17 Gbit/s). Os bots usam a rede interna da máquina, então esse limite **não apareceu no teste**. Num servidor com 1 Gbit/s, o rAthena bateria na rede por volta de 1000 jogadores na mesma tela, antes da CPU.
- **O mapa roda em um núcleo só.** Na mesma tela, a CPU do map-server chega a 97% de um núcleo com 1000 jogadores; o ping só dispara bem depois.
- **Entradas em massa são recusadas nos dois:** a fila de conexões pendentes é de 5 (`listen(fd, 5)` em `socket.cpp`).

## 2. Como foi feito

| Item | Hercules | rAthena |
|---|---|---|
| Build | Ninja, `RelWithDebInfo` com `/O2 /Ob2` (as bibliotecas em cache não têm Release) | `rAthena.sln`, Release x64, com otimização no link (LTCG) |
| Banco | `test_loadherc` (apagado depois) | `test_loadrath` (mantido, sem os personagens de teste) |
| Ordem | primeiro | depois, com o Hercules parado |

- Cada bot faz login, escolhe o personagem, entra no mapa e manda: um ping a cada 2 s, um passo por segundo e, no cenário de skill, *Thunderstorm* nível 1 a cada 3 s.
- **Mesma tela:** todos em Prontera (156, 185), num raio de 10 células (4 com skill).
- **Espalhados:** 8 cidades, num raio de 30 células.
- A cada degrau: entram os bots que faltam, 10 s de acomodação e 30 s de medição.
- Bot recusado tenta de novo até 8 vezes.
- A parada é por menos de 95% no jogo, p99 acima de 1 s ou mais de 5% sem resposta.

### DDoS

**A liberação do `127.0.0.1` é necessária nos dois.** Sem ela, de 30 bots entraram 5 no Hercules e 6 no rAthena, com `DDoS Attack detected from 127.0.0.1` no log. A liberação ficou aplicada:

| Servidor | Arquivo | Linha |
|---|---|---|
| Hercules | `conf/import/socket.conf` | `ip_rules: { allow_list: ( "127.0.0.1", ) }` |
| rAthena | `conf/import/packet_conf.txt` | `allow: 127.0.0.1` |

## 3. Resultados

Ping em ms (p50 / p99). CPU do map-server em % de **um** núcleo. MB/s é o que o servidor enviou.

### 3.1 Mesma tela, andando

| Bots | H no jogo | H ping | H MB/s | H CPU | rA no jogo | rA ping | rA MB/s | rA CPU |
|---|---|---|---|---|---|---|---|---|
| 500 | 500 | 11 / 18 | 5 | 64 | 500 | 11 / 17 | 28 | 60 |
| 1000 | 1000 | 23 / 45 | 21 | 97 | 1000 | 24 / 57 | 116 | 97 |
| 1250 | 1250 | 32 / 142 | 33 | 97 | 1250 | 26 / 75 | 183 | 98 |
| 1500 | 1500 | 50 / 83 | 48 | 98 | 1500 | 43 / 201 | 267 | 99 |
| 1750 | 1750 | 98 / 176 | 64 | 97 | 1750 | 59 / 201 | 367 | 99 |
| 2000 | 1930 | 226 / 362 | 74 | 97 | 2000 | 95 / 148 | 482 | 99 |
| 2500 | 2046 | 254 / 514 | 82 | 99 | 2214 | 246 / 411 | 565 | 99 |

### 3.2 Mesma tela, andando e usando skill

| Bots | H no jogo | H ping | H MB/s | H CPU | rA no jogo | rA ping | rA MB/s | rA CPU |
|---|---|---|---|---|---|---|---|---|
| 500 | 500 | 10 / 17 | 9 | 60 | 500 | 10 / 20 | 25 | 58 |
| 1000 | 1000 | 19 / 37 | 34 | 95 | 1000 | 16 / 30 | 94 | 89 |
| 1250 | 1250 | 29 / 60 | 52 | 99 | 1250 | 20 / 35 | 145 | 97 |
| 1500 | 1500 | 68 / 286 | 73 | 98 | 1500 | 29 / 49 | 206 | 100 |
| 1750 | 1604 | 851 / 1998 | 75 | 83 | 1750 | 44 / 71 | 278 | 100 |
| 2000 | | | | | 2000 | 74 / 118 | 358 | 99 |
| 2500 | | | | | 2238 | 341 / 1672 | 406 | 98 |

Diferença observada: só o Hercules enviou recusas de skill (`0x0110`, cerca de 1100 por segundo com 1500 bots), porque o rAthena vem com `display_skill_fail: 2`. As skills executadas foram equivalentes.

### 3.3 Espalhados em 8 cidades

| Bots | H no jogo | H ping | H MB/s | H CPU | rA no jogo | rA ping | rA MB/s | rA CPU |
|---|---|---|---|---|---|---|---|---|
| 1000 | 1000 | 7 / 14 | 1 | 38 | 1000 | 5 / 10 | 2 | 25 |
| 2000 | 2000 | 33 / 56 | 3 | 98 | 2000 | 14 / 28 | 9 | 83 |
| 2500 | 2496 | 54 / 86 | 5 | 97 | 2500 | 23 / 38 | 14 | 98 |
| 3000 | 2972 | 40 / 91 | 7 | 98 | 3000 | 45 / 147 | 20 | 99 |
| 3500 | 3471 | 67 / 123 | 9 | 97 | 3491 | 58 / 161 | 27 | 99 |
| 3900 | 3870 | 74 / 128 | 11 | 98 | 3891 | 68 / 164 | 33 | 99 |

3900 é o teto do teste: o Windows limita cada processo a 4096 conexões.

### 3.4 Memória do map-server

| | Hercules | rAthena |
|---|---|---|
| Quase vazio | 145 MB | 445 MB |
| 3900 bots | 683 MB | 1440 MB |

## 4. O que os números não dizem

- **Não é a capacidade de um servidor real.** Não há monstros, NPCs ativos, itens, combate entre jogadores nem latência de internet. Espere menos em produção.
- **Cada degrau foi medido uma vez**, por 30 s. Diferenças pequenas (como 1750 × 2000) estão dentro da variação.
- **Bots e servidor disputam a mesma máquina** (os bots usaram de 1 a 4 núcleos de 20). Outras atividades na máquina não foram controladas.
- **Os poucos que não entraram nos degraus altos** receberam `0x0081`, provavelmente sessão presa de uma tentativa anterior (inferência).
- **Os builds não são idênticos:** o rAthena usou otimização no link e o Hercules não.

## 5. Como repetir

1. Compilar os dois (comando do rAthena em [plano-migracao.md](plano-migracao.md); Hercules com CMake em `build-release/`).
2. Criar um banco de teste para cada um, importando `sql-files/main.sql` e `logs.sql`, e apontar o servidor para ele.
3. `dotnet build Tools/LoadBot -c Release`.
4. Rodar, um servidor por vez:

```powershell
.\Tools\LoadBot\rodar.ps1 -Servidor hercules -Cenario crowd -Degraus 500,1000 -MySqlCnf <arquivo .cnf> -Saida <pasta>
```

O script apaga e recria os personagens de teste. Use apenas bancos de teste.
