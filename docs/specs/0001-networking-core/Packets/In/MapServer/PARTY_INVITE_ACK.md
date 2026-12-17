# PARTY_INVITE_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_PARTY_JOIN_REQ_ACK` |
| **ID do pacote** | `0x02C5` |
| **Tamanho declarado** | 30 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_party_inviteack` (verificado em 2026-12-16, SPEC-0031 T1.4). Captura: não |
| **Aloca** | pacote frio: pode alocar (strings) |

**Uso no Hercules:** Enviado por `clif_party_inviteack` a quem convidou.

**Descrição:** Resultado de um convite para o grupo (SPEC-0031 FR-3).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02C5`. |
| Name | `char[24]` | 24 bytes | Nome do convidado, Windows-1252; vazio quando ele não foi encontrado. |
| Result | `int` | 4 bytes | `0` já está em um grupo, `1` recusou, `2` aceitou, `3` grupo cheio, `4` mesma conta no grupo, `5` bloqueia convites, `7` não conectado, `8` e `9` mapa restrito, `10` instância, `11` nível. |

**Leitura:** todos os campos; os textos param no primeiro NUL; termina com `Remaining == 0`.
