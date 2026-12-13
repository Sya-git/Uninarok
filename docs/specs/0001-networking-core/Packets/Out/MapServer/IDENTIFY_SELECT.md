# IDENTIFY_SELECT

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_ITEMIDENTIFY` |
| **ID do pacote** | `0x0178` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif_parse_ItemIdentify` (verificado em 2026-12-13, SPEC-0026 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_ItemIdentify`; só vale com a lista de identificação aberta.

**Descrição:** Escolhe o item a identificar na lista (`0x0177`), ou cancela.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0178`. |
| Index | `short` | 2 bytes | Slot do inventário mais 2; `-1` cancela. |
