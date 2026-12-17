using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-18, FR-19; PLAN-0031 4.5. O ícone da classe de um membro, com a coroa do líder sobre ele: usado na linha da
    // janela e na mini-janela. A hierarquia (party-icon com os filhos party-icon-art e party-icon-crown) vem do UXML. Morto
    // troca a arte pela caveira (_die); offline ganha a classe party-icon--offline (cinza só no ícone, não na coroa, pelo
    // Party.uss). Classe sem arte: quadrado liso do USS e um LogWarning por classe. Thread principal.
    [NoAutoStaticsCleanup] // só evita repetir o aviso por classe; sobreviver a um reinício do Play é inofensivo
    internal sealed class PartyJobIcon
    {
        public const string OfflineClass = "party-icon--offline", PlainClass = "party-icon--plain";

        static readonly HashSet<int> Warned = new HashSet<int>();

        // Para os testes: recomeça a contagem de um aviso por classe.
        internal static void ResetWarnings() => Warned.Clear();

        readonly PartySkin _skin;
        readonly VisualElement _art, _crown;
        int _job;
        bool _dead, _drawn;

        public PartyJobIcon(VisualElement root, PartySkin skin)
        {
            _skin = skin;
            Root = root;
            _art = root.Q("party-icon-art");
            _crown = root.Q("party-icon-crown");
            if (skin != null && skin.Crown != null)
            {
                _crown.style.backgroundImage = new StyleBackground(skin.Crown);
                _crown.style.width = skin.Crown.rect.width;
                _crown.style.height = skin.Crown.rect.height;
            }
        }

        public VisualElement Root { get; }

        /// <summary>Atualiza o ícone; a arte só é trocada quando a classe ou a morte mudam.</summary>
        public void Set(int job, bool leader, bool online, bool dead)
        {
            Root.EnableInClassList(OfflineClass, !online);

            if (!_drawn || job != _job || dead != _dead)
            {
                _drawn = true;
                _job = job;
                _dead = dead;
                Sprite sprite = null;
                if (_skin != null && _skin.TryGetJob(job, out PartyJobArt art)) sprite = dead && art.Dead != null ? art.Dead : art.Alive;
                if (sprite == null && Warned.Add(job)) Debug.LogWarning($"[PartyJobIcon] sem arte de ícone para a classe {job}");

                _art.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.Null);
                _art.EnableInClassList(PlainClass, sprite == null);
            }

            _crown.style.display = leader && _skin != null && _skin.Crown != null ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
