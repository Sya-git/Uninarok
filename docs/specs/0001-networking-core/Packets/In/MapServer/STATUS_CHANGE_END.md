# STATUS_CHANGE_END

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | structs `packet_status_change_end` e `packet_sc_notick` (`ZC_MSG_STATE_CHANGE`) |
| **ID do pacote** | `0x0196` |
| **Tamanho declarado** | 9 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `packets_struct.h` (`packet_status_change_end`), `clif_status_change_end` e `clif_status_change_notick` (verificado em 2026-12-09, SPEC-0015 T9.1). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_status_change_end` (`clif->sc_end`) quando um estado termina numa unidade, e por `clif_status_change_notick` para estados sem duração quando `display_status_timers` está desligado.

**Descrição:** Um ícone de estado termina (ou começa, sem duração) numa unidade.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0196`. |
| index | `short` | 2 bytes | ID do ícone de estado (`SI_*`); o cliente lê como `ushort`. |
| AID | `uint` | 4 bytes | ID da unidade. |
| state | `byte` | 1 byte | `0` fim, `1` início. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`. O cliente usa só o ícone 29 (`SI_TRICKDEAD`, Fingir de Morto) de qualquer unidade: estado 0 põe a unidade de pé, estado 1 a deita sem os ganchos de morte (SPEC-0015 FR-4, PLAN-0015 D28). Do próprio personagem usa também o ícone 160 (noite): estado 1 liga a noite e 0 a desliga (`@night`/`@day` do servidor; SPEC-0006).
