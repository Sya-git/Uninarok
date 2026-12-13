# CHARACTER_DELETE_ACCEPTED

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules (`HC_DELETE_CHAR3` nos comentários) |
| **ID do pacote** | `0x082A` |
| **Tamanho declarado** | 10 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID, tamanho e layout conferem com `char_delete2_accept_actual_ack` em `src/char/char.cpp` e com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | não |

**Descrição:** Resposta à exclusão definitiva (`0x0829`).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x082A`. |
| CharId | `int` | 4 bytes | Personagem do pedido. |
| Result | `int` | 4 bytes | 1 sucesso, 2 impedido pela configuração do servidor, 3 erro de banco de dados, 4 prazo ainda não vencido, 5 data de nascimento errada; qualquer outro valor é erro desconhecido. |

**Leitura:** O construtor recebe o payload após o ID do pacote e lê os campos na ordem da tabela.
