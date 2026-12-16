# PARTY_INVITE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_PARTY_JOIN_REQ` |
| **ID do pacote** | `0x02C6` |
| **Tamanho declarado** | 30 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_party_invite` (verificado em 2026-12-16, SPEC-0031 T1.4). Captura: não |
| **Aloca** | pacote frio: pode alocar (strings) |

**Uso no Hercules:** Enviado por `clif_party_invite` ao convidado.

**Descrição:** Convite para entrar em um grupo (SPEC-0031 FR-3).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02C6`. |
| PartyId | `uint` | 4 bytes | Id do grupo, devolvido na resposta. |
| PartyName | `char[24]` | 24 bytes | Nome do grupo, Windows-1252. |

**Leitura:** todos os campos; os textos param no primeiro NUL; termina com `Remaining == 0`.
