# PINCODE_LOGINSTATE

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x08B9` |
| **Tamanho declarado** | 12 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | não |

**Descrição:** Informa o estado do login por código PIN e a seed e o identificador de conta associados.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x08B9`. |
| PincodeSeed | `int` | 4 bytes | Valor de seed associado ao tratamento do código PIN. |
| AccountId | `int` | 4 bytes | Identificador da conta. |
| State | `short` | 2 bytes | Valor do estado do código PIN; os significados ainda não estão documentados. |

**Leitura:** O construtor recebe o payload após o ID do pacote e lê os campos na ordem da tabela.
