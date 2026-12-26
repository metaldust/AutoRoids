using AutoRoids.AI;
using AutoRoids.Common.Static;
using AutoRoids.UserFormCode;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.UserForm
{
    public partial class ucAI : UserControl
    {
        private readonly Stopwatch debugStopwatch = Stopwatch.StartNew();
        private readonly clsReg settings = new clsReg();
        private bool initialized;

        public ucAI()
        {
            InitializeComponent();
            chkAutonomousPlayer.IsChecked = settings.GetAIEnabled();
            chkAICenter.IsChecked = settings.GetAICenterOnUfo();
            chkFastCenterReturn.IsChecked = settings.GetAIFastCenterReturn();
            chkConserveAmmo.IsChecked = settings.GetAIConserveAmmo();
            chkPrioritizeSmallRocks.IsChecked = settings.GetAIPrioritizeSmallRocks();
            chkAIOverlay.IsChecked = settings.GetAIOverlay();
            cmbAIOverlayBackend.SelectedIndex = settings.GetAIOverlayTransient() ? 1 : 0;
            AsteroidsAIOverlay.SetTransientMode(settings.GetAIOverlayTransient());
            chkDesiredDirection.IsChecked = settings.GetAIDesiredDirection();
            chkTargetTracking.IsChecked = settings.GetAITargetTracking();
            chkBulletIntersections.IsChecked = settings.GetAIBulletIntersections();
            chkBulletFiringLine.IsChecked = settings.GetAIBulletFiringLine();
            chkTargetInterceptMotion.IsChecked = settings.GetAITargetInterceptMotion();
            chkThreatIntersections.IsChecked = settings.GetAIThreatIntersections();
            chkDangerZones.IsChecked = settings.GetAIDangerZones();
            chkMotionTrails.IsChecked = settings.GetAIMotionTrails();
            chkCenterRings.IsChecked = settings.GetAICenterRings();
            chkEscapeAlternatives.IsChecked = settings.GetAIEscapeAlternatives();
            chkVelocityArrows.IsChecked = settings.GetAIVelocityArrows();
            chkTargetRankings.IsChecked = settings.GetAITargetRankings();
            chkEmergencyStatus.IsChecked = settings.GetAIEmergencyStatus();
            chkAIDebug.IsChecked = settings.GetAIDebug();
            AsteroidsAIController.Enabled = chkAutonomousPlayer.IsChecked == true;
            AsteroidsAIController.Configuration.PreferScreenCenter = chkAICenter.IsChecked == true;
            AsteroidsAIController.Configuration.FastCenterReturn = chkFastCenterReturn.IsChecked == true;
            AsteroidsAIController.Configuration.ConserveAmmo = chkConserveAmmo.IsChecked == true;
            AsteroidsAIController.Configuration.PrioritizeSmallRocks = chkPrioritizeSmallRocks.IsChecked == true;
            AsteroidsAIController.DebugEnabled = chkAIDebug.IsChecked == true;
            ApplyOverlaySettings();
            initialized = true;
            UpdateDebug(true);
        }

        private void Control_Loaded(object sender, RoutedEventArgs e)
        {
            Application.Idle -= OnIdle;
            Application.Idle += OnIdle;
            UpdateDebug(true);
        }

        private void Control_Unloaded(object sender, RoutedEventArgs e)
        {
            Application.Idle -= OnIdle;
        }

        private void OnIdle(object sender, EventArgs e)
        {
            UpdateDebug();
        }

        private void AutonomousPlayer_Changed(object sender, RoutedEventArgs e)
        {
            if (!initialized) return;
            AsteroidsAIController.Enabled = chkAutonomousPlayer.IsChecked == true;
            settings.SetAIEnabled(AsteroidsAIController.Enabled);
            AsteroidsAIController.Reset();
            AsteroidsAIOverlay.Clear();
            Application.UpdateScreen();
            UpdateDebug(true);
        }

        private void Center_Changed(object sender, RoutedEventArgs e)
        {
            if (!initialized) return;
            AsteroidsAIController.Configuration.PreferScreenCenter = chkAICenter.IsChecked == true;
            settings.SetAICenterOnUfo(AsteroidsAIController.Configuration.PreferScreenCenter);
            RefreshOverlay();
        }

        private void FastCenterReturn_Changed(object sender, RoutedEventArgs e)
        {
            if (!initialized) return;
            AsteroidsAIController.Configuration.FastCenterReturn = chkFastCenterReturn.IsChecked == true;
            settings.SetAIFastCenterReturn(AsteroidsAIController.Configuration.FastCenterReturn);
        }

        private void ConserveAmmo_Changed(object sender, RoutedEventArgs e)
        {
            if (!initialized) return;
            AsteroidsAIController.Configuration.ConserveAmmo = chkConserveAmmo.IsChecked == true;
            settings.SetAIConserveAmmo(AsteroidsAIController.Configuration.ConserveAmmo);
        }

        private void PrioritizeSmallRocks_Changed(object sender, RoutedEventArgs e)
        {
            if (!initialized) return;
            AsteroidsAIController.Configuration.PrioritizeSmallRocks = chkPrioritizeSmallRocks.IsChecked == true;
            settings.SetAIPrioritizeSmallRocks(AsteroidsAIController.Configuration.PrioritizeSmallRocks);
        }

        private void OverlayBackend_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!initialized || cmbAIOverlayBackend.SelectedIndex < 0 || cmbAIOverlayBackend.SelectedIndex > 1)
                return;

            bool transient = cmbAIOverlayBackend.SelectedIndex == 1;
            AsteroidsAIOverlay.SetTransientMode(transient);
            settings.SetAIOverlayTransient(transient);
            RefreshOverlay();
        }

        private void Overlay_Changed(object sender, RoutedEventArgs e)
        {
            if (!initialized) return;
            ApplyOverlaySettings();
            settings.SetAIOverlay(AsteroidsAIController.OverlayEnabled);
            settings.SetAIDesiredDirection(AsteroidsAIController.DesiredDirectionEnabled);
            settings.SetAITargetTracking(AsteroidsAIController.TargetTrackingEnabled);
            settings.SetAIBulletIntersections(AsteroidsAIController.BulletIntersectionsEnabled);
            settings.SetAIBulletFiringLine(AsteroidsAIController.BulletFiringLineEnabled);
            settings.SetAITargetInterceptMotion(AsteroidsAIController.TargetInterceptMotionEnabled);
            settings.SetAIThreatIntersections(AsteroidsAIController.ThreatIntersectionsEnabled);
            settings.SetAIDangerZones(AsteroidsAIController.DangerZonesEnabled);
            settings.SetAIMotionTrails(AsteroidsAIController.MotionTrailsEnabled);
            settings.SetAICenterRings(AsteroidsAIController.CenterRingsEnabled);
            settings.SetAIEscapeAlternatives(AsteroidsAIController.EscapeAlternativesEnabled);
            settings.SetAIVelocityArrows(AsteroidsAIController.VelocityArrowsEnabled);
            settings.SetAITargetRankings(AsteroidsAIController.TargetRankingsEnabled);
            settings.SetAIEmergencyStatus(AsteroidsAIController.EmergencyStatusEnabled);
            RefreshOverlay();
        }

        private void ApplyOverlaySettings()
        {
            AsteroidsAIController.OverlayEnabled = chkAIOverlay.IsChecked == true;
            AsteroidsAIController.DesiredDirectionEnabled = chkDesiredDirection.IsChecked == true;
            AsteroidsAIController.TargetTrackingEnabled = chkTargetTracking.IsChecked == true;
            AsteroidsAIController.BulletIntersectionsEnabled = chkBulletIntersections.IsChecked == true;
            AsteroidsAIController.BulletFiringLineEnabled = chkBulletFiringLine.IsChecked == true;
            AsteroidsAIController.TargetInterceptMotionEnabled = chkTargetInterceptMotion.IsChecked == true;
            AsteroidsAIController.ThreatIntersectionsEnabled = chkThreatIntersections.IsChecked == true;
            AsteroidsAIController.DangerZonesEnabled = chkDangerZones.IsChecked == true;
            AsteroidsAIController.MotionTrailsEnabled = chkMotionTrails.IsChecked == true;
            AsteroidsAIController.CenterRingsEnabled = chkCenterRings.IsChecked == true;
            AsteroidsAIController.EscapeAlternativesEnabled = chkEscapeAlternatives.IsChecked == true;
            AsteroidsAIController.VelocityArrowsEnabled = chkVelocityArrows.IsChecked == true;
            AsteroidsAIController.TargetRankingsEnabled = chkTargetRankings.IsChecked == true;
            AsteroidsAIController.EmergencyStatusEnabled = chkEmergencyStatus.IsChecked == true;
        }

        private static void RefreshOverlay()
        {
            AsteroidsAIController.DrawOverlay();
            Application.UpdateScreen();
        }

        private void Debug_Changed(object sender, RoutedEventArgs e)
        {
            if (!initialized) return;
            AsteroidsAIController.DebugEnabled = chkAIDebug.IsChecked == true;
            settings.SetAIDebug(AsteroidsAIController.DebugEnabled);
            UpdateDebug(true);
        }

        private void UpdateDebug(bool force = false)
        {
            if (!initialized) return;
            txtAIDebug.Visibility = chkAIDebug.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            if (!force && debugStopwatch.ElapsedMilliseconds < 250) return;
            debugStopwatch.Restart();
            if (chkAIDebug.IsChecked == true)
                txtAIDebug.Text = AsteroidsAIController.Enabled ? AsteroidsAIController.GetDebugText() : "AI disabled";
        }
    }
}
