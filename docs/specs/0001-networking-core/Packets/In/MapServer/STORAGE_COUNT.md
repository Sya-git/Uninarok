# STORAGE_COUNT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_STOREITEM_COUNTINFO` |
| **ID do pacote** | `0x00F2` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_updatestorageamount` (escrita direta no buffer, sem struct) (verificado em 2026-12-13, SPEC-0028 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_updatestorageamount` ao abrir o armazém (pessoal ou da guild) e quando a quantidade de itens muda.

**Descrição:** Quantidade de itens no armazém aberto e o limite dele. O cliente não usa os valores: responde fechando o armazém (SPEC-0028, FR-11).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00F2`. |
| Amount | `ushort` | 2 bytes | Itens no armazém. |
| Max | `ushort` | 2 bytes | Capacidade do armazém. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
