# USE_ITEM

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_USE_ITEM` |
| **ID do pacote** | `0x0439` |
| **Tamanho declarado** | 8 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | documented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pUseItem` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_UseItem` (offsets 2 e 4).

**Descrição:** Usa um item do inventário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0439`. |
| InventoryIndex | `ushort` | 2 bytes | Índice do inventário **mais 2**. |
| TargetId | `uint` | 4 bytes | ID do objeto do alvo (o próprio ID do jogador para uso em si mesmo). |
