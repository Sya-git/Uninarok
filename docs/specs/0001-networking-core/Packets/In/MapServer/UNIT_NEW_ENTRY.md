# UNIT_NEW_ENTRY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_spawn_unit` |
| **ID do pacote** | `0x09FE` |
| **Tamanho declarado** | Variable (`Size = -1`); o Hercules 20220406 sempre envia 107 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; layout de `packets_struct.h` (`packet_spawn_unit`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_spawn_unit`.

**Descrição:** Uma unidade surge em visão (acabou de aparecer: login, warp, spawn de monstro).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| PacketLength | `ushort` | 2 bytes | Comprimento total do pacote incluindo este cabeçalho. |
| objecttype | `byte` | 1 byte | Tipo de unidade (veja `UNIT_MOVE_ENTRY`). |
| AID | `uint` | 4 bytes | ID da conta ou ID do objeto. |
| GID | `uint` | 4 bytes | ID do objeto. |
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
| headDir | `short` | 2 bytes | Direção da cabeça. |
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
| clevel | `short` | 2 bytes | Nível base. |
| font | `short` | 2 bytes | Fonte do chat. |
| maxHP | `int` | 4 bytes | HP máximo. |
| HP | `int` | 4 bytes | HP atual. |
| isBoss | `byte` | 1 byte | Flag de boss. |
| body | `short` | 2 bytes | Estilo do corpo. |
| name | string ASCII fixa | 24 bytes | Nome da unidade. |
