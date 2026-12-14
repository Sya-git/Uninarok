# TABLE_MESSAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_MSG` |
| **ID do pacote** | `0x0291` |
| **Tamanho declarado** | 4 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_msgtable` (verificado em 2026-12-14, SPEC-0022 T1.7). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_msgtable`.

**Descrição:** Linha no chat com o texto do id. Id fora da tabela aparece como `[msg N]` (SPEC-0022 FR-13).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0291`. |
| MessageId | `ushort` | 2 bytes | Índice da linha na tabela de mensagens, base 0. |
