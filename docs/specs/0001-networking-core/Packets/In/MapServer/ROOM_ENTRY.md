# ROOM_ENTRY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ROOM_NEWENTRY` |
| **ID do pacote** | `0x00D7` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_dispchat`), igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | pacote frio: aloca o texto |

**Uso no Hercules:** Enviado por `clif_dispchat` à área, menos a quem está em sala; quem cria a sala não recebe o da própria.

**Descrição:** Placa de uma sala, nova ou atualizada (SPEC-0022 FR-24).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00D7`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total incluindo o cabeçalho. |
| OwnerId | `uint` | 4 bytes | ID do dono (jogador ou NPC). |
| ChatId | `uint` | 4 bytes | ID da sala. |
| Limit | `ushort` | 2 bytes | Limite de ocupantes. |
| Users | `ushort` | 2 bytes | Ocupação (no NPC, conta o próprio NPC). |
| Type | `byte` | 1 byte | 0 privada, 1 pública, 2 espera de NPC, 3 zona PK. |
| Title | texto | até o fim | Windows-1252, sem NUL; o cliente corta em 36 bytes. |
