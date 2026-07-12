using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TT2Control
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ControlPanel());
        }
    }

    internal sealed class ControlPanel : Form
    {
        private const string DefaultAdbPath = @"C:\LDPlayer\LDPlayer14\adb.exe";
        private const string DefaultSerial = "emulator-5554";

        private readonly TextBox adbPathTextBox;
        private readonly TextBox serialTextBox;
        private readonly CheckBox liveCheckBox;
        private readonly CheckBox battleTapCheckBox;
        private readonly CheckBox heroUpgradeCheckBox;
        private readonly CheckBox bossChallengeCheckBox;
        private readonly CheckBox heavenlyStrikeCheckBox;
        private readonly TextBox statusTextBox;
        private readonly Timer actionTimer;
        private bool started;
        private bool battleTapInFlight;
        private bool heroUpgradeInFlight;
        private bool heroBattleScanInFlight;
        private bool bossScanInFlight;
        private DateTime lastHeroUpgradeClickUtc = DateTime.MinValue;
        private DateTime lastHeroBattleScanUtc = DateTime.MinValue;
        private readonly HeroUpgradeStuckTracker heroUpgradeStuckTracker = new HeroUpgradeStuckTracker(TimeSpan.FromSeconds(3));
        private readonly HeroUpgradeSession heroUpgradeSession = new HeroUpgradeSession(TimeSpan.FromSeconds(10));
        private Bitmap lastBattleProgressScreenshot;
        private readonly HeavenlyStrikeCastTracker heavenlyStrikeCastTracker = new HeavenlyStrikeCastTracker();
        private readonly BossCycle bossCycle = new BossCycle(TimeSpan.FromSeconds(60), 3);

        internal ControlPanel()
        {
            Text = "Tap Titans 2 控制器";
            ClientSize = new Size(540, 535);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            Label title = NewLabel("Tap Titans 2 控制器", 18, 16);
            title.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            Controls.Add(title);

            Controls.Add(NewLabel("ADB 路徑", 20, 61));
            adbPathTextBox = NewTextBox(DefaultAdbPath, 104, 57, 410);
            adbPathTextBox.Name = "AdbPathTextBox";
            Controls.Add(adbPathTextBox);

            Controls.Add(NewLabel("裝置序號", 20, 92));
            serialTextBox = NewTextBox(DefaultSerial, 104, 88, 410);
            serialTextBox.Name = "SerialTextBox";
            Controls.Add(serialTextBox);

            Controls.Add(NewLabel("裝置動作需要按下開始並勾選對應功能。", 20, 124));
            liveCheckBox = new CheckBox();
            liveCheckBox.Checked = true;
            liveCheckBox.Visible = false;
            battleTapCheckBox = NewCheckBox("普通戰鬥連點", "BattleTapCheckBox", 25, 149);
            heroUpgradeCheckBox = NewCheckBox("英雄升級", "HeroUpgradeCheckBox", 25, 180);
            bossChallengeCheckBox = NewCheckBox("頭目挑戰", "BossChallengeCheckBox", 150, 180);
            heavenlyStrikeCheckBox = NewCheckBox("天堂聖擊", "HeavenlyStrikeCheckBox", 275, 180);
            CheckBox autoLoot = NewCheckBox("自動拾取（未實作）", "AutoLootCheckBox", 25, 211);
            CheckBox skillTiming = NewCheckBox("技能計時（未實作）", "SkillTimingCheckBox", 175, 211);
            CheckBox prestige = NewCheckBox("轉生（未實作）", "PrestigeCheckBox", 340, 211);
            Controls.Add(battleTapCheckBox);
            Controls.Add(heroUpgradeCheckBox);
            Controls.Add(bossChallengeCheckBox);
            Controls.Add(heavenlyStrikeCheckBox);
            Controls.Add(autoLoot);
            Controls.Add(skillTiming);
            Controls.Add(prestige);

            Button startButton = NewButton("開始", "StartButton", 25, 252);
            Button stopButton = NewButton("停止", "StopButton", 125, 252);
            Button connectButton = NewButton("連線", "ConnectButton", 225, 252);
            Button screenshotButton = NewButton("截圖", "ScreenshotButton", 325, 252);
            Button logButton = NewButton("日誌", "LogButton", 435, 252);
            Controls.Add(startButton);
            Controls.Add(stopButton);
            Controls.Add(connectButton);
            Controls.Add(screenshotButton);
            Controls.Add(logButton);

            Controls.Add(NewLabel("活動日誌", 20, 303));
            statusTextBox = new TextBox();
            statusTextBox.Name = "StatusTextBox";
            statusTextBox.Location = new Point(25, 325);
            statusTextBox.Size = new Size(489, 180);
            statusTextBox.Multiline = true;
            statusTextBox.ReadOnly = true;
            statusTextBox.ScrollBars = ScrollBars.Vertical;
            Controls.Add(statusTextBox);

            actionTimer = new Timer();
            actionTimer.Interval = 250;
            actionTimer.Tick += ActionTimerTick;

            AttachStatusHandler(battleTapCheckBox);
            AttachStatusHandler(heroUpgradeCheckBox);
            AttachStatusHandler(bossChallengeCheckBox);
            AttachStatusHandler(heavenlyStrikeCheckBox);
            AttachStatusHandler(autoLoot);
            AttachStatusHandler(skillTiming);
            AttachStatusHandler(prestige);
            startButton.Click += StartButtonClick;
            stopButton.Click += StopButtonClick;
            connectButton.Click += ConnectButtonClick;
            screenshotButton.Click += ScreenshotButtonClick;
            logButton.Click += LogButtonClick;
            FormClosing += ControlPanelFormClosing;

            WriteStatus("已就緒。請按開始並勾選要執行的功能。");
        }

        private static Label NewLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Location = new Point(x, y);
            return label;
        }

        private static TextBox NewTextBox(string text, int x, int y, int width)
        {
            TextBox textBox = new TextBox();
            textBox.Text = text;
            textBox.Location = new Point(x, y);
            textBox.Size = new Size(width, 23);
            return textBox;
        }

        private static CheckBox NewCheckBox(string text, string name, int x, int y)
        {
            CheckBox checkBox = new CheckBox();
            checkBox.Name = name;
            checkBox.Text = text;
            checkBox.Checked = false;
            checkBox.AutoSize = true;
            checkBox.Location = new Point(x, y);
            return checkBox;
        }

        private static Button NewButton(string text, string name, int x, int y)
        {
            Button button = new Button();
            button.Name = name;
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(text == "Screenshot" ? 100 : 90, 30);
            return button;
        }

        private void AttachStatusHandler(CheckBox checkBox)
        {
            checkBox.CheckedChanged += delegate(object sender, EventArgs args)
            {
                WriteStatus(checkBox.Text + (checkBox.Checked ? " 已啟用。" : " 已關閉。"));
            };
        }

        private void StartButtonClick(object sender, EventArgs args)
        {
            started = true;
            actionTimer.Start();
            WriteStatus("控制器已開始。已勾選的功能會開始執行。");
        }

        private void StopButtonClick(object sender, EventArgs args)
        {
            StopController("控制器已停止。不會再開始新的裝置動作。");
        }

        private void ConnectButtonClick(object sender, EventArgs args)
        {
            string adbPath;
            string serial;
            if (TryGetDeviceSettings(out adbPath, out serial))
            {
                WriteStatus("已設定裝置：" + serial + "。");
            }
        }

        private void ScreenshotButtonClick(object sender, EventArgs args)
        {
            WriteStatus("截圖按鈕僅顯示狀態；英雄、頭目與技能只會在開始與對應開關開啟後擷取畫面。");
        }

        private void LogButtonClick(object sender, EventArgs args)
        {
            WriteStatus("英雄升級固定使用 720x1280 ADB 裝置座標：英雄頁 (180,1250)、購買最大 (600,115)、橙色按鈕欄 x=500..710、y=250..1220；桌面視窗移動或縮放不影響操作。");
        }

        private void ActionTimerTick(object sender, EventArgs args)
        {
            if (!started)
            {
                return;
            }

            if (BossFeatureGuard.CanRun(started, liveCheckBox.Checked, bossChallengeCheckBox.Checked)
                && !bossScanInFlight)
            {
                TryBossCycle();
            }

            DateTime now = DateTime.UtcNow;
            if (HeroUpgradeGuard.CanRun(started, liveCheckBox.Checked, heroUpgradeCheckBox.Checked)
                && heroUpgradeSession.IsHeroPageActive
                && heroUpgradeSession.IsExpired(now)
                && !heroUpgradeInFlight
                && !heroBattleScanInFlight)
            {
                QueueHeroPageRefresh();
            }
            else if (HeroUpgradeGuard.CanRun(started, liveCheckBox.Checked, heroUpgradeCheckBox.Checked)
                && !heroUpgradeInFlight
                && !heroBattleScanInFlight
                && HeroUpgradeCooldown.CanClick(lastHeroUpgradeClickUtc, now)
                && HeroUpgradeScanCadence.IsDue(lastHeroBattleScanUtc, now))
            {
                lastHeroBattleScanUtc = now;
                QueueHeroBattleProgressScan();
            }

            if (started && liveCheckBox.Checked && battleTapCheckBox.Checked && !battleTapInFlight)
            {
                TryBattleTap();
            }
        }

        private void TryBattleTap()
        {
            string adbPath;
            string serial;
            if (!TryGetDeviceSettings(out adbPath, out serial))
            {
                return;
            }

            try
            {
                ProcessStartInfo startInfo = CreateAdbStartInfo(adbPath, serial, "shell input tap 360 640");
                Process tapProcess = new Process();
                tapProcess.StartInfo = startInfo;
                tapProcess.EnableRaisingEvents = true;
                tapProcess.Exited += BattleTapProcessExited;
                battleTapInFlight = true;
                tapProcess.Start();
                WriteStatus("Battle tap at 360,640.");
            }
            catch (Exception exception)
            {
                battleTapInFlight = false;
                StopController("ADB battle tap failed: " + exception.Message);
            }
        }

        private void BattleTapProcessExited(object sender, EventArgs args)
        {
            Process process = sender as Process;
            if (process != null)
            {
                process.Dispose();
            }

            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke((MethodInvoker)delegate { battleTapInFlight = false; });
            }
        }

        private void TryBossCycle()
        {
            DateTime now = DateTime.UtcNow;
            if (bossCycle.TryFinishRecovery(now))
            {
                WriteStatus("頭目恢復期結束；可以再次偵測頭目挑戰。");
            }

            if (bossCycle.State == BossCycleState.Stopped)
            {
                return;
            }

            if (bossCycle.State == BossCycleState.Recover)
            {
                return;
            }

            string adbPath;
            string serial;
            if (!TryGetDeviceSettings(out adbPath, out serial))
            {
                return;
            }

            bossScanInFlight = true;
            string screenshotPath = Path.Combine(Path.GetTempPath(), "TT2Control-boss-" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                CaptureScreenshot(adbPath, serial, screenshotPath);
                using (Bitmap screenshot = new Bitmap(screenshotPath))
                {
                    if (bossCycle.State == BossCycleState.Normal)
                    {
                        Point? bossTarget = BossChallengeDetector.FindTarget(screenshot);
                        if (bossTarget.HasValue && bossCycle.CanChallenge(now))
                        {
                            StartAdbTap(adbPath, serial, bossTarget.Value);
                            bossCycle.MarkChallengeStarted();
                            WriteStatus("已點擊頭目挑戰：" + bossTarget.Value.X + "," + bossTarget.Value.Y + "。");
                        }

                        return;
                    }

                    if (bossCycle.State != BossCycleState.Boss)
                    {
                        return;
                    }

                    if (BossOutcomeDetector.IsFailure(screenshot))
                    {
                        bossCycle.MarkBossFailed(now);
                        if (bossCycle.State == BossCycleState.Stopped)
                        {
                            string savedScreenshot;
                            try
                            {
                                savedScreenshot = SaveLastBossScreenshot(screenshotPath);
                            }
                            catch (Exception exception)
                            {
                                savedScreenshot = "未能儲存最後截圖（" + exception.Message + "）";
                            }

                            WriteStatus("頭目連續失敗三次；已停止頭目挑戰。最後截圖：" + savedScreenshot);
                        }
                        else
                        {
                            WriteStatus("頭目挑戰失敗；60 秒恢復期間仍可普通戰鬥與英雄升級。");
                        }

                        return;
                    }

                    if (BossOutcomeDetector.IsVictory(screenshot))
                    {
                        bossCycle.MarkBossDefeated();
                        WriteStatus("頭目已擊敗；等待下一次右上角頭目挑戰按鈕。");
                        return;
                    }

                    if (HeavenlyStrikeGuard.CanRun(started, liveCheckBox.Checked, heavenlyStrikeCheckBox.Checked, bossCycle.State))
                    {
                        Point? strikeTarget = HeavenlyStrikeDetector.FindTarget(screenshot);
                        DateTime dispatchStartUtc = DateTime.UtcNow;
                        if (strikeTarget.HasValue && heavenlyStrikeCastTracker.CanCast(dispatchStartUtc))
                        {
                            StartAdbTap(adbPath, serial, strikeTarget.Value);
                            heavenlyStrikeCastTracker.RecordDispatchCompleted(DateTime.UtcNow);
                            WriteStatus("已施放天堂聖擊：" + strikeTarget.Value.X + "," + strikeTarget.Value.Y + "。");
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                StopController("頭目流程 ADB 或截圖失敗：" + exception.Message);
            }
            finally
            {
                bossScanInFlight = false;
                try
                {
                    if (File.Exists(screenshotPath))
                    {
                        File.Delete(screenshotPath);
                    }
                }
                catch (IOException)
                {
                    WriteStatus("暫存頭目截圖無法移除。");
                }
            }
        }

        private static string SaveLastBossScreenshot(string screenshotPath)
        {
            string savedPath = Path.Combine(Path.GetTempPath(), "TT2Control-last-boss.png");
            File.Copy(screenshotPath, savedPath, true);
            return savedPath;
        }

        private void TryHeroUpgrade(bool enterHeroPage)
        {
            string adbPath;
            string serial;
            if (!TryGetDeviceSettings(out adbPath, out serial))
            {
                return;
            }

            heroUpgradeInFlight = true;
            if (enterHeroPage)
            {
                heroUpgradeSession.EnterHeroPage(DateTime.UtcNow);
                WriteStatus("未偵測到英雄頁簽名；將以 720x1280 ADB 裝置座標進入英雄頁 (180,1250)。");
            }

            StartHeroUpgradeWorkflow(adbPath, serial, enterHeroPage, false);
        }

        private void QueueHeroBattleProgressScan()
        {
            string adbPath;
            string serial;
            if (!TryGetDeviceSettings(out adbPath, out serial))
            {
                return;
            }

            heroBattleScanInFlight = true;
            string battleScreenshotPath = Path.Combine(Path.GetTempPath(), "TT2Control-hero-battle-" + Guid.NewGuid().ToString("N") + ".png");
            Task.Factory.StartNew(delegate
            {
                try
                {
                    return CaptureDetachedScreenshot(adbPath, serial, battleScreenshotPath);
                }
                finally
                {
                    DeleteTemporaryScreenshotFile(battleScreenshotPath);
                }
            }).ContinueWith(delegate(Task<Bitmap> task)
            {
                PostToUi(delegate
                {
                    heroBattleScanInFlight = false;
                    try
                    {
                        if (task.IsFaulted)
                        {
                            WriteStatus("英雄升級戰鬥截圖失敗：" + task.Exception.GetBaseException().Message);
                            return;
                        }

                        using (Bitmap battleScreenshot = task.Result)
                        {
                            HeroUpgradePageDetectionSource heroPageSource = HeroUpgradePageDetector.DetectSource(battleScreenshot);
                            if (!HeroUpgradeNavigation.ShouldOpenHeroPage(heroPageSource))
                            {
                                if (!heroUpgradeSession.IsHeroPageActive)
                                {
                                    heroUpgradeSession.EnterHeroPage(DateTime.UtcNow);
                                }

                                heroUpgradeStuckTracker.Reset();
                                ClearLastBattleProgressScreenshot();
                                WriteStatus("偵測到已手動開啟英雄頁（" + HeroUpgradePageDetector.GetSourceDescription(heroPageSource) + "）；略過戰鬥停滯判斷，立即掃描並升級英雄。");
                                TryHeroUpgrade(false);
                                return;
                            }

                            heroUpgradeStuckTracker.Reset();
                            ClearLastBattleProgressScreenshot();
                            WriteStatus("英雄升級已啟用；目前低頻截圖未偵測到專精或統計數據簽名，立即開啟英雄頁。");
                            TryHeroUpgrade(true);
                        }
                    }
                    catch (Exception exception)
                    {
                        WriteStatus("英雄升級戰鬥截圖處理失敗：" + exception.Message);
                    }
                });
            });
        }

        private void StartHeroUpgradeWorkflow(string adbPath, string serial, bool enteringHeroPage, bool purchaseMaximum)
        {
            string beforeScreenshotPath = Path.Combine(Path.GetTempPath(), "TT2Control-hero-before-" + Guid.NewGuid().ToString("N") + ".png");
            string afterScreenshotPath = Path.Combine(Path.GetTempPath(), "TT2Control-hero-after-" + Guid.NewGuid().ToString("N") + ".png");
            Task.Factory.StartNew(delegate
            {
                try
                {
                    int captureCount = 0;
                    bool targetFound;
                    bool heroPageDetected;
                    bool hasNewRows;
                    bool succeeded = HeroUpgradeWorkflow.TryRun(
                        enteringHeroPage,
                        enteringHeroPage,
                        purchaseMaximum,
                        heroUpgradeSession,
                        delegate
                        {
                            string path = captureCount++ < 2 ? beforeScreenshotPath : afterScreenshotPath;
                            return CaptureDetachedScreenshot(adbPath, serial, path);
                        },
                        delegate(Point target, int settleDelayMilliseconds) { RunAdbTapAndWait(adbPath, serial, target, settleDelayMilliseconds); },
                        delegate(string message) { PostStatus(message); },
                        out targetFound,
                        out heroPageDetected,
                        out hasNewRows);
                    return new HeroUpgradeWorkflowResult(targetFound, succeeded, heroPageDetected, hasNewRows);
                }
                finally
                {
                    DeleteTemporaryScreenshotFile(beforeScreenshotPath);
                    DeleteTemporaryScreenshotFile(afterScreenshotPath);
                }
            }).ContinueWith(delegate(Task<HeroUpgradeWorkflowResult> task)
            {
                PostToUi(delegate
                {
                    heroUpgradeInFlight = false;
                    lastHeroUpgradeClickUtc = DateTime.UtcNow;
                    if (task.IsFaulted)
                    {
                        WriteStatus("英雄升級流程失敗：" + task.Exception.GetBaseException().Message);
                        return;
                    }

                    if (!task.Result.HeroPageDetected)
                    {
                        heroUpgradeSession.ExitHeroPage();
                        WriteStatus("進入英雄頁後未偵測到專精或統計數據簽名；本次不執行購買最大或升級掃描。");
                        return;
                    }

                    HeroUpgradeSessionAction action = heroUpgradeSession.RecordPageScan(task.Result.TargetFound, task.Result.HasNewRows, DateTime.UtcNow);
                    if (action == HeroUpgradeSessionAction.RefreshHeroPage)
                    {
                        QueueHeroPageRefresh();
                    }
                    else if (action == HeroUpgradeSessionAction.ScrollHeroList)
                    {
                        QueueHeroListScroll(adbPath, serial);
                    }
                });
            });
        }

        private void QueueHeroListScroll(string adbPath, string serial)
        {
            heroUpgradeInFlight = true;
            Task.Factory.StartNew(delegate
            {
                RunAdbSwipeAndWait(adbPath, serial, new Point(360, 1120), new Point(360, 430), 250);
            }).ContinueWith(delegate(Task task)
            {
                PostToUi(delegate
                {
                    heroUpgradeInFlight = false;
                    if (task.IsFaulted)
                    {
                        WriteStatus("英雄列表向下滑動失敗：" + task.Exception.GetBaseException().Message);
                        return;
                    }

                    WriteStatus("英雄列表已依固定手勢向下滑動，下一輪將只處理新列的橙色招募／等級提升按鈕。");
                });
            });
        }

        private void QueueHeroPageRefresh()
        {
            string adbPath;
            string serial;
            if (!TryGetDeviceSettings(out adbPath, out serial))
            {
                return;
            }

            heroUpgradeInFlight = true;
            Task.Factory.StartNew(delegate
            {
                RunAdbTapAndWait(adbPath, serial, new Point(674, 18), 500);
                RunAdbTapAndWait(adbPath, serial, new Point(180, 1250), 500);
            }).ContinueWith(delegate(Task task)
            {
                PostToUi(delegate
                {
                    heroUpgradeInFlight = false;
                    if (task.IsFaulted)
                    {
                        WriteStatus("英雄頁 10 秒會話重開失敗：" + task.Exception.GetBaseException().Message);
                        return;
                    }

                    heroUpgradeSession.EnterHeroPage(DateTime.UtcNow);
                    WriteStatus("英雄頁本輪已結束；已點擊右上角 X (674,18)、等待後重開英雄分頁 (180,1250)，列表已回到頂端。");
                });
            });
        }

        private static Bitmap CaptureDetachedScreenshot(string adbPath, string serial, string screenshotPath)
        {
            CaptureScreenshot(adbPath, serial, screenshotPath);
            using (Bitmap screenshot = new Bitmap(screenshotPath))
            {
                return new Bitmap(screenshot);
            }
        }

        private void ReplaceLastBattleProgressScreenshot(Bitmap screenshot)
        {
            ClearLastBattleProgressScreenshot();
            lastBattleProgressScreenshot = new Bitmap(screenshot);
        }

        private void ClearLastBattleProgressScreenshot()
        {
            if (lastBattleProgressScreenshot != null)
            {
                lastBattleProgressScreenshot.Dispose();
                lastBattleProgressScreenshot = null;
            }
        }

        private void DeleteTemporaryScreenshot(string screenshotPath)
        {
            try
            {
                if (File.Exists(screenshotPath))
                {
                    File.Delete(screenshotPath);
                }
            }
            catch (IOException)
            {
                WriteStatus("英雄升級暫存截圖無法移除。");
            }
        }

        private static void DeleteTemporaryScreenshotFile(string screenshotPath)
        {
            try
            {
                if (File.Exists(screenshotPath))
                {
                    File.Delete(screenshotPath);
                }
            }
            catch (IOException)
            {
            }
        }

        private void PostStatus(string message)
        {
            PostToUi(delegate { WriteStatus(message); });
        }

        private void PostToUi(MethodInvoker action)
        {
            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(action);
            }
        }

        private static void CaptureScreenshot(string adbPath, string serial, string screenshotPath)
        {
            ProcessStartInfo startInfo = CreateAdbStartInfo(adbPath, serial, "exec-out screencap -p");
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            using (Process screenshotProcess = new Process())
            {
                screenshotProcess.StartInfo = startInfo;
                screenshotProcess.Start();
                using (FileStream output = new FileStream(screenshotPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    screenshotProcess.StandardOutput.BaseStream.CopyTo(output);
                }

                screenshotProcess.WaitForExit();
                string error = screenshotProcess.StandardError.ReadToEnd().Trim();
                if (screenshotProcess.ExitCode != 0)
                {
                    throw new InvalidOperationException("ADB screencap exited " + screenshotProcess.ExitCode + ": " + error);
                }
            }
        }

        private static void StartAdbTap(string adbPath, string serial, Point target)
        {
            ProcessStartInfo startInfo = CreateAdbStartInfo(adbPath, serial, "shell input tap " + target.X + " " + target.Y);
            using (Process tapProcess = Process.Start(startInfo))
            {
                if (tapProcess == null)
                {
                    throw new InvalidOperationException("ADB did not start the hero upgrade tap.");
                }
            }
        }

        private static void RunAdbTapAndWait(string adbPath, string serial, Point target, int settleDelayMilliseconds)
        {
            ProcessStartInfo startInfo = CreateAdbStartInfo(adbPath, serial, "shell input tap " + target.X + " " + target.Y);
            startInfo.RedirectStandardError = true;
            using (Process tapProcess = Process.Start(startInfo))
            {
                if (tapProcess == null)
                {
                    throw new InvalidOperationException("ADB did not start the hero upgrade tap.");
                }

                tapProcess.WaitForExit();
                string error = tapProcess.StandardError.ReadToEnd().Trim();
                if (tapProcess.ExitCode != 0)
                {
                    throw new InvalidOperationException("ADB hero upgrade tap exited " + tapProcess.ExitCode + ": " + error);
                }
            }

            System.Threading.Thread.Sleep(settleDelayMilliseconds);
        }

        private static void RunAdbSwipeAndWait(string adbPath, string serial, Point from, Point to, int settleDelayMilliseconds)
        {
            ProcessStartInfo startInfo = CreateAdbStartInfo(adbPath, serial, "shell input swipe " + from.X + " " + from.Y + " " + to.X + " " + to.Y + " 250");
            startInfo.RedirectStandardError = true;
            using (Process swipeProcess = Process.Start(startInfo))
            {
                if (swipeProcess == null)
                {
                    throw new InvalidOperationException("ADB did not start the hero list swipe.");
                }

                swipeProcess.WaitForExit();
                string error = swipeProcess.StandardError.ReadToEnd().Trim();
                if (swipeProcess.ExitCode != 0)
                {
                    throw new InvalidOperationException("ADB hero list swipe exited " + swipeProcess.ExitCode + ": " + error);
                }
            }

            System.Threading.Thread.Sleep(settleDelayMilliseconds);
        }

        private bool TryGetDeviceSettings(out string adbPath, out string serial)
        {
            adbPath = adbPathTextBox.Text.Trim();
            serial = serialTextBox.Text.Trim();
            if (!File.Exists(adbPath))
            {
                StopController("ADB was not found: " + adbPath);
                return false;
            }

            if (serial.Length == 0)
            {
                StopController("Device serial is required.");
                return false;
            }

            return true;
        }

        private static ProcessStartInfo CreateAdbStartInfo(string adbPath, string serial, string command)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = adbPath;
            startInfo.Arguments = "-s " + QuoteArgument(serial) + " " + command;
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            return startInfo;
        }

        private void ControlPanelFormClosing(object sender, FormClosingEventArgs args)
        {
            started = false;
            actionTimer.Stop();
            ClearLastBattleProgressScreenshot();
        }

        private void StopController(string message)
        {
            started = false;
            actionTimer.Stop();
            WriteStatus(message);
        }

        private void WriteStatus(string message)
        {
            statusTextBox.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + message + Environment.NewLine);
        }

        private static string QuoteArgument(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
    }

    internal static class HeroUpgradeGuard
    {
        internal static bool CanRun(bool isStarted, bool isLive, bool isHeroUpgradeEnabled)
        {
            return isStarted && isLive && isHeroUpgradeEnabled;
        }

        internal static bool CanRun(bool isStarted, bool isLive, bool isHeroUpgradeEnabled, bool isBattleStuck)
        {
            return CanRun(isStarted, isLive, isHeroUpgradeEnabled) && isBattleStuck;
        }
    }

    internal static class HeroUpgradeCooldown
    {
        internal static bool CanClick(DateTime lastClickUtc, DateTime nowUtc)
        {
            return nowUtc - lastClickUtc >= TimeSpan.FromSeconds(1);
        }
    }

    internal static class HeroUpgradeScanCadence
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

        internal static bool IsDue(DateTime lastScanUtc, DateTime nowUtc)
        {
            return nowUtc - lastScanUtc >= Interval;
        }
    }

    internal sealed class HeroUpgradeWorkflowResult
    {
        internal HeroUpgradeWorkflowResult(bool targetFound, bool succeeded, bool heroPageDetected, bool hasNewRows)
        {
            TargetFound = targetFound;
            Succeeded = succeeded;
            HeroPageDetected = heroPageDetected;
            HasNewRows = hasNewRows;
        }

        internal bool TargetFound { get; private set; }
        internal bool Succeeded { get; private set; }
        internal bool HeroPageDetected { get; private set; }
        internal bool HasNewRows { get; private set; }
    }

    internal static class HeroUpgradeDetector
    {
        private const int MinX = 500;
        private const int MaxX = 710;
        private const int MinY = 160;
        private const int MaxY = 1220;
        private const int MinimumOrangeRunWidth = 24;
        private const int MinimumButtonRowSpacing = 80;
        private const int RecruitRegionBottom = 380;

        internal static Point? FindTarget(Bitmap screenshot)
        {
            List<HeroActionTarget> targets = FindActionTargets(screenshot);
            return targets.Count == 0 ? (Point?)null : targets[0].Point;
        }

        internal static List<HeroActionTarget> FindActionTargets(Bitmap screenshot)
        {
            if (screenshot == null)
            {
                throw new ArgumentNullException("screenshot");
            }

            int left = Math.Max(MinX, 0);
            int right = Math.Min(MaxX, screenshot.Width - 1);
            int top = Math.Max(MinY, 0);
            int bottom = Math.Min(MaxY, screenshot.Height - 1);
            if (left > right || top > bottom)
            {
                return new List<HeroActionTarget>();
            }

            List<HeroActionTarget> targets = new List<HeroActionTarget>();
            for (int y = top; y <= bottom; y++)
            {
                int runStart = -1;
                for (int x = left; x <= right; x++)
                {
                    if (IsUpgradeOrange(screenshot.GetPixel(x, y)))
                    {
                        if (runStart < 0)
                        {
                            runStart = x;
                        }
                    }
                    else if (runStart >= 0)
                    {
                        if (x - runStart >= MinimumOrangeRunWidth)
                        {
                            targets.Add(CreateActionTarget(runStart, x, y));
                            y += MinimumButtonRowSpacing - 1;
                            runStart = -1;
                            break;
                        }

                        runStart = -1;
                    }
                }

                if (runStart >= 0 && right - runStart + 1 >= MinimumOrangeRunWidth)
                {
                    targets.Add(CreateActionTarget(runStart, right + 1, y));
                    y += MinimumButtonRowSpacing - 1;
                }
            }

            return targets;
        }

        private static HeroActionTarget CreateActionTarget(int runStart, int runEndExclusive, int y)
        {
            int centerX = runStart + ((runEndExclusive - runStart) / 2);
            HeroActionKind kind = y < RecruitRegionBottom ? HeroActionKind.Recruit : HeroActionKind.Upgrade;
            return new HeroActionTarget(new Point(centerX, y + 16), kind, y);
        }

        private static bool IsUpgradeOrange(Color color)
        {
            return color.R >= 180
                && color.G >= 70
                && color.G <= 190
                && color.B <= 110
                && color.R >= color.G + 45
                && color.G >= color.B + 20;
        }
    }

    internal enum HeroActionKind
    {
        Recruit,
        Upgrade
    }

    internal sealed class HeroActionTarget
    {
        internal HeroActionTarget(Point point, HeroActionKind kind, int rowY)
        {
            Point = point;
            Kind = kind;
            RowY = rowY;
        }

        internal Point Point { get; private set; }
        internal HeroActionKind Kind { get; private set; }
        internal int RowY { get; private set; }
        internal string RowKey { get { return Kind + "-" + RowY; } }
    }

    internal enum HeroUpgradePageDetectionSource
    {
        None,
        Specialization,
        Statistics,
        PurchaseMaximumAndHeroList
    }

    internal static class HeroUpgradePageDetector
    {
        internal static bool IsActive(Bitmap screenshot)
        {
            return DetectSource(screenshot) != HeroUpgradePageDetectionSource.None;
        }

        internal static HeroUpgradePageDetectionSource DetectSource(Bitmap screenshot)
        {
            if (screenshot == null)
            {
                throw new ArgumentNullException("screenshot");
            }

            if (ColorRegionDetector.ContainsRun(screenshot, 20, 120, 870, 960, 16, IsSpecializationTabVisual))
            {
                return HeroUpgradePageDetectionSource.Specialization;
            }

            if (ColorRegionDetector.ContainsRun(screenshot, 140, 250, 870, 960, 16, IsStatisticsTabVisual))
            {
                return HeroUpgradePageDetectionSource.Statistics;
            }

            if (ColorRegionDetector.ContainsRun(screenshot, 500, 710, 80, 160, 80, IsPurchaseMaximumControl)
                && ColorRegionDetector.ContainsRun(screenshot, 0, 480, 250, 1220, 160, IsHeroListRow))
            {
                return HeroUpgradePageDetectionSource.PurchaseMaximumAndHeroList;
            }

            return HeroUpgradePageDetectionSource.None;
        }

        internal static string GetSourceDescription(HeroUpgradePageDetectionSource source)
        {
            if (source == HeroUpgradePageDetectionSource.Specialization)
            {
                return "專精分頁";
            }

            if (source == HeroUpgradePageDetectionSource.Statistics)
            {
                return "統計數據分頁";
            }

            if (source == HeroUpgradePageDetectionSource.PurchaseMaximumAndHeroList)
            {
                return "購買最大與英雄列表";
            }

            return "未知來源";
        }

        private static bool IsPurchaseMaximumControl(Color color)
        {
            return color.R >= 65
                && color.R <= 170
                && color.G >= 85
                && color.G <= 200
                && color.B >= 85
                && color.B <= 200
                && color.G >= color.R
                && color.B >= color.R;
        }

        private static bool IsHeroListRow(Color color)
        {
            return color.R >= 25
                && color.R <= 160
                && Math.Abs(color.R - color.G) <= 12
                && Math.Abs(color.G - color.B) <= 12;
        }

        private static bool IsSpecializationTabVisual(Color color)
        {
            return color.B >= 145
                && color.G >= 130
                && color.B >= color.R + 50
                && color.G >= color.R + 40;
        }

        private static bool IsStatisticsTabVisual(Color color)
        {
            return color.R >= 175
                && color.G >= 140
                && color.B <= 110
                && color.R >= color.B + 85
                && color.G >= color.B + 60;
        }
    }

    internal static class HeroUpgradeNavigation
    {
        internal static bool ShouldOpenHeroPage(HeroUpgradePageDetectionSource source)
        {
            return source == HeroUpgradePageDetectionSource.None;
        }
    }

    internal static class HeroUpgradeWorkflow
    {
        private static readonly Point HeroTab = new Point(180, 1250);
        private const int HeroNavigationSettleDelayMilliseconds = 500;
        private const int ActionSettleDelayMilliseconds = 125;

        internal static bool TryRun(bool enterHeroPage, Func<Bitmap> capture, Action<Point, int> tapAndWait, Action<string> writeStatus, out bool targetFound)
        {
            bool heroPageDetected;
            bool hasNewRows;
            return TryRun(enterHeroPage, false, false, null, capture, tapAndWait, writeStatus, out targetFound, out heroPageDetected, out hasNewRows);
        }

        internal static bool TryRun(bool enterHeroPage, bool verifyHeroPageAfterNavigation, bool purchaseMaximum, Func<Bitmap> capture, Action<Point, int> tapAndWait, Action<string> writeStatus, out bool targetFound, out bool heroPageDetected)
        {
            bool hasNewRows;
            return TryRun(enterHeroPage, verifyHeroPageAfterNavigation, purchaseMaximum, null, capture, tapAndWait, writeStatus, out targetFound, out heroPageDetected, out hasNewRows);
        }

        internal static bool TryRun(bool enterHeroPage, bool verifyHeroPageAfterNavigation, bool purchaseMaximum, HeroUpgradeSession session, Func<Bitmap> capture, Action<Point, int> tapAndWait, Action<string> writeStatus, out bool targetFound, out bool heroPageDetected, out bool hasNewRows)
        {
            if (capture == null)
            {
                throw new ArgumentNullException("capture");
            }

            if (tapAndWait == null)
            {
                throw new ArgumentNullException("tapAndWait");
            }

            if (writeStatus == null)
            {
                throw new ArgumentNullException("writeStatus");
            }

            hasNewRows = false;
            heroPageDetected = !verifyHeroPageAfterNavigation;
            if (enterHeroPage)
            {
                tapAndWait(HeroTab, HeroNavigationSettleDelayMilliseconds);
                if (verifyHeroPageAfterNavigation)
                {
                    using (Bitmap heroPage = capture())
                    {
                        heroPageDetected = !HeroUpgradeNavigation.ShouldOpenHeroPage(HeroUpgradePageDetector.DetectSource(heroPage));
                    }

                    if (!heroPageDetected)
                    {
                        targetFound = false;
                        writeStatus("進入英雄頁後未偵測到專精或統計數據簽名。");
                        return false;
                    }
                }
            }

            using (Bitmap beforeTap = capture())
            {
                List<HeroActionTarget> targets = HeroUpgradeDetector.FindActionTargets(beforeTap);
                if (session != null)
                {
                    targets = session.SelectUnvisitedTargets(beforeTap, targets, out hasNewRows);
                }
                else
                {
                    hasNewRows = true;
                }

                targetFound = targets.Count > 0;
                if (!targetFound)
                {
                    writeStatus(hasNewRows ? "英雄頁目前沒有可購買的橙色按鈕。" : "英雄列表沒有新列；結束本次會話並回到頂端。");
                    return false;
                }

                targets.Sort(delegate(HeroActionTarget left, HeroActionTarget right)
                {
                    int kindOrder = left.Kind.CompareTo(right.Kind);
                    return kindOrder != 0 ? kindOrder : left.RowY.CompareTo(right.RowY);
                });

                foreach (HeroActionTarget target in targets)
                {
                    string phase = target.Kind == HeroActionKind.Recruit ? "招募優先" : "等級提升";
                    writeStatus(phase + "：點擊橙色按鈕，第 " + target.RowY + " 列，座標 (" + target.Point.X + "," + target.Point.Y + ")。");
                    tapAndWait(target.Point, ActionSettleDelayMilliseconds);
                }

                using (Bitmap afterTap = capture())
                {
                    if (HeroUpgradeVerification.IsVerified(beforeTap, afterTap, targets[0].Point))
                    {
                        writeStatus("英雄招募／等級提升批次成功（已驗證），本輪處理 " + targets.Count + " 列。");
                        return true;
                    }

                    writeStatus("英雄招募／等級提升批次驗證失敗：畫面未變更且第一個目標仍存在。");
                    return false;
                }
            }
        }
    }

    internal static class HeroUpgradeVerification
    {
        internal static bool IsVerified(Bitmap beforeTap, Bitmap afterTap, Point target)
        {
            return ScreenChanged(beforeTap, afterTap)
                || !TargetStillMatches(afterTap, target);
        }

        private static bool ScreenChanged(Bitmap beforeTap, Bitmap afterTap)
        {
            if (beforeTap == null || afterTap == null)
            {
                return beforeTap != afterTap;
            }

            if (beforeTap.Width != afterTap.Width || beforeTap.Height != afterTap.Height)
            {
                return true;
            }

            for (int y = 0; y < beforeTap.Height; y++)
            {
                for (int x = 0; x < beforeTap.Width; x++)
                {
                    if (beforeTap.GetPixel(x, y) != afterTap.GetPixel(x, y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool TargetStillMatches(Bitmap screenshot, Point target)
        {
            Point? currentTarget = HeroUpgradeDetector.FindTarget(screenshot);
            return currentTarget.HasValue && currentTarget.Value == target;
        }
    }

    internal sealed class HeroUpgradeStuckTracker
    {
        private readonly TimeSpan stuckWindow;
        private DateTime? unchangedSinceUtc;

        internal HeroUpgradeStuckTracker(TimeSpan stuckWindow)
        {
            this.stuckWindow = stuckWindow;
        }

        internal bool Observe(bool isBattleMode, bool stageChanged, DateTime nowUtc)
        {
            if (!isBattleMode || stageChanged)
            {
                Reset();
                return false;
            }

            if (!unchangedSinceUtc.HasValue)
            {
                unchangedSinceUtc = nowUtc;
            }

            return nowUtc - unchangedSinceUtc.Value >= stuckWindow;
        }

        internal void Reset()
        {
            unchangedSinceUtc = null;
        }
    }

    internal enum HeroUpgradeSessionAction
    {
        None,
        ScrollHeroList,
        RefreshHeroPage
    }

    internal sealed class HeroUpgradeSession
    {
        private readonly TimeSpan maximumDuration;
        private bool purchaseMaximumUsed;
        private DateTime? startedUtc;
        private string viewportKey;
        private readonly HashSet<string> visitedRows = new HashSet<string>();

        internal HeroUpgradeSession(TimeSpan maximumDuration)
        {
            this.maximumDuration = maximumDuration;
        }

        internal bool IsHeroPageActive { get; private set; }

        internal void EnterHeroPage()
        {
            EnterHeroPage(DateTime.UtcNow);
        }

        internal void EnterHeroPage(DateTime nowUtc)
        {
            IsHeroPageActive = true;
            startedUtc = nowUtc;
            purchaseMaximumUsed = false;
            viewportKey = null;
            visitedRows.Clear();
        }

        internal void ExitHeroPage()
        {
            IsHeroPageActive = false;
            startedUtc = null;
            purchaseMaximumUsed = false;
            viewportKey = null;
            visitedRows.Clear();
        }

        internal bool TryPurchaseMaximum()
        {
            if (!IsHeroPageActive || purchaseMaximumUsed)
            {
                return false;
            }

            purchaseMaximumUsed = true;
            return true;
        }

        internal bool IsExpired(DateTime nowUtc)
        {
            return IsHeroPageActive && startedUtc.HasValue && nowUtc - startedUtc.Value >= maximumDuration;
        }

        internal List<HeroActionTarget> SelectUnvisitedTargets(Bitmap screenshot, List<HeroActionTarget> targets, out bool hasNewRows)
        {
            string newViewportKey = BuildViewportKey(screenshot);
            hasNewRows = viewportKey == null || viewportKey != newViewportKey;
            if (hasNewRows)
            {
                viewportKey = newViewportKey;
                visitedRows.Clear();
            }

            List<HeroActionTarget> selected = new List<HeroActionTarget>();
            foreach (HeroActionTarget target in targets)
            {
                if (visitedRows.Add(target.RowKey))
                {
                    selected.Add(target);
                }
            }

            return selected;
        }

        internal HeroUpgradeSessionAction RecordTargetScan(bool hasPurchasableTarget, DateTime nowUtc)
        {
            return RecordPageScan(hasPurchasableTarget, true, nowUtc);
        }

        internal HeroUpgradeSessionAction RecordPageScan(bool hasPurchasableTarget, DateTime nowUtc)
        {
            return RecordPageScan(hasPurchasableTarget, true, nowUtc);
        }

        internal HeroUpgradeSessionAction RecordPageScan(bool hasPurchasableTarget, bool hasNewRows, DateTime nowUtc)
        {
            if (!IsHeroPageActive)
            {
                return HeroUpgradeSessionAction.None;
            }

            if (IsExpired(nowUtc) || (!hasPurchasableTarget && !hasNewRows))
            {
                ExitHeroPage();
                return HeroUpgradeSessionAction.RefreshHeroPage;
            }

            return HeroUpgradeSessionAction.ScrollHeroList;
        }

        private static string BuildViewportKey(Bitmap screenshot)
        {
            unchecked
            {
                int hash = 17;
                int right = Math.Min(100, screenshot.Width);
                int bottom = Math.Min(1220, screenshot.Height);
                for (int y = 170; y < bottom; y += 16)
                {
                    for (int x = 8; x < right; x += 16)
                    {
                        hash = (hash * 31) + screenshot.GetPixel(x, y).ToArgb();
                    }
                }

                return hash.ToString("X8");
            }
        }
    }

    internal static class HeroUpgradeProgressDetector
    {
        internal static bool HasStageChanged(Bitmap before, Bitmap after)
        {
            return RegionChanged(before, after, 0, 420, 35, 85, 2);
        }

        private static bool RegionChanged(Bitmap before, Bitmap after, int minX, int maxX, int minY, int maxY, int sampleStep)
        {
            if (before == null || after == null)
            {
                return before != after;
            }

            if (before.Width != after.Width || before.Height != after.Height)
            {
                return true;
            }

            int left = Math.Max(0, minX);
            int right = Math.Min(maxX, before.Width - 1);
            int top = Math.Max(0, minY);
            int bottom = Math.Min(maxY, before.Height - 1);
            if (left > right || top > bottom)
            {
                return false;
            }

            for (int y = top; y <= bottom; y += sampleStep)
            {
                for (int x = left; x <= right; x += sampleStep)
                {
                    if (before.GetPixel(x, y) != after.GetPixel(x, y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    internal enum BossCycleState
    {
        Normal,
        Boss,
        Recover,
        Stopped
    }

    internal sealed class BossCycle
    {
        private readonly TimeSpan recoveryDuration;
        private readonly int maximumConsecutiveFailures;
        private DateTime recoveryEndsUtc = DateTime.MinValue;

        internal BossCycle(TimeSpan recoveryDuration, int maximumConsecutiveFailures)
        {
            if (recoveryDuration < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException("recoveryDuration");
            }

            if (maximumConsecutiveFailures < 1)
            {
                throw new ArgumentOutOfRangeException("maximumConsecutiveFailures");
            }

            this.recoveryDuration = recoveryDuration;
            this.maximumConsecutiveFailures = maximumConsecutiveFailures;
            State = BossCycleState.Normal;
        }

        internal BossCycleState State { get; private set; }

        internal int ConsecutiveFailures { get; private set; }

        internal bool CanChallenge(DateTime nowUtc)
        {
            TryFinishRecovery(nowUtc);
            return State == BossCycleState.Normal;
        }

        internal bool TryFinishRecovery(DateTime nowUtc)
        {
            if (State != BossCycleState.Recover || nowUtc < recoveryEndsUtc)
            {
                return false;
            }

            State = BossCycleState.Normal;
            return true;
        }

        internal void MarkChallengeStarted()
        {
            if (State == BossCycleState.Normal)
            {
                State = BossCycleState.Boss;
            }
        }

        internal void MarkBossFailed(DateTime nowUtc)
        {
            if (State != BossCycleState.Boss)
            {
                return;
            }

            ConsecutiveFailures++;
            if (ConsecutiveFailures >= maximumConsecutiveFailures)
            {
                State = BossCycleState.Stopped;
                return;
            }

            recoveryEndsUtc = nowUtc + recoveryDuration;
            State = BossCycleState.Recover;
        }

        internal void MarkBossDefeated()
        {
            if (State == BossCycleState.Boss)
            {
                ConsecutiveFailures = 0;
                State = BossCycleState.Normal;
            }
        }
    }

    internal static class BossFeatureGuard
    {
        internal static bool CanRun(bool isStarted, bool isLive, bool isBossChallengeEnabled)
        {
            return isStarted && isLive && isBossChallengeEnabled;
        }
    }

    internal static class HeavenlyStrikeGuard
    {
        internal static bool CanRun(bool isStarted, bool isLive, bool isHeavenlyStrikeEnabled, BossCycleState state)
        {
            return isStarted && isLive && isHeavenlyStrikeEnabled && state == BossCycleState.Boss;
        }
    }

    internal static class HeavenlyStrikeCooldown
    {
        internal static bool CanCast(DateTime lastCastUtc, DateTime nowUtc)
        {
            return nowUtc - lastCastUtc >= TimeSpan.FromSeconds(10);
        }
    }

    internal sealed class HeavenlyStrikeCastTracker
    {
        private DateTime lastDispatchCompletedUtc = DateTime.MinValue;

        internal bool CanCast(DateTime nowUtc)
        {
            return HeavenlyStrikeCooldown.CanCast(lastDispatchCompletedUtc, nowUtc);
        }

        internal void RecordDispatchCompleted(DateTime completedUtc)
        {
            lastDispatchCompletedUtc = completedUtc;
        }
    }

    internal static class BossChallengeDetector
    {
        internal static Point? FindTarget(Bitmap screenshot)
        {
            return ColorRegionDetector.FindTarget(screenshot, 500, 710, 120, 280, 40, IsBossOrange);
        }

        private static bool IsBossOrange(Color color)
        {
            return color.R >= 200
                && color.G >= 80
                && color.G <= 190
                && color.B <= 100
                && color.R >= color.G + 55;
        }
    }

    internal static class HeavenlyStrikeDetector
    {
        internal static Point? FindTarget(Bitmap screenshot)
        {
            return ColorRegionDetector.FindTarget(screenshot, 30, 200, 900, 1210, 30, IsReadyCyan);
        }

        private static bool IsReadyCyan(Color color)
        {
            return color.R <= 115
                && color.G >= 150
                && color.B >= 180
                && color.B >= color.R + 90;
        }
    }

    internal static class BossOutcomeDetector
    {
        internal static bool IsFailure(Bitmap screenshot)
        {
            return ColorRegionDetector.ContainsRun(screenshot, 150, 570, 180, 520, 60, IsFailureRed);
        }

        internal static bool IsVictory(Bitmap screenshot)
        {
            return ColorRegionDetector.ContainsRun(screenshot, 150, 570, 180, 520, 60, IsVictoryGreen);
        }

        private static bool IsFailureRed(Color color)
        {
            return color.R >= 190 && color.G <= 105 && color.B <= 105 && color.R >= color.G + 85;
        }

        private static bool IsVictoryGreen(Color color)
        {
            return color.G >= 175 && color.R <= 135 && color.B <= 135 && color.G >= color.R + 65;
        }
    }

    internal static class ColorRegionDetector
    {
        internal static Point? FindTarget(Bitmap screenshot, int minX, int maxX, int minY, int maxY, int minimumRunWidth, Func<Color, bool> matches)
        {
            if (screenshot == null)
            {
                throw new ArgumentNullException("screenshot");
            }

            int left = Math.Max(minX, 0);
            int right = Math.Min(maxX, screenshot.Width - 1);
            int top = Math.Max(minY, 0);
            int bottom = Math.Min(maxY, screenshot.Height - 1);
            if (left > right || top > bottom)
            {
                return null;
            }

            for (int y = top; y <= bottom; y++)
            {
                int runStart = -1;
                for (int x = left; x <= right; x++)
                {
                    if (matches(screenshot.GetPixel(x, y)))
                    {
                        if (runStart < 0)
                        {
                            runStart = x;
                        }
                    }
                    else if (runStart >= 0)
                    {
                        if (x - runStart >= minimumRunWidth)
                        {
                            return new Point(runStart + ((x - runStart) / 2), y);
                        }

                        runStart = -1;
                    }
                }

                if (runStart >= 0 && right - runStart + 1 >= minimumRunWidth)
                {
                    return new Point(runStart + ((right - runStart + 1) / 2), y);
                }
            }

            return null;
        }

        internal static bool ContainsRun(Bitmap screenshot, int minX, int maxX, int minY, int maxY, int minimumRunWidth, Func<Color, bool> matches)
        {
            return FindTarget(screenshot, minX, maxX, minY, maxY, minimumRunWidth, matches).HasValue;
        }
    }
}
