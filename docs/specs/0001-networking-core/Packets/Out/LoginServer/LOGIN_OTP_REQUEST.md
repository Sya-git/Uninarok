# LOGIN_OTP_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_LOGIN_OTP` |
| **ID do pacote** | `0x0ACF` |
| **Tamanho declarado** | 68 bytes, fixo |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado; o handler inicia o fluxo de login OTP, mas não interpreta estes campos em `lclif.cpp`.

**Descrição:** Envia o formulário de login OTP do lado do cliente, incluindo uma senha criptografada e flags do cliente.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x0ACF`. |
| DevFlags | `uint32` | 4 bytes | Flags de dispositivo/desenvolvedor; incluídas para versões de pacotes a partir de 20171113. |
| Login | array de bytes fixo | 25 bytes | Nome de usuário. |
| Password | array de bytes fixo | 32 bytes | Senha criptografada com Rijndael. |
| FlagsStr | array de bytes fixo | 5 bytes | Campo de flags; o Hercules marca seu significado como desconhecido e anota o valor comum `G000`. |

**Tratamento no Hercules:** O handler de login invoca sua rotina de login OTP, mas não interpreta estes campos do pacote em `lclif.cpp`.
