# MAP_ENTER_REQUEST_ACCEPTED

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x0AC5` |
| **Tamanho declarado** | 156 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | não |

**Descrição:** Fornece o ID do personagem e o endpoint de rede usados para entrar no servidor de mapa.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0AC5`. |
| CharId | `int` | 4 bytes | Identificador do personagem. |
| MapName | string de bytes fixa | 16 bytes | Nome do mapa. |
| IpAddress | `byte[4]` | 4 bytes | Octetos do endereço IPv4. Armazenado como `uint IpAddress` (primeiro octeto no byte menos significativo); `FormatIpAddress()` devolve o texto com pontos (aloca, chame uma vez por sessão). |
| Port | `ushort` | 2 bytes | Porta do servidor. Lida como `ushort`: um `short` tornaria negativas as portas acima de 32767 (FR-12). |
| DnsHost | string de bytes fixa | 128 bytes | Valor do host DNS. Precisa de `FixedString512Bytes`: 128 bytes no fio comportam 127 caracteres, mais do que a capacidade de `FixedString128Bytes` (125). |

**Leitura:** O construtor recebe o payload após o ID do pacote e lê os campos na ordem da tabela.
