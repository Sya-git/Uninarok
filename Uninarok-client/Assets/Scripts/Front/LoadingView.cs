using Uninarok.Networking.Flow;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;

namespace Uninarok.Front
{
    // SPEC-0023 FR-17; PLAN-0023 4.12 e 5. Tela de carregamento: uma imagem do cliente original, sorteada a cada vez que a
    // tela aparece, e a barra de progresso. Só a imagem na tela fica na memória; sem ela, sobra o fundo preto do Front.
    internal sealed class LoadingView
    {
        // Parte da barra que acompanha a cena; o resto é do mapa pronto.
        const float SceneShare = 0.9f;

        readonly VisualElement _image;
        readonly ProgressBar _bar;
        AsyncOperationHandle<Texture2D> _load;   // válido enquanto a tela mostra, ou carrega, uma imagem
        bool _visible;
        bool _staleProgress;                     // o progresso lido ainda é o da cena do mapa anterior

        internal VisualElement Root { get; }

        // Um teste troca a lista, antes de a tela aparecer.
        internal AssetReferenceT<Texture2D>[] Images { get; set; }

        internal AsyncOperationHandle<Texture2D> ImageLoad => _load;

        internal LoadingView(FrontSkin skin)
        {
            Images = skin != null ? skin.LoadingImages : null;

            Root = new VisualElement { name = "front-loading" };
            Root.AddToClassList("front-loading");
            Root.style.display = DisplayStyle.None;

            _image = new VisualElement { name = "loading-image" };
            _image.AddToClassList("front-loading__image");
            Root.Add(_image);

            _bar = new ProgressBar { name = "loading-progress", lowValue = 0f, highValue = 1f };
            _bar.AddToClassList("front-loading__bar");
            Root.Add(_bar);
        }

        // Já visível, a imagem continua a mesma até a tela sair.
        internal void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            Root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible)
            {
                ReleaseImage();
                return;
            }

            _staleProgress = false;
            _bar.SetValueWithoutNotify(0f);
            LoadImage();
        }

        // Por frame, com a tela visível: sem alocação.
        internal void SetProgress(FlowState state, bool mapReady, float mapLoad)
        {
            float value;
            if (state == FlowState.ConnectingToMap)
            {
                // Entre dois servidores de mapa a cena anterior continua carregada e o progresso lê 1 até a carga nova.
                _staleProgress = mapLoad >= 1f;
                value = 0f;
            }
            else if (mapReady)
            {
                value = 1f;
            }
            else
            {
                if (mapLoad < 1f) _staleProgress = false;
                value = _staleProgress ? 0f : SceneShare * Mathf.Clamp01(mapLoad);
            }

            if (value != _bar.value) _bar.SetValueWithoutNotify(value);
        }

        void LoadImage()
        {
            int count = Images?.Length ?? 0;
            if (count == 0) return;

            AssetReferenceT<Texture2D> image = Images[Random.Range(0, count)];
            if (image == null || !image.RuntimeKeyIsValid())
            {
                Debug.LogWarning("[Front] referência de imagem de loading inválida; fica o fundo preto");
                return;
            }

            // Pela chave, e não pela referência: cada carga tem o próprio handle.
            _load = Addressables.LoadAssetAsync<Texture2D>(image.RuntimeKey);
            _load.Completed += OnImageLoaded;
        }

        void OnImageLoaded(AsyncOperationHandle<Texture2D> load)
        {
            if (!load.Equals(_load)) return;   // a tela saiu antes de a imagem chegar
            if (load.Status == AsyncOperationStatus.Succeeded)
                _image.style.backgroundImage = new StyleBackground(load.Result);
            else
                Debug.LogWarning("[Front] sem a imagem de loading; fica o fundo preto: " + load.OperationException?.Message);
        }

        void ReleaseImage()
        {
            _image.style.backgroundImage = StyleKeyword.None;
            if (!_load.IsValid()) return;
            AsyncOperationHandle<Texture2D> load = _load;
            _load = default;
            Addressables.Release(load);
        }
    }
}
