# MAP_ENTRY_ACCEPTANCE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_PLAYERID` |
| **ID do pacote** | `0x0283` |
| **Tamanho declarado** | 6 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; emissor da hora de `clif_authok`, `clif.cpp` (ID de 4 bytes no offset 2, total 6) Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelo Hercules após aceitar um pedido de conexão ao servidor de mapa.

**Descrição:** Confirma a conexão do jogador ao servidor de mapa e fornece o ID de objeto atribuído ao personagem.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0283`. |
| CharacterObjectId | `uint` | 4 bytes | ID de objeto do jogador atribuído pelo servidor de mapa. |

**Leitura:** leia `CharacterObjectId` e termine com `Remaining == 0`. O pacote tem exatamente 6 bytes (cabeçalho mais o ID de 4 bytes); o Hercules não escreve nada depois dele, então nenhum `Skip` é necessário.
