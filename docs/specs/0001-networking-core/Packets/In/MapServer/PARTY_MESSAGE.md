# PARTY_MESSAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_CHAT_PARTY` |
| **ID do pacote** | `0x0109` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_party_message` (verificado em 2026-12-16, SPEC-0031 T1.4). Captura: não |
| **Aloca** | uma string por fala (chat, baixa frequência) |

**Uso no Hercules:** Enviado por `clif_party_message` a todos os membros, inclusive quem falou.

**Descrição:** Fala no canal de grupo (SPEC-0031 FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0109`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| AccountId | `uint` | 4 bytes | AID de quem falou. |
| Text | `char[]` | resto | `"nome : texto\0"`, Windows-1252. |

**Leitura:** os campos fixos e depois o texto até o fim do pacote, parando no primeiro NUL. Payload com menos de 4 bytes é erro de formato.
