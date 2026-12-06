# SKILL_UNIT_ENTRY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_skill_entry` |
| **ID do pacote** | `0x09CA` |
| **Tamanho declarado** | Variable (`Size = -1`); o Hercules 20220406 sempre envia 23 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). layout de `packets_struct.h` (`packet_skill_entry`) e `clif_getareachar_skillunit` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_getareachar_skillunit` (via `clif_skill_setunit` e ao entrar na área). `0x0120` (`SKILL_UNIT_REMOVE`) a remove. Graffiti usa `0x01C9`, fora de escopo.

**Descrição:** Uma unidade de skill no chão (armadilha, skill de área) aparece (SPEC-0015 FR-11).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| PacketLength | `ushort` | 2 bytes | Comprimento total do pacote incluindo este cabeçalho. |
| AID | `uint` | 4 bytes | ID do objeto da unidade de skill. |
| creatorAID | `uint` | 4 bytes | ID do criador. |
| xPos | `short` | 2 bytes | Tile X. |
| yPos | `short` | 2 bytes | Tile Y. |
| job | `int` | 4 bytes | ID do tipo da unidade de skill. |
| RadiusRange | `sbyte` | 1 byte | Raio em tiles. |
| isVisible | `byte` | 1 byte | `1` visível. |
| level | `byte` | 1 byte | Nível da skill. |

**Leitura:** o payload (sem ID e comprimento) tem 19 bytes. Outro comprimento gera `NetLog.Warn` com o nome do pacote (exceção à regra "sem logging no pacote", PLAN-0015 D20): com mais bytes decodifica os campos do começo e ignora o resto; com menos lança `PacketFormatException`. Pacote quente: não aloca no caminho normal.
