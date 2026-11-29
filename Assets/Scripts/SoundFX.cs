using UnityEngine;

// Creates the game's sound effects in code, so no audio files are needed.
public static class SoundFX {
    const int RATE = 44100;
    static AudioClip click, clink, win;

    // Soft wooden tick when a pipe turns
    public static AudioClip Click {
        get {
            if (click == null) {
                click = Make("click", 0.06f, t =>
                    (Mathf.Sin(2f * Mathf.PI * 900f * t) * 0.6f + (Random.value * 2f - 1f) * 0.4f)
                    * Mathf.Exp(-t * 70f) * 0.5f);
            }
            return click;
        }
    }

    // Teacup clink when a cup fills
    public static AudioClip Clink {
        get {
            if (clink == null) {
                clink = Make("clink", 0.6f, t =>
                    (Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.6f
                     + Mathf.Sin(2f * Mathf.PI * 2640f * t) * 0.3f
                     + Mathf.Sin(2f * Mathf.PI * 3520f * t) * 0.15f)
                    * Mathf.Exp(-t * 7f) * 0.45f);
            }
            return clink;
        }
    }

    // Short rising chime when an order is complete
    public static AudioClip Win {
        get {
            if (win == null) {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                win = Make("win", 1.0f, t => {
                    int i = Mathf.Min(3, (int)(t / 0.13f));
                    float local = t - i * 0.13f;
                    float attack = Mathf.Clamp01(local / 0.01f);
                    return Mathf.Sin(2f * Mathf.PI * notes[i] * t) * attack * Mathf.Exp(-local * 4f) * 0.4f;
                });
            }
            return win;
        }
    }

    static AudioClip Make(string name, float length, System.Func<float, float> wave) {
        int n = (int)(RATE * length);
        float[] data = new float[n];
        for (int i = 0; i < n; i++) {
            data[i] = wave(i / (float)RATE);
        }
        AudioClip clip = AudioClip.Create(name, n, 1, RATE, false);
        clip.SetData(data, 0);
        return clip;
    }
}
