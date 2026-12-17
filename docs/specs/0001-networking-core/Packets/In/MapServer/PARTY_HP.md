# PARTY_HP

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_HP_TO_GROUPM` |
| **ID do pacote** | `0x080E` |
| **Tamanho declarado** | 14 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_party_hp` (verificado em 2026-12-16, SPEC-0031 T1.4). Captura: não |
| **Aloca** | não aloca |

**Uso no Hercules:** Enviado por `clif_party_hp` aos membros ao alcance quando o HP muda, e por `clif_hpmeter_single`.

**Descrição:** HP de um membro do grupo (SPEC-0031 FR-4).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x080E`. |
| AccountId | `uint` | 4 bytes | AID do membro. |
| Hp | `int` | 4 bytes | HP atual. |
| MaxHp | `int` | 4 bytes | HP máximo. |

**Leitura:** todos os campos; termina com `Remaining == 0`.
