using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Uninarok.Catalog;

namespace Uninarok.World.UI
{
    // SPEC-0019 FR-1; PLAN-0019 4.5. Ícones das skills pelo catálogo de sprites (SPEC-0008): o catálogo da categoria
    // SkillIcons carrega na primeira consulta e cada ícone na primeira vez que a skill é pedida. Falha: um LogWarning e a
    // célula fica sem ícone. Depois de aquecido, TryGet é só uma consulta em dicionário (sem alocação). Version sobe quando o
    // catálogo ou um ícone chega, para a vista se refazer.
    public sealed class SkillIconCache : IDisposable
    {
        readonly Dictionary<int, Sprite> _icons = new Dictionary<int, Sprite>(64);
        readonly HashSet<int> _requested = new HashSet<int>();
        readonly List<AsyncOperationHandle<Sprite>> _handles = new List<AsyncOperationHandle<Sprite>>(64);

        AsyncOperationHandle<SpriteCatalog> _catalogLoad;
        SpriteCatalog _catalog;
        bool _catalogRequested;
        bool _disposed;

        public int Version { get; private set; }

        // true com o ícone pronto. false: ainda não chegou (a carga foi pedida), ou a skill não tem ícone.
        public bool TryGet(int skillId, out Sprite icon)
        {
            if (_icons.TryGetValue(skillId, out icon)) return true;
            icon = null;
            if (_disposed) return false;

            if (!_catalogRequested) RequestCatalog();
            else if (_catalog != null && _requested.Add(skillId)) RequestIcon(skillId);
            return false;
        }

        void RequestCatalog()
        {
            _catalogRequested = true;
            _catalogLoad = SpriteCatalog.LoadAsync(SpriteCatalogCategory.SkillIcons);
            _catalogLoad.Completed += OnCatalogLoaded;
        }

        void OnCatalogLoaded(AsyncOperationHandle<SpriteCatalog> handle)
        {
            if (_disposed) return;
            if (handle.Status == AsyncOperationStatus.Succeeded) _catalog = handle.Result;
            else Debug.LogWarning("[SkillIcons] sem ícones de skill: " + handle.OperationException?.Message);
            Version++; // a vista pergunta de novo, agora com o catálogo
        }

        void RequestIcon(int skillId)
        {
            if (!_catalog.TryGetSkillIcon(skillId, out var icon) || !icon.HasStill) return;

            var handle = icon.LoadStill();
            _handles.Add(handle);
            handle.Completed += h =>
            {
                if (_disposed) return;
                if (h.Status == AsyncOperationStatus.Succeeded && h.Result != null)
                {
                    _icons[skillId] = h.Result;
                    Version++;
                }
                else
                {
                    Debug.LogWarning($"[SkillIcons] ícone da skill {skillId} não carregou: " + h.OperationException?.Message);
                }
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
            _requested.Clear();

            _catalog?.Release();
            _catalog = null;
        }
    }
}
