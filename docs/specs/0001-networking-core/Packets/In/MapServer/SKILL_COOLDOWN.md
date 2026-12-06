# SKILL_COOLDOWN

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SKILL_POSTDELAY` |
| **ID do pacote** | `0x043D` |
| **Tamanho declarado** | 8 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `packets_struct.h` (`PACKET_ZC_SKILL_POSTDELAY`) e `clif_skill_cooldown` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_skill_cooldown` ao próprio cliente, só com `display_status_timers`.

**Descrição:** Recarga de uma skill do próprio personagem (SPEC-0015 FR-9).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x043D`. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| DelayMs | `uint` | 4 bytes | Recarga em ms. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
