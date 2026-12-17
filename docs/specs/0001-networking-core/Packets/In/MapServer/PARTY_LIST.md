# PARTY_LIST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_GROUP_LIST` |
| **ID do pacote** | `0x0AE5` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_party_info`, igual ao do rAthena `master` (verificado em 2026-12-16, SPEC-0031 T1.2). Captura: não |
| **Aloca** | pacote frio: pode alocar (array e strings) |

**Uso no Hercules:** Enviado por `clif_party_info` ao entrar no mapa, quando um membro muda de mapa, entra ou sai do jogo e quando o líder muda, para o próprio jogador ou para o grupo todo.

**Descrição:** Lista completa dos membros do grupo (SPEC-0031).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0AE5`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| PartyName | `char[24]` | 24 bytes | Nome do grupo, Windows-1252. |
| Members | record[] | 54 bytes cada | Ver a tabela abaixo. O servidor limita a 12; o cliente não valida o limite. |

Cada entrada:

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| AccountId | `uint` | 4 bytes | AID. |
| CharId | `uint` | 4 bytes | GID. |
| Name | `char[24]` | 24 bytes | Nome do personagem. |
| Map | `char[16]` | 16 bytes | Mapa, com `.gat`. |
| Leader | `byte` | 1 byte | `0` líder, `1` membro. |
| Offline | `byte` | 1 byte | `0` conectado, `1` desconectado. |
| Class | `ushort` | 2 bytes | Classe. |
| Level | `ushort` | 2 bytes | Nível de base. |

**Leitura:** o nome do grupo e depois entradas enquanto couberem 54 bytes. Os textos param no primeiro NUL. Um resto que não fecha uma entrada é ignorado, com `LogWarning`. Payload com menos de 24 bytes é erro de formato.
