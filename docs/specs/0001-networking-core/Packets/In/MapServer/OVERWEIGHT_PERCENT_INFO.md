# OVERWEIGHT_PERCENT_INFO

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_OVERWEIGHT_PERCENT` |
| **ID do pacote** | `0x0ADE` |
| **Tamanho declarado** | 6 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | documented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Nota sobre o ID do pacote:** `0x0ADE` (`OVERWEIGHT_PERCENT` em `PacketIds`)

**Uso no Hercules:** O Hercules tem um emissor ativo para a porcentagem atual de excesso de peso do jogador quando a versão do cliente a suporta.

**Descrição:** Informa a porcentagem atual de excesso de peso.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0ADE`. |
| Percentage | `uint` | 4 bytes | Valor da porcentagem de excesso de peso. |

**Leitura:** O construtor recebe o payload após o ID do pacote.
