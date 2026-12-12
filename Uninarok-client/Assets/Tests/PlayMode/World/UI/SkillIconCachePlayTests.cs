using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.TestTools;
using Uninarok.Catalog;
using Uninarok.Sprites;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0019 FR-1 (PLAN-0019 4.5, D37): o cache de ícones com o catálogo real da categoria SkillIcons. Registro só com
    // animação (Habilidades Básicas, skill 1) usa o primeiro quadro; registro com Still não muda; Dispose solta os handles.
    public class SkillIconCachePlayTests
    {
        const int BasicSkill = 1;   // NV_BASIC: só Animation (ACT de várias camadas)
        const int BashSkill = 5;    // SM_BASH: tem Still

        static IEnumerator WaitIcon(SkillIconCache cache, int skillId, System.Action<Sprite> done)
        {
            Sprite icon = null;
            for (int i = 0; i < 600 && !cache.TryGet(skillId, out icon); i++) yield return null;
            done(icon);
        }

        static void AssumeCatalog()
        {
#if UNITY_EDITOR
            if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.SkillIcons)) == null)
                Assert.Ignore("o catálogo de ícones de skill não está importado");
#endif
        }

        [UnityTest]
        public IEnumerator AnimationOnlyRecord_ReturnsFirstFrameAsIcon()
        {
            AssumeCatalog();
            using (var cache = new SkillIconCache())
            {
                Sprite icon = null;
                yield return WaitIcon(cache, BasicSkill, s => icon = s);
                Assert.That(icon != null, Is.True, "skill 1 só tem animação e mesmo assim devolve um ícone");
                Assert.That(cache.Version, Is.GreaterThan(0));
            }
        }

        [UnityTest]
        public IEnumerator StillRecord_StillReturnsItsStill_AndNoAnimationHandleIsKept()
        {
            AssumeCatalog();
            using (var cache = new SkillIconCache())
            {
                Sprite icon = null;
                yield return WaitIcon(cache, BashSkill, s => icon = s);
                Assert.That(icon != null, Is.True, "skill com Still devolve o Still");
                Assert.That(AnimationHandles(cache).Count, Is.EqualTo(0), "o caminho do Still não carrega animação");
            }
        }

        [UnityTest]
        public IEnumerator Dispose_ReleasesTheAnimationHandle()
        {
            AssumeCatalog();
            var cache = new SkillIconCache();
            Sprite icon = null;
            yield return WaitIcon(cache, BasicSkill, s => icon = s);
            Assert.That(icon != null, Is.True);

            var handles = AnimationHandles(cache);
            Assert.That(handles.Count, Is.EqualTo(1));
            Assert.That(handles[0].IsValid(), Is.True, "o handle fica vivo enquanto o ícone é usado");

            var copy = handles[0];
            cache.Dispose();
            Assert.That(copy.IsValid(), Is.False, "Dispose libera o handle da animação");
            Assert.That(cache.TryGet(BasicSkill, out _), Is.False, "depois do Dispose o cache está vazio");
        }

        static List<AsyncOperationHandle<SpriteAnimation>> AnimationHandles(SkillIconCache cache)
        {
            var field = typeof(SkillIconCache).GetField("_animationHandles", BindingFlags.Instance | BindingFlags.NonPublic);
            return (List<AsyncOperationHandle<SpriteAnimation>>)field.GetValue(cache);
        }
    }
}
