# UNIT_STOP_MOVE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_STOPMOVE` |
| **ID do pacote** | `0x0088` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_fixpos`.

**Descrição:** Para uma unidade e a coloca no tile indicado (também usado para corrigir a posição, por exemplo após um movimento recusado).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0088`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade. |
| X | `ushort` | 2 bytes | Tile X para o qual encaixar. |
| Y | `ushort` | 2 bytes | Tile Y para o qual encaixar. |
