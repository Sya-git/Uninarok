# SKILL_LIST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SKILLINFO_LIST` (struct `PACKET_ZC_SKILLINFO_LIST`) |
| **ID do pacote** | `0x010F` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `packets_struct.h` (`SKILLDATA` com `name`, 37 bytes) e `clif_skillinfoblock` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | pacote frio: aloca o array de registros e os nomes |

**Uso no Hercules:** Enviado por `clif_skillinfoblock` no primeiro `LoadEndAck` depois de conectar ao servidor de mapa e depois de `0x0112`. Corta a lista em 8192 bytes; o resto vem um a um como `SKILL_ADD` + `SKILL_UPDATE`, e `WE_CALLPARTNER` sempre vem assim.

**Descrição:** A árvore de skills inteira do próprio personagem (SPEC-0015 FR-1).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x010F`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Skills | record[] | 37 bytes cada | `ushort` id, `int` inf, `ushort` level, `ushort` sp, `ushort` range, `byte[24]` nome, `byte` upFlag (o registro de `SKILL_ADD`). |

**Leitura:** o payload (sem ID e comprimento) deve ser múltiplo de 37 bytes, senão `PacketFormatException`; termina com `Remaining == 0`.
