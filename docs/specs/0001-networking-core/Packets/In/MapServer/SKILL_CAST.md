# SKILL_CAST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_USESKILL_ACK` |
| **ID do pacote** | `0x0B1A` |
| **Tamanho declarado** | 29 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `packets_struct.h` (`PACKET_ZC_USESKILL_ACK`, PACKETVER_MAIN_NUM >= 20181212) e `clif_useskill` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_useskill` para a área quando uma unidade começa a conjurar uma skill com tempo de cast.

**Descrição:** Uma unidade começa a conjurar uma skill num alvo ou numa célula (SPEC-0015 FR-5).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0B1A`. |
| SourceId | `uint` | 4 bytes | ID do conjurador. |
| TargetId | `uint` | 4 bytes | ID do alvo; `0` numa skill de chão. |
| X | `ushort` | 2 bytes | Célula X do alvo de chão. |
| Y | `ushort` | 2 bytes | Célula Y do alvo de chão. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| Element | `uint` | 4 bytes | Elemento da skill. |
| DelayMs | `uint` | 4 bytes | Duração do cast em ms. |
| Disposable | `byte` | 1 byte | Flag do Hercules. |
| AttackMt | `uint` | 4 bytes | Tempo de movimento do conjurador em ms. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
