# Uninarok no rAthena: o que muda

Comparação entre o Hercules local (`Hercules-2026.09`) e o rAthena `master` (commit `1c33058`), para `PACKETVER` 20220406. Feita só por leitura de fontes: nenhum servidor rAthena foi compilado nem testado. "Não conferido" quer dizer isso mesmo.

## 1. Veredito

**A migração custa pouco no protocolo e médio no resto.** Nas estruturas de mapa conferidas (entrada, unidades, movimento, dano, itens, inventário, skills, status, nomes) o formato é o mesmo. O rAthena trata 20220406 como cliente *main*, sem ofuscação (chaves zero), como o Hercules.

Estimativa: poucos dias na rede já pronta, mais um trabalho separado nos importadores que leem o banco do servidor.

Maiores riscos, em ordem:

1. **PIN**: o rAthena não envia o estado sozinho. O cliente tem de pedir (`0x08C5`). Com o PIN desligado, nada chega.
2. **Login recusado** usa `0x083E`, que o cliente não trata: a recusa some sem motivo.
3. **Slot do personagem**: os 2 bytes lidos como slot são, no rAthena, slot (1 byte) e cor do cabelo (1 byte).
4. **Importadores**: o banco é `.yml`, não o `.conf` do Hercules (itens, skills, árvore de skills, constantes de código).
5. **Padrões diferentes**: PIN ligado, Refinery UI ligada, 15 slots, taxa de vendinha, peso "pesado" em 70%, presença e loja de cash vazias.

## 2. Rede e protocolo

| Ponto | Hercules | rAthena | O que fazer |
|---|---|---|---|
| Compilação | `PACKETVER` 20220406 | Padrão 20211103 | Definir 20220406 em `src/custom/defines_pre.hpp` |
| Ofuscação | Chaves zero | Chaves zero | Nada |
| IDs cliente → servidor já implementados | — | Mesmos | Nada |
| `0x0436` entrar no mapa (23 bytes) | tick no offset 18 | tick no offset **14** | Escrever o tick no offset certo. Hoje o rAthena leria zero (efeito provável: nenhum) |
| Login recusado | `0x006A` / `0x0B02` | **`0x083E`** (26 bytes, mesmo layout do `0x0B02`) | Tratar `0x083E` |
| PIN | Servidor envia `0x08B9` | Só responde a **`0x08C5`** (6 bytes); desligado, não responde | Pedir o estado e não esperar para sempre. Hoje o auto-login trava ao criar o 1º personagem |
| PIN ligado e não informado | — | Outro pacote (ex.: selecionar) **desconecta** | Só selecionar ou criar depois do PIN aceito |
| Registro de personagem (175 bytes) | Slot em 2 bytes | Slot 1 byte + cor do cabelo 1 byte | Ler o slot como 1 byte (vale nos dois) |
| Estruturas de mapa conferidas | — | Iguais | Nada |
| Tabela de tamanhos | Derivada do cliente (`packets2022_len_main.h`) | Não há tabela equivalente completa | **Manter a atual** (vale para o cliente, não para o servidor) e acrescentar `0x0210` (22) e `0x0C0C` (4), que faltam nela. Um ID ausente derruba a conexão |
| Ociosidade e keepalive | `stall_time` 60 s | `stall_time` 60 s | Nada |
| Caminho no mapa | `path.cpp`, máximo 17 e 14 com obstáculo | Mesma ordem, heurística e limites | Nada (desempate do heap não conferido) |
| Tipos de célula (GAT) | 0 a 6 | Iguais | Nada |

A varredura de tamanhos cobriu os pacotes com estrutura ou ID literal no código; não é prova completa. Antes de migrar, fazer uma captura real e decodificar sem sobra.

Fora da rede:

- **Importadores** (SPEC-0008 e SPEC-0014): leem `item_db.conf`, `skill_db.conf`, `skill_tree.conf`, `skill.h` e `clif.h` do Hercules. Precisam de leitores para os `.yml` e cabeçalhos do rAthena.
- **Comportamento de skills** (SPEC-0015) e fórmulas de combate (SPEC-0011): não conferidos skill a skill.
- `attack_walk_delay`: 15 no Hercules, 0 no rAthena. É do servidor; configuração.
- Aparência de arma e escudo (SPEC-0009, SPEC-0011): não conferido em detalhe.

