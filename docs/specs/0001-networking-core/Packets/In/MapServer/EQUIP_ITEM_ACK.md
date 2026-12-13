# EQUIP_ITEM_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_REQ_WEAR_EQUIP_ACK` |
| **ID do pacote** | `0x0999` |
| **Tamanho declarado** | 11 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_equipitemack` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Resposta a `0x0998`.

**Descrição:** Resultado do pedido de vestir um item.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0999`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
| Location | `uint` | 4 bytes | Posições em que o item foi vestido (bits de `EQP_*`). |
| ViewSprite | `ushort` | 2 bytes | Visual do item; `0` quando não é visível ou na recusa. |
| Result | `byte` | 1 byte | `0`: sucesso; `1`: nível insuficiente; `2`: falha. |

**Leitura:** leia todos os campos; termina com `Remaining == 0`.
