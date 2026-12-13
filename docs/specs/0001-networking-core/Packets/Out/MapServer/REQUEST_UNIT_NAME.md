# REQUEST_UNIT_NAME

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQNAME2` |
| **ID do pacote** | `0x0368` |
| **Tamanho declarado** | 6 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pGetCharNameRequest` (offset 2) em 0x0368 em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Interpretado pelo Hercules como um pedido do nome de uma unidade visível; o ID de pacote `0x0368` está registrado para este handler em PACKETVER 20220406.

**Descrição:** Pede o nome associado ao ID de objeto de uma unidade.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0368`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade visível cujo nome é pedido. |

**Serialização:** O Hercules interpreta o payload de 4 bytes como `UnitId`, não como uma versão de pacotes.
