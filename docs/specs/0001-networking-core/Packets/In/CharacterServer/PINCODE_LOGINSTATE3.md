# PINCODE_LOGINSTATE3

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x0AE9` |
| **Tamanho declarado** | 13 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID, tamanho e layout conferem com `pincode_loginstate2` em `src/char/pincode.cpp` e com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | não |

**Descrição:** Estado do PIN com um indicador extra; o Hercules o usa para PIN errado.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0AE9`. |
| PincodeSeed | `int` | 4 bytes | Nova seed, gerada pelo servidor neste envio. |
| AccountId | `int` | 4 bytes | Identificador da conta. |
| State | `short` | 2 bytes | 0 correto, 1 pedir PIN, 2 sem PIN, 3 PIN vencido, 5 PIN fraco, 7 PIN não usado, 8 PIN errado. |
| Flag | `byte` | 1 byte | 0 bloqueado, 2 PIN errado. |

**Leitura:** O construtor recebe o payload após o ID do pacote e lê os campos na ordem da tabela.
