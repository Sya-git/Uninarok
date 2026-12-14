# USER_COUNT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_USER_COUNT` |
| **ID do pacote** | `0x00C2` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (verificado em 2026-12-14, SPEC-0022 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_user_count`.

**Descrição:** Número de jogadores online (SPEC-0022 FR-18).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00C2`. |
| Count | `int` | 4 bytes | Jogadores online. |
