# PLAN-0001: Networking Core

| | |
|---|---|
| **Implementa** | [spec.md](spec.md) (SPEC-0001) |
| **Status** | Implemented |
| **Público** | Arquitetos, desenvolvedores sênior, agentes de IA |

> Este arquivo define **como**. Os IDs de requisito (`FR-n`) se referem à `spec.md`. Os IDs de pacote, tamanhos e layouts de campos vêm da referência de pacotes ([`Packets/`](Packets/Packet-Implementation.md)), que é normativa para o seu tópico.

## 1. Restrições e premissas

- Unity 6 (6000.x), recursos da linguagem C# 9 disponíveis na Unity (`new()` com tipo alvo, parâmetros `in`, `readonly struct`), perfil .NET Standard 2.1.
- **Regra de threading:** as threads de socket nunca chamam código do jogo. Enquadramento, despacho, fluxo, managers e toda a API `UnityEngine` rodam na thread principal.
- Enquadramento do Hercules: ID de pacote `ushort` little-endian, depois um comprimento total fixo ou (variável) um comprimento total `ushort` que inclui o cabeçalho de 4 bytes.
- Contrato de comprimento: `-1` variável, `-2` desconhecido, `>= 2` comprimento total fixo incluindo o cabeçalho. `0`, `1` e valores abaixo de `-1` nunca aparecem em uma tabela (o gerador da tabela os rejeita).
- O payload entregue ao construtor de um pacote recebido **exclui** os campos de ID e de comprimento.
- Dependências: Unity Test Framework (NUnit) e `com.unity.collections` (`FixedString*`). Ambos são pacotes oficiais da Unity já resolvidos no projeto; tornam-se dependências diretas em `Packages/manifest.json`. `System.Buffers.Binary` da BCL. Nenhuma biblioteca de terceiros. Ferramentas de build fora da Unity (não distribuídas): o projeto gerador usa `Microsoft.CodeAnalysis.CSharp` 4.5.0 (o editor compila com Roslyn 5.6, que resolve uma referência 4.x), e seu projeto de testes (`Tools/Uninarok.Networking.Generator.Tests`) usa NUnit, `NUnit3TestAdapter` e `Microsoft.NET.Test.Sdk` (D18).
- **Política de GC (FR-6):** a thread principal não aloca nada por pacote em regime estável, em nenhuma direção. O GC da Unity é global e stop-the-world (o modo incremental o suaviza), então as alocações nas threads de socket também importam. Veja §4.10.

## 2. Arquitetura

Satisfaz FR-5, FR-20.

```
 threads de socket                  thread principal (Unity)
┌───────────────┐ bytes  ┌──────────────────────────────────────────────────────────┐
│ TcpConnection │───────▶│ NetworkClient : MonoBehaviour, INetworkClient            │
│ thread leitura│ Append │  Update():                                               │
│ thread escrita│◀───────│   1. concluir connect pendente → Connected / Disconnected │
└───────────────┘ outbox │   2. framer.Process(max) ──▶ GeneratedPacketRouter       │
                         │                               └▶ PacketDispatcher         │
                         │   3. fechada e drenada  → Disconnected(role, CloseInfo)   │
                         │   4. Flow.Tick()                                          │
                         └──────────────▲──────────────────────────▲───────────────┘
                                        │ INetworkClient           │ cria, executa tick
                                        │ (Connect, Send, Subscribe, eventos)
              ┌─────────────────────────┴───────┐         ┌───────┴────────┐
              │ LoginManager  CharacterManager  │◀────────│  NetworkFlow   │
              │ ZoneManager    (C# puro)        │comandos │ máq. estados,  │
              │ protocolo de um servidor cada   │ eventos │ timeouts,      │
              └─────────────────────────────────┘────────▶│ SessionContext │
                                                          └───────▲────────┘
                                         jogo / UI / DevAutoLogin │ comandos, StateChanged
```

- **`NetworkClient`** é o único `MonoBehaviour` e o único tipo que possui um `TcpConnection`. É puro transporte mais agendamento: conectar, bombear os pacotes recebidos uma vez por frame, enviar, reportar o fechamento. Também atua como composition root: constrói o dispatcher, o router e o `NetworkFlow`, e executa o tick do flow depois do pump para que as respostas recebidas neste frame sejam vistas antes de os prazos serem verificados.
- Os **Managers** (`LoginManager`, `CharacterManager`, `ZoneManager`) são classes C# simples, uma por servidor. Cada um conhece apenas o protocolo do seu servidor: quais pacotes enviar, quais tratar, o que escrever em `SessionContext`. Dependem de `INetworkClient`, nunca de `TcpConnection`, e reportam os resultados ao flow por eventos. Não mudam de estado nem abrem conexões.
- **`NetworkFlow`** é o orquestrador: possui a máquina de estados, todos os prazos, a passagem entre servidores (qual conexão abrir, qual manager está ativo) e o `SessionContext`. O jogo fala apenas com o flow.
- Uma conexão fica ativa por vez. Abrir a conexão do próximo servidor substitui a anterior.

## 3. Assemblies e organização de arquivos

Satisfaz FR-17, FR-20.

Raiz: `Uninarok-client/Assets/Scripts/Networking/`.

| Caminho | Conteúdo | Assembly |
|---|---|---|
| `Core/Wire/` | `PacketReader`, `PacketWriter`, `PacketFormatException` | `Uninarok.Networking.Core` (`noEngineReferences: true`, `allowUnsafeCode: false`) |
| `Core/Framing/` | `IPacketLengthTable`, `IPacketRouter`, `IInboundSink`, `PacketFramer` | Core |
| `Core/Dispatch/` | `PacketHandler<T>`, `PacketDispatcher` | Core |
| `Core/Transport/` | `TcpConnection`, `ConnectionRole`, `CloseReason`, `CloseInfo`, `IOutgoingPacket` | Core |
| `Core/Protocol/` | `InPacketAttribute`, `OutPacketAttribute`, `HerculesPacketTable.g.cs` (gerado, §4.8) | Core |
| `Runtime/Text/` | `WireText` (leitura/escrita de `FixedString*`, tabela Windows-1252) | `Uninarok.Networking` (referencia Core, `Unity.Collections`) |
| `Runtime/Data/` | `AccountSex`, `CharInfo`, `UninarokPosition`, `UninarokDirection`, `UninarokMoveData` (um por `docs/data/*.md`; `UninarokDirection` é descrito em `UninarokPosition.md`) | `Uninarok.Networking` |
| `Runtime/Packets/` | `PacketIds`, `ProtocolInfo` (`PacketVersion`, tipo de cliente padrão), `In/{Login,Character,Map}/*.cs`, `Out/{Login,Character,Map}/*.cs`, um struct por arquivo | `Uninarok.Networking` |
| `Runtime/Packets/Generator/` | `Uninarok.Networking.Generator.dll` (source generator Roslyn, label de asset `RoslynAnalyzer`, excluído de todas as plataformas) | aplica-se a `Uninarok.Networking` e aos assemblies que o referenciam |
| `Runtime/Client/` | `INetworkClient`, `NetworkClient`, `ConnectionStatus`, `Subscriptions`, `NetLog`, `NetProfiling`, `CaptureTee`, `IClock`, `UnityClock`, `NetworkSettings` | `Uninarok.Networking` |
| `Runtime/Flow/` | `NetworkFlow`, `FlowState`, `FailureCode`, `FlowFailure`, `SessionContext`, `ServerEndpoint`, `CharacterSlots`, `MapEndpoint`, `MapEntry`, `CharacterDraft` | `Uninarok.Networking` |
| `Runtime/Managers/` | `IServerManager`, `LoginManager`, `CharacterManager`, `ZoneManager`, `LoginRefusal`, `PinState` | `Uninarok.Networking` |
| `Runtime/Dev/` | `DevAutoLogin`, `DevAutoLoginDriver`, `DevCredentials`, `NetworkProbe` (medição no player: `-uninarok-probe baseline\|network\|threads`); todo arquivo inteiramente dentro de `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` | `Uninarok.Networking` |
| `Editor/` | `HerculesPacketTableGenerator` (item de menu, §4.8) | `Uninarok.Networking.Editor` (somente Editor) |
| `Uninarok-client/Assets/Tests/EditMode/Networking/` | testes, `Fixtures/`, `Captures/*.bin` + `*.expected.txt` | `Uninarok.Networking.Tests` (EditMode; referencia Core e `Uninarok.Networking`) |
| `Tools/Uninarok.Networking.Generator/` (raiz do repo) | Projeto-fonte do gerador Roslyn (`netstandard2.0`, versão de `Microsoft.CodeAnalysis.CSharp` suportada pelo editor Unity em uso); a saída do build é copiada para `Runtime/Packets/Generator/` | fora da Unity |
| `Tools/Uninarok.Networking.Generator.Tests/` (raiz do repo) | Projeto NUnit (`net10.0`) que compila o `Core` a partir do código-fonte e executa o gerador em memória (`CSharpGeneratorDriver`) sobre compilações de teste; rode com `dotnet test` | fora da Unity |

