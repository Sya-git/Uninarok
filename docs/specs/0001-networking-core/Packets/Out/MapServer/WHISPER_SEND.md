# WHISPER_SEND

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_WHISPER` |
| **ID do pacote** | `0x0096` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | warm (chat) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pWisMessage` (offsets 2, 4 e 28) em `packets.h` e `clif_process_whisper_message` (verificado em 2026-12-14, SPEC-0022 T1.5). Captura: não |
| **Aloca** | pacote frio: guarda seus textos |

**Uso no Hercules:** Tratado por `clif_parse_WisMessage`; um texto com 13 espaços seguidos ou quebra de linha é descartado em silêncio. A resposta é `WHISPER_ACK`.

**Descrição:** Sussurro a um nome (SPEC-0022 FR-10).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0096`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total incluindo o cabeçalho. |
| Name | texto | 24 bytes | Nome do destinatário, cortado em 23 bytes, completado com zeros. |
| Message | texto | n bytes | Mensagem terminada em NUL. |

**Serialização:** `WireSize = 4 + 24 + bytes + 1`. Os textos são escritos em Windows-1252 por `WireText.WriteString`; a mensagem é cortada em 254 caracteres.
