# SKILL_REMOVE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SKILLINFO_DELETE` |
| **ID do pacote** | `0x0441` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `clif_deleteskill` (`clif.cpp`, montado à mão) (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_deleteskill`, seguido de `SKILL_LIST`.

**Descrição:** Uma skill sai da árvore do próprio personagem (SPEC-0015 FR-1).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0441`. |
| Id | `ushort` | 2 bytes | ID da skill. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
