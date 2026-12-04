# MAP_CHANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NPCACK_MAPMOVE` |
| **ID do pacote** | `0x0091` |
| **Tamanho declarado** | 22 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_changemap` (verificado em 2026-11-22, SPEC-0010 T0.2). Captura: sim (`Map-20261117-124252.bin`: `iz_int.gat`, 18, 27) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `pc_setpos` (warp, teleport, movimento pelo servidor), também quando o destino está no mesmo mapa, e logo após `MAP_LOADED` quando um script moveu o jogador durante o carregamento (`state.rewarp`). `pc_authok` também envia um logo após `AUTHENTICATION_ACCEPTED`, para o próprio lugar da entrada: o cliente o descarta (PLAN-0010 D23).

**Descrição:** O jogador é movido para um mapa do mesmo servidor de mapa. O servidor já removeu o jogador do lugar antigo; o cliente carrega o mapa e responde `MAP_LOADED`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0091`. |
| MapName | string ASCII fixa | 16 bytes | Mapa com o sufixo `.gat`, preenchido com NUL. |
| X | `ushort` | 2 bytes | Célula X. |
| Y | `ushort` | 2 bytes | Célula Y. |

**Leitura:** nome (`FixedString32Bytes`), `X`, `Y`; termina com `Remaining == 0`. Sem direção: o Hercules vira o jogador para o norte (`player_warp_keep_direction` desligado).