`Uninarok.Networking` declara `InternalsVisibleTo("Uninarok.Networking.Tests")`. Os namespaces seguem as pastas: `Uninarok.Networking.Core.*`, `Uninarok.Networking.Text`, `Uninarok.Networking.Data`, `Uninarok.Networking.Packets.*`, `Uninarok.Networking.Client`, `Uninarok.Networking.Flow`, `Uninarok.Networking.Managers`.

## 4. Contratos dos componentes

### 4.1 Primitivas de wire — `PacketReader`, `PacketWriter` (Core)
Satisfaz FR-6, FR-18.

```csharp
namespace Uninarok.Networking.Core.Wire
{
    public ref struct PacketReader
    {
        public PacketReader(ReadOnlySpan<byte> payload);
        public int Remaining { get; }
        public byte ReadByte();
        public ushort ReadUInt16();  public short ReadInt16();
        public uint ReadUInt32();    public int ReadInt32();
        public void ReadBytes(Span<byte> destination);
        public ReadOnlySpan<byte> ReadSpan(int count);   // view, válida apenas enquanto o payload for válido
        public void Skip(int count);
        public void EnsureConsumed();                    // lança PacketFormatException se sobrarem bytes: os construtores de pacotes recebidos a chamam por último
    }
    public ref struct PacketWriter
    {
        public PacketWriter(Span<byte> destination);
        public int Position { get; }
        public void WriteByte(byte v);   public void WriteUInt16(ushort v); public void WriteInt16(short v);
        public void WriteUInt32(uint v); public void WriteInt32(int v);
        public void WriteBytes(ReadOnlySpan<byte> v);
        public void Skip(int count);                      // escreve zeros
    }
    public sealed class PacketFormatException : Exception
    {
        public PacketFormatException(string message);
    }
}
```

Todas as leituras e escritas são little-endian (`BinaryPrimitives`) e com verificação de limites. O estouro lança `PacketFormatException`; esse caminho aloca, o que é aceitável porque encerra o pacote. O caminho feliz não aloca nada.

### 4.2 Texto no wire — `WireText` (Runtime)
Satisfaz FR-6.

```csharp
namespace Uninarok.Networking.Text
{
    public static class WireText
    {
        public static void Read(ref PacketReader r, int wireBytes, ref FixedString32Bytes value);   // uma sobrecarga por tamanho de FixedString em uso
        public static void Write(ref PacketWriter w, int wireBytes, in FixedString32Bytes value);
        // ... FixedString64Bytes, FixedString128Bytes, FixedString512Bytes
    }
}
```

- A leitura consome exatamente `wireBytes`, termina o texto no primeiro NUL e converte Windows-1252 para UTF-8 com uma tabela de 256 entradas escrita à mão (0x00–0x7F identidade, 0x80–0x9F conforme a tabela do Windows-1252, 0xA0–0xFF para U+00A0–U+00FF). A escrita faz o inverso; caracteres sem mapeamento viram `?`; texto maior que `wireBytes - 1` é truncado, e o restante é preenchido com zeros.
- A codificação é a constante única `WireText.Encoding` (spec §6). Alterá-la significa trocar a tabela, e em nenhum outro lugar.
- Um teste estático garante, para todo campo de pacote que usa `WireText`, que a capacidade do tipo (nome do tipo menos 3 bytes) comporta a pior expansão UTF-8 de `wireBytes - 1` caracteres, ou que o campo documenta que o truncamento é aceito.

### 4.3 Enquadramento de pacotes — `PacketFramer` (Core)
Satisfaz FR-1, FR-2, FR-3, FR-5, FR-6, FR-17, FR-19.

```csharp
namespace Uninarok.Networking.Core.Framing
{
    public interface IPacketLengthTable
    {
        int GetLength(ushort packetId);                             // -1 variável, -2 desconhecido, >=2 fixo
    }
    public interface IPacketRouter
    {
        bool Route(ushort packetId, ReadOnlySpan<byte> payload);    // false = não tratado (pulado pelo tamanho). Span válido apenas durante a chamada
    }
    public interface IInboundSink
    {
        bool Append(ReadOnlySpan<byte> data);                       // QUALQUER thread. false = limite do buffer excedido
    }

    public sealed class PacketFramer : IInboundSink
    {
        public const int DefaultMaxBufferedBytes = 4 * 1024 * 1024;
        public PacketFramer(IPacketLengthTable lengths, IPacketRouter router, int maxBufferedBytes = DefaultMaxBufferedBytes);

        public bool   IsFaulted   { get; }                          // thread principal
        public string FaultReason { get; }                          // motivo + até 32 próximos bytes em hex

        public bool Append(ReadOnlySpan<byte> data);                // QUALQUER thread
        public void SkipNextBytes(int count);                       // PRINCIPAL. Chame ANTES de enviar a requisição que provoca os bytes
        public int  Process(int maxPackets);                        // PRINCIPAL. Retorna os pacotes enquadrados (roteados ou pulados). 0 após falha ou parada
        public void Stop();                                         // PRINCIPAL. Process retorna após o pacote atual; chamadas posteriores retornam 0
    }
}
```

**Double buffer (D1).** A thread de socket anexa a um `_inbox` protegido por lock. `Process` toma o lock apenas para mover o inbox para um buffer `_work` exclusivo da thread principal (compactando antes), e então analisa o `_work` **sem nenhum lock**, de modo que o despacho nunca bloqueia a thread de socket. Os dois buffers começam com 32 KB e crescem por dobra até `maxBufferedBytes`; `Append` retorna `false` acima do limite.

**Algoritmo (por chamada a `Process`):**
1. Se estiver em falha ou parado, retorne 0. Drene o inbox para `_work`.
2. Faça um loop enquanto `processed < maxPackets` e não parado:
   1. Se `_skip > 0`: consuma `min(_skip, available)`; se `_skip` ainda for > 0, interrompa; senão continue. *(Executa antes de qualquer análise de cabeçalho: FR-3.)*
   2. Se `available < 2`, interrompa. Leia `id` (LE). Se `id == 0`, falha `"Packet ID 0"`.
   3. `len = lengths.GetLength(id)`. Se `-2`, falha `"Unknown packet 0x{id:X4}"`. Se `len` não for `-1` e `len < 2`, falha `"Invalid table length"`.
   4. Se `-1`: se `available < 4`, interrompa; `len = u16 @ +2`; se `len < 4`, falha `"Bad length"`; o cabeçalho tem 4 bytes. Caso contrário, o cabeçalho tem 2 bytes.
   5. Se `available < len`, interrompa (aguarde mais dados).
   6. `payload = work[read + header .. read + len]`. **Avance `_read += len` primeiro**, depois `router.Route(id, payload)`. Um retorno `false` significa que o ID está na tabela mas não tem handler: ele é pulado (FR-19) e rastreado apenas sob `UNINAROK_NET_TRACE`. `processed++`.
3. Se `_read == _write`, zere ambos.

Uma falha armazena `FaultReason` e interrompe a análise. **Sem ressincronização (D3):** sem comprimentos confiáveis, um stream TCP não pode ser realinhado com segurança, então o dono fecha a conexão.

**Regras:** o framer não faz logging (o Core não tem referência à engine). `Route` não deve chamar `Process`. Se `Route` lançar exceção, o estado do framer já está consistente; a exceção se propaga ao chamador (o `NetworkClient` a captura, §4.7). `Stop` existe para que um handler que substitui a conexão no meio do pump (por exemplo, o flow saindo do servidor de login) impeça que pacotes posteriores da conexão antiga sejam despachados.

### 4.4 Transporte — `TcpConnection` (Core)
Satisfaz FR-2, FR-6, FR-7, FR-8.

