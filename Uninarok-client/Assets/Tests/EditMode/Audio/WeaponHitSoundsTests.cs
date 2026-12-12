using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0017 FR-4, FR-6, plano 4.4 e 6: tabela de sons de acerto.
    public sealed class WeaponHitSoundsTests
    {
        const int Sword = 2;

        WeaponHitSounds _table;
        readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _table = ScriptableObject.CreateInstance<WeaponHitSounds>();
            _created.Add(_table);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++)
                Object.DestroyImmediate(_created[i]);
            _created.Clear();
        }

        SoundCue Cue(string name)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.name = name;
            _created.Add(cue);
            return cue;
        }

        [Test]
        public void Import_UneditedRow_TakesTheNewSound()
        {
            var first = Cue("first");
            var second = Cue("second");

            _table.Import(Sword, "WEAPONTYPE_SWORD", first);
            Assert.AreSame(first, _table.Of(Sword));

            _table.Import(Sword, "WEAPONTYPE_SWORD", second);
            Assert.AreSame(second, _table.Of(Sword));
            Assert.AreSame(second, _table.Rows[Sword].Imported);
            Assert.AreEqual("WEAPONTYPE_SWORD", _table.Rows[Sword].Name);
        }

        [Test]
        public void Import_EditedRow_KeepsTheEdit()
        {
            var edit = Cue("edit");
            var fresh = Cue("fresh");
            _table.Import(Sword, "WEAPONTYPE_SWORD", Cue("first"));
            _table.Rows[Sword].Sound = edit;

            _table.Import(Sword, "WEAPONTYPE_SWORD", fresh);

            Assert.AreSame(edit, _table.Of(Sword));
            Assert.AreSame(fresh, _table.Rows[Sword].Imported);
        }

        [Test]
        public void Import_EmptiedRow_StaysEmpty()
        {
            var first = Cue("first");
            _table.Import(Sword, "WEAPONTYPE_SWORD", first);
            _table.Rows[Sword].Sound = null;

            _table.Import(Sword, "WEAPONTYPE_SWORD", first);
            _table.Import(Sword, "WEAPONTYPE_SWORD", Cue("second"));

            Assert.IsNull(_table.Of(Sword));
        }

        [Test]
        public void ImportBareSwing_FollowsTheSameRule()
        {
            var first = Cue("first");
            var second = Cue("second");

            _table.ImportBareSwing(first);
            _table.ImportBareSwing(second);
            Assert.AreSame(second, _table.BareSwing.Sound);

            _table.BareSwing.Sound = null;
            _table.ImportBareSwing(first);
            Assert.IsNull(_table.BareSwing.Sound);
            Assert.AreSame(first, _table.BareSwing.Imported);
        }

        [Test]
        public void Import_TypeOutsideTheTable_IsIgnored()
        {
            _table.Import(WeaponHitSounds.Types, "WEAPONTYPE_EXTRA", Cue("extra"));
            _table.Import(-1, "WEAPONTYPE_EXTRA", Cue("negative"));

            Assert.AreEqual(WeaponHitSounds.Types, _table.Rows.Length);
            Assert.IsEmpty(_table.Cues());
        }

        [Test]
        public void Of_WithoutCue_IsNull()
        {
            Assert.IsNull(_table.Of(0));
            Assert.IsNull(_table.Of(WeaponHitSounds.Types - 1));
            Assert.IsNull(_table.Of(WeaponHitSounds.Types));
            Assert.IsNull(_table.Of(WeaponHitSounds.None));
            Assert.IsNull(_table.Of(WeaponHitSounds.NonPlayer));
        }

        [Test]
        public void Of_NonPlayer_IsTheNonPlayerSound()
        {
            var sound = Cue("nonPlayer");
            _table.NonPlayerSound = sound;

            Assert.AreSame(sound, _table.Of(WeaponHitSounds.NonPlayer));
            Assert.IsNull(_table.Of(WeaponHitSounds.None));
        }

        [Test]
        public void Cues_IncludeBareSwingAndNonPlayer_SkipEmptyRows()
        {
            var sword = Cue("sword");
            var swing = Cue("swing");
            var nonPlayer = Cue("nonPlayer");
            _table.Import(Sword, "WEAPONTYPE_SWORD", sword);
            _table.ImportBareSwing(swing);
            _table.NonPlayerSound = nonPlayer;

            CollectionAssert.AreEquivalent(new[] { sword, swing, nonPlayer }, _table.Cues());
        }
    }
}
