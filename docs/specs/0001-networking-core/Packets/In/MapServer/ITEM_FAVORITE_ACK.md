# ITEM_FAVORITE_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_INVENTORY_TAB` |
| **ID do pacote** | `0x0908` |
| **Tamanho declarado** | 5 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_favorite_item` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Resposta a `0x0907`; também enviado para cada item favorito junto das listas do inventário.

**Descrição:** Um item entrou ou saiu dos favoritos.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0908`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
| Type | `byte` | 1 byte | `0`: favorito; `1`: normal. |

**Leitura:** leia todos os campos; termina com `Remaining == 0`.
