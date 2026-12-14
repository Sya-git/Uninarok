using NUnit.Framework;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.World.UI.Chat;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022 FR-19 (plano §4.9): o que foi guardado vale no arranque, antes de haver sessão e da música do login.
    public sealed class ChatAudioPrefsPlayTests
    {
        const string BgmKey = "Uninarok.chat.bgm";

        [Test]
        public void BgmOff_Remembered_IsAppliedOnAwake()
        {
            IMusicPlayer music = SoundSystem.Music;
            bool enabled = music.Enabled;
            bool saved = PlayerPrefs.HasKey(BgmKey);
            int previous = PlayerPrefs.GetInt(BgmKey);
            var go = new GameObject("Chat");
            try
            {
                music.Enabled = true;
                Assert.IsTrue(music.Enabled, "sem o player de música do jogo");
                PlayerPrefs.SetInt(BgmKey, 0);

                go.AddComponent<ChatBinder>();
                Object.DestroyImmediate(go); // antes do Start: só o arranque interessa

                Assert.IsFalse(music.Enabled);
            }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
                if (saved) PlayerPrefs.SetInt(BgmKey, previous);
                else PlayerPrefs.DeleteKey(BgmKey);
                music.Enabled = enabled;
            }
        }
    }
}
