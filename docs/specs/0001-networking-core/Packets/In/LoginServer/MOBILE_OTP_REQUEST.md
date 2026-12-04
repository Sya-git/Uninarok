# MOBILE_OTP_REQUEST

| | |
|---|---|
| **Direção** | Servidor de login para o cliente |
| **Nome do pacote no Hercules** | `AC_REQ_MOBILE_OTP` |
| **ID do pacote** | `0x09A2` |
| **Tamanho declarado** | 6 bytes, fixo |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Definido pelo Hercules, mas nenhum ponto de chamada de seu helper de envio foi encontrado no código-fonte do servidor de login; não é enviado pelo fluxo padrão atual.

**Descrição:** Pede a confirmação do OTP móvel para uma conta.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x09A2`. |
| Aid | `uint32` | 4 bytes | Identificador da conta para o pedido de OTP. |
