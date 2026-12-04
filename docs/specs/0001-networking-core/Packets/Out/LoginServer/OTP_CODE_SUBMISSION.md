# OTP_CODE_SUBMISSION

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_OTP_CODE` |
| **ID do pacote** | `0x0AD0` |
| **Tamanho declarado** | 11 bytes, fixo |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado, mas o handler do lado do login tem atualmente um TODO e não interpreta o campo.

**Descrição:** Leva um código OTP de largura fixa ao servidor de login.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x0AD0`. |
| Code | array de bytes fixo | 9 bytes | Campo do código OTP. |

**Tratamento no Hercules:** O handler do lado do login tem atualmente um TODO para interpretar os dados do pacote.
