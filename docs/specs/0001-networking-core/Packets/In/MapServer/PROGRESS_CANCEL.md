# PROGRESS_CANCEL

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_PROGRESS_CANCEL` |
| **ID do pacote** | `0x02F2` |
| **Tamanho declarado** | 2 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_progressbar_abort` (escrita direta no buffer, sem struct) (verificado em 2026-12-13, SPEC-0028 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_progressbar_abort` quando o servidor interrompe a barra de progresso.

**Descrição:** Cancela a barra de progresso pendente (SPEC-0028, FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02F2`. |

**Leitura:** não há campos além do cabeçalho; termina com `Remaining == 0`.
