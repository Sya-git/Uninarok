using NUnit.Framework;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;

namespace Uninarok.Front.Tests
{
    // SPEC-0023 FR-13, FR-14; PLAN-0023 4.11: escolhas da criação e o CharacterDraft, puro.
    [Ignore("pending T4.8")]
    public class CreationModelTests
    {
        static CreationModel Named(string name)
        {
            var model = new CreationModel(3, AccountSex.SEX_MALE);
            model.SetName(name);
            return model;
        }

        [Test]
        public void New_StartsAsHumanWithTheFirstStyleAndColour()
        {
            var model = new CreationModel(4, AccountSex.SEX_FEMALE);

            Assert.AreEqual(4, model.Slot);
            Assert.AreEqual(CreationRace.Human, model.Race);
            Assert.AreEqual(AccountSex.SEX_FEMALE, model.Sex);
            Assert.AreEqual(1, model.HairStyle);
            Assert.AreEqual(0, model.HairColour);
            Assert.AreEqual(string.Empty, model.Name);
        }

        [TestCase(AccountSex.SEX_MALE)]
        [TestCase(AccountSex.SEX_FEMALE)]
        public void StyleCount_Is23ForHumanAnd6ForDoramInBothSexes(AccountSex sex)
        {
            var model = new CreationModel(0, sex);

            Assert.AreEqual(23, model.StyleCount);
            model.SetRace(CreationRace.Doram);
            Assert.AreEqual(6, model.StyleCount);
        }

        [TestCase(false, 23)]
        [TestCase(true, 6)]
        public void SetHairStyle_AcceptsOnlyTheImageNumbersOfTheRace(bool doram, int last)
        {
            var model = new CreationModel(0, AccountSex.SEX_MALE);
            model.SetRace(doram ? CreationRace.Doram : CreationRace.Human);

            model.SetHairStyle(last);
            Assert.AreEqual(last, model.HairStyle);

            model.SetHairStyle(last + 1);
            model.SetHairStyle(0);
            Assert.AreEqual(last, model.HairStyle);
        }

        [Test]
        public void SetRace_StyleThatTheRaceDoesNotHave_ReturnsToTheFirst()
        {
            var model = new CreationModel(0, AccountSex.SEX_MALE);
            model.SetHairStyle(20);

            model.SetRace(CreationRace.Doram);

            Assert.AreEqual(1, model.HairStyle);
        }

        [Test]
        public void SetHairColour_AcceptsZeroToEight()
        {
            var model = new CreationModel(0, AccountSex.SEX_MALE);

            model.SetHairColour(8);
            Assert.AreEqual(8, model.HairColour);

            model.SetHairColour(9);
            model.SetHairColour(-1);
            Assert.AreEqual(8, model.HairColour);
        }

        [TestCase("", false)]
        [TestCase("abc", false)]
        [TestCase("abcd", true)]
        [TestCase("abcdefghijklmnopqrstuvw", true)]   // 23
        [TestCase("abcdefghijklmnopqrstuvwx", false)] // 24
        public void IsNameValid_Takes4To23Bytes(string name, bool valid)
        {
            var model = Named(name);

            Assert.AreEqual(valid, model.IsNameValid);
        }

        [Test]
        public void TryBuildDraft_InvalidName_Fails()
        {
            var model = Named("abc");

            Assert.IsFalse(model.TryBuildDraft(out _));
        }

        [TestCase(false, PlayerJob.JOB_NOVICE)]
        [TestCase(true, PlayerJob.JOB_SUMMONER)]
        public void TryBuildDraft_CarriesTheChoices(bool doram, PlayerJob job)
        {
            var model = Named("Novato");
            model.SetRace(doram ? CreationRace.Doram : CreationRace.Human);
            model.SetSex(AccountSex.SEX_FEMALE);
            model.SetHairStyle(5);
            model.SetHairColour(7);

            Assert.IsTrue(model.TryBuildDraft(out CharacterDraft draft));
            Assert.AreEqual("Novato", draft.Name.ToString());
            Assert.AreEqual(3, draft.Slot);
            Assert.AreEqual((uint)job, draft.JobClass);
            Assert.AreEqual(AccountSex.SEX_FEMALE, draft.Sex);
            Assert.AreEqual(5, draft.HairStyle);
            Assert.AreEqual(7, draft.HairColor);
        }
    }
}
