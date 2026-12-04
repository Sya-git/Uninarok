# REFUSE_LOGIN_3

| | |
|---|---|
| **Direção** | Servidor de login para o cliente |
| **Nome do pacote no Hercules** | `AC_REFUSE_LOGIN_R3` (usa o layout `PACKET_AC_REFUSE_LOGIN_R2`) |
| **ID do pacote** | `0x0B02` |
| **Tamanho declarado** | 26 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelo servidor de login para falhas de autenticação nesta versão de pacotes.

**Descrição:** Pacote de recusa de login contendo um código de erro e um valor de data de bloqueio de largura fixa. Os significados exatos dos códigos de erro ainda não estão documentados.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0B02`. |
| ErrorCode | `int` | 4 bytes | Código de recusa/erro de login. |
| BlockDate | string de bytes fixa | 20 bytes | Data de bloqueio ou valor de mensagem relacionado; bytes zero são omitidos na conversão para a string em memória. |

**Leitura:** O construtor recebe o payload após o ID do pacote e lê os campos na ordem da tabela.
