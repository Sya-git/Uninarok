# SKILL_UNIT_REMOVE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SKILL_DISAPPEAR` |
| **ID do pacote** | `0x0120` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `clif_skill_delunit` e `clif_clearchar_skillunit` (`clif.cpp`, montado à mão) (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_skill_delunit` para a área e por `clif_clearchar_skillunit` a um cliente.

**Descrição:** Uma unidade de skill no chão some (SPEC-0015 FR-11).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0120`. |
| UnitId | `uint` | 4 bytes | ID da unidade de skill. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
