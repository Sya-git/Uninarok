# PARTY_MEMBER

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ADD_MEMBER_TO_GROUP` |
| **ID do pacote** | `0x0AE4` |
| **Tamanho declarado** | 89 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_party_member_info`, igual ao do rAthena `master` (verificado em 2026-12-16, SPEC-0031 T1.2). Captura: não |
| **Aloca** | pacote frio: pode alocar (strings) |

**Uso no Hercules:** Enviado por `clif_party_member_info` quando alguém entra no grupo, na primeira entrada no mapa e quando as regras de item mudam (neste caso com um membro qualquer). Pode chegar antes da primeira lista [`0x0AE5`](PARTY_LIST.md).

**Descrição:** Um membro do grupo, novo ou atualizado, com o nome do grupo e as regras de item (SPEC-0031).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0AE4`. |
| AccountId | `uint` | 4 bytes | AID. |
| CharId | `uint` | 4 bytes | GID. |
| Leader | `uint` | 4 bytes | `0` líder, `1` membro. |
| Class | `ushort` | 2 bytes | Classe. |
| Level | `ushort` | 2 bytes | Nível de base. |
| X | `ushort` | 2 bytes | Célula X. |
| Y | `ushort` | 2 bytes | Célula Y. |
| Offline | `byte` | 1 byte | `0` conectado, `1` desconectado. |
| PartyName | `char[24]` | 24 bytes | Nome do grupo, Windows-1252. |
| Name | `char[24]` | 24 bytes | Nome do personagem. |
| Map | `char[16]` | 16 bytes | Mapa, com `.gat`. |
| SharePickup | `byte` | 1 byte | `1`: coleta de itens do grupo. |
| ShareLoot | `byte` | 1 byte | `1`: divisão de itens compartilhada. |

**Leitura:** todos os campos; os textos param no primeiro NUL; termina com `Remaining == 0`.
