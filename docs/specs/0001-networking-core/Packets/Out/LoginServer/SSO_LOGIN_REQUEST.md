# SSO_LOGIN_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_SSO_LOGIN_REQ` |
| **ID do pacote** | `0x0825` |
| **Tamanho declarado** | Variável; o prefixo fixo tem 92 bytes, incluindo o ID do pacote e o comprimento, seguido de um token variável |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado e processado pelo servidor de login; o token variável `T1` é usado como credencial.

**Descrição:** Envia um token de login SSO com metadados do cliente e da conta.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x0825`. |
| PacketLength | `int16` | 2 bytes | Comprimento total do pacote, incluindo este cabeçalho. |
| Version | `uint32` | 4 bytes | Versão do cliente. |
| ClientType | `uint8` | 1 byte | Tipo de cliente. |
| Id | array de bytes fixo | 24 bytes | Nome de usuário da conta. |
| Password | array de bytes fixo | 27 bytes | Campo de senha presente na estrutura do pacote; o handler de login, em vez disso, autentica usando o token variável `T1`. |
| MacAddress | array de bytes fixo | 17 bytes | Campo de endereço MAC. |
| Ip | array de bytes fixo | 15 bytes | Campo de endereço IP. |
| T1 | sequência de bytes variável | Bytes restantes | Token de login SSO. O handler de login deriva seu comprimento do restante do pacote e usa este campo como credencial. |

O comprimento do pacote é `92 + T1.Length` bytes.
