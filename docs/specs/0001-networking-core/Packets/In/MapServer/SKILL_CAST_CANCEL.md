# SKILL_CAST_CANCEL

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_DISPEL` |
| **ID do pacote** | `0x01B9` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `clif_skillcastcancel` (`clif.cpp`, montado à mão) (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_skillcastcancel` para a área quando um cast é interrompido (dano, stun, cancelamento).

**Descrição:** Uma unidade interrompe a conjuração (SPEC-0015 FR-6).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01B9`. |
| UnitId | `uint` | 4 bytes | ID da unidade. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
