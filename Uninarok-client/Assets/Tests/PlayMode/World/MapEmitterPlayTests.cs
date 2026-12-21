using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Catalog;
using Uninarok.Effects;
using Uninarok.MapLife;
using Uninarok.SkillData;
using Uninarok.Units;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0006 FR-17, FR-29 (T15.10): parado em prontera, com os emissores do effecttool e os efeitos do RSW (a fumaça, efeito 44),
    // o quadro não aloca e a fumaça repete. O mundo é o de verdade (conexão simulada, cena convertida, tabela de skills e
    // catálogo de efeitos reais). Sem os dados, o teste se ignora; a repetição é medida pelo relógio do jogo, não por quadros.
    [Category("NeedsData")]
    public sealed class MapEmitterPlayTests
    {
        const string Map = "prontera";
        const string SkillSettingsPath = "Assets/Settings/World/SkillSettings.asset";
        const string EffectSettingsPath = "Assets/Settings/Effects/EffectSettings.asset";
        const int WarmUpFrames = 30;
        const int AllocFrames = 60;
        const float Window = 16f;   // s do relógio do jogo: o ciclo da fumaça é 7200 ms; dois ciclos

        WorldBootstrapPlayTests.Rig _rig;
        int _noCarrierWarnings;

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning && message.Contains("no free effect carriers")) _noCarrierWarnings++;
        }
        AddressablesUnitAssetSource _source;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            _rig?.Dispose();
            _rig = null;
            EffectSystem.ResetForTests();
            for (int i = 0; i < 300 && UnityEngine.SceneManagement.SceneManager.sceneCount > 1; i++) yield return null;
            if (_source != null) { yield return null; _source.Dispose(); _source = null; }
        }

        // Um quadro do jogo: o relógio simulado anda o que o quadro andou.
        IEnumerator Frame()
        {
            yield return null;
            _rig.Local.NowMs += Mathf.Max(1, Mathf.RoundToInt(Time.deltaTime * 1000f));
        }

        [UnityTest]
        public IEnumerator Prontera_Idle_AllocatesNothing_AndTheSmokeRepeats()
        {
            WorldBootstrapPlayTests.NeedsMap(Map);
            var skills = AssetDatabase.LoadAssetAtPath<SkillSettings>(SkillSettingsPath);
            var effects = AssetDatabase.LoadAssetAtPath<EffectSettings>(EffectSettingsPath);
            if (skills == null || effects == null) Assert.Ignore("sem SkillSettings ou EffectSettings");
            if (AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.Bodies)) == null)
                Assert.Ignore("o catálogo de sprites não foi importado");

            EffectSystem.ResetForTests();
            _noCarrierWarnings = 0;
            Application.logMessageReceived += OnLog;
            _rig = new WorldBootstrapPlayTests.Rig();
            var world = _rig.World;
            world.Skills = skills;
            world.Effects = effects;

            // O Start do mundo não carrega nada quando o teste traz a conexão: carrega-se aqui o que o jogo carrega.
            bool spritesDone = false;
            AddressablesUnitAssetSource.LoadAsync((s, e) => { _source = s; spritesDone = true; }, SpriteCatalogCategory.GroundItems);
            for (int i = 0; i < 1800 && !spritesDone; i++) yield return null;
            Assert.IsNotNull(_source, "catálogo de sprites");
            world.UseAssets(_source);
            world.LoadSkills();
            world.LoadEffects();
            for (int i = 0; i < 1800 && (world.SkillDb == null || EffectSystem.Catalog == null); i++) yield return null;
            Assert.IsNotNull(world.SkillDb, "tabela de skills");
            Assert.IsNotNull(EffectSystem.Catalog, "catálogo de efeitos");

            _rig.Enter(Map + ".gat");
            yield return _rig.WaitInGame();
            for (int i = 0; i < 600 && MapEmitters.EffectCount == 0; i++) yield return Frame();
            Assert.Greater(MapEmitters.Count, 0, "emissores do effecttool em prontera");
            Assert.Greater(MapEmitters.EffectCount, 0, "efeitos do RSW (a fumaça) em prontera");
            for (int f = 0; f < WarmUpFrames; f++) yield return Frame();
            // (depois do aquecimento: o primeiro Tick do binder põe o foco na origem e sobrescreveria este)
            // D43: o raio é de 26 células do foco; o foco do teste vai para a fumaça (44) mais perto do centro, onde o cliente tocaria
            var smoke = Vector3.zero;
            float nearest = float.MaxValue;
            foreach (var marker in UnityEngine.Object.FindObjectsByType<Uninarok.Map.MapEffectMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (marker.preset != 44) continue;
                float d = new Vector2(marker.transform.position.x, marker.transform.position.z).sqrMagnitude;
                if (d < nearest) { nearest = d; smoke = marker.transform.position; }
            }
            Assert.Less(nearest, float.MaxValue, "há marcador da fumaça (44) em prontera");
            MapEmitters.UpdateFocus(smoke, world.Map.CellSize);
            for (int f = 0; f < 5; f++) yield return Frame();

            // Repetição: pelo relógio do jogo, conta quantas vezes um ponto que já tocou volta a tocar (a instância acabou e outra nasceu,
            // ou a idade voltou ao começo). Só a lista de dev do EffectSystem mostra isso, então o trecho é dev-only como ela.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var info = new List<EffectDebugInfo>();
            var lastAge = new Dictionary<Vector3, float>();
            var present = new HashSet<Vector3>();
            var previous = new HashSet<Vector3>();
            int repeats = 0;
            long start = _rig.Local.NowMs;
            while (_rig.Local.NowMs - start < Window * 1000f)
            {
                yield return Frame();
                info.Clear();
                EffectSystem.FillDebug(info);
                present.Clear();
                foreach (var d in info)
                {
                    if (d.Waiting) continue;
                    present.Add(d.Position);
                    if (!previous.Contains(d.Position) && lastAge.ContainsKey(d.Position)) repeats++;
                    else if (lastAge.TryGetValue(d.Position, out float age) && d.Age + 0.0005f < age) repeats++;
                    lastAge[d.Position] = d.Age;
                }
                (previous, present) = (present, previous);
            }
            Debug.Log($"[MapEmitterPlay] {Map}: emissores {MapEmitters.Count}, marcadores de efeito {MapEmitters.EffectCount}, pontos que tocaram {lastAge.Count}, repetições em {Window} s: {repeats}");
            Assert.Greater(lastAge.Count, 0, "a fumaça toca em prontera");
            Assert.Greater(repeats, 0, "a fumaça repete dentro do intervalo (dois ciclos do efeito 44)");
