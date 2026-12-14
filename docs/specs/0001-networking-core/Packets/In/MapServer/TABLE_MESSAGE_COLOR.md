# TABLE_MESSAGE_COLOR

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_MSG_COLOR` |
| **ID do pacote** | `0x09CD` |
| **Tamanho declarado** | 8 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_msgtable_color` (verificado em 2026-12-14, SPEC-0022 T1.7). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_msgtable_color`.

**Descrição:** Como o `0x0291`, colorida. Id fora da tabela aparece como `[msg N]` (SPEC-0022 FR-13).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x09CD`. |
| MessageId | `ushort` | 2 bytes | Índice da linha na tabela de mensagens, base 0. |
| Color | `uint` | 4 bytes | Cor em BGR. |

**Cor:** o Hercules envia `RGB2BGR(cor)` (`0x00BBGGRR`); o struct entrega `0x00RRGGBB` (SPEC-0022, plano H6).
