# PARTY_CREATE_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACK_MAKE_GROUP` |
| **ID do pacote** | `0x00FA` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_party_created` (verificado em 2026-12-16, SPEC-0031 T1.4). Captura: não |
| **Aloca** | não aloca |

**Uso no Hercules:** Enviado por `clif_party_created` em resposta a um pedido de criação de grupo.

**Descrição:** Resultado da criação do grupo (SPEC-0031 FR-2).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00FA`. |
| Result | `byte` | 1 byte | `0` criado, `1` nome em uso, `2` já está em um grupo. |

**Leitura:** todos os campos; termina com `Remaining == 0`.
