# PARTY_MEMBER_DEAD

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_GROUP_ISALIVE` |
| **ID do pacote** | `0x0AB2` |
| **Tamanho declarado** | 7 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_party_dead_notification` (verificado em 2026-12-16, SPEC-0031 T9.2). Captura: não |
| **Aloca** | não aloca |

**Uso no Hercules:** Enviado por `clif_party_dead_notification` aos demais membros do grupo (não ao próprio) na morte e no revive.

**Descrição:** Um membro do grupo morreu ou reviveu (SPEC-0031 FR-19).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0AB2`. |
| AccountId | `uint` | 4 bytes | AID do membro. |
| Dead | `byte` | 1 byte | 1 morto, 0 vivo. |

**Leitura:** todos os campos; termina com `Remaining == 0`.
