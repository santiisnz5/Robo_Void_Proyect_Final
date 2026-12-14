using System.Collections.Generic;
using UnityEngine;
namespace RobotSurvivor.Prototype
{
    public sealed class OrbitalSawWeapon : WeaponBase
    {
        private readonly Transform[] blades;
        private readonly Vector3[] previous;
        private readonly Dictionary<EnemyController, (int Version, float Next)> hits;
        private float angle;
        private int visible;
        public int ActiveBlades => visible;
        public float OrbitAngle => angle;
        public OrbitalSawWeapon(GameSession s, AutoWeapon c, Transform prefab) : base(s,c,WeaponId.OrbitalSaw)
        {
            blades = new Transform[s.Settings.maxProjectilesPerAttack]; previous = new Vector3[blades.Length];
            hits = new Dictionary<EnemyController, (int,float)>(s.Settings.enemyPoolSize);
            for (int i = 0; i < blades.Length; i++) { blades[i] = Object.Instantiate(prefab,c.transform); blades[i].gameObject.SetActive(false); }
        }
        public override void Reset()
        {
            base.Reset(); angle = 0; visible = 0; hits.Clear();
            foreach (var blade in blades) blade.gameObject.SetActive(false);
        }
        internal override void RefreshCooldown()
        {
            base.RefreshCooldown();
            hits.Clear();
        }
        protected override bool TryActivate() => Level > 0;
        public override void Tick(float dt)
        {
            if (!Session.IsPlaying || Level == 0) return;
            int count = Count; bool redistributed = visible != count;
            if (redistributed) { for (int i = 0; i < blades.Length; i++) blades[i].gameObject.SetActive(i < count); visible = count; }
            angle = Mathf.Repeat(angle + dt * 2.8f * Session.Stats.AttackRate, Mathf.PI * 2);
            Vector3 center = Controller.transform.position + Vector3.up * 1.04f;
            for (int i = 0; i < count; i++)
            {
                float a = angle + i * Mathf.PI * 2 / count;
                var position = center + new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)) * Range;
                previous[i] = redistributed ? position : blades[i].position;
                blades[i].SetPositionAndRotation(position, Quaternion.Euler(0,a * Mathf.Rad2Deg * 3,0));
            }
            for (int n = Session.Enemies.Count - 1; n >= 0 && Session.IsPlaying; n--)
            {
                var enemy = Session.Enemies[n]; Vector3 p = enemy.AimPoint;
                float reach = .5f + enemy.transform.localScale.x * .46f;
                if ((p-center).sqrMagnitude > (Range+reach)*(Range+reach) ||
                    hits.TryGetValue(enemy,out var hit) && hit.Version == enemy.Version && Time.time < hit.Next) continue;
                for (int i = 0; i < count; i++)
                {
                    Vector3 path = blades[i].position - previous[i];
                    float t = Mathf.Clamp01(Vector3.Dot(p-previous[i],path)/Mathf.Max(.0001f,path.sqrMagnitude));
                    if ((p-previous[i]-path*t).sqrMagnitude > reach*reach || !Session.Targets.Visible(FirePoint,enemy)) continue;
                    hits[enemy] = (enemy.Version,Time.time+Session.Stats.WeaponCooldown(Id));
                    Session.ShowWeaponImpact(Id,p); Session.DamageEnemy(enemy,Damage); break;
                }
            }
        }
    }
}
