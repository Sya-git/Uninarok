# PARTY_MEMBER_LEFT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_DELETE_MEMBER_FROM_GROUP` |
| **ID do pacote** | `0x0105` |
| **Tamanho declarado** | 31 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_party_withdraw` (verificado em 2026-12-16, SPEC-0031 T1.4). Captura: não |
| **Aloca** | pacote frio: pode alocar (strings) |

**Uso no Hercules:** Enviado por `clif_party_withdraw` quando um membro sai ou é expulso, ou quando o mapa não permite.

**Descrição:** Saída de um membro do grupo (SPEC-0031 FR-6).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0105`. |
| AccountId | `uint` | 4 bytes | AID do membro. |
| Name | `char[24]` | 24 bytes | Nome do personagem, Windows-1252. |
| Result | `byte` | 1 byte | `0` saiu, `1` expulso, `2` não pode sair neste mapa, `3` não pode expulsar neste mapa. |

**Leitura:** todos os campos; os textos param no primeiro NUL; termina com `Remaining == 0`.
