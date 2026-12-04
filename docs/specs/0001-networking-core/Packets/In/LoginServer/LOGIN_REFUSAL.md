# LOGIN_REFUSAL

| | |
|---|---|
| **Direção** | Servidor de login para o cliente |
| **Nome do pacote no Hercules** | `AC_REFUSE_LOGIN` |
| **ID do pacote** | `0x006A` |
| **Tamanho declarado** | 23 bytes, fixo |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelo caminho de erro de login do servidor de login para a resposta de recusa legada.

**Descrição:** Recusa um pedido de login e, opcionalmente, informa a data de expiração do bloqueio.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x006A`. |
| ErrorCode | `uint8` | 1 byte | Motivo da recusa de login. |
| BlockDate | array de bytes fixo | 20 bytes | Data de expiração do banimento quando o código de erro indica um banimento; caso contrário o Hercules preenche este campo com zeros. |

Esta é a estrutura legada `AC_REFUSE_LOGIN` emitida pelo caminho de erro de login do Hercules. Não é `0x0081`: esse ID é `LOGIN_SERVER_NOTICE` na versão `20220406`.
