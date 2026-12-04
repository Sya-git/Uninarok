# PICKUP_ITEM

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_ITEM_PICKUP` |
| **ID do pacote** | `0x0362` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pTakeItem` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_TakeItem` (offset 2). O item deve estar a até 2 células (quadrado) da célula do personagem no servidor (`pc_takeitem`). Resposta em caso de sucesso: `ITEM_PICKUP_ACK` com resultado 0, `UNIT_ACT` com ação 1 para a área, depois `ITEM_DISAPPEAR`; em caso de falha: `ITEM_PICKUP_ACK` com resultado diferente de 0 e nada mais (SPEC-0011 T0.1).

**Descrição:** Pega um item do chão.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0362`. |
| ItemObjectId | `uint` | 4 bytes | ID do objeto do item no chão (`ITAID` de `ITEM_FALL_ENTRY`). |
