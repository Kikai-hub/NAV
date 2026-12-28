using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// Several different-sounding clips out of one recording (developer, 2026-12-28: blows sounded all the same). A folder with a
    /// single hit gives the recording itself and five more: faster, slower, muffled, sharp and short, and with its tail reversed.
    /// Only the tail is turned round: a whole blow played backwards swells first and lands late. Every variant keeps the moment
    /// of the blow and the loudness of the recording. Made once, when the clips are loaded.
    /// </summary>
    public static class SoundVariants
    {
        // Folders with this many recordings are varied enough.
        private const int EnoughRecordings = 5;
        private const float FastRate = 1.18f;
        private const float SlowRate = 0.84f;
        private const float MuffledHz = 1400f;
        private const float SharpHz = 500f;
        private const float SharpShare = 0.55f;
        private const float FadeSeconds = 0.03f;
        private const float MaxGain = 6f;
        private const float Knee = 0.7f;

        /// <summary>The recordings and what was made of them; unreadable ones stay as they are.</summary>
        public static AudioClip[] Expand(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0 || clips.Length >= EnoughRecordings)
            {
                return clips;
            }

            var all = new List<AudioClip>();
            foreach (AudioClip clip in clips)
            {
                if (clip == null)
                {
                    continue;
                }

                all.Add(clip);
                float[] samples = Read(clip);
                if (samples == null)
                {
                    continue;
                }

                int rate = clip.frequency;
                all.Add(Make(clip, "fast", Resample(samples, FastRate), samples));
                all.Add(Make(clip, "slow", Resample(samples, SlowRate), samples));
                all.Add(Make(clip, "muffled", Resample(LowPass(samples, MuffledHz, rate), 0.93f), samples));
                all.Add(Make(clip, "sharp", Resample(Shorten(HighPass(samples, SharpHz, rate), SharpShare), 1.06f), samples));
                all.Add(Make(clip, "tail", ReverseTail(samples, rate), samples));
            }

            return all.Count > 0 ? all.ToArray() : clips;
        }

        private static float[] Read(AudioClip clip)
        {
            if (clip.loadType != AudioClipLoadType.DecompressOnLoad || !clip.LoadAudioData())
            {
                return null;
            }

            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0))
            {
                return null;
            }

            if (clip.channels == 1)
            {
                return data;
            }

            var mono = new float[clip.samples];
            for (int i = 0; i < mono.Length; i++)
            {
                for (int c = 0; c < clip.channels; c++)
                {
                    mono[i] += data[i * clip.channels + c] / clip.channels;
                }
            }

            return mono;
        }

        private static AudioClip Make(AudioClip source, string suffix, float[] samples, float[] original)
        {
            // As loud as the recording: the loudest 20 ms. What would go over full scale is rounded off, not turned down.
            int window = Mathf.Max(1, source.frequency / 50);
            float gain = Loudest(original, window) / Mathf.Max(1e-5f, Loudest(samples, window));
            gain = Mathf.Min(gain, MaxGain);
            int fade = Mathf.Min(samples.Length, Mathf.RoundToInt(FadeSeconds * source.frequency));
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = Rounded(samples[i] * gain) * Mathf.Min(1f, (samples.Length - i) / (float)fade);
            }

            AudioClip clip = AudioClip.Create($"{source.name} {suffix}", samples.Length, 1, source.frequency, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Rounded(float sample)
        {
            float size = Mathf.Abs(sample);
            return size <= Knee ? sample : Mathf.Sign(sample) * (Knee + (1f - Knee) * (float)Math.Tanh((size - Knee) / (1f - Knee)));
        }

        private static float Loudest(float[] samples, int window)
        {
            float loudest = 0f;
            for (int start = 0; start < samples.Length; start += window)
            {
                float sum = 0f;
                int end = Mathf.Min(samples.Length, start + window);
                for (int i = start; i < end; i++)
                {
                    sum += samples[i] * samples[i];
                }

                loudest = Mathf.Max(loudest, Mathf.Sqrt(sum / window));
            }

            return loudest;
        }

        private static float[] Resample(float[] samples, float rate)
        {
            var result = new float[Mathf.Max(1, Mathf.FloorToInt(samples.Length / rate))];
            for (int i = 0; i < result.Length; i++)
            {
                float at = i * rate;
                int index = (int)at;
                float next = index + 1 < samples.Length ? samples[index + 1] : 0f;
                result[i] = Mathf.Lerp(samples[Mathf.Min(index, samples.Length - 1)], next, at - index);
            }

            return result;
        }

        private static float[] LowPass(float[] samples, float hertz, int rate)
        {
            float k = 1f - Mathf.Exp(-2f * Mathf.PI * hertz / rate);
            var result = new float[samples.Length];
            float a = 0f, b = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                a += k * (samples[i] - a);
                b += k * (a - b);
                result[i] = b;
            }

            return result;
        }

        private static float[] HighPass(float[] samples, float hertz, int rate)
        {
            float k = 1f - Mathf.Exp(-2f * Mathf.PI * hertz / rate);
            var result = new float[samples.Length];
            float low = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                low += k * (samples[i] - low);
                result[i] = samples[i] - low * 0.8f;
            }

            return result;
        }

        private static float[] Shorten(float[] samples, float share)
        {
            var result = new float[Mathf.Max(1, Mathf.RoundToInt(samples.Length * share))];
            Array.Copy(samples, result, result.Length);
            return result;
        }

        /// <summary>The blow as recorded, then its ringing backwards, still dying away.</summary>
        private static float[] ReverseTail(float[] samples, int rate)
        {
            int peak = 0;
            for (int i = 1; i < samples.Length; i++)
            {
                if (Mathf.Abs(samples[i]) > Mathf.Abs(samples[peak]))
                {
                    peak = i;
                }
            }

            int blend = Mathf.RoundToInt(0.015f * rate);
            int start = Mathf.Min(samples.Length, peak + Mathf.RoundToInt(0.05f * rate));
            var result = (float[])samples.Clone();
            int length = samples.Length - start;
            for (int i = 0; i < length; i++)
            {
                // The end of a recording is almost silent and its reversed tail grows: the same fall as before is laid over it.
                float fall = 1f - i / (float)length;
                float reversed = samples[samples.Length - 1 - i] * fall * 1.6f;
                result[start + i] = Mathf.Lerp(samples[start + i], reversed, Mathf.Clamp01(i / (float)Mathf.Max(1, blend)));
            }

            return result;
        }
    }
}
