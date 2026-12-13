# NPC_CLICK

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_CONTACTNPC` |
| **ID do pacote** | `0x0090` |
| **Tamanho declarado** | 7 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pNpcClicked` registrado para este ID em `packets.h`; layout conferido com o plano §4.1 da SPEC-0028 (verificado em 2026-12-13, SPEC-0028 T1.7) |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_NpcClicked` (offset 2).

**Descrição:** Inicia um diálogo com um NPC (SPEC-0028, FR-1).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0090`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |
| Type | `byte` | 1 byte | Tipo de clique (`1` conversar). |
