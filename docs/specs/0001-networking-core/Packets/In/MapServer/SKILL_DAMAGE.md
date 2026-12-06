# SKILL_DAMAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_SKILL` |
| **ID do pacote** | `0x01DE` |
| **Tamanho declarado** | 33 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `packets_struct.h` (`PACKET_ZC_NOTIFY_SKILL`, PACKETVER >= 3) e `clif_skill_damage` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_skill_damage` para a área, um por alvo atingido. O tipo `6` (skill) vem como `8` (multi-hit). `0x0115` (`ZC_NOTIFY_SKILL_POSITION`) existe no Hercules mas nunca é enviado.

**Descrição:** Dano de skill numa unidade (SPEC-0015 FR-8).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01DE`. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| SourceId | `uint` | 4 bytes | ID da origem. |
| TargetId | `uint` | 4 bytes | ID do alvo. |
| Tick | `uint` | 4 bytes | Tick do servidor no início. |
| AttackMt | `int` | 4 bytes | Tempo de movimento da origem em ms. |
| AttackedMt | `int` | 4 bytes | Tempo de movimento do alvo em ms. |
| Damage | `int` | 4 bytes | Dano total. |
| Level | `short` | 2 bytes | Nível da skill. |
| Count | `short` | 2 bytes | Número de golpes. |
| Action | `byte` | 1 byte | `enum battle_dmg_type` (`int8` no Hercules). |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
