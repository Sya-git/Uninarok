using System;
using UnityEngine;
using Uninarok.World.Chat;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-5, FR-6, FR-11, FR-22, FR-32, FR-38; PLAN-0022 4.5, 4.6, 4.8. As preferências do chat, lembradas neste computador. Lidas uma vez: quem
    // pergunta é o chat a cada frame.
    public sealed class PlayerPrefsChatPrefs : IChatPrefs
    {
        public const string AlwaysFocusKey = "Uninarok.chat.alwaysFocus";
        public const string HeightKey = "Uninarok.chat.height";
        public const string HiddenKey = "Uninarok.chat.hidden";
        public const string TabsKey = "Uninarok.chat.tabs";
        /// <summary>FR-17 (SPEC-0031): as três opções de sussurro; vêm desligadas. A antiga "Uninarok.chat.openWhisper" não é lida.</summary>
        public const string OpenWhisperStrangerKey = "Uninarok.chat.openWhisperStranger";
        public const string OpenWhisperContactKey = "Uninarok.chat.openWhisperContact";
        public const string NotifyWhisperKey = "Uninarok.chat.notifyWhisper";
        public const string MacrosKey = "Uninarok.chat.macros";
        public const string LockedKey = "Uninarok.chat.locked";
        /// <summary>FR-19: prefixo dos liga e desliga e volumes.</summary>
        public const string OptionPrefix = "Uninarok.chat.";
        /// <summary>FR-22: a casa 0 é o Alt+1; a 9, o Alt+0.</summary>
        public const int MacroCount = 10;

        static readonly string[] DefaultMacros = { "/!", "/?", "/ho", "/lv", "/swt", "/ic", "/an", "/ag", "/$", "/..." };

        bool _alwaysFocus = PlayerPrefs.GetInt(AlwaysFocusKey, 0) != 0;
        float _height = PlayerPrefs.GetFloat(HeightKey, 0f);
        bool _hidden = PlayerPrefs.GetInt(HiddenKey, 0) != 0;
        bool _openOnStranger = PlayerPrefs.GetInt(OpenWhisperStrangerKey, 0) != 0;
        bool _openOnContact = PlayerPrefs.GetInt(OpenWhisperContactKey, 0) != 0;
        bool _notifyOnWhisper = PlayerPrefs.GetInt(NotifyWhisperKey, 0) != 0;
        bool _locked = PlayerPrefs.GetInt(LockedKey, 0) != 0;

        string[] _macros;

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

        /// <summary>FR-17: sussurro de quem não é contato abre a 1:1; vem desligada.</summary>
        internal bool OpenOnStrangerWhisper
        {
            get => _openOnStranger;
            set
            {
                _openOnStranger = value;
                PlayerPrefs.SetInt(OpenWhisperStrangerKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>FR-17: sussurro de um contato abre a 1:1; vem desligada.</summary>
        internal bool OpenOnContactWhisper
        {
            get => _openOnContact;
            set
            {
                _openOnContact = value;
                PlayerPrefs.SetInt(OpenWhisperContactKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>FR-17: sussurro de alguém novo toca o som de botão; vem desligada.</summary>
        internal bool NotifyOnWhisper
        {
            get => _notifyOnWhisper;
            set
            {
                _notifyOnWhisper = value;
                PlayerPrefs.SetInt(NotifyWhisperKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>FR-38: o cadeado fechado; vem aberto.</summary>
        internal bool Locked
        {
            get => _locked;
            set
            {
                _locked = value;
                PlayerPrefs.SetInt(LockedKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public int GetOption(string name, int fallback) => PlayerPrefs.GetInt(OptionPrefix + name, fallback);

        public void SetOption(string name, int value)
        {
            PlayerPrefs.SetInt(OptionPrefix + name, value);
            PlayerPrefs.Save();
        }

        public string GetMacro(int slot) => Macros[slot];

        public void SetMacro(int slot, string text)
        {
            Macros[slot] = text ?? string.Empty;
            PlayerPrefs.SetString(MacrosKey, JsonUtility.ToJson(new SavedMacros { Macros = Macros }));
            PlayerPrefs.Save();
        }

        string[] Macros => _macros ??= LoadMacros();

        // O que foi esvaziado fica vazio; só a casa que não foi guardada vem com o padrão.
        static string[] LoadMacros()
        {
            var macros = (string[])DefaultMacros.Clone();
            string json = PlayerPrefs.GetString(MacrosKey, string.Empty);
            if (json.Length == 0) return macros;

            SavedMacros saved = null;
            try
            {
                saved = JsonUtility.FromJson<SavedMacros>(json);
            }
            catch (ArgumentException)
            {
            }

            if (saved?.Macros == null) Debug.LogWarning("[World] stored chat macros are unreadable: using the default ones");
            else Array.Copy(saved.Macros, macros, Math.Min(saved.Macros.Length, MacroCount));
            return macros;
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
        sealed class SavedMacros
        {
            public string[] Macros;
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
