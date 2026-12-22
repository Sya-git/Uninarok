using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Uninarok.Map;
using Uninarok.MapLife;

namespace Uninarok.World.View
{
    /// <summary>
    /// A ligação da vida do mapa (SPEC-0006, PLAN-0006 4.17 e 4.18): recebe do <see cref="WorldPresenter"/> as entidades que
    /// aparecem e somem, do <see cref="WorldSession"/> os pedidos de clima e de noite (via <c>WorldBootstrap</c>) e do
    /// <c>WorldBootstrap</c> a saída do mapa e o quadro (<see cref="Tick"/>). Só a thread principal.
    /// <para>Clima e noite só criam objetos quando há pedido: o <see cref="MapNight"/> nasce no primeiro <c>NightChanged(true)</c>,
    /// o suporte de clima e cada <c>ParticleSystem</c> no primeiro pedido do id, e o campo de nuvens no pedido de 233 ou 516.</para>
    /// <para>Fogos (297, 299, 301): um fogo por pedido, <b>sem grupo</b> (<c>group = -1</c>): as partes dos fogos têm duração e acabam
    /// sozinhas, e uma parte em laço sem grupo nem duração toca uma vez só; não há o que terminar na troca de mapa.</para>
    /// </summary>
    public sealed class MapLifeBinder
    {
        readonly Func<uint> _now;
        readonly SkillMoments _moments;
        readonly List<MapCloudField> _clouds = new List<MapCloudField>();
        readonly EffectPlayer _effectPlayer;

        MapWeatherSettings _settings;
        VolumeProfile _nightProfile;
        Transform _parent;
        Func<Camera> _worldCamera;
        bool _weatherStarted;
        bool _noSettingsWarned;
        bool _noNightProfileWarned;
        MapNight _night;
        MapSky _sky;
        bool _hasEmitterFocus;
        bool _effectsBuilt;
        Vector3 _lastEmitterFocus;

        /// <param name="hasEffect">Diz se o id de efeito está na tabela da SPEC-0014 (fogos); nulo: nenhum está.</param>
        /// <param name="warn">Recebe os avisos dos fogos (padrão: <c>Debug.LogWarning</c>).</param>
        /// <param name="effectDurationMs">Duração do efeito em ms (zero ou menos: laço até o grupo acabar); nulo: todos assim (lançados uma vez).</param>
        public MapLifeBinder(SkillMoments moments, Func<uint> now, Func<int, bool> hasEffect = null, Action<string> warn = null,
                             Func<int, int> effectDurationMs = null)
        {
            _moments = moments ?? throw new ArgumentNullException(nameof(moments));
            Portals = new MapPortals(moments);
            _now = now ?? throw new ArgumentNullException(nameof(now));
            Atmosphere = new MapAtmosphere();
            Fireworks = new MapFireworks(hasEffect ?? (_ => false), PlayFirework, warn);
            _effectPlayer = new EffectPlayer(moments, hasEffect ?? (_ => false), effectDurationMs ?? (_ => 0));
        }

        /// <summary>Os portais (job 45) do mapa.</summary>
        public MapPortals Portals { get; }

        /// <summary>O estado puro do clima e da noite do mapa.</summary>
        public MapAtmosphere Atmosphere { get; }

        /// <summary>Os fogos de artifício.</summary>
        public MapFireworks Fireworks { get; }

        /// <summary>A noite; nula até chegar o primeiro <c>NightChanged(true)</c>.</summary>
        public MapNight Night => _night;

        /// <summary>O céu do mapa (FR-30); nulo quando o mapa não tem entrada em <c>MapData.Sky</c>.</summary>
        public MapSky Sky => _sky;

        /// <summary>Quantos campos de nuvens (233, 516) existem.</summary>
        public int CloudFieldCount => _clouds.Count;

        /// <summary>
        /// Liga o que o clima e a noite precisam do projeto: valores do clima, perfil da noite, o pai dos objetos criados e a câmera do
        /// mundo (a que recebe o pós-processamento da noite). Sem <paramref name="settings"/> o clima não aparece; sem
        /// <paramref name="nightProfile"/> a noite não escurece (um aviso por mapa em cada caso).
        /// </summary>
        public void UseWeather(MapWeatherSettings settings, VolumeProfile nightProfile, Transform parent, Func<Camera> worldCamera)
        {
            _settings = settings;
            _nightProfile = nightProfile;
            _parent = parent;
            _worldCamera = worldCamera;
        }

        /// <summary>
        /// O mapa carregou (FR-30): cria o <see cref="MapSky"/> sob o pai do <see cref="UseWeather"/> quando <c>map.Sky</c> existe;
        /// sem entrada não cria nada. Com <paramref name="effectMarkers"/> (os <see cref="MapEffectMarker"/> da cena), também começa os efeitos
        /// do RSW (FR-17). Repetir para o mesmo mapa não duplica; <see cref="Leave"/> destrói tudo.
        /// </summary>
        public void OnMapLoaded(MapData map, IReadOnlyList<MapEffectMarker> effectMarkers = null)
        {
            if (map == null) return;
            if (_sky == null) _sky = MapSky.Create(_parent, map.Sky);
            if (effectMarkers != null && !_effectsBuilt)
            {
                _effectsBuilt = true;
                MapEmitters.BuildEffects(map.MapName, effectMarkers, _effectPlayer, _now());
            }
        }

        /// <summary>A entidade <paramref name="e"/> passou a ser mostrada.</summary>
        public void Appeared(in Entity e)
        {
            if (e.IsItem) return;
            Portals.Observe(e.Id, e.Look.Job, (short)e.CellX, (short)e.CellY, _now());
        }

