using System;
using System.Drawing;

namespace TT2Control
{
    internal static class BossIntegrationTests
    {
        private static int Main()
        {
            try
            {
                DefaultsKeepBossAndSkillActionsGated();
                FindsBossButtonOnlyInUpperRightRegion();
                FindsHeavenlyStrikeOnlyInSkillRegion();
                EnforcesHeavenlyStrikeCooldown();
                MeasuresHeavenlyStrikeCooldownFromDispatchCompletion();
                RecoversForSixtySecondsAfterFailure();
                StopsBossChallengesAfterThreeConsecutiveFailures();
                Console.WriteLine("Boss integration tests passed.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception.Message);
                return 1;
            }
        }

        private static void DefaultsKeepBossAndSkillActionsGated()
        {
            using (ControlPanel panel = new ControlPanel())
            {
                Assert(!((System.Windows.Forms.CheckBox)panel.Controls["BossChallengeCheckBox"]).Checked, "Boss challenge must be unchecked by default.");
                Assert(!((System.Windows.Forms.CheckBox)panel.Controls["HeavenlyStrikeCheckBox"]).Checked, "Heavenly Strike must be unchecked by default.");
            }

            Assert(!BossFeatureGuard.CanRun(false, false, false), "Boss actions must be disabled until Start, Live, and boss challenge are enabled.");
            Assert(!HeavenlyStrikeGuard.CanRun(false, false, false, BossCycleState.Boss), "Heavenly Strike must be disabled until Start, Live, its option, and a boss battle are active.");
        }

        private static void FindsBossButtonOnlyInUpperRightRegion()
        {
            using (Bitmap bitmap = new Bitmap(720, 1280))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush orange = new SolidBrush(Color.FromArgb(240, 125, 35)))
            {
                graphics.Clear(Color.Black);
                graphics.FillRectangle(orange, 550, 150, 100, 28);
                Point? target = BossChallengeDetector.FindTarget(bitmap);
                Assert(target.HasValue, "Expected an upper-right boss button to be recognized.");
                Assert(target.Value.X >= 550 && target.Value.X <= 650, "Boss target must remain inside the recognized button.");
                Assert(target.Value.Y >= 150 && target.Value.Y <= 177, "Boss target must remain inside the upper-right region.");

                graphics.FillRectangle(Brushes.Black, 550, 150, 100, 28);
                graphics.FillRectangle(orange, 300, 150, 100, 28);
                Assert(!BossChallengeDetector.FindTarget(bitmap).HasValue, "Orange pixels outside the upper-right boss region must be ignored.");
            }
        }

        private static void FindsHeavenlyStrikeOnlyInSkillRegion()
        {
            using (Bitmap bitmap = new Bitmap(720, 1280))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush cyan = new SolidBrush(Color.FromArgb(55, 220, 245)))
            {
                graphics.Clear(Color.Black);
                graphics.FillRectangle(cyan, 90, 1000, 64, 28);
                Assert(HeavenlyStrikeDetector.FindTarget(bitmap).HasValue, "Expected a Heavenly Strike-ready button in the skill region.");

                graphics.FillRectangle(Brushes.Black, 90, 1000, 64, 28);
                graphics.FillRectangle(cyan, 90, 700, 64, 28);
                Assert(!HeavenlyStrikeDetector.FindTarget(bitmap).HasValue, "Ready-color pixels outside the skill region must be ignored.");
            }
        }

        private static void EnforcesHeavenlyStrikeCooldown()
        {
            DateTime now = new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc);
            Assert(!HeavenlyStrikeCooldown.CanCast(now.AddSeconds(-9), now), "Heavenly Strike must wait ten seconds between casts.");
            Assert(HeavenlyStrikeCooldown.CanCast(now.AddSeconds(-10), now), "Heavenly Strike may cast at the ten-second boundary.");
        }

        private static void MeasuresHeavenlyStrikeCooldownFromDispatchCompletion()
        {
            DateTime scanStarted = new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc);
            HeavenlyStrikeCastTracker tracker = new HeavenlyStrikeCastTracker();
            tracker.RecordDispatchCompleted(scanStarted.AddSeconds(4));
            Assert(!tracker.CanCast(scanStarted.AddSeconds(13)), "A slow scan must not shorten the ten-second interval after the actual tap dispatch.");
            Assert(tracker.CanCast(scanStarted.AddSeconds(14)), "The next cast may start ten seconds after dispatch completion.");
        }

        private static void RecoversForSixtySecondsAfterFailure()
        {
            DateTime now = new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc);
            BossCycle cycle = new BossCycle(TimeSpan.FromSeconds(60), 3);
            Assert(cycle.CanChallenge(now), "A new cycle should permit one challenge.");
            cycle.MarkChallengeStarted();
            cycle.MarkBossFailed(now);
            Assert(cycle.State == BossCycleState.Recover, "A failed boss should enter recovery.");
            Assert(!cycle.CanChallenge(now.AddSeconds(59)), "Boss challenge must remain disabled inside the 60-second recovery period.");
            Assert(cycle.CanChallenge(now.AddSeconds(60)), "Boss challenge should resume exactly after the recovery boundary.");
        }

        private static void StopsBossChallengesAfterThreeConsecutiveFailures()
        {
            DateTime now = new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc);
            BossCycle cycle = new BossCycle(TimeSpan.Zero, 3);
            for (int failure = 0; failure < 3; failure++)
            {
                Assert(cycle.CanChallenge(now.AddSeconds(failure)), "A zero-length recovery should allow the next test challenge.");
                cycle.MarkChallengeStarted();
                cycle.MarkBossFailed(now.AddSeconds(failure));
            }

            Assert(cycle.State == BossCycleState.Stopped, "The third consecutive boss failure must stop further challenges.");
            Assert(!cycle.CanChallenge(now.AddMinutes(5)), "Stopped boss challenges must not restart automatically.");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
