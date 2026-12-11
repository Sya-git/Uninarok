using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Uninarok.RoImport.Core.Skills;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Catalog;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.RoImport.Editor.Skills;
using Uninarok.RoImport.Tests.Catalog;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// The committed skill data of the project, built in memory for the NeedsData reference tests (PLAN-0014 6): the importer run
    /// without writing (<c>RoSkillDataImporter.Run(options, write: false)</c>) over the real client files, the Hercules db and the
    /// authored CSVs, and a <see cref="SkillDatabase"/> over the built content. Nothing is written to the project; the temporary
    /// assets are destroyed by <see cref="Dispose"/>. The fixture is ignored when the data folder or the server db is absent.
    /// </summary>
    internal sealed class SkillDataReferenceData : IDisposable
    {
        public RoSkillDataResult Data { get; private set; }
        public SkillDatabase Db { get; private set; }
        public RoSkillClientTables Client { get; private set; }
        public RoSkillAuthored Authored { get; private set; }
        public string SkillDbPath { get; private set; }
        public string ClifHPath { get; private set; }

        readonly List<UnityEngine.Object> _assets = new List<UnityEngine.Object>();

        public static SkillDataReferenceData Create()
        {
            string dataRoot = CatalogTestFiles.DataRoot; // ignores the fixture when the data folder is absent
            string dbSetting = RoImportSettings.instance.SkillDbPath;
            string dbPath = Path.GetFullPath(Path.IsPathRooted(dbSetting) ? dbSetting : Path.Combine(Directory.GetCurrentDirectory(), dbSetting));
            if (!File.Exists(dbPath)) Assert.Ignore("Hercules skill_db.conf not found: " + dbPath);
            string clif = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(dbPath), "..", "..", "src", "map", "clif.h"));
            if (!File.Exists(clif)) Assert.Ignore("Hercules clif.h not found: " + clif);

            var self = new SkillDataReferenceData { SkillDbPath = dbPath, ClifHPath = clif };
            self.Client = RoSkillClientTables.Load(new RoFolderSource(dataRoot), new RoSkillDecodeLog());
            string authoredRoot = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", RoSkillAuthored.DefaultRelativeRoot);
            self.Authored = RoSkillAuthored.LoadFromDisk(authoredRoot);

            var options = new RoImportOptions { ShowProgress = false };
            self.Data = RoSkillDataImporter.Run(options, write: false).Data;
            self.Db = self.CreateDatabase(self.Data);
            return self;
        }

        SkillDatabase CreateDatabase(RoSkillDataResult r)
        {
            var catalog = New<SkillCatalogAsset>();
            catalog.Skills = r.Skills; catalog.Jobs = r.Jobs; catalog.SkillIdsByJob = r.SkillIdsByJob;
            catalog.Prerequisites = r.Prerequisites; catalog.SpAmounts = r.SpAmounts;
            catalog.SkillSlotsByJob = r.SkillSlotsByJob; catalog.CastTimes = r.CastTimes;

            var motions = New<SkillMotionAsset>();
            motions.Rows = r.MotionRows; motions.Defaults = r.MotionDefaults;

            var effects = New<EffectTableAsset>();
            effects.Entries = r.Effects; effects.Parts = r.EffectParts; effects.Names = r.EffectNames;

            var skillEffects = New<SkillEffectAsset>();
            skillEffects.Rows = r.SkillEffectRows; skillEffects.Refs = r.SkillEffectRefs; skillEffects.GroundUnits = r.GroundUnits;
            skillEffects.CastAuraByElement = r.CastAuraByElement; skillEffects.LockOnEffect = r.LockOnEffect;
            skillEffects.CellMarkerEffect = r.CellMarkerEffect; skillEffects.PerBlow = r.PerBlow;

            var messages = New<SkillMessageAsset>();
            messages.Messages = r.Messages;

            var constants = New<SkillConstantsAsset>();
            constants.Constants = r.Constants;

            return SkillDatabase.Create(catalog, motions, effects, skillEffects, messages, constants);
        }

        T New<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _assets.Add(asset);
            return asset;
        }

        /// <summary>The id of a skill by its id name, from the client's skillid.lub.</summary>
        public int SkillId(string idName)
        {
            Assert.That(Client.Skid.Ids.TryGetValue(idName, out int id), Is.True, idName + " is not in skillid.lub");
            return id;
        }

        /// <summary>The job record by its JOBID constant name.</summary>
        public JobRecord Job(string name)
        {
            foreach (JobRecord job in Data.Jobs)
                if (job.Name == name) return job;
            Assert.Fail(name + " is not in the job table");
            return default;
        }

        public SkillRecord Skill(string idName)
        {
            Assert.That(Db.TryGetSkill(SkillId(idName), out SkillRecord skill), Is.True, idName + " has no catalog row");
            return skill;
        }

        public void Dispose()
        {
            foreach (UnityEngine.Object asset in _assets)
                if (asset != null) UnityEngine.Object.DestroyImmediate(asset);
            _assets.Clear();
        }
    }
}
