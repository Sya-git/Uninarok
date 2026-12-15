# ROOM_CREATE_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACK_CREATE_CHATROOM` |
| **ID do pacote** | `0x00D6` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_createchat`), igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_createchat`.

**Descrição:** Resposta à criação de sala (SPEC-0022 FR-23).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00D6`. |
| Result | `byte` | 1 byte | 0 criada, 1 limite de salas, 2 nome repetido. |
