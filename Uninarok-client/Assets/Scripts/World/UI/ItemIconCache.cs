using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Uninarok.ClientData;

namespace Uninarok.World.UI
{
    // SPEC-0021 FR-13; plano §4.2. Ícones de item, carregados na primeira vez que são pedidos. Vários itens dividem o
    // mesmo ícone (e a mesma AssetReference), então o cache é pela chave do Addressables, com handle próprio: nunca
    // AssetReference.LoadAssetAsync, que só aceita uma carga por instância. Falha: um LogWarning e o item fica sem ícone.
    // Version sobe quando um ícone chega, para a vista se refazer.
    public sealed class ItemIconCache : IDisposable
    {
        readonly ItemDatabase _items;
        // Sprite nulo: carga pedida e ainda sem resultado (ou falhou).
        readonly Dictionary<object, Sprite> _icons = new Dictionary<object, Sprite>();
        readonly List<AsyncOperationHandle<Sprite>> _handles = new List<AsyncOperationHandle<Sprite>>();
        bool _disposed;

        public int Version { get; private set; }

        public ItemIconCache(ItemDatabase items) => _items = items;

        // true com o ícone pronto. false: ainda não chegou (a carga foi pedida), ou o item não tem ícone.
        public bool TryGet(uint itemId, bool identified, out Sprite icon)
        {
            icon = null;
            if (_disposed) return false;

            var reference = _items.Icon(itemId, identified);
            if (reference == null) return false;

            var key = reference.RuntimeKey;
            if (_icons.TryGetValue(key, out icon)) return icon != null;

            Request(key);
            return false;
        }

        void Request(object key)
        {
            _icons.Add(key, null);
            var handle = Addressables.LoadAssetAsync<Sprite>(key);
            _handles.Add(handle);
            handle.Completed += h =>
            {
                if (_disposed) return;
                if (h.Status == AsyncOperationStatus.Succeeded && h.Result != null)
                {
                    _icons[key] = h.Result;
                    Version++;
                }
                else Debug.LogWarning($"[ItemIcons] ícone {key} não carregou: " + h.OperationException?.Message);
            };
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            for (int i = 0; i < _handles.Count; i++)
                if (_handles[i].IsValid()) Addressables.Release(_handles[i]);
            _handles.Clear();
            _icons.Clear();
        }
    }
}
