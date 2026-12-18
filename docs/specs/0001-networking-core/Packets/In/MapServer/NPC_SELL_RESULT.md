# NPC_SELL_RESULT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_PC_SELL_RESULT` |
| **ID do pacote** | `0x00CB` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_npc_sell_result` (verificado em 2026-12-18, SPEC-0029 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado ao fim de toda venda (SPEC-0029 H7); a loja acaba com sucesso ou falha.

**Descrição:** Resultado da venda.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00CB`. |
| Result | `byte` | 1 byte | `0` sucesso, `1` falha. |

**Leitura:** leia o byte; termina com `Remaining == 0`.
