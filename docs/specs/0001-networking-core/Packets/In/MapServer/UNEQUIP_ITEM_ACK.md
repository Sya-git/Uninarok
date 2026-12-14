# UNEQUIP_ITEM_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_REQ_TAKEOFF_EQUIP_ACK` |
| **ID do pacote** | `0x099A` |
| **Tamanho declarado** | 9 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_unequipitemack` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado quando um item vestido é retirado, a pedido ou pelo servidor.

**Descrição:** Resultado da retirada de um item vestido.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x099A`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
| Location | `uint` | 4 bytes | Posições liberadas (bits de `EQP_*`). |
| Result | `byte` | 1 byte | `0`: sucesso; `1`: falha. |

**Leitura:** leia todos os campos; termina com `Remaining == 0`.
