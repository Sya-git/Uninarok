# USE_ITEM_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_USE_ITEM_ACK` |
| **ID do pacote** | `0x01C8` |
| **Tamanho declarado** | 15 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_useitemack` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Resposta a `0x0439`. O sucesso é enviado à área (inclusive o uso de outros personagens); a recusa, só a quem pediu.

**Descrição:** Resposta ao uso de um item.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01C8`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
| ItemId | `uint` | 4 bytes | ID do item (o `view_id`, quando o item tem um). |
| AccountId | `uint` | 4 bytes | Personagem que usou. |
| Amount | `ushort` | 2 bytes | Quantidade restante; `0` na recusa. |
| Result | `byte` | 1 byte | `1`: usado; `0`: recusado. |

**Leitura:** leia todos os campos; termina com `Remaining == 0`.
