# DROP_ITEM_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ITEM_THROW_ACK` |
| **ID do pacote** | `0x00AF` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-22). Captura: não; layout de `packets_struct.h`. Servidor real 2026-11-22 (Hercules compilado para 20220406): enviado e recebido no servidor local, decodificado sem sobra (SPEC-0010 T8.5). |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_dropitem`, depois que o item está no chão (`ITEM_FALL_ENTRY`).

**Descrição:** Itens saíram do inventário: foram largados. Um drop que o servidor recusa não tem resposta própria.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00AF`. |
| InventoryIndex | `ushort` | 2 bytes | Índice do inventário **mais 2**. |
| Amount | `ushort` | 2 bytes | Quantidade removida. |
