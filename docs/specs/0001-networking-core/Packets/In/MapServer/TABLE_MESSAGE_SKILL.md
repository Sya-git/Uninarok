# TABLE_MESSAGE_SKILL

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_MSG_SKILL` |
| **ID do pacote** | `0x07E6` |
| **Tamanho declarado** | 8 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_msgtable_skill` (verificado em 2026-12-14, SPEC-0022 T1.7). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_msgtable_skill`.

**Descrição:** Linha no chat no formato `[skill] mensagem`. Id fora da tabela aparece como `[msg N]` (SPEC-0022 FR-13).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x07E6`. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| MessageId | `int` | 4 bytes | Índice da linha na tabela de mensagens, base 0. |
