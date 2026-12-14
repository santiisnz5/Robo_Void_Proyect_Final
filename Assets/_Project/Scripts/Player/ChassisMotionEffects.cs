using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal sealed class ChassisMotionEffects : System.IDisposable
    {
        public const float PuddleRadius = 4.5f, PuddleDuration = 4f;
        private const float PuddleTick = .4f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Smoke = new Color32(60, 51, 50, 255);
        private readonly GameSession session;
        private readonly Particle[] particles = new Particle[40];
        private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        private Mesh cube, puddleMesh;
        private Transform puddle;
        private Vector3[] puddleSource, puddleVertices;
        private Vector3 puddleOrigin;
        private float puddleLife, puddleTimer;
        private int nextParticle;

        private struct Particle
        {
            public Transform Transform;
            public Renderer Renderer;
            public Vector3 Velocity;
            public float Life, Duration, Size;
            public bool Smoke;
        }

        public ChassisMotionEffects(GameSession session) => this.session = session;

        public void Prepare(RobotChassisId chassis)
        {
            if (chassis < RobotChassisId.AeroX) return;
            PrepareParticles();
            if (chassis != RobotChassisId.BioCore || puddle != null) return;
            var source = session.Art.acidPuddle;
            puddleMesh = Object.Instantiate(source);
            puddleMesh.name = "Foso tóxico";
            puddleSource = source.vertices;
            puddleVertices = new Vector3[puddleSource.Length];
            puddle = session.Art.Place("Foso tóxico", puddleMesh, session.RuntimeRoot, Vector3.zero).transform;
            puddle.gameObject.SetActive(false);
        }

        internal void PrepareParticles()
        {
            if (cube != null) return;
            var builder = new VoxelMeshBuilder(1, 1, 1);
            builder.Box(0, 0, 0, 1, 1, 1, Color.white, true);
            cube = builder.Build("Partícula de movimiento", Vector3.one * (VoxelMeshBuilder.Unit / 2));
            cube.UploadMeshData(true);
            for (int i = 0; i < particles.Length; i++)
            {
                var instance = session.Art.Place("Partícula de movimiento", cube, session.RuntimeRoot, Vector3.zero);
                particles[i].Transform = instance.transform;
                particles[i].Renderer = instance.GetComponent<Renderer>();
                instance.SetActive(false);
            }
        }

        internal void DeploymentExhaust(Vector3 left, Vector3 right)
        {
            Emit(left, Vector3.down * 5, VoxelPalette.Visor, .27f, .14f, false);
            Emit(right, Vector3.down * 5, VoxelPalette.Visor, .27f, .14f, false);
        }

        internal void DeploymentImpact(Vector3 feet)
        {
            Vector3 origin = feet + Vector3.up * .16f;
            Burst(origin, Smoke, 11, 3.3f, .53f, .25f, true);
            Burst(origin, VoxelPalette.Robot, 12, 5.8f, .37f, .11f);
        }

        public void Reset()
        {
            for (int i = 0; i < particles.Length; i++)
            {
                ref var particle = ref particles[i];
                particle.Life = 0;
                if (particle.Transform != null) particle.Transform.gameObject.SetActive(false);
            }
            puddleLife = 0;
            if (puddle != null) puddle.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (cube != null)
            {
                for (int i = 0; i < particles.Length; i++)
                {
                    ref var p = ref particles[i];
                    if (p.Life <= 0) continue;
                    p.Life -= dt;
                    if (p.Life <= 0) { p.Transform.gameObject.SetActive(false); continue; }
                    p.Transform.position += p.Velocity * dt;
                    p.Velocity *= Mathf.Exp(-3f * dt);
                    float width = p.Smoke ? Mathf.Lerp(1.5f, .4f, p.Life / p.Duration) : p.Life / p.Duration;
                    p.Transform.localScale = Vector3.one * (p.Size * width / VoxelMeshBuilder.Unit);
                }
            }
            if (puddleLife <= 0) return;
            puddleLife -= dt;
            if (puddleLife <= 0) { puddle.gameObject.SetActive(false); return; }
            puddleTimer -= dt;
            if (puddleTimer > 0) return;
            puddleTimer += PuddleTick;
            var terrain = session.World.Current.Terrain;
            for (int i = session.Enemies.Count - 1; i >= 0 && session.IsPlaying; i--)
            {
                var enemy = session.Enemies[i];
                Vector3 feet = enemy.transform.position;
                if (!StageWorld.InZone(feet, puddleOrigin, PuddleRadius) ||
                    feet.y > terrain.Ground(feet.x, feet.z).y + 1.2f) continue;
                if (session.Targets.Visible(puddleOrigin + Vector3.up * .6f, enemy))
                    session.ApplyAbilityDamage(enemy, 12f * PuddleTick * session.Stats.DamageMultiplier);
            }
        }

        public void Burst(Vector3 origin, Color hue, int count, float speed, float duration, float size, bool smoke = false)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + nextParticle) * 2.39996f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), .3f + i % 3 * .3f, Mathf.Sin(angle));
                Emit(origin + direction * (size * .4f), direction * speed, hue, duration, size, smoke);
            }
        }

        public void Trail(Vector3 at, Vector3 direction) =>
            Emit(at + Vector3.up * .55f, -direction * 2 + Vector3.up * .4f, AzelVoxelModels.Cyan, .28f, .26f, false);

        public void SkateTrail(Vector3 heel, Vector3 forward) =>
            Emit(heel, -forward * 2.3f + Vector3.up * .1f, VoxelPalette.Visor, .22f, .09f, false);

        private void Emit(Vector3 position, Vector3 velocity, Color color, float duration, float size, bool smoke)
        {
            if (cube == null) return;
            ref var p = ref particles[nextParticle];
            nextParticle = (nextParticle + 1) % particles.Length;
            p.Transform.SetPositionAndRotation(position, Quaternion.Euler(nextParticle * 19, nextParticle * 47, 0));
            p.Transform.localScale = Vector3.one * (size / VoxelMeshBuilder.Unit);
            tint.SetColor(BaseColor, color);
            p.Renderer.SetPropertyBlock(tint);
            p.Transform.gameObject.SetActive(true);
            p.Velocity = velocity;
            p.Life = p.Duration = duration;
            p.Size = size;
            p.Smoke = smoke;
        }

        public void PyrosBlast(Vector3 feet)
        {
            const float radius = 4f;
            Vector3 origin = feet + Vector3.up * .55f;
            session.ShowEffect(feet + Vector3.up * .09f, PyrosVoxelModels.Flame, radius);
            Burst(origin, Smoke, 8, 1.6f, .65f, .34f, true);
            Burst(origin, PyrosVoxelModels.Flame, 12, 5f, .42f, .18f);
            foreach (var enemy in session.Enemies)
            {
                Vector3 delta = enemy.AimPoint - origin;
                if (delta.sqrMagnitude > radius * radius || !session.Targets.Visible(origin, enemy)) continue;
                Vector3 away = Vector3.ProjectOnPlane(delta, Vector3.up);
                enemy.Push((away.sqrMagnitude > .001f ? away.normalized : session.Player.transform.forward) * 11f);
            }
        }

        public void TeslaArc(Vector3 feet)
        {
            const float radius = 3.4f;
            Vector3 origin = feet + Vector3.up * .55f;
            session.ShowEffect(feet + Vector3.up * .09f, VoxelPalette.Coil, radius);
            Burst(origin, VoxelPalette.Coil, 7, 3f, .28f, .12f);
            int beams = 0;
            for (int i = session.Enemies.Count - 1; i >= 0 && session.IsPlaying; i--)
            {
                var enemy = session.Enemies[i];
                if ((enemy.AimPoint - origin).sqrMagnitude > radius * radius ||
                    (enemy == session.Boss && session.BossShielded) || !session.Targets.Visible(origin, enemy)) continue;
                enemy.Stun(.65f);
                if (beams++ < 6) session.ShowWeaponBeam(origin, enemy.AimPoint, VoxelPalette.Coil, .08f, .18f, true);
                session.ApplyAbilityDamage(enemy, 10f * session.Stats.DamageMultiplier);
            }
        }

        public void ToxicStomp(Vector3 feet)
        {
            session.ShowEffect(feet + Vector3.up * .09f, BioCoreVoxelModels.ReactorGreen, PuddleRadius);
            Burst(feet + Vector3.up * .25f, BioCoreVoxelModels.ReactorGreen, 10, 3.5f, .45f, .15f);
            var terrain = session.World.Current.Terrain;
            puddleOrigin = terrain.Ground(feet.x, feet.z);
            for (int i = 0; i < puddleVertices.Length; i++)
            {
                Vector3 v = puddleSource[i];
                v.y += terrain.Surface(puddleOrigin.x + v.x * PuddleRadius, puddleOrigin.z + v.z * PuddleRadius)
                    - puddleOrigin.y + .04f;
                puddleVertices[i] = v;
            }
            puddleMesh.vertices = puddleVertices;
            puddleMesh.RecalculateBounds();
            puddle.position = puddleOrigin;
            puddle.localScale = new Vector3(PuddleRadius, 1, PuddleRadius);
            puddle.gameObject.SetActive(true);
            puddleLife = PuddleDuration;
            puddleTimer = PuddleTick;
        }

        public void Dispose()
        {
            if (cube != null) Object.Destroy(cube);
            if (puddleMesh != null) Object.Destroy(puddleMesh);
        }
    }
}
