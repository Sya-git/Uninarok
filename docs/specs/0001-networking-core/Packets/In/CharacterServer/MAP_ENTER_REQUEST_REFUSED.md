# MAP_ENTER_REQUEST_REFUSED

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada (`chr->auth_error`, `char.cpp`) |
| **ID do pacote** | `0x006C` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; layout de `char_auth_error` |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelo servidor de personagem quando ele recusa o pedido de entrada no mapa após a seleção de um personagem (`SELECT_CHARACTER`), ou a própria sessão, antes da lista de personagens (autenticação recusada, servidor parado ou lotado).

**Descrição:** O pedido de entrada no mapa foi recusado. Na SPEC-0001 (plano 4.9) isto é `CharacterManager.MapEnterRefused`: o fluxo volta de `SelectingCharacter` para `CharSelection` e guarda o motivo. Recebido em `ConnectingToChar`, o fluxo falha com `FailureCode.LoginRefused` e `ReasonSource.CharacterRefusal` (SPEC-0023 plano 4.3).

**Correção (2026-11-17):** o texto anterior descrevia isto como uma recusa de entrada no servidor de personagem (`Failed(CharServerRefused)`); isso estava errado.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x006C`. |
| ErrorCode | `byte` | 1 byte | O Hercules sempre envia `0` ("rejected from server"). |

**Leitura:** o tamanho total é 3 (cabeçalho mais 1 byte).
