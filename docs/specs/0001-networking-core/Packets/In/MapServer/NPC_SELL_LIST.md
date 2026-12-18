# NPC_SELL_LIST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_PC_SELL_ITEMLIST` |
| **ID do pacote** | `0x00C7` |
| **Tamanho declarado** | Variável (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_selllist` e `packets_struct.h` `struct PACKET_ZC_PC_SELL_ITEMLIST` (verificado em 2026-12-18, SPEC-0029 T1.2). Captura: não |
| **Aloca** | pacote frio: aloca o array de itens |

**Uso no Hercules:** Enviado por `clif_selllist` depois do `0x00C5` de venda, ou direto por `callshop` (SPEC-0029 H3, H4).

**Descrição:** Lista de venda da loja de NPC: os itens do inventário que o NPC compra.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00C7`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Items | record[] | 10 bytes cada | `ushort` índice do inventário (slot mais 2), `uint` preço, `uint` preço com sobrepreço. |

**Leitura:** o resto depois do cabeçalho tem de ser múltiplo de 10 bytes, senão `PacketFormatException`. A quantidade não vai no pacote: vem do inventário. O servidor não tira os itens vestidos; o cliente os filtra.
