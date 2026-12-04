# UNIT_STAND_ENTRY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_idle_unit` |
| **ID do pacote** | `0x09FF` |
| **Tamanho declarado** | Variable (`Size = -1`); o Hercules 20220406 sempre envia 108 bytes |
| **Status** | verified |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; layout de `packets_struct.h` (`packet_idle_unit`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_set_unit_idle`.

**Descrição:** Uma unidade parada (que não se move) entra em visão, por exemplo quando o cliente entra em uma área.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| PacketLength | `ushort` | 2 bytes | Comprimento total do pacote incluindo este cabeçalho. |
| objecttype | `byte` | 1 byte | Tipo de unidade (veja `UNIT_MOVE_ENTRY`). |
| AID | `uint` | 4 bytes | ID da conta ou ID do objeto. |
| GID | `uint` | 4 bytes | ID do personagem de um jogador; `0` para qualquer outra unidade. |
| speed | `short` | 2 bytes | Velocidade de caminhada. |
| bodyState | `short` | 2 bytes | Estado do corpo. |
| healthState | `short` | 2 bytes | Estado de saúde. |
| effectState | `int` | 4 bytes | Flags de opção / efeito. |
| job | `short` | 2 bytes | Job ou classe de sprite. |
| head | `ushort` | 2 bytes | Sprite da cabeça. |
| weapon | `uint` | 4 bytes | Sprite da arma. |
| shield | `uint` | 4 bytes | Sprite do escudo. |
| accessory | `ushort` | 2 bytes | Sprite da cabeça inferior. |
| accessory2 | `ushort` | 2 bytes | Sprite da cabeça superior. |
| accessory3 | `ushort` | 2 bytes | Sprite da cabeça do meio. |
| headpalette | `short` | 2 bytes | Cor do cabelo. |
| bodypalette | `short` | 2 bytes | Cor do corpo. |
| headDir | `short` | 2 bytes | Direção da cabeça: `0` reta, `1` direita, `2` esquerda. |
| robe | `ushort` | 2 bytes | Sprite da vestimenta (garment). |
| GUID | `uint` | 4 bytes | ID da guild. |
| GEmblemVer | `short` | 2 bytes | Versão do emblema. |
| honor | `short` | 2 bytes | Honra. |
| virtue | `int` | 4 bytes | Virtude. |
| isPKModeON | `byte` | 1 byte | Flag de PK. |
| sex | `byte` | 1 byte | Sexo. |
| PosDir | `UninarokPosition` | 3 bytes | Tile e direção de frente. [`UninarokPosition`](../../../../../data/UninarokPosition.md). |
| xSize | `byte` | 1 byte | Dica de largura de colisão. |
| ySize | `byte` | 1 byte | Dica de altura de colisão. |
| state | `byte` | 1 byte | Estado da unidade (`0` em pé, `1` morta ou fingindo-se de morta, `2` sentada; `vd->dead_sit`). |
| clevel | `short` | 2 bytes | Nível base. |
| font | `short` | 2 bytes | Fonte do chat. |
| maxHP | `int` | 4 bytes | HP máximo. |
| HP | `int` | 4 bytes | HP atual. |
| isBoss | `byte` | 1 byte | Flag de boss. |
| body | `ushort` | 2 bytes | Estilo do corpo. |
| name | string ASCII fixa | 24 bytes | Nome da unidade. |
