using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.Engine.EngineLevel;
using AutoRoids.Engine.EngineUpdate;
using AutoRoids.GameLoop.Timers;
using AutoRoids.UserFormCode;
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
        private bool _bolFrameClockStarted;
        private readonly Stopwatch _stopWatchFrame = new Stopwatch();
        private readonly Stopwatch _stopWatchFpsWindow = new Stopwatch();
        private readonly Stopwatch _stopWatchBorderFlash = new Stopwatch();
        private double _dblFpsFrameMsTotal;
        private int _intFpsFrameCount;
        private bool _bolBorderFlashActive;
        private int _intBorderFlashToggleCount;

        public xmlAutoRoids()
        {
            InitializeComponent();
            Init();
        }

        private Boolean bolIsInitalized;
        private Boolean bolRestartButtonPressed;
        private Boolean bolReset;

        private void Init()
        {
            clsInit clsInit = new clsInit();

            clsInit.Init(this);

            Application.Idle += OnIdle;
            _stopWatchFrame.Start();
            _bolFrameClockStarted = true;
        }

        private void OnIdle(object sender, EventArgs e)
        {
            if (!_bolFrameClockStarted)
            {
                _stopWatchFrame.Start();
                _bolFrameClockStarted = true;
                return;
            }

            // includes wait time until this idle callback fired
            double dblFrameMs = _stopWatchFrame.Elapsed.TotalMilliseconds;
            _stopWatchFrame.Restart();

            // existing guard checks...
            if (clsExtension.IsDrawingValid())
            {
                Document acDoc = Application.DocumentManager.MdiActiveDocument;
                if (StaticRock.strDrawing == acDoc.Name &&
                    this.btnStop.Content.ToString() == "Pause" &&
                    StaticRock.lstEngineRock != null)
                {
                    LoopRock();
                    UpdateFps(dblFrameMs);
                }
            }
            else
            {
                this.btnStop.Content = "Continue";
            }
        }

        internal void RunReset()
        {
            this.IsEnabled = false;
            try
            {
                clsCreateEngineLevel clsCreateTest = new clsCreateEngineLevel();
                clsCreateTest.CreateGrid(bolReset);
            }
            finally
            {
                bolRestartButtonPressed = false;
                this.btnStop.Content = "Pause";
                this.IsEnabled = true;
            }
        }

        private Boolean bolInRestart;

        private void LoopRock()
        {
            if (StaticRock.lstEngineRock.Count > 0 || StaticRock.lstBullets.Count > 0)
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
                    // Wait 2 seconds to restart game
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

                _dblFpsFrameMsTotal = 0.0;
                _intFpsFrameCount = 0;
                _stopWatchFpsWindow.Restart();
            }
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            StaticRock.strDrawing = acDoc.Name;
            this.btnStop.Content = "Pause";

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

        public void StartDispatch()
        {
            DispatcherTimer dt = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(15)
            };
            dt.Tick += Dt_Tick;
            dt.Start();
        }

        private void Dt_Tick(object sender, EventArgs e)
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

                //Debug.Print(intElapsed.ToString());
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