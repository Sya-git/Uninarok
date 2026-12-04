# LOGIN_REQUEST_HAN

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_LOGIN_HAN` |
| **ID do pacote** | `0x02B0` |
| **Tamanho declarado** | 85 bytes, fixo |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado e processado pelo servidor de login; `Ip`, `MacAddress` e `IsHanGameUser` são atualmente ignorados.

**Descrição:** Variante do pedido de login que carrega identificadores de PC-bang e um flag de usuário de jogo HAN.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x02B0`. |
| Version | `uint32` | 4 bytes | Versão do cliente. |
| Id | array de bytes fixo | 24 bytes | Nome de usuário da conta. |
| Password | array de bytes fixo | 24 bytes | Senha da conta. |
| ClientType | `uint8` | 1 byte | Tipo de cliente. |
| Ip | array de bytes fixo | 16 bytes | Campo de endereço IP. |
| MacAddress | array de bytes fixo | 13 bytes | Campo de endereço MAC. |
| IsHanGameUser | `uint8` | 1 byte | Flag de usuário de ID HAN/Gravity. |

**Tratamento no Hercules:** O parser de login usa atualmente a versão, o tipo de cliente, o nome de usuário e a senha; deixa os campos de IP, MAC e o flag HAN sem uso.
