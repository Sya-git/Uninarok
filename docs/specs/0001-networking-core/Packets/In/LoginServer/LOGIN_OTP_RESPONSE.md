# LOGIN_OTP_RESPONSE

| | |
|---|---|
| **Direção** | Servidor de login para o cliente |
| **Nome do pacote no Hercules** | `AC_LOGIN_OTP` |
| **ID do pacote** | `0x0AE3` |
| **Tamanho declarado** | Variável; o prefixo fixo tem 28 bytes |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | pacote frio: pode alocar (arrays); veja a nota de leitura |

**Uso no Hercules:** Enviado pelo servidor de login no fluxo de resposta do login OTP.

**Descrição:** Devolve a resposta do login OTP e o token.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x0AE3`. |
| PacketLength | `int16` | 2 bytes | Comprimento total do pacote, incluindo este cabeçalho. |
| LoginFlag | `int32` | 4 bytes | Flag de resultado do login; o Hercules envia zero em sua resposta de login normal. |
| LoginFlag2 | array de bytes fixo | 20 bytes | Valor adicional de estado do login; o Hercules envia `S1000` em sua resposta de login normal e preenche os bytes restantes com zeros. |
| Token | sequência de bytes variável | Bytes restantes | Token de login; a resposta atual do Hercules escreve `token` incluindo um byte zero terminador. |
