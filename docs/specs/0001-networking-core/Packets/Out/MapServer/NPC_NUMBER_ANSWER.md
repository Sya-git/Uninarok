# NPC_NUMBER_ANSWER

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_INPUT_EDITDLG` |
| **ID do pacote** | `0x0143` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pNpcAmountInput` registrado para este ID em `packets.h`; layout lido em `src/map/clif.cpp` (verificado em 2026-12-13, SPEC-0028 T1.8). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_NpcAmountInput` (offsets 2 e 6). Um valor fora do intervalo pedido pelo script é limitado ao mínimo ou ao máximo antes de o script continuar.

**Descrição:** Resposta ao pedido de número de um NPC (SPEC-0028, FR-6).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0143`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |
| Value | `int` | 4 bytes | Número informado. |
