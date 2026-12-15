# WHISPER

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_WHISPER` |
| **ID do pacote** | `0x09DE` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | warm (chat) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/packets_struct.h` e `clif_wis_message` (verificado em 2026-12-14, SPEC-0022 T1.5). Captura: não |
| **Aloca** | pacote frio: aloca seus textos |

**Uso no Hercules:** Enviado por `clif_wis_message` ao destinatário do sussurro e, com o nome do servidor, em avisos do próprio servidor.

**Descrição:** Sussurro recebido (SPEC-0022 FR-10).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x09DE`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total incluindo o cabeçalho. |
| CharId | `uint` | 4 bytes | ID do personagem de quem sussurra; 0 se não for um jogador conectado. |
| Name | texto | 24 bytes | Nome de quem sussurra, Windows-1252, terminado em NUL. |
| IsAdmin | `byte` | 1 byte | Diferente de 0 quando o remetente é do grupo 99. |
| Text | texto | n bytes | Mensagem em Windows-1252 terminada em NUL. |
