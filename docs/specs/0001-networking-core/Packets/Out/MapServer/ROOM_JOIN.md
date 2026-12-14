# ROOM_JOIN

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_ENTER_ROOM` |
| **ID do pacote** | `0x00D9` |
| **Tamanho declarado** | 14 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pChatAddMember` em `packets.h`, offsets lidos em `src/map/clif.cpp`, layout igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | pacote frio: guarda a senha |

**Uso no Hercules:** Tratado por `clif_parse_ChatAddMember`. O servidor compara 9 bytes da senha (`strncmp`), então uma senha de 8 caracteres depende do byte seguinte no buffer de recepção.

**Descrição:** Pede para entrar (SPEC-0022 FR-25).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00D9`. |
| ChatId | `uint` | 4 bytes | ID da sala. |
| Password | texto | 8 bytes | Windows-1252; zeros em sala pública. |
