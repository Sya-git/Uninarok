# USE_ITEM

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_USE_ITEM` |
| **ID do pacote** | `0x0439` |
| **Tamanho declarado** | 8 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; registro em `packets.h` e `clif_parse_UseItem` (verificado em 2026-12-13, SPEC-0026 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_UseItem` (offsets 2 e 4); o Hercules lê só o índice.

**Descrição:** Usa um item do inventário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0439`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
| AccountId | `uint` | 4 bytes | ID de conta do próprio jogador (alvo do uso). |
