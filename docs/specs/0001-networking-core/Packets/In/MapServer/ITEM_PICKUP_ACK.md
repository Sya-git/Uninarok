# ITEM_PICKUP_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ITEM_PICKUP_ACK` |
| **ID do pacote** | `0x0B41` |
| **Tamanho declarado** | 70 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Servidor real 2026-11-22 (Hercules compilado para 20220406): enviado e recebido no servidor local, decodificado sem sobra (SPEC-0010 T8.5). Captura: não; layout de `packets_struct.h` (`PACKET_ZC_ITEM_PICKUP_ACK`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_additem` (também quando um item é adicionado ao inventário por outros meios).

**Descrição:** Resultado de pegar um item: o item como passa a aparecer no inventário (ou um `result` de falha).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| Index | `ushort` | 2 bytes | Índice do inventário, deslocado em 2 (o cliente conta a partir de 2). |
| count | `ushort` | 2 bytes | Quantidade adicionada. |
| nameid | `uint` | 4 bytes | ID do item (view ID). |
| IsIdentified | `byte` | 1 byte | `1` se identificado. |
| IsDamaged | `byte` | 1 byte | `1` se quebrado. |
| slot | `uint[4]` | 16 bytes | Slots de cartas (IDs de item). |
| location | `uint` | 4 bytes | Máscara de bits do local de equipamento. |
| type | `byte` | 1 byte | Tipo do item. |
| result | `byte` | 1 byte | `0` sucesso; qualquer outro valor é uma falha (veja abaixo). |
| HireExpireDate | `int` | 4 bytes | Expiração (tempo unix), `0` se não houver. |
| bindOnEquipType | `ushort` | 2 bytes | Tipo de vínculo ao equipar. |
| option_data | `ItemOption[5]` | 25 bytes | 5 opções, cada uma com `short index`, `short value`, `byte param` (5 bytes). |
| favorite | `byte` | 1 byte | `1` se marcado como favorito. |
| look | `ushort` | 2 bytes | ID do sprite de aparência / visualização. |
| refiningLevel | `byte` | 1 byte | Nível de refino. |
| grade | `byte` | 1 byte | Grade do item. |

**Resultados** (`clif_additem`, verificado em 2026-11-22, SPEC-0011 T0.1): em caso de falha, todo campo é 0 exceto `Index` (2) e `result`. `6`: recusado antes de o item ser entregue (`clif_parse_TakeItem`: morto, item sumiu ou está em outro mapa, estados de hiding e semelhantes, não pode agir, longe demais, sem permissão, loot reservado a outra pessoa). Vindo de `pc_additem` (via `party_share_loot`): `1` item ou quantidade inválidos, `2` excesso de peso, `4` sem slot livre no inventário, `5` quantidade máxima, `7` limite de pilha ou item vinculado.

**Leitura:** todos os campos são fixos; `ItemOption` é um registro de 5 bytes. Sem alocação se lido para uma struct fixa. São lidos `Index`, `count`, `nameid`, `IsIdentified`, `type`, `result` e `refiningLevel` (`Refine`, offset 66 do payload, sem o ID do pacote; SPEC-0021 FR-13) e, para o inventário (SPEC-0026), `IsDamaged` (offset 9), `slot` ([`ItemCards`](../../../../../data/ItemCards.md), offset 10), `location` (offset 26) e `favorite` (offset 63); os demais são pulados.
