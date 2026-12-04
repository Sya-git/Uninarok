# CHARACTER_CREATION_FAILED

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada (`chr->creation_failed`, `char.cpp`) |
| **ID do pacote** | `0x006E` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; códigos de `char_creation_failed` |
| **Aloca** | não |

**Uso no Hercules:** Enviado quando `CREATE_CHARACTER` falha.

**Descrição:** A criação do personagem falhou; `ErrorCode` diz o motivo. Na SPEC-0001 (FR-13) isto devolve o fluxo à seleção de personagem com um motivo.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x006E`. |
| ErrorCode | `byte` | 1 byte | Veja a tabela abaixo. |

| ErrorCode | Significado |
|---:|---|
| `0x00` | O nome do personagem já existe. |
| `0x01` | Você é menor de idade. |
| `0x02` | Símbolos em nomes de personagem são proibidos. |
| `0x03` | Você não tem direito de abrir o slot de personagem. |
| `0xFF` | Criação de personagem negada. |

Existem outros códigos do lado do cliente (`0x0B` somente premium, `0x0C` nome inválido), mas o Hercules não os envia.
