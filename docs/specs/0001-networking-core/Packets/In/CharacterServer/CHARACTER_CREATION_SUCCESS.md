# CHARACTER_CREATION_SUCCESS

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | `HC_ACCEPT_MAKECHAR` |
| **ID do pacote** | `0x0B6F` (`0x006D` antes de `PACKETVER_MAIN_NUM 20201007`) |
| **Tamanho declarado** | 177 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real compilado para 20220406, 2026-11-17: a criação de `DevHero2` devolveu este pacote; ele foi decodificado sem sobra (o `CharInfo` de 175 bytes). |
| **Aloca** | não |

**Descrição:** Informa que o personagem foi criado com sucesso e devolve o registro `CharInfo` do novo personagem.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0B6F`. |
| CharInfo | `CharInfo` | 175 bytes | Registro do personagem interpretado a partir do payload do pacote; veja [`../../../../../data/CharInfo.md`](../../../../../data/CharInfo.md). |

**Leitura:** O construtor recebe o payload após o ID do pacote e o repassa ao parser de `CharInfo`.

**ID por versão (encontrado em 2026-11-17 contra um servidor real):** `src/char/packets_hc_struct.h` define `HC_ACCEPT_MAKECHAR` como `0x0b6f` para `PACKETVER_MAIN_NUM >= 20201007` e como `0x006d` antes disso. `0x0b6f` tem 177 bytes na tabela do Hercules 2022 (`2 + MAX_CHAR_BUF`, com o `CharInfo` de 175 bytes), então a tabela não precisa de correção. Uma primeira versão deste documento usava o ID antigo `0x006d`: contra um servidor compilado para 20220406, a resposta de criação (`0x0b6f`) era ignorada pelo comprimento como pacote não tratado e o fluxo esperava em `CreatingCharacter` até o timeout da resposta. A mesma troca de versão também move `HC_ACK_CHANGE_CHARACTER_SLOT` (`0x0b70`) e `HC_UPDATE_CHARINFO` (`0x0b71`); eles ainda não estão implementados.