## 3. Specs 0021 a 0042

Impacto: **nenhum**, **config** (ajustar o rAthena) ou **cliente** (mudar o cliente).

| Spec | Regra assumida | Hercules | rAthena | Impacto |
|---|---|---|---|---|
| 0021 | Nível e HP do monstro desligados no nome; barra de HP ligada | `show_mob_info` 0 | Igual | nenhum (formato de grupo/guild/título: mesma estrutura) |
| 0022 | Habilidade básica 2/3/4 (emote, sentar, sala); 1 emote/s; 20 bloqueados; sala 36/8 | Assumido | Igual (aceita também a básica de Doram) | nenhum |
| 0023 | PIN desligado | Desligado | **Ligado e obrigatório** por padrão | config + cliente (ver §2) |
| 0023 | 12 slots | 12 | **15** sem VIP | nenhum, se o cliente usar o valor recebido |
| 0023 | Criação sem atributos; mapa inicial `iz_int`; exclusão em 24 h | Assumido | Igual (há `iz_int01` a `04`; Doram em `lasa_fild01`) | config: converter os mapas ou fixar um só |
| 0023 | Exclusão pede data de nascimento; bloqueada por grupo/guild; nome com 4+ | Assumido | Padrões equivalentes; só letras, números e espaço no nome | nenhum |
| 0024 | Espera de 10 s para sair após lutar | 10 s | Igual | nenhum |
| 0025, 0026 | Limite de "pesado" enviado pelo servidor (local 50%) | 50% | **70%** (renewal) | config |
| 0026 | 100 espaços + 100 de expansão; identificar com um clique `0x0A35` | Assumido | Igual | nenhum |
| 0027, 0028 | Equipamento, diálogo | — | Sem diferenças conhecidas (pacotes de equipamento e diálogo não conferidos) | nenhum |
| 0029 | Loja de NPC: cancelar envia lista vazia (`0x00C8`/`0x00C9`) | Não prende o personagem (`pc_cant_act` não inclui `npc_shopid`); lista vazia só recebe resposta de falha | Mesmos IDs e formatos, mas **prende** o personagem (sem andar, atacar ou clicar em NPC, com aviso de ocupado) desde que a lista abre (`npc_shopid`, `pc_cant_act2`) até chegar uma lista de compra ou venda, mesmo vazia (lista de compra vazia vira `PURCHASE_FAIL_COUNT`) | nenhum: o cliente envia a lista vazia ao cancelar nos dois servidores |
| 0030 | 600 itens; ordenação do servidor desligada; `@storage` fora do grupo comum | Assumido | Igual. Há também armazéns premium e expansão VIP | nenhum (usar o nome e o limite recebidos) |
| 0030 | Usar item com o armazém aberto é recusado | Assumido | não conferido | — |
| 0031 | Grupo 12, amigos 40, divisão igual até 15 níveis | Assumido | Igual | nenhum |
| 0032 | Estados por opção e por status; `9999` sem tempo | Assumido | Estruturas iguais; lista de status e `9999` não conferidos | — |
| 0033 | Posições do grupo a cada ~1 s | Assumido | `party_update_interval` 1000 | nenhum (navegação pedida pelo servidor não conferida) |
| 0034 | Até 3 objetivos por missão | 3 | 3 | nenhum |
| 0035 | Carrinho 100 espaços, peso 8.000; visuais nos níveis 40/65/80/90/100/110/120/130 | Assumido | Igual | nenhum |
| 0035 | Carrinho como status; falcão e montaria como opção; `@mount` | Assumido | Mesmos mecanismos (`@mount` é apelido de `@mount_peco`); botão de retirar não conferido | — |
| 0036 | Troca a 2 células; vendinha a 3 de um NPC; preço até 1 bilhão | Assumido | Igual | nenhum |
| 0036 | Taxa de 2% do vendedor | 2% | **5%, só a partir de 100.000.000 z** | config |
| 0036 | Loja de compra: 99.990.000, 9.999, sem carta, até 5 itens; vendinha 2 + nível | Assumido | Igual | nenhum |
| 0037 | 3 aliadas/inimigas, taxa até 50%, Emperium, armazém 100 por nível | Assumido | Igual | nenhum |
| 0037 | Emblema BMP 8/24 pela conexão de mapa; GIF pelo serviço web | Assumido | Também aceita pelo mapa, mas **recusa mais de 80% transparente** (Hercules: 100%); há envio por versão via web (`0x0B46`) | nenhum (tratar a recusa) ou config |
| 0038 | Refinery UI desligada | Desligada | **Ligada**: o refinador de +11 abre a UI em vez de conversar | config (`feature.refineui: off`) |
| 0038 | Listas de carta, identificação e fabricação | — | Não conferido | — |
| 0039 | Nome de pet e homúnculo uma vez; alimentação automática | Assumido | Igual (`pet_rename`, `hom_rename` desligados). Evolução de pet ligada | nenhum |
| 0040 | 5 anexos, peso 2000, 100/dia, 15 + 15 dias, taxa 2500 + 2%, título até 40 bytes, texto 500 | Assumido | Igual; banco ligado | nenhum |
| 0041 | Presença ligada, evento vencido em 2018 | Assumido | Ligada, mas **sem evento** no banco padrão | config |
| 0041 | Loja de cash com itens do servidor | Assumido | Banco de itens padrão **vazio** | config |
| 0041 | **Reputação não existe no servidor** | Não tem | **Tem** (banco e envio da lista ao entrar) | cliente, se quiser a janela |
| 0041 | 357 conquistas, 16 títulos | Assumido | Ligadas; contagens não conferidas | config/dados |
| 0042 | IDs 722, 1285 a 1288, 1324 a 1363 | Assumido | Não conferido | — |

