# USE_SKILL_TO_POS

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_USE_SKILL_TOGROUND` |
| **ID do pacote** | `0x0366` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | documented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pUseSkillToPos` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_UseSkillToPos` (offsets 2, 4, 6, 8).

**Descrição:** Lança uma skill com alvo no chão.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0366`. |
| SkillLevel | `ushort` | 2 bytes | Nível da skill. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| X | `ushort` | 2 bytes | Tile X de destino. |
| Y | `ushort` | 2 bytes | Tile Y de destino. |
