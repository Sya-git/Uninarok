# SKILL_UNIT_ENTRY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_skill_entry` |
| **ID do pacote** | `0x09CA` |
| **Tamanho declarado** | Variable (`Size = -1`); o Hercules 20220406 sempre envia 23 bytes |
| **Status** | documented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; layout de `packets_struct.h` (`packet_skill_entry`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_skill_setunit`.

**Descrição:** Uma unidade de skill no chão (armadilha, skill de área) aparece.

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
