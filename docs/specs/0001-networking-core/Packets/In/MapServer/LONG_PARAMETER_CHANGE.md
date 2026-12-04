# LONG_PARAMETER_CHANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_LONGLONGPAR_CHANGE` |
| **ID do pacote** | `0x0ACB` |
| **Tamanho declarado** | 12 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` (`PACKET_ZC_LONGLONGPAR_CHANGE`), vars de `clif_updatestatus` (verificado em 2026-11-22, SPEC-0011 T0.1). Captura: sim, SPEC-0010 `world-*.bin` (28; vars 1, 2, 22, 23) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_updatestatus` para EXP e zeny quando `PACKETVER_MAIN_NUM` ≥ 20170906. Substitui `ZC_LONGPAR_CHANGE` (`0x00B1`), que nunca é enviado nesta versão.

**Descrição:** Um valor de estado de 64 bits do próprio personagem.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0ACB`. |
| VarId | `ushort` | 2 bytes | Qual valor (`enum status_point_types`): `1` EXP base, `2` EXP de job, `20` zeny, `22` EXP base para o próximo nível, `23` EXP de job para o próximo nível. |
| Value | `long` | 8 bytes | Novo valor. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`. A SPEC-0011 lê as vars 1, 2, 22 e 23 e ignora a 20.
