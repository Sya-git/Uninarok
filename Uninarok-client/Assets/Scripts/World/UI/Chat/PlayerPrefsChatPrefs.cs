using System;
using UnityEngine;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-5, FR-6, FR-11, FR-32; PLAN-0022 4.5, 4.6. As preferências do chat, lembradas neste computador. Lidas uma vez: quem
    // pergunta é o chat a cada frame.
    public sealed class PlayerPrefsChatPrefs : IChatPrefs
    {
        public const string AlwaysFocusKey = "Uninarok.chat.alwaysFocus";
        public const string HeightKey = "Uninarok.chat.height";
        public const string HiddenKey = "Uninarok.chat.hidden";
        public const string TabsKey = "Uninarok.chat.tabs";
        public const string OpenWhisperKey = "Uninarok.chat.openWhisper";

        bool _alwaysFocus = PlayerPrefs.GetInt(AlwaysFocusKey, 0) != 0;
        float _height = PlayerPrefs.GetFloat(HeightKey, 0f);
        bool _hidden = PlayerPrefs.GetInt(HiddenKey, 0) != 0;
        bool _openOnWhisper = PlayerPrefs.GetInt(OpenWhisperKey, 0) != 0;

        public bool AlwaysFocus
        {
            get => _alwaysFocus;
            set
            {
                _alwaysFocus = value;
                // Grava já: só muda por ação do usuário.
                PlayerPrefs.SetInt(AlwaysFocusKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public float Height
        {
            get => _height;
            set
            {
                _height = value;
                PlayerPrefs.SetFloat(HeightKey, value);
                PlayerPrefs.Save();
            }
        }

        public bool Hidden
        {
            get => _hidden;
            set
            {
                _hidden = value;
                PlayerPrefs.SetInt(HiddenKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>FR-11: sussurro de nome sem conversa aberta abre uma e toca o som; vem desligada.</summary>
        internal bool OpenOnWhisper
        {
            get => _openOnWhisper;
            set
            {
                _openOnWhisper = value;
                PlayerPrefs.SetInt(OpenWhisperKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        // FR-6: nomes e filtros das abas, na ordem, em JSON.
        internal void SaveTabs(ChatLog log)
        {
            var saved = new SavedTabs { Tabs = new SavedTab[log.Tabs.Count] };
            for (int i = 0; i < saved.Tabs.Length; i++)
                saved.Tabs[i] = new SavedTab { Name = log.Tabs[i].Name, Filter = (int)log.Tabs[i].Filter };
            PlayerPrefs.SetString(TabsKey, JsonUtility.ToJson(saved));
            PlayerPrefs.Save();
        }

        /// <summary>Deixa <paramref name="log"/> com as abas lembradas; sem nada guardado, ele fica como está.</summary>
        internal void LoadTabs(ChatLog log)
        {
            string json = PlayerPrefs.GetString(TabsKey, string.Empty);
            if (json.Length == 0) return;

            SavedTabs saved = null;
            try
            {
                saved = JsonUtility.FromJson<SavedTabs>(json);
            }
            catch (ArgumentException)
            {
            }

            if (saved?.Tabs == null || saved.Tabs.Length == 0)
            {
                Debug.LogWarning("[World] stored chat tabs are unreadable: keeping the current ones");
                return;
            }

            int count = Math.Min(saved.Tabs.Length, ChatLog.MaxTabs);
            while (log.Tabs.Count < count) log.AddTab(string.Empty);
            while (log.Tabs.Count > count) log.RemoveTab(log.Tabs.Count - 1);
            for (int i = 0; i < count; i++)
            {
                log.Tabs[i].Name = saved.Tabs[i].Name;
                log.Tabs[i].Filter = (ChatCategory)saved.Tabs[i].Filter;
            }
        }

        [Serializable]
        sealed class SavedTabs
        {
            public SavedTab[] Tabs;
        }

        [Serializable]
        sealed class SavedTab
        {
            public string Name;
            public int Filter;
        }
    }
}
