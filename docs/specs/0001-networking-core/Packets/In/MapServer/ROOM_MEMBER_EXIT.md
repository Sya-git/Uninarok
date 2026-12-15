# ROOM_MEMBER_EXIT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_MEMBER_EXIT` |
| **ID do pacote** | `0x00DD` |
| **Tamanho declarado** | 29 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_leavechat`), igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | pacote frio: aloca o texto |

**Uso no Hercules:** Enviado por `clif_leavechat` a todos da sala, incluindo quem sai.

**Descrição:** Saída ou expulsão (SPEC-0022 FR-26, FR-27).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00DD`. |
| Users | `ushort` | 2 bytes | Ocupação depois da saída. |
| Name | texto | 24 bytes | Windows-1252. |
| Kicked | `byte` | 1 byte | 1 se foi expulso. |
