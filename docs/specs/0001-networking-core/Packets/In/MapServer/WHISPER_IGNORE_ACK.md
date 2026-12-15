# WHISPER_IGNORE_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SETTING_WHISPER_PC` |
| **ID do pacote** | `0x00D1` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_wisexin`) (verificado em 2026-12-14, SPEC-0022 T1.5). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_wisexin` ao próprio jogador.

**Descrição:** Resposta a `WHISPER_IGNORE` (SPEC-0022 FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00D1`. |
| Type | `byte` | 1 byte | 0 bloquear (`/ex`), 1 liberar (`/in`). |
| Result | `byte` | 1 byte | 0 sucesso, 1 falha, 2 lista cheia. |
