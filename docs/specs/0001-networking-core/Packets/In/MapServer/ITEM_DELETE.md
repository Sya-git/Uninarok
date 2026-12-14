# ITEM_DELETE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_DELETE_ITEM_FROM_BODY` |
| **ID do pacote** | `0x07FA` |
| **Tamanho declarado** | 8 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_delitem` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Itens removidos do inventário (gasto por skill, venda, armazém etc.).

**Descrição:** Itens saíram do inventário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x07FA`. |
| Reason | `ushort` | 2 bytes | `enum delitem_reason`: `0` normal, `1` skill, `2` falha no refino, `3` material trocado, `4` armazém, `5` carrinho, `6` vendido, e outros. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
| Amount | `ushort` | 2 bytes | Quantidade removida. |

**Leitura:** leia todos os campos; termina com `Remaining == 0`.
