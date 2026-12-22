# STATUS_CHANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_status_change` |
| **ID do pacote** | `0x0983` |
| **Tamanho declarado** | 29 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). layout de `packets_struct.h` (`packet_status_change`) e `clif_status_change_sub` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_status_change` e relacionados.

**Descrição:** Um efeito de estado (buff, debuff, alteração de estado) começa ou termina em uma unidade, com o tempo restante.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| index | `short` | 2 bytes | ID do ícone de estado (`SI_*`); o cliente lê como `ushort`. |
| AID | `uint` | 4 bytes | ID da unidade. |
| state | `byte` | 1 byte | `1` início, `0` fim. |
| Total | `uint` | 4 bytes | Duração total (ms). |
| Left | `uint` | 4 bytes | Duração restante (ms). |
| val1 | `int` | 4 bytes | Valor de estado 1. |
| val2 | `int` | 4 bytes | Valor de estado 2. |
| val3 | `int` | 4 bytes | Valor de estado 3. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`. O fim de um estado vem como [`0x0196`](STATUS_CHANGE_END.md), não como este pacote. O cliente usa só o ícone 46 (`SI_POSTDELAY`, delay pós-cast) do próprio personagem (SPEC-0015 FR-9, PLAN-0015 D10) e o ícone 29 (`SI_TRICKDEAD`, Fingir de Morto) de qualquer unidade, só para a pose (FR-4, D28), e o ícone 160 (`SI_SKE`, noite) do próprio personagem, estado `1` noite e `0` dia (SPEC-0006 FR-18, D34).