```csharp
namespace Uninarok.Networking.Core.Transport
{
    public enum ConnectionRole { Login, Character, Map }
    public enum CloseReason    { LocalDispose, RemoteClosed, Error, ProtocolFault, ConnectFailed }
    public sealed class CloseInfo                                    // imutável
    {
        public CloseInfo(CloseReason reason, string message);
        public CloseReason Reason { get; }
        public string Message { get; }
    }

    // Implementada por todo pacote enviado (um readonly struct). Usada apenas como genérico com constraint: nunca sofre boxing.
    public interface IOutgoingPacket
    {
        int  WireSize { get; }                       // total exato de bytes: ID + campo de comprimento (se variável) + payload
        void Serialize(Span<byte> destination);      // escreve exatamente WireSize bytes; não deve alocar
    }

    public sealed class TcpConnection : IDisposable
    {
        public static Task<TcpConnection> ConnectAsync(string host, ushort port, ConnectionRole role,
                                                       IInboundSink sink, CancellationToken token);  // uso único; pode alocar
        public ConnectionRole Role { get; }
        public bool      IsClosed { get; }           // Closure != null
        public CloseInfo Closure  { get; }           // null até fechar; o primeiro fechamento vence

        // Qualquer thread (na prática a principal). Nunca bloqueia em I/O. Nunca lança exceção por causa do estado da conexão.
        // true = enfileirado (NÃO "enviado"). false = não enfileirado (fechada, ou limite do backlog atingido → conexão fechada).
        public bool Send<T>(in T packet) where T : struct, IOutgoingPacket;
        public bool Send(ReadOnlySpan<byte> rawPacket);

        public void Close(CloseReason reason, string message);   // qualquer thread; idempotente
        public void Dispose();                                    // Close(LocalDispose, null) + liberação; idempotente
    }
}
```

**Connect.** `ConnectAsync` resolve o host, conecta um `TcpClient` com `NoDelay = true`, respeita o token (no cancelamento, descarta o socket e lança `OperationCanceledException`), e então inicia as duas threads abaixo. Usa `ConfigureAwait(false)` em todo o código; nunca toca em APIs da Unity.

**Caminho de recebimento.** Thread dedicada `Uninarok.Net.{role}.Read`:

```csharp
private void ReadLoop()
{
    var buf = new byte[32 * 1024];                            // alocado uma vez por conexão
    try
    {
        while (true)
        {
            int n = _socket.Receive(buf, 0, buf.Length, SocketFlags.None);
            if (n == 0) { Close(CloseReason.RemoteClosed, "Server closed the connection"); return; }
            if (!_sink.Append(new ReadOnlySpan<byte>(buf, 0, n))) { Close(CloseReason.ProtocolFault, "Receive buffer overflow"); return; }
        }
    }
    catch (Exception) when (_closure != null) { }             // nosso próprio shutdown
    catch (Exception e) { Close(CloseReason.Error, e.Message); }
}
```

**Caminho de envio (D7, D9).** Imagem espelhada do caminho de recebimento: uma outbox preenchida sob um lock curto e um buffer pertencente ao writer, trocados sob o lock e escritos sem nenhum lock.

```csharp
private readonly object _outLock = new();
private byte[] _outbox   = new byte[16 * 1024];
private byte[] _writeBuf = new byte[16 * 1024];
private int  _outLength;
private bool _writerIdle = true;                              // protegido por _outLock
private readonly AutoResetEvent _outSignal = new(false);
private const int MaxSendBacklogBytes = 1024 * 1024;

public bool Send<T>(in T packet) where T : struct, IOutgoingPacket
{
    int size = packet.WireSize;
    if (size <= 0) return true;                               // vazio: no-op
    bool overflow = false;
    lock (_outLock)
    {
        if (_closure != null) return false;
        if (_outLength + size > MaxSendBacklogBytes) overflow = true;
        else
        {
            if (_outLength + size > _outbox.Length) Array.Resize(ref _outbox, Grow(_outLength + size)); // raro, amortizado
            packet.Serialize(new Span<byte>(_outbox, _outLength, size));   // se isto lançar exceção, _outLength não avança
            _outLength += size;
            if (_writerIdle) { _writerIdle = false; _outSignal.Set(); }
        }
    }
    if (overflow) { Close(CloseReason.Error, "Send backlog exceeded"); return false; }
    return true;
}

private void WriteLoop()                                      // thread dedicada "Uninarok.Net.{role}.Write"
{
    try
    {
        while (true)
        {
            _outSignal.WaitOne();
            if (_closure != null) return;
            while (true)
            {
                int n;
                lock (_outLock)
                {
                    if (_outLength == 0) { _writerIdle = true; break; }
                    (_outbox, _writeBuf) = (_writeBuf, _outbox);
                    n = _outLength; _outLength = 0;
                }
                for (int sent = 0; sent < n; )
                    sent += _socket.Send(_writeBuf, sent, n - sent, SocketFlags.None);
            }
        }
    }
    catch (Exception) when (_closure != null) { }
    catch (Exception e) { Close(CloseReason.Error, e.Message); }
}
```

- **Semântica de `Send`:** `true` significa enfileirado. Um pacote é confirmado inteiro ou nada (contabilizado apenas depois que `Serialize` tem sucesso), então não há pacotes parciais, e a ordem é igual à ordem das chamadas, inclusive entre threads. Um `Serialize` que lança exceção é um erro de programação: ele se propaga e deixa a outbox intacta.
- **Limite do backlog:** o tráfego do cliente é minúsculo. Mais de 1 MiB não enviado significa que o servidor parou de ler, então a conexão fecha com `Error` em vez de crescer sem limite.
- **Flag de ociosidade:** o sinal é emitido apenas na transição ocioso → ocupado, sob o lock do buffer: sem despertar perdido, sem sinais redundantes.
- **Fechamento (D6):** `_closure` é definido uma única vez com `Interlocked.CompareExchange(ref _closure, info, null)`. Todo caminho de fechamento (leitura de 0 bytes, erro de I/O, estouro do sink, estouro do backlog, `Close`, `Dispose`) passa por `Close`, que também chama `_outSignal.Set()` para acordar o writer.
- **Shutdown silencioso (FR-7):** as exceções lançadas enquanto `_closure != null` são engolidas pelos filtros acima; qualquer outra exceção vira `Close(Error, message)`.
- **Acordar threads bloqueadas (D17):** `Close` chama `socket.Shutdown(SocketShutdown.Both)` e depois fecha o socket (`TcpClient.Dispose`), ambos dentro de try/catch. Medido na Unity 6000.7.0b7 (Mono, editor Windows): `Shutdown` sozinho **não** acorda uma thread bloqueada em `Receive`; fechar o handle acorda, e o leitor vê uma `SocketException`. Essa exceção é engolida pelo filtro de shutdown silencioso porque `_closure` já está definido antes de o socket ser fechado. Uma thread que toque o socket fechado depois recebe `ObjectDisposedException` ou `SocketException`, tratada pelo mesmo filtro. Apenas o `_outSignal` (o `AutoResetEvent`) ainda é descartado pela última thread a sair (`Interlocked.Decrement` em um contador de threads vivas), de modo que o writer nunca espera em um handle descartado.
- **Alocação:** `Send<T>` é genérico sobre um struct, então não há boxing. `AutoResetEvent.Set()`, `Socket.Send` e `Socket.Receive` não alocam. Um struct não `readonly` passado por `in` pode ser copiado defensivamente na pilha (não é GC).
- **Captura de trace (opcional, `UNINAROK_NET_TRACE`):** o `NetworkClient` envolve o sink com um tee que anexa os bytes recebidos a `Application.persistentDataPath/captures/{role}-{yyyyMMdd-HHmmss}.bin` para fixtures de replay (o Core continua sem dependência da engine; o tee fica no Runtime).

### 4.5 Despacho — `PacketDispatcher` (Core)
Satisfaz FR-4, FR-6, FR-9.

```csharp
namespace Uninarok.Networking.Core.Dispatch
{
    public delegate void PacketHandler<T>(in T packet) where T : struct;

    public sealed class PacketDispatcher
    {
        public PacketDispatcher(Action<Exception> onHandlerError);
        public void Subscribe<T>(PacketHandler<T> handler) where T : struct;     // tempo de setup; ignora duplicata
        public void Unsubscribe<T>(PacketHandler<T> handler) where T : struct;   // tempo de setup; ignora handler ausente
        public void Dispatch<T>(in T packet) where T : struct;                   // thread principal; sem alocação
        public int  HandlerCount<T>() where T : struct;                          // testes
    }
}
```

- **Instância, não estático (D5).** As listas de handlers são armazenadas por instância em um `object[]` indexado por um slot por tipo (`static class Slot<T> { internal static readonly int Index = Interlocked.Increment(ref s_next) - 1; }`). A busca é um índice de array mais um teste de tipo `is PacketHandler<T>[]`: sem boxing, sem dicionário, sem alocação.
- **Listas copy-on-write.** `Subscribe`/`Unsubscribe` substituem o `PacketHandler<T>[]` por um novo array (alocação em tempo de setup). `Dispatch` itera o array que leu no início, de modo que um handler pode fazer subscribe ou unsubscribe de qualquer coisa durante o despacho sem pular ou repetir um callback; a mudança vale a partir do próximo pacote.
- **Isolamento (FR-4).** Cada callback roda em seu próprio `try/catch`; uma exceção vai para `onHandlerError` e o próximo callback executa.

### 4.6 Definições de pacotes, registro e o router gerado (Runtime)
Satisfaz FR-4, FR-6, FR-18, FR-19.

