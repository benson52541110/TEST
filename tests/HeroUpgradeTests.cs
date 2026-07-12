using System;
using System.Collections.Generic;
using System.Drawing;

namespace TT2Control
{
    internal static class HeroUpgradeTests
    {
        private static int Main()
        {
            try
            {
                FindsOrangeButtonInsideHeroList();
                FindsHighestOrangeButtonAcrossFullHeroList();
                SkipsGreyButtonBeforeFirstPurchasableOrangeButton();
                ClassifiesTopRecruitButtonsBeforeLowerUpgradeButtons();
                ProcessesEachActionableRowOnlyOnceUntilViewportChanges();
                IgnoresOrangeOutsideHeroList();
                RequiresStartedLiveAndUpgradeOption();
                DefaultsKeepHeroUpgradeDisabled();
                RequiresStuckStateBeforeEnteringHeroUpgrades();
                DetectsThreeSecondsOfStuckBattleProgress();
                DetectsStuckWhenCoinAndFullScreenAnimationContinue();
                LimitsBattleProgressScansToTwoSecondCadence();
                EnforcesOneSecondCooldown();
                RecognizesManualHeroPageFromSpecializationOrStatisticsTabs();
                RecognizesManualHeroPageAndSkipsHeroNavigation();
                OpensHeroPageWhenTheLowRateScreenshotHasNoHeroSignature();
                PurchasesMaximumOnlyOncePerHeroPageSession();
                RunsHeroWorkflowInVerifiedOrder();
                RunsRecruitPhaseBeforeUpgradePhaseWithOneBatchVerification();
                CapturesOnlyAfterTapCompletionActionReturns();
                AcceptsVerificationWhenTheScreenChanges();
                ReportsVerificationFailureWhenScreenAndTargetDoNotChange();
                RefreshesHeroPageAfterTenSecondSession();
                Console.WriteLine("Hero upgrade tests passed.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception.Message);
                return 1;
            }
        }

        private static void FindsOrangeButtonInsideHeroList()
        {
            using (Bitmap bitmap = new Bitmap(720, 1280))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Black);
                using (SolidBrush orange = new SolidBrush(Color.FromArgb(240, 125, 35)))
                {
                    graphics.FillRectangle(orange, 570, 980, 90, 32);
                }
                Point? target = HeroUpgradeDetector.FindTarget(bitmap);
                Assert(target.HasValue, "Expected an orange upgrade button to be found.");
                Assert(target.Value.X >= 570 && target.Value.X <= 660, "Target X should be inside the button.");
                Assert(target.Value.Y >= 980 && target.Value.Y <= 1012, "Target Y should be inside the button.");
            }
        }

