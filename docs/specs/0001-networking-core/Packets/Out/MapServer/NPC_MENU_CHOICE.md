# NPC_MENU_CHOICE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_CHOOSE_MENU` |
| **ID do pacote** | `0x00B8` |
| **Tamanho declarado** | 7 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pNpcSelectMenu` registrado para este ID em `packets.h`; layout lido em `src/map/clif.cpp` (verificado em 2026-12-13, SPEC-0028 T1.7). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_NpcSelectMenu` (offsets 2 e 6). Escolha 0, ou maior que o número de opções do menu e diferente de 255 (`MAX_MENU_OPTIONS`), faz o servidor expulsar o jogador.

**Descrição:** Responde ao menu de um NPC (SPEC-0028, FR-5).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00B8`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |
| Choice | `byte` | 1 byte | Opção escolhida, de 1 a 254; `255` cancela. |
