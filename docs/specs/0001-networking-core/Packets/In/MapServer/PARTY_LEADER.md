# PARTY_LEADER

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `partyleaderchangedType` |
| **ID do pacote** | `0x07FC` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` `packet_party_leader_changed` e `clif.cpp` `clif_PartyLeaderChanged` (verificado em 2026-12-16, SPEC-0031 T1.4). Captura: não |
| **Aloca** | não aloca |

**Uso no Hercules:** Enviado por `clif_PartyLeaderChanged` ao grupo quando a liderança muda.

**Descrição:** Troca de líder do grupo (SPEC-0031 FR-6).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x07FC`. |
| PreviousAccountId | `uint` | 4 bytes | AID do líder anterior. |
| NewAccountId | `uint` | 4 bytes | AID do novo líder. |

**Leitura:** todos os campos; termina com `Remaining == 0`.
