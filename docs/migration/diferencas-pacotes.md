# Diferenças de pacotes: Hercules → rAthena

| | |
|---|---|
| **Data** | 2026-12-09 |
| **PACKETVER** | 20220406 (cliente *main*) nos dois |
| **Base** | `Hercules-2026.09` e `rathena-master` (commit `e9fab26e7`) |
| **Método** | Leitura de código e headers preprocessados. Só o que o bot de carga usa (login, entrada no mapa, andar, ping, uma skill de chão) foi exercitado rodando |

Caminhos: `H` = `Hercules-2026.09/src`, `R` = `rathena-master/src`, `C` = `Uninarok-client/Assets/Scripts`.

Cliente → servidor: os 19 pacotes enviados têm o mesmo ID e tamanho. Servidor → cliente: dos 60 IDs tratados, as diferenças são as abaixo.

## 1. O que mudar no cliente

| ID | Diferença | Mudança no cliente | Evidência |
|---|---|---|---|
| P1 | **Registro do personagem.** O slot é `int16` no Hercules; no rAthena é `CharNum` (u8) seguido de `hairColor` (u8). Vale para `0x006B` e `0x0B6F` | `C/Networking/Runtime/Data/CharInfo.cs`: ler e escrever dois `byte`. Sem isso o slot sai errado quando a cor do cabelo é maior que 0 | `R/common/packets.hpp:90-91`; `H/char/char.cpp:2109` |
| P2 | **Sentar, levantar, pegar item.** Hercules usa `0x008A`; rAthena usa `0x08C8` (o pacote de dano), com `type` 1 = pegar, 2 = sentar, 3 = levantar | Em `0x08C8`, desviar os tipos 1, 2 e 3 para o tratamento de `OnAct` antes de `Blow.Classify` (`C/World/Combat/Blow.cs`, `C/World/WorldSession.cs`) | `R/map/clif.cpp:5300-5360`; `H/map/clif.cpp:5215-5260` |
| P3 | **Barra de HP de monstro.** Hercules reenvia a entrada da unidade com o HP; rAthena envia `0x0977` (14 bytes: id u32, hp u32, maxHp u32) a quem atacou | Criar o pacote de entrada `0x0977` e tratá-lo no `WorldSession` (SPEC-0011 FR-7) | `R/map/clif.cpp:19957`, `R/map/mob.cpp:2802` |
| P4 | **Recusa de login.** Hercules envia `0x0B02`; rAthena envia `0x083E`, com o mesmo formato (código u32 + data de 20 bytes) | Aceitar `0x083E` no mesmo tratamento de `REFUSE_LOGIN_3` | `R/common/packets.hpp:237-242`; `H/login/lclif.cpp:356` |
| P5 | **Tick no `0x0436`.** rAthena lê no byte 14, Hercules no 18 | `REQUEST_ENTER_MAP.cs`: gravar o tick no byte 14. Hoje o rAthena lê zeros até o primeiro heartbeat (os bots entraram assim sem erro) | `R/map/clif_shuffle.hpp:4744`; `H/map/packets_shuffle_main.h:9885` |

## 2. Diferenças que não exigem mudança

| ID | Diferença | Observação |
|---|---|---|
| P6 | Unidades andando: rAthena envia `0x09FD` (pacote completo) a cada passo novo; Hercules envia `0x0086` (16 bytes) | O cliente já trata `0x09FD` como continuação da caminhada (`UpsertWalking`). Conferir visualmente. Gera mais tráfego |
| P7 | rAthena sempre envia as duas abas de atalhos (`0x0B20`); Hercules só envia a aba 1 se tiver conteúdo | Afeta a premissa H3 do plano 0020, não o desenho |

## 3. Pacotes desconhecidos

O rAthena tem IDs que a tabela do cliente não conhece, em maioria entradas antigas (inferência). Um ID desconhecido derruba a conexão. Antes de dar a transição por concluída:

1. Gerar a tabela de tamanhos a partir do rAthena (o gerador atual é `HerculesPacketTableGenerator`).
2. Jogar uma sessão completa registrando qualquer pacote desconhecido.

## 4. Specs ainda não implementadas

**Nenhuma delas implementa pacote com ID, tamanho ou campos diferentes no rAthena.** O que muda são dados, comportamento e fatos citados do Hercules.

| Spec | Pacotes | Impacto | Tarefas afetadas |
|---|---|---|---|
| 0014 dados de skill | nenhum novo | Só falta a conferência visual (T12.8) | nenhuma |
| 0015 skills | já no código | `display_skill_fail` vem 2 no rAthena e 0 no Hercules: recusas durante o *delay* deixam de chegar em `0x0110`. No teste com bots, só o Hercules enviou recusas | nenhuma; decidir o valor no servidor |
| 0016 música | nenhum | Nenhum | nenhuma |
| 0017 sons | nenhum novo | **Depende de P2:** sentar e pegar item podem tocar som de golpe (inferência) | T3.2, T4.4 |
| 0018 janelas | nenhum | Nenhum | nenhuma |
| 0019 janela de skills | `0x00B0` var 12, `0x010F`, `0x0111`, `0x010E`, `0x0112`: iguais | **Dados diferentes** (seção 4.1) | T1.1, T1.4 a T1.7, T1.9 |
| 0020 hotbar | `0x0B20`, `0x0B21`, `0x043D`, `0x0983`: iguais no formato | P7; atrasos e recargas de skills seguem os valores do rAthena | T1.2 (citações), T2.1, T2.2 |

### 4.1 Dados da SPEC-0019

- **Formato:** `db/re/skill_db.yml` e `skill_tree.yml` em vez de `.conf`. Chaves `SpCost` e `Cooldown` (no Hercules: `SPCost`, `CoolDown`).
- **Regra do cast fixo invertida:** no rAthena, `-1` divide 20/80 e `0` é sem cast fixo; no Hercules, `0` divide 20/80 e negativo é sem fixo (`R/map/skill.cpp` `skill_vfcastfix`; `H/map/skill.cpp:17630`).
- **Valores** (350 skills de 1ª, 2ª e transcendentes, comparadas por leitura dos arquivos): diferem SP em 21, tempo de cast em 9, cast fixo em 19, pós-conjuração em 23 e recarga em 10. Ex.: *Aumentar Agilidade* tem pós-conjuração de 1000 ms no Hercules e 400 ms no rAthena.
- **Pré-requisitos:** iguais nas classes novice, 1ª e 2ª.
- A seção 6 da spec cita o `skill_db.conf` do Hercules; mudá-la exige aprovação do dono.

## 5. Não conferido

- Dano, tempos e valores de 3ª, 4ª e classes expandidas.
- Ícones de status, comandos `@` (só `@skpoint`) e limites de chat.
- Cada ponto de envio dos 54 IDs sem diferença de ID e tamanho.
