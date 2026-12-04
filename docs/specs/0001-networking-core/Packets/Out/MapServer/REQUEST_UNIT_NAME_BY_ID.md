# REQUEST_UNIT_NAME_BY_ID

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQNAME_BYGID` |
| **ID do pacote** | `0x0369` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | documented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pSolveCharName` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_SolveCharName`. Resposta: `ZC_ACK_REQNAME_BYGID`.

**Descrição:** Pergunta o nome de um personagem pelo ID do personagem (não o ID do objeto).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0369`. |
| CharId | `uint` | 4 bytes | ID do personagem cujo nome se quer. |
