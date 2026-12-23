using AutoRoids.Common.Enum;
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
    internal static class clsExplosionSound
    {
        // Original game size codes select pitch dividers 5, 12 and 3, respectively.
        // https://github.com/nmikstas/asteroids-disassembly/blob/master/AsteroidsSource/asteroids_program_rom.asm
        private static byte[] SmallExplosionWav = CreateRockExplosionWav(5, 0, 100);
        private static byte[] MediumExplosionWav = CreateRockExplosionWav(12, 0, 100);
        private static byte[] LargeExplosionWav = CreateRockExplosionWav(3, 0, 100);
        private static int explosionClarityPercent;
        private static int explosionPitchPercent = 100;
        private static int explosionVolumePercent = 100;
        private static WaveOutEvent explosionPlayer;
        private static MixingSampleProvider explosionMixer;
        private static VolumeSampleProvider explosionVolume;

        // Refreshes explosion volume from the master volume.
        internal static void UpdateMasterVolume()
        {
            if (explosionVolume != null)
                explosionVolume.Volume = clsSound.EffectiveVolume(explosionVolumePercent);
        }

        // Sets and applies the explosion volume.
        internal static void SetExplosionVolume(int volumePercent)
        {
            lock (clsSound.SyncRoot)
            {
                explosionVolumePercent = Math.Clamp(volumePercent, 0, 100);
                UpdateMasterVolume();
            }
        }

        // Rebuilds explosion samples with the requested clarity.
        internal static void SetExplosionClarity(int clarityPercent)
        {
            clarityPercent = Math.Clamp(clarityPercent, 0, 100);
            lock (clsSound.SyncRoot)
            {
                if (explosionClarityPercent == clarityPercent)
                    return;
                UpdateExplosionSounds(clarityPercent, explosionPitchPercent);
            }
        }

        // Rebuilds explosion samples with the requested pitch.
        internal static void SetExplosionPitch(int pitchPercent)
        {
            pitchPercent = Math.Clamp(pitchPercent, 50, 200);
            lock (clsSound.SyncRoot)
            {
                if (explosionPitchPercent == pitchPercent)
                    return;
                UpdateExplosionSounds(explosionClarityPercent, pitchPercent);
            }
        }

        private static void UpdateExplosionSounds(int clarityPercent, int pitchPercent)
        {
            byte[] small = CreateRockExplosionWav(5, clarityPercent, pitchPercent);
            byte[] medium = CreateRockExplosionWav(12, clarityPercent, pitchPercent);
            byte[] large = CreateRockExplosionWav(3, clarityPercent, pitchPercent);
            SmallExplosionWav = small;
            MediumExplosionWav = medium;
            LargeExplosionWav = large;
            explosionClarityPercent = clarityPercent;
            explosionPitchPercent = pitchPercent;
        }

        // Plays the explosion sample associated with a rock size.
        internal static void PlayRockExplosion(enumSize size)
        {
            lock (clsSound.SyncRoot)
            {
                byte[] wav = size switch
                {
                    enumSize.Small => SmallExplosionWav,
                    enumSize.Medium => MediumExplosionWav,
                    enumSize.Large => LargeExplosionWav,
                    _ => throw new ArgumentOutOfRangeException(nameof(size))
                };

                if (explosionPlayer == null)
                {
                    MixingSampleProvider mixer = new(WaveFormat.CreateIeeeFloatWaveFormat(22050, 1))
                    {
                        ReadFully = true
                    };
                    VolumeSampleProvider volume = new(mixer) { Volume = clsSound.EffectiveVolume(explosionVolumePercent) };
                    WaveOutEvent player = new() { DesiredLatency = 60 };
                    player.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception != null)
                            Trace.TraceError("Explosion audio playback failed: {0}", e.Exception);
                    };
                    player.Init(new SampleToWaveProvider16(volume));
                    explosionMixer = mixer;
                    explosionVolume = volume;
                    explosionPlayer = player;
                }

                BufferedWaveProvider source = new(new WaveFormat(22050, 16, 1)) { ReadFully = false };
                source.AddSamples(wav, 44, wav.Length - 44);
                explosionMixer.AddMixerInput(source.ToSampleProvider());
                explosionPlayer.Play();
            }
        }

        private static byte[] CreateRockExplosionWav(int noiseDivider, int clarityPercent, int pitchPercent)
        {
            // Zero clarity retains the reference-matched filter; higher settings extend its bandwidth.
            const int sampleRate = 22050;
            const int drySampleCount = sampleRate * 900 / 1000;
            int[] reflectionDelays = { sampleRate * 19 / 1000, sampleRate * 37 / 1000,
                sampleRate * 61 / 1000, sampleRate * 89 / 1000, sampleRate * 127 / 1000 };
            double[] reflectionGains = { 0.08, 0.06, 0.04, 0.025, 0.015 };
            int sampleCount = drySampleCount + reflectionDelays[reflectionDelays.Length - 1];
            double[] drySamples = new double[drySampleCount];
            byte[] wav = new byte[44 + sampleCount * 2];
            using MemoryStream stream = new(wav);
            using BinaryWriter writer = new(stream, Encoding.ASCII);
            clsSound.WriteWavHeader(writer, sampleRate, sampleCount);

            int shiftRegister = 0;
            int clockCount = 0;
            double clockPhase = 0;
            double heldNoise = 0;
            double lowpass1 = 0;
            double lowpass2 = 0;
            double dcLevel = 0;
            double cutoffFrequency = 250.0 * Math.Pow(8.0, clarityPercent / 100.0);
            double lowpassCoefficient = 1.0 - Math.Exp(-2.0 * Math.PI * cutoffFrequency / sampleRate);
            double highpassCoefficient = 1.0 - Math.Exp(-2.0 * Math.PI * 40.0 / sampleRate);

            for (int i = 0; i < drySampleCount; i++)
            {
                clockPhase += 12000.0 * pitchPercent / (100.0 * sampleRate);
                while (clockPhase >= 1.0)
                {
                    clockPhase -= 1.0;
                    int feedback = 1 ^ ((shiftRegister >> 6) & 1) ^ ((shiftRegister >> 14) & 1);
                    shiftRegister = ((shiftRegister << 1) | feedback) & 0xffff;
                    if (++clockCount == noiseDivider)
                    {
                        heldNoise = feedback == 0 ? -1.0 : 1.0;
                        clockCount = 0;
                    }
                }

                lowpass1 += lowpassCoefficient * (heldNoise - lowpass1);
                lowpass2 += lowpassCoefficient * (lowpass1 - lowpass2);
                dcLevel += highpassCoefficient * (lowpass2 - dcLevel);
                double time = (double)i / sampleRate;
                double fade = Math.Min(1.0, Math.Min(time / 0.006,
                    (double)(drySampleCount - 1 - i) / (sampleRate * 0.02)));
                double envelope = 1.0 - 0.9 * i / drySampleCount;
                drySamples[i] = (lowpass2 - dcLevel) * envelope * fade * 0.8;
            }

            double[] mixedSamples = new double[sampleCount];
            double peak = 0;
            for (int i = 0; i < sampleCount; i++)
            {
                double sample = i < drySampleCount ? drySamples[i] : 0;
                for (int j = 0; j < reflectionDelays.Length; j++)
                {
                    int source = i - reflectionDelays[j];
                    if (source >= 0 && source < drySampleCount)
                        sample += drySamples[source] * reflectionGains[j];
                }
                mixedSamples[i] = sample;
                peak = Math.Max(peak, Math.Abs(sample));
            }

            double gain = peak > 0.98 ? 0.98 / peak : 1.0;
            foreach (double sample in mixedSamples)
                writer.Write((short)(sample * gain * short.MaxValue));
            return wav;
        }
    }
}
