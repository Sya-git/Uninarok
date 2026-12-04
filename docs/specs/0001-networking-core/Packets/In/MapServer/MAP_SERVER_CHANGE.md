# MAP_SERVER_CHANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NPCACK_SERVERMOVE` |
| **ID do pacote** | `0x0AC7` |
| **Tamanho declarado** | 156 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_changemapserver` (verificado em 2026-11-22, SPEC-0010 T0.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_changemapserver` quando o mapa de destino está em outro servidor de mapa (o servidor de personagem já transferiu a sessão, `chrif_changemapserver`).

**Descrição:** O jogador é movido para outro servidor de mapa: o cliente derruba esta conexão, conecta-se ao endereço informado e entra como na primeira entrada, com a mesma conta, o mesmo personagem e o mesmo código de autenticação.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0AC7`. |
| MapName | string ASCII fixa | 16 bytes | Mapa com o sufixo `.gat`, preenchido com NUL. |
| X | `ushort` | 2 bytes | Célula X. |
| Y | `ushort` | 2 bytes | Célula Y. |
| Ip | 4 bytes | 4 bytes | Endereço IPv4, **big-endian** (`htonl`): os bytes na ordem de leitura. |
| Port | `ushort` | 2 bytes | Porta, **little-endian**, 0 a 65535. |
| DnsHost | string ASCII fixa | 128 bytes | Nome DNS do servidor, ou vazio. |

**Leitura:** nome (`FixedString32Bytes`), `X`, `Y`, 4 bytes de endereço, `Port`, `DnsHost` (`FixedString512Bytes`); termina com `Remaining == 0`.
