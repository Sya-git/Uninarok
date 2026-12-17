using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Audio;
using Uninarok.World.UI;

namespace Uninarok.World.Tests
{
    // SPEC-0024 FR-8 a FR-10, FR-12, FR-13 (plano §4.3, §6): as opções de jogo e de áudio.
    public sealed class GameOptionsTests
    {
        sealed class FakePrefs : IGameOptionsPrefs
        {
            public readonly Dictionary<string, int> Values = new Dictionary<string, int>();
            public int Get(string name, int fallback) => Values.TryGetValue(name, out int v) ? v : fallback;
            public void Set(string name, int value) => Values[name] = value;
        }

        static readonly GameOption[] OnByDefault = { GameOption.Effects, GameOption.Shake, GameOption.Miss, GameOption.MonsterHp };
        static readonly GameOption[] OffByDefault = { GameOption.NoCtrl, GameOption.NoShift, GameOption.ConfineMouse, GameOption.FarZoom };
        static readonly SoundChannel[] Channels = { SoundChannel.General, SoundChannel.Music, SoundChannel.Ambient, SoundChannel.Effects, SoundChannel.Units, SoundChannel.Interface };

        [Test]
        public void Padroes_EfeitosTremorMissEHpLigados_RestoDesligado()
        {
            var options = new GameOptions();
            foreach (var o in OnByDefault) Assert.That(options.Get(o), Is.True, o.ToString());
            foreach (var o in OffByDefault) Assert.That(options.Get(o), Is.False, o.ToString());
        }

        [Test]
        public void Padroes_AudioComCanaisLigadosEVolume127()
        {
            var options = new GameOptions();
            foreach (var c in Channels)
            {
                Assert.That(options.IsOn(c), Is.True, c.ToString());
                Assert.That(options.Volume(c), Is.EqualTo(127), c.ToString());
            }
            Assert.That(options.Get(GameOption.MuteUnfocused), Is.False);
        }

        [Test]
        public void Toggle_InverteEDevolveONovoEstado()
        {
            var options = new GameOptions();
            Assert.That(options.Toggle(GameOption.NoCtrl), Is.True);
            Assert.That(options.Get(GameOption.NoCtrl), Is.True);
            Assert.That(options.Toggle(GameOption.NoCtrl), Is.False);
            Assert.That(options.Toggle(GameOption.Shake), Is.False);
        }

        [Test]
        public void Set_AvisaChangedSoQuandoMuda()
        {
            var options = new GameOptions();
            int changed = 0;
            options.Changed += () => changed++;
            options.Set(GameOption.Effects, true);
            options.SetOn(SoundChannel.Music, true);
            options.SetVolume(SoundChannel.Music, 127);
            Assert.That(changed, Is.EqualTo(0));
            options.Set(GameOption.Effects, false);
            options.SetOn(SoundChannel.Music, false);
            options.SetVolume(SoundChannel.Music, 50);
            Assert.That(changed, Is.EqualTo(3));
        }

        [Test]
        public void Volume_PrendeNaFaixaDe0A127()
        {
            var options = new GameOptions();
            options.SetVolume(SoundChannel.Units, -5);
            Assert.That(options.Volume(SoundChannel.Units), Is.EqualTo(0));
            options.SetVolume(SoundChannel.Units, 300);
            Assert.That(options.Volume(SoundChannel.Units), Is.EqualTo(127));
        }

        [Test]
        public void Persistencia_SetGravaNasPrefsNaHora()
        {
            var prefs = new FakePrefs();
            var options = new GameOptions();
            options.Load(prefs);
            options.Set(GameOption.NoShift, true);
            options.SetOn(SoundChannel.Ambient, false);
            options.SetVolume(SoundChannel.Effects, 40);
            Assert.That(prefs.Values[GameOptions.KeyOf(GameOption.NoShift)], Is.EqualTo(1));
            Assert.That(prefs.Values[GameOptions.OnKeyOf(SoundChannel.Ambient)], Is.EqualTo(0));
            Assert.That(prefs.Values[GameOptions.VolumeKeyOf(SoundChannel.Effects)], Is.EqualTo(40));
        }

