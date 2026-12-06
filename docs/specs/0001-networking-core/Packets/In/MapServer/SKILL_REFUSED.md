# SKILL_REFUSED

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACK_TOUSESKILL` |
| **ID do pacote** | `0x0110` |
| **Tamanho declarado** | 14 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `packets_struct.h` (`PACKET_ZC_ACK_TOUSESKILL`, PACKETVER_MAIN_NUM >= 20181121) e `clif_skill_fail` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_skill_fail` ao próprio cliente; suprimível por `display_skill_fail`.

**Descrição:** O servidor recusa um uso de skill do próprio personagem (SPEC-0015 FR-9).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0110`. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| BType | `int` | 4 bytes | Valor extra (`NV_BASIC`). |
| ItemId | `int` | 4 bytes | Item que faltou, quando é a causa. |
| Flag | `byte` | 1 byte | `0` falha. |
| Cause | `byte` | 1 byte | `enum useskill_fail_cause`. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
