# UPGRADE_SKILL

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_UPGRADE_SKILLLEVEL` |
| **ID do pacote** | `0x0112` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `clif_parse_SkillUp` (handler `clif->pSkillUp` em `packets.h`, offset 2) (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_SkillUp`, que chama `pc_skillup`: exige ponto de skill, skill na árvore e abaixo do máximo; responde `SKILL_LEVEL_UP` (`0x010E`) e reenvia `SKILL_LIST`. Sem resposta quando recusado.

**Descrição:** Sobe um nível de uma skill do próprio personagem. Só a janela dev de skills envia (SPEC-0015 FR-3).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0112`. |
| SkillId | `ushort` | 2 bytes | ID da skill. |

**Leitura:** escreve exatamente `WireSize` (4) bytes.
