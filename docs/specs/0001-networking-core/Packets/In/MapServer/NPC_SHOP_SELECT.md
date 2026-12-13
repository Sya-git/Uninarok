# NPC_SHOP_SELECT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SELECT_DEALTYPE` |
| **ID do pacote** | `0x00C4` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_npcbuysell` (escrita direta no buffer, sem struct) (verificado em 2026-12-13, SPEC-0028 T1.5). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_npcbuysell` ao clicar num NPC vendedor.

**Descrição:** Pergunta se o jogador quer comprar ou vender.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00C4`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
