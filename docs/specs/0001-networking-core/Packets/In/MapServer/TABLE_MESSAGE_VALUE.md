# TABLE_MESSAGE_VALUE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_MSG_VALUE` |
| **ID do pacote** | `0x07E2` |
| **Tamanho declarado** | 8 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_msgtable_num` (verificado em 2026-12-14, SPEC-0022 T1.7). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_msgtable_num`.

**Descrição:** Linha no chat com o texto do id, com `Value` no lugar do `%d`. Id fora da tabela aparece como `[msg N]` (SPEC-0022 FR-13).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x07E2`. |
| MessageId | `ushort` | 2 bytes | Índice da linha na tabela de mensagens, base 0. |
| Value | `int` | 4 bytes | Número do `%d`. |
