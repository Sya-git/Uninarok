using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.ClientData
{
    // SPEC-0021 FR-9, FR-13, FR-14, plano §4.1. Asset gerado pelo importador; os dois arrays são indexados
    // pelo id de mensagem do servidor.
    public sealed class ClientMessageTable : ScriptableObject
    {
        public string[] Keys;
        public string[] Texts;

        // Montado na primeira busca por chave.
        Dictionary<string, int> _idsByKey;

        // Quem chama libera o handle com Addressables.Release, inclusive quando a carga falha.
        public static AsyncOperationHandle<ClientMessageTable> LoadAsync() =>
            Addressables.LoadAssetAsync<ClientMessageTable>(ClientDataKeys.ClientMessages);

        public bool TryGet(int id, out string text)
        {
            text = null;
            if (id < 0 || id >= Texts.Length || string.IsNullOrEmpty(Texts[id])) return false;
            text = Texts[id];
            return true;
        }

        public bool TryGetByKey(string key, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(key)) return false;
            _idsByKey ??= BuildIdsByKey();
            return _idsByKey.TryGetValue(key, out int id) && TryGet(id, out text);
        }

        Dictionary<string, int> BuildIdsByKey()
        {
            var ids = new Dictionary<string, int>(Keys.Length, StringComparer.Ordinal);
            for (int id = 0; id < Keys.Length; id++)
            {
                // Ids sem mensagem têm chave vazia, repetida na tabela.
                if (!string.IsNullOrEmpty(Keys[id])) ids.TryAdd(Keys[id], id);
            }
            return ids;
        }
    }
}
