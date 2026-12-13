# CharInfo

- **Kind:** Estrutura de dados de personagem compartilhada
- **Serialized size:** 175 bytes (PACKETVER 20220406)
- **Description:** Identidade, progressão, status, aparência, slot e dados de estado do personagem. Usada por vários pacotes do servidor de personagens e pelo código de jogabilidade.

Os campos são serializados e lidos na ordem a seguir. Todos os campos inteiros usam a codificação little-endian do leitor de pacotes. Strings fixas ocupam sua largura completa no fio; os bytes zero são omitidos na conversão para `FixedString32Bytes`.

| Field | Wire type | Size | Description |
|---|---:|---:|---|
| CharId | `int` | 4 bytes | Identificador do personagem. |
| BaseExp | `ulong` | 8 bytes | Pontos de experiência base; lido como duas palavras de 32 bits. |
| Zeny | `int` | 4 bytes | Valor da moeda do personagem. |
| JobExp | `ulong` | 8 bytes | Pontos de experiência de job; lido como duas palavras de 32 bits. |
| JobLevel | `int` | 4 bytes | Nível de job. |
| Opt1 | `int` | 4 bytes | Valor de status/opção; o significado não é especificado neste tipo. |
| Opt2 | `int` | 4 bytes | Valor de status/opção; o significado não é especificado neste tipo. |
| Option | `int` | 4 bytes | Flags/valor de opção do personagem. |
| Karma | `int` | 4 bytes | Valor de karma. |
| Manner | `int` | 4 bytes | Valor de manner. |
| StatusPoint | `short` | 2 bytes | Pontos de status não gastos. |
| Hp | `long` | 8 bytes | HP atual. |
| MaxHp | `long` | 8 bytes | HP máximo. |
| Sp | `long` | 8 bytes | SP atual. |
| MaxSp | `long` | 8 bytes | SP máximo. |
| DefaultWalkSpeed | `short` | 2 bytes | Velocidade de caminhada padrão. |
| Class | `short` | 2 bytes | Valor da classe do personagem. |
| Hair | `short` | 2 bytes | Valor do estilo de cabelo. |
| Body | `short` | 2 bytes | Valor do corpo. |
| Weapon | `short` | 2 bytes | Aparência/valor da arma; a fonte marca este campo para verificação. |
| BaseLevel | `short` | 2 bytes | Nível base. |
| SkillPoint | `short` | 2 bytes | Pontos de skill não gastos. |
| LookHeadBottom | `short` | 2 bytes | Valor de aparência do acessório de cabeça inferior. |
| LookShield | `short` | 2 bytes | Valor de aparência do escudo. |
| LookHeadTop | `short` | 2 bytes | Valor de aparência do acessório de cabeça superior. |
| LookHeadMid | `short` | 2 bytes | Valor de aparência do acessório de cabeça médio. |
| HairColor | `short` | 2 bytes | Valor da cor do cabelo. |
| ClothesColor | `short` | 2 bytes | Valor da cor da roupa. |
| Name | fixed byte string | 24 bytes | Nome do personagem. |
| Str | `byte` | 1 byte | Força. |
| Agi | `byte` | 1 byte | Agilidade. |
| Vit | `byte` | 1 byte | Vitalidade. |
| Int | `byte` | 1 byte | Inteligência. |
| Dex | `byte` | 1 byte | Destreza. |
| Luk | `byte` | 1 byte | Sorte. |
| Slot | `byte` | 1 byte | Slot do personagem. |
| (ignorado) | `byte` | 1 byte | Não faz parte do slot: pulado na leitura e gravado como zero na escrita. |
| Rename | `ushort` | 2 bytes | Valor de flag/contagem de renomeação. |
| MapName | fixed byte string | 16 bytes | Nome do mapa do personagem. |
| DeleteName | `int` | 4 bytes | Valor relacionado à exclusão; a semântica exata não é especificada neste tipo. |
| LookRobe | `int` | 4 bytes | Valor de aparência da capa. |
| SlotChangeEnabled | `int` | 4 bytes | Valor de disponibilidade de troca de slot. |
| RenameEnabled | `int` | 4 bytes | Valor de disponibilidade de renomeação. |
| Sex | `byte` | 1 byte | Valor de sexo do personagem; veja [`AccountSex.md`](AccountSex.md) para os valores correspondentes do enum compartilhado. |

**Size check:** As larguras dos campos somam 175 bytes. Este tipo não tem ID de pacote próprio; é embutido em pacotes como `CHARACTER_DATA` e `CHARACTER_CREATION_SUCCESS`.

**Os dois bytes do slot:** o Hercules escreve o slot como um valor de 2 bytes (`WBUFW(buf,104)`, o segundo byte é zero). O rAthena, para `PACKETVER >= 20081217`, escreve `CharNum` em 1 byte e `hairColor` no byte seguinte (`CHARACTER_INFO`, `src/common/packets.hpp`). Ler só o primeiro byte funciona nos dois servidores.

**Version dependence and correction (2026-11-17):** o tamanho deste registro depende de `PACKETVER` (`char_mmo_char_tobuf`, `src/char/char.cpp`). O layout de 155 bytes que este documento descreveu inicialmente tem `Hp`/`MaxHp` de 4 bytes e `Sp`/`MaxSp` de 2 bytes; é o layout de um servidor compilado para uma versão mais antiga. A partir de `PACKETVER_MAIN_NUM >= 20201007`, que inclui 20220406, o Hercules escreve os quatro como valores de 8 bytes, resultando em 175 bytes. Isso foi descoberto contra um servidor real compilado para 20220406 (a lista de personagens veio como registros de 175 bytes) e confirmado no código-fonte do Hercules: `MAX_CHAR_BUF` é 175.
