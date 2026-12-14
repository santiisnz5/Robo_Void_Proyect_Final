using UnityEngine;
namespace RobotSurvivor.Prototype
{
    public sealed class IndustrialLaserWeapon : WeaponBase
    {
        private float active, tick, visual;
        private readonly EnemyController[] locked;
        private readonly int[] versions;
        public float ActiveSeconds => active;
        public IndustrialLaserWeapon(GameSession s,AutoWeapon c) : base(s,c,WeaponId.IndustrialLaser)
        { locked = new EnemyController[s.Settings.maxProjectilesPerAttack]; versions = new int[locked.Length]; }
        public override void Reset() { base.Reset(); active = tick = visual = 0; System.Array.Clear(locked,0,locked.Length); }
        protected override bool TryActivate()
        { if (Select(Count) == 0) return false; active = Definition.duration; tick = visual = 0; return true; }
        public override void Tick(float dt)
        {
            if (!Session.IsPlaying || Level == 0) return;
            if (active <= 0) { base.Tick(dt); return; }
            active -= dt; tick -= dt; visual -= dt;
            int found = Select(Targets.Length);
            for (int i = 0; i < Count; i++)
            {
                var current = locked[i];
                if (current != null && current.Version == versions[i] && (current.AimPoint-FirePoint).sqrMagnitude <= Range*Range && Session.Targets.Visible(FirePoint,current)) continue;
                locked[i] = null;
                for (int j = 0; j < found; j++)
                {
                    bool used = false;
                    for (int other = 0; other < Count; other++) if (other != i && locked[other] == Targets[j]) { used = true; break; }
                    if (!used) { locked[i] = Targets[j]; break; }
                }
                if (locked[i] == null && found > 0) locked[i] = Targets[i%found];
                versions[i] = locked[i] != null ? locked[i].Version : 0;
            }
            bool hurt = tick <= 0, draw = visual <= 0;
            if (locked[0] != null) Controller.AimVisual(Id,locked[0].AimPoint,dt);
            if (hurt) tick = Definition.tickInterval/Session.Stats.AttackRate;
            if (draw) visual = .05f;
            for (int i = 0; i < Count && Session.IsPlaying; i++)
            {
                var enemy = locked[i];
                if (enemy == null || enemy.Version != versions[i] || !Session.Targets.Visible(FirePoint,enemy)) continue;
                if (draw) Session.ShowWeaponBeam(FirePoint,enemy.AimPoint,ArsenalCatalog.Color(Id),.075f,.075f,false);
                if (hurt) { Session.ShowWeaponImpact(Id,enemy.AimPoint); Session.DamageEnemy(enemy,Damage); }
            }
        }
    }
    public sealed class PlasmaRadiatorWeapon : WeaponBase
    {
        public PlasmaRadiatorWeapon(GameSession s,AutoWeapon c) : base(s,c,WeaponId.PlasmaRadiator) { }
        protected override bool TryActivate()
        {
            int found = Select(Count); if (found == 0) return false;
            Controller.AimVisual(Id,Targets[0].AimPoint,Session.Stats.WeaponCooldown(Id));
            float cos = Mathf.Cos(Definition.coneAngle*.5f*Mathf.Deg2Rad);
            for (int nozzle = 0; nozzle < Count && Session.IsPlaying; nozzle++)
            {
                Vector3 axis = (Targets[nozzle%found].AimPoint-FirePoint).normalized;
                for (int i = Session.Enemies.Count-1; i >= 0 && Session.IsPlaying; i--)
                {
                    var enemy = Session.Enemies[i]; Vector3 d = enemy.AimPoint-FirePoint;
                    if (d.sqrMagnitude <= Range*Range && Vector3.Dot(axis,d.normalized) >= cos && Session.Targets.Visible(FirePoint,enemy))
                        Session.DamageEnemy(enemy,Damage,.5f);
                }
                for (int spark = 0; spark < 5; spark++)
                {
                    Vector3 direction = Quaternion.Euler((spark%3-1)*8,(spark-2)*Definition.coneAngle/6,0)*axis;
                    Session.Deploy(Id,FirePoint,direction*(Range/.24f),0,WeaponActorMode.Spark,spark);
                }
            }
            return true;
        }
    }
    public sealed class GravityPulseWeapon : WeaponBase
    {
        private bool[] covered;
        public GravityPulseWeapon(GameSession s,AutoWeapon c) : base(s,c,WeaponId.GravityPulse) { covered = new bool[s.Settings.enemyPoolSize]; }
        protected override bool TryActivate()
        {
            int found = SelectAll(); if (found == 0) return false;
            if (found > covered.Length) System.Array.Resize(ref covered, Targets.Length);
            System.Array.Clear(covered,0,found);
            float cos = Mathf.Cos(Definition.coneAngle*.5f*Mathf.Deg2Rad);
            int coverage = Mathf.CeilToInt(360/Definition.coneAngle);
            int waves = Mathf.Min(Count,coverage);
            Vector3 primary = Vector3.forward;
            for (int wave = 0; wave < waves && Session.IsPlaying; wave++)
            {
                int best = -1, density = 0;
                for (int candidate = 0; candidate < found; candidate++)
                {
                    if (covered[candidate]) continue;
                    int count = 0; Vector3 axis = (Targets[candidate].AimPoint-FirePoint).normalized;
                    for (int j = 0; j < found; j++)
                        if (!covered[j] && Vector3.Dot(axis,(Targets[j].AimPoint-FirePoint).normalized) >= cos) count++;
                    if (count > density) { density = count; best = candidate; }
                }
                Vector3 direction = wave > 0 && (waves == coverage || best < 0) ?
                    Quaternion.AngleAxis(wave*360f/waves,Vector3.up)*primary :
                    best >= 0 ? (Targets[best].AimPoint-FirePoint).normalized : primary;
                if (wave == 0) primary = direction;
                for (int i = 0; i < found && Session.IsPlaying; i++)
                {
                    var enemy = Targets[i];
                    if (covered[i] || !Session.Targets.Visible(FirePoint,enemy) || Vector3.Dot(direction,(enemy.AimPoint-FirePoint).normalized) < cos) continue;
                    covered[i] = true; enemy.Push((enemy.AimPoint-FirePoint).normalized*Definition.knockback); Session.DamageEnemy(enemy,Damage);
                }
                for (int particle = 0; particle < 9; particle++)
                {
                    Vector3 ray = Quaternion.AngleAxis((particle-4)*Definition.coneAngle/8,Vector3.up)*direction;
                    Session.Deploy(Id,FirePoint,ray*(Range/.24f),0,WeaponActorMode.Spark,particle);
                }
            }
            return true;
        }
    }
}
