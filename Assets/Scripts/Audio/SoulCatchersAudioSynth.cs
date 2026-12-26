using UnityEngine;

public static class SoulCatchersAudioSynth
{
    private const int SampleRate = 44100;

    public static AudioClip LoadOrSynth(string resourceName, System.Func<AudioClip> fallback)
    {
        AudioClip custom = Resources.Load<AudioClip>("PromoFix/Audio/" + resourceName);
        return custom != null ? custom : fallback();
    }

    public static AudioClip CreateMidnightBellClip()
    {
        return LoadOrSynth("bell", () =>
        {
            float duration = 4.2f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(101);

            // Real cathedral bronze bell partials (hum, prime, minor 3rd tierce, quint, nominal, superquint, octave)
            float f0 = 110.0f; // Deep A2 church bell
            float[] ratios = { 0.50f, 1.00f, 1.183f, 1.506f, 2.00f, 2.514f, 3.011f, 4.166f };
            float[] amps   = { 0.38f, 0.34f, 0.24f,  0.14f,  0.22f, 0.09f,  0.07f,  0.05f  };
            float[] decays = { 0.65f, 0.95f, 1.35f,  1.80f,  2.10f, 3.20f,  4.00f,  5.50f  };

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float attack = Mathf.Clamp01(t / 0.008f);
                float strikeNoise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-65f * t) * 0.25f;

                float tone = 0f;
                for (int p = 0; p < ratios.Length; p++)
                {
                    // Slow metallic warble/beating between twin modes
                    float freq = f0 * ratios[p];
                    float beat = 1f + 0.12f * Mathf.Sin(2f * Mathf.PI * (0.9f + p * 0.35f) * t);
                    tone += Mathf.Sin(2f * Mathf.PI * freq * t) * amps[p] * beat * Mathf.Exp(-decays[p] * t);
                }

                data[i] = Mathf.Clamp((tone + strikeNoise) * attack * 0.65f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("MidnightCathedralBell", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    public static AudioClip CreateSoulPickupClip()
    {
        return LoadOrSynth("soul", () =>
        {
            float duration = 0.68f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];

            // Crystalline glass-harp shimmer (E6 -> B6 -> E7 with ethereal halo)
            float[] notes = { 1318.51f, 1975.53f, 2637.02f };
            float[] starts = { 0.00f, 0.035f, 0.07f };

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float sample = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt < 0f) continue;
                    float env = Mathf.Clamp01(nt / 0.005f) * Mathf.Exp(-5.5f * nt);
                    float glass = Mathf.Sin(2f * Mathf.PI * notes[n] * nt) * 0.55f
                                + Mathf.Sin(2f * Mathf.PI * (notes[n] * 2.003f) * nt) * 0.22f * Mathf.Exp(-8f * nt)
                                + Mathf.Sin(2f * Mathf.PI * (notes[n] * 2.756f) * nt) * 0.12f * Mathf.Exp(-14f * nt);
                    sample += glass * env;
                }
                data[i] = Mathf.Clamp(sample * 0.45f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CrystallineSoulChime", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    public static AudioClip CreateNightWindAmbienceClip()
    {
        return LoadOrSynth("ambience", () =>
        {
            float duration = 8.0f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(404);

            // Smooth seamless low-pass wind + eerie distant cemetery drone
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float phase = t / duration;
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * phase);
                float white = (float)rng.NextDouble() * 2f - 1f;

                float cutoff = 0.014f + 0.010f * Mathf.Sin(2f * Mathf.PI * phase * 2f);
                lp1 += (white - lp1) * cutoff;
                lp2 += (lp1 - lp2) * (cutoff * 1.4f);

                float eerieHum = Mathf.Sin(2f * Mathf.PI * 65.41f * t) * 0.045f * swell
                               + Mathf.Sin(2f * Mathf.PI * 98.00f * t) * 0.025f * (1f - 0.3f * swell);

                data[i] = Mathf.Clamp((lp2 * 2.2f * swell + eerieHum) * 0.42f, -1f, 1f);
            }

            // Crossfade ends so loop is 100% click-free
            int fade = SampleRate / 2;
            for (int i = 0; i < fade; i++)
            {
                float w = (float)i / fade;
                int tailIdx = count - fade + i;
                data[i] = Mathf.Lerp(data[tailIdx], data[i], w);
            }

            AudioClip clip = AudioClip.Create("NightCemeteryAmbience", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    public static AudioClip CreateWhooshClip(bool upward)
    {
        return LoadOrSynth(upward ? "jump" : "dodge", () =>
        {
            float duration = 0.18f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(upward ? 7 : 13);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float env = Mathf.Sin(u * Mathf.PI);
                float white = (float)rng.NextDouble() * 2f - 1f;
                float alpha = upward ? Mathf.Lerp(0.04f, 0.22f, u) : Mathf.Lerp(0.18f, 0.05f, u);
                lp += (white - lp) * alpha;
                data[i] = Mathf.Clamp(lp * env * 0.55f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(upward ? "JumpWhoosh" : "DodgeWhoosh", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    public static AudioClip CreateUiHoverClip()
    {
        return LoadOrSynth("hover", () =>
        {
            float duration = 0.06f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-45f * t);
                data[i] = Mathf.Sin(2f * Mathf.PI * 880f * t) * env * 0.22f;
            }
            AudioClip clip = AudioClip.Create("UiHover", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    public static AudioClip CreateUiClickClip()
    {
        return LoadOrSynth("click", () =>
        {
            float duration = 0.14f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-24f * t);
                float tone = Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.4f;
                data[i] = tone * env * 0.35f;
            }
            AudioClip clip = AudioClip.Create("UiClick", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    public static AudioClip CreateShieldBreakClip()
    {
        return LoadOrSynth("shield_break", () =>
        {
            float duration = 0.45f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(99);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-7.5f * t);
                float shatter = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-14f * t) * 0.35f;
                float ring = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1400f, 380f, t / duration) * t) * 0.45f;
                data[i] = Mathf.Clamp((shatter + ring) * env * 0.65f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ShieldBreak", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    public static AudioClip CreateDistantCrowClip()
    {
        return LoadOrSynth("crow", () =>
        {
            // Eerie distant graveyard double-caw ("kraa... kraa...")
            float duration = 1.45f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(313);
            float bp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float caw1 = CawEnvelope(t, 0.05f, 0.44f);
                float caw2 = CawEnvelope(t, 0.68f, 0.54f) * 0.78f;
                float env = caw1 + caw2;
                if (env <= 0.0001f) continue;

                float localT = t < 0.60f ? (t - 0.05f) / 0.44f : (t - 0.68f) / 0.54f;
                float baseFreq = Mathf.Lerp(780f, 510f, Mathf.Clamp01(localT));
                // Raspy throat rattle (~36 Hz amplitude/FM gargle)
                float rasp = 1f + 0.45f * Mathf.Sin(2f * Mathf.PI * 38f * t);
                float saw = (Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 2f * t) * 0.35f
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 3f * t) * 0.22f) * rasp;

                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.35f;
                bp += ((saw + noise) - bp) * 0.16f;
                data[i] = Mathf.Clamp(bp * env * 0.38f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("DistantGraveyardCrow", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    private static float CawEnvelope(float t, float start, float len)
    {
        float u = (t - start) / len;
        if (u < 0f || u > 1f) return 0f;
        return Mathf.Clamp01(u / 0.12f) * Mathf.Pow(1f - u, 1.35f);
    }

    public static AudioClip CreateLanternSwingCreakClip()
    {
        return LoadOrSynth("lantern_creak", () =>
        {
            // Subtle rusty iron handle swing squeak/screech (forward swing + slight back creak)
            float duration = 0.95f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase1 = 0f, phase2 = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float swing1 = CawEnvelope(t, 0.02f, 0.42f);
                float swing2 = CawEnvelope(t, 0.52f, 0.34f) * 0.65f;
                float env = swing1 + swing2;
                if (env <= 0.0001f) continue;

                // Stick-slip metallic screech contour
                float f = t < 0.48f
                    ? Mathf.Lerp(1420f, 1960f, Mathf.Sin(Mathf.Clamp01((t - 0.02f) / 0.42f) * Mathf.PI))
                    : Mathf.Lerp(1680f, 1310f, Mathf.Clamp01((t - 0.52f) / 0.34f));

                f += Mathf.Sin(2f * Mathf.PI * 24f * t) * 35f; // tiny rust friction judder
                phase1 += 2f * Mathf.PI * f / SampleRate;
                phase2 += 2f * Mathf.PI * (f * 2.41f) / SampleRate;

                float metal = Mathf.Sin(phase1) * 0.65f + Mathf.Sin(phase2) * 0.25f;
                data[i] = Mathf.Clamp(metal * env * 0.18f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("RustyLanternCreak", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    public static AudioClip CreateRockBashClip()
    {
        return LoadOrSynth("bash", () =>
        {
            // Heavy stone & timber smash: deep impact sub-punch + broadband stone fracture + 4 clattering rock chunks
            float duration = 0.46f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(777);

            float[] chunkTimes = { 0.00f, 0.045f, 0.105f, 0.185f, 0.275f };
            float[] chunkAmps  = { 1.00f, 0.62f,  0.48f,  0.34f,  0.22f  };
            float lpNoise = 0f, bpRock = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;

                // Heavy low-end impact punch (150 Hz -> 42 Hz)
                float bodyFreq = Mathf.Lerp(155f, 40f, Mathf.Clamp01(t / 0.16f));
                float bodyThump = Mathf.Sin(2f * Mathf.PI * bodyFreq * t) * Mathf.Exp(-14f * t) * 0.72f;

                // Crunching stone-fracture bursts
                float crackEnv = 0f;
                for (int c = 0; c < chunkTimes.Length; c++)
                {
                    float ct = t - chunkTimes[c];
                    if (ct >= 0f)
                    {
                        crackEnv += Mathf.Clamp01(ct / 0.003f) * Mathf.Exp(-34f * ct) * chunkAmps[c];
                    }
                }

                lpNoise += (white - lpNoise) * 0.26f;
                bpRock += ((white - lpNoise) - bpRock) * 0.42f;
                float rockCrunch = (lpNoise * 0.55f + bpRock * 0.75f) * crackEnv;

                data[i] = Mathf.Clamp((bodyThump + rockCrunch) * 0.85f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("RockBashSmash", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }

    public static AudioClip CreateGameOverClip()
    {
        return LoadOrSynth("gameover", () =>
        {
            float duration = 1.4f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 45f, Mathf.Clamp01(t / 0.25f)) * t) * Mathf.Exp(-7f * t) * 0.65f;
                float chord = (Mathf.Sin(2f * Mathf.PI * 146.83f * t) + Mathf.Sin(2f * Mathf.PI * 174.61f * t) + Mathf.Sin(2f * Mathf.PI * 220f * t)) * 0.14f * Mathf.Exp(-1.8f * t);
                data[i] = Mathf.Clamp((thud + chord) * 0.75f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("GameOverChord", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        });
    }
}
