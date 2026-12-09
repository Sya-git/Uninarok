using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using Uninarok.Audio.Editor;
using Uninarok.Audio.Testing;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-1, FR-11: the Addressables groups and entries of the audio content (plan 4.4, D4). The settings are
    // throwaway (memory only), never the project's.
    public sealed class SoundAddressablesTests
    {
        AddressableAssetSettings _settings;
        string _wav;
        string _cue;

        [SetUp]
        public void SetUp()
        {
            _wav = WavFixture.Write("addr/ping.wav", 0.2);
            AssetDatabase.ImportAsset(_wav);
            _cue = _wav + ".asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SoundCue>(), _cue);
            // Settings só em memória (isPersisted false): grupos e schemas não viram assets. Um grupo salvo em disco
            // dispara o pós-processador do Addressables, que o junta aos settings do projeto quando o nome não existe
            // lá (caso do "other") e deixa uma referência morta em m_GroupAssets depois que o asset é apagado.
            _settings = AddressableAssetSettings.Create("Assets/__soundaatests", "TestAddressables", false, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            WavFixture.DeleteAll();
        }

        [Test]
        public void Ensure_CreatesTheTwoGroupsAndTheMissingEntries()
        {
            int changes = SoundAddressables.Ensure(_settings, new[] { _wav }, new[] { _cue });

            Assert.That(changes, Is.GreaterThan(0));
            var audio = _settings.FindGroup(SoundAddressables.ClipGroup);
            var data = _settings.FindGroup(SoundAddressables.DataGroup);
            Assert.That(audio, Is.Not.Null);
            Assert.That(data, Is.Not.Null);
            var wavEntry = audio.entries.Single();
            Assert.That(wavEntry.AssetPath, Is.EqualTo(_wav));
            Assert.That(wavEntry.address, Is.EqualTo(_wav), "address = project path");
            var cueEntry = data.entries.Single(e => e.AssetPath == _cue);
            Assert.That(cueEntry.address, Is.EqualTo(_cue));
            foreach (string folder in new[] { "Assets/Settings/Audio", "Assets/Data/Audio" })
            {
                if (AssetDatabase.IsValidFolder(folder))
                    Assert.That(data.entries.Any(e => e.AssetPath == folder && e.address == folder), Is.True, folder);
            }
        }

        [Test]
        public void Ensure_SecondRunChangesNothing()
        {
            SoundAddressables.Ensure(_settings, new[] { _wav }, new[] { _cue });

            Assert.That(SoundAddressables.Ensure(_settings, new[] { _wav }, new[] { _cue }), Is.EqualTo(0));
        }

        [Test]
        public void Ensure_GroupSchemas_AudioIsPackSeparatelyLocalAndIncluded()
        {
            SoundAddressables.Ensure(_settings, new[] { _wav }, new[] { _cue });

            var audio = _settings.FindGroup(SoundAddressables.ClipGroup).GetSchema<BundledAssetGroupSchema>();
            Assert.That(audio.BundleMode, Is.EqualTo(BundledAssetGroupSchema.BundlePackingMode.PackSeparately));
            Assert.That(audio.IncludeInBuild, Is.True);
            Assert.That(audio.BuildPath.GetName(_settings), Is.EqualTo(AddressableAssetSettings.kLocalBuildPath));
            Assert.That(audio.LoadPath.GetName(_settings), Is.EqualTo(AddressableAssetSettings.kLocalLoadPath));

            var data = _settings.FindGroup(SoundAddressables.DataGroup).GetSchema<BundledAssetGroupSchema>();
            Assert.That(data.BundleMode, Is.EqualTo(BundledAssetGroupSchema.BundlePackingMode.PackTogether));
            Assert.That(data.IncludeInBuild, Is.True);
            Assert.That(data.BuildPath.GetName(_settings), Is.EqualTo(AddressableAssetSettings.kLocalBuildPath));
            Assert.That(data.LoadPath.GetName(_settings), Is.EqualTo(AddressableAssetSettings.kLocalLoadPath));
        }

        [Test]
        public void Ensure_LeavesExistingGroupsAndEntriesUntouched()
        {
            var existing = _settings.CreateGroup(SoundAddressables.ClipGroup, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            existing.GetSchema<BundledAssetGroupSchema>().BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            var other = _settings.CreateGroup("other", false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var entry = _settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(_cue), other, false, false);
            entry.SetAddress("custom-address", false);

            SoundAddressables.Ensure(_settings, new[] { _wav }, new[] { _cue });

            Assert.That(_settings.FindGroup(SoundAddressables.ClipGroup), Is.SameAs(existing));
            Assert.That(existing.GetSchema<BundledAssetGroupSchema>().BundleMode, Is.EqualTo(BundledAssetGroupSchema.BundlePackingMode.PackTogether), "an existing group's schema is not rewritten");
            Assert.That(entry.parentGroup, Is.SameAs(other), "an entry already somewhere stays there");
            Assert.That(entry.address, Is.EqualTo("custom-address"));
            Assert.That(existing.entries.Single().AssetPath, Is.EqualTo(_wav));
        }
    }
}
