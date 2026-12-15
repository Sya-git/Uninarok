# GLOBAL_CHAT

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQUEST_CHAT` |
| **ID do pacote** | `0x00F3` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Servidor real 2026-11-22 (Hercules compilado para 20220406): enviado e recebido no servidor local (SPEC-0010 T8.6). Captura: não; handler `clif->pGlobalMessage` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | pacote frio: guarda seu texto |

**Uso no Hercules:** Tratado por `clif_parse_GlobalMessage` (offsets 2 e 4).

**Descrição:** Envia uma mensagem de chat público.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00F3`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total incluindo o cabeçalho. |
| Message | texto | n bytes | `<name> : <text>` terminado em NUL; o servidor verifica se o prefixo é o próprio nome do jogador. |

**Serialização:** pacote variável; `WireSize = 4 + bytes + 1`. O texto é escrito em Windows-1252 por `WireText.WriteString`; um caractere fora dele vira `?` e o texto é cortado em 254 caracteres (SPEC-0022 FR-3, FR-8). Um texto que começa com `@` ou `#` após o nome é um comando do servidor; um que o grupo da conta não possui é uma linha de chat como qualquer outra, devolvida como [OWN_MESSAGE](../../In/MapServer/OWN_MESSAGE.md).
