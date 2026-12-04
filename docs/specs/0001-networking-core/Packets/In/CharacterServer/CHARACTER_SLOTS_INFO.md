# CHARACTER_SLOTS_INFO

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x082D` |
| **Tamanho declarado** | Variable (`Size = -1`); o parser lê 25 bytes de payload |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | pacote frio: pode alocar (arrays); veja a nota de leitura |

**Descrição:** Informa as contagens de slots de personagem e uma região de 20 bytes cujo significado não é definido.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x082D`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total do pacote variável, incluindo este cabeçalho de framing de 4 bytes. |
| CharSlots | `byte` | 1 byte | Quantidade de slots lida do primeiro byte do payload. |
| AvailableCharSlots | `byte` | 1 byte | Quantidade de slots disponíveis. |
| Unknown | `byte` | 1 byte | Valor do payload sem significado definido. |
| CharSlots2 | `byte` | 1 byte | Valor adicional relacionado a slots; seu significado exato não é especificado. |
| CharSlots3 | `byte` | 1 byte | Valor adicional relacionado a slots; seu significado exato não é especificado. |
| UnusedBytes | `byte[20]` | 20 bytes | Não interpretado; ignorado pelo parser e não armazenado. |

**Leitura:** O construtor recebe os bytes do payload após o cabeçalho de comprimento variável de quatro bytes.
