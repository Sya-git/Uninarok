using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Uninarok.Catalog;
using Uninarok.Sprites;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-20; PLAN-0022 4.8. O sprite dos emotes: no primeiro pedido carrega o catálogo de efeitos e, uma vez só, a
    // animação dos emotes (SpriteCatalog.TryGetEmote). Dona dos handles; os solta no Dispose. Thread principal.
    internal sealed class EmoteSpriteLoader : IDisposable
    {
        AsyncOperationHandle<SpriteCatalog> _catalogLoad;
        AsyncOperationHandle<SpriteAnimation> _animationLoad;
        bool _disposed;

        /// <summary>
        /// Chama <paramref name="loaded"/> com a animação e a ação do tipo, na ordem dos pedidos; não chama quando o tipo não
        /// tem ação ou os dados não carregam.
        /// </summary>
        public void Load(int type, Action<SpriteAnimation, int> loaded)
        {
            if (_disposed) return;
            if (!_catalogLoad.IsValid())
            {
                _catalogLoad = SpriteCatalog.LoadAsync(SpriteCatalogCategory.Effects);
                _catalogLoad.Completed += handle =>
                {
                    if (handle.Status != AsyncOperationStatus.Succeeded)
                        Debug.LogError("[World] no emote catalog, emotes are not shown: " + handle.OperationException?.Message);
                };
            }

            if (_catalogLoad.IsDone) Find(_catalogLoad, type, loaded);
            else _catalogLoad.Completed += handle => Find(handle, type, loaded);
        }

        void Find(AsyncOperationHandle<SpriteCatalog> catalog, int type, Action<SpriteAnimation, int> loaded)
        {
            if (_disposed || catalog.Status != AsyncOperationStatus.Succeeded) return;
            if (!catalog.Result.TryGetEmote(type, out var sprite, out int action) || !sprite.HasAnimation) return;

            if (!_animationLoad.IsValid())
            {
                _animationLoad = sprite.LoadAnimation();
                _animationLoad.Completed += handle =>
                {
                    if (handle.Status != AsyncOperationStatus.Succeeded)
                        Debug.LogError("[World] no emote sprite, emotes are not shown: " + handle.OperationException?.Message);
                };
            }

            if (_animationLoad.IsDone) Give(_animationLoad, action, loaded);
            else _animationLoad.Completed += handle => Give(handle, action, loaded);
        }

        void Give(AsyncOperationHandle<SpriteAnimation> animation, int action, Action<SpriteAnimation, int> loaded)
        {
            if (!_disposed && animation.Status == AsyncOperationStatus.Succeeded) loaded(animation.Result, action);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_animationLoad.IsValid()) Addressables.Release(_animationLoad);
            if (!_catalogLoad.IsValid()) return;
            // O que ainda carrega é solto quando terminar: o catálogo só então segura os índices.
            if (_catalogLoad.IsDone) Release(_catalogLoad);
            else _catalogLoad.Completed += Release;
        }

        static void Release(AsyncOperationHandle<SpriteCatalog> catalog)
        {
            if (catalog.Status == AsyncOperationStatus.Succeeded) catalog.Result.Release();
            Addressables.Release(catalog);
        }
    }
}
