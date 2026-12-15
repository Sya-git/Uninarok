# STATUS_UP_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_STATUS_CHANGE_ACK` |
| **ID do pacote** | `0x00BC` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets_len`, verificado em 2026-12-15, SPEC-0027 T1.4); layout de `PACKET_ZC_STATUS_CHANGE_ACK` (`clif.cpp` `clif_statusupack`). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_statusupack` em resposta a [STATUS_UP](../../Out/MapServer/STATUS_UP.md) (`0x00BB`); o valor real vem em `0x0141` (SPEC-0027 E5).

**Descrição:** Resultado do pedido de subir um atributo.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00BC`. |
| StatusId | `ushort` | 2 bytes | Atributo pedido (`SP_STR` 13 a `SP_LUK` 18). |
| Ok | `byte` | 1 byte | `0` = recusado. |
| Value | `byte` | 1 byte | Valor do atributo, preso a 255. |

**Leitura:** leia os campos na ordem; termina com `Remaining == 0`. SPEC-0027 FR-8.
