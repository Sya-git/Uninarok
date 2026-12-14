# INVENTORY_EXPANSION_INFO

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_EXTEND_BODYITEM_SIZE` |
| **ID do pacote** | `0x0B18` |
| **Tamanho declarado** | 4 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 ; layout de `clif.cpp` `clif_inventoryExpansionInfo` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** O Hercules tem um emissor ativo para a informação de expansão do inventário quando a versão do cliente a suporta.

**Descrição:** Informa o tamanho da expansão do inventário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0B18`. |
| Expansion | `short` | 2 bytes | Espaços além dos 100 fixos; o limite é `100 + Expansion`. |

**Leitura:** leia o campo; termina com `Remaining == 0`.
