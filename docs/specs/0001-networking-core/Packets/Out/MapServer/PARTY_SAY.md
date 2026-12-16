# PARTY_SAY

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQUEST_CHAT_PARTY` |
| **ID do pacote** | `0x0108` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pPartyMessage` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.6). Captura: não |
| **Aloca** | pacote frio: guarda o texto |

**Uso no Hercules:** Tratado por `clif_parse_PartyMessage` (offsets 2 e 4). Volta a todos os membros, inclusive quem falou, como [PARTY_MESSAGE](../../In/MapServer/PARTY_MESSAGE.md).

**Descrição:** Fala no canal do grupo; o texto vai como `nome : texto` (SPEC-0031 FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0108`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total incluindo o cabeçalho. |
| Message | texto | n bytes | `<nome> : <texto>` terminado em NUL; o servidor verifica se o prefixo é o nome do próprio personagem. |

**Escrita:** `WireSize = 4 + bytes + 1`. Texto em Windows-1252 (fora dele vira `?`), cortado em 254 bytes mais o NUL, como em [GLOBAL_CHAT](GLOBAL_CHAT.md).
