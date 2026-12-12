using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.Engine.EngineLevel;
using AutoRoids.Engine.EngineUpdate;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameLoop.Fire;
using AutoRoids.GameLoop.Timers;
using AutoRoids.UserFormCode;
using AutoRoids.Common.Storage;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.UserForm
{
    /// <summary>
    /// Interaction logic for xmlAutoRoids.xaml
    /// </summary>
    public partial class xmlAutoRoids : UserControl
    {
        private readonly clsUpdateLoop _clsUpdateLoop = new clsUpdateLoop();
        private readonly Stopwatch _stopWatchFrame = new Stopwatch();
        private readonly Stopwatch _stopWatchFpsWindow = new Stopwatch();
        private readonly Stopwatch _stopWatchBorderFlash = new Stopwatch();
        private double _dblFpsFrameMsTotal;
        private int _intFpsFrameCount;
        private bool _bolBorderFlashActive;
        private int _intBorderFlashToggleCount;

        /// <summary>
        /// Initializes the AutoRoids control and wires startup initialization.
        /// </summary>
        public xmlAutoRoids()
        {
            InitializeComponent();

            Init();
            new Bounce.clsGenerateBall(this);
        }

        private Boolean bolIsInitalized;
        private Boolean bolRestartButtonPressed;
        private Boolean bolReset;

        private void Init()
        {
            clsInit clsInit = new clsInit();

            clsInit.Init(this);
            clsUpdateLoop.ResetPerfCounters();

            Application.Idle += OnIdle;

            StartTimer();

            _stopWatchFpsWindow.Start();

            bolIsInitalized = true;
        }

        private void OnIdle(object sender, EventArgs e)
        {
            if (this.bolRestartButtonPressed)
            {
                RunReset();
            }
            else
            {
                if (clsExtension.IsDrawingValid())
                {
                    Document acDoc = Application.DocumentManager.MdiActiveDocument;

                    if (StaticRock.strDrawing == acDoc.Name &&
                        this.btnStop.Content.ToString() == "Pause" &&
                        StaticRock.lstEngineRock != null)
                    {
                        LoopRock();

                        _stopWatchFrame.Stop();

                        UpdateFps(_stopWatchFrame.Elapsed.TotalMilliseconds);
                    }
                }
                else
                {
                    this.btnStop.Content = "Continue";
                }
            }
            _stopWatchFrame.Restart();
        }

        internal void RunReset()
        {
            this.IsEnabled = false;
            {
                clsCreateEngineLevel clsCreateTest = new clsCreateEngineLevel();
                clsCreateTest.CreateGrid(bolReset);
                bolRestartButtonPressed = false;
            }
            this.IsEnabled = true;
        }

        private Boolean bolInRestart;



        private void LoopRock()
        {
            clsFireBullets clsFireBullets = new clsFireBullets();
            int intEngineCount = clsFireBullets.CountEngine();
            int intBulletCount = clsFireBullets.CountBullet();

            if (intEngineCount > 0 || intBulletCount > 0)
                Gameloop();
            else
            {
                if (!bolInRestart)
                {
                    bolInRestart = true;
                    clsTimers.GameStopWatch.StopWatchRestart.Restart();
                }
                else
                {
                    // Wait to restart game
                    if (100 < GetRestartTime())
                    {
                        if (!_bolBorderFlashActive)
                            StartBorderFlash();

                        if (ProcessBorderFlash())
                        {
                            bolInRestart = false;
                            bolReset = false;
                            this.bolRestartButtonPressed = true;
                        }
                    }
                    else
                        Gameloop();
                }
            }

            if (StaticRock.engineScore.bolReset)
            {
                bolReset = true;
                bolRestartButtonPressed = true;
            }
        }

        internal void Gameloop()
        {
            clsReg clsReg = new clsReg();
            clsReg.GetIdleDelay(out int intIdleDelay);

            int intElapsed = GetIdleTime();
            _clsUpdateLoop.GameLoop(intElapsed, intIdleDelay);
        }

        private void UpdateFps(double dblFrameMs)
        {
            _dblFpsFrameMsTotal += dblFrameMs;
            _intFpsFrameCount++;

            if (_stopWatchFpsWindow.ElapsedMilliseconds >= 1000)
            {
                double dblAvgFrameMs = _intFpsFrameCount > 0 ? (_dblFpsFrameMsTotal / _intFpsFrameCount) : 0.0;
                double dblFps = dblAvgFrameMs > 0.0 ? (1000.0 / dblAvgFrameMs) : 0.0;
                txtFrameRate.Text = dblFps.ToString("0.0");
                txtGridCellSize.Text = clsFireCollision.GetGridCellSize().ToString("0");
                DisplayTotals();
                DisplayCache();

                clsUpdateLoop.GameLoopPerfSnapshot perf = clsUpdateLoop.GetPerfSnapshot();
                double dblSkipPct = perf.TotalFrames > 0 ? (perf.SkippedFrames * 100.0 / perf.TotalFrames) : 0.0;

                //Debug.WriteLine(
                //    $"AutoRoids GameLoop perf: Total={perf.TotalFrames}, Updated={perf.UpdatedFrames}, Skipped={perf.SkippedFrames}, Skip%={dblSkipPct:0.0}, AvgUpdatedMs={perf.AvgUpdatedMs:0.000}, AvgSkippedMs={perf.AvgSkippedMs:0.000}, RockMs={perf.AvgRockUpdateMs:0.000}, BounceMs={perf.AvgBounceMs:0.000}, ShipMs={perf.AvgShipMs:0.000}, BulletMs={perf.AvgBulletMoveMs:0.000}, FireMs={perf.AvgFireCollisionMs:0.000}, GraphicsMs={perf.AvgGraphicsMs:0.000}, CommitMs={perf.AvgCommitMs:0.000}, ScreenMs={perf.AvgUpdateScreenMs:0.000}");

                clsUpdateLoop.ResetPerfCounters();

                _dblFpsFrameMsTotal = 0.0;
                _intFpsFrameCount = 0;
                _stopWatchFpsWindow.Restart();
            }
        }

        private void DisplayTotals()
        {
            clsFireBullets clsFireBullets = new clsFireBullets();
            int intEngineCount = clsFireBullets.CountEngine();
            int intBulletCount = clsFireBullets.CountBullet();

            txtTotals.Text = (intEngineCount + intBulletCount).ToString();
        }

        private void DisplayCache()
        {
            int intCacheCount = 0;

            //intCacheCount += clsCacheGetRock.lstRock?.Count ?? 0;
            //intCacheCount += clsCacheGetBullet.lstBullet?.Count ?? 0;
            //intCacheCount += clsCacheGetExplode.lstExplode?.Count ?? 0;
            //intCacheCount += clsCacheGetPoint.lstPoint?.Count ?? 0;
            intCacheCount += clsCacheGetVector.lstPolyline?.Count ?? 0;
            //intCacheCount += clsCacheGetBoundingBox.lstPolyline?.Count ?? 0;
            //intCacheCount += clsCacheGetDebris.lstPolyline?.Count ?? 0;

            txtCache.Text = intCacheCount.ToString();
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            StaticRock.strDrawing = acDoc.Name;

            ResetBorderFlashState(true);

            bolReset = true;
            bolRestartButtonPressed = true;
        }

        private void StartBorderFlash()
        {
            _bolBorderFlashActive = true;
            _intBorderFlashToggleCount = 0;
            _stopWatchBorderFlash.Restart();
        }

        private bool ProcessBorderFlash()
        {
            if (!_bolBorderFlashActive)
                return false;

            if (_stopWatchBorderFlash.ElapsedMilliseconds < 250)
                return false;

            bool bolVisible = _intBorderFlashToggleCount % 2 != 0;

            SetGameBorderVisible(bolVisible);

            _intBorderFlashToggleCount++;

            _stopWatchBorderFlash.Restart();

            if (_intBorderFlashToggleCount >= 8)
            {
                ResetBorderFlashState(true);

                return true;
            }

            return false;
        }

        private void ResetBorderFlashState(bool bolBorderVisible)
        {
            _bolBorderFlashActive = false;
            _intBorderFlashToggleCount = 0;
            _stopWatchBorderFlash.Reset();
            SetGameBorderVisible(bolBorderVisible);
        }

        private void SetGameBorderVisible(bool bolVisible)
        {
            EngineBackGround engineBackGround = StaticRock.engineBackGround;
            if (engineBackGround == null || engineBackGround.lstBlkRef == null || engineBackGround.lstBlkRef.Count < 2)
                return;

            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            if (acDoc == null)
                return;

            Database acDb = acDoc.Database;

            using (DocumentLock @lock = acDoc.LockDocument())
            using (Transaction acTrans = acDb.TransactionManager.StartTransaction())
            {
                int intStart = Math.Max(0, engineBackGround.lstBlkRef.Count - 2);

                for (int i = intStart; i < engineBackGround.lstBlkRef.Count; i++)
                {
                    BlockReference acBlkRef = engineBackGround.lstBlkRef[i];
                    if (acBlkRef.ObjectId.IsValid && !acBlkRef.ObjectId.IsErased)
                    {
                        BlockReference acBorder = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                        if (acBorder != null)
                            acBorder.Visible = bolVisible;
                    }
                }

                acTrans.Commit();
            }

            Autodesk.AutoCAD.ApplicationServices.Application.UpdateScreen();
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            if (this.btnStop.Content.ToString() == "Pause")
                this.btnStop.Content = "Continue";
            else
                this.btnStop.Content = "Pause";
        }

        private void chkBox_Checked(object sender, RoutedEventArgs e)
        {
            clsTextInput clsTextInput = new clsTextInput();
            clsTextInput.UpdateChecked(bolIsInitalized, sender);
        }

        private void cmbGravityProfile_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!bolIsInitalized)
                return;

            ComboBox combo = sender as ComboBox;

            if (combo?.SelectedItem is ComboBoxItem item)
            {
                string strProfile = item.Content?.ToString() ?? "Balanced";

                clsReg clsReg = new clsReg();
                clsReg.SetGravityProfile(strProfile);

                StaticRock.strGravityProfile = strProfile;
            }

            Keyboard.ClearFocus();
        }

        private void cmbMineFlowDirectionSamples_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!bolIsInitalized)
                return;

            ComboBox combo = sender as ComboBox;
            if (combo?.SelectedItem is ComboBoxItem item)
            {
                int intSamples = 8;
                if (!int.TryParse(item.Content?.ToString() ?? "8", out intSamples))
                    intSamples = 8;

                clsReg clsReg = new clsReg();
                clsReg.SetMineFlowDirectionSamples(intSamples);
                StaticRock.intMineFlowDirectionSamples = clsReg.GetMineFlowDirectionSamples();
            }

            Keyboard.ClearFocus();
        }

        private void cmbGameMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!bolIsInitalized)
                return;

            ComboBox combo = sender as ComboBox;

            if (combo?.SelectedItem is ComboBoxItem item)
            {
                string strMode = item.Content?.ToString() ?? "All";

                clsReg clsReg = new clsReg();
                clsReg.SetGameMode(strMode);

                StaticRock.strGameMode = strMode;
            }

            Keyboard.ClearFocus();
        }

        /// <summary>
        /// Starts the UI dispatcher timer used to force lightweight periodic UI/message pumping.
        /// </summary>
        public void StartTimer()
        {
            DispatcherTimer dt = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(15)
            };
            dt.Tick += Timer_Tick;
            dt.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (StaticRock.lstEngineRock != null && this.btnStop.Content.ToString() == "Pause")
                ForceMessage();
        }

        internal void ForceMessage()
        {
            System.Drawing.Point pt = System.Windows.Forms.Cursor.Position;

            System.Windows.Forms.Cursor.Position = new System.Drawing.Point(pt.X, pt.Y);
        }

        internal int GetIdleTime()
        {
            int intElapsed = 0;
            if (clsTimers.GameStopWatch != null)
            {
                intElapsed = Convert.ToInt32(clsTimers.GameStopWatch.StopWatchIdle.ElapsedMilliseconds);

                if (intElapsed > 50) intElapsed = 50;

                clsTimers.GameStopWatch.StopWatchIdle.Restart();
            }
            return intElapsed;
        }

        internal int GetRestartTime()
        {
            int intElapsed = 0;
            if (clsTimers.GameStopWatch != null)
            {
                intElapsed = Convert.ToInt32(clsTimers.GameStopWatch.StopWatchRestart.ElapsedMilliseconds);
            }
            return intElapsed;
        }
    }
}