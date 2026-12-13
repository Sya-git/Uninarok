# CHARACTER_DELETE_RESERVED

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules (`HC_DELETE_CHAR3` nos comentários) |
| **ID do pacote** | `0x0828` |
| **Tamanho declarado** | 14 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID, tamanho e layout conferem com `char_delete2_ack` em `src/char/char.cpp` e com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | não |

**Descrição:** Resposta ao agendamento da exclusão (`0x0827`).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0828`. |
| CharId | `int` | 4 bytes | Personagem do pedido. |
| Result | `int` | 4 bytes | 1 sucesso, 3 erro de banco de dados, 4 em guilda, 5 em grupo; qualquer outro valor é erro desconhecido. |
| Seconds | `int` | 4 bytes | Prazo da exclusão: para este PACKETVER o Hercules envia os segundos restantes. |

**Leitura:** O construtor recebe o payload após o ID do pacote e lê os campos na ordem da tabela.
