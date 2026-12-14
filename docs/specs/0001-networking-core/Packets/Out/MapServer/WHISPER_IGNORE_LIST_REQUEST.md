# WHISPER_IGNORE_LIST_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_WHISPER_LIST` |
| **ID do pacote** | `0x00D3` |
| **Tamanho declarado** | 2 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pPMIgnoreList` em `packets.h` (verificado em 2026-12-14, SPEC-0022 T1.5). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_PMIgnoreList`; a resposta é `WHISPER_IGNORE_LIST`.

**Descrição:** Pede os nomes bloqueados (SPEC-0022 FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00D3`. |
