using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.Versioning;
using System.Text;

namespace AutoRoids.Sound
{
    [SupportedOSPlatform("windows")]
    internal static class clsSound
    {
        private static readonly byte[] ExtraLifeWav = CreateExtraLifeWav();
        internal static readonly object SyncRoot = new();
        private static int masterVolumePercent = 100;
        private static WaveOutEvent extraLifePlayer;
        private static MixingSampleProvider extraLifeMixer;
        private static VolumeSampleProvider extraLifeVolume;
        private static byte[] HeartbeatLowWav = CreateHeartbeatWav(55.0);
        private static byte[] HeartbeatHighWav = CreateHeartbeatWav(73.0);
        private static int heartbeatVolumePercent = 100;
        private static int heartbeatPitchPercent = 100;
        private static WaveOutEvent heartbeatPlayer;
        private static MixingSampleProvider heartbeatMixer;
        private static VolumeSampleProvider heartbeatVolume;
        private static int thrustVolumePercent = 100;
        private static WaveOutEvent thrustPlayer;
        private static ThrustSampleProvider thrustSource;
        private static VolumeSampleProvider thrustVolume;
        private static WaveOutEvent previewPlayer;
        private static MixingSampleProvider previewMixer;
        private static VolumeSampleProvider previewVolume;
        private static int previewVolumePercent;

        // Combines a channel volume percentage with the master volume percentage.
        internal static float EffectiveVolume(int volumePercent)
        {
            return volumePercent * masterVolumePercent / 10000f;
        }

        // Sets the master volume and refreshes all active channel providers.
        internal static void SetMasterVolume(int volumePercent)
        {
            lock (SyncRoot)
            {
                masterVolumePercent = Math.Clamp(volumePercent, 0, 100);
                if (extraLifeVolume != null)
                    extraLifeVolume.Volume = masterVolumePercent / 100f;
                if (heartbeatVolume != null)
                    heartbeatVolume.Volume = EffectiveVolume(heartbeatVolumePercent);
                if (thrustVolume != null)
                    thrustVolume.Volume = EffectiveVolume(thrustVolumePercent);
                if (previewVolume != null)
                    previewVolume.Volume = EffectiveVolume(previewVolumePercent);
                clsBulletSound.UpdateMasterVolume();
                clsExplosionSound.UpdateMasterVolume();
                clsUFOSound.UpdateMasterVolume();
                clsShieldSound.UpdateMasterVolume();
            }
        }

        // Sets and applies the thrust sound volume.
        internal static void SetThrustVolume(int volumePercent)
        {
            if (!OperatingSystem.IsWindows())
                return;

            lock (SyncRoot)
            {
                thrustVolumePercent = Math.Clamp(volumePercent, 0, 100);
                if (thrustVolume != null)
                    thrustVolume.Volume = EffectiveVolume(thrustVolumePercent);
            }
        }