As regras por pacote (forma do struct, campos de texto, arrays, verificação, documentação) são normativas em [`Packets/Packet-Implementation.md`](Packets/Packet-Implementation.md). Esta seção define como elas se encaixam na arquitetura.

- **Forma.** Um `readonly struct` por pacote e por arquivo, nomeado como seu doc (por exemplo `ACCEPT_LOGIN`), namespace `Uninarok.Networking.Packets.In.Login` / `.Character` / `.Map` e `...Out.*`. Os IDs são campos `const ushort` de `PacketIds`. Cada struct tem `public const int Size`.
- **Recebido:** `[InPacket(PacketIds.X, Size)]` e um construtor `X(ReadOnlySpan<byte> payload)` que lê com `PacketReader` e deixa `Remaining == 0`.
- **Enviado:** `[OutPacket(PacketIds.X, Size)]` e `IOutgoingPacket`. Os pacotes fixos implementam `WireSize => Size`; os pacotes variáveis o calculam sem alocar.
- Os **tipos de dados compartilhados** usados por vários pacotes ficam em `Runtime/Data/` e são documentados um arquivo cada em `docs/data/`. Cada um tem `Read(ref PacketReader)` / `Write(ref PacketWriter)` e testes. Os pacotes os referenciam, nunca aninham cópias.
- **Pacotes no escopo desta spec** (tudo o que o flow e os keepalives precisam): login `REQUEST_LOGIN`, `ACCEPT_LOGIN`, `LOGIN_REFUSAL`, `REFUSE_LOGIN_3`, `LOGIN_SERVER_NOTICE`; personagem `CHARACTER_SERVER_REQUEST_ENTRY`, `CHARACTER_SLOTS_INFO`, `CHARACTER_DATA`, `PINCODE_LOGINSTATE`, `CREATE_CHARACTER`, `CHARACTER_CREATION_SUCCESS`, `CHARACTER_CREATION_FAILED`, `SELECT_CHARACTER`, `MAP_ENTER_REQUEST_ACCEPTED`, `MAP_ENTER_REQUEST_REFUSED`, `CHARACTER_SERVER_PING`; mapa `REQUEST_ENTER_MAP`, `MAP_ENTRY_ACCEPTANCE`, `MAP_ENTRY_REFUSAL`, `AUTHENTICATION_ACCEPTED`, `MAP_LOADED`, `HEARTBEAT_REQUEST`, `SERVER_HEARTBEAT_RESPONSE`. Os demais pacotes documentados são implementados pelas funcionalidades que precisarem deles.

**Source generator (D10).** `Uninarok.Networking.Generator` (Roslyn `IIncrementalGenerator`) varre a compilação em busca de structs `[InPacket]` e emite:

```csharp
// <auto-generated/>  Uninarok.Networking.Packets.GeneratedPacketRouter
public sealed class GeneratedPacketRouter : IPacketRouter
{
    public GeneratedPacketRouter(PacketDispatcher dispatcher, Action<ushort, PacketFormatException> onDecodeError);
    public static ReadOnlySpan<ushort> HandledIds { get; }        // ordenado; sustentado por um array estático
    public bool Route(ushort id, ReadOnlySpan<byte> payload)
    {
        switch (id)
        {
            case PacketIds.ACCEPT_LOGIN:
                try { var p = new ACCEPT_LOGIN(payload); _dispatcher.Dispatch(in p); }
                catch (PacketFormatException e) { _onDecodeError(id, e); }
                return true;
            // ... um case por [InPacket]
            default: return false;
        }
    }
}
```

- Uma falha de decodificação (`PacketFormatException`) é reportada uma vez e o stream continua: o framer já avançou além do pacote, então o alinhamento não é afetado (FR-4). As exceções de handlers são isoladas pelo dispatcher.
- Diagnósticos em tempo de compilação (erros): ID duplicado por direção; tamanho declarado `0`, `1` ou abaixo de `-1`; struct `[InPacket]` sem um construtor `(ReadOnlySpan<byte>)`; struct `[OutPacket]` que não implementa `IOutgoingPacket`; tipo de pacote que não é um `readonly struct`.
- O generator não emite nada quando a compilação não tem nenhum tipo `[InPacket]` (ele roda em todo assembly que referencia `Uninarok.Networking`, inclusive os de teste).
- Os comprimentos **não** são gerados a partir dos structs: o framer os lê da tabela do Hercules (§4.8), e um teste prova que os tamanhos dos structs concordam com ela.

### 4.7 Ponto de conexão — `INetworkClient` / `NetworkClient` (Runtime)
Satisfaz FR-5, FR-7, FR-8, FR-16, FR-20.

```csharp
namespace Uninarok.Networking.Client
{
    public enum ConnectionStatus { Idle, Connecting, Connected }

    public interface INetworkClient
    {
        ConnectionStatus Status { get; }
        ConnectionRole   Role   { get; }              // significativo a menos que Idle

        // Descarta silenciosamente qualquer conexão atual ou pendente, e então começa a conectar.
        void Connect(string host, ushort port, ConnectionRole role);
        // Descarta a conexão atual ou pendente. Não dispara evento e não registra nada (intencional, FR-7).
        void Disconnect();

        bool Send<T>(in T packet) where T : struct, IOutgoingPacket;   // false a menos que Connected e enfileirado
        void SkipNextBytes(int count);                                  // apenas Connecting/Connected; vale para os próximos bytes recebidos

        void Subscribe<T>(PacketHandler<T> handler) where T : struct;
        void Unsubscribe<T>(PacketHandler<T> handler) where T : struct;

        event Action<ConnectionRole> Connected;                         // thread principal
        event Action<ConnectionRole, CloseInfo> Disconnected;           // thread principal, após a drenagem; inclui falhas de connect
    }

    [DefaultExecutionOrder(-100)]
    public sealed class NetworkClient : MonoBehaviour, INetworkClient
    {
        [SerializeField] string loginHost = "127.0.0.1";
        [SerializeField, Range(1, 65535)] int loginPort = 6900;
        [SerializeField, Min(1)] int maxPacketsPerFrame = 256;
        [SerializeField] NetworkSettings settings = new();

        public static NetworkClient Instance { get; }
        public NetworkFlow Flow { get; }
        internal void Pump();                             // chamado por Update; os testes o chamam diretamente
    }
}
```

**Ciclo de vida.** `Awake`: impõe uma única instância (destrói duplicatas com um aviso), `DontDestroyOnLoad`, constrói `PacketDispatcher(NetLog.HandlerError)`, `GeneratedPacketRouter(dispatcher, NetLog.DecodeError)` e `NetworkFlow(this, new UnityClock(), settings, loginEndpoint)`. `Update`: `Pump()`, depois `Flow.Tick()`. `OnDestroy`: `Flow.Dispose()`, `Disconnect()`.

**`Connect`.** Cria um `PacketFramer(HerculesPacketTable.Instance, router)` novo, um `CancellationTokenSource`, e inicia `TcpConnection.ConnectAsync(host, port, role, framer, token)`. A task é armazenada como `_pending`; nada é aguardado com await (D8). Uma task pendente substituída ou cancelada recebe uma continuation (`TaskScheduler.Default`) que descarta sua conexão caso ela tenha concluído mesmo assim. `Status = Connecting`.

**`Pump` (thread principal):**
1. Se `_pending` concluiu: sucesso → `_connection = result`, `Status = Connected`, dispara `Connected(role)`. Falha ou cancelamento → libera, `Status = Idle`, dispara `Disconnected(role, CloseInfo(ConnectFailed, message))`.
2. Se conectado: captura `framer` e `connection` localmente; `n = framer.Process(maxPacketsPerFrame)` dentro de `try/catch` (defensivo; registra via `Debug.LogException`). Se o client foi substituído ou desconectado durante `Process` (`_framer != framer`), pare aqui.
3. Se `framer.IsFaulted`: `connection.Close(ProtocolFault, framer.FaultReason)`.
4. **Drenar antes de fechar:** se `connection.IsClosed && n < maxPacketsPerFrame`: libera, `Status = Idle`, `NetLog.ReportClosure(role, closure)`, dispara `Disconnected(role, closure)`. Nada pode chegar após o fechamento, então os pacotes recebidos logo antes de o servidor fechar o socket (por exemplo, uma recusa de login) são despachados primeiro (FR-7).

`Disconnect` e `Connect` chamam `framer.Stop()` e `connection.Dispose()` na conexão antiga, de modo que um handler que substitui a conexão durante o despacho interrompe o stream antigo imediatamente. `Send` repassa à conexão ativa e retorna `false` quando não há nenhuma conectada.

Nenhuma outra classe chama `PacketFramer.Process` (um teste de varredura do código-fonte garante isso).

