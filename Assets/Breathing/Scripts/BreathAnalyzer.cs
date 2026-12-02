using UnityEngine;

public struct BreathFeatures
{
    public float lowLevel;
    public float lowRatio;
    public float flatness;
}

public static class BreathAnalyzer
{
    private static float[] re;
    private static float[] im;

    public static BreathFeatures Analyze(float[] samples, int sampleRate, float lowCutHz, float splitHz, float highCutHz)
    {
        int n = samples.Length;
        if (re == null || re.Length != n)
        {
            re = new float[n];
            im = new float[n];
        }

        for (int i = 0; i < n; i++)
        {
            float w = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * i / (n - 1));
            re[i] = samples[i] * w;
            im[i] = 0f;
        }

        FFT(re, im);

        float binHz = (float)sampleRate / n;
        int start = Mathf.Max(1, Mathf.RoundToInt(lowCutHz / binHz));
        int split = Mathf.Max(start + 1, Mathf.RoundToInt(splitHz / binHz));
        int end = Mathf.Min(n / 2 - 1, Mathf.RoundToInt(highCutHz / binHz));

        float low = 0f;
        float high = 0f;
        float logSum = 0f;
        int count = 0;

        for (int k = start; k <= end; k++)
        {
            float p = re[k] * re[k] + im[k] * im[k];
            if (k < split) low += p;
            else high += p;
            logSum += Mathf.Log(p + 1e-12f);
            count++;
        }

        float total = low + high;
        float mean = total / Mathf.Max(1, count);

        BreathFeatures f;
        f.lowLevel = Mathf.Sqrt(2f * low / (n * n * 0.375f));
        f.lowRatio = total > 0f ? low / total : 0f;
        f.flatness = mean > 0f ? Mathf.Exp(logSum / Mathf.Max(1, count)) / mean : 0f;
        return f;
    }

    private static void FFT(float[] real, float[] imag)
    {
        int n = real.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j)
            {
                float tr = real[i]; real[i] = real[j]; real[j] = tr;
                float ti = imag[i]; imag[i] = imag[j]; imag[j] = ti;
            }
        }

        for (int len = 2; len <= n; len <<= 1)
        {
            float ang = -2f * Mathf.PI / len;
            float wr = Mathf.Cos(ang);
            float wi = Mathf.Sin(ang);
            for (int i = 0; i < n; i += len)
            {
                float cr = 1f;
                float ci = 0f;
                for (int k = 0; k < len / 2; k++)
                {
                    int a = i + k;
                    int b = a + len / 2;
                    float xr = real[b] * cr - imag[b] * ci;
                    float xi = real[b] * ci + imag[b] * cr;
                    real[b] = real[a] - xr;
                    imag[b] = imag[a] - xi;
                    real[a] += xr;
                    imag[a] += xi;
                    float ncr = cr * wr - ci * wi;
                    ci = cr * wi + ci * wr;
                    cr = ncr;
                }
            }
        }
    }
}