# STATUS_VALUE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_COUPLESTATUS` |
| **ID do pacote** | `0x0141` |
| **Tamanho declarado** | 14 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets_len`, verificado em 2026-12-15, SPEC-0027 T1.4); layout de `PACKET_ZC_COUPLESTATUS` (`packets_struct.h`). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_updatestatus` para `SP_STR` (13) a `SP_LUK` (18), na entrada no mapa e a cada mudança (SPEC-0027 E3, E4).

**Descrição:** Base e bônus de um atributo.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0141`. |
| StatusId | `uint` | 4 bytes | `SP_STR` 13 a `SP_LUK` 18. |
| Base | `int` | 4 bytes | Valor base. |
| Bonus | `int` | 4 bytes | Bônus (pode ser negativo). |

**Leitura:** leia os campos na ordem; termina com `Remaining == 0`. SPEC-0027 FR-8.