Comandos `@` usados na aceitação (`@where`, `@storage`, `@kami`, `@monster`, `@refine`, `@effect`, `@mount`) existem nos dois. As permissões ficam em `conf/groups.yml` e o grupo de jogadores quase não tem comandos.

## 4. Como escrever as specs para valer nos dois

1. **Cabeçalho e §6**: trocar "PACKETVER 20220406 (Hercules)" por "PACKETVER 20220406". Dizer "o servidor" nos requisitos e critérios ("num servidor local").
2. **Números são do servidor**: escrever "o valor que o servidor envia ou configura". Valor padrão só como nota, sem virar requisito.
3. **Regras sem envio ao cliente** (taxa de vendinha, divisão igual, limites de alianças): não repetir no cliente; mostrar a resposta do servidor.
4. **Ajustes por spec**:

| Spec | Ajuste |
|---|---|
| 0001 (emenda) | `0x083E`; tick do `0x0436`; slot de 1 byte; pedido de PIN `0x08C5`; `0x0210` e `0x0C0C` na tabela |
| 0023 | FR-7/8: o cliente pede o estado do PIN e segue sem resposta quando desligado. FR-9: slots informados pelo servidor. §6: tirar "12 slots" e "PIN vem desligado" |
| 0025, 0026 | Manter "limite enviado pelo servidor"; tirar o "50%" |
| 0030 | Limite e nome vêm do servidor; "600" só como nota |
| 0036 | Tirar "2%" como regra |
| 0037 | FR-18: recusa do servidor (inclusive transparência demais) mostra aviso |
| 0038 | OQ-1: refino por conversa exige a Refinery UI desligada no servidor, nos dois |
| 0041 | Reputação fora de escopo "nesta spec", sem dizer que o servidor não a tem. Presença e loja de cash dependem de dados configurados |
| 0014 (dados) | Fonte do banco do servidor trocável (`.conf` ou `.yml`) |

Se a migração for decidida, vale uma spec própria para: os itens da linha 0001, os importadores, a configuração do servidor e uma rodada de capturas.
