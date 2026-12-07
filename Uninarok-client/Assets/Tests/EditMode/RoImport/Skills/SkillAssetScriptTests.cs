using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Uninarok.RoImport.Tests
{
    // Um ScriptableObject sem MonoScript próprio é gravado com m_Script vazio e some depois do import.
    public sealed class SkillAssetScriptTests
    {
        [Test]
        public void EverySkillDataScriptableObject_HasItsOwnScript()
        {
            foreach (var type in typeof(Uninarok.SkillData.SkillCatalogAsset).Assembly.GetTypes()
                         .Where(t => !t.IsAbstract && typeof(ScriptableObject).IsAssignableFrom(t)))
            {
                var instance = ScriptableObject.CreateInstance(type);
                try { Assert.IsNotNull(MonoScript.FromScriptableObject(instance), type.Name); }
                finally { Object.DestroyImmediate(instance); }
            }
        }
    }
}
