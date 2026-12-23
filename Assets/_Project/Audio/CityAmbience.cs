using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class CityAmbience : MonoBehaviour
{
    AudioClip generated;

    void Awake()
    {
        const int rate = 22050;
        const int seconds = 32;
        var samples = new float[rate * seconds];
        var random = new System.Random(412);
        float low = 0, mid = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float noise = (float)(random.NextDouble() * 2 - 1);
            low += .009f * (noise - low);
            mid += .11f * (noise - mid);
            float gust = .65f + .2f * Mathf.Sin(t * Mathf.PI * 2 / 8) + .1f * Mathf.Sin(t * Mathf.PI * 2 / 16);
            float seam = Mathf.Min(1, Mathf.Min(i, samples.Length - 1 - i) / (rate * .08f));
            samples[i] = (low * 1.05f + mid * .12f) * gust * seam;
        }
        generated = AudioClip.Create("Distant night traffic and air", samples.Length, 1, rate, false);
        generated.SetData(samples, 0);
        var source = GetComponent<AudioSource>();
        source.clip = generated;
        source.loop = true;
        source.spatialBlend = 0;
        source.volume = .40f;
        source.Play();
    }

    void OnDestroy()
    {
        if (generated) Destroy(generated);
    }
}
