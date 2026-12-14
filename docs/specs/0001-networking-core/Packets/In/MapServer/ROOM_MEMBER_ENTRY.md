# ROOM_MEMBER_ENTRY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_MEMBER_NEWENTRY` |
| **ID do pacote** | `0x00DC` |
| **Tamanho declarado** | 28 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_addchat`), igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | pacote frio: aloca o texto |

**Uso no Hercules:** Enviado por `clif_addchat` aos membros que já estavam.

**Descrição:** Alguém entrou (SPEC-0022 FR-26).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00DC`. |
| Users | `ushort` | 2 bytes | Ocupação depois da entrada. |
| Name | texto | 24 bytes | Windows-1252. |