**`Subscriptions` (FR-9).** Os donos registram handlers por meio de um helper que os lembra e os libera todos de uma vez:

```csharp
public sealed class Subscriptions
{
    public Subscriptions(INetworkClient client);
    public void Add<T>(PacketHandler<T> handler) where T : struct;   // faz subscribe agora, lembrado para Clear
    public void Clear();                                              // faz unsubscribe de tudo que foi adicionado
    public int  Count { get; }
}
```

Os managers criam os delegates de handler uma vez no construtor e os mantêm em campos. `Clear` faz unsubscribe mas mantém suas entradas, de modo que o próximo `Add` do mesmo handler reutiliza a entrada: `Subscriptions` em si não aloca nada após o primeiro ciclo `Enter`/`Exit` (os arrays copy-on-write de handlers do dispatcher ainda alocam, em tempo de setup).

**`NetLog` (FR-16).** `[Conditional("UNINAROK_NET_TRACE")] Trace(...)` para rastreamento por pacote, de modo que a chamada e seus argumentos desaparecem sem o define. `ReportClosure(role, info)`: `LogWarning` para `RemoteClosed`, `LogError` para `Error`, `ProtocolFault` e `ConnectFailed`, nada para `LocalDispose`. `HandlerError` → `Debug.LogException`. `DecodeError(id, e)` → `LogError` com o ID. Mudanças de estado registram em `Log`. Nada informativo usa `LogError`.

**Clock.** `IClock { long NowMs { get; } }`; `UnityClock` retorna `(long)(Time.realtimeSinceStartupAsDouble * 1000.0)`. Monotônico, compartilhado por prazos, keepalives e pelo timestamp do enter-map. Os testes usam `FakeClock`.

**Configurações.**

```csharp
[Serializable] public sealed class NetworkSettings
{
    public float ConnectSeconds = 15, ReplySeconds = 15, MapLoadSeconds = 60;
    public float MapKeepaliveSeconds = 10, CharacterKeepaliveSeconds = 12;   // spec §6
}
```

### 4.8 Tabela de tamanhos do Hercules
Satisfaz FR-18, FR-19.

- Entrada: [`fixtures/hercules-packetlen-20220406.json`](fixtures/hercules-packetlen-20220406.json) (`{"_source": ..., "lengths": {"0x0064": 55, ...}}`, 1595 entradas, extraídas de `packets2022_len_main.h` do Hercules avaliado para PACKETVER 20220406). Quando a versão alvo mudar, extraia este arquivo do Hercules novamente primeiro.
- `HerculesPacketTableGenerator` (menu do Editor `Uninarok/Networking/Regenerate Hercules Packet Table`) lê o JSON, valida cada valor (`-1` ou `>= 2`, sem duplicatas) e escreve `Core/Protocol/HerculesPacketTable.g.cs`. O arquivo é gerado: nunca o edite à mão; altere o JSON e execute novamente.
- Forma gerada: `public sealed class HerculesPacketTable : IPacketLengthTable` com `public static readonly HerculesPacketTable Instance`; IDs e comprimentos como dois arrays `static readonly` expandidos uma vez em um `short[65536]` (desconhecido = `-2`). `GetLength` é um único acesso por índice de array.
- O mesmo JSON é copiado para `Assets/Tests/EditMode/Networking/Fixtures/` para os testes, e um teste verifica que a tabela gerada é igual ao fixture.
- Todo ID da tabela que não tem um struct `[InPacket]` é enquadrado e pulado (FR-19). Apenas IDs ausentes da tabela são falhas de protocolo (FR-2).

### 4.9 Flow, managers e dados de sessão (Runtime)
Satisfaz FR-9, FR-10, FR-11, FR-12, FR-13, FR-14, FR-20.

#### Dados de sessão (FR-12)

```csharp
namespace Uninarok.Networking.Flow
{
    public sealed class SessionContext
    {
        // servidor de login
        public uint AccountId; public int AuthCode; public uint UserLevel; public AccountSex Sex;
        public readonly List<ServerEndpoint> Servers = new();
        // servidor de personagem
        public readonly List<CharInfo> Characters = new();
        public CharacterSlots Slots;                 // de CHARACTER_SLOTS_INFO
        public int CharacterId; public byte SelectedSlot;   // CharacterId é int, como CharInfo.CharId e MAP_ENTER_REQUEST_ACCEPTED.CharId
        // servidor de mapa
        public MapEndpoint Map;                      // onde conectar
        public MapEntry Entry;                       // o que AUTHENTICATION_ACCEPTED reportou
        public void Reset();
    }
    public readonly struct ServerEndpoint { public readonly string Host; public readonly ushort Port; public readonly FixedString32Bytes Name;
                                            public readonly ushort UserCount, State, Property; }
    public readonly struct MapEndpoint   { public readonly string Host; public readonly ushort Port;
                                            public readonly FixedString32Bytes MapName; public readonly FixedString512Bytes DnsHost; }
    public readonly struct MapEntry      { public readonly uint StartTick; public readonly UninarokPosition Position;
                                            public readonly byte XSize, YSize; }
}
```

- As portas são `ushort` de ponta a ponta. Os pacotes cujo doc dá a porta como um tipo de wire com sinal são convertidos uma vez no manager com `unchecked((ushort)value)`; os endereços IPv4 são convertidos uma vez em um `Host` do tipo `string` com pontos (uma alocação cold, uma por sessão).
- Os tipos dos campos seguem os docs dos pacotes; `SessionContext` é o único lugar em que o flow e os managers compartilham dados.

#### Managers (FR-9, FR-13, FR-14, FR-20)

```csharp
namespace Uninarok.Networking.Managers
{
    public interface IServerManager
    {
        void Enter();                 // subscribe (Subscriptions), zera o estado por servidor
        void Exit();                  // Subscriptions.Clear(), para o keepalive
        void OnConnected();           // a conexão do servidor está de pé: envia a requisição de abertura
        void Tick(long nowMs);        // keepalive
    }

    public sealed class LoginManager : IServerManager
    {
        public LoginManager(INetworkClient client, SessionContext context);
        public event Action Accepted;                         // campos de login de Context e Servers preenchidos
        public event Action<LoginRefusal> Refused;            // LOGIN_REFUSAL, REFUSE_LOGIN_3 ou LOGIN_SERVER_NOTICE
        public void SetCredentials(string user, string password);   // mantidas até OnConnected enviar REQUEST_LOGIN, depois limpas
    }

    // Valores de pincode_login_response do Hercules: Ok 0, Ask 1, NotSet 2, Expired 3, RestrictPassword 5, Unused 7, Wrong 8.
    public enum PinState { Unknown = -1, Ok = 0, Ask = 1, NotSet = 2, Expired = 3, RestrictPassword = 5, Unused = 7, Wrong = 8 }
    // LoginRefusal { Source (Refusal | Refuse3 | ServerNotice), ErrorCode (int), BlockDate (FixedString64Bytes) }

    public sealed class CharacterManager : IServerManager
    {
        public CharacterManager(INetworkClient client, SessionContext context, NetworkSettings settings);
        public PinState PinState { get; }                     // Unknown em Enter, nunca um zero padrão
        public int LastCreationFailure { get; }               // código do motivo do último CHARACTER_CREATION_FAILED, -1 quando nenhum (FR-13)
        public int LastMapEnterRefusal { get; }               // código do motivo do último MAP_ENTER_REQUEST_REFUSED, -1 quando nenhum
        public event Action<PinState> PinStateChanged;
        public event Action CharactersReceived;               // Context.Characters preenchido
        public event Action CreationSucceeded;                // personagem adicionado a Context.Characters
        public event Action<byte> CreationFailed;             // código do motivo
        public event Action MapServerAssigned;                // Context.Map e CharacterId preenchidos
        public event Action<byte> MapEnterRefused;            // código do motivo
        public void RequestCreate(in CharacterDraft draft);   // CREATE_CHARACTER
        public void RequestSelect(byte slot);                 // SELECT_CHARACTER
        // OnConnected: client.SkipNextBytes(4) ANTES de enviar CHARACTER_SERVER_REQUEST_ENTRY (FR-3)
        // Tick: CHARACTER_SERVER_PING (AccountId) a cada CharacterKeepaliveSeconds de OnConnected até Exit.
        //   O primeiro Tick após OnConnected agenda o primeiro ping; um intervalo longo envia um ping, não uma rajada.
    }

    public sealed class ZoneManager : IServerManager
    {
        public ZoneManager(INetworkClient client, SessionContext context, IClock clock, NetworkSettings settings);
        public event Action Authenticated;                    // AUTHENTICATION_ACCEPTED armazenado em Context.Entry
        public event Action<byte> EnterRefused;               // MAP_ENTRY_REFUSAL
        public void SendMapLoaded();                          // MAP_LOADED, depois inicia o keepalive
        // OnConnected: REQUEST_ENTER_MAP com valores de Context e (uint)clock.NowMs
        // Tick: HEARTBEAT_REQUEST com (uint)nowMs a cada MapKeepaliveSeconds, somente após SendMapLoaded
    }
}
```

