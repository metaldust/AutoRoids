using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.Versioning;

namespace AutoRoids.Sound
{
    [SupportedOSPlatform("windows")]
    internal static class clsShieldSound
    {
        private static int shieldVolumePercent = 100;
        private static int shieldPitchPercent = 100;
        private static int shieldStyle;
        private static WaveOutEvent shieldPlayer;
        private static ShieldSampleProvider shieldSource;
        private static VolumeSampleProvider shieldVolume;
        private static WaveOutEvent previewPlayer;
        private static MixingSampleProvider previewMixer;
        private static VolumeSampleProvider previewVolume;

        private readonly record struct ShieldStyle(string Name, double FrequencyScale, double ShimmerDepth,
                                                   double SecondHarmonic, double ThirdHarmonic,
                                                   double PulseDepth, double ShimmerRate);

        private static readonly ShieldStyle[] Styles =
        {
            new("Energy field", 1.00, 0.70, 0.25, 0.15, 0.12, 32),
            new("Deep reactor", 0.55, 0.25, 0.45, 0.08, 0.07, 12),
            new("Ion pulse", 1.15, 1.10, 0.15, 0.08, 0.40, 24),
            new("Plasma", 0.85, 1.70, 0.35, 0.10, 0.18, 55),
            new("Phase shift", 1.35, 2.10, 0.08, 0.08, 0.10, 18),
            new("Quantum", 1.65, 1.20, 0.08, 0.25, 0.25, 72),
            new("Force field", 0.70, 0.40, 0.55, 0.25, 0.28, 38),
            new("Resonance", 1.00, 0.15, 0.55, 0.35, 0.05, 8),
            new("Warp field", 0.80, 2.60, 0.10, 0.20, 0.35, 90),
            new("Electric aura", 1.25, 1.80, 0.45, 0.30, 0.20, 120)
        };

        internal static IReadOnlyList<string> StyleNames { get; } = Array.AsReadOnly(Array.ConvertAll(Styles, item => item.Name));

        // Refreshes shield and preview volumes from the master volume.
        internal static void UpdateMasterVolume()
        {
            if (shieldVolume != null)
                shieldVolume.Volume = clsSound.EffectiveVolume(shieldVolumePercent);
            if (previewVolume != null)
                previewVolume.Volume = clsSound.EffectiveVolume(shieldVolumePercent);
        }

        // Sets and applies the shield volume.
        internal static void SetShieldVolume(int volumePercent)
        {
            lock (clsSound.SyncRoot)
            {
                shieldVolumePercent = Math.Clamp(volumePercent, 0, 100);
                UpdateMasterVolume();
            }
        }

        // Sets the pitch used by active and preview shield sounds.
        internal static void SetShieldPitch(int pitchPercent)
        {
            lock (clsSound.SyncRoot)
            {
                shieldPitchPercent = Math.Clamp(pitchPercent, 50, 200);
                if (shieldSource != null)
                    shieldSource.PitchPercent = shieldPitchPercent;
            }
        }

        // Selects a shield synthesis style by index.
        internal static void SetShieldStyle(int style)
        {
            if (style < 0 || style >= StyleNames.Count)
                throw new ArgumentOutOfRangeException(nameof(style));

            lock (clsSound.SyncRoot)
            {
                shieldStyle = style;
                if (shieldSource != null)
                    shieldSource.Style = style;
            }
        }

