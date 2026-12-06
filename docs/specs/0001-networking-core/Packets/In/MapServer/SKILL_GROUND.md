# SKILL_GROUND

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_GROUNDSKILL` |
| **ID do pacote** | `0x0117` |
| **Tamanho declarado** | 18 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `packets_struct.h` (`PACKET_ZC_NOTIFY_GROUNDSKILL`) e `clif_skill_poseffect` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_skill_poseffect` para a área.

**Descrição:** Uma skill de chão é usada numa célula (SPEC-0015 FR-8, FR-10).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0117`. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| SourceId | `uint` | 4 bytes | ID da origem. |
| Level | `short` | 2 bytes | Nível. |
| X | `short` | 2 bytes | Célula X. |
| Y | `short` | 2 bytes | Célula Y. |
| Tick | `uint` | 4 bytes | Tick do servidor. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
