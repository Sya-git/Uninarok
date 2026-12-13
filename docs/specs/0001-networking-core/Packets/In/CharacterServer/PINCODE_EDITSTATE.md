# PINCODE_EDITSTATE

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x08BF` |
| **Tamanho declarado** | 8 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID, tamanho e layout conferem com `pincode_editstate` em `src/char/pincode.cpp` e com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | não |

**Descrição:** Resultado do pedido de troca do PIN.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x08BF`. |
| State | `short` | 2 bytes | 0 sucesso, 1 falha, 2 PIN fraco, 3 PIN com dado pessoal. |
| PincodeSeed | `int` | 4 bytes | Nova seed, gerada pelo servidor neste envio. |

**Leitura:** O construtor recebe o payload após o ID do pacote e lê os campos na ordem da tabela.
