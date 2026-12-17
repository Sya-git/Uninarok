# PARTY_MEMBER_JOB_LEVEL

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_MEMBERINFO_TO_GROUPM` |
| **ID do pacote** | `0x0ABD` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_party_job_and_level` (verificado em 2026-12-16, SPEC-0031 T9.2). Captura: não |
| **Aloca** | não aloca |

**Uso no Hercules:** Enviado por `clif_party_job_and_level` ao grupo quando a classe de um membro muda.

**Descrição:** Classe e nível de um membro do grupo (SPEC-0031 FR-18).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0ABD`. |
| AccountId | `uint` | 4 bytes | AID do membro. |
| Class | `ushort` | 2 bytes | Classe (job). |
| Level | `ushort` | 2 bytes | Nível base. |

**Leitura:** todos os campos; termina com `Remaining == 0`.
