# AMMO_EQUIPPED

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | sem struct (`clif_arrowequip`, escrita direta no buffer) |
| **ID do pacote** | `0x013C` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_arrowequip` (verificado em 2026-12-13, SPEC-0026 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado entre as listas de [`0x0B08`](INVENTORY_START.md) quando há munição vestida, e por `pc_equipitem` ao vesti-la.

**Descrição:** A munição vestida. O cliente não implementa o pacote: a janela não precisa dele (SPEC-0026 FR-4) e o descarta pelo tamanho da tabela.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x013C`. |
| Index | `ushort` | 2 bytes | Índice do inventário da munição (slot + 2). |

**Leitura:** nenhuma.
