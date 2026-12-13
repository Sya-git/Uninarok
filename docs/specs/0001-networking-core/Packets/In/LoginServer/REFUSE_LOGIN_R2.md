# REFUSE_LOGIN_R2

| | |
|---|---|
| **Direção** | Servidor de login para o cliente |
| **Nome do pacote no rAthena** | `AC_REFUSE_LOGIN` (layout `PACKET_AC_REFUSE_LOGIN` de `PACKETVER` >= 20120000) |
| **ID do pacote** | `0x083E` |
| **Tamanho declarado** | 26 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | Tamanho confere com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406. Captura: não |
| **Aloca** | não |

**Uso no rAthena:** Recusa de login. O Hercules 2026.09 usa o `0x0B02` ([REFUSE_LOGIN_3](REFUSE_LOGIN_3.md)) nesta versão de pacotes.

**Descrição:** Pacote de recusa de login com um código de erro e a data de bloqueio de largura fixa, no mesmo layout do `0x0B02`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x083E`. |
| ErrorCode | `int` | 4 bytes | Código de recusa de login. |
| BlockDate | string de bytes fixa | 20 bytes | Data de bloqueio ou mensagem relacionada; bytes zero são omitidos na string em memória. |

**Leitura:** O construtor recebe o payload após o ID do pacote e lê os campos na ordem da tabela.
