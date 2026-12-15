# ROOM_JOIN_REFUSED

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_REFUSE_ENTER_ROOM` |
| **ID do pacote** | `0x00DA` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_joinchatfail`), igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_joinchatfail`.

**Descrição:** Entrada recusada (SPEC-0022 FR-25).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00DA`. |
| Result | `byte` | 1 byte | 0 cheia, 1 senha, 2 expulso, 4 zeny, 5 nível baixo, 6 nível alto, 7 classe. |
