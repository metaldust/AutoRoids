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
    internal static class clsBulletSound
    {
        private static readonly byte[] BulletWav = CreateBulletWav();
        private static readonly byte[] DeathBlossomWav = CreateDeathBlossomWav();
        private static WaveOutEvent bulletPlayer;
        private static MixingSampleProvider bulletMixer;
        private static VolumeSampleProvider bulletVolumeProvider;
        private static WaveOutEvent deathBlossomPlayer;
        private static MixingSampleProvider deathBlossomMixer;
        private static VolumeSampleProvider deathBlossomVolume;
        private static VolumeSampleProvider deathBlossomMasterVolume;
        private static int bulletVolume = 100;
        private static int deathBlossomVolumePercent = 100;

        // Refreshes bullet and death-blossom volumes from the master volume.
        internal static void UpdateMasterVolume()
        {
            if (bulletVolumeProvider != null)
                bulletVolumeProvider.Volume = clsSound.EffectiveVolume(bulletVolume);
            if (deathBlossomMasterVolume != null)
                deathBlossomMasterVolume.Volume = clsSound.EffectiveVolume(100);
        }

        // Sets and applies the normal bullet volume.
        internal static void SetBulletVolume(int volumePercent)
        {
            lock (clsSound.SyncRoot)
            {
                bulletVolume = Math.Clamp(volumePercent, 0, 100);
                if (bulletVolumeProvider != null)
                    bulletVolumeProvider.Volume = clsSound.EffectiveVolume(bulletVolume);
            }
        }

        // Sets and applies the death-blossom effect volume.
        internal static void SetDeathBlossomVolume(int volumePercent)
        {
            lock (clsSound.SyncRoot)
            {
                deathBlossomVolumePercent = Math.Clamp(volumePercent, 0, 100);
                if (deathBlossomVolume != null)
                    deathBlossomVolume.Volume = deathBlossomVolumePercent / 100f;
            }
        }

        // Starts or resumes the bullet-fire sound.
        internal static void PlayBullet()
        {
            lock (clsSound.SyncRoot)
            {
                if (bulletPlayer == null)
                {
                    MixingSampleProvider mixer = new(WaveFormat.CreateIeeeFloatWaveFormat(22050, 1))
                    {
                        ReadFully = true
                    };
                    VolumeSampleProvider volume = new(mixer) { Volume = clsSound.EffectiveVolume(bulletVolume) };
                    WaveOutEvent player = new() { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("Bullet audio playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(volume));
                    bulletMixer = mixer;
                    bulletVolumeProvider = volume;
                    bulletPlayer = player;
                }

                BufferedWaveProvider source = new(new WaveFormat(22050, 16, 1)) { ReadFully = false };
                source.AddSamples(BulletWav, 44, BulletWav.Length - 44);
                bulletMixer.RemoveAllMixerInputs();
                bulletMixer.AddMixerInput(source.ToSampleProvider());
                bulletPlayer.Play();
            }
        }

        // Starts or resumes the death-blossom sound effect.
        internal static void PlayDeathBlossom()
        {
            lock (clsSound.SyncRoot)
            {
                if (deathBlossomPlayer == null)
                {
                    MixingSampleProvider mixer = new(WaveFormat.CreateIeeeFloatWaveFormat(22050, 1))
                    {
                        ReadFully = true
                    };
                    VolumeSampleProvider volume = new(mixer) { Volume = deathBlossomVolumePercent / 100f };
                    VolumeSampleProvider master = new(new VolleyLimiter(volume)) { Volume = clsSound.EffectiveVolume(100) };
                    WaveOutEvent player = new() { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("Death blossom audio playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(master));
                    deathBlossomMixer = mixer;
                    deathBlossomVolume = volume;
                    deathBlossomMasterVolume = master;
                    deathBlossomPlayer = player;
                }

                BufferedWaveProvider source = new(new WaveFormat(22050, 16, 1)) { ReadFully = false };
                source.AddSamples(DeathBlossomWav, 44, DeathBlossomWav.Length - 44);
                deathBlossomMixer.AddMixerInput(source.ToSampleProvider());
                deathBlossomPlayer.Play();
            }
        }

        private static byte[] CreateDeathBlossomWav()
        {
            const int sampleRate = 22050;
            int bulletSampleCount = (BulletWav.Length - 44) / 2;
            int[] delays = { 0, sampleRate * 9 / 1000, sampleRate * 19 / 1000,
                sampleRate * 33 / 1000, sampleRate * 53 / 1000, sampleRate * 83 / 1000 };
            double[] gains = { 0.55, 0.18, 0.12, 0.08, 0.05, 0.03 };
            int sampleCount = bulletSampleCount + delays[delays.Length - 1];
            byte[] wav = new byte[44 + sampleCount * 2];
            using MemoryStream stream = new(wav);
            using BinaryWriter writer = new(stream, Encoding.ASCII);
            clsSound.WriteWavHeader(writer, sampleRate, sampleCount);

            for (int i = 0; i < sampleCount; i++)
            {
                double sample = 0;
                for (int j = 0; j < delays.Length; j++)
                {
                    int source = i - delays[j];
                    if (source >= 0 && source < bulletSampleCount)
                    {
                        int offset = 44 + source * 2;
                        short bulletSample = (short)(BulletWav[offset] | (BulletWav[offset + 1] << 8));
                        sample += bulletSample * gains[j];
                    }
                }
                writer.Write((short)Math.Clamp(sample, short.MinValue, short.MaxValue));
            }
            return wav;
        }

        private static byte[] CreateBulletWav()
        {
            // Approximate MAME's Asteroids ship-fire model; fades and DC blocking are for WAV playback.
            // https://github.com/mamedev/mame/blob/master/src/mame/atari/asteroid_a.cpp
            const int sampleRate = 22050;
            const double durationSeconds = 0.28;
            const double startFrequency = 820.0;
            const double endFrequency = 110.0;
            const double initialAmplitude = 53.0;
            const double residualAmplitude = 7.0;
            const double amplitudeTimeConstant = 2700.0 * 3.0 * 1e-5;
            const double filterTimeConstant = 1e-5;
            const double dcBlockFrequency = 20.0;
            const double attackSeconds = 0.001;
            const double releaseSeconds = 0.005;
            int sampleCount = (int)(sampleRate * durationSeconds);
            byte[] wav = new byte[44 + sampleCount * 2];
            using MemoryStream stream = new(wav);
            using BinaryWriter writer = new(stream, Encoding.ASCII);
            clsSound.WriteWavHeader(writer, sampleRate, sampleCount);

            double phase = 0;
            double filteredSample = 0;
            double dcLevel = 0;
            double filterCoefficient = 1.0 - Math.Exp(-1.0 / (sampleRate * filterTimeConstant));
            double dcCoefficient = 1.0 - Math.Exp(-2.0 * Math.PI * dcBlockFrequency / sampleRate);

            for (int i = 0; i < sampleCount; i++)
            {
                double elapsedSeconds = (double)i / sampleRate;
                double progress = elapsedSeconds / durationSeconds;
                double frequency = startFrequency + (endFrequency - startFrequency) * progress;
                double dutyCycle = Math.Min((4500.0 / frequency + 67.0) / 100.0, 1.0);
                double amplitude =
                    (residualAmplitude +
                     (initialAmplitude - residualAmplitude) * Math.Exp(-elapsedSeconds / amplitudeTimeConstant)) /
                    initialAmplitude;

                double pulse = phase > 1.0 - dutyCycle ? 1.0 : -1.0;
                filteredSample += filterCoefficient * (pulse * amplitude - filteredSample);
                dcLevel += dcCoefficient * (filteredSample - dcLevel);
                double fade = Math.Min(1.0, Math.Min(elapsedSeconds / attackSeconds,
                    (double)(sampleCount - 1 - i) / (sampleRate * releaseSeconds)));
                double sample = (filteredSample - dcLevel) * fade * 0.5;
                short pcm = (short)(Math.Clamp(sample, -1.0, 1.0) * short.MaxValue);
                writer.Write(pcm);
                phase += frequency / sampleRate;
                if (phase >= 1.0)
                    phase -= 1.0;
            }
            return wav;
        }

        private sealed class VolleyLimiter : ISampleProvider
        {
            private readonly ISampleProvider source;
            internal VolleyLimiter(ISampleProvider source)
            {
                this.source = source;
            }

            public WaveFormat WaveFormat => source.WaveFormat;

            // Limits the source sample rate to the configured volley cadence.
            public int Read(float[] buffer, int offset, int count)
            {
                int samplesRead = source.Read(buffer, offset, count);
                for (int i = offset; i < offset + samplesRead; i++)
                {
                    float magnitude = Math.Abs(buffer[i]);
                    if (magnitude > 0.8f)
                        buffer[i] = Math.Sign(buffer[i]) * (0.8f + 0.2f * MathF.Tanh((magnitude - 0.8f) / 0.2f));
                }
                return samplesRead;
            }
        }
    }
}
