# EMOTION

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_EMOTION` |
| **ID do pacote** | `0x00C0` |
| **Tamanho declarado** | 7 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (verificado em 2026-12-14, SPEC-0022 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_emotion` à área da unidade (jogadores, monstros, NPCs, pets).

**Descrição:** Emote sobre uma unidade (SPEC-0022 FR-20).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00C0`. |
| UnitId | `uint` | 4 bytes | ID do objeto. |
| Type | `byte` | 1 byte | Tipo do emote (`emotion_type`). |
