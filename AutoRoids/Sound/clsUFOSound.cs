using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Diagnostics;
using System.Runtime.Versioning;

namespace AutoRoids.Sound
{
    [SupportedOSPlatform("windows")]
    internal static class clsUFOSound
    {
        private static int ufoVolumePercent = 100;
        private static WaveOutEvent ufoPlayer;
        private static UFOSampleProvider ufoSource;
        private static VolumeSampleProvider ufoVolume;

        // Refreshes UFO volume from the master volume.
        internal static void UpdateMasterVolume()
        {
            if (ufoVolume != null)
                ufoVolume.Volume = clsSound.EffectiveVolume(ufoVolumePercent);
        }

        // Sets and applies the UFO sound volume.
        internal static void SetUFOVolume(int volumePercent)
        {
            lock (clsSound.SyncRoot)
            {
                ufoVolumePercent = Math.Clamp(volumePercent, 0, 100);
                UpdateMasterVolume();
            }
        }

        // Enables the matching UFO sound for the active UFO size.
        internal static void SetUFOActive(bool active, bool small)
        {
            lock (clsSound.SyncRoot)
            {
                if (ufoPlayer == null && active)
                {
                    UFOSampleProvider source = new UFOSampleProvider();
                    VolumeSampleProvider volume = new VolumeSampleProvider(source) { Volume = clsSound.EffectiveVolume(ufoVolumePercent) };
                    WaveOutEvent player = new WaveOutEvent { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("UFO audio playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(volume));
                    ufoSource = source;
                    ufoVolume = volume;
                    ufoPlayer = player;
                }
                if (ufoPlayer != null)
                {
                    ufoSource.Small = small;
                    ufoSource.Active = active;
                    if (active && ufoPlayer.PlaybackState != PlaybackState.Playing)
                        ufoPlayer.Play();
                }
            }
        }

        internal static void PreviewUFO(bool small)
        {
            lock (clsSound.SyncRoot)
                clsSound.PlayPreview(new UFOSampleProvider { Active = true, Small = small }, ufoVolumePercent);
        }

        private sealed class UFOSampleProvider : ISampleProvider
        {
            private const int SampleRate = 22050;
            private volatile bool active;
            private volatile bool small;
            private double phase;
            private double modulation;
            private float amplitude;

            internal bool Active { set => active = value; }
            internal bool Small { set => small = value; }
            public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 1);

            // Synthesizes the active or small UFO tone into the output buffer.
            public int Read(float[] buffer, int offset, int count)
            {
                for (int i = offset; i < offset + count; i++)
                {
                    amplitude = active ? Math.Min(1f, amplitude + 1f / 220) : Math.Max(0f, amplitude - 1f / 220);
                    double frequency = (small ? 500 : 250) + 35 * Math.Sin(modulation);
                    buffer[i] = (float)(Math.Sin(phase) * amplitude * 0.3);
                    phase = (phase + 2 * Math.PI * frequency / SampleRate) % (2 * Math.PI);
                    modulation = (modulation + 2 * Math.PI * 8 / SampleRate) % (2 * Math.PI);
                }
                return count;
            }
        }
    }
}