        /// <summary>A entidade <paramref name="id"/> deixou de ser mostrada.</summary>
        public void Disappeared(uint id) => Portals.Remove(id);

        /// <summary>O servidor pediu o efeito <paramref name="effectId"/> sobre o personagem <paramref name="unitId"/> (clima ou fogo).</summary>
        public void OnMapEffect(uint unitId, int effectId)
        {
            switch (Atmosphere.Request(effectId))
            {
                case WeatherRequestResult.Started: StartWeather(effectId); break;
                case WeatherRequestResult.OneShot: Fireworks.Play(effectId, unitId); break;
            }
        }

        /// <summary>O estado de noite do mapa mudou (ícone 160 do personagem).</summary>
        public void OnNightChanged(bool night)
        {
            Atmosphere.SetNight(night);
            if (_night == null)
            {
                if (!night) return; // dia sem noite antes: nada a criar
                if (_nightProfile == null)
                {
                    if (!_noNightProfileWarned) { _noNightProfileWarned = true; Debug.LogWarning("[MapLife] sem perfil da noite (WorldBootstrap.NightProfile): a noite não escurece"); }
                    return;
                }
                _night = new MapNight(_nightProfile);
                var camera = _worldCamera?.Invoke();
                if (camera != null) MapNight.EnablePostProcessing(camera);
            }
            _night.SetNight(night);
        }

        void StartWeather(int effectId)
        {
            if (_settings == null)
            {
                if (!_noSettingsWarned) { _noSettingsWarned = true; Debug.LogWarning("[MapLife] sem MapWeatherSettings (WorldBootstrap.MapWeather): o clima não aparece"); }
                return;
            }
            switch (effectId)
            {
                case MapAtmosphere.Fog:
                    MapWeatherVolume.ApplyFog(_settings);
                    break;
                case MapAtmosphere.Clouds:
                case MapAtmosphere.CloudsDense:
                    _clouds.Add(MapCloudField.Create(_parent, effectId, _settings));
                    break;
                default: // 161, 162, 163, 333
                    if (!_weatherStarted)
                    {
                        MapWeatherVolume.Initialize(_settings, _parent);
                        _weatherStarted = true;
                    }
                    MapWeatherVolume.Show(effectId);
                    break;
            }
        }

        void PlayFirework(int effectId, uint characterId) =>
            _moments.StartEffect(effectId, new SkillPlace(SkillPlaceKind.Unit, unitId: characterId), _now(), -1);

        /// <summary>
        /// A parte do quadro: o fade da noite, o foco do clima na câmera e o dos emissores quando o foco andou uma célula. Sem alocação;
        /// só faz algo do que existe.
        /// </summary>
        public void Tick(float deltaSeconds, Camera camera, Vector3 focus, float cellSize)
        {
            _night?.Tick(deltaSeconds);
            _sky?.UpdateFocus(camera);
            if (_weatherStarted && camera != null) MapWeatherVolume.UpdateFocus(camera);
            // o foco dos emissores e dos efeitos do RSW (D43) é posto antes de lançar, para o primeiro quadro já respeitar o raio
            if ((MapEmitters.Count > 0 || MapEmitters.EffectCount > 0) && cellSize > 0f
                && !(_hasEmitterFocus && (focus - _lastEmitterFocus).sqrMagnitude < cellSize * cellSize))
            {
                _hasEmitterFocus = true;
                _lastEmitterFocus = focus;
                MapEmitters.UpdateFocus(focus, cellSize);
            }
            uint now = _now();
            MapEmitters.TickEffects(now);
            MapTexturePending.Tick(now);
        }

        /// <summary>Troca de mapa ou fim da sessão (<c>LeaveMap</c>): termina e destrói tudo o que era do mapa.</summary>
        public void Leave()
        {
            Portals.Clear();
            Atmosphere.Reset();
            Fireworks.Reset();
            _night?.Reset(); // destrói o Volume; o MapNight em si é reaproveitado no próximo mapa de noite
            _night = null;
            MapWeatherVolume.Clear();
            MapWeatherVolume.RestoreFog();
            _weatherStarted = false;
            for (int i = 0; i < _clouds.Count; i++)
                if (_clouds[i] != null) DestroyObject(_clouds[i].gameObject);
            _clouds.Clear();
            MapCloudField.ClearStatics();
            MapEmitters.Clear();
            _sky?.Destroy();
            _sky = null;
            _hasEmitterFocus = false;
            _effectsBuilt = false;
            _noSettingsWarned = false;
            _noNightProfileWarned = false;
        }

        /// <summary>Os efeitos do RSW sobre o <see cref="SkillMoments"/> (laço, no ponto do marcador, D36).</summary>
        sealed class EffectPlayer : IMapEffectPlayer
        {
            readonly SkillMoments _moments;
            readonly Func<int, bool> _has;
            readonly Func<int, int> _duration;

            public EffectPlayer(SkillMoments moments, Func<int, bool> has, Func<int, int> duration)
            {
                _moments = moments; _has = has; _duration = duration;
            }

            public bool Has(int preset) => _has(preset);
            public int DurationMs(int preset) => _duration(preset);
            public int BeginGroup() => _moments.BeginGroup();
            public void EndGroup(int group) => _moments.EndGroup(group);
            public void Play(int preset, Vector3 position, int group, uint now) =>
                _moments.StartEffect(preset, SkillPlace.Point(position), now, group, loop: true);
        }

        static void DestroyObject(UnityEngine.Object o)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(o);
            else UnityEngine.Object.DestroyImmediate(o);
        }
    }
}
