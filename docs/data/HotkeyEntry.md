# HotkeyEntry

- **Kind:** Struct compartilhado (`readonly struct`)
- **Status:** implemented
- **Namespace:** `Uninarok.Networking.Data`
- **Source of the values:** Hercules `struct hotkey_data` (`src/map/packets_struct.h`), 7 bytes, little-endian, sem padding.
- **Description:** Uma entrada de barra de atalhos (SPEC-0020 FR-6).
- **Usado por:** [`HOTKEY_LIST`](../specs/0001-networking-core/Packets/In/MapServer/HOTKEY_LIST.md), [`HOTKEY_CHANGE`](../specs/0001-networking-core/Packets/Out/MapServer/HOTKEY_CHANGE.md).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| Type | `byte` | 1 byte | 0 item (`TypeItem`), 1 skill (`TypeSkill`). No Hercules é `int8`. |
| Id | `uint` | 4 bytes | ID do item ou da skill. |
| Count | `short` | 2 bytes | Quantidade do item ou nível da skill. O cliente grava 0 em item: o total vem do inventário (SPEC-0026). |

## Notes

- `IsEmpty`: os três campos são zero (slot vazio).
- `IsSkill`: `Type == 1`. Um `Type` diferente de 0 e 1 é guardado como veio e tratado como "não skill".