        [Test]
        public void Load_LeValoresGravadosEPrendeAFaixa()
        {
            var prefs = new FakePrefs();
            prefs.Values[GameOptions.KeyOf(GameOption.Shake)] = 0;
            prefs.Values[GameOptions.KeyOf(GameOption.FarZoom)] = 1;
            prefs.Values[GameOptions.OnKeyOf(SoundChannel.Music)] = 0;
            prefs.Values[GameOptions.VolumeKeyOf(SoundChannel.Music)] = 90;
            prefs.Values[GameOptions.VolumeKeyOf(SoundChannel.Units)] = 999;
            prefs.Values[GameOptions.VolumeKeyOf(SoundChannel.Interface)] = -3;
            var options = new GameOptions();
            int changed = 0;
            options.Changed += () => changed++;
            options.Load(prefs);
            Assert.That(options.Get(GameOption.Shake), Is.False);
            Assert.That(options.Get(GameOption.FarZoom), Is.True);
            Assert.That(options.IsOn(SoundChannel.Music), Is.False);
            Assert.That(options.Volume(SoundChannel.Music), Is.EqualTo(90));
            Assert.That(options.Volume(SoundChannel.Units), Is.EqualTo(127));
            Assert.That(options.Volume(SoundChannel.Interface), Is.EqualTo(0));
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void Load_ValorIlegivelVoltaAoPadrao()
        {
            var prefs = new FakePrefs();
            prefs.Values[GameOptions.KeyOf(GameOption.Miss)] = 7;
            prefs.Values[GameOptions.KeyOf(GameOption.NoCtrl)] = -1;
            var options = new GameOptions();
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unreadable"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unreadable"));
            options.Load(prefs);
            Assert.That(options.Get(GameOption.Miss), Is.True);
            Assert.That(options.Get(GameOption.NoCtrl), Is.False);
        }

        // As chaves reais do PlayerPrefs são guardadas e repostas ao final: o desenvolvedor não perde as suas.
        sealed class PrefsBackup
        {
            readonly Dictionary<string, int?> _saved = new Dictionary<string, int?>();

            public PrefsBackup(IEnumerable<string> keys)
            {
                foreach (string key in keys)
                {
                    _saved[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
                    PlayerPrefs.DeleteKey(key);
                }
            }

            public void Restore()
            {
                foreach (var pair in _saved)
                {
                    if (pair.Value.HasValue) PlayerPrefs.SetInt(pair.Key, pair.Value.Value);
                    else PlayerPrefs.DeleteKey(pair.Key);
                }
            }
        }

        static IEnumerable<string> MigrationKeys()
        {
            foreach (string old in new[] { "noctrl", "effect", "miss", "bgm", "sound", "bgmVolume", "sfxVolume" })
                yield return "Uninarok.chat." + old;
            foreach (var o in new[] { GameOption.NoCtrl, GameOption.Effects, GameOption.Miss })
                yield return PlayerPrefsGameOptionsPrefs.Prefix + GameOptions.KeyOf(o);
            yield return PlayerPrefsGameOptionsPrefs.Prefix + GameOptions.OnKeyOf(SoundChannel.Music);
            yield return PlayerPrefsGameOptionsPrefs.Prefix + GameOptions.OnKeyOf(SoundChannel.Effects);
            yield return PlayerPrefsGameOptionsPrefs.Prefix + GameOptions.VolumeKeyOf(SoundChannel.Music);
            yield return PlayerPrefsGameOptionsPrefs.Prefix + GameOptions.VolumeKeyOf(SoundChannel.Effects);
        }

