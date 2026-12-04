# INVENTORY_EXPANSION_INFO

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_EXTEND_BODYITEM_SIZE` |
| **ID do pacote** | `0x0B18` |
| **Tamanho declarado** | 4 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** O Hercules tem um emissor ativo para a informação de expansão do inventário quando a versão do cliente a suporta.

**Descrição:** Informa o tamanho da expansão do inventário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0B18`. |
| ExpansionSize | `short` | 2 bytes | Tamanho da expansão do inventário. |

**Leitura:** O construtor recebe o payload após o ID do pacote.
