# FRIEND_STATE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_FRIENDS_STATE` |
| **ID do pacote** | `0x0206` |
| **Tamanho declarado** | 35 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_friendslist_toggle` (verificado em 2026-12-16, SPEC-0031 T1.8). Captura: não |
| **Aloca** | pacote frio: pode alocar (strings) |

**Uso no Hercules:** Enviado por `clif_friendslist_toggle` quando um amigo entra ou sai do jogo.

**Descrição:** Estado de conexão de um amigo (SPEC-0031 FR-8).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0206`. |
| AccountId | `uint` | 4 bytes | AID. |
| CharId | `uint` | 4 bytes | GID (id do personagem). |
| Offline | `byte` | 1 byte | `0` conectado, `1` desconectado. |
| Name | `char[24]` | 24 bytes | Nome do personagem, Windows-1252. |

**Leitura:** todos os campos; os textos param no primeiro NUL; termina com `Remaining == 0`.
