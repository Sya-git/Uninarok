# NPC_CLOSE_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_CLOSE_DIALOG` |
| **ID do pacote** | `0x0146` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pNpcCloseClicked` registrado para este ID em `packets.h`; layout lido em `src/map/clif.cpp` (verificado em 2026-12-13, SPEC-0028 T1.8). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_NpcCloseClicked` (offset 2), que encerra o diálogo e o script. É ignorado se o personagem não está em um script.

**Descrição:** Botão Fechar do diálogo de um NPC (SPEC-0028, FR-4).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0146`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |
