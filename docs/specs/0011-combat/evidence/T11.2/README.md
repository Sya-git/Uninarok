# Evidência T11.2: a marca de alvo no overlay (FR-16, FR-12)

## A imagem
Encontrada nos dados extraídos do cliente: `sprite/cursors` quadro 6 (14 x 10 px), o losango de `evidence/T0.3/mark_sprite_26x18_x8.png`. Um template match desse quadro, escalado para 22 x 15, no quadro do cliente original em 17,63 s de `Ragnarok 2026-11-22 22-32-58.mp4` pontua 0,975. É exibida a 22 x 15 px de tela (`TargetMarkSizePx`). Ver `combat-reference.md`.

## Verificação ao vivo (2026-11-23, Hercules local, prt_fild08, Play Mode a partir do Bootstrap, game view 1920 x 1080)
Um script descartável (não mantido) gerou porings com `@monster 1002`, chamou `OwnCombat.Attack(id, continuous)` e tirou um `ScreenCapture` a cada 0,2 a 0,3 s, registrando `OwnCombat.State` e `MarkedTarget` (`continuous_log.txt`, `single_log.txt`).

Ataque contínuo (`continuous_*.png`, `Attack(id, true)`): a marca fica sobre o poring enquanto ele se aproxima (t 0 a 0,9 s) e enquanto ataca (1,2 a 2,8 s), e some no primeiro quadro após a morte (3,09 s, estado Idle).
- `continuous_1_approach.png`, `continuous_2_attacking_mark.png`: marca presente (no segundo, sobre o poring ao lado do personagem, com um número de dano).
- `continuous_3_after_kill_no_mark.png`: sem marca.

Ataque único (`single_*.png`, `Attack(id, false)`): a marca aparece durante a aproximação (0 a 0,7 s), permanece depois que o golpe foi enviado (estado Idle em 0,87 s) até o momento do acerto do golpe, e some a partir de 1,48 s (`TargetMarkSingleMs` = 0).
- `single_1_approach.png`, `single_2_after_blow_mark.png`, `single_3_last_mark_frame.png`: marca presente.
- `single_4_mark_gone.png`: marca ausente.

Ao lado dos quadros do cliente original: `../T0.3/mark_single_22-32-58_t16.8-18.9.jpg` (ataque único), `../T0.3/mark_poring_follow_22-32-58_t4.0-5.4.jpg` (ataque contínuo), `../T0.3/mark_sprite_26x18_x8.png`.

Não verificado: o momento exato em que a marca de um ataque único some em comparação com o original, além do que o T0.3 mediu; as capturas ao vivo mostram que ela some em cerca de 0,6 s após o golpe ser enviado, sendo o momento do acerto a regra em `OwnCombat`. A altura sobre uma unidade que não seja um poring não foi comparada.