        // Enables or disables the continuous thrust sound.
        internal static void SetThrustActive(bool active)
        {
            if (!OperatingSystem.IsWindows())
                return;

            lock (SyncRoot)
            {
                if (thrustPlayer == null && active)
                {
                    ThrustSampleProvider source = new ThrustSampleProvider();
                    VolumeSampleProvider volume = new VolumeSampleProvider(source) { Volume = EffectiveVolume(thrustVolumePercent) };
                    WaveOutEvent player = new WaveOutEvent { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("Thrust audio playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(volume));
                    thrustSource = source;
                    thrustVolume = volume;
                    thrustPlayer = player;
                }

                if (thrustPlayer != null)
                {
                    thrustSource.Active = active;
                    if (active && thrustPlayer.PlaybackState != PlaybackState.Playing)
                        thrustPlayer.Play();
                }
            }
        }

        internal static void PreviewThrust()
        {
            lock (SyncRoot)
                PlayPreview(new ThrustSampleProvider { Active = true }, thrustVolumePercent);
        }

        // Preview a private source without changing the continuous gameplay channel.
        internal static void PlayPreview(ISampleProvider source, int volumePercent)
        {
            lock (SyncRoot)
            {
                if (previewPlayer == null)
                {
                    MixingSampleProvider mixer = new(WaveFormat.CreateIeeeFloatWaveFormat(22050, 1)) { ReadFully = true };
                    VolumeSampleProvider volume = new(mixer);
                    WaveOutEvent player = new() { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("Sound preview playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(volume));
                    previewMixer = mixer;
                    previewVolume = volume;
                    previewPlayer = player;
                }
                previewVolumePercent = volumePercent;
                previewVolume.Volume = EffectiveVolume(volumePercent);
                previewMixer.RemoveAllMixerInputs();
                previewMixer.AddMixerInput(new OffsetSampleProvider(source) { Take = TimeSpan.FromSeconds(1) });
                previewPlayer.Play();
            }
        }

        // Sets and applies the heartbeat volume.
        internal static void SetHeartbeatVolume(int volumePercent)
        {
            if (!OperatingSystem.IsWindows())
                return;

            lock (SyncRoot)
            {
                heartbeatVolumePercent = Math.Clamp(volumePercent, 0, 100);
                if (heartbeatVolume != null)
                    heartbeatVolume.Volume = EffectiveVolume(heartbeatVolumePercent);
            }
        }

        // Rebuilds heartbeat samples with the requested pitch.
        internal static void SetHeartbeatPitch(int pitchPercent)
        {
            if (!OperatingSystem.IsWindows())
                return;

            pitchPercent = Math.Clamp(pitchPercent, 50, 200);
            lock (SyncRoot)
            {
                if (heartbeatPitchPercent == pitchPercent)
                    return;

                byte[] low = CreateHeartbeatWav(55.0 * pitchPercent / 100.0);
                byte[] high = CreateHeartbeatWav(73.0 * pitchPercent / 100.0);
                HeartbeatLowWav = low;
                HeartbeatHighWav = high;
                heartbeatPitchPercent = pitchPercent;
            }
        }

        // Starts one high or low heartbeat tone.
        internal static void PlayHeartbeat(bool highTone)
        {
            if (!OperatingSystem.IsWindows())
                return;

            lock (SyncRoot)
            {
                if (heartbeatPlayer == null)
                {
                    MixingSampleProvider mixer = new(WaveFormat.CreateIeeeFloatWaveFormat(22050, 1))
                    {
                        ReadFully = true
                    };
                    VolumeSampleProvider volume = new(mixer) { Volume = EffectiveVolume(heartbeatVolumePercent) };
                    WaveOutEvent player = new() { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("Heartbeat audio playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(volume));
                    heartbeatMixer = mixer;
                    heartbeatVolume = volume;
                    heartbeatPlayer = player;
                }

                byte[] wav = highTone ? HeartbeatHighWav : HeartbeatLowWav;
                BufferedWaveProvider source = new(new WaveFormat(22050, 16, 1)) { ReadFully = false };
                source.AddSamples(wav, 44, wav.Length - 44);
                heartbeatMixer.AddMixerInput(source.ToSampleProvider());
                heartbeatPlayer.Play();
            }
        }

        // Stops heartbeat playback and clears queued heartbeat samples.
        internal static void StopHeartbeat()
        {
            if (!OperatingSystem.IsWindows())
                return;

            lock (SyncRoot)
            {
                if (heartbeatPlayer != null)
                {
                    heartbeatPlayer.Stop();
                    heartbeatMixer.RemoveAllMixerInputs();
                }
            }
        }

        // Starts the extra-life reward sound.
        internal static void PlayExtraLife()
        {
            if (!OperatingSystem.IsWindows())
                return;

            lock (SyncRoot)
            {
                if (extraLifePlayer == null)
                {
                    MixingSampleProvider mixer = new(WaveFormat.CreateIeeeFloatWaveFormat(22050, 1))
                    {
                        ReadFully = true
                    };
                    VolumeSampleProvider volume = new(mixer) { Volume = masterVolumePercent / 100f };
                    WaveOutEvent player = new() { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("Extra life audio playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(volume));
                    extraLifeMixer = mixer;
                    extraLifeVolume = volume;
                    extraLifePlayer = player;
                }

                BufferedWaveProvider source = new(new WaveFormat(22050, 16, 1)) { ReadFully = false };
                source.AddSamples(ExtraLifeWav, 44, ExtraLifeWav.Length - 44);
                extraLifeMixer.RemoveAllMixerInputs();
                extraLifeMixer.AddMixerInput(source.ToSampleProvider());
                extraLifePlayer.Play();
            }
        }

        private static byte[] CreateExtraLifeWav()
        {
            const int sampleRate = 22050;
            const int noteSamples = sampleRate / 10;
            double[] frequencies = { 523.25, 659.25, 783.99, 1046.50 };
            int sampleCount = noteSamples * frequencies.Length;
            byte[] wav = new byte[44 + sampleCount * 2];
            using MemoryStream stream = new(wav);
            using BinaryWriter writer = new(stream, Encoding.ASCII);
            WriteWavHeader(writer, sampleRate, sampleCount);

            for (int i = 0; i < sampleCount; i++)
            {
                int note = i / noteSamples;
                int notePosition = i % noteSamples;
                double envelope = Math.Min(1.0, Math.Min(notePosition / (sampleRate * 0.005),
                    (noteSamples - 1 - notePosition) / (sampleRate * 0.01)));
                double phase = 2 * Math.PI * frequencies[note] * notePosition / sampleRate;
                writer.Write((short)(Math.Sin(phase) * envelope * 0.45 * short.MaxValue));
            }

            return wav;
        }

        private static byte[] CreateHeartbeatWav(double frequency)
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.064;
            int sampleCount = (int)(sampleRate * durationSeconds);
            byte[] wav = new byte[44 + sampleCount * 2];
            using MemoryStream stream = new(wav);
            using BinaryWriter writer = new(stream, Encoding.ASCII);
            WriteWavHeader(writer, sampleRate, sampleCount);

            for (int i = 0; i < sampleCount; i++)
            {
                double time = (double)i / sampleRate;
                double fade = Math.Min(1.0, Math.Min(time / 0.003, (durationSeconds - time) / 0.008));
                double sample = Math.Sin(2.0 * Math.PI * frequency * time) * fade * 0.5;
                writer.Write((short)(sample * short.MaxValue));
            }

            return wav;
        }

        private sealed class ThrustSampleProvider : ISampleProvider
        {
            private const int SampleRate = 22050;
            private readonly float filterCoefficient = (float)(1.0 - Math.Exp(-2.0 * Math.PI * 350.0 / SampleRate));
            private uint noiseState = 0x12345678;
            private float filteredNoise;
            private float amplitude;
            private volatile bool active;

            internal bool Active { set => active = value; }

            public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 1);

            // Generates filtered, ramped thrust noise for the output buffer.
            public int Read(float[] buffer, int offset, int count)
            {
                for (int i = offset; i < offset + count; i++)
                {
                    noiseState ^= noiseState << 13;
                    noiseState ^= noiseState >> 17;
                    noiseState ^= noiseState << 5;
                    float noise = (noiseState / (float)uint.MaxValue) * 2f - 1f;
                    filteredNoise += filterCoefficient * (noise - filteredNoise);
                    amplitude = active
                        ? Math.Min(1f, amplitude + 1f / 220)
                        : Math.Max(0f, amplitude - 1f / 220);
                    buffer[i] = filteredNoise * amplitude * 0.9f;
                }

                return count;
            }
        }

        // Writes the standard WAV header fields for a 16-bit mono PCM stream.
        internal static void WriteWavHeader(BinaryWriter writer, int sampleRate, int sampleCount)
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + sampleCount * 2);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(sampleCount * 2);
        }
    }

    internal sealed class clsHeartbeatTiming
    {
        private long nextBeatMilliseconds;
        private bool highTone;

        // Resets the heartbeat timing sequence.
        internal void Reset()
        {
            nextBeatMilliseconds = 0;
            highTone = false;
        }

        // Reports whether a heartbeat is due and selects the alternating tone.
        internal bool TryGetBeat(long elapsedMilliseconds, out bool playHighTone)
        {
            playHighTone = highTone;
            if (elapsedMilliseconds < nextBeatMilliseconds)
                return false;

            highTone = !highTone;
            // The arcade reduces the silent interval by one 16 ms frame every 64 frames.
            long speedSteps = Math.Min(elapsedMilliseconds / 1024, 40);
            nextBeatMilliseconds = elapsedMilliseconds + 832 - 16 * speedSteps;
            return true;
        }
    }
}
