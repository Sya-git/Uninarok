using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Uninarok.Effects;
using Uninarok.RoImport.Editor.Effects;

namespace Uninarok.RoImport.Tests
{
    // O índice commitado precisa listar todo asset de efeito do projeto; um efeito fora dele não toca em jogo.
    public sealed class EffectIndexCompletenessTests
    {
        [Test]
        public void CommittedIndex_ListsEveryEffectAssetOnDisk()
        {
            var index = AssetDatabase.LoadAssetAtPath<EffectCatalogIndex>(EffectCatalog.IndexKey);
            Assert.IsNotNull(index, EffectCatalog.IndexKey);
            var listed = index.Assets.Select(a => a.Guid).ToHashSet();
            var missing = RoEffectCatalogIndexConverter.EffectAssetPaths("Assets/Art/Imported/effect", "Assets/Data/Effects/Authored")
                .Where(p => !listed.Contains(AssetDatabase.AssetPathToGUID(p)))
                .ToArray();
            Assert.IsEmpty(missing, missing.Length + " fora do índice, por exemplo: " + string.Join(", ", missing.Take(5)));
        }
    }
}
