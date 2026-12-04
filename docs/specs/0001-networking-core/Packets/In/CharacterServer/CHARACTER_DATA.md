# CHARACTER_DATA

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x006B` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | pacote frio: pode alocar (arrays); veja a nota de leitura |

**Descrição:** Contém metadados da lista de personagens seguidos de zero ou mais registros de personagem de largura fixa. Cada registro tem 175 bytes e é documentado separadamente em [`../../../../../data/CharInfo.md`](../../../../../data/CharInfo.md).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x006B`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total do pacote variável, incluindo este cabeçalho de framing de 4 bytes. |
| MaxChars | `byte` | 1 byte | Quantidade máxima de personagens. |
| AvailableSlots | `byte` | 1 byte | Quantidade de slots de personagem disponíveis. |
| PremiumSlots | `byte` | 1 byte | Quantidade de slots premium. |
| UnknownBytes | `byte[20]` | 20 bytes | Bytes mantidos sem interpretação. |
| CharsInfo | `CharInfo[]` | 175 bytes por registro | Payload restante dividido em registros de personagem de 175 bytes; a quantidade é derivada do comprimento restante em bytes. |

**Leitura:** O construtor recebe os bytes do payload após o cabeçalho de comprimento variável de quatro bytes. O parser deriva a quantidade de registros dividindo os bytes após o payload de metadados de 23 bytes por `CharInfo.Size`.
