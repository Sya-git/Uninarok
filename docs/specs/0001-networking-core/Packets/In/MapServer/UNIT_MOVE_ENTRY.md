# UNIT_MOVE_ENTRY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_unit_walking` |
| **ID do pacote** | `0x09FD` |
| **Tamanho declarado** | Variable (`Size = -1`); o Hercules 20220406 sempre envia 114 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; layout de `packets_struct.h` (`packet_unit_walking`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_set_unit_walking` (quando uma unidade que anda entra em visão, e por `clif_move` quando sua velocidade de caminhada mudou). A partir de PACKETVER 20131223 é também assim que o HP de um monstro chega ao cliente: `mob_damage` e `mob_heal` o reenviam para a área após cada mudança enquanto `clif_show_monster_hp_bar` valer (HP abaixo do HP máximo, `show_monster_hp_bar` ativo, não é boss, Emperium nem guardião); o golpe fatal é reenviado com `HP` 0. Uma cura até o HP máximo não envia nada (SPEC-0011 H10). Nos três pacotes de entrada, `maxHP` e `HP` são `-1` quando essa regra não vale (verificado em 2026-11-22, SPEC-0011 T1.1).

**Descrição:** Uma unidade que já está andando entra em visão. Igual a `UNIT_STAND_ENTRY`, mas com um caminho de caminhada e um horário de início no lugar de uma posição.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| PacketLength | `ushort` | 2 bytes | Comprimento total do pacote incluindo este cabeçalho. |
| objecttype | `byte` | 1 byte | Tipo de unidade, veja a tabela abaixo. |
| AID | `uint` | 4 bytes | ID da conta (jogadores) ou ID do objeto. |
| GID | `uint` | 4 bytes | ID do personagem de um jogador; `0` para qualquer outra unidade. |
| speed | `short` | 2 bytes | Velocidade de caminhada em ms por tile. |
| bodyState | `short` | 2 bytes | Flags do estado do corpo. |
| healthState | `short` | 2 bytes | Flags do estado de saúde. |
| effectState | `int` | 4 bytes | Flags de opção / efeito. |
| job | `short` | 2 bytes | ID de job ou de classe de sprite. |
| head | `ushort` | 2 bytes | Sprite da cabeça. |
| weapon | `uint` | 4 bytes | Sprite da arma. |
| shield | `uint` | 4 bytes | Sprite do escudo. |
| accessory | `ushort` | 2 bytes | Sprite da cabeça inferior. |
| moveStartTime | `uint` | 4 bytes | Tick do servidor quando o pacote é enviado: a caminhada prossegue a partir da célula de origem neste momento. |
| accessory2 | `ushort` | 2 bytes | Sprite da cabeça superior. |
| accessory3 | `ushort` | 2 bytes | Sprite da cabeça do meio. |
| headpalette | `short` | 2 bytes | Cor do cabelo. |
| bodypalette | `short` | 2 bytes | Cor do corpo (roupa). |
| headDir | `short` | 2 bytes | Direção da cabeça: `0` reta, `1` direita, `2` esquerda. |
| robe | `ushort` | 2 bytes | Sprite da vestimenta (garment). |
| GUID | `uint` | 4 bytes | ID da guild. |
| GEmblemVer | `short` | 2 bytes | Versão do emblema da guild. |
| honor | `short` | 2 bytes | Honra. |
| virtue | `int` | 4 bytes | Virtude. |
| isPKModeON | `byte` | 1 byte | Flag do modo PK. |
| sex | `byte` | 1 byte | Sexo (`0` feminino, `1` masculino). |
| MoveData | `UninarokMoveData` | 6 bytes | Tile de origem (a célula do servidor quando o pacote é enviado) e de destino. [`UninarokMoveData`](../../../../../data/UninarokMoveData.md). |
| xSize | `byte` | 1 byte | Dica de largura de colisão. |
| ySize | `byte` | 1 byte | Dica de altura de colisão. |
| clevel | `short` | 2 bytes | Nível base. |
| font | `short` | 2 bytes | Fonte do chat. |
| maxHP | `int` | 4 bytes | HP máximo; `-1` quando não é exibido. |
| HP | `int` | 4 bytes | HP atual; `-1` quando não é exibido. |
| isBoss | `byte` | 1 byte | Flag de boss. |
| body | `ushort` | 2 bytes | Estilo do corpo. |
| name | string ASCII fixa | 24 bytes | Nome da unidade. |

**Tipos de unidade** (`objecttype`: `enum clif_unittype`, `src/map/clif.h`; `clif_bl_type`, verificado em 2026-11-22):

| Valor | Tipo |
|---:|---|
| 0 | jogador (`GID` diferente de 0); com `GID` 0, um monstro, pet ou homunculus que tem aparência de classe de jogador |
| 1 | NPC (jogadores disfarçados) |
| 2 | item |
| 3 | unidade de skill |
| 4 | desconhecido (chat) |
| 5 | monstro |
| 6 | NPC de evento (todo NPC nesta versão) |
| 7 | pet |
| 8 | homunculus |
| 9 | mercenário |
| 10 | elemental |

**Estado:** este pacote e `UNIT_NEW_ENTRY` não carregam estado (a unidade está em pé); apenas `UNIT_STAND_ENTRY` carrega.

**Arma e escudo** são o view id do item quando ele tem um, senão o id do item (veja [`UNIT_LOOK_CHANGE`](UNIT_LOOK_CHANGE.md)).

**Leitura:** `PacketLength` é lido pela camada de framing; o payload é o layout fixo acima (108 bytes). `name` é uma string de 24 bytes preenchida com NUL (`FixedString32Bytes`).
