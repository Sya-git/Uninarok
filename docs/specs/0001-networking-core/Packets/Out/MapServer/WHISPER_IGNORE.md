# WHISPER_IGNORE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_SETTING_WHISPER_PC` |
| **ID do pacote** | `0x00CF` |
| **Tamanho declarado** | 27 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pPMIgnore` (offsets 2 e 26) em `packets.h` (verificado em 2026-12-14, SPEC-0022 T1.5). Captura: não |
| **Aloca** | pacote frio: guarda o nome |

**Uso no Hercules:** Tratado por `clif_parse_PMIgnore`; a resposta é `WHISPER_IGNORE_ACK`. A lista vale só enquanto o jogador está no servidor.

**Descrição:** Bloqueia ou libera os sussurros de um nome (SPEC-0022 FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00CF`. |
| Name | texto | 24 bytes | Nome em Windows-1252, cortado em 23 bytes. |
| Type | `byte` | 1 byte | 0 bloquear (`/ex`), 1 liberar (`/in`). |
