using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0015 FR-5, FR-9, FR-15 (PLAN-0015 4.8, D17, T5.3): o nome da skill com "!!" sobre o lançador, num rótulo do pool.
    public class SkillLabelsViewPlayTests
    {
        GameObject _root, _viewGo;
        SkillSettings _settings;
        Camera _camera;
        readonly Dictionary<uint, Vector3> _heads = new Dictionary<uint, Vector3>();

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
            if (_viewGo != null) Object.Destroy(_viewGo);
            if (_settings != null) Object.Destroy(_settings);
        }

        bool Head(uint id, Camera camera, out Vector3 head) => _heads.TryGetValue(id, out head);

        [UnityTest]
        public IEnumerator SkillLabelsView_NameOverCaster()
        {
            _root = new GameObject("Labels Root");
            _camera = SkillViewKit.NewCamera(_root.transform);
            _settings = ScriptableObject.CreateInstance<SkillSettings>();
            var timeline = new SkillTimeline(_settings, 64);
            _heads[7] = new Vector3(-2f, 2f, 0f);
            _heads[8] = new Vector3(2f, 2f, 0f);

            _viewGo = new GameObject("Labels");
            _viewGo.SetActive(false);
            var document = _viewGo.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            var view = _viewGo.AddComponent<SkillLabelsView>();
            view.Styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/SkillLabels.uss");
            view.LayerTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillLabels.uxml");
            view.LabelTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Skills/SkillLabel.uxml");
            view.Timeline = () => timeline;
            view.Head = Head;
            view.CameraSource = () => _camera;
            view.enabled = true;
            _viewGo.SetActive(true);
            yield return null;
            yield return null;

            view.Refresh();
            Assert.AreEqual(0, view.Shown, "no label, nothing shown");

            timeline.AddLabel(8, "Fire Ball !!", 1000, 3000);
            timeline.AddLabel(7, "skill failed (cause 1)", 1000, 3000);
            view.Refresh();
            yield return null;
            view.Refresh();
            Assert.AreEqual(2, view.Shown);
            var over8 = view.LabelAt(0);
            var over7 = view.LabelAt(1);
            Assert.AreEqual("Fire Ball !!", over8.text, "the skill name with !! over its caster");
            Assert.AreEqual("skill failed (cause 1)", over7.text, "a refusal over the character");
            Assert.AreEqual(DisplayStyle.Flex, over8.style.display.value);
            Assert.Less(over7.style.translate.value.x.value, over8.style.translate.value.x.value, "each over its own unit: 7 is on the left");

            // A unit out of sight has no label; the pool shows what is left.
            _heads.Remove(7);
            view.Refresh();
            Assert.AreEqual(1, view.Shown);
            Assert.AreEqual(DisplayStyle.None, view.LabelAt(1).style.display.value);
        }
    }
}
