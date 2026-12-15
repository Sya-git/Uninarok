# ROOM_JOINED

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ENTER_ROOM` |
| **ID do pacote** | `0x00DB` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_joinchatok`), igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | pacote frio: aloca o array e os nomes |

**Uso no Hercules:** Enviado por `clif_joinchatok` a quem entrou.

**Descrição:** Entrada aceita, com a lista de membros (SPEC-0022 FR-25, FR-26).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00DB`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total incluindo o cabeçalho. |
| ChatId | `uint` | 4 bytes | ID da sala. |
| Members[].Role | `uint` | 4 bytes | 0 dono, 1 membro. |
| Members[].Name | texto | 24 bytes | Windows-1252. O que sobra depois do ID da sala deve ser múltiplo de 28. |
