# ROOM_KICK

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_EXPEL_MEMBER` |
| **ID do pacote** | `0x00E2` |
| **Tamanho declarado** | 26 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pKickFromChat` em `packets.h`, offsets lidos em `src/map/clif.cpp`, layout igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | pacote frio: guarda o nome |

**Uso no Hercules:** Tratado por `clif_parse_KickFromChat`; o expulso não volta à sala.

**Descrição:** Expulsa um membro (SPEC-0022 FR-27).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00E2`. |
| Name | texto | 24 bytes | Nome em Windows-1252, cortado em 23 bytes. |
