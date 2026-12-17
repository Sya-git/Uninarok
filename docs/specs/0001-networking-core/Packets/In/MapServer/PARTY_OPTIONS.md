# PARTY_OPTIONS

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_REQ_GROUPINFO_CHANGE_V2` |
| **ID do pacote** | `0x07D8` |
| **Tamanho declarado** | 8 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_party_option` (escrito direto no buffer, sem struct) (verificado em 2026-12-16, SPEC-0031 T1.4). Captura: não |
| **Aloca** | não aloca |

**Uso no Hercules:** Enviado por `clif_party_option` quando as opções mudam ou o personagem recebe o estado do grupo.

**Descrição:** Divisão de EXP e regras de item do grupo (SPEC-0031 FR-7).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x07D8`. |
| Exp | `uint` | 4 bytes | `0` cada um, `1` igual, `2` mudança recusada. |
| SharePickup | `byte` | 1 byte | `1`: coleta de itens do grupo. |
| ShareLoot | `byte` | 1 byte | `1`: divisão de itens compartilhada. |

**Leitura:** todos os campos; termina com `Remaining == 0`.
