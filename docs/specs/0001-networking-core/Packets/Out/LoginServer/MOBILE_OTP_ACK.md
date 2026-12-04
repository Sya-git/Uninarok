# MOBILE_OTP_ACK

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_ACK_MOBILE_OTP` |
| **ID do pacote** | `0x09A3` |
| **Tamanho declarado** | Variável; os campos definidos ocupam pelo menos 14 bytes, incluindo o cabeçalho de framing |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado, mas o handler do lado do login tem atualmente um TODO e não interpreta os campos.

**Descrição:** Confirma o OTP móvel usando um identificador de conta e um código de largura fixa.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x09A3`. |
| PacketLength | `int16` | 2 bytes | Comprimento total do pacote variável, incluindo este cabeçalho. |
| Aid | `uint32` | 4 bytes | Identificador da conta. |
| Code | array de bytes fixo | 6 bytes | Código OTP móvel. |

**Nota de implementação:** A tabela de comprimentos de pacotes gerada para 20220406 marca este pacote como variável. A struct do pacote define os campos acima; quaisquer bytes variáveis adicionais não são especificados. O registro de pacotes do lado do login no Hercules usa atualmente o tamanho da struct como comprimento fixo, e seu handler ainda tem um TODO para interpretar os dados do pacote.