        // Starts a short preview of the selected shield sound style.
        internal static void PreviewShield()
        {
            lock (clsSound.SyncRoot)
            {
                if (previewPlayer == null)
                {
                    MixingSampleProvider mixer = new(WaveFormat.CreateIeeeFloatWaveFormat(22050, 1)) { ReadFully = true };
                    VolumeSampleProvider volume = new(mixer) { Volume = clsSound.EffectiveVolume(shieldVolumePercent) };
                    WaveOutEvent player = new() { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("Shield preview playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(volume));
                    previewMixer = mixer;
                    previewVolume = volume;
                    previewPlayer = player;
                }

                previewMixer.RemoveAllMixerInputs();
                previewMixer.AddMixerInput(new ShieldPreviewProvider(shieldPitchPercent, shieldStyle));
                previewPlayer.Play();
            }
        }

        // Enables or disables the active shield sound.
        internal static void SetShieldActive(bool active)
        {
            lock (clsSound.SyncRoot)
            {
                if (shieldPlayer == null && active)
                {
                    ShieldSampleProvider source = new ShieldSampleProvider { PitchPercent = shieldPitchPercent, Style = shieldStyle };
                    VolumeSampleProvider volume = new VolumeSampleProvider(source) { Volume = clsSound.EffectiveVolume(shieldVolumePercent) };
                    WaveOutEvent player = new WaveOutEvent { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("Shield audio playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(volume));
                    shieldSource = source;
                    shieldVolume = volume;
                    shieldPlayer = player;
                }

                if (shieldPlayer != null)
                {
                    shieldSource.Active = active;
                    if (active && shieldPlayer.PlaybackState != PlaybackState.Playing)
                        shieldPlayer.Play();
                }
            }
        }

        private sealed class ShieldPreviewProvider : ISampleProvider
        {
            private const int ActiveSamples = 22050 * 4 / 5;
            private const int TotalSamples = 22050;
            private readonly ShieldSampleProvider source;
            private int position;

            internal ShieldPreviewProvider(int pitchPercent, int style)
            {
                source = new ShieldSampleProvider { PitchPercent = pitchPercent, Style = style, Active = true };
            }

            public WaveFormat WaveFormat => source.WaveFormat;

            // Copies a preview interval from the shield provider to the requested buffer.
            public int Read(float[] buffer, int offset, int count)
            {
                int written = 0;
                while (written < count && position < TotalSamples)
                {
                    source.Active = position < ActiveSamples;
                    int boundary = source.Active ? ActiveSamples : TotalSamples;
                    int length = Math.Min(count - written, boundary - position);
                    source.Read(buffer, offset + written, length);
                    position += length;
                    written += length;
                }
                return written;
            }
        }

        internal sealed class ShieldSampleProvider : ISampleProvider
        {
            private const int SampleRate = 22050;
            private const float PowerStep = 1f / (SampleRate * 0.15f);
            private volatile bool active;
            private volatile int pitchPercent = 100;
            private volatile int style;
            private float power;
            private double phase;
            private double modulation;
            private double shimmerPhase;
            private double frequencyScale = 1;
            private double shimmerDepth = 0.7;
            private double secondHarmonic = 0.25;
            private double thirdHarmonic = 0.15;
            private double pulseDepth = 0.12;
            private double shimmerRate = 32;

            internal bool Active { get => active; set => active = value; }
            internal int PitchPercent { set => pitchPercent = value; }
            internal int Style { set => style = value; }
            public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 1);

            // Synthesizes the selected shield waveform into the output buffer.
            public int Read(float[] buffer, int offset, int count)
            {
                ShieldStyle target = Styles[style];
                for (int i = offset; i < offset + count; i++)
                {
                    // Smooth changes to avoid clicks when switching styles during playback.
                    frequencyScale += (target.FrequencyScale - frequencyScale) * 0.002;
                    shimmerDepth += (target.ShimmerDepth - shimmerDepth) * 0.002;
                    secondHarmonic += (target.SecondHarmonic - secondHarmonic) * 0.002;
                    thirdHarmonic += (target.ThirdHarmonic - thirdHarmonic) * 0.002;
                    pulseDepth += (target.PulseDepth - pulseDepth) * 0.002;
                    shimmerRate += (target.ShimmerRate - shimmerRate) * 0.002;
                    power = active ? Math.Min(1f, power + PowerStep) : Math.Max(0f, power - PowerStep);
                    double frequency = (90 + 150 * power + 4 * Math.Sin(modulation)) * frequencyScale * pitchPercent / 100.0;
                    double shimmer = Math.Sin(shimmerPhase);
                    double hum = Math.Sin(phase + shimmerDepth * shimmer) +
                                 secondHarmonic * Math.Sin(2 * phase + 0.25 * shimmer) +
                                 thirdHarmonic * Math.Sin(3 * phase);
                    double pulse = 1 - pulseDepth + pulseDepth * Math.Sin(modulation);
                    buffer[i] = (float)(hum * power * pulse * 0.22);
                    phase = (phase + 2 * Math.PI * frequency / SampleRate) % (2 * Math.PI);
                    modulation = (modulation + 2 * Math.PI * 3 / SampleRate) % (2 * Math.PI);
                    shimmerPhase = (shimmerPhase + 2 * Math.PI * shimmerRate / SampleRate) % (2 * Math.PI);
                }
                return count;
            }
        }
    }
}
