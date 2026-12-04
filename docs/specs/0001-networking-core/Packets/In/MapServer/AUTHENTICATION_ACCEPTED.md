# AUTHENTICATION_ACCEPTED

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACCEPT_ENTER2` (`ZC_ACCEPT_ENTER` em versões de pacotes mais antigas) |
| **ID do pacote** | `0x02EB` |
| **Tamanho declarado** | 13 bytes no total, incluindo o ID de pacote de 2 bytes (payload: 11 bytes) |
| **Status** | verified |
| **Frequência** | cold (uma vez por entrada no mapa) |
| **Verificado** | Tamanho e layout: `packet_authok` do Hercules e tabela de comprimentos 20220406 (13). Captura real: não Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | não |

**Uso no Hercules:** Enviado após a autenticação bem-sucedida no servidor de mapa. PACKETVER 20220406 seleciona `ZC_ACCEPT_ENTER2`.

**Descrição:** Fornece o tick inicial do servidor, a posição e a direção do jogador, o tamanho da visão do mapa e a configuração de fonte. Na SPEC-0001 este pacote leva o fluxo de `ConnectingToMap` a `LoadingMap` e preenche `SessionContext.Entry` (`MapEntry`).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02EB`. Não faz parte do payload. |
| StartTimestamp | `uint` | 4 bytes | Valor inicial do tick do servidor. |
| Position | `UninarokPosition` | 3 bytes | X, Y e direção de frente empacotados. Veja [`data/UninarokPosition.md`](../../../../../data/UninarokPosition.md). |
| XSize | `byte` | 1 byte | Valor do tamanho da visão do cliente/mapa; atualmente o Hercules o define como 5. |
| YSize | `byte` | 1 byte | Valor do tamanho da visão do cliente/mapa; atualmente o Hercules o define como 5. |
| Font | `short` | 2 bytes | Valor da fonte do personagem. |

**Leitura:**

```csharp
StartTimestamp = r.ReadUInt32();
Position       = UninarokPosition.Read(ref r);   // 3 bytes
XSize          = r.ReadByte();
YSize          = r.ReadByte();
Font           = r.ReadInt16();                  // Remaining == 0
```

**Exemplo (pacote completo):** `EB 02 04 03 02 01 25 8C 84 05 05 00 00` decodifica para StartTimestamp `0x01020304`, Position (X 150, Y 200, Sul), XSize 5, YSize 5, Font 0.
