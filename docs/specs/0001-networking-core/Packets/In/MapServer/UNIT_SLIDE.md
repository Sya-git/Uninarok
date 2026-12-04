# UNIT_SLIDE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_HIGHJUMP` |
| **ID do pacote** | `0x01FF` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_slide` (verificado em 2026-11-22, SPEC-0010 T0.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_slide` (knock-back via `clif_blown`, high jump, body relocation) para a área, incluindo a própria unidade.

**Descrição:** Move uma unidade para uma célula de uma só vez, sem andar, mesmo para uma célula que não é caminhável. Uma unidade sentada continua sentada.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01FF`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade. |
| X | `ushort` | 2 bytes | Célula X. |
| Y | `ushort` | 2 bytes | Célula Y. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
