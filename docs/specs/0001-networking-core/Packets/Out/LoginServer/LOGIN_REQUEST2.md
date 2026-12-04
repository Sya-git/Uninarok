# LOGIN_REQUEST2

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_LOGIN2` |
| **ID do pacote** | `0x01DD` |
| **Tamanho declarado** | 47 bytes, fixo |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado e processado pelo servidor de login; as credenciais são usadas para autenticação.

**Descrição:** Pedido de login que usa um digest MD5 de 16 bytes da senha em vez de um campo de senha em texto puro.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x01DD`. |
| Version | `uint32` | 4 bytes | Versão do cliente. |
| Id | array de bytes fixo | 24 bytes | Nome de usuário da conta. |
| PasswordMd5 | `byte[16]` | 16 bytes | Digest MD5 da senha. |
| ClientType | `uint8` | 1 byte | Tipo de cliente. |

**Tratamento no Hercules:** O servidor de login lê estes campos e trata `PasswordMd5` como um hash de senha codificado em hexadecimal.
