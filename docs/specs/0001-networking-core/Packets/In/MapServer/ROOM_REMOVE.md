# ROOM_REMOVE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_DESTROY_ROOM` |
| **ID do pacote** | `0x00D8` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_clearchat`), igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_clearchat` à área.

**Descrição:** A placa sumiu (SPEC-0022 FR-24).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00D8`. |
| ChatId | `uint` | 4 bytes | ID da sala. |
