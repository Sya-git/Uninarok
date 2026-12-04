# UNIT_MOVE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_MOVE` |
| **ID do pacote** | `0x0086` |
| **Tamanho declarado** | 16 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot (toda caminhada de toda unidade em visão) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_move` (verificado em 2026-11-22, SPEC-0010 T0.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_move` para a área sem a própria unidade, cada vez que uma unidade que a área já conhece inicia uma caminhada ou muda de caminho.

**Descrição:** Uma unidade conhecida anda. A própria unidade recebe `PLAYER_MOVE`; uma unidade que entra em visão no meio da caminhada vem com `UNIT_MOVE_ENTRY`, que o Hercules também envia no lugar deste pacote quando a velocidade de caminhada mudou.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0086`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade (ID da conta para jogadores). |
| MoveData | `UninarokMoveData` | 6 bytes | Célula de origem (a célula da unidade no servidor quando o pacote é enviado) e destino; subcélula sempre 8/8. [`UninarokMoveData`](../../../../../data/UninarokMoveData.md). |
| StartTick | `uint` | 4 bytes | Tick do servidor quando o pacote é enviado: o início da caminhada. |

**Leitura:** `UnitId`, `UninarokMoveData.Read`, `StartTick`; termina com `Remaining == 0`. O caminho entre as duas células não é enviado: o cliente o procura (PLAN-0010 4.4).
