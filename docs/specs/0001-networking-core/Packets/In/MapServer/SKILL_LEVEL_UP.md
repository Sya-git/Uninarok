# SKILL_LEVEL_UP

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SKILLINFO_UPDATE` |
| **ID do pacote** | `0x010E` |
| **Tamanho declarado** | 11 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `clif_skillup` (`clif.cpp`, montado à mão) (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_skillup` em resposta a `UPGRADE_SKILL` (`0x0112`) aceito por `pc_skillup`, seguido de `SKILL_LIST`.

**Descrição:** O novo nível de uma skill do próprio personagem (SPEC-0015 FR-3).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x010E`. |
| Id | `ushort` | 2 bytes | ID da skill. |
| Level | `ushort` | 2 bytes | Novo nível. |
| Sp | `ushort` | 2 bytes | Custo de SP. |
| Range | `ushort` | 2 bytes | Alcance em células. |
| UpFlag | `byte` | 1 byte | `1` se ainda pode subir. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
