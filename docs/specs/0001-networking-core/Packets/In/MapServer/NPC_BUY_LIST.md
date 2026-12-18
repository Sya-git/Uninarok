# NPC_BUY_LIST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_PC_PURCHASE_ITEMLIST` |
| **ID do pacote** | `0x0B77` |
| **Tamanho declarado** | Variável (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_buylist` e `packets_struct.h` `struct PACKET_ZC_PC_PURCHASE_ITEMLIST` (verificado em 2026-12-18, SPEC-0029 T1.2). Captura: não |
| **Aloca** | pacote frio: aloca o array de itens |

**Uso no Hercules:** Enviado por `clif_buylist` depois do `0x00C5` de compra, ou direto por `callshop` (SPEC-0029 H2, H4).

**Descrição:** Lista de compra da loja de NPC, com o preço e o preço com desconto.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0B77`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Items | record[] | 19 bytes cada | `uint` ID do item (view ID ou do item), `uint` preço, `uint` preço com desconto, `byte` tipo, `ushort` view sprite, `uint` local. |

**Leitura:** o resto depois do cabeçalho tem de ser múltiplo de 19 bytes, senão `PacketFormatException`; lista vazia é válida. O preço com desconto vem do servidor (skills Desconto e Compulsão).
