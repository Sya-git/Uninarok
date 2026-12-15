using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Map;
using Uninarok.UI;
using Uninarok.World.View;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Liga os nomes na tela ao jogo (objeto da cena Bootstrap; SPEC-0021 FR-7 a FR-11; PLAN-0021 4.9): carrega os dados
    /// do cliente, cria a <see cref="TargetNamesView"/> e pede o nome ao servidor quando o alvo (sob o mouse ou atacado)
    /// muda. A vista funciona antes de os dados chegarem; o que falhar ao carregar gera um erro e o resto segue. Cada
    /// carga é liberada no <c>OnDestroy</c>, ou ao terminar, se o objeto morreu antes. Thread principal.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TargetBinder : MonoBehaviour
    {
        public WorldBootstrap World;
        public OwnInput Input;
        public UiRoot Root;
        public TargetUiSettings Settings;
        /// <summary><c>Assets/UI/Target.uss</c>.</summary>
        public StyleSheet Styles;
        /// <summary><c>UI/Target/TargetNames.uxml</c> (moldura dos nomes).</summary>
        public VisualTreeAsset NamesTree;
        /// <summary><c>UI/Target/TargetName.uxml</c> (um nome).</summary>
        public VisualTreeAsset NameTree;
        /// <summary><c>UI/Target/PickupNotice.uxml</c>.</summary>
        public VisualTreeAsset PickupTree;

        TargetNamesView _view;
        PickupNoticeView _notice;
        ItemIconCache _icons;
        // Sessão à qual os avisos de coleta estão assinados: assina uma vez por sessão.
        WorldSession _listened;
        AsyncOperationHandle<ClientMessageTable> _messageLoad;
        AsyncOperationHandle<ItemDatabase> _itemLoad;
        AsyncOperationHandle<ClientTitleTable> _titleLoad;
        uint _hover, _marked;
        bool _destroyed;

        internal TargetNamesView View => _view;

        /// <summary>Alguma carga ainda não terminou.</summary>
        internal bool Loading => Pending(_messageLoad) || Pending(_itemLoad) || Pending(_titleLoad);

        void Start()
        {
            if (World == null || Root == null || Settings == null)
            {
                Debug.LogWarning("[World] target binder without world, UI root or settings: target names are not shown");
                enabled = false;
                return;
            }

            _view = gameObject.AddComponent<TargetNamesView>();
            _view.Init(World, Input, Root.WorldLayer, Settings, Styles, NamesTree, NameTree);
            _notice = gameObject.AddComponent<PickupNoticeView>();
            _notice.Init(Root.HudLayer, Settings, Styles, PickupTree);
            World.MapChanged += OnMapChanged;
            World.WorldLeft += OnWorldLeft;

            _messageLoad = ClientMessageTable.LoadAsync();
            _messageLoad.Completed += OnMessagesLoaded;
            _itemLoad = ItemDatabase.LoadAsync();
            _itemLoad.Completed += OnItemsLoaded;
            _titleLoad = ClientTitleTable.LoadAsync();
            _titleLoad.Completed += OnTitlesLoaded;
        }

        // O pedido sai quando a unidade passa a ser o alvo, não a cada quadro; o limite por id é do UnitNames.
        void LateUpdate()
        {
            var session = World.Session;
            if (session == null) return;
            Listen(session);
            bool inMap = session.Model != null;
            uint hover = inMap && Input != null ? Input.HoverTarget : 0;
            uint marked = inMap ? session.Combat.MarkedTarget(World.Clock.Now) : 0;
            if (hover != _hover)
            {
                _hover = hover;
                RequestName(session, hover);
            }
            if (marked != _marked)
            {
                _marked = marked;
                RequestName(session, marked);
            }
        }

        // Os avisos de coleta: ganho do inventário e recusa de coleta. Assina só uma vez por sessão.
        void Listen(WorldSession session)
        {
            if (_listened == session) return;
            Unlisten();
            _listened = session;
            session.ItemAdded += _notice.ShowGain;
            session.Combat.PickupRefused += _notice.ShowRefused;
        }

        void Unlisten()
        {
            if (_listened == null) return;
            _listened.ItemAdded -= _notice.ShowGain;
            _listened.Combat.PickupRefused -= _notice.ShowRefused;
            _listened = null;
        }

        // O nome do item no chão vem dos dados do cliente: o servidor não é consultado.
        static void RequestName(WorldSession session, uint id)
        {
            if (id == 0 || !session.Model.TryGetSlot(id, out int slot) || session.Model[slot].IsItem) return;
            session.Names.Request(id);
        }

        void OnMapChanged(MapData map) => Forget();

        void OnWorldLeft() => Forget();

        void Forget()
        {
            _hover = _marked = 0;
            _view.Clear();
            _notice.Clear();
        }

        void OnMessagesLoaded(AsyncOperationHandle<ClientMessageTable> load)
        {
            if (_destroyed) Release(ref _messageLoad);
            else if (load.Status == AsyncOperationStatus.Succeeded)
            {
                _view.SetMessages(load.Result);
                _notice.SetMessages(load.Result);
            }
            else Debug.LogError("[World] no client messages, ground item names are not shown: " + load.OperationException?.Message);
        }

        void OnItemsLoaded(AsyncOperationHandle<ItemDatabase> load)
        {
            if (_destroyed) ReleaseItems();
            else if (load.Status == AsyncOperationStatus.Succeeded)
            {
                _view.SetItems(load.Result);
                _icons = new ItemIconCache(load.Result);
                _notice.SetItems(load.Result, _icons);
            }
            else Debug.LogError("[World] no item data, ground item names are not shown: " + load.OperationException?.Message);
        }

        void OnTitlesLoaded(AsyncOperationHandle<ClientTitleTable> load)
        {
            if (_destroyed) Release(ref _titleLoad);
            else if (load.Status == AsyncOperationStatus.Succeeded) _view.SetTitles(load.Result);
            else Debug.LogError("[World] no client titles, player titles are not shown: " + load.OperationException?.Message);
        }

        void OnDestroy()
        {
            _destroyed = true;
            if (World != null)
            {
                World.MapChanged -= OnMapChanged;
                World.WorldLeft -= OnWorldLeft;
            }
            Unlisten();
            // Antes de soltar os dados que ela usa; desligar limpa os textos.
            if (_view != null)
            {
                _view.enabled = false;
                Destroy(_view);
            }
            if (_notice != null)
            {
                _notice.enabled = false;
                Destroy(_notice);
            }
            // Antes de soltar o banco de itens, que o cache de ícones usa.
            _icons?.Dispose();
            _icons = null;
            // O que ainda está carregando é solto pelo próprio Completed.
            if (!Pending(_messageLoad)) Release(ref _messageLoad);
            if (!Pending(_itemLoad)) ReleaseItems();
            if (!Pending(_titleLoad)) Release(ref _titleLoad);
        }

        static bool Pending<T>(AsyncOperationHandle<T> load) => load.IsValid() && !load.IsDone;

        static void Release<T>(ref AsyncOperationHandle<T> load)
        {
            if (load.IsValid()) Addressables.Release(load);
            load = default;
        }

        // O banco segura o handle da tabela e o handle da carga segura o seu: os dois são soltos.
        void ReleaseItems()
        {
            if (_itemLoad.IsValid() && _itemLoad.Status == AsyncOperationStatus.Succeeded) _itemLoad.Result.Release();
            Release(ref _itemLoad);
        }
    }
}
