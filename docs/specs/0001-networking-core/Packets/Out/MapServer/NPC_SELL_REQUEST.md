# NPC_SELL_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_PC_SELL_ITEMLIST` |
| **ID do pacote** | `0x00C9` |
| **Tamanho declarado** | Variável (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_parse_NpcSellListSend` e `packets_struct.h` `struct PACKET_CZ_PC_SELL_ITEMLIST` (verificado em 2026-12-18, SPEC-0029 T1.2). Captura: não |
| **Aloca** | pacote frio: guarda o array de entradas |

**Uso no Hercules:** Tratado por `clif_parse_NpcSellListSend`; índice repetido ou quantidade acima da posse recusa tudo (SPEC-0029 H6).

**Cancelamento (SPEC-0029 FR-9, H8):** o cliente também envia a **lista vazia** (`C9 00 04 00`) ao cancelar, fechar pelo X ou apertar `Esc` com a lista de venda aberta. No Hercules, `npc_selllist` com lista vazia zera o `npc_shopid` e sempre responde com `0x00CB`, sem entregar, cobrar nem apagar nada: resultado 0 em loja comum; falhas: 2 (acima do peso), 3 e 1 (NPC longe) e 1 (sem `npc_shopid`, ou zeny no máximo) (`clif.cpp`, `clif_parse_NpcSellListSend`). No rAthena o personagem fica preso (`npc_shopid` gravado ao abrir a lista) até chegar uma lista de compra ou venda, mesmo vazia. O cliente descarta essa resposta sem mensagem (PLAN-0029 D13).

**Descrição:** Pedido de venda: itens e quantidades do carrinho.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00C9`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Entries | record[] | 4 bytes cada | `ushort` índice do inventário, `ushort` quantidade. |

**Serialização:** `WireSize = 4 + 4 por entrada`, uma entrada por índice; lista vazia é só o cabeçalho.
