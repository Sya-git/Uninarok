# STATUS_COST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_STATUS_CHANGE` |
| **ID do pacote** | `0x00BE` |
| **Tamanho declarado** | 5 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets_len`, verificado em 2026-12-15, SPEC-0027 T1.4); layout de `PACKET_ZC_STATUS_CHANGE` (`packets_struct.h`). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_updatestatus` para `SP_USTR` (32) a `SP_ULUK` (37) (SPEC-0027 E4).

**Descrição:** Custo do próximo ponto de um atributo.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00BE`. |
| StatusId | `ushort` | 2 bytes | `SP_USTR` 32 a `SP_ULUK` 37. |
| Cost | `byte` | 1 byte | Pontos necessários para o próximo ponto. |

**Leitura:** leia os campos na ordem; termina com `Remaining == 0`. SPEC-0027 FR-8.