- Os managers nunca mudam o estado do flow, nunca abrem nem fecham conexões, e nunca tocam `TcpConnection`. Todo envio passa por `INetworkClient.Send<T>` com um struct construído na pilha: sem alocação por envio (FR-6).
- Cada manager faz subscribe apenas nos pacotes do seu servidor, e apenas entre `Enter` e `Exit` (FR-9).
- Agendamento do keepalive: `_nextKeepaliveAt = nowMs + interval` ao iniciar; `Tick` envia quando `nowMs >= _nextKeepaliveAt` e avança pelo intervalo; `Exit` o interrompe. `SERVER_HEARTBEAT_RESPONSE` é tratado (subscribe) mas apenas rastreado.

#### Flow (FR-10, FR-11, FR-13)

```csharp
namespace Uninarok.Networking.Flow
{
    public enum FlowState
    {
        Idle, LoggingIn, ServerSelection, ConnectingToChar, CharSelection,
        CreatingCharacter, SelectingCharacter, ConnectingToMap, LoadingMap, InGame,
        Failed, Disconnected
    }
    public enum FailureCode { ConnectFailed, ConnectTimeout, ReplyTimeout, LoginRefused,
                              RemoteClosed, ProtocolFault, TransportError, MapRefused }
    public readonly struct FlowFailure { public readonly FailureCode Code; public readonly string Message; }

    public sealed class NetworkFlow : IDisposable
    {
        public NetworkFlow(INetworkClient client, IClock clock, NetworkSettings settings, ServerEndpoint loginServer);

        public FlowState      State   { get; }
        public FlowFailure?   Failure { get; }
        public SessionContext Context { get; }
        public LoginManager     Login     { get; }
        public CharacterManager Character { get; }      // PinState, último motivo de criação/recusa
        public ZoneManager      Zone      { get; }
        public event Action<FlowState> StateChanged;    // thread principal

        // Comandos (thread principal). Cada um valida o estado atual; caso contrário LogWarning e ignora.
        public void StartLogin(string user, string password);
        public void SelectServer(int index);
        public void CreateCharacter(in CharacterDraft draft);
        public void SelectCharacter(byte slot);
        public void MapLoaded();                        // o jogo terminou de carregar a cena do mapa
        public void Reset();                            // Failed/Disconnected → Idle

        public void Tick();                             // chamado por NetworkClient após Pump
        public void Dispose();                          // faz unsubscribe do client e dos managers
    }
}
```

O flow faz subscribe em `client.Connected`, `client.Disconnected` e em todo evento dos managers uma única vez, em seu construtor. Exatamente um manager fica ativo por vez (recebe `Enter` antes de sua conexão ser aberta, para que nenhum pacote se perca; recebe `Exit` ao deixar seu servidor). `Connected(role)` é repassado ao `OnConnected` do manager ativo se o role coincidir.

**Tabela de transições (qualquer outra coisa é rejeitada com um aviso, FR-10):**

| De | Evento | Ação | Para |
|---|---|---|---|
| Idle | `StartLogin(u, p)` | `Login.Enter`, `Login.SetCredentials`, `client.Connect(login)` | LoggingIn |
| LoggingIn | `Login.Accepted` | `client.Disconnect`, `Login.Exit` | ServerSelection |
| LoggingIn | `Login.Refused` | `client.Disconnect`, `Login.Exit` | Failed(`LoginRefused`) |
| ServerSelection | `SelectServer(i)` (índice válido) | `Character.Enter`, `client.Connect(Servers[i])` | ConnectingToChar |
| ConnectingToChar | `Character.CharactersReceived` | | CharSelection |
| CharSelection | `CreateCharacter` | `Character.RequestCreate` | CreatingCharacter |
| CharSelection | `SelectCharacter` | `Character.RequestSelect` | SelectingCharacter |
| CreatingCharacter | `CreationSucceeded` / `CreationFailed` | motivo mantido em `Character` | CharSelection |
| SelectingCharacter | `MapEnterRefused` | motivo mantido em `Character` | CharSelection |
| SelectingCharacter | `MapServerAssigned` | `Character.Exit`, `Zone.Enter`, `client.Connect(Context.Map)` | ConnectingToMap |
| ConnectingToMap | `Connected(Map)` | `Zone.OnConnected` (envia a requisição de entrada) | LoadingMap |
| LoadingMap | `Zone.Authenticated` | o prazo passa a ser `MapLoadSeconds` | LoadingMap |
| LoadingMap | `Zone.EnterRefused` | `client.Disconnect`, `Zone.Exit` | Failed(`MapRefused`) |
| LoadingMap (autenticado) | `MapLoaded()` | `Zone.SendMapLoaded` | InGame |
| LoggingIn … LoadingMap | `Disconnected(role)` do role ativo | `Exit` dos managers | Failed(código a partir de `CloseReason`: `ConnectFailed`, `RemoteClosed`, `ProtocolFault`, `Error` → `TransportError`) |
| InGame | `Disconnected(Map)` | `Zone.Exit` | Disconnected |
| qualquer estado de espera | prazo excedido | `client.Disconnect`, `Exit` dos managers | Failed(`ConnectTimeout` antes de `Connected`, senão `ReplyTimeout`) |
| Failed, Disconnected | `Reset()` | `Context.Reset`, falha limpa | Idle |

**Prazos (FR-10).** Entrar em um estado de espera (LoggingIn, ConnectingToChar, CreatingCharacter, SelectingCharacter, ConnectingToMap, LoadingMap) define `deadline = now + ConnectSeconds` enquanto a conexão ainda não está de pé, e depois `now + ReplySeconds` a partir de `Connected`. Em `LoadingMap` o prazo passa a ser `now + MapLoadSeconds` assim que `Authenticated` chega (o carregamento de cena do próprio cliente). Sair do estado o limpa. ServerSelection e CharSelection esperam pelo usuário e não têm prazo (o keepalive do servidor de personagem mantém CharSelection viva). O flow é o único dono dos timeouts; o `NetworkClient` não tem nenhum.

**Tick.** `Tick()` lê `clock.NowMs`, verifica o prazo e então chama `Tick(nowMs)` no manager ativo.

**Recusa de login (FR-11).** Um `REQUEST_LOGIN` por `StartLogin`; uma recusa termina em `Failed(LoginRefused)` e nada tenta de novo. Qualquer política de nova tentativa pertence ao chamador.

**Eventos obsoletos.** Como `Connect`/`Disconnect` descartam a conexão anterior silenciosamente e interrompem seu framer, os eventos de uma conexão substituída nunca chegam ao flow. `Disconnected` de um role que não é o ativo é ignorado.

### 4.10 Política de alocação
Satisfaz FR-6.

| Origem | Política |
|---|---|
| Payload recebido | `ReadOnlySpan<byte>` sobre o buffer de trabalho do framer; sem cópia (§4.3) |
| Logging por pacote | apenas por `[Conditional("UNINAROK_NET_TRACE")] NetLog.Trace`: removido na compilação sem o define |
| Serialização de saída | `Send<T>` serializa direto na outbox (§4.4); sem `byte[]`, `Memory<byte>` ou arrays em pool |
| I/O de socket | `Receive`/`Send` bloqueantes em threads dedicadas (D9); buffers alocados uma vez por conexão |
| Despacho | dispatcher de instância, slot por tipo indexado por array, arrays de handlers copy-on-write (§4.5) |
| Subscriptions | delegates criados uma vez por manager; ciclos `Enter`/`Exit` não alocam nada após o primeiro |
| Crescimento de buffer | dobra amortizada a partir de 16/32 KB; raro |
| Async | sem `async void`; a única `Task` é o `ConnectAsync` de uso único por conexão |

**Regras de pacotes para pacotes hot** (spec §6): sem campos de array ou `string`; texto por `WireText` em `FixedString*`; registros repetidos expostos por um buffer reutilizado ou um despacho por registro. Pacotes cold (aceite de login, lista de personagens, informações do mapa) podem alocar durante a decodificação; seus docs dizem isso.

**Regras de handlers:** sem interpolação de string, LINQ, closures ou novas coleções em handlers de pacotes hot.