        [Test]
        public void Migracao_ChavesAntigasDoChatViramAsNovas()
        {
            var backup = new PrefsBackup(MigrationKeys());
            try
            {
                PlayerPrefs.SetInt("Uninarok.chat.noctrl", 1);
                PlayerPrefs.SetInt("Uninarok.chat.effect", 0);
                PlayerPrefs.SetInt("Uninarok.chat.miss", 0);
                PlayerPrefs.SetInt("Uninarok.chat.bgm", 0);
                PlayerPrefs.SetInt("Uninarok.chat.sound", 0);
                PlayerPrefs.SetInt("Uninarok.chat.bgmVolume", 30);
                PlayerPrefs.SetInt("Uninarok.chat.sfxVolume", 60);
                var options = new GameOptions();
                options.Load(new PlayerPrefsGameOptionsPrefs());
                Assert.That(options.Get(GameOption.NoCtrl), Is.True);
                Assert.That(options.Get(GameOption.Effects), Is.False);
                Assert.That(options.Get(GameOption.Miss), Is.False);
                Assert.That(options.IsOn(SoundChannel.Music), Is.False);
                Assert.That(options.IsOn(SoundChannel.Effects), Is.False);
                Assert.That(options.Volume(SoundChannel.Music), Is.EqualTo(30));
                Assert.That(options.Volume(SoundChannel.Effects), Is.EqualTo(60));
                Assert.That(options.IsOn(SoundChannel.Units), Is.True);
            }
            finally
            {
                backup.Restore();
            }
        }

        [Test]
        public void Migracao_ChaveNovaPresenteTemPrioridade()
        {
            var backup = new PrefsBackup(MigrationKeys());
            try
            {
                PlayerPrefs.SetInt("Uninarok.chat.bgmVolume", 30);
                PlayerPrefs.SetInt("Uninarok.chat.noctrl", 1);
                var prefs = new PlayerPrefsGameOptionsPrefs();
                prefs.Set(GameOptions.VolumeKeyOf(SoundChannel.Music), 80);
                prefs.Set(GameOptions.KeyOf(GameOption.NoCtrl), 0);
                var options = new GameOptions();
                options.Load(prefs);
                Assert.That(options.Volume(SoundChannel.Music), Is.EqualTo(80));
                Assert.That(options.Get(GameOption.NoCtrl), Is.False);
            }
            finally
            {
                backup.Restore();
            }
        }

        [Test]
        public void Migracao_ChaveNovaDeOutroTipoVoltaAoPadraoComAviso()
        {
            string key = PlayerPrefsGameOptionsPrefs.Prefix + GameOptions.KeyOf(GameOption.Miss);
            var backup = new PrefsBackup(MigrationKeys());
            try
            {
                PlayerPrefs.SetString(key, "abc");
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unreadable"));
                var options = new GameOptions();
                options.Load(new PlayerPrefsGameOptionsPrefs());
                Assert.That(options.Get(GameOption.Miss), Is.True);
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                backup.Restore();
            }
        }

        [Test]
        public void ResetGame_VoltaAoPadraoSoDoJogo()
        {
            var options = new GameOptions();
            options.Set(GameOption.Effects, false);
            options.Set(GameOption.NoCtrl, true);
            options.Set(GameOption.MuteUnfocused, true);
            options.SetOn(SoundChannel.Music, false);
            options.SetVolume(SoundChannel.Units, 10);
            options.ResetGame();
            Assert.That(options.Get(GameOption.Effects), Is.True);
            Assert.That(options.Get(GameOption.NoCtrl), Is.False);
            Assert.That(options.Get(GameOption.MuteUnfocused), Is.True);
            Assert.That(options.IsOn(SoundChannel.Music), Is.False);
            Assert.That(options.Volume(SoundChannel.Units), Is.EqualTo(10));
        }

        [Test]
        public void ResetAudio_VoltaCanaisVolumeEMuteUnfocusedAoPadrao()
        {
            var options = new GameOptions();
            options.Set(GameOption.Effects, false);
            options.Set(GameOption.MuteUnfocused, true);
            options.SetOn(SoundChannel.Music, false);
            options.SetVolume(SoundChannel.Units, 10);
            options.ResetAudio();
            Assert.That(options.Get(GameOption.MuteUnfocused), Is.False);
            Assert.That(options.IsOn(SoundChannel.Music), Is.True);
            Assert.That(options.Volume(SoundChannel.Units), Is.EqualTo(127));
            Assert.That(options.Get(GameOption.Effects), Is.False);
        }
    }
}
