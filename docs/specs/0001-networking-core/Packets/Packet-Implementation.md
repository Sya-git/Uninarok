# Implementação de pacotes

Regras normativas para definições de pacotes. Referenciado em `plan.md` §4.6 da SPEC-0001. Alvo: Hercules, `PACKETVER 20220406`.

## Formato no wire

- Todos os valores são little-endian.
- Todo pacote começa com um ID `ushort`.
- `Size` é o comprimento **total** do pacote em bytes, **incluindo o cabeçalho**.
  - `Size >= 2`: comprimento fixo. O cabeçalho é o ID de 2 bytes.
  - `Size == -1`: comprimento variável. O cabeçalho é o ID de 2 bytes seguido de um comprimento **total** `ushort` (que inclui esses 4 bytes de cabeçalho).
  - `Size` igual a `0`, `1` ou abaixo de `-1` é inválido.
- O payload entregue a um construtor de pacote recebido **exclui** o cabeçalho.
- Um `Size` errado dessincroniza toda a conexão (o receptor consome exatamente `Size` bytes), então os tamanhos são verificados contra o Hercules por teste (veja "Verificação").

## Registro

- Um pacote por arquivo, um `readonly struct`.
- Registre com `[InPacket(id, size)]` ou `[OutPacket(id, size)]`. Os structs `[InPacket]` são entradas do source generator, que produz o router. Os comprimentos de frame vêm da tabela de tamanhos do Hercules, e um teste confere cada `Size` declarado contra ela.
- Os IDs de pacote são valores `ushort` em `Uninarok.Networking.Packets.PacketIds`. O generator falha o build em IDs duplicados por direção.
- `Size` é um campo `const` no struct.

## Pacotes recebidos

- O construtor recebe um payload `ReadOnlySpan<byte>` e lê os campos na ordem do wire com `PacketReader`.
- O construtor deve consumir todo o payload. Use `reader.Skip(n)` para regiões reservadas ou desconhecidas, de modo que `Remaining == 0` no final. Os testes garantem isso.
- O span só é válido durante a chamada. Nunca o armazene. Copie para campos.
- Um payload malformado lança `PacketFormatException` (caminho raro). Os handlers nunca veem um struct pela metade.
- Os handlers recebem o struct por `in` e não devem retê-lo além da chamada.

## Pacotes enviados

- Implemente `IOutgoingPacket`:
  - `int WireSize { get; }`: total exato de bytes (pacotes fixos: `Size`; pacotes variáveis: cabeçalho + payload, calculado sem alocar).
  - `void Serialize(Span<byte> destination)`: escreve **exatamente** `WireSize` bytes com `PacketWriter`: o ID, depois o campo de comprimento se for variável (valor = `WireSize`), depois os campos.
- Envie com `INetworkClient.Send(in packet)`. Nunca construa `byte[]` ou `Memory<byte>`, e nunca retorne um buffer de `Serialize`.
- `Serialize` não deve lançar exceção para valores de campo válidos. Um campo de texto maior que seu tamanho no wire é truncado pelo writer, nunca estourado.

## Campos de texto

- **Regiões binárias não são texto.** Blocos reservados e valores empacotados são lidos como bytes. Somente campos de texto documentados usam `FixedString*`.
- **Nunca** use `string`. Use `FixedString32Bytes` (ou o menor `FixedString*` que comporte o máximo do wire).
- A capacidade de um `FixedString` é 3 bytes a menos que o nome do tipo (por exemplo, `FixedString32Bytes` comporta 29 bytes). Escolha o tipo a partir do máximo do wire. Um teste falha se um campo do wire for maior que seu tipo.
- No wire, o texto termina no primeiro `'\0'`. Os bytes depois dele, até o tamanho do campo, são ignorados na leitura e preenchidos com zero na escrita.
- A codificação do texto no wire é Windows-1252 por padrão (decidido na `spec.md` seção 6). `FixedString*` é UTF-8, então qualquer conversão acontece apenas nos helpers de texto compartilhados, nunca dentro de pacotes individuais.
- Converta para `string` apenas em código que precise de uma (UI), nunca em um pacote nem em um handler por pacote.

## Arrays e registros repetidos

- Pacotes hot (veja `Frequency`) não devem conter arrays, listas nem `string`. Use campos inline fixos, ou exponha os registros um por vez.
- Pacotes cold (aceite de login, lista de personagens, informações do mapa) podem alocar um array durante a decodificação. Declare isso no doc do pacote.

## O QUE NÃO FAZER

- Sem `string`, `List<T>`, LINQ, closures, boxing, `ToString()` ou interpolação de string dentro de um pacote ou de sua serialização.
- Sem logging dentro do código do pacote.
- Sem pacotes `ref struct` (eles não passam pelo dispatcher genérico).
- Sem ler ou escrever fora do payload do próprio pacote.

## Documentação por pacote

