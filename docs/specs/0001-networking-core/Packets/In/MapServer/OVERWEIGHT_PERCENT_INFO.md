# OVERWEIGHT_PERCENT_INFO

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_OVERWEIGHT_PERCENT` |
| **ID do pacote** | `0x0ADE` |
| **Tamanho declarado** | 6 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 ; layout de `clif.cpp` `clif_overweight_percent` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | não |

**Nota sobre o ID do pacote:** `0x0ADE` (`OVERWEIGHT_PERCENT_INFO` em `PacketIds`)

**Uso no Hercules:** O Hercules tem um emissor ativo para a porcentagem atual de excesso de peso do jogador quando a versão do cliente a suporta.

**Descrição:** Informa a porcentagem do peso máximo a partir da qual o servidor considera o personagem "pesado" (`pc_overhealweightrate`, da configuração do servidor). Não é o peso atual.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0ADE`. |
| Percent | `uint` | 4 bytes | Limite de "pesado", em porcentagem do peso máximo. |

**Leitura:** leia o campo; termina com `Remaining == 0`.
