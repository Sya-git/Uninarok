# RESURRECTION

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_RESURRECTION` |
| **ID do pacote** | `0x0148` |
| **Tamanho declarado** | 8 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_resurrection` (sem struct) (verificado em 2026-11-22, SPEC-0011 T0.1). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_resurrection` para a área quando uma unidade morta é revivida no lugar: `@raise`, skills de ressurreição e `pc_respawn` quando o warp falha.

**Descrição:** Uma unidade morta se levanta onde está caída.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0148`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade revivida. |
| Type | `ushort` | 2 bytes | Sempre `0`. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
