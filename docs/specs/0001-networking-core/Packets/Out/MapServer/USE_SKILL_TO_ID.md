# USE_SKILL_TO_ID

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_USE_SKILL` |
| **ID do pacote** | `0x0438` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16; golden bytes em SPEC-0015 T1.2, 2026-12-06). Captura: não; handler `clif->pUseSkillToId` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_UseSkillToId` (offsets 2, 4, 6).

**Descrição:** Lança uma skill em uma unidade.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0438`. |
| SkillLevel | `ushort` | 2 bytes | Nível da skill usado. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| TargetId | `uint` | 4 bytes | ID do objeto do alvo. |

**Escrita:** escreve exatamente `WireSize` (10) bytes. SPEC-0015 FR-2.
