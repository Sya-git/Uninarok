using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-6 (e), plan 4.6 and 6: after warm-up a play creates no source.
    public sealed class SoundPoolTests
    {
        [Test, Ignore("pending T5.4")]
        public void ThousandPlaysInTurn_AfterWarmUp_InstantiateNothing_FR6()
        {
            using (var kit = new SoundCentreKit())
            {
                var centre = kit.Start();
                var cue = kit.Cue("c");
                kit.Preload(cue);
                kit.Frame();
                int warm = kit.AllSources();
                Assert.AreEqual(kit.Settings.Warm3D + kit.Settings.WarmUi, warm);

                for (int i = 0; i < 1000; i++)
                {
                    if ((i & 1) == 0) centre.PlayAt(cue, new Vector3(1f, 0f, 1f));
                    else centre.PlayUi(cue);
                    kit.Frame();
                    kit.Frame(1.0);   // the one-shot ends and its source returns to the pool
                }

                Assert.AreEqual(warm, kit.AllSources());
            }
        }
    }
}
