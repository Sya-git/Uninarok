# STORAGE_CLOSE_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | não há nome CZ_* no fonte; handler `clif_parse_CloseKafra` |
| **ID do pacote** | `0x0193` |
| **Tamanho declarado** | 2 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packetLen(0x0193, 2)`, `packets2022_len_main.h`); handler registrado em `src/map/packets.h` 367 (`packet(0x0193,clif->pCloseKafra,0)`); conferido também no rAthena (`clif_packetdb.hpp` 503) (verificado em 2026-12-13, SPEC-0028 T1.9, plano D17). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_CloseKafra`, que fecha o armazém aberto. Sem resposta.

**Descrição:** Fecha o armazém. Enviado ao abrir o armazém (`0x00F2`) e ao fechá-lo (SPEC-0028, FR-11).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0193`. Sem payload. |
