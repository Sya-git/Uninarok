# REQUEST_MOVE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQUEST_MOVE` |
| **ID do pacote** | `0x035F` |
| **Tamanho declarado** | 5 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pWalkToXY` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_WalkToXY` (offset 2).

**Descrição:** Pede ao servidor que leve o jogador andando até um tile.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x035F`. |
| Position | `UninarokPosition` | 3 bytes | Tile de destino; os bits de direção são ignorados pelo Hercules. [`UninarokPosition`](../../../../../data/UninarokPosition.md). |

**Serialização:** escreva o cabeçalho, depois `UninarokPosition.Write` com o X e o Y de destino (direção `0`). O servidor responde `PLAYER_MOVE` ou `UNIT_STOP_MOVE`.
