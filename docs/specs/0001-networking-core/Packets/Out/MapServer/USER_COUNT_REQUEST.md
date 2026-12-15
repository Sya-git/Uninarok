# USER_COUNT_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_USER_COUNT` |
| **ID do pacote** | `0x00C1` |
| **Tamanho declarado** | 2 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pHowManyConnections` em `packets.h` (verificado em 2026-12-14, SPEC-0022 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_HowManyConnections`, que responde `USER_COUNT`.

**Descrição:** Pede o número de jogadores online, `/who` e `/w` (SPEC-0022 FR-18).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00C1`. |
