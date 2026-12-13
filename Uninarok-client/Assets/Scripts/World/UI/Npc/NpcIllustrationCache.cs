using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-7; PLAN-0028 4.7, D11, D16. A ilustração em cena: carregada sob demanda pelo endereço, uma de cada vez.
    // A carga anterior é liberada na troca e no Release; o resultado que chega depois disso é ignorado (e a carga, já
    // liberada). Falha: um LogWarning por nome, sem imagem.
    public sealed class NpcIllustrationCache
    {
        public const string AddressPrefix = "npc-illust/";

        readonly INpcIllustrationSource _source;
        readonly HashSet<string> _warned = new HashSet<string>(StringComparer.Ordinal);
        string _address;        // nulo: nenhuma ilustração pedida
        IDisposable _load;      // a única carga mantida
        int _request;           // muda a cada troca; resultado de um pedido anterior não vale

        public NpcIllustrationCache() : this(new AddressablesNpcIllustrationSource()) { }

        // Os testes trocam a origem para não depender do GRF.
        internal NpcIllustrationCache(INpcIllustrationSource source) => _source = source;

        // Nulo: nada pedido, carga ainda em andamento ou falha.
        public Sprite Sprite { get; private set; }

        // A imagem pedida chegou. Show e Release não disparam: quem chama já sabe que Sprite mudou.
        public event Action Changed;

        // name como o servidor manda, com ou sem .bmp/.png; nulo ou vazio libera. Repetir o nome em cena não recarrega.
        public void Show(string name)
        {
            string address = Address(name);
            if (address == _address) return;

            Release();
            if (address == null) return;

            _address = address;
            int request = _request;
            _load = _source.Load(address, (sprite, error) => OnLoaded(request, address, sprite, error));
        }

        public void Release()
        {
            _request++;
            _address = null;
            Sprite = null;

            var load = _load;
            _load = null;
            load?.Dispose();
        }

        void OnLoaded(int request, string address, Sprite sprite, string error)
        {
            if (request != _request) return;

            if (sprite == null)
            {
                if (_warned.Add(address)) Debug.LogWarning($"[NpcIllustrations] ilustração {address} não carregou: {error}");
                return;
            }

            Sprite = sprite;
            Changed?.Invoke();
        }

        static string Address(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            if (name.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                name = name.Substring(0, name.Length - 4);
            return name.Length == 0 ? null : AddressPrefix + name.ToLowerInvariant();
        }
    }

    internal interface INpcIllustrationSource
    {
        // done recebe a imagem, ou nulo e o motivo. Dispose do retorno libera a carga, pronta ou em andamento.
        IDisposable Load(string address, Action<Sprite, string> done);
    }

    internal sealed class AddressablesNpcIllustrationSource : INpcIllustrationSource
    {
        public IDisposable Load(string address, Action<Sprite, string> done) => new Request(address, done);

        // Consulta o endereço antes: LoadAssetAsync de um nome que não existe faz o Addressables registrar um erro, e um
        // nome desconhecido vindo do servidor é só um aviso.
        sealed class Request : IDisposable
        {
            AsyncOperationHandle<Sprite> _asset;
            bool _released;

            public Request(string address, Action<Sprite, string> done)
            {
                var search = Addressables.LoadResourceLocationsAsync(address, typeof(Sprite));
                search.Completed += found =>
                {
                    bool exists = found.Status == AsyncOperationStatus.Succeeded && found.Result.Count > 0;
                    Addressables.Release(found);
                    if (_released) return;
                    if (!exists)
                    {
                        done(null, "endereço inexistente");
                        return;
                    }

                    _asset = Addressables.LoadAssetAsync<Sprite>(address);
                    _asset.Completed += h => done(
                        h.Status == AsyncOperationStatus.Succeeded ? h.Result : null, h.OperationException?.Message);
                };
            }

            public void Dispose()
            {
                _released = true;
                if (_asset.IsValid()) Addressables.Release(_asset);
            }
        }
    }
}
