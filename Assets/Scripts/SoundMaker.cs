using UnityEngine;

// все звуки игры делаем сами, из кода (handmade звук :) )
// домбра - алгоритм Karplus-Strong (так делают звук щипковой струны)
public static class SoundMaker
{
    const int rate = 44100;

    static AudioClip Make(string name, float[] data)
    {
        AudioClip c = AudioClip.Create(name, data.Length, 1, rate, false);
        c.SetData(data, 0);
        return c;
    }

    // одна струна
    static float[] Pluck(float freq, float len, float decay)
    {
        int n = (int)(rate * len);
        float[] d = new float[n];
        int period = (int)(rate / freq);
        float[] buf = new float[period];
        for (int i = 0; i < period; i++) buf[i] = Random.Range(-1f, 1f);

        int idx = 0;
        for (int i = 0; i < n; i++)
        {
            int next = (idx + 1) % period;
            d[i] = buf[idx];
            buf[idx] = (buf[idx] + buf[next]) * 0.5f * decay;
            idx = next;
        }
        return d;
    }

    // домбра: две струны (ре и соль), вторая чуть позже - как будто ударил по струнам
    public static AudioClip Dombra(float low, float high)
    {
        float[] a = Pluck(low, 1.5f, 0.996f);
        float[] b = Pluck(high, 1.5f, 0.996f);
        int delay = (int)(rate * 0.03f);
        float[] d = new float[a.Length];
        for (int i = 0; i < d.Length; i++)
        {
            float v = a[i] * 0.5f;
            if (i >= delay) v += b[i - delay] * 0.5f;
            d[i] = v;
        }
        return Make("dombra", d);
    }

    // порванная струна - короткий и фальшивый звук
    public static AudioClip BrokenString()
    {
        float[] d = Pluck(110f, 0.4f, 0.97f);
        for (int i = 0; i < d.Length; i++) d[i] *= 0.7f;
        return Make("broken", d);
    }

    public static AudioClip Pickup()
    {
        return Make("pickup", Pluck(392f, 0.3f, 0.99f));
    }

    // рассвет - домбра играет вверх по нотам
    public static AudioClip Dawn()
    {
        float[] notes = { 147f, 185f, 220f, 294f };
        int step = (int)(rate * 0.35f);
        float[] d = new float[step * notes.Length + rate * 2];
        for (int k = 0; k < notes.Length; k++)
        {
            float[] p = Pluck(notes[k], 2f, 0.997f);
            for (int i = 0; i < p.Length && k * step + i < d.Length; i++)
                d[k * step + i] += p[i] * 0.4f;
        }
        return Make("dawn", d);
    }

    // треск костра: тихий шум + случайные щелчки
    public static AudioClip Crackle()
    {
        int n = rate * 3;
        float[] d = new float[n];
        float pop = 0;
        for (int i = 0; i < n; i++)
        {
            if (Random.value < 0.0006f) pop = Random.Range(0.3f, 0.8f);
            pop *= 0.995f;
            d[i] = Random.Range(-1f, 1f) * (0.03f + pop);
        }
        return Make("crackle", d);
    }

    // гул ночи (фоновая музыка). частоты подобраны так чтобы зацикливалось без щелчка
    public static AudioClip Drone()
    {
        int n = rate * 8;
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float wave = Mathf.Sin(2 * Mathf.PI * 55f * t) * 0.15f + Mathf.Sin(2 * Mathf.PI * 82.5f * t) * 0.08f;
            float slow = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 0.25f * t);
            d[i] = wave * slow;
        }
        return Make("drone", d);
    }

    // шёпот: шум, который "говорит" слогами
    public static AudioClip Whisper()
    {
        int n = rate * 3;
        float[] d = new float[n];
        float prev = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float noise = Random.Range(-1f, 1f);
            float hiss = noise - prev; // убираем низы, остаётся шипение
            prev = noise;
            float syllables = Mathf.Abs(Mathf.Sin(2 * Mathf.PI * 3f * t));
            float env = Mathf.Sin(Mathf.PI * t / 3f); // плавно появляется и уходит
            d[i] = hiss * syllables * env * 0.3f;
        }
        return Make("whisper", d);
    }

    // крик тени: падающий тон + шум
    public static AudioClip Scream()
    {
        int n = (int)(rate * 0.8f);
        float[] d = new float[n];
        float phase = 0;
        for (int i = 0; i < n; i++)
        {
            float k = (float)i / n;
            float freq = Mathf.Lerp(600f, 180f, k);
            phase += 2 * Mathf.PI * freq / rate;
            float env = (1 - k) * Mathf.Min(1, k * 20);
            d[i] = (Mathf.Sin(phase) * 0.5f + Random.Range(-1f, 1f) * 0.2f) * env * 0.5f;
        }
        return Make("scream", d);
    }

    // глухой удар (начало волны, урон)
    public static AudioClip Boom(float freq, float len)
    {
        int n = (int)(rate * len);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float env = Mathf.Exp(-t * 4f / len);
            d[i] = (Mathf.Sin(2 * Mathf.PI * freq * t) * 0.8f + Random.Range(-1f, 1f) * 0.1f) * env;
        }
        return Make("boom", d);
    }
}
