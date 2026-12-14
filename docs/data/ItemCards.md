# ItemCards

- **Kind:** Struct compartilhado (`readonly struct`)
- **Status:** implemented
- **Namespace:** `Uninarok.Networking.Data`
- **Source of the values:** Hercules `struct EQUIPSLOTINFO` (`src/map/packets_struct.h`), `uint32 card[4]`, 16 bytes, little-endian.
- **Description:** Os quatro slots de carta de um item (SPEC-0026 FR-9). Sem alocação.
- **Usado por:** [`INVENTORY_LIST_NORMAL`](../specs/0001-networking-core/Packets/In/MapServer/INVENTORY_LIST_NORMAL.md), [`INVENTORY_LIST_EQUIP`](../specs/0001-networking-core/Packets/In/MapServer/INVENTORY_LIST_EQUIP.md), [`ITEM_PICKUP_ACK`](../specs/0001-networking-core/Packets/In/MapServer/ITEM_PICKUP_ACK.md).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| Card0 a Card3 | `uint` | 4 bytes cada | ID (view ID) da carta no slot; `0` sem carta. Também pelo indexador `[0..3]`. |

## Notes

- `Special`: os 16 bits baixos de `Card0` são `0x00FF` (forjado), `0x00FE` (criado) ou `0xFF00` (pet). Os slots guardam então outros dados, não cartas.
- Ovo de pet: o servidor (`clif_addcards`) não envia o marcador. Chegam `Card0 = 0`, `Card1 = 0`, `Card2` = intimidade / 2 e `Card3` = 1 se o pet foi renomeado; `Special` é falso e `Card2`/`Card3` não são cartas.
