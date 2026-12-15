# WHISPER_IGNORE_LIST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_WHISPER_LIST` |
| **ID do pacote** | `0x00D4` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_PMIgnoreList`) (verificado em 2026-12-14, SPEC-0022 T1.5). Captura: não |
| **Aloca** | pacote frio: aloca o array e os nomes |

**Uso no Hercules:** Enviado por `clif_PMIgnoreList`, com até `MAX_IGNORE_LIST` (20) nomes.

**Descrição:** Nomes bloqueados (SPEC-0022 FR-12).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00D4`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total incluindo o cabeçalho. |
| Names | texto[] | 24 bytes cada | Nomes em Windows-1252; a quantidade sai do comprimento, que deve ser múltiplo de 24. |
