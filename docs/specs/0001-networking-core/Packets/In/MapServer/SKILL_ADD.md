# SKILL_ADD

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ADD_SKILL` |
| **ID do pacote** | `0x0111` |
| **Tamanho declarado** | 39 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `packets_struct.h` (`PACKET_ZC_ADD_SKILL`, `SKILLDATA` com `name`) e `clif_addskill` (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | pacote frio: aloca o nome |

**Uso no Hercules:** Enviado por `clif_addskill` (skill nova, por item ou script) e para as skills que não couberam em `SKILL_LIST`.

**Descrição:** Uma skill entra na árvore do próprio personagem (SPEC-0015 FR-1).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0111`. |
| Id | `ushort` | 2 bytes | ID da skill. |
| Inf | `int` | 4 bytes | Bits de alvo: `0x01` ataque, `0x02` chão, `0x04` si mesmo, `0x10` suporte, `0x20` trap; `0` passiva. |
| Level | `ushort` | 2 bytes | Nível atual. |
| Sp | `ushort` | 2 bytes | Custo de SP no nível atual. |
| Range | `ushort` | 2 bytes | Alcance em células (`range2`). |
| Name | `byte[24]` | 24 bytes | Nome interno (`SM_BASH`), Windows-1252 terminado em NUL. |
| UpFlag | `byte` | 1 byte | `1` se o nível ainda pode subir. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
