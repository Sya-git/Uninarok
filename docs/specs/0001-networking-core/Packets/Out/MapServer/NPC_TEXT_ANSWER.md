# NPC_TEXT_ANSWER

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_INPUT_EDITDLGSTR` |
| **ID do pacote** | `0x01D5` |
| **Tamanho declarado** | Variável (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pNpcStringInput` registrado para este ID em `packets.h`; layout lido em `src/map/clif.cpp` (verificado em 2026-12-13, SPEC-0028 T1.8). Captura: não |
| **Aloca** | pacote frio: guarda seu texto |

**Uso no Hercules:** Tratado por `clif_parse_NpcStringInput` (offsets 2, 4 e 8). Copia no máximo 70 bytes de texto (`CHATBOX_SIZE` é 71, com o NUL); um pacote com menos de 9 bytes é ignorado.

**Descrição:** Resposta ao pedido de texto de um NPC (SPEC-0028, FR-6).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01D5`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total, incluindo o cabeçalho. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |
| Text | texto | n bytes | Windows-1252, até 70 bytes mais o NUL; o excesso é cortado e um caractere fora da tabela vira `?`. |

**Serialização:** pacote variável; `WireSize = 8 + bytes do texto + 1`.
