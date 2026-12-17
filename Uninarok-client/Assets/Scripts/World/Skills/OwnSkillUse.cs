using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Networking.Client;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>O que o uso de skills próprio está fazendo (PLAN-0015 4.3).</summary>
    public enum SkillUseState : byte { Idle, Armed, Approaching, Requested }

    /// <summary>
    /// O que houve com um pedido de uso; só <see cref="Sent"/> enviou um pedido agora. <see cref="NoData"/>: nada armado para o
    /// clique, ou a skill armada sumiu da lista. <see cref="Locked"/>: personagem travado (SPEC-0028 FR-8).
    /// </summary>
    public enum SkillUseResult : byte { Sent, Armed, Approaching, NotInGame, Dead, Sitting, Casting, Delay, NotLearned, LevelTooHigh, Passive, NotAllowedTarget, NoPath, NoData, Locked }

    /// <summary>
    /// O uso de skills do personagem próprio (SPEC-0015 FR-2, FR-3, FR-7, FR-9; PLAN-0015 4.3): pede ao servidor só o que ele
    /// aceitaria, anda até o alcance antes (S4: fora do alcance o pedido é descartado sem resposta) e reage ao silêncio do
    /// servidor (D4). Regras puras sobre o modelo, sem cena. Nada se aloca por frame (FR-15); só o primeiro aviso por id e as
    /// linhas info. Thread principal.
    /// </summary>
    public sealed class OwnSkillUse
    {
        // NV_TRICKDEAD: quem finge de morto só pode usá-la, para se levantar (SPEC-0015 FR-4; o servidor recusa as outras).
        const int TrickDeadSkill = 143;
        // MC_IDENTIFY: o servidor não devolve pacote de uso, então ela não espera resposta (SPEC-0026 FR-16; PLAN-0026 H13).
        const int IdentifySkill = 40;

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly NetworkFlow _flow;
        readonly RangeApproach _approach = new RangeApproach();
        readonly HashSet<int> _warned = new HashSet<int>();
        SkillDatabase _db;

        // Os valores de SkillSettings; os padrões são os mesmos.
        int _approachRepeatMs = 200;
        int _replyWatchMs = 600;
        int _replyRetries = 2;

        SkillUseState _state;
        // A skill escolhida: id, nível pedido, inf e alcance do servidor, tipo de alvo.
        int _skill, _level, _inf, _range;
        SkillTarget _target;
        // O alvo do clique: uma unidade (com ou sem Shift) ou uma célula.
        uint _targetId;
        bool _onCell, _shift;
        int _cellX, _cellY;
        // O último pedido de andar até o alvo: quando, e a célula do alvo então.
        uint _askedAt;
        int _askedX, _askedY;
        // O watchdog (D4): quando foi o último pedido, quantos sem resposta, uma célula a menos de alcance por silêncio.
        bool _sentOnce;
        uint _sentAt;
        int _retries;
        int _caution;

        internal OwnSkillUse(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
        }

        /// <summary>Os valores de <see cref="SkillSettings"/> e o catálogo (pode ser nulo: sem textos de recusa nem flags).</summary>
        internal void Use(SkillSettings settings, SkillDatabase db)
        {
            _db = db;
            if (settings == null) return;
            _approachRepeatMs = settings.ApproachRepeatMs;
            _replyWatchMs = settings.ReplyWatchMs;
            _replyRetries = settings.ReplyRetries;
        }

        public SkillUseState State => _state;

        /// <summary>Opção Curar sem Shift (SPEC-0024 FR-9): suporte em monstro sem segurar Shift. Escrita por <c>WorldSession.ApplyOptions</c>.</summary>
        public bool NoShift { get; internal set; }

        /// <summary>A skill escolhida (armada, em aproximação ou pedida); 0 em <see cref="SkillUseState.Idle"/>.</summary>
        public int ArmedSkill => _skill;

        public int ArmedLevel => _level;

        public SkillTarget ArmedTarget => _target;

        /// <summary>
        /// Pede ao servidor um nível a mais da skill, só em jogo e se ela pode subir. O nível muda na resposta do servidor.
        /// Falso: nada foi enviado.
        /// </summary>
        public bool Learn(int skillId)
        {
            if (!_session.Own.TryGet(out _, out _)) return false;
            if (!_session.Skills.TryGet(skillId, out var s) || !s.Upgradable) return false;
            return _client.Send(new UPGRADE_SKILL((ushort)skillId));
        }

        /// <summary>
        /// Escolhe uma skill aprendida, no nível dado (0: o aprendido). Si mesmo: pede já ao próprio id, sem armar. Unidade ou chão:
        /// arma, também durante um cast ou delay (o bloqueio vale no clique). Recusada: nada muda.
        /// </summary>
        public SkillUseResult Choose(int skillId, int level = 0)
        {
            var result = CheckOwn(out _, out _, skillId);
            if (result != SkillUseResult.Sent) return result;
            if (!_session.Skills.TryGet(skillId, out var s) || s.Level <= 0) return SkillUseResult.NotLearned;
            if (s.Target == SkillTarget.Passive) return SkillUseResult.Passive;
            int lv = level <= 0 ? s.Level : level;
            if (lv > s.Level) return SkillUseResult.LevelTooHigh; // FR-3: /skill bash 11 com nível 10

            uint now = _session.Clock.Now;
            if (s.Target == SkillTarget.Self)
            {
                result = CheckBusy(skillId, now);
                if (result != SkillUseResult.Sent) return result;
                Choose(s, lv);
                _targetId = OwnId;
                bool sent = Send(now);
                if (skillId == IdentifySkill) Idle(); // sem watchdog: o silêncio faria pedir de novo (H13)
                return sent ? SkillUseResult.Sent : SkillUseResult.NotInGame;
            }
            Choose(s, lv);
            _state = SkillUseState.Armed;
            return SkillUseResult.Armed;
        }

        /// <summary>
        /// O clique numa unidade com a skill de unidade armada: ofensiva só em monstro vivo, suporte no próprio ou em jogador vivo e
        /// em monstro só com Shift. Ao alcance pede já; senão anda até o alcance e pede no <see cref="Tick"/>. Recusado: segue armada.
        /// </summary>
        public SkillUseResult UseOnUnit(uint id, bool shift)
        {
            if (_state != SkillUseState.Armed) return SkillUseResult.NoData;
            shift |= NoShift; // FR-9: com a opção, a skill de suporte em monstro dispensa o Shift
            if (_target != SkillTarget.Unit || SkillRules.IsTrap(_inf)) return SkillUseResult.NotAllowedTarget; // R9
            var result = CheckOwn(out var model, out int own);
            if (result != SkillUseResult.Sent) return result;
            if (!_session.Skills.TryGet(_skill, out var s)) return SkillUseResult.NoData;
            if (id == 0 || !model.TryGetSlot(id, out int slot)) return SkillUseResult.NotAllowedTarget;
            ref readonly var e = ref model[slot];
            if (e.IsItem || !SkillRules.Allows(s, e.Kind, e.State, id == model.OwnId, shift)) return SkillUseResult.NotAllowedTarget;

            uint now = _session.Clock.Now;
            result = CheckBusy(_skill, now);
            if (result != SkillUseResult.Sent) return result;
            _targetId = id;
            _shift = shift;
            _onCell = false;
            return Start(model, own, now);
        }

        /// <summary>O clique numa célula com a skill de chão armada; como <see cref="UseOnUnit"/>.</summary>
        public SkillUseResult UseOnCell(int x, int y)
        {
            if (_state != SkillUseState.Armed) return SkillUseResult.NoData;
            if (_target != SkillTarget.Ground || SkillRules.IsTrap(_inf)) return SkillUseResult.NotAllowedTarget; // R9
            if ((uint)x > ushort.MaxValue || (uint)y > ushort.MaxValue) return SkillUseResult.NotAllowedTarget;
            var result = CheckOwn(out var model, out int own);
            if (result != SkillUseResult.Sent) return result;

            uint now = _session.Clock.Now;
            result = CheckBusy(_skill, now);
            if (result != SkillUseResult.Sent) return result;
            _targetId = 0;
            _onCell = true;
            _cellX = x;
            _cellY = y;
            return Start(model, own, now);
        }

        /// <summary>
        /// Skill vinda de item (<c>0x0147</c>): no próprio, sem exigir a skill aprendida (SPEC-0026 FR-16). Não confere cast, delay
        /// nem cooldown, não espera resposta e não mexe na skill escolhida; enviada, o ataque acaba.
        /// </summary>
        internal SkillUseResult UseFromItem(int skillId, int level)
        {
            var result = CheckOwn(out _, out _, skillId);
            if (result != SkillUseResult.Sent) return result;
            if (!_client.Send(new USE_SKILL_TO_ID((ushort)level, (ushort)skillId, OwnId))) return SkillUseResult.NotInGame;
            _session.Combat.Cancel();
            return SkillUseResult.Sent;
        }

        /// <summary>Clique direito, Esc, troca de mapa: esquece a skill e o alvo, não envia nada.</summary>
        public void Cancel() => Idle();

        /// <summary>
        /// Ataque ou andar do jogador (PLAN-0015 4.3 "Combate"): cancela só uma skill armada ou em aproximação; um pedido enviado
        /// segue esperando a resposta.
        /// </summary>
        internal void Interrupt()
        {
            if (_state == SkillUseState.Armed || _state == SkillUseState.Approaching) Idle();
        }

        /// <summary>
        /// Sem andar durante o cast próprio (S14, FR-7): exceto flags de free-cast da skill, ou Free Cast aprendida em skill não-guild.
        /// </summary>
        public bool WalkLocked(uint now)
        {
            var casts = _session.Casts;
            if (!casts.OwnCasting(now)) return false;
            return SkillRules.WalkLocked(true, _session.Skills.HasFreeCast, FlagsOf(casts.OwnSkillId));
        }

        /// <summary>Uma vez por frame, depois do <c>Advance</c> do modelo e do <c>OwnCombat.Tick</c>, com o tempo do servidor.</summary>
        public void Tick(uint now)
        {
            if (_state == SkillUseState.Idle || _state == SkillUseState.Armed) return;
            if (!_session.Own.TryGet(out var model, out int own) || model[own].State != EntityState.Standing || !TargetValid(model, out int target))
            {
                Idle();
                return;
            }
            if (_state == SkillUseState.Requested)
            {
                Watch(model, own, now);
                return;
            }

            // S4: o servidor retém o pedido feito andando, então ele é feito assim que a célula do servidor entra no alcance.
            if (InRange(model, own))
            {
                if (CheckBusy(_skill, now) == SkillUseResult.Sent) Send(now);
                return;
            }
            if (WalkLocked(now)) return;
            bool moved = !_onCell && target >= 0 && (model[target].CellX != _askedX || model[target].CellY != _askedY);
            if ((moved || !model[own].Walking) && ServerClock.Diff(now, _askedAt) >= _approachRepeatMs && !Approach(model, own, now)) Idle();
        }

        // ---- respostas do servidor (D4) ----

        /// <summary><c>SKILL_CAST</c>: o cast próprio da skill pedida termina a espera.</summary>
        internal void OnCast(in SKILL_CAST p, uint now) => OnReply(p.SourceId, p.SkillId);

        /// <summary><c>SKILL_DAMAGE</c>, <c>SKILL_NO_DAMAGE</c>, <c>SKILL_GROUND</c>: o uso próprio da skill pedida termina a espera.</summary>
        internal void OnUse(uint casterId, int skillId, uint now) => OnReply(casterId, skillId);

        /// <summary>
        /// <c>SKILL_REFUSED</c> (FR-9): nada armado nem lançando; o texto da tabela de recusas (ou o genérico) numa linha info. O SP
        /// só muda pelo <c>PARAMETER_CHANGE</c> do servidor.
        /// </summary>
        internal void OnRefused(in SKILL_REFUSED p, uint now)
        {
            // A skill 1 é a recusa de emote, sentar ou sala: o pedido e o cast em andamento continuam (SPEC-0022 FR-15).
            if (p.SkillId == SkillTimeline.BasicSkill) return;
            Idle();
            _session.Casts.EndOwn();
            string text = null;
            if (_db != null && _db.TryGetRefusal(p.Cause, out var message)) text = _db.Text(message);
            if (string.IsNullOrEmpty(text)) text = $"skill failed (cause {p.Cause})";
            Debug.Log($"[Skills] skill {p.SkillId} refused: {text}");
        }

        // ---- regras ----

        uint OwnId => _flow.Context.AccountId;

        // Um pedido já enviado para esta escolha (também quando o watchdog voltou a aproximar): a resposta a ele termina a espera.
        void OnReply(uint casterId, int skillId)
        {
            if (!_sentOnce || casterId != OwnId || skillId != _skill) return;
            if (_state == SkillUseState.Requested || _state == SkillUseState.Approaching) Idle();
        }

        SkillUseResult CheckOwn(out WorldModel model, out int own, int skillId = 0)
        {
            if (!_session.Own.TryGet(out model, out own)) return SkillUseResult.NotInGame;
            if (_session.Own.Locked) return SkillUseResult.Locked; // SPEC-0028 FR-8
            var state = model[own].State;
            if (state == EntityState.Dead && !(model[own].Feigning && skillId == TrickDeadSkill)) return SkillUseResult.Dead;
            if (state == EntityState.Sitting) return SkillUseResult.Sitting;
            return SkillUseResult.Sent;
        }

        // O servidor recusa durante o cast próprio (mesmo com Free Cast), o delay pós-cast e o cooldown da skill (D10).
        SkillUseResult CheckBusy(int skillId, uint now)
        {
            if (_session.Casts.OwnCasting(now)) return SkillUseResult.Casting;
            var skills = _session.Skills;
            uint delay = skills.DelayUntil;
            if (delay != 0 && ServerClock.Diff(now, delay) < 0) return SkillUseResult.Delay;
            if (skills.TryGetCooldown(skillId, out uint until) && ServerClock.Diff(now, until) < 0) return SkillUseResult.Delay;
            return SkillUseResult.Sent;
        }

        void Choose(in OwnSkill s, int level)
        {
            Idle();
            _skill = s.Id;
            _level = level;
            _inf = s.Inf;
            _range = s.Range;
            _target = s.Target;
        }

        // O alvo ainda serve: a célula sempre; a unidade enquanto existe e a regra de alvo a aceita.
        bool TargetValid(WorldModel model, out int slot)
        {
            slot = -1;
            if (_onCell) return true;
            if (!model.TryGetSlot(_targetId, out slot)) return false;
            if (_targetId == model.OwnId) return true;
            ref readonly var e = ref model[slot];
            return _session.Skills.TryGet(_skill, out var s) && SkillRules.Allows(s, e.Kind, e.State, false, _shift);
        }

        int Range => Math.Max(0, _range - _caution);

        bool InRange(WorldModel model, int own)
        {
            int tx, ty;
            bool walks = false;
            if (_onCell)
            {
                tx = _cellX;
                ty = _cellY;
            }
            else
            {
                if (_targetId == model.OwnId) return true; // si mesmo: o servidor não confere alcance
                if (!model.TryGetSlot(_targetId, out int target)) return false;
                ref readonly var t = ref model[target];
                tx = t.CellX;
                ty = t.CellY;
                walks = t.Walking;
            }
            ref readonly var o = ref model[own];
            return AttackRange.CanStrike(model.Pathfinder, o.CellX, o.CellY, tx, ty, Range, walks);
        }

        // Ao alcance pede já; senão anda até ele; sem caminho segue armada.
        SkillUseResult Start(WorldModel model, int own, uint now)
        {
            _caution = 0;
            _retries = 0;
            _sentOnce = false;
            if (InRange(model, own)) return Send(now) ? SkillUseResult.Sent : SkillUseResult.NotInGame;
            if (!Approach(model, own, now)) return SkillUseResult.NoPath;
            _state = SkillUseState.Approaching;
            return SkillUseResult.Approaching;
        }

        // A caminhada até o alcance é a de RangeApproach (D5). Ela também termina o ataque, no servidor (unit_walk_toxy chama
        // stop_attack) e aqui (D21).
        bool Approach(WorldModel model, int own, uint now)
        {
            int tx = _cellX, ty = _cellY;
            if (!_onCell)
            {
                if (!model.TryGetSlot(_targetId, out int target)) return false;
                tx = model[target].CellX;
                ty = model[target].CellY;
            }
            _askedAt = now;
            _askedX = tx;
            _askedY = ty;
            if (!_approach.Walk(_session.Own, model, own, tx, ty, Range)) return false;
            var combat = _session.Combat;
            if (combat.State != CombatState.Idle)
            {
                if (combat.AttackRequested) _client.Send(new STOP_ATTACK());
                combat.Cancel();
            }
            return true;
        }

        // O pedido: ao próprio id, a uma unidade ou a uma célula. Enviado, o ataque acaba (o servidor o para: unit_skilluse_id2).
        bool Send(uint now)
        {
            bool sent = _onCell
                ? _client.Send(new USE_SKILL_TO_POS((ushort)_level, (ushort)_skill, (ushort)_cellX, (ushort)_cellY))
                : _client.Send(new USE_SKILL_TO_ID((ushort)_level, (ushort)_skill, _targetId));
            if (!sent) return false;
            _state = SkillUseState.Requested;
            _sentOnce = true;
            _sentAt = now;
            _session.Combat.Cancel();
            return true;
        }

        // D4: o servidor descarta sem resposta o pedido fora do alcance (S4). Silêncio por ReplyWatchMs mais a última volta
        // medida (D21) → pede de novo, com uma célula a menos de alcance, ou reaproxima; depois de ReplyRetries, desiste.
        void Watch(WorldModel model, int own, uint now)
        {
            int window = _replyWatchMs + Math.Max(0, _session.Clock.LastRoundTripMs);
            if (ServerClock.Diff(now, _sentAt) < window) return;
            if (++_retries > _replyRetries)
            {
                int skill = _skill, retries = _replyRetries;
                Idle();
                Debug.Log($"[Skills] skill {skill} given up: no reply after {retries} more requests");
                return;
            }
            _sentAt = now;
            _caution = Math.Min(_caution + 1, Math.Max(0, _range - 1));
            if (InRange(model, own)) Send(now);
            else if (!WalkLocked(now) && Approach(model, own, now)) _state = SkillUseState.Approaching;
            else Idle();
        }

        // As flags do catálogo da skill do cast próprio; sem catálogo, nenhuma. Um id fora do catálogo que não está na lista
        // própria (essa já avisa) ganha um único aviso.
        SkillFlags FlagsOf(int skillId)
        {
            if (_db == null) return SkillFlags.None;
            if (_db.TryGetSkill(skillId, out var record)) return record.Flags;
            if (!_session.Skills.TryGet(skillId, out _) && _warned.Add(skillId))
                Debug.LogWarning($"[Skills] skill {skillId} is not in the catalogue; it is cast without its free-cast or guild flags");
            return SkillFlags.None;
        }

        void Idle()
        {
            _state = SkillUseState.Idle;
            _skill = 0;
            _level = 0;
            _inf = 0;
            _range = 0;
            _target = SkillTarget.Passive;
            _targetId = 0;
            _onCell = false;
            _shift = false;
            _sentOnce = false;
            _retries = 0;
            _caution = 0;
        }
    }
}