**Medição:**
1. EditMode: `Is.Not.AllocatingGCMemory()` sobre operações da thread principal: `PacketFramer.Process` com um router stub, `TcpConnection.Send<T>` para um pacote fixo, `PacketDispatcher.Dispatch<T>` com assinantes, um `Tick` de keepalive de manager. Essa constraint observa apenas a thread principal.
2. Build de desenvolvimento, Unity Profiler: GC Alloc por frame na thread principal em jogo ocioso e durante uma rajada de pacotes. As threads de socket se registram com `Profiler.BeginThreadProfiling("Uninarok.Net", "{role}.Read"/"{role}.Write")` para que suas alocações apareçam no módulo de CPU. O Core não tem dependência da engine, então `TcpConnection` expõe dois hooks estáticos (`SocketThreadStarted(name)`, `SocketThreadStopping()`, chamados nas threads de socket, exceções engolidas) e `Runtime/Client/NetProfiling` instala neles as chamadas do Profiler (apenas editor e builds de desenvolvimento; o `NetworkClient` o instala antes da primeira conexão).

## 5. Threading e ciclo de vida

Satisfaz FR-5, FR-7.

| Thread | Pode fazer | Não deve |
|---|---|---|
| Threads de leitura e escrita do socket | `Receive`/`Send` bloqueantes, `IInboundSink.Append`, troca da outbox, `TcpConnection.Close` | qualquer API `UnityEngine`, chamar handlers, tocar o flow, os managers ou o `NetworkClient` |
| Thread pool (task de connect, limpeza de connect obsoleto) | DNS, `TcpClient.ConnectAsync`, `Dispose` de uma conexão obsoleta | o mesmo que acima |
| Thread principal | `Pump`, `Process`, despacho, `Send`, `SkipNextBytes`, comandos do flow, `Tick`, disparar `Connected`/`Disconnected` | bloquear em I/O |

- A conclusão do connect é observada fazendo polling da task em `Pump`, não por `await`: sem premissas sobre o contexto de sincronização, e os eventos de conexão são disparados em um ponto fixo do frame.
- O `NetworkClient` é criado uma vez e sobrevive a carregamentos de cena (`DontDestroyOnLoad`). `OnDestroy` descarta o flow, descarta a conexão ativa e a pendente, e não deixa nenhuma thread em execução.
- Nenhum `async void` em lugar algum da camada.

## 6. Plano de testes

Satisfaz FR-17, FR-20 e verifica FR-1 a FR-19.

| Suíte (`Assets/Tests/EditMode/Networking/`) | Cobre |
|---|---|
| `PacketReaderWriterTests` | FR-6, FR-18: primitivas little-endian, estouro lança `PacketFormatException`, `Skip`, `Remaining`, zero alocação |
| `WireTextTests` | FR-6: terminação NUL, preenchimento com zeros, truncamento, round trip Windows-1252, verificação de capacidade por campo |
| `DataTypeTests` | FR-18: cada tipo de `Runtime/Data` contra os vetores do seu doc em `docs/data` |
| `FramerFramingTests` | FR-1: fixo, variável, dividido em cada offset de byte, agrupado, em sequência |
| `FramerFaultTests` | FR-2: ID desconhecido, ID 0, tamanho < 4, valor inválido na tabela, limite excedido; uma falha, sem roteamento depois |
| `FramerSkipTests` | FR-3: descarte em blocos de 1 byte, descarte de zeros, descarte antes de qualquer pacote |
| `FramerLimitsTests` | FR-5, FR-19: 1000 pacotes com limite 256 levam 4 chamadas; um router que lança exceção não corrompe a próxima chamada; `Stop` encerra o processamento; ID conhecido mas não tratado é pulado |
| `FramerConcurrencyTests` | FR-5: `Append` não é bloqueado enquanto o router executa por 100 ms |
| `FramerAllocTests` | FR-6: `Is.Not.AllocatingGCMemory()` sobre 1000 pacotes fixos (router stub) |
| `DispatcherTests` | FR-4, FR-9: handler que lança exceção não bloqueia o próximo; subscribe/unsubscribe durante o despacho; 100 ciclos de add/remove deixam a contagem inalterada; zero alocação com 3 assinantes |
| `TcpConnectionTests` (`TcpListener` em loopback) | FR-7, FR-8: fechamento remoto observado em < 1 s; `Dispose` é silencioso e encerra as duas threads; envio vazio é um no-op; envio após o fechamento retorna `false`; estouro do backlog fecha com `Error` |
| `OutgoingTests` (loopback) | FR-6, FR-8: 10 000 envios chegam completos e em ordem; 4 threads emissoras concorrentes não produzem pacotes parciais ou intercalados (checksum por pacote); `Send<T>` aloca 0 bytes após o warm-up; um `Serialize` que lança exceção não deixa bytes parciais |
| `PacketTableTests` | FR-18, FR-19: a tabela gerada é igual ao fixture; sem valores inválidos |
| `PacketSizeTests` | FR-18: o `Size` de cada `[InPacket]`/`[OutPacket]` é igual à tabela |
| `PacketDecodeTests` | FR-18: cada pacote recebido no escopo decodifica a amostra do seu doc com `Remaining == 0`; cada pacote enviado escreve exatamente `WireSize` bytes iguais aos golden bytes do seu doc |
| `RouterTests` | FR-4, FR-19: um payload malformado chama `onDecodeError` uma vez e o próximo pacote é despachado; ID não tratado retorna `false` |
| `NetworkClientTests` (componente em um GameObject de teste, servidor em loopback, `Pump` chamado diretamente) | FR-7, FR-20: `Connected` disparado uma vez; connect a uma porta fechada dispara `Disconnected(ConnectFailed)`; drenar antes de fechar (recusa e depois fechamento: a recusa é tratada primeiro); `Disconnect` não dispara nada; um handler que reconecta no meio do pump interrompe o stream antigo; falha de protocolo fecha com `ProtocolFault` e um log de erro |
| `LoginManagerTests`, `CharacterManagerTests`, `ZoneManagerTests` (`FakeNetworkClient`) | FR-3, FR-12, FR-13, FR-14, FR-20: requisições enviadas com os bytes certos; `SkipNextBytes(4)` antes da requisição de entrada no servidor de personagem; o PIN começa `Unknown`; falha na criação expõe o motivo; porta 40000 armazenada como 40000; intervalos de keepalive e timestamps crescentes; nenhum após `Exit`; o tick de keepalive não aloca nada |
| `FlowTransitionTests` (`FakeNetworkClient`, `FakeClock`) | FR-10, FR-11, FR-13, FR-20: transições válidas e inválidas orientadas por tabela; todo prazo; a recusa envia exatamente uma requisição; `Reset` |
| `CaptureReplayTests` | FR-1: cada `Captures/*.bin` reproduzido com tamanhos de bloco {1,2,3,7,64,inteiro} contra `*.expected.txt` (cabeçalho `skip=N`, depois `id,payloadLen,crc32` por pacote) |
| `PumpOwnershipTests` | FR-5, FR-20: a varredura do código-fonte mostra `Process` chamado apenas a partir de `NetworkClient` e dos testes, e `TcpConnection` usado apenas por `NetworkClient` e pelos testes do Core |
| `GeneratorTests` (`Tools/Uninarok.Networking.Generator.Tests`, `dotnet test`) | FR-4, FR-18: router gerado para structs `[InPacket]` e compila; IDs tratados ordenados; ID não tratado retorna `false`; payload malformado chega a `onDecodeError`; diagnósticos para ID duplicado, tamanho 0/1/abaixo de -1, construtor `(ReadOnlySpan<byte>)` ausente, `[OutPacket]` sem `IOutgoingPacket`, struct não readonly; nenhum arquivo gerado sem pacotes |

`FakeNetworkClient : INetworkClient` (assembly de testes) registra os pacotes enviados como bytes (chamando `Serialize`), permite aos testes disparar `Connected`/`Disconnected`, e entrega os pacotes recebidos por meio de um `PacketDispatcher` real.

Os arquivos golden são gerados uma vez a partir da execução com o buffer inteiro, revisados à mão e então commitados. O smoke test manual contra o Hercules local está na fase 9 do `tasks.md`.

CLI (ajuste caminho/versão): `Unity -batchmode -projectPath Uninarok-client -runTests -testPlatform EditMode -testResults results.xml -quit`.

## 7. Migração e compatibilidade

O networking de protótipo preexistente é removido, não migrado (decidido em 2026-11-17): `Assets/Scripts/Network/` (pacotes, `TcpConnection`, serializer, dispatcher, bootstrap), seus dois consumidores em `Assets/Scripts/Managers/` (`GameConnectionManager`, `LoginManager`), o projeto `UninarokSourceGenerator` e sua DLL em `Assets/Plugins/`. Seus `MonoBehaviour`s foram retirados da cena `Bootstrap`, que mantém um objeto `Bootstrap` vazio para o `NetworkClient` e, em desenvolvimento, o `DevAutoLogin` (fase 7). Nada mais os referenciava. O histórico do Git guarda o código antigo.

As cenas que precisam de rede adicionam um `NetworkClient` (e, em desenvolvimento, o `DevAutoLogin`).

