# WHISPER_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACK_WHISPER02` |
| **ID do pacote** | `0x09DF` |
| **Tamanho declarado** | 7 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm (chat) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/packets_struct.h` (`packet_wis_end`) e `clif_wis_end` (verificado em 2026-12-14, SPEC-0022 T1.5). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_wis_end` a quem sussurrou; não há resposta quando o destino está em autotrade.

**Descrição:** Resultado de um `WHISPER_SEND` (SPEC-0022 FR-10). Não traz o nome do destinatário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x09DF`. |
| Result | `byte` | 1 byte | 0 enviado, 1 alvo desconectado, 2 o alvo ignora você, 3 o alvo ignora todos. |
| Id | `uint` | 4 bytes | ID de conta de quem enviou. |
