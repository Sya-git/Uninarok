# UNIT_LOOK_CHANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SPRITE_CHANGE2` (struct `PACKET_ZC_SPRITE_CHANGE`) |
| **ID do pacote** | `0x01D7` |
| **Tamanho declarado** | 15 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_sendlook`, `clif_changelook`; `packets_struct.h` (verificado em 2026-11-22, SPEC-0010 T0.2). Captura: sim (`Map-20261117-124252.bin`: arma 1201) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_changelook` / `clif_refreshlook` quando uma parte da aparência de uma unidade muda, e após a entrada para o próprio personagem. NPCs são reenviados (`npc_refresh`: vanish e spawn) no lugar.

**Descrição:** Uma parte da aparência de uma unidade mudou.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01D7`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade. |
| Type | `byte` | 1 byte | O que mudou, veja abaixo. |
| Value | `uint` | 4 bytes | Novo valor. |
| Value2 | `uint` | 4 bytes | Escudo para o tipo `2`, senão `0`. |

**Tipos** (`enum look`, `src/map/map.h`):

| Tipo | Nome | Valor |
|---:|---|---|
| 0 | base | id do job |
| 1 | hair | estilo de cabelo |
| 2 | weapon | `Value` arma, `Value2` escudo (uma troca de escudo é enviada como este tipo) |
| 3 | head bottom | view id |
| 4 | head top | view id |
| 5 | head mid | view id |
| 6 | hair colour | cor |
| 7 | cloth colour | cor |
| 8 | shield | nunca enviado (incorporado ao 2) |
| 9 | shoes | não exibido |
| 10 | body | uso desconhecido |
| 11 | floor | uso desconhecido |
| 12 | robe | view id |
| 13 | body2 | estilo de costume |

Arma e escudo são o view id do item quando ele tem um, senão o **id do item** (`clif_get_weapon_view`).

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`. Tipos desconhecidos são ignorados.