### 7.1 Auto-login de desenvolvimento — `DevAutoLogin`
Satisfaz FR-15.

O arquivo inteiro é envolvido em `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, de modo que os builds de release não contêm o tipo. Ele faz subscribe em `NetworkFlow.StateChanged` e `CharacterManager.PinStateChanged` e age **uma vez por entrada de estado** (uma guarda `_actedFor`):

| Estado | Ação |
|---|---|
| (Início) | `Flow.StartLogin(user, password)` uma vez |
| ServerSelection | `SelectServer(serverIndex)` |
| CharSelection | Se `Context.Characters` estiver vazio e `PinState` for conhecido e permitir: `CreateCharacter(draft a partir dos campos)`. Caso contrário `SelectCharacter(characterSlot)` |
| LoadingMap (após `Zone.Authenticated`) | `Flow.MapLoaded()` uma vez (não há cena para carregar) |
| Failed | registra o motivo; `Reset` + `StartLogin` de novo apenas enquanto `attempt < maxLoginAttempts` (padrão `1`) |

Todo campo serializado (`serverIndex`, `characterSlot`, campos do draft, `maxLoginAttempts`) é usado. **As credenciais não são serializadas na cena:** são lidas de `EditorPrefs` (editor) ou de um `dev-login.json` em `Application.persistentDataPath` (player de desenvolvimento), ambos fora do repositório. Se nenhum estiver definido, registra um aviso e não faz nada.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 | Double buffer inbox + work no framer; lock apenas para a troca | Buffer único sob um lock (bloqueia a thread de socket durante o despacho); ring lock-free (complexidade não justificada) |
| D2 | Limite por frame de 256 pacotes | Ilimitado (picos de frame) |
| D3 | Uma falha de enquadramento fecha a conexão; sem ressincronização | Heurísticas de salto à frente (inseguras sem conhecimento do comprimento) |
| D4 | Assembly Core sem dependência da engine com enquadramento, wire, despacho e transporte | Tudo em um único assembly da Unity (precisa da engine para os testes do núcleo) |
| D5 | `PacketDispatcher` de instância com slots por tipo em array e arrays de handlers copy-on-write | Dispatcher global estático (estado global oculto, testes mais difíceis); `Dictionary<Type, …>` ou barramento de `object` (boxing, buscas) |
| D6 | Um `MonoBehaviour` (`NetworkClient`) como transporte, pump e composition root; managers e flow são C# simples atrás de `INetworkClient`; fechamento como `CloseInfo` imutável | Um `MonoBehaviour` por manager (ordem de update indefinida, tempo de vida da cena, exige testes PlayMode); managers segurando `TcpConnection` (intestável sem sockets); um segundo `MonoBehaviour` para possuir o flow (duas ordens de update a coordenar) |
| D7 | `Send<T>(in packet)` síncrono serializando em uma outbox com double buffer; falha reportada por `bool` e fechamento | `SendAsync`/`ValueTask` (esconde que "enviado" significa "enfileirado"); exceções para estouro do backlog |
| D8 | Task de connect consultada por polling no `Pump`; sem `async void`; connects substituídos descartados por continuation | `await` no flow (as continuations dependem do contexto de sincronização e podem retomar após `Reset`) |
| D9 | Threads dedicadas de leitura e escrita com `Socket.Receive`/`Send` bloqueantes e despertar por `AutoResetEvent` | `NetworkStream.ReadAsync/WriteAsync` e `SemaphoreSlim.WaitAsync` (uma `Task` por I/O em alguns runtimes); `SocketAsyncEventArgs` (zero alocação mas mais código; o fallback se as threads bloqueantes se comportarem mal em alguma plataforma) |
| D10 | O source generator Roslyn emite o `switch` do router a partir de structs `[InPacket]` | Registro escrito à mão (não escala para centenas de pacotes, fácil de esquecer); reflection na inicialização (problemas de AOT/IL2CPP com instanciação genérica, custo de startup) |
| D11 | `PacketReader`/`PacketWriter` como `ref struct`s no Core; tratamento de `FixedString*` no Runtime (`WireText`) | Código `BitConverter` por pacote (duplicado, propenso a erro); Core dependendo de `Unity.Collections` (perde os testes sem engine) |
| D12 | Os comprimentos do framer vêm de uma tabela gerada a partir do fixture do Hercules; os tamanhos dos structs são conferidos contra ela por teste | Comprimentos apenas a partir de atributos dos structs (todo pacote não tratado seria uma falha, FR-19); confiar em tamanhos digitados à mão |
| D13 | Dados de pacotes compartilhados em `Runtime/Data` com um doc cada em `docs/data` | Tipos aninhados no primeiro pacote que os usou (acoplamento entre pacotes) |
| D14 | `NetworkFlow` orquestra; os managers falam apenas o protocolo do seu servidor e disparam eventos | Managers passando o controle diretamente uns aos outros (cada um conheceria o próximo servidor e os timeouts; a máquina de estados ficaria espalhada por três classes) |
| D15 | Windows-1252 por uma tabela escrita à mão em `WireText` | `System.Text.Encoding.CodePages` (dependência extra, APIs que alocam em alguns pontos) |
| D16 | Credenciais de desenvolvimento lidas de `EditorPrefs` ou de um arquivo local fora do repositório | Campos serializados na cena (credenciais commitadas em texto puro) |
| D17 | `Close` faz shutdown do socket e depois o fecha, de modo que um `Receive` bloqueado é acordado no Mono; o fechamento é registrado primeiro para que a exceção resultante seja silenciosa | Apenas shutdown com o socket descartado pela última thread (medido: o `Receive` bloqueado do Mono não é acordado por `Shutdown`); loop de `Poll` com timeout (também não é acordado por `Shutdown`, adiciona despertares) |
| D18 | O generator tem seu próprio projeto `dotnet test` (NUnit, driver de generator em memória, Core compilado a partir do código-fonte) | Testar o generator apenas pela compilação da Unity (não consegue verificar diagnósticos nem rodar sobre uma compilação limpa); um teste do lado da Unity que carrega o Roslyn no domínio do editor (frágil) |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| O eco do servidor de personagem não tem exatamente 4 bytes para este PACKETVER | Verificar com capturas reais (T9.1) antes de confiar em `SkipNextBytes(4)` |
| Um `Receive` bloqueado não é acordado pelo fechamento em alguma plataforma (Linux, Android, iOS) | `Shutdown(Both)` e depois fechar o socket (D17: verificado no editor Windows, onde `Shutdown` sozinho não basta); verificar em cada plataforma alvo (T9.7); fallback `SocketAsyncEventArgs` (D9) |
| A versão do Roslyn suportada pela Unity limita a API do generator | O generator tem como alvo `netstandard2.0` e a versão de `Microsoft.CodeAnalysis` documentada para o editor em uso (T4.3) |
| Chamadas de interface genérica (`INetworkClient.Send<T>`) alocam no primeiro uso sob Mono ou IL2CPP | Coberto pelos testes de alocação após o warm-up; se não, os managers passam o envio pelo `NetworkClient` por meio de uma classe selada em vez da interface |
| As alegações de alocação por I/O dependem do runtime da Unity | Medição com o Profiler na T9.6; a D9 fica contida dentro de `TcpConnection` |
| Um tamanho declarado errado dessincroniza a conexão | Testes de tamanho do FR-18 contra a tabela do Hercules; o framer usa a tabela, não os tamanhos dos structs |
| `FixedString*` é UTF-8 mas o servidor pode enviar uma codepage legada | `WireText` converte em um único lugar; a codificação é uma constante (spec §6) |
| Drenar antes de fechar atrasa o fechamento sob uma enxurrada constante de pacotes | O limite por frame é finito, então o fechamento é entregue em poucos frames |

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | 4.3, 6 |
| FR-2 | 4.3, 4.4, 4.7, 4.8 |
| FR-3 | 4.3, 4.9 |
| FR-4 | 4.5, 4.6 |
| FR-5 | 2, 4.3, 4.7, 5 |
| FR-6 | 4.1, 4.2, 4.3, 4.4, 4.5, 4.6, 4.10 |
| FR-7 | 4.4, 4.7, 5 |
| FR-8 | 4.4, 4.7 |
| FR-9 | 4.5, 4.7, 4.9 |
| FR-10, FR-11 | 4.9 |
| FR-12, FR-13 | 4.9 |
| FR-14 | 4.7 (configurações), 4.9 |
| FR-15 | 7.1 |
| FR-16 | 4.7 |
| FR-17 | 3, 6 |
| FR-18 | 4.1, 4.6, 4.8, 6 |
| FR-19 | 4.3, 4.6, 4.8 |
| FR-20 | 2, 3, 4.7, 4.9, 6 |
