# PROGRESS_DONE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | não há nome CZ_* no fonte; handler `clif_parse_progressbar` (`pProgressbar`) |
| **ID do pacote** | `0x02F1` |
| **Tamanho declarado** | 2 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packetLen(0x02f1, 2)`, `packets2022_len_main.h`); handler registrado em `src/map/packets.h` 612 (`packet(0x02f1,clif->pProgressbar,0)`) e atribuído em `clif.cpp` 27182 (verificado em 2026-12-13, SPEC-0028 T1.9). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_progressbar`, que completa a espera do script `progressbar`. Sem resposta.

**Descrição:** Fim da barra de progresso, enviado uma vez depois do tempo pedido pelo `0x02F0` (SPEC-0028, FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02F1`. Sem payload. |
