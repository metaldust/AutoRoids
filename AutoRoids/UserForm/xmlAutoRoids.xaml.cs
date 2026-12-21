using Autodesk.AutoCAD.ApplicationServices;
using AutoRoids.Common.Static;
using AutoRoids.Engine.EngineLevel;
using AutoRoids.Engine.EngineUpdate;
using AutoRoids.GameLoop.Timers;
using AutoRoids.UserFormCode;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.UserForm
{
    /// <summary>
    /// Interaction logic for xmlAutoRoids.xaml
    /// </summary>
    public partial class xmlAutoRoids : UserControl
    {
        // Initializes the game form and starts its application setup.
        public xmlAutoRoids()
        {
            InitializeComponent();
            Init();
        }

        private Boolean bolIsInitalized;
        private Boolean bolRestartButtonPressed;
        private Boolean bolReset;
        private readonly Stopwatch idleFpsStopwatch = new Stopwatch();
        private int idleFpsIntervals;

        // Loads settings, subscribes to drawing idle events, and starts dispatching.
        private void Init()
        {
            clsInit clsInit = new clsInit();

            clsInit.Init(this);

            Application.Idle += OnIdle;
            StartDispatch();

            bolIsInitalized = true;
        }

        // Updates idle FPS and advances or restarts the game loop while a drawing is active.
        private void OnIdle(object sender, EventArgs e)
        {
            UpdateIdleFps();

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
                        LoopRock();
                }
                else
                {
                    this.btnStop.Content = "Continue";
                }
            }
        }

        // Measures elapsed idle time and updates the FPS label once per second.
        private void UpdateIdleFps()
        {
            if (!idleFpsStopwatch.IsRunning)
            {
                idleFpsStopwatch.Start();
                return;
            }

            idleFpsIntervals++;
            double elapsedSeconds = idleFpsStopwatch.Elapsed.TotalSeconds;
            if (elapsedSeconds >= 1.0)
            {
                txtIdleFps.Text = $"FPS: {idleFpsIntervals / elapsedSeconds:0.0}";
                idleFpsIntervals = 0;
                idleFpsStopwatch.Restart();
            }
        }

        // Temporarily disables the form and recreates the engine level for a reset.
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

        // Runs the active game loop or delays and triggers its restart sequence.
        private void LoopRock()
        {
            if (StaticRock.lstEngineRock.Count > 0)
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
                    if (2000 < GetRestartTime())
                    {
                        bolInRestart = false;
                        bolReset = false;
                        this.bolRestartButtonPressed = true;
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

        // Reads the configured idle delay and executes one engine update loop.
        internal void Gameloop()
        {
            clsReg clsReg = new clsReg();
            clsReg.GetIdleDelay(out int intIdleDelay);

            int intElapsed = GetIdleTime(intIdleDelay);

            clsUpdateLoop clsUpdateLoop = new clsUpdateLoop();
            clsUpdateLoop.GameLoop(intElapsed, intIdleDelay);
        }

        // Marks the active drawing and requests a game reset.
        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            StaticRock.strDrawing = acDoc.Name;

            bolReset = true;
            bolRestartButtonPressed = true;
        }

        // Toggles the game loop between paused and active states.
        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            if (this.btnStop.Content.ToString() == "Pause")
                this.btnStop.Content = "Continue";
            else
                this.btnStop.Content = "Pause";
        }

        // Applies a changed checkbox setting after initialization.
        private void chkBox_Checked(object sender, RoutedEventArgs e)
        {
            clsTextInput clsTextInput = new clsTextInput();
            clsTextInput.UpdateChecked(bolIsInitalized, sender);
        }

        // Starts a 15 millisecond UI dispatcher timer for idle updates.
        public void StartDispatch()
        {
            DispatcherTimer dt = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(15)
            };
            dt.Tick += Dt_Tick;
            dt.Start();
        }

        // Forces a Windows message pump update while the game is running.
        private void Dt_Tick(object sender, EventArgs e)
        {
            if (StaticRock.lstEngineRock != null && this.btnStop.Content.ToString() == "Pause")
                ForceMessage();
        }

        // Preserves the current cursor position to trigger Windows message processing.
        internal void ForceMessage()
        {
            System.Drawing.Point pt = System.Windows.Forms.Cursor.Position;

            System.Windows.Forms.Cursor.Position = new System.Drawing.Point(pt.X, pt.Y);
        }

        // Returns bounded elapsed idle time and restarts the idle stopwatch at configured thresholds.
        internal int GetIdleTime(int intIdleDelay)
        {
            int intElapsed = 0;
            if (clsTimers.GameStopWatch != null)
            {
                intElapsed = Convert.ToInt32(clsTimers.GameStopWatch.StopWatchIdle.ElapsedMilliseconds);

                //Debug.Print(intElapsed.ToString());
                if (intElapsed > 50) intElapsed = 50;

                if (intElapsed >= intIdleDelay)
                    clsTimers.GameStopWatch.StopWatchIdle.Restart();
            }
            return intElapsed;
        }

        // Returns elapsed milliseconds from the game restart stopwatch.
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