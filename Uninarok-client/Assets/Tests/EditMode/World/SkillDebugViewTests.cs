using NUnit.Framework;
using UnityEngine;
using Uninarok.World.Dev;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-14 (PLAN-0015 4.10): o F7 lista os eventos de skill como chegaram, com os valores dos pacotes. O texto é a
    // função Text() sobre o anel; o desenho na tela não é testado aqui.
    public class SkillDebugViewTests
    {
        SkillRig _world;
        GameObject _go;
        SkillDebugView _view;

        [SetUp]
        public void SetUp()
        {
            _world = new SkillRig(null, FireBolt);
            _go = new GameObject("SkillDebugView");
            _view = _go.AddComponent<SkillDebugView>();
            _view.Use(_world.Session);
            _view.Bind(_world.Session);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            _world.Dispose();
        }

        void Raise(in SkillEvent e) => _world.Session.SkillTimeline.Raise(e);

        [Test]
        public void SkillDebugView_ListsEventsAsReceived()
        {
            Raise(new SkillEvent(SkillEventKind.CastStart, 1000, _world.Own, 152, skillId: 28, castMs: 700, element: 3, x: 150, y: 200));
            Raise(new SkillEvent(SkillEventKind.Used, 1700, _world.Own, 152, skillId: 28, level: 5, motionMs: 400));
            Raise(new SkillEvent(SkillEventKind.Hit, 1750, _world.Own, 152, skillId: 28, level: 5, motionMs: 400, damage: 321, hits: 3, hitIndex: 1));
            Raise(new SkillEvent(SkillEventKind.Refused, 1800, _world.Own, skillId: 28, cause: 7));

            string text = _view.Text();
            int start = text.IndexOf("CastStart", System.StringComparison.Ordinal);
            int used = text.IndexOf("Used", start, System.StringComparison.Ordinal);
            int hit = text.IndexOf("Hit", used, System.StringComparison.Ordinal);
            int refused = text.IndexOf("Refused", hit, System.StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0));
            Assert.That(used, Is.GreaterThan(start), "na ordem de chegada");
            Assert.That(hit, Is.GreaterThan(used));
            Assert.That(refused, Is.GreaterThan(hit));
            StringAssert.Contains("events 4 (last 4)", text);
            StringAssert.Contains("cast 700 ms  element 3  cell 150,200", text);
            StringAssert.Contains("dmg 321  hit 2/3  attackMT 400", text);
            StringAssert.Contains("skill 28  cause 7", text);
            StringAssert.Contains("refusals 1", text);
        }

        [Test]
        public void SkillDebugView_KeepsTheLast20_OldestDropped()
        {
            for (int i = 0; i < 25; i++)
                Raise(new SkillEvent(SkillEventKind.Hit, (uint)(5000 + i), _world.Own, 152, skillId: 28, damage: 100 + i, hits: 1));

            string text = _view.Text();
            StringAssert.Contains("events 25 (last 20)", text);
            StringAssert.DoesNotContain("dmg 104 ", text, "o sexto evento (índice 5) é o mais velho que sobra; o quinto saiu");
            StringAssert.Contains("dmg 105 ", text);
            StringAssert.Contains("dmg 124 ", text);
            Assert.Less(text.IndexOf("dmg 105 ", System.StringComparison.Ordinal), text.IndexOf("dmg 124 ", System.StringComparison.Ordinal));
        }
    }
}
