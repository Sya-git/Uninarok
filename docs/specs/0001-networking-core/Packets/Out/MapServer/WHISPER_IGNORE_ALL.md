# WHISPER_IGNORE_ALL

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_SETTING_WHISPER_STATE` |
| **ID do pacote** | `0x00D0` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pPMIgnoreAll` (offset 2) em `packets.h` (verificado em 2026-12-14, SPEC-0022 T1.5). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_PMIgnoreAll`; a resposta é `WHISPER_IGNORE_ALL_ACK`.

**Descrição:** Bloqueia ou libera os sussurros de todos (SPEC-0022 FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00D0`. |
| Type | `byte` | 1 byte | 0 bloquear todos (`/exall`), 1 liberar todos (`/inall`). |
