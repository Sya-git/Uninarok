# PROGRESS_BAR

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_PROGRESS` |
| **ID do pacote** | `0x02F0` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_progressbar` (escrita direta no buffer, sem struct) (verificado em 2026-12-13, SPEC-0028 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_progressbar` para o comando de script `progressbar`; o script espera o `0x02F1`.

**Descrição:** Pede a espera de uma barra de progresso (SPEC-0028, FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02F0`. |
| Color | `uint` | 4 bytes | Cor da barra; o cliente a ignora. |
| Seconds | `uint` | 4 bytes | Duração em segundos. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
