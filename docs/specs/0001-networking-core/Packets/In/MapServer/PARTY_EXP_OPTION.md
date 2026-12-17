# PARTY_EXP_OPTION

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_GROUPINFO_CHANGE` |
| **ID do pacote** | `0x0101` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_party_option` (escrito direto no buffer, sem struct) (verificado em 2026-12-16, SPEC-0031 T1.4). Captura: não |
| **Aloca** | não aloca |

**Uso no Hercules:** Enviado por `clif_party_option` quando o servidor só informa a divisão de EXP, sem as regras de item.

**Descrição:** Divisão de EXP do grupo (SPEC-0031 FR-7).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0101`. |
| Exp | `uint` | 4 bytes | `0` cada um, `1` igual, `2` mudança recusada. |

**Leitura:** todos os campos; termina com `Remaining == 0`.
