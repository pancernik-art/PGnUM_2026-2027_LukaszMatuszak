using UnityEngine;

/// <summary>
/// Generuje szybki efekt cząsteczkowy i dźwięk „pop” w miejscu zestrzelenia piłki bez konieczności importowania dodatkowych zasobów.
/// </summary>
public static class HitEffect
{
    private static AudioClip cachedPopClip;
    private static Material cachedParticleMaterial;

    public static void Spawn(Vector3 position, Color color, float scale)
    {
        SpawnParticles(position, color, scale);
        PlayPopSound(position);
    }

    private static void SpawnParticles(Vector3 position, Color color, float scale)
    {
        GameObject fx = new GameObject("BallHitFX");
        fx.transform.position = position;

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.25f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f * scale, 0.22f * scale);
        main.startColor = color;
        main.gravityModifier = 0.8f;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f * scale;

        var renderer = fx.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            Material mat = GetParticleMaterial();
            if (mat != null)
            {
                renderer.material = mat;
            }
        }

        ps.Play();
        Object.Destroy(fx, 1.5f);
    }

    private static Material GetParticleMaterial()
    {
        if (cachedParticleMaterial != null)
        {
            return cachedParticleMaterial;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Particles/Standard Unlit");
        }
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            return null;
        }

        cachedParticleMaterial = new Material(shader);
        return cachedParticleMaterial;
    }

    private static void PlayPopSound(Vector3 position)
    {
        AudioClip clip = GetOrCreatePopClip();
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, position, 0.45f);
        }
    }

    private static AudioClip GetOrCreatePopClip()
    {
        if (cachedPopClip != null)
        {
            return cachedPopClip;
        }

        const int sampleRate = 22050;
        const float duration = 0.09f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(680f, 220f, t);
            float envelope = Mathf.Pow(1f - t, 2f);
            phase += 2f * Mathf.PI * freq / sampleRate;
            samples[i] = Mathf.Sin(phase) * envelope * 0.6f;
        }

        cachedPopClip = AudioClip.Create("BallPopSFX", sampleCount, 1, sampleRate, false);
        cachedPopClip.SetData(samples, 0);
        return cachedPopClip;
    }
}
