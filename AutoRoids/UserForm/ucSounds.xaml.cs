using AutoRoids.Common.Enum;
using AutoRoids.Sound;
using AutoRoids.UserFormCode;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AutoRoids.UserForm
{
    /// <summary>
    /// Interaction logic for ucSounds.xaml
    /// </summary>
    public partial class ucSounds : UserControl
    {
        private readonly bool isInitialized;

        public ucSounds()
        {
            InitializeComponent();

            clsReg settings = new clsReg();
            sldMasterVolume.Value = settings.GetMasterVolume();
            sldHeartbeatVolume.Value = settings.GetHeartbeatVolume();
            sldHeartbeatPitch.Value = settings.GetHeartbeatPitch();
            sldThrustVolume.Value = settings.GetThrustVolume();
            sldShieldVolume.Value = settings.GetShieldVolume();
            sldShieldPitch.Value = settings.GetShieldPitch();
            if (OperatingSystem.IsWindows())
                cmbShieldStyle.ItemsSource = clsShieldSound.StyleNames;
            else
                cmbShieldStyle.ItemsSource = Array.Empty<string>();
            cmbShieldStyle.SelectedIndex = settings.GetShieldStyle();
            sldUFOVolume.Value = settings.GetUFOVolume();
            sldBulletVolume.Value = settings.GetBulletVolume();
            sldDeathBlossomVolume.Value = settings.GetDeathBlossomVolume();
            sldExplosionVolume.Value = settings.GetExplosionVolume();
            sldExplosionClarity.Value = settings.GetExplosionClarity();
            sldExplosionPitch.Value = settings.GetExplosionPitch();

            ApplyMasterVolume((int)Math.Round(sldMasterVolume.Value));
            ApplyHeartbeatVolume((int)Math.Round(sldHeartbeatVolume.Value));
            ApplyHeartbeatPitch((int)Math.Round(sldHeartbeatPitch.Value));
            ApplyThrustVolume((int)Math.Round(sldThrustVolume.Value));
            ApplyShieldVolume((int)Math.Round(sldShieldVolume.Value));
            ApplyShieldPitch((int)Math.Round(sldShieldPitch.Value));
            if (OperatingSystem.IsWindows())
                clsShieldSound.SetShieldStyle(cmbShieldStyle.SelectedIndex);
            ApplyUFOVolume((int)Math.Round(sldUFOVolume.Value));
            ApplyBulletVolume((int)Math.Round(sldBulletVolume.Value));
            ApplyDeathBlossomVolume((int)Math.Round(sldDeathBlossomVolume.Value));
            ApplyExplosionVolume((int)Math.Round(sldExplosionVolume.Value));
            ApplyExplosionClarity((int)Math.Round(sldExplosionClarity.Value));
            ApplyExplosionPitch((int)Math.Round(sldExplosionPitch.Value));
            isInitialized = true;
        }

        private void Slider_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Up || e.Key == Key.Down ||
                e.Key == Key.Home || e.Key == Key.End || e.Key == Key.PageUp || e.Key == Key.PageDown)
                e.Handled = true;
        }

        private void sldMasterVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int volumePercent = (int)Math.Round(e.NewValue);
            ApplyMasterVolume(volumePercent);
            new clsReg().SetMasterVolume(volumePercent);
        }

        private void sldHeartbeatVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int volumePercent = (int)Math.Round(e.NewValue);
            ApplyHeartbeatVolume(volumePercent);
            new clsReg().SetHeartbeatVolume(volumePercent);
        }

        private void sldHeartbeatPitch_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int pitchPercent = (int)Math.Round(e.NewValue);
            ApplyHeartbeatPitch(pitchPercent);
            new clsReg().SetHeartbeatPitch(pitchPercent);
        }

        private void sldThrustVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int volumePercent = (int)Math.Round(e.NewValue);
            ApplyThrustVolume(volumePercent);
            new clsReg().SetThrustVolume(volumePercent);
        }

        private void sldShieldVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int volumePercent = (int)Math.Round(e.NewValue);
            ApplyShieldVolume(volumePercent);
            new clsReg().SetShieldVolume(volumePercent);
        }

        private void sldShieldPitch_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int pitchPercent = (int)Math.Round(e.NewValue);
            ApplyShieldPitch(pitchPercent);
            new clsReg().SetShieldPitch(pitchPercent);
        }

        private void cmbShieldStyle_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!isInitialized || cmbShieldStyle.SelectedIndex < 0)
                return;

            int style = cmbShieldStyle.SelectedIndex;
            if (OperatingSystem.IsWindows())
                clsShieldSound.SetShieldStyle(style);
            new clsReg().SetShieldStyle(style);
        }

        private void btnTestShield_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsShieldSound.PreviewShield();
        }

        private void sldUFOVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int volumePercent = (int)Math.Round(e.NewValue);
            ApplyUFOVolume(volumePercent);
            new clsReg().SetUFOVolume(volumePercent);
        }

        private void sldBulletVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int volumePercent = (int)Math.Round(e.NewValue);
            ApplyBulletVolume(volumePercent);
            new clsReg().SetBulletVolume(volumePercent);
        }

        private void sldDeathBlossomVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int volumePercent = (int)Math.Round(e.NewValue);
            ApplyDeathBlossomVolume(volumePercent);
            new clsReg().SetDeathBlossomVolume(volumePercent);
        }

        private void sldExplosionVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int volumePercent = (int)Math.Round(e.NewValue);
            ApplyExplosionVolume(volumePercent);
            new clsReg().SetExplosionVolume(volumePercent);
        }

        private void sldExplosionClarity_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int clarityPercent = (int)Math.Round(e.NewValue);
            ApplyExplosionClarity(clarityPercent);
            new clsReg().SetExplosionClarity(clarityPercent);
        }

        private void sldExplosionPitch_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!isInitialized)
                return;

            int pitchPercent = (int)Math.Round(e.NewValue);
            ApplyExplosionPitch(pitchPercent);
            new clsReg().SetExplosionPitch(pitchPercent);
        }

        private void btnTestHeartbeatLow_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsSound.PlayHeartbeat(false);
        }

        private void btnTestHeartbeatHigh_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsSound.PlayHeartbeat(true);
        }

        private void btnTestThrust_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsSound.PreviewThrust();
        }

        private void btnTestLargeUFO_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsUFOSound.PreviewUFO(false);
        }

        private void btnTestSmallUFO_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsUFOSound.PreviewUFO(true);
        }

        private void btnTestBullet_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsBulletSound.PlayBullet();
        }

        private void btnTestDeathBlossom_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsBulletSound.PlayDeathBlossom();
        }

        private void btnTestSmallExplosion_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsExplosionSound.PlayRockExplosion(enumSize.Small);
        }

        private void btnTestExplosion_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsExplosionSound.PlayRockExplosion(enumSize.Medium);
        }

        private void btnTestLargeExplosion_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsExplosionSound.PlayRockExplosion(enumSize.Large);
        }

        private void btnTestExtraLife_Click(object sender, RoutedEventArgs e)
        {
            if (OperatingSystem.IsWindows())
                clsSound.PlayExtraLife();
        }

        private void ApplyMasterVolume(int volumePercent)
        {
            if (OperatingSystem.IsWindows())
                clsSound.SetMasterVolume(volumePercent);

            lblMasterVolume.Text = $"Master volume: {volumePercent}%";
        }

        private void ApplyHeartbeatVolume(int volumePercent)
        {
            if (OperatingSystem.IsWindows())
                clsSound.SetHeartbeatVolume(volumePercent);

            lblHeartbeatVolume.Text = $"Heartbeat volume: {volumePercent}%";
        }

        private void ApplyHeartbeatPitch(int pitchPercent)
        {
            if (OperatingSystem.IsWindows())
                clsSound.SetHeartbeatPitch(pitchPercent);

            lblHeartbeatPitch.Text = $"Heartbeat pitch: {pitchPercent}%";
        }

        private void ApplyThrustVolume(int volumePercent)
        {
            if (OperatingSystem.IsWindows())
                clsSound.SetThrustVolume(volumePercent);

            lblThrustVolume.Text = $"Thrust volume: {volumePercent}%";
        }

        private void ApplyShieldVolume(int volumePercent)
        {
            if (OperatingSystem.IsWindows())
                clsShieldSound.SetShieldVolume(volumePercent);

            lblShieldVolume.Text = $"Shield volume: {volumePercent}%";
        }

        private void ApplyShieldPitch(int pitchPercent)
        {
            if (OperatingSystem.IsWindows())
                clsShieldSound.SetShieldPitch(pitchPercent);

            lblShieldPitch.Text = $"Shield pitch: {pitchPercent}%";
        }

        private void ApplyUFOVolume(int volumePercent)
        {
            if (OperatingSystem.IsWindows())
                clsUFOSound.SetUFOVolume(volumePercent);

            lblUFOVolume.Text = $"UFO volume: {volumePercent}%";
        }

        private void ApplyBulletVolume(int volumePercent)
        {
            if (OperatingSystem.IsWindows())
                clsBulletSound.SetBulletVolume(volumePercent);

            lblBulletVolume.Text = $"Bullet volume: {volumePercent}%";
        }

        private void ApplyDeathBlossomVolume(int volumePercent)
        {
            if (OperatingSystem.IsWindows())
                clsBulletSound.SetDeathBlossomVolume(volumePercent);

            lblDeathBlossomVolume.Text = $"Death blossom volume: {volumePercent}%";
        }

        private void ApplyExplosionVolume(int volumePercent)
        {
            if (OperatingSystem.IsWindows())
                clsExplosionSound.SetExplosionVolume(volumePercent);

            lblExplosionVolume.Text = $"Explosion volume: {volumePercent}%";
        }

        private void ApplyExplosionClarity(int clarityPercent)
        {
            if (OperatingSystem.IsWindows())
                clsExplosionSound.SetExplosionClarity(clarityPercent);

            lblExplosionClarity.Text = $"Explosion clarity: {clarityPercent}%";
        }

        private void ApplyExplosionPitch(int pitchPercent)
        {
            if (OperatingSystem.IsWindows())
                clsExplosionSound.SetExplosionPitch(pitchPercent);

            lblExplosionPitch.Text = $"Explosion pitch: {pitchPercent}%";
        }
    }
}
