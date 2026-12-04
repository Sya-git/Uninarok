# CREATE_CHARACTER

| | |
|---|---|
| **Direção** | Cliente para o servidor de personagem |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x0A39` |
| **Tamanho declarado** | 36 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; `char_parse_char_create_new_char` em `char.cpp`: nome 2, slot 26, cor do cabelo 27, estilo do cabelo 29, job 31 (4 bytes), sexo 35 |
| **Aloca** | não |

**Descrição:** Pede a criação de um personagem com o nome, a aparência, a classe inicial e o sexo informados.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0A39`. |
| Name | string de bytes ASCII fixa | 24 bytes | Nome do personagem; caracteres não ASCII são substituídos por `?`, e os bytes não usados são preenchidos com zeros. |
| Slot | `byte` | 1 byte | Slot do personagem para o novo personagem. |
| HairColor | `ushort` | 2 bytes | Cor de cabelo pedida. |
| HairStyle | `ushort` | 2 bytes | Estilo de cabelo pedido. |
| JobClass | `uint` | 4 bytes | ID da classe de job inicial. Verificado: o Hercules o lê com `RFIFOL(fd, 31)`, portanto tem 4 bytes, não uma word. |
| Sex | `byte` | 1 byte | Valor do sexo do personagem. |

**Serialização:** escreve 36 bytes na ordem da tabela; os bytes de texto não usados são zero.