        private static void IgnoresOrangeOutsideHeroList()
        {
            using (Bitmap bitmap = new Bitmap(720, 1280))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Black);
                using (SolidBrush orange = new SolidBrush(Color.FromArgb(240, 125, 35)))
                {
                    graphics.FillRectangle(orange, 300, 980, 90, 32);
                }
                Point? target = HeroUpgradeDetector.FindTarget(bitmap);
                Assert(!target.HasValue, "Orange pixels outside the hero-list region must be ignored.");
            }
        }

        private static void FindsHighestOrangeButtonAcrossFullHeroList()
        {
            using (Bitmap bitmap = new Bitmap(720, 1280))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush orange = new SolidBrush(Color.FromArgb(240, 125, 35)))
            {
                graphics.Clear(Color.Black);
                graphics.FillRectangle(orange, 570, 1080, 90, 32);
                graphics.FillRectangle(orange, 570, 280, 90, 32);

                Point? target = HeroUpgradeDetector.FindTarget(bitmap);
                Assert(target.HasValue, "Expected an orange upgrade button near the top of the hero list to be found.");
                Assert(target.Value.Y >= 280 && target.Value.Y <= 311, "The highest matching hero upgrade button must be selected.");
            }
        }

        private static void ClassifiesTopRecruitButtonsBeforeLowerUpgradeButtons()
        {
            using (Bitmap bitmap = new Bitmap(720, 1280))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush orange = new SolidBrush(Color.FromArgb(240, 125, 35)))
            {
                graphics.Clear(Color.Black);
                graphics.FillRectangle(orange, 570, 200, 90, 32);
                graphics.FillRectangle(orange, 570, 400, 90, 32);

                List<HeroActionTarget> targets = HeroUpgradeDetector.FindActionTargets(bitmap);
                Assert(targets.Count == 2, "Both orange hero-row buttons must be actionable.");
                Assert(targets[0].Kind == HeroActionKind.Recruit, "The upper recruit-button region must be handled as 招募.");
                Assert(targets[1].Kind == HeroActionKind.Upgrade, "The lower regular-button region must be handled as 等級提升.");
            }
        }

        private static void ProcessesEachActionableRowOnlyOnceUntilViewportChanges()
        {
            using (Bitmap firstViewport = CreateHeroScreen(true))
            using (Bitmap shiftedViewport = CreateHeroScreen(true))
            using (Graphics graphics = Graphics.FromImage(shiftedViewport))
            {
                graphics.FillRectangle(Brushes.White, 8, 170, 16, 16);
                HeroUpgradeSession session = new HeroUpgradeSession(TimeSpan.FromSeconds(10));
                session.EnterHeroPage(new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc));
                bool firstHasNewRows;
                bool repeatHasNewRows;
                bool shiftedHasNewRows;
                List<HeroActionTarget> first = session.SelectUnvisitedTargets(firstViewport, HeroUpgradeDetector.FindActionTargets(firstViewport), out firstHasNewRows);
                List<HeroActionTarget> repeat = session.SelectUnvisitedTargets(firstViewport, HeroUpgradeDetector.FindActionTargets(firstViewport), out repeatHasNewRows);
                List<HeroActionTarget> shifted = session.SelectUnvisitedTargets(shiftedViewport, HeroUpgradeDetector.FindActionTargets(shiftedViewport), out shiftedHasNewRows);

                Assert(firstHasNewRows && first.Count == 1, "The first viewport must expose its orange row once.");
                Assert(!repeatHasNewRows && repeat.Count == 0, "An unchanged viewport must not tap the same row again.");
                Assert(shiftedHasNewRows && shifted.Count == 1, "A genuine list shift must permit the newly visible row to be processed.");
            }
        }

        private static void SkipsGreyButtonBeforeFirstPurchasableOrangeButton()
        {
            using (Bitmap bitmap = new Bitmap(720, 1280))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush grey = new SolidBrush(Color.FromArgb(145, 145, 145)))
            using (SolidBrush orange = new SolidBrush(Color.FromArgb(240, 125, 35)))
            {
                graphics.Clear(Color.Black);
                graphics.FillRectangle(grey, 570, 260, 90, 32);
                graphics.FillRectangle(orange, 570, 310, 90, 32);

                Point? target = HeroUpgradeDetector.FindTarget(bitmap);
                Assert(target.HasValue, "Expected a purchasable orange button after a grey button to be found.");
                Assert(target.Value.Y >= 310 && target.Value.Y <= 341, "Grey non-purchasable buttons must be skipped in favor of the first orange button.");
            }
        }

        private static void RequiresStartedLiveAndUpgradeOption()
        {
            Assert(!HeroUpgradeGuard.CanRun(false, true, true), "Start must be required.");
            Assert(!HeroUpgradeGuard.CanRun(true, false, true), "Live must be required.");
            Assert(!HeroUpgradeGuard.CanRun(true, true, false), "The hero upgrade option must be required.");
            Assert(HeroUpgradeGuard.CanRun(true, true, true), "All three conditions should enable hero upgrades.");
        }

        private static void RequiresStuckStateBeforeEnteringHeroUpgrades()
        {
            Assert(!HeroUpgradeGuard.CanRun(true, true, true, false), "Hero upgrades must not enter the hero page until battle progress is stuck.");
            Assert(HeroUpgradeGuard.CanRun(true, true, true, true), "Hero upgrades may enter the hero page only when Start, Live, the option, and stuck state are all true.");
        }

        private static void DefaultsKeepHeroUpgradeDisabled()
        {
            using (ControlPanel panel = new ControlPanel())
            {
                System.Windows.Forms.CheckBox heroUpgrade = (System.Windows.Forms.CheckBox)panel.Controls["HeroUpgradeCheckBox"];
                Assert(!heroUpgrade.Checked, "英雄升級預設必須關閉。");
            }
        }

        private static void DetectsThreeSecondsOfStuckBattleProgress()
        {
            DateTime now = new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc);
            HeroUpgradeStuckTracker tracker = new HeroUpgradeStuckTracker(TimeSpan.FromSeconds(3));
            Assert(!tracker.Observe(true, false, now), "The first unchanged battle observation must not immediately be treated as stuck.");
            Assert(!tracker.Observe(true, false, now.AddSeconds(2)), "Less than three seconds without a stage change must not enter heroes.");
            Assert(tracker.Observe(true, false, now.AddSeconds(3)), "Three seconds without a stage change must permit hero upgrades.");
            Assert(!tracker.Observe(false, false, now.AddSeconds(4)), "Leaving battle mode must clear the stuck state.");
        }

        private static void DetectsStuckWhenCoinAndFullScreenAnimationContinue()
        {
            DateTime now = new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc);
            HeroUpgradeStuckTracker tracker = new HeroUpgradeStuckTracker(TimeSpan.FromSeconds(3));
            using (Bitmap firstFrame = new Bitmap(720, 1280))
            using (Bitmap secondFrame = new Bitmap(720, 1280))
            using (Bitmap thirdFrame = new Bitmap(720, 1280))
            using (Graphics firstGraphics = Graphics.FromImage(firstFrame))
            using (Graphics secondGraphics = Graphics.FromImage(secondFrame))
            using (Graphics thirdGraphics = Graphics.FromImage(thirdFrame))
            {
                firstGraphics.Clear(Color.Black);
                secondGraphics.Clear(Color.Black);
                thirdGraphics.Clear(Color.Black);
                secondGraphics.FillRectangle(Brushes.Gold, 600, 50, 2, 2);
                secondGraphics.FillRectangle(Brushes.White, 10, 1000, 2, 2);
                thirdGraphics.FillRectangle(Brushes.Orange, 600, 50, 2, 2);
                thirdGraphics.FillRectangle(Brushes.LightBlue, 10, 1000, 2, 2);

                bool firstStageChanged = HeroUpgradeProgressDetector.HasStageChanged(firstFrame, secondFrame);
                bool secondStageChanged = HeroUpgradeProgressDetector.HasStageChanged(secondFrame, thirdFrame);
                Assert(!firstStageChanged && !secondStageChanged, "Coin and lower-screen animation must stay outside the upper stage region.");
                Assert(!tracker.Observe(true, firstStageChanged, now), "The first unchanged stage observation must not immediately be treated as stuck.");
                Assert(!tracker.Observe(true, secondStageChanged, now.AddSeconds(2)), "Coin and full-screen animation must not reset the stage-progress timer before three seconds.");
                Assert(tracker.Observe(true, secondStageChanged, now.AddSeconds(3)), "An unchanged stage for three seconds must trigger hero upgrades even while coin and full-screen animation change.");
            }
        }

        private static void EnforcesOneSecondCooldown()
        {
            DateTime now = new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc);
            Assert(!HeroUpgradeCooldown.CanClick(now.AddMilliseconds(-999), now), "A second click before one second must be blocked.");
            Assert(HeroUpgradeCooldown.CanClick(now.AddSeconds(-1), now), "A click at one second should be allowed.");
        }

        private static void LimitsBattleProgressScansToTwoSecondCadence()
        {
            DateTime now = new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc);
            Assert(HeroUpgradeScanCadence.IsDue(DateTime.MinValue, now), "The first battle progress scan must be allowed.");
            Assert(!HeroUpgradeScanCadence.IsDue(now, now.AddMilliseconds(250)), "A 250ms UI timer tick must not start another hero battle screenshot.");
            Assert(!HeroUpgradeScanCadence.IsDue(now, now.AddSeconds(1)), "Hero battle screenshots must remain below the two-second cadence.");
            Assert(HeroUpgradeScanCadence.IsDue(now, now.AddSeconds(2)), "A battle progress scan must be allowed after two seconds.");
        }

        private static void RunsHeroWorkflowInVerifiedOrder()
        {
            using (Bitmap before = CreateHeroScreen(true))
            using (Bitmap after = CreateHeroScreen(false))
            {
                Queue<Bitmap> captures = new Queue<Bitmap>();
                captures.Enqueue((Bitmap)before.Clone());
                captures.Enqueue((Bitmap)after.Clone());
                List<Point> taps = new List<Point>();
                List<string> logs = new List<string>();
                bool targetFound;
                bool succeeded = HeroUpgradeWorkflow.TryRun(
                    true,
                    delegate { return captures.Dequeue(); },
                    delegate(Point point, int settleDelayMilliseconds) { taps.Add(point); },
                    delegate(string message) { logs.Add(message); },
                    out targetFound);

                Assert(succeeded, "The workflow must report success when the tapped upgrade target disappears.");
                Assert(targetFound, "The workflow must identify a purchasable orange target before tapping it.");
                Assert(taps.Count == 2, "The workflow must open the heroes tab and tap one upgrade target.");
                Assert(taps[0] == new Point(180, 1250), "The heroes tab must be tapped first.");
                Assert(taps[1].Y >= 400 && taps[1].Y <= 431, "The selected upgrade must be the highest visible target.");
                Assert(Contains(logs, "英雄招募／等級提升批次成功"), "Success must only be logged after verification.");
            }
        }

        private static void RunsRecruitPhaseBeforeUpgradePhaseWithOneBatchVerification()
        {
            using (Bitmap before = CreateRecruitAndUpgradeScreen())
            using (Bitmap after = new Bitmap(720, 1280))
            {
                Queue<Bitmap> captures = new Queue<Bitmap>();
                captures.Enqueue((Bitmap)before.Clone());
                captures.Enqueue((Bitmap)after.Clone());
                List<Point> taps = new List<Point>();
                List<string> logs = new List<string>();
                bool targetFound;
                bool heroPageDetected;

                bool succeeded = HeroUpgradeWorkflow.TryRun(
                    false,
                    false,
                    false,
                    delegate { return captures.Dequeue(); },
                    delegate(Point point, int settleDelayMilliseconds) { taps.Add(point); },
                    delegate(string message) { logs.Add(message); },
                    out targetFound,
                    out heroPageDetected);

                Assert(succeeded && targetFound, "One changed post-batch screen must verify the visible hero actions.");
                Assert(taps.Count == 2, "The workflow must tap each visible orange action once without a screenshot per row.");
                Assert(taps[0].Y < taps[1].Y, "招募 must be tapped before 等級提升 even when both are orange.");
                Assert(Contains(logs, "招募優先"), "The action log must identify the 招募 priority phase.");
                Assert(Contains(logs, "等級提升"), "The action log must identify the 等級提升 phase.");
            }
        }

        private static void OpensHeroPageWhenTheLowRateScreenshotHasNoHeroSignature()
        {
            Assert(HeroUpgradeNavigation.ShouldOpenHeroPage(HeroUpgradePageDetectionSource.None), "A low-rate battle screenshot without a hero-page signature must immediately open the heroes page.");
            Assert(!HeroUpgradeNavigation.ShouldOpenHeroPage(HeroUpgradePageDetectionSource.Specialization), "The 專精 signature must keep the current hero page open.");
            Assert(!HeroUpgradeNavigation.ShouldOpenHeroPage(HeroUpgradePageDetectionSource.Statistics), "The 統計數據 signature must keep the current hero page open.");
        }

        private static void PurchasesMaximumOnlyOncePerHeroPageSession()
        {
            HeroUpgradeSession session = new HeroUpgradeSession(TimeSpan.FromSeconds(3));
            session.EnterHeroPage();
            Assert(session.TryPurchaseMaximum(), "The first scan in a new hero-page session must purchase maximum.");
            Assert(!session.TryPurchaseMaximum(), "Later scans in the same hero-page session must not repeat purchase maximum.");

            session.ExitHeroPage();
            session.EnterHeroPage();
            Assert(session.TryPurchaseMaximum(), "A newly opened hero-page session must purchase maximum again.");
        }

        private static void RecognizesManualHeroPageAndSkipsHeroNavigation()
        {
            using (Bitmap before = CreateManualHeroPageScreen(true))
            using (Bitmap after = CreateManualHeroPageScreen(false))
            {
                Assert(HeroUpgradePageDetector.IsActive(before), "The purchase-maximum control plus hero-list cue must recognize a manually opened hero page.");

                HeroUpgradeSession session = new HeroUpgradeSession(TimeSpan.FromSeconds(3));
                session.EnterHeroPage();
                Assert(session.IsHeroPageActive, "Recognizing a manually opened hero page must activate the hero session.");

                Queue<Bitmap> captures = new Queue<Bitmap>();
                captures.Enqueue((Bitmap)before.Clone());
                captures.Enqueue((Bitmap)after.Clone());
                List<Point> taps = new List<Point>();
                bool targetFound;
                bool succeeded = HeroUpgradeWorkflow.TryRun(
                    false,
                    delegate { return captures.Dequeue(); },
                    delegate(Point point, int settleDelayMilliseconds) { taps.Add(point); },
                    delegate(string message) { },
                    out targetFound);

                Assert(succeeded && targetFound, "A manually opened hero page must scan and upgrade immediately.");
                Assert(taps.Count == 1, "A manually opened hero page must tap the visible hero action directly.");
                Assert(taps[0].Y >= 400 && taps[0].Y <= 431, "The manually opened hero page must tap the visible upgrade target.");
            }
        }

        private static void RecognizesManualHeroPageFromSpecializationOrStatisticsTabs()
        {
            using (Bitmap specializationTab = CreateHeroTabSignatureScreen(true))
            using (Bitmap statisticsTab = CreateHeroTabSignatureScreen(false))
            {
                Assert(HeroUpgradePageDetector.DetectSource(specializationTab) == HeroUpgradePageDetectionSource.Specialization, "The stable 專精 tab region must independently identify a manually opened hero page.");
                Assert(HeroUpgradePageDetector.DetectSource(statisticsTab) == HeroUpgradePageDetectionSource.Statistics, "The stable 統計數據 tab region must independently identify a manually opened hero page.");
                Assert(HeroUpgradePageDetector.IsActive(specializationTab), "The 專精 tab must bypass the battle stuck gate without purchase-maximum or list cues.");
                Assert(HeroUpgradePageDetector.IsActive(statisticsTab), "The 統計數據 tab must bypass the battle stuck gate without purchase-maximum or list cues.");
            }
        }

        private static void ReportsVerificationFailureWhenScreenAndTargetDoNotChange()
        {
            using (Bitmap unchanged = CreateHeroScreen(true))
            {
                Queue<Bitmap> captures = new Queue<Bitmap>();
                captures.Enqueue((Bitmap)unchanged.Clone());
                captures.Enqueue((Bitmap)unchanged.Clone());
                List<Point> taps = new List<Point>();
                List<string> logs = new List<string>();

                bool targetFound;
                bool succeeded = HeroUpgradeWorkflow.TryRun(
                    true,
                    delegate { return captures.Dequeue(); },
                    delegate(Point point, int settleDelayMilliseconds) { taps.Add(point); },
                    delegate(string message) { logs.Add(message); },
                    out targetFound);

                Assert(!succeeded, "The workflow must reject an unchanged screen with the same upgrade target still present.");
                Assert(targetFound, "A retained orange target is still a detected purchase attempt, not a no-target result.");
                Assert(taps.Count == 2, "Verification failure must happen after the requested upgrade tap.");
                Assert(Contains(logs, "英雄招募／等級提升批次驗證失敗"), "Verification failure must be logged in Chinese.");
                Assert(!Contains(logs, "英雄招募／等級提升批次成功"), "Success must not be logged before verification succeeds.");
            }
        }

        private static void CapturesOnlyAfterTapCompletionActionReturns()
        {
            using (Bitmap before = CreateHeroScreen(true))
            using (Bitmap after = CreateHeroScreen(false))
            {
                Queue<Bitmap> captures = new Queue<Bitmap>();
                captures.Enqueue((Bitmap)before.Clone());
                captures.Enqueue((Bitmap)after.Clone());
                List<string> events = new List<string>();
                int captureCount = 0;
                bool targetFound;

                bool succeeded = HeroUpgradeWorkflow.TryRun(
                    true,
                    delegate
                    {
                        events.Add("capture-" + captureCount);
                        captureCount++;
                        return captures.Dequeue();
                    },
                    delegate(Point point, int settleDelayMilliseconds)
                    {
                        events.Add("tap-completed-" + point.X + "-" + point.Y + "-" + settleDelayMilliseconds);
                    },
                    delegate(string message) { },
                    out targetFound);

                Assert(succeeded && targetFound, "The completion-aware workflow must still complete a verified upgrade.");
                Assert(IndexOf(events, "tap-completed-180-1250-500") < IndexOf(events, "capture-0"), "The hero-tab tap completion must return before the first capture.");
                Assert(IndexOf(events, "tap-completed-615-416-125") < IndexOf(events, "capture-1"), "The batch action tap must settle for 125ms after ADB completion before verification capture.");
            }
        }

        private static void AcceptsVerificationWhenTheScreenChanges()
        {
            using (Bitmap before = CreateHeroScreen(true))
            using (Bitmap after = CreateHeroScreen(true))
            using (Graphics graphics = Graphics.FromImage(after))
            {
                graphics.FillRectangle(Brushes.White, 10, 10, 1, 1);
                Queue<Bitmap> captures = new Queue<Bitmap>();
                captures.Enqueue((Bitmap)before.Clone());
                captures.Enqueue((Bitmap)after.Clone());
                List<string> logs = new List<string>();

                bool targetFound;
                bool succeeded = HeroUpgradeWorkflow.TryRun(
                    true,
                    delegate { return captures.Dequeue(); },
                    delegate(Point point, int settleDelayMilliseconds) { },
                    delegate(string message) { logs.Add(message); },
                    out targetFound);

                Assert(succeeded, "A changed post-tap screen must verify the upgrade even when another orange target remains.");
                Assert(targetFound, "A changed screen still requires an initial purchasable target.");
                Assert(Contains(logs, "英雄招募／等級提升批次成功"), "Screen-change verification must log success.");
            }
        }

        private static void RefreshesHeroPageAfterTenSecondSession()
        {
            DateTime now = new DateTime(2026, 7, 11, 12, 0, 0, DateTimeKind.Utc);
            HeroUpgradeSession session = new HeroUpgradeSession(TimeSpan.FromSeconds(10));
            session.EnterHeroPage(now);
            Assert(session.IsHeroPageActive, "The test session must begin on the hero page.");
            Assert(session.RecordPageScan(false, now.AddSeconds(3)) == HeroUpgradeSessionAction.ScrollHeroList, "A no-target page before the deadline must scroll rather than return to battle.");
            Assert(session.RecordPageScan(true, now.AddSeconds(9)) == HeroUpgradeSessionAction.ScrollHeroList, "A target found before ten seconds must keep the session active.");
            Assert(session.RecordPageScan(true, now.AddSeconds(10)) == HeroUpgradeSessionAction.RefreshHeroPage, "Ten seconds must close and reopen the hero page.");
            Assert(!session.IsHeroPageActive, "Refreshing at the session deadline must clear the old hero-page state.");
        }

        private static Bitmap CreateHeroScreen(bool includeTarget)
        {
            Bitmap bitmap = new Bitmap(720, 1280);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Black);
                if (includeTarget)
                {
                    using (SolidBrush orange = new SolidBrush(Color.FromArgb(240, 125, 35)))
                    {
                        graphics.FillRectangle(orange, 570, 400, 90, 32);
                    }
                }
            }

            return bitmap;
        }

        private static Bitmap CreateRecruitAndUpgradeScreen()
        {
            Bitmap bitmap = new Bitmap(720, 1280);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush orange = new SolidBrush(Color.FromArgb(240, 125, 35)))
            {
                graphics.Clear(Color.Black);
                graphics.FillRectangle(orange, 570, 200, 90, 32);
                graphics.FillRectangle(orange, 570, 400, 90, 32);
            }

            return bitmap;
        }

        private static Bitmap CreateManualHeroPageScreen(bool includeTarget)
        {
            Bitmap bitmap = CreateHeroScreen(includeTarget);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush purchaseMaximum = new SolidBrush(Color.FromArgb(100, 130, 130)))
            using (SolidBrush heroRow = new SolidBrush(Color.FromArgb(75, 75, 75)))
            {
                graphics.FillRectangle(purchaseMaximum, 540, 110, 120, 28);
                graphics.FillRectangle(heroRow, 40, 340, 400, 48);
            }

            return bitmap;
        }

        private static Bitmap CreateHeroTabSignatureScreen(bool specialization)
        {
            Bitmap bitmap = new Bitmap(720, 1280);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Black);
                if (specialization)
                {
                    using (SolidBrush cyan = new SolidBrush(Color.FromArgb(80, 190, 220)))
                    {
                        graphics.FillRectangle(cyan, 35, 890, 42, 28);
                    }
                }
                else
                {
                    using (SolidBrush gold = new SolidBrush(Color.FromArgb(230, 195, 40)))
                    {
                        graphics.FillRectangle(gold, 160, 890, 42, 28);
                    }
                }
            }

            return bitmap;
        }

        private static bool Contains(List<string> messages, string text)
        {
            foreach (string message in messages)
            {
                if (message.IndexOf(text, StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static int IndexOf(List<string> events, string expected)
        {
            for (int index = 0; index < events.Count; index++)
            {
                if (events[index] == expected)
                {
                    return index;
                }
            }

            return -1;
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
