# SKILL_NO_DAMAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_USE_SKILL` |
| **ID do pacote** | `0x09CB` |
| **Tamanho declarado** | 17 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `packets_struct.h` (`PACKET_ZC_USE_SKILL`, PACKETVER_MAIN_NUM >= 20130731) e `clif_skill_nodamage` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_skill_nodamage` para a área.

**Descrição:** Uma skill sem dano (suporte, cura, buff) atinge uma unidade (SPEC-0015 FR-8).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x09CB`. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| Level | `int` | 4 bytes | Nível; a quantidade curada em `AL_HEAL`, `AB_HIGHNESSHEAL`, `SU_TUNABELLY` e `HLIF_HEAL`. |
| TargetId | `uint` | 4 bytes | ID do alvo. |
| SourceId | `uint` | 4 bytes | ID da origem. |
| Result | `byte` | 1 byte | `1` sucesso (`int8` no Hercules). |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
