# ROOM_ROLE_CHANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ROLE_CHANGE` |
| **ID do pacote** | `0x00E1` |
| **Tamanho declarado** | 30 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (`clif_chatRoleChange`), igual ao do rAthena (verificado em 2026-12-14, SPEC-0022 T1.6). Captura: não |
| **Aloca** | pacote frio: aloca o texto |

**Uso no Hercules:** Enviado em pares por `clif_changechatowner`: um nome vira membro, outro vira dono. Quando o dono sai, os dois trazem o nome do novo dono.

**Descrição:** Mudança de papel (SPEC-0022 FR-27).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00E1`. |
| Role | `int` | 4 bytes | 0 dono, 1 membro. |
| Name | texto | 24 bytes | Windows-1252. |
