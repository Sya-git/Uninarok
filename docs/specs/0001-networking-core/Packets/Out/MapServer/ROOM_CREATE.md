# ROOM_CREATE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_CREATE_CHATROOM` |
| **ID do pacote** | `0x00D5` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pCreateChatRoom` em `packets.h`, offsets lidos em `src/map/clif.cpp`, layout igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | pacote frio: guarda os textos |

**Uso no Hercules:** Tratado por `clif_parse_CreateChatRoom`; a resposta é `ROOM_CREATE_ACK`.

**Descrição:** Cria uma sala (SPEC-0022 FR-23).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00D5`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total incluindo o cabeçalho. |
| Limit | `ushort` | 2 bytes | Limite de ocupantes. |
| Type | `byte` | 1 byte | 0 privada, 1 pública. |
| Password | texto | 8 bytes | Windows-1252; com 8 caracteres não há NUL. |
| Title | texto | até o fim | Windows-1252, sem NUL, até 36 bytes (vazio é ignorado pelo servidor). |
