using UnityEngine;
namespace RobotSurvivor.Prototype
{
    public sealed class ElectricCoilWeapon : WeaponBase
    {
        private readonly EnemyController[] visited;
        private readonly Vector3[] roots;
        public ElectricCoilWeapon(GameSession s,AutoWeapon c) : base(s,c,WeaponId.ElectricCoil)
        { visited = new EnemyController[s.Settings.enemyPoolSize]; roots = new Vector3[s.Settings.maxProjectilesPerAttack]; }
        protected override bool TryActivate()
        {
            int found = Select(Count); if (found == 0) return false;
            int jumps = Session.Stats.CoilJumps;
            float chainRange = Session.Stats.CoilChainRange;
            for (int ray = 0; ray < Count; ray++) roots[ray] = Targets[ray%found].AimPoint;
            for (int ray = 0; ray < Count && Session.IsPlaying; ray++)
            {
                Session.ShowWeaponBeam(FirePoint,roots[ray],ArsenalCatalog.Color(Id),.075f,.14f,true);
                Session.DamageEnemy(Targets[ray%found],Damage);
            }
            for (int ray = 0; ray < Count && Session.IsPlaying; ray++)
            {
                Vector3 from = roots[ray]; int used = 0;
                for (int i = 0; i < found; i++) visited[used++] = Targets[i];
                for (int step = 1; step <= jumps && Session.IsPlaying; step++)
                {
                    EnemyController next = null;
                    float best = chainRange * chainRange;
                    for (int i = 0; i < Session.Enemies.Count; i++)
                    {
                        var candidate = Session.Enemies[i]; bool seen = false;
                        for (int j = 0; j < used; j++) if (visited[j] == candidate) { seen = true; break; }
                        float d = (candidate.AimPoint-from).sqrMagnitude;
                        if (!seen && d < best && Session.Targets.Visible(from,candidate)) { best = d; next = candidate; }
                    }
                    if (next == null || used >= visited.Length) break;
                    Vector3 to = next.AimPoint; visited[used++] = next;
                    Session.ShowWeaponBeam(from,to,ArsenalCatalog.Color(Id),.075f,.14f,true);
                    Session.DamageEnemy(next,Damage*Mathf.Pow(Definition.chainFalloff,step)); from = to;
                }
            }
            return true;
        }
    }
}
