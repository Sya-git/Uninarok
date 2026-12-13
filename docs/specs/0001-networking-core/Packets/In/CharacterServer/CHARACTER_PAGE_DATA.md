# CHARACTER_PAGE_DATA

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | `HC_ACK_CHARINFO_PER_PAGE` |
| **ID do pacote** | `0x0B72` |
| **Tamanho declarado** | variável (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e layout conferem com `src/char/packets_hc_struct.h` e `char_send_HC_ACK_CHARINFO_PER_PAGE` em `src/char/char.cpp` do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | pacote frio: pode alocar (arrays); veja a nota de leitura |

**Descrição:** Uma página de registros de personagem, sem metadados antes da lista. Cada registro tem 175 bytes e é documentado em [`../../../../../data/CharInfo.md`](../../../../../data/CharInfo.md). O Hercules pode enviar em seguida uma página vazia (só o cabeçalho) para marcar o fim.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0B72`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total do pacote, incluindo este cabeçalho de 4 bytes. |
| CharsInfo | `CharInfo[]` | 175 bytes por registro | Zero ou mais registros; a quantidade é derivada do comprimento do payload. |

**Leitura:** O construtor recebe os bytes do payload após o cabeçalho de comprimento variável de quatro bytes. Payload que não é múltiplo de `CharInfo.WireSize` lança `PacketFormatException`.
