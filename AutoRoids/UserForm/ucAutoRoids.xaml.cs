using Autodesk.AutoCAD.ApplicationServices;
using AutoRoids.AI;
using AutoRoids.Common.Static;
using AutoRoids.Engine.EngineLevel;
using AutoRoids.Engine.EngineUpdate;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.UFO;
using AutoRoids.GameLoop.Timers;
using AutoRoids.Sound;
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
    /// Interaction logic for ucAutoRoids.xaml
    /// </summary>
    public partial class ucAutoRoids : UserControl
    {
        // Initializes the game form and starts its application setup.
        public ucAutoRoids()
        {
            InitializeComponent();
            clsReg settings = new clsReg();
            txtStartingLives.txtNum.Text = settings.GetStartingLives().ToString();
            txtExtraLifeScore.txtNum.Text = settings.GetExtraLifeScore().ToString();
            txtStartingLives.txtNum.TextChanged += LifeSettings_TextChanged;
            txtExtraLifeScore.txtNum.TextChanged += LifeSettings_TextChanged;
            txtStartingLives.txtNum.LostKeyboardFocus += LifeSettings_LostFocus;
            txtExtraLifeScore.txtNum.LostKeyboardFocus += LifeSettings_LostFocus;
            Init();
        }

        private static bool IsValidLifeSetting(string text, out int value)
        {
            return int.TryParse(text, out value) && value > 0;
        }

        private void LifeSettings_TextChanged(object sender, TextChangedEventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            clsReg settings = new clsReg();
            if (IsValidLifeSetting(textBox.Text, out int value))
            {
                if (textBox == txtStartingLives.txtNum)
                    settings.SetStartingLives(value);
                else
                {
                    settings.SetExtraLifeScore(value);
                    if (StaticRock.engineScore != null)
                        StaticRock.engineScore.extraLifeScore = value;
                }
            }

            bool valid = IsValidLifeSetting(txtStartingLives.txtNum.Text, out _) &&
                         IsValidLifeSetting(txtExtraLifeScore.txtNum.Text, out _);
            txtLifeSettingsError.Text = valid ? "" : "Enter whole numbers from 1 to 2147483647.";
            txtLifeSettingsError.Visibility = valid ? Visibility.Collapsed : Visibility.Visible;
        }

        private void LifeSettings_LostFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            if (IsValidLifeSetting(textBox.Text, out _))
                return;

            clsReg settings = new clsReg();
            textBox.Text = (textBox == txtStartingLives.txtNum
                ? settings.GetStartingLives() : settings.GetExtraLifeScore()).ToString();
        }

        private Boolean bolIsInitalized;
        private Boolean bolRestartButtonPressed;
        private Boolean bolReset;
        private readonly Stopwatch idleFpsStopwatch = new Stopwatch();
        private readonly Stopwatch heartbeatStopwatch = new Stopwatch();
        private readonly clsHeartbeatTiming heartbeatTiming = new clsHeartbeatTiming();
        private int idleFpsIntervals;
        private bool bolResumeAfterDrawingChange;
        private bool bolTimersPausedForDrawing;
        private bool idleTimerWasRunning;
        private bool hyperSpaceTimerWasRunning;
        private bool shieldTimerWasRunning;
        private bool bulletTimerWasRunning;
        private bool thrustTimerWasRunning;
        private bool restartTimerWasRunning;

        // Loads settings, subscribes to drawing idle events, and starts dispatching.
        private void Init()
        {
            clsInit clsInit = new clsInit();

            clsInit.Init(this);

            Application.Idle += OnIdle;
            Application.DocumentManager.DocumentToBeDestroyed += OnDocumentToBeDestroyed;
            StartDispatch();

            bolIsInitalized = true;
        }

        // Ends the game when the drawing it was started in is closed.
        private void OnDocumentToBeDestroyed(object sender, DocumentCollectionEventArgs e)
        {
            Document game = StaticRock.acDocument;
            if (game == null || e.Document == null)
                return;

            if (ReferenceEquals(game, e.Document) ||
                string.Equals(game.Name, e.Document.Name, StringComparison.OrdinalIgnoreCase))
                EndGame();
        }

        // Stops the game and clears the stored drawing so a new game can be started in any drawing.
        private void EndGame()
        {
            PauseHeartbeat();
            StopThrustSound();
            clsUpdateUFO.Abandon();
            clsGameGraphicsBackend.ClearTransientEntities();
            AsteroidsAIOverlay.ClearForDocumentClose();
            AsteroidsAIController.Reset();

            if (clsTimers.GameStopWatch != null)
            {
                clsTimers.GameStopWatch.StopWatchHyperSpace.Reset();
                clsTimers.GameStopWatch.StopWatchShield.Reset();
                clsTimers.GameStopWatch.StopWatchBullet.Reset();
                clsTimers.GameStopWatch.StopWatchThrust.Reset();
                clsTimers.GameStopWatch.StopWatchRestart.Reset();
                clsTimers.GameStopWatch.StopWatchIdle.Restart();
            }

            StaticRock.acDocument = null;
            StaticRock.acDrawing = null;
            StaticRock.strDrawing = null;

            // Drawing-bound objects are invalid once the drawing is closed.
            StaticRock.lstEngineRock = null;
            StaticRock.lstBullets = null;
            StaticRock.lstExplode = null;
            StaticRock.lstShipDebris = null;
            StaticRock.lstBoundingBox?.Clear();
            StaticRock.engineShip = null;
            StaticRock.engineBackGround = null;
            StaticRock.engineScore = null;

            bolRestartButtonPressed = false;
            bolReset = false;
            bolInRestart = false;
            bolResumeAfterDrawingChange = false;
            bolTimersPausedForDrawing = false;

            btnStop.Content = "Pause";
        }

        // Updates idle FPS and advances or restarts the game loop while a drawing is active.
        private void OnIdle(object sender, EventArgs e)
        {
            UpdateIdleFps();

            if (!IsOriginalDrawingActive())
            {
                if (btnStop.Content.ToString() == "Pause")
                {
                    bolResumeAfterDrawingChange = true;
                    btnStop.Content = "Continue";
                }
                PauseHeartbeat();
                PauseForDrawingChange();
                StopThrustSound();
                clsGameGraphicsBackend.SuspendTransientDisplay();
                AsteroidsAIOverlay.Clear();
                return;
            }

            if (bolResumeAfterDrawingChange)
            {
                btnStop.Content = "Pause";
                bolResumeAfterDrawingChange = false;
                ResumeForDrawingChange();
                clsGameGraphicsBackend.RefreshTransientDisplay();
                AsteroidsAIController.DrawOverlay();
                Application.UpdateScreen();
            }

            bool heartbeatActive = false;
            bool gameActive = false;
            if (this.bolRestartButtonPressed)
            {
                PauseHeartbeat();
                StopThrustSound();
                RunReset();
            }
            else
            {
                if (clsExtension.IsDrawingValid())
                {
                    Document acDoc = Application.DocumentManager.MdiActiveDocument;

                    if (IsOriginalDrawingActive() &&
                        this.btnStop.Content.ToString() == "Pause" &&
                        StaticRock.lstEngineRock != null)
                    {
                        LoopRock();
                        gameActive = !bolRestartButtonPressed;
                        heartbeatActive = gameActive && StaticRock.lstEngineRock.Count > 0;
                    }
                }
                else
                {
                    this.btnStop.Content = "Continue";
                }
            }

            if (heartbeatActive)
                UpdateHeartbeat();
            else
                PauseHeartbeat();

            if (!gameActive)
                StopThrustSound();
        }

        // Reports whether the active document is the drawing where the game started.
        private static bool IsOriginalDrawingActive()
        {
            if (StaticRock.acDocument == null)
                return true;

            return clsExtension.IsDrawingValid() &&
                   string.Equals(Application.DocumentManager.MdiActiveDocument.Name,
                                 StaticRock.acDocument.Name, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsOriginalDatabaseOpen()
        {
            if (StaticRock.acDocument == null)
                return false;

            foreach (Document document in Application.DocumentManager)
            {
                if (string.Equals(document.Name, StaticRock.acDocument.Name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private void PauseForDrawingChange()
        {
            if (bolTimersPausedForDrawing)
                return;

            if (clsTimers.GameStopWatch != null)
            {
                idleTimerWasRunning = clsTimers.GameStopWatch.StopWatchIdle.IsRunning;
                hyperSpaceTimerWasRunning = clsTimers.GameStopWatch.StopWatchHyperSpace.IsRunning;
                shieldTimerWasRunning = clsTimers.GameStopWatch.StopWatchShield.IsRunning;
                bulletTimerWasRunning = clsTimers.GameStopWatch.StopWatchBullet.IsRunning;
                thrustTimerWasRunning = clsTimers.GameStopWatch.StopWatchThrust.IsRunning;
                restartTimerWasRunning = clsTimers.GameStopWatch.StopWatchRestart.IsRunning;

                clsTimers.GameStopWatch.StopWatchIdle.Stop();
                clsTimers.GameStopWatch.StopWatchHyperSpace.Stop();
                clsTimers.GameStopWatch.StopWatchShield.Stop();
                clsTimers.GameStopWatch.StopWatchBullet.Stop();
                clsTimers.GameStopWatch.StopWatchThrust.Stop();
                clsTimers.GameStopWatch.StopWatchRestart.Stop();
            }

            clsUpdateUFO.Pause();
            bolTimersPausedForDrawing = true;
        }

        private void ResumeForDrawingChange()
        {
            if (!bolTimersPausedForDrawing)
                return;

            if (clsTimers.GameStopWatch != null)
            {
                if (idleTimerWasRunning) clsTimers.GameStopWatch.StopWatchIdle.Start();
                if (hyperSpaceTimerWasRunning) clsTimers.GameStopWatch.StopWatchHyperSpace.Start();
                if (shieldTimerWasRunning) clsTimers.GameStopWatch.StopWatchShield.Start();
                if (bulletTimerWasRunning) clsTimers.GameStopWatch.StopWatchBullet.Start();
                if (thrustTimerWasRunning) clsTimers.GameStopWatch.StopWatchThrust.Start();
                if (restartTimerWasRunning) clsTimers.GameStopWatch.StopWatchRestart.Start();
            }

            clsUpdateUFO.Resume();
            bolTimersPausedForDrawing = false;
        }

        private static void StopThrustSound()
        {
            clsUpdateUFO.Pause();
            AsteroidsAIController.Pause();
            if (OperatingSystem.IsWindows())
            {
                clsSound.SetThrustActive(false);
                clsShieldSound.SetShieldActive(false);
                clsUFOSound.SetUFOActive(false, false);
            }
        }

        private void UpdateHeartbeat()
        {
            heartbeatStopwatch.Start();
            if (heartbeatTiming.TryGetBeat(heartbeatStopwatch.ElapsedMilliseconds, out bool highTone) &&
                OperatingSystem.IsWindows())
                clsSound.PlayHeartbeat(highTone);
        }

        private void PauseHeartbeat()
        {
            if (!heartbeatStopwatch.IsRunning)
                return;

            heartbeatStopwatch.Stop();
            if (OperatingSystem.IsWindows())
                clsSound.StopHeartbeat();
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
                AsteroidsAIOverlay.Clear();
                clsCreateEngineLevel clsCreateTest = new clsCreateEngineLevel();
                clsCreateTest.CreateGrid(bolReset);
                AsteroidsAIController.Reset();
                heartbeatStopwatch.Reset();
                heartbeatTiming.Reset();
                bolInRestart = false;
                clsTimers.GameStopWatch.StopWatchRestart.Reset();
                clsTimers.GameStopWatch.StopWatchIdle.Restart();
                bolReset = false;
                if (StaticRock.engineScore != null)
                    StaticRock.engineScore.bolReset = false;
                bolRestartButtonPressed = false;
            }
            this.IsEnabled = true;
        }

        private Boolean bolInRestart;

        // Runs the active game loop or delays and triggers its restart sequence.
        private void LoopRock()
        {
            if (StaticRock.lstEngineRock.Count > 0 || clsUpdateUFO.IsActive)
            {
                if (bolInRestart)
                {
                    bolInRestart = false;
                    clsTimers.GameStopWatch.StopWatchRestart.Reset();
                }
                Gameloop();
            }
            else
            {
                if (!bolInRestart)
                {
                    bolInRestart = true;
                    clsTimers.GameStopWatch.StopWatchRestart.Restart();
                }
                else
                {
                    Gameloop();
                    if (StaticRock.lstEngineRock.Count > 0 || clsUpdateUFO.IsActive)
                    {
                        bolInRestart = false;
                        clsTimers.GameStopWatch.StopWatchRestart.Reset();
                    }
                    // Wait 2 seconds to restart game
                    else if (2000 < GetRestartTime())
                    {
                        bolInRestart = false;
                        bolReset = false;
                        this.bolRestartButtonPressed = true;
                    }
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
            if (!IsOriginalDrawingActive())
                return;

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
            if (acDoc == null)
                return;

            if (StaticRock.acDocument == null)
            {
                StaticRock.acDocument = acDoc;
                StaticRock.acDrawing = acDoc.Database;
            }
            else if (!string.Equals(acDoc.Name, StaticRock.acDocument.Name, StringComparison.OrdinalIgnoreCase) &&
                     IsOriginalDatabaseOpen())
            {
                return;
            }
            else
            {
                StaticRock.acDocument = acDoc;
                StaticRock.acDrawing = acDoc.Database;
            }

            StaticRock.strDrawing = acDoc.Name;
            StaticRock.acDocument = acDoc;
            StaticRock.acDrawing = acDoc.Database;
            bolResumeAfterDrawingChange = false;
            if (bolTimersPausedForDrawing)
                ResumeForDrawingChange();
            btnStop.Content = "Pause";

            StopThrustSound();
            bolReset = true;
            bolRestartButtonPressed = true;
        }

        // Toggles the game loop between paused and active states.
        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            if (this.btnStop.Content.ToString() == "Pause")
            {
                this.btnStop.Content = "Continue";
                PauseHeartbeat();
                StopThrustSound();
            }
            else
                this.btnStop.Content = "Pause";
        }

        internal bool CanStartUFO()
        {
            return !bolRestartButtonPressed && IsOriginalDrawingActive() && clsExtension.IsDrawingValid() &&
                   btnStop.Content.ToString() == "Pause" && StaticRock.lstEngineRock != null &&
                   StaticRock.lstEngineRock.Count > 0 && StaticRock.engineShip != null &&
                   !clsUpdateUFO.IsActive && !clsUpdateUFO.IsSpawnPending;
        }

        internal void StartUFO(bool small)
        {
            if (!CanStartUFO())
            {
                MessageBox.Show("Start or resume a game in the active drawing and wait until no UFO is active before starting one.", "AutoRoids");
                return;
            }

            clsUpdateUFO.RequestSpawn(small);
        }

        // Applies a changed checkbox setting after initialization.
        private void chkBox_Checked(object sender, RoutedEventArgs e)
        {
            clsTextInput clsTextInput = new clsTextInput();
            clsTextInput.UpdateChecked(bolIsInitalized, sender);
        }

        private void RockOverlap_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!bolIsInitalized || cmbRockOverlap.SelectedIndex < 0 || cmbRockOverlap.SelectedIndex > 2)
                return;

            RockOverlapMode mode = (RockOverlapMode)cmbRockOverlap.SelectedIndex;
            new clsReg().SetRockOverlapMode(mode);
            StaticRock.rockOverlapMode = mode;
        }

        private void GameGraphicsBackend_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!bolIsInitalized || cmbGameGraphicsBackend.SelectedIndex < 0 || cmbGameGraphicsBackend.SelectedIndex > 1)
                return;

            bool transient = cmbGameGraphicsBackend.SelectedIndex == 1;
            clsGameGraphicsBackend.SetTransientMode(transient);
            new clsReg().SetGameGraphicsTransient(transient);
            StaticRock.bolTransientGraphics = transient;
            Application.UpdateScreen();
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
            if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1))
            {
                return;
            }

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