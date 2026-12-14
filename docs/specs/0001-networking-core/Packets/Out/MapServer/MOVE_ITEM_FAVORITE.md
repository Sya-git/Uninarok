# MOVE_ITEM_FAVORITE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_INVENTORY_TAB` |
| **ID do pacote** | `0x0907` |
| **Tamanho declarado** | 5 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif_parse_MoveItem` (verificado em 2026-12-13, SPEC-0026 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_MoveItem`; responde com `0x0908`.

**Descrição:** Favorita ou desfavorita um item.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0907`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
| Type | `byte` | 1 byte | `0`: favorito; `1`: normal. |
