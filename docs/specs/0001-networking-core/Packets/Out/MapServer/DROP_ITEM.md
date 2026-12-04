# DROP_ITEM

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_ITEM_THROW` |
| **ID do pacote** | `0x0363` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Servidor real 2026-11-22 (Hercules compilado para 20220406): enviado e recebido no servidor local, decodificado sem sobra (SPEC-0010 T8.5). Captura: não; handler `clif->pDropItem` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_DropItem` (offsets 2 e 4).

**Descrição:** Larga itens do inventário no chão.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0363`. |
| InventoryIndex | `ushort` | 2 bytes | Índice do inventário **mais 2** (o servidor subtrai 2). |
| Amount | `ushort` | 2 bytes | Quantidade a largar. |
