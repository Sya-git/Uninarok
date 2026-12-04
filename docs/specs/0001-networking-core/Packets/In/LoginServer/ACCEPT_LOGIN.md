# ACCEPT_LOGIN

| | |
|---|---|
| **Direção** | Servidor de login para o cliente |
| **Nome do pacote no Hercules** | `AC_ACCEPT_LOGIN2` |
| **ID do pacote** | `0x0AC4` |
| **Tamanho declarado** | Variável; o prefixo fixo tem 64 bytes, seguido de uma ou mais entradas de servidor |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | pacote frio: pode alocar (arrays); veja a nota de leitura |

**Nota sobre o ID do pacote:** `0x0AC4` (`AC_ACCEPT_LOGIN2` no Hercules)

**Uso no Hercules:** Enviado pelo servidor de login após a autenticação bem-sucedida.

**Descrição:** Confirma o login e devolve os valores de autenticação da conta e os endpoints disponíveis dos servidores de personagem.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x0AC4`. |
| PacketLength | `int16` | 2 bytes | Comprimento total do pacote, incluindo este cabeçalho. |
| AuthCode | `int32` | 4 bytes | Código de autenticação. |
| Aid | `uint32` | 4 bytes | Identificador da conta. |
| UserLevel | `uint32` | 4 bytes | Nível de usuário da conta. |
| LastLoginIp | `uint32` | 4 bytes | Campo do IP do último login; atualmente o Hercules envia zero porque ele não é usado. |
| LastLoginTime | array de bytes fixo | 26 bytes | Campo de timestamp do último login; atualmente o Hercules envia bytes zerados porque ele não é usado. |
| Sex | `uint8` | 1 byte | Valor do sexo da conta. |
| AuthToken | `byte[16]` | 16 bytes | Token de autenticação. |
| TwitterFlag | `uint8` | 1 byte | Flag relacionada ao Twitter. |
| ServerList | `ServerEndpoint[]` | 160 bytes por entrada | Lista variável de endpoints de servidores de personagem. |

Cada `ServerEndpoint` é serializado da seguinte forma:

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| Ip | IPv4 address bytes | 4 bytes | Endereço IPv4 do servidor; o Hercules escreve o endereço na ordem de bytes da rede. |
| Port | `int16` | 2 bytes | Porta do servidor de personagem. Lida como `ushort` (mesmos bits), de modo que portas acima de 32767 permanecem positivas. |
| Name | array de bytes fixo | 20 bytes | Nome do servidor de personagem. |
| UserCount | `uint16` | 2 bytes | Quantidade de usuários online. |
| State | `uint16` | 2 bytes | Estado do servidor. |
| Property | `uint16` | 2 bytes | Propriedade do servidor. |
| Unknown2 | array de bytes fixo | 128 bytes | Campo opaco cujo significado não é definido pela fonte do pacote. |

O comprimento total é `64 + 160 * ServerList.Length` bytes. O Hercules confirma a região fixa `Unknown2` de 128 bytes; leia-a com `Skip(128)`.

**Implementação:** a lista de servidores é decodificada em `ServerEndpoint[]` (`Uninarok.Networking.Flow.ServerEndpoint`); os bytes IPv4 viram uma string `Host` com pontos. Uma lista de servidores cujo tamanho não é múltiplo de 160 é uma `PacketFormatException`. `AuthToken` é um `FixedBytes16`.
