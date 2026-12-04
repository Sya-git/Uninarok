# PLAYER_MOVE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_PLAYERMOVE` |
| **ID do pacote** | `0x0087` |
| **Tamanho declarado** | 12 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm (toda vez que o jogador local recebe ordem de andar) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_walkok` após um `REQUEST_MOVE` válido.

**Descrição:** Confirma o pedido de caminhada do jogador local e informa o destino. O cliente então interpola o movimento.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0087`. |
| StartTick | `uint` | 4 bytes | Tick do servidor em que o movimento começa. |
| MoveData | `UninarokMoveData` | 6 bytes | Tile de origem e de destino do caminho. [`UninarokMoveData`](../../../../../data/UninarokMoveData.md). |

**Leitura:** `StartTick = r.ReadUInt32(); MoveData = UninarokMoveData.Read(ref r);` terminando com `Remaining == 0`. Outras unidades usam `UNIT_MOVE_ENTRY` / `UNIT_NEW_ENTRY`.
