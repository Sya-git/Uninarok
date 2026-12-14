# EQUIP_ITEM

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_WEAR_EQUIP` |
| **ID do pacote** | `0x0998` |
| **Tamanho declarado** | 8 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` `packet_equip_item` (verificado em 2026-12-13, SPEC-0026 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_EquipItem`; responde com `0x0999`.

**Descrição:** Pede para vestir um item.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0998`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
| Location | `uint` | 4 bytes | Máscara de onde vestir. |
