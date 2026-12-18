# NPC_SHOP_CHOICE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_ACK_SELECT_DEALTYPE` |
| **ID do pacote** | `0x00C5` |
| **Tamanho declarado** | 7 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_parse_NpcBuySellSelected` (tratador do `0x00C5`) (verificado em 2026-12-18, SPEC-0029 T1.2). Captura: não |
| **Aloca** | pacote frio: não aloca |

**Uso no Hercules:** Tratado por `clif_parse_NpcBuySellSelected` depois do `0x00C4`; o servidor confere a proximidade do NPC e responde com a lista (SPEC-0029 H1).

**Descrição:** Escolha entre comprar e vender.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00C5`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |
| Type | `byte` | 1 byte | `0` comprar, `1` vender. |

**Serialização:** 7 bytes: ID, `NpcId`, `Type`.
