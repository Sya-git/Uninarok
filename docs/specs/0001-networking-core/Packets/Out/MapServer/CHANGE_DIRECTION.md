# CHANGE_DIRECTION

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_CHANGE_DIRECTION` |
| **ID do pacote** | `0x0361` |
| **Tamanho declarado** | 5 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pChangeDir` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_ChangeDir` (offsets 2 e 4).

**Descrição:** Vira o jogador no lugar.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0361`. |
| HeadDirection | `ushort` | 2 bytes | Direção da cabeça: `0` frente, `1` direita, `2` esquerda. |
| Direction | `byte` | 1 byte | Direção do corpo (0 a 7, veja `UninarokDirection`). |