Cada pacote tem um documento ao lado da descrição do seu código. Campos obrigatórios do cabeçalho:

| Campo | Valores |
|---|---|
| Direction | Cliente para servidor / Servidor para cliente, e o servidor (login, char, map) |
| Hercules packet name | por exemplo `ZC_ACCEPT_ENTER2` |
| Packet ID | `0x....` |
| Declared size | total de bytes incluindo o cabeçalho, ou `-1` |
| **Status** | `documented` (apenas spec), `implemented` (struct e testes existem), `verified` (conferido contra o Hercules e uma captura real) |
| **Frequency** | `hot` (por frame ou por entidade), `warm` (ocasional durante o jogo), `cold` (login, carregamento, raro) |
| **Verified** | data e fonte (arquivo/linha do Hercules ou nome da captura), ou `no` |
| **Allocates** | `no`, ou o motivo (apenas pacotes cold) |

Seguido da tabela de campos (nome, tipo no wire, tamanho, descrição) e de uma nota de parsing.

## Verificação (obrigatória para todo pacote implementado)

1. **Teste de tamanho:** o `Size` declarado é igual ao tamanho do Hercules para PACKETVER 20220406 (`PacketSizeTests`, fixture `Fixtures/hercules-packetlen-20220406.json`).
2. **Teste de decodificação:** um payload de amostra conhecido decodifica com `Remaining == 0` e os valores de campo esperados (`PacketDecodeTests`).
3. **Teste de serialização (enviados):** a saída é igual aos bytes de referência (golden bytes) esperados e tem comprimento `WireSize`.
4. **Teste de alocação (pacotes hot):** decodificar e serializar aloca 0 bytes.

## Tipos de dados compartilhados

Valores usados por mais de um pacote (`AccountSex`, `CharInfo`, `UninarokPosition`, `UninarokMoveData`, `HotkeyEntry`) são documentados em `docs/data/` e ficam em `Assets/Scripts/Networking/Runtime/Data/` (`Uninarok.Networking.Data`). Os docs de pacote linkam para eles com o tipo do campo definido como o nome do tipo de dados. Nunca redefina um dentro de um pacote.

## Manutenção da documentação

O código do pacote e seu doc mudam no mesmo commit. Os tipos no wire nos docs são tipos C# (`ushort`, `uint`, `short`, `byte`), não nomes de C.

## Cobertura

- [`INDEX.md`](INDEX.md): todo pacote documentado (um doc cada).
- [`CATALOG.md`](CATALOG.md): todo outro pacote do servidor de mapa que o Hercules define para 20220406 (gerado por máquina; promova uma entrada a um doc quando uma funcionalidade precisar dela).

## Fatos verificados

Todos os IDs e tamanhos nos docs foram conferidos contra a tabela de tamanhos do Hercules 2026.09 e, para pacotes do servidor de mapa, contra `packets_shuffle_main.h` (que sobrescreve `packets.h` para esta versão). Pontos fáceis de errar:

- O keepalive do mapa é `HEARTBEAT_REQUEST` (`0x0360`, 6 bytes), respondido por `SERVER_HEARTBEAT_RESPONSE` (`0x007F`). `0x0187` é o ping do **servidor de personagem** (`CHARACTER_SERVER_PING`); `0x0188` é um pacote não relacionado.
- `REQUEST_ENTER_MAP` tem 23 bytes com `Reserved` nos offsets 14 a 17.
- `MAP_ENTRY_ACCEPTANCE` tem exatamente 6 bytes (cabeçalho mais ID); ler o ID deixa `Remaining == 0`.
- `MAP_ENTER_REQUEST_REFUSED` tem 3 bytes.
- As recusas de login vêm como `LOGIN_SERVER_NOTICE` (`0x0081`, 3 bytes), `LOGIN_REFUSAL` (`0x006A`, 23), `REFUSE_LOGIN_3` (`0x0B02`, 26) ou `REFUSE_LOGIN_R2` (`0x083E`, 26, rAthena, mesmo layout do `0x0B02`). O `0x0081` também chega dos servidores de personagem e de mapa e encerra a sessão (`ReasonSource.ServerNotice`); os outros três são recusas de login.
- `0x0368` é `REQUEST_UNIT_NAME`; seu payload é um ID de unidade, não uma versão de pacote.
- `MAP_ENTER_REQUEST_ACCEPTED.Port` é `ushort`; `DnsHost` precisa de um tipo que comporte 127 caracteres (`FixedString512Bytes`).
- `MAP_ENTRY_REFUSAL` (0x0074) e `CHARACTER_CREATION_FAILED` (0x006E) têm 3 bytes; `CREATE_CHARACTER.JobClass` tem 4 bytes (`char.cpp` o lê com `RFIFOL`); `ACCEPT_LOGIN` tem uma região reservada fixa de 128 bytes (`Skip(128)`).
