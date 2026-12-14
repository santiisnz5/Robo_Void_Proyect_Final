using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal enum WeaponImpact { Metal, Saw, Spark, Blast, Acid, Plasma }

    internal static class WeaponSounds
    {
        private const int SampleRate = 32000;
        private const float Tau = 2 * Mathf.PI;

        // Seconds, pitch sweep, body, metallic overtones, filtered noise and interruptions per second.
        private static readonly (float Length, float Start, float End, float Body, float Metal, float Noise, float Pulse)[] Launches =
        {
            (.14f, 190, 66, .82f, .45f, .46f, 0),     // Nut launcher
            default,                                  // Orbital saw sounds on contact
            (.24f, 780, 146, .32f, .52f, .70f, 34),    // Electric coil
            (.34f, 96, 280, .68f, .15f, .85f, 0),      // Homing missiles
            (.22f, 440, 210, .44f, .78f, .24f, 19),    // Ricochet disc
            (.16f, 128, 52, .83f, .76f, .30f, 28),    // Pneumatic nailer
            (.25f, 290, 76, .68f, .16f, .52f, 13),    // Acid mortar
            (.33f, 124, 35, .90f, .18f, .29f, 8),     // Gravity pulse
            (.54f, 980, 250, .49f, .32f, .22f, 44),   // Industrial laser
            (.29f, 310, 97, .52f, .22f, .88f, 23),    // Plasma radiator
            (.31f, 310, 750, .39f, .42f, .33f, 20),   // Drone deployment
            (.19f, 530, 150, .45f, .72f, .19f, 17),   // Magnetic mine ejection
            (.11f, 1150, 440, .24f, .22f, .81f, 0),   // Wind needler
            (.26f, 430, 112, .44f, .57f, .55f, 26),   // Induction net
            (.32f, 155, 47, .89f, .24f, .80f, 11),    // Slag cannon
            (.14f, 1320, 430, .31f, .58f, .28f, 0),   // Cobalt stinger
            (.32f, 235, 58, .80f, .26f, .54f, 12)     // Isotope emitter
        };

        private static readonly (float Length, float Start, float End, float Body, float Metal, float Noise, float Pulse)[] Impacts =
        {
            (.11f, 390, 160, .46f, .82f, .45f, 0),
            (.22f, 620, 133, .34f, .80f, .76f, 53),
            (.14f, 870, 204, .29f, .57f, .62f, 28),
            (.38f, 93, 35, .91f, .11f, .94f, 0),
            (.24f, 320, 150, .32f, .12f, .83f, 25),
            (.20f, 540, 101, .57f, .24f, .79f, 12)
        };

        internal static AudioClip CreateLaunch(WeaponId id) => Create("Arma · " + id, Launches[(int)id], (uint)id + 1);

        internal static AudioClip CreateImpact(WeaponImpact kind) =>
            Create("Impacto · " + kind, Impacts[(int)kind], (uint)kind + 90);

        internal static AudioClip CreateDroneBolt() =>
            Create("Arma · Pulso del dron", (.09f, 770, 325, .36f, .32f, .36f, 27), 217);

        internal static WeaponImpact ImpactFor(WeaponId id) => id switch
        {
            WeaponId.OrbitalSaw => WeaponImpact.Saw,
            WeaponId.HomingMissiles or WeaponId.MagneticMineLayer or WeaponId.SlagCannon or WeaponId.MicroDroneBay => WeaponImpact.Blast,
            WeaponId.AcidMortar => WeaponImpact.Acid,
            WeaponId.PlasmaRadiator or WeaponId.IsotopeEmitter => WeaponImpact.Plasma,
            WeaponId.IndustrialLaser or WeaponId.CobaltStinger or WeaponId.ElectricCoil or WeaponId.InductionNet => WeaponImpact.Spark,
            _ => WeaponImpact.Metal
        };

        private static AudioClip Create(string label,
            (float Length, float Start, float End, float Body, float Metal, float Noise, float Pulse) sound, uint seed)
        {
            if (sound.Length <= 0) return null;
            var samples = new float[Mathf.RoundToInt(sound.Length * SampleRate)];
            float phase = 0, lowNoise = 0, slowNoise = 0, peak = 0;
            uint random = 0x9e3779b9u ^ seed;
            for (int i = 0; i < samples.Length; i++)
            {
                random = unchecked(random * 1664525u + 1013904223u);
                float white = (random >> 8) / 8388608f - 1;
                lowNoise += (white - lowNoise) * .38f;
                slowNoise += (white - slowNoise) * .072f;
                float time = i / (float)SampleRate;
                float progress = i / (float)(samples.Length - 1);
                phase += Tau * Mathf.Lerp(sound.End, sound.Start, Mathf.Exp(-4 * progress)) / SampleRate;
                float pulse = sound.Pulse > 0 ? .59f + .41f * Mathf.Cos(Tau * sound.Pulse * time) : 1;
                float sweep = Mathf.Sin(phase) + .18f * Mathf.Sin(phase * 2);
                float metal = .44f * Mathf.Sin(phase * 2.41f) + .30f * Mathf.Sin(phase * 4.63f);
                float transient = .23f * Mathf.Exp(-11 * progress) * (white - lowNoise);
                float texture = .90f * (lowNoise - slowNoise) + .52f * slowNoise;
                float edge = Mathf.Min(1, Mathf.Min(time / .002f, (sound.Length - time) / .024f));
                float envelope = edge * Mathf.Exp(-3.4f * progress);
                float sample = envelope * (.65f * sound.Body * sweep + pulse * (sound.Metal * metal + sound.Noise * texture) + transient);
                samples[i] = sample;
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }
            float gain = .72f / Mathf.Max(.72f, peak);
            for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
            var clip = AudioClip.Create(label, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
