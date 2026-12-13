# ONECLICK_IDENTIFY

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_ONECLICK_ITEMIDENTIFY` |
| **ID do pacote** | `0x0A35` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif_parse_OneClick_ItemIdentify` (verificado em 2026-12-13, SPEC-0026 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_OneClick_ItemIdentify`; gasta uma lupa e responde com `0x0179`. Sem lupa, não responde.

**Descrição:** Identifica um item sem abrir a lista.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0A35`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
