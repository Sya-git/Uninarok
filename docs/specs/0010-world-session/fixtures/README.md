# Fixtures da SPEC-0010

## Caminhos de referência: `paths-<map>.bin` (T3.4, FR-10)

Os caminhos que o próprio Hercules encontra entre células aleatórias, escritos pelo plugin `uninarok_pathdump` (`Hercules-2026.09/src/plugins/uninarok_pathdump/`), que chama o `path->search` do servidor (A* e easy path) e o `path->search_long`.

| Arquivo | Mapa | Semente | Pares | Servidor |
|---|---|---:|---:|---|
| `paths-prontera.bin` | prontera, 312 × 392 | 1001 | 10,000 | `Hercules-2026.09/` deste repositório, fontes no commit `6daf337f8`, build de debug de 12/11/2026, `PACKETVER` 20220406, map cache renewal dos dados do cliente |
| `paths-izlude.bin` | izlude, 268 × 300 | 1002 | 10,000 | idem |
| `paths-prt_fild08.bin` | prt_fild08, 400 × 400 | 1003 | 10,000 | idem |

Feitos em 22/11/2026, por mapa; feitos de novo com as mesmas sementes em 22/11/2026 para a T0.2 da SPEC-0011 (flag 32; todos os outros bytes inalterados; à vista: prontera 4,800, izlude 4,224, prt_fild08 7,937) (a partir de `Hercules-2026.09/`; o servidor roda em modo mínimo, não precisa de banco de dados e termina sozinho):

```powershell
bin/map-server.exe --load-plugin uninarok_pathdump --uninarok-paths prontera,1001,10000,../docs/specs/0010-world-session/fixtures/paths-prontera.bin
```

Resultados das execuções: prontera 6,791 encontrados, 371 sem caminho até uma célula transitável, 2,564 longos demais; izlude 5,490 / 66 / 1,794; prt_fild08 8,224 / 218 / 2,512.

Build: `ninja plugin.uninarok_pathdump` em `Hercules-2026.09/build` (ambiente do Visual Studio), depois copie `build/src/plugins/uninarok_pathdump/uninarok_pathdump.dll` para `bin/herc-plugins/`. O plugin não está em `conf/plugins.conf`: uma inicialização normal não o carrega.

Formato (little-endian): `UNPF`, versão 1 (`u32`), nome do mapa (16 B), largura, altura (`u16`), semente, pares (`u32`), FNV-1a sobre um byte por célula, 1 = transitável (`u32`). Por par: x0, y0, x1, y1 (`u16`), flags (`u8`: 1 destino transitável, 2 A* encontrou, 4 easy path encontrou, 8 linha reta livre, 16 o servidor aceita a caminhada: 17 células, 14 sem linha reta, 32 linha de visão livre: `path->search_long` com `CELL_CHKWALL`, a checagem de ataque de `battle_check_range`, adicionada para a T0.2 da SPEC-0011), comprimento do A*, comprimento do easy (`u8`), os passos do A*, os passos do easy (direções 0 a 7, um byte cada).

## Sessões gravadas: `world-*.bin`, `world-*.view.txt` (T0.5, FR-3, FR-18)

O que o servidor de mapa enviou ao personagem de desenvolvimento `DevHero` (uma conta de teste do servidor local, grupo 99 para a sessão por meio do plugin), gravado com o capture tee da SPEC-0001 (`UNINAROK_NET_TRACE`) em 22/11/2026: os bytes recebidos de uma conexão de mapa, desde o primeiro. Servidor: como acima, com `uninarok_pathdump --uninarok-walklog <arquivo> --uninarok-gm <conta>`.

| Arquivo | Sessão |
|---|---|
| `world-prontera` | entra em prontera em 156,191 e fica 60 s entre NPCs (nenhum outro jogador estava online); um sentar recusado no final |
| `world-prt_fild08` | nove minutos em prt_fild08: um script caminha com o personagem (273 caminhadas) entre os monstros do mapa, zumbis, lobos e esqueletos invocados o perseguem e o atingem; `@killmonster` os mata duas vezes e seus itens caem |
| `world-warp` | entra em prontera em 156,40, caminha para dentro do warp sul e para em prt_fild08 |

`<nome>.view.txt` é a última olhada que o plugin deu no jogador antes do fim da sessão: `A tick account map x y`, depois, por entidade à vista, `U id type class x y walking state` (type 1 jogador, 2 monstro, 32 item, 128 NPC; class é o id do item no caso de um item), depois `E count`. A partir da T0.2 da SPEC-0011 o plugin também escreve, uma vez por segundo antes de cada linha `A`, `S tick account hp max_hp sp max_sp base_level job_level base_exp job_exp next_base_exp next_job_exp` (o status do próprio jogador), e a linha `U` de um monstro termina com `hp max_hp`; os arquivos acima são mais antigos e não têm nenhum dos dois. Nenhum arquivo contém o nome da conta nem a senha (ambos foram procurados).

## Log de caminhadas: `walklog-prt_fild08.txt` (T3.8, FR-6, FR-10)

Toda caminhada que começou em prt_fild08 durante a sessão `world-prt_fild08`, com o caminho que o servidor escolheu: `W tick map id type easy speed x y to_x to_y steps` (type 1 jogador, 2 monstro; easy 1 quando o servidor usou seu easy path, uma perseguição). 2,763 caminhadas de monstros (365 easy), 273 caminhadas do jogador.
