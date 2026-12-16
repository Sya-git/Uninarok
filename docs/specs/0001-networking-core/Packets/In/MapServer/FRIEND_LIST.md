# FRIEND_LIST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_FRIENDS_LIST` |
| **ID do pacote** | `0x0201` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_friendslist_send` (entrada com nome para PACKETVER a partir de 20200902) (verificado em 2026-12-16, SPEC-0031 T1.8). Captura: não |
| **Aloca** | pacote frio: pode alocar (array e strings) |

**Uso no Hercules:** Enviado por `clif_friendslist_send` com a lista inteira; não é enviado quando a lista está vazia. Em seguida o servidor manda um [FRIEND_STATE](FRIEND_STATE.md) por amigo conectado.

**Descrição:** Lista de amigos (SPEC-0031 FR-8).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0201`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Friends | record[] | 32 bytes cada | AccountId (`uint`, AID), CharId (`uint`, GID) e Name (`char[24]`, Windows-1252). |

**Leitura:** entradas enquanto couberem 32 bytes. Os textos param no primeiro NUL. Um resto que não fecha uma entrada é ignorado, com `LogWarning`.
