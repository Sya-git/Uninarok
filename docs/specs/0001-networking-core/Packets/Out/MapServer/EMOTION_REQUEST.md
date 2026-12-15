# EMOTION_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_EMOTION` |
| **ID do pacote** | `0x00BF` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pEmotion` (offset 2) em `packets.h` (verificado em 2026-12-14, SPEC-0022 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_Emotion`: exige a habilidade básica nível 2, aceita no máximo um por segundo e recusa o emote de silêncio; a recusa volta como recusa da skill 1 (plano 0022, H4). Se aceito, o servidor envia `EMOTION` à área.

**Descrição:** Pede um emote sobre o próprio personagem (SPEC-0022 FR-20).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00BF`. |
| Type | `byte` | 1 byte | Tipo do emote (`emotion_type`). |
