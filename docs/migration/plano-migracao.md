# Plano de migração: Hercules → rAthena

| | |
|---|---|
| **Status** | Proposta (não é um plano SDD; cada fase com código de produção vira spec) |
| **Data** | 2026-12-09 |
| **Ler antes** | [diferencas-pacotes.md](diferencas-pacotes.md), [relatorio-carga.md](relatorio-carga.md) |

## 1. Ideia central

Adaptar o cliente **sem quebrar o Hercules**, validar no rAthena e só então desligar o antigo. Enquanto o corte não acontece, voltar atrás é só subir o Hercules.

```mermaid
flowchart LR
    F0[Fase 0<br/>servidor rAthena pronto] --> F1[Fase 1<br/>cliente aceita os dois]
    F1 --> F2[Fase 2<br/>dados e ferramentas]
    F2 --> F3{Fase 3<br/>validação em jogo}
    F3 -- falhou --> F1
    F3 -- passou --> F4[Fase 4<br/>corte]
```

## 2. Decisões do dono antes de começar

| Decisão | Sugestão |
|---|---|
| Qual revisão do rAthena fixar? | Trocar a cópia sem histórico por um clone ou *submodule* num commit conhecido, para receber correções de segurança |
| Onde versionar a configuração? | `conf/import/` é ignorado pelo `.gitignore` do rAthena; guardar um modelo sem senhas no repositório |
| Banco definitivo | Criar um banco `ragnarok` e um usuário próprio (exige o administrador do MariaDB) |
| 4ª classe e conteúdo renewal novo entram no escopo? | Se não, a vantagem da troca diminui |

## 3. Fases

### Fase 0: servidor (feita em parte)

| Item | Estado |
|---|---|
| `PACKETVER` 20220406 em `src/custom/defines_pre.hpp` | Feito (sem commit) |
| Build Release x64 por `rAthena.sln` | Feito |
| Banco de teste `test_loadrath` com `main.sql` e `logs.sql` | Feito |
| Configuração em `conf/import/` (abaixo) | Feito (não versionado) |
| Banco definitivo e conta GM | Falta |

Configuração aplicada:

| Arquivo | Conteúdo | Motivo |
|---|---|---|
| `inter_conf.txt` | Conexões apontando para `test_loadrath` | Banco de teste |
| `packet_conf.txt` | `allow: 127.0.0.1` | Proteção contra DDoS |
| `char_conf.txt` | PIN desligado; `start_point: iz_int,18,26`; `char_ip` local | O cliente não trata PIN nem tem as cenas `iz_int01` a `04` |
| `map_conf.txt` | `char_ip` e `map_ip` locais | Evitar detecção do IP da rede |

Comando de build:

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" rathena-master\rAthena.sln /p:Configuration=Release /p:Platform=x64 /m
```

### Fase 1: cliente (spec nova)

Itens P1 a P5 de [diferencas-pacotes.md](diferencas-pacotes.md). Todos podem continuar funcionando no Hercules (inferido dos layouts; testar):

| Item | Como manter os dois |
|---|---|
| P1 slot | Ler `u8` + `u8`: no Hercules o byte alto do slot é 0 |
| P2 sentar/pegar | Tratar `0x008A` e os tipos 1 a 3 de `0x08C8` |
| P3 HP | `0x0977` é só um pacote a mais |
| P4 recusa | Aceitar `0x0B02` e `0x083E` |
| P5 tick | Gravar o tick nos bytes 14 e 18 |

Junto: gerar a tabela de tamanhos a partir do rAthena e atualizar a referência de pacotes da SPEC-0001.

### Fase 2: dados e ferramentas (spec nova)

1. **Importadores:** ler YAML do rAthena no lugar dos `.conf` e `.h` do Hercules (itens, skills, tipos de unidade, causas de falha).
2. **Células de mapa:** gerar o `map_cache.dat` do rAthena a partir dos GRFs, usando os membros do GRF.
3. **Referência de caminhada:** substituir o plugin `uninarok_pathdump`. O rAthena não tem plugins; avaliar uma ferramenta em `src/tool` ou manter o Hercules só para isso.
4. **Regras:** revisar `display_skill_fail`, `attack_walk_delay` e o equivalente de `display_fake_hp_when_dead`.

### Fase 3: validação

Roteiro mínimo, jogando contra o rAthena:

- [ ] Login certo e senha errada
- [ ] Criar, escolher e entrar com personagem de cabelo colorido
- [ ] Andar, ver outros andando, atacar, pegar item, sentar e levantar
- [ ] Barra de HP de monstro
- [ ] Skills em alvo e no chão, recarga e falha
- [ ] Trocar de mapa, morrer e voltar
- [ ] Uma hora de sessão sem pacote desconhecido
- [ ] Bot de carga no mesmo patamar do relatório

### Fase 4: corte

- Trocar as citações ao Hercules em `CLAUDE.md`, `.claude/agents/sdd-spec-writer.md`, `docs/devtools-commands.md`, README, BACKLOG e specs abertas.
- Remover `Hercules-2026.09` quando nada mais depender dele.

## 4. Efeito sobre as specs pendentes

| Spec | Quando implementar |
|---|---|
| 0016, 0018 | Já: não dependem do servidor |
| 0017 | Depois de P2 |
| 0019 | Janela e pacotes já; **dados e cast (T1.1, T1.4 a T1.7, T1.9) depois da fase 2**, após ajustar o plano |
| 0020 | Já, corrigindo a premissa H3 |

## 5. Riscos

| Risco | Mitigação |
|---|---|
| Pacote desconhecido derruba a conexão | Tabela gerada do rAthena e sessão longa na fase 3 |
| Diferenças de regra (dano, tempos) não comparadas | Comparar as skills usadas na fase 3 |
| rAthena muda sem releases | Fixar um commit e atualizar de propósito |
| Muito tráfego em telas cheias (3 a 6 vezes o do Hercules) | Avaliar na fase 3 enviar o pacote curto de movimento (`0x0086`) no rAthena e medir de novo |
| Entradas em massa recusadas (fila de 5 conexões, nos dois) | Aumentar a fila em `socket.cpp` e fazer o cliente tentar de novo |
| Falhas de segurança já publicadas no rAthena | Atualizar antes de expor o servidor |
