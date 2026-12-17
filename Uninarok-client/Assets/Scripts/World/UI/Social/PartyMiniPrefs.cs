using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Uninarok.UI;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-25; PLAN-0031 4.9. As mini-janelas de grupo registradas e onde ficam, por personagem (chave
    // "Uninarok.party.mini.<CharId próprio>"), num JSON único [{charId, x, y}]. O id da IWindowPositionStore é o CharId do
    // membro em decimal. Texto ilegível vira lista vazia com LogWarning. Thread principal.
    internal sealed class PartyMiniPrefs : IWindowPositionStore
    {
        const string KeyPrefix = "Uninarok.party.mini.";

        [Serializable]
        struct Entry
        {
            public uint charId;
            public float x, y;
        }

        [Serializable]
        sealed class Wrapper
        {
            public Entry[] e;
        }

        // O armazenamento do texto: o PlayerPrefs no jogo; em memória nos testes.
        readonly Func<string, string> _read;
        readonly Action<string, string> _write;
        readonly List<Entry> _entries = new List<Entry>();
        string _key;

        public PartyMiniPrefs() : this(ReadPrefs, WritePrefs) { }

        internal PartyMiniPrefs(Func<string, string> read, Action<string, string> write)
        {
            _read = read;
            _write = write;
        }

        /// <summary>Lê o registro do personagem <paramref name="ownCharId"/>; ilegível ou ausente, lista vazia.</summary>
        public void Load(uint ownCharId)
        {
            _key = KeyPrefix + ownCharId.ToString(CultureInfo.InvariantCulture);
            _entries.Clear();

            string text = _read(_key);
            if (string.IsNullOrEmpty(text)) return;

            try
            {
                Wrapper wrapper = JsonUtility.FromJson<Wrapper>("{\"e\":" + text + "}");
                if (wrapper?.e != null) _entries.AddRange(wrapper.e);
            }
            catch (ArgumentException ex)
            {
                _entries.Clear();
                Debug.LogWarning("[PartyMini] registro das mini-janelas ilegível; começa vazio: " + ex.Message);
            }
        }

        public bool Contains(uint charId) => IndexOf(charId) >= 0;

        public void Add(uint charId, Vector2 position)
        {
            int index = IndexOf(charId);
            var entry = new Entry { charId = charId, x = position.x, y = position.y };
            if (index >= 0) _entries[index] = entry;
            else _entries.Add(entry);
            Persist();
        }

        public void Remove(uint charId)
        {
            int index = IndexOf(charId);
            if (index < 0) return;
            _entries.RemoveAt(index);
            Persist();
        }

        public bool TryLoad(string id, out Vector2 position)
        {
            position = default;
            if (!uint.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out uint charId)) return false;

            int index = IndexOf(charId);
            if (index < 0) return false;
            position = new Vector2(_entries[index].x, _entries[index].y);
            return true;
        }

        // Só atualiza quem já está registrado: soltar o arrasto de uma mini-janela já removida não a traz de volta.
        public void Save(string id, Vector2 position)
        {
            if (uint.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out uint charId) && Contains(charId))
                Add(charId, position);
        }

        int IndexOf(uint charId)
        {
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].charId == charId) return i;
            return -1;
        }

        void Persist()
        {
            if (_key == null) return;   // sem Load: sem personagem para gravar
            string json = JsonUtility.ToJson(new Wrapper { e = _entries.ToArray() });
            // Tira o invólucro {"e":...}: o registro é o vetor.
            _write(_key, json.Substring(5, json.Length - 6));
        }

        static string ReadPrefs(string key) => PlayerPrefs.GetString(key, string.Empty);

        static void WritePrefs(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }
    }
}
