# ARROW_EQUIP

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | sem struct (`clif_arrowequip`, escrita direta no buffer) |
| **ID do pacote** | `0x013C` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets_len`, verificado em 2026-12-15, SPEC-0027 T1.4); layout de `clif.cpp` `clif_arrowequip`. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado entre as listas de [`0x0B08`](INVENTORY_START.md) quando há munição vestida, e por `pc_equipitem` ao vesti-la. A munição vestida não vem nas listas (SPEC-0027 E2).

**Descrição:** A munição vestida.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x013C`. |
| Index | `ushort` | 2 bytes | Índice do inventário da munição (slot + 2). |

**Leitura:** leia o índice; termina com `Remaining == 0`. SPEC-0027 FR-2.