#endif

            // as texturas dos emissores chegam do catálogo (assíncrono): depois da janela nenhuma espera mais, e a smoke1.bmp não ficou no disco macio
            Assert.AreEqual(0, MapTexturePending.Count, "nenhuma textura de efeito ficou pendente");

            // Parado, depois do aquecimento: GC.GetAllocatedBytesForCurrentThread por quadro tem de ser 0.
            long maxDelta = 0;
            for (int f = 0; f < AllocFrames; f++)
            {
                long a0 = GC.GetAllocatedBytesForCurrentThread();
                yield return null;
                long delta = GC.GetAllocatedBytesForCurrentThread() - a0;
                if (delta > maxDelta) maxDelta = delta;
                _rig.Local.NowMs += Mathf.Max(1, Mathf.RoundToInt(Time.deltaTime * 1000f));
            }
            Debug.Log($"[MapEmitterPlay] {Map}: alocação máxima por quadro {maxDelta} B");
            Assert.AreEqual(0, maxDelta, $"{Map}: alocação por quadro parado é 0 (FR-29)");
            // D43: parado no centro, só os marcadores dentro do raio do foco lançam, e os 256 carriers bastam
            Debug.Log($"[MapEmitterPlay] {Map}: avisos de carriers esgotados {_noCarrierWarnings}");
            Assert.AreEqual(0, _noCarrierWarnings, $"{Map}: sem o aviso \"no free effect carriers\" (FR-17, D43)");
        }
    }
}
