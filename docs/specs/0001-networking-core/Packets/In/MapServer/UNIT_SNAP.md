# UNIT_SNAP

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_FASTMOVE` |
| **ID do pacote** | `0x08D2` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `clif_snap` (`clif.cpp`, montado à mão) (verificado em 2026-12-06, SPEC-0015 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_snap` para a área (Body Relocation e afins); Shadow Jump e knock-back usam `UNIT_SLIDE` (`0x01FF`).

**Descrição:** Uma unidade desliza de uma vez até uma célula (SPEC-0015 FR-4).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x08D2`. |
| UnitId | `uint` | 4 bytes | ID da unidade. |
| X | `ushort` | 2 bytes | Célula X. |
| Y | `ushort` | 2 bytes | Célula Y. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.
