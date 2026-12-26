using AutoRoids.Common.Static;
using AutoRoids.GameBuild.UFO;
using AutoRoids.UserFormCode;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.UserForm
{
    public partial class ucUFORespawn : UserControl
    {
        private readonly Stopwatch countdownStopwatch = Stopwatch.StartNew();
        private readonly clsReg settings = new clsReg();
        private readonly ucAutoRoids game;

        public ucUFORespawn() : this(null)
        {
        }

        internal ucUFORespawn(ucAutoRoids game)
        {
            this.game = game;
            InitializeComponent();
            txtUFORespawn.txtNum.Text = clsUpdateUFO.RespawnSeconds.ToString();
            txtUFORespawn.txtNum.TextChanged += UFORespawn_TextChanged;
            txtUFORespawn.txtNum.LostKeyboardFocus += UFORespawn_LostFocus;
            txtUFOSpawnCount.txtNum.Text = clsUpdateUFO.SpawnCount.ToString();
            txtUFOSpawnCount.txtNum.TextChanged += UFOSpawnCount_TextChanged;
            txtUFOSpawnCount.txtNum.LostKeyboardFocus += UFOSpawnCount_LostFocus;
            UpdateUFOCountdown();
        }

        private void Control_Loaded(object sender, RoutedEventArgs e)
        {
            Application.Idle -= OnIdle;
            Application.Idle += OnIdle;
            UpdateUFOButtons();
            UpdateUFOCountdown();
        }

        private void Control_Unloaded(object sender, RoutedEventArgs e)
        {
            Application.Idle -= OnIdle;
        }

        private void OnIdle(object sender, EventArgs e)
        {
            UpdateUFOButtons();
            if (countdownStopwatch.ElapsedMilliseconds < 250) return;
            countdownStopwatch.Restart();
            UpdateUFOCountdown();
        }

        private void UpdateUFOButtons()
        {
            bool enabled = game != null && game.CanStartUFO();
            btnLargeUFO.IsEnabled = enabled;
            btnSmallUFO.IsEnabled = enabled;
        }

        private void btnLargeUFO_Click(object sender, RoutedEventArgs e)
        {
            game.StartUFO(false);
            UpdateUFOButtons();
            UpdateUFOCountdown();
        }

        private void btnSmallUFO_Click(object sender, RoutedEventArgs e)
        {
            game.StartUFO(true);
            UpdateUFOButtons();
            UpdateUFOCountdown();
        }

        private static bool IsValidRespawnInterval(string text, out int seconds)
        {
            return int.TryParse(text, out seconds) &&
                   seconds >= clsUFOSpawnTimer.MinimumSeconds && seconds <= clsUFOSpawnTimer.MaximumSeconds;
        }

        private void UFORespawn_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsValidRespawnInterval(txtUFORespawn.txtNum.Text, out int seconds))
            {
                txtUFORespawnError.Text = "Enter a whole number from 1 to 3600 seconds.";
                txtUFORespawnError.Visibility = Visibility.Visible;
                return;
            }

            settings.SetUFORespawnSeconds(seconds);
            clsUpdateUFO.RespawnSeconds = seconds;
            txtUFORespawnError.Visibility = Visibility.Collapsed;
            UpdateUFOCountdown();
        }

        private void UFORespawn_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!IsValidRespawnInterval(txtUFORespawn.txtNum.Text, out _))
                txtUFORespawn.txtNum.Text = clsUpdateUFO.RespawnSeconds.ToString();
        }

        private static bool IsValidUFOSpawnCount(string text, out int count)
        {
            return int.TryParse(text, out count) &&
                   count >= clsUpdateUFO.MinimumSpawnCount && count <= clsUpdateUFO.MaximumSpawnCount;
        }

        private void UFOSpawnCount_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsValidUFOSpawnCount(txtUFOSpawnCount.txtNum.Text, out int count))
            {
                txtUFOSpawnCountError.Text = "Enter a whole number from 1 to 10 UFOs.";
                txtUFOSpawnCountError.Visibility = Visibility.Visible;
                return;
            }

            settings.SetUFOSpawnCount(count);
            clsUpdateUFO.SpawnCount = count;
            txtUFOSpawnCountError.Visibility = Visibility.Collapsed;
        }

        private void UFOSpawnCount_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!IsValidUFOSpawnCount(txtUFOSpawnCount.txtNum.Text, out _))
                txtUFOSpawnCount.txtNum.Text = clsUpdateUFO.SpawnCount.ToString();
        }

        private void UpdateUFOCountdown()
        {
            if (StaticRock.acDocument == null || StaticRock.lstEngineRock == null)
                txtUFOCountdown.Text = "Next UFO: start a game";
            else if (clsUpdateUFO.IsSpawnPending)
                txtUFOCountdown.Text = "Next UFO: requested";
            else if (clsUpdateUFO.IsActive)
            {
                string activeCount = $"{clsUpdateUFO.ActiveCount} UFO{(clsUpdateUFO.ActiveCount == 1 ? "" : "s")} active";
                txtUFOCountdown.Text = clsUpdateUFO.IsTimerRunning ? $"Next UFO: {activeCount}" : $"Next UFO: {activeCount} (paused)";
            }
            else if (StaticRock.lstEngineRock.Count == 0)
                txtUFOCountdown.Text = "Next UFO: waiting for rocks";
            else
            {
                double seconds = Math.Ceiling(clsUpdateUFO.SecondsUntilSpawn * 10) / 10;
                string paused = clsUpdateUFO.IsTimerRunning ? "" : " (paused)";
                txtUFOCountdown.Text = $"Next UFO: {seconds:0.0} seconds{paused}";
            }
        }
    }
}
