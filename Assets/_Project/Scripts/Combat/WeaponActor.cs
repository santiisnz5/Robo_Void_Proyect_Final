using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public enum WeaponActorMode { AcidCanister, AcidPuddle, Drone, Mine, Spark }
    /// <summary>Prewarmed tactical units. All timers use scaled gameplay time and all targets carry pool generations.</summary>
    public sealed class WeaponActor : MonoBehaviour
    {
        private GameSession session;
        private MeshFilter mesh;
        private WeaponActorMode mode;
        private Vector3 start, destination, velocity;
        private float damage, age, lifetime, tick, travelTime, visualTime, areaRadius;
        private int ordinal, state, version, burst;
        private EnemyController target;
        private EnemyController[] candidates;
        private bool leased;
        private Mesh puddleMesh;
        private Vector3[] puddleSource, puddleVertices;
        private Renderer visual;
        private MaterialPropertyBlock emission;
        public WeaponId Id { get; private set; }
        public WeaponActorMode Mode => mode;
        private WeaponDefinition Def => session.Catalog.Weapon(Id);
        private void Awake() { mesh = GetComponent<MeshFilter>(); visual = GetComponent<Renderer>(); emission = new MaterialPropertyBlock(); }
        public void PrewarmPuddle(VoxelArtSet art)
        {
            puddleMesh = Instantiate(art.acidPuddle);
            puddleSource = art.acidPuddle.vertices; puddleVertices = new Vector3[puddleSource.Length];
        }
        public void Launch(GameSession owner, WeaponId id, Vector3 from, Vector3 to, float amount, WeaponActorMode kind, int index)
        {
            session = owner; Id = id; mode = kind; start = from; destination = to; damage = amount;
            age = tick = visualTime = 0; ordinal = index; state = burst = 0; target = null; version = 0; leased = true;
            if (candidates == null) candidates = new EnemyController[owner.Settings.enemyPoolSize];
            lifetime = kind == WeaponActorMode.Spark ? .24f : Def.duration;
            areaRadius = owner.Stats.WeaponAreaRadius(id);
            travelTime = kind == WeaponActorMode.Mine ? .45f : Mathf.Clamp(Vector3.Distance(from,to)/14,.35f,1.8f);
            transform.SetPositionAndRotation(from,Quaternion.identity); transform.localScale = Vector3.one;
            visual.SetPropertyBlock(null);
            mesh.sharedMesh = kind == WeaponActorMode.AcidPuddle ? puddleMesh :
                kind == WeaponActorMode.Spark ? owner.Art.weaponImpacts[(int)id] : owner.Art.weaponProjectiles[(int)id];
            if (kind == WeaponActorMode.AcidPuddle)
            {
                transform.localScale = new Vector3(areaRadius,1,areaRadius);
                float lift = from.y-owner.World.Current.Terrain.Surface(from.x,from.z);
                if (lift < .8f) lift = 0;
                for (int i = 0; i < puddleVertices.Length; i++)
                {
                    Vector3 v = puddleSource[i];
                    v.y += owner.World.Current.Terrain.Surface(from.x+v.x*areaRadius,from.z+v.z*areaRadius)+.03f+lift-from.y;
                    puddleVertices[i] = v;
                }
                puddleMesh.vertices = puddleVertices; puddleMesh.RecalculateBounds();
            }
            if (kind == WeaponActorMode.Drone) transform.localScale = Vector3.one*.4f;
            if (kind == WeaponActorMode.Mine) transform.localScale = Vector3.one*.55f;
            if (kind == WeaponActorMode.Spark) { velocity = to; transform.localScale = Vector3.one*.5f; }
        }
        private bool TargetValid => target != null && target.Version == version && target.gameObject.activeSelf && !target.Health.IsDead;
        private void Update()
        {
            if (!leased || session == null || !session.IsPlaying) return;
            float dt = Time.deltaTime; age += dt; tick -= dt;
            switch (mode)
            {
                case WeaponActorMode.AcidCanister: TickCanister(); break;
                case WeaponActorMode.AcidPuddle: TickPuddle(); break;
                case WeaponActorMode.Drone: TickDrone(dt); break;
                case WeaponActorMode.Mine: TickMine(dt); break;
                case WeaponActorMode.Spark: MoveSpark(dt); break;
            }
            if (leased && age >= lifetime)
            {
                if (mode == WeaponActorMode.Drone)
                { session.ShowWeaponImpact(Id,transform.position); session.AreaDamage(transform.position,areaRadius,damage*2,ArsenalCatalog.Color(Id)); }
                Return();
            }
        }
        private void TickCanister()
        {
            float t = Mathf.Clamp01(age/travelTime);
            Vector3 next = Vector3.Lerp(start,destination,t)+Vector3.up*(4*t*(1-t))*Mathf.Clamp(Vector3.Distance(start,destination)*.22f,2,6);
            Vector3 path = next-transform.position;
            if (Physics.SphereCast(transform.position,.15f,path.normalized,out var hit,path.magnitude,session.Settings.solidWorld,QueryTriggerInteraction.Ignore))
            {
                Vector3 at = hit.point+hit.normal*.18f;
                if (Mathf.Abs(hit.normal.y) < .5f) at = session.World.Current.Terrain.Ground(at.x,at.z)+Vector3.up*.05f;
                session.Deploy(Id,at,at,damage,WeaponActorMode.AcidPuddle); Return(); return;
            }
            transform.position = next; transform.Rotate(160*Time.deltaTime,90*Time.deltaTime,0);
            if (t >= 1)
            { session.Deploy(Id,destination+Vector3.up*.05f,destination,damage,WeaponActorMode.AcidPuddle); Return(); }
        }
        private void TickPuddle()
        {
            emission.SetFloat("_EmissionStrength",2.5f+.6f*Mathf.Sin(age*8)); visual.SetPropertyBlock(emission);
            if (tick > 0) return;
            tick = Def.tickInterval/session.Stats.AttackRate;
            Vector3 origin = transform.position+Vector3.up*.6f;
            for (int i = session.Enemies.Count-1; i >= 0 && session.IsPlaying; i--)
            {
                var enemy = session.Enemies[i];
                if ((enemy.AimPoint-origin).sqrMagnitude > areaRadius*areaRadius || !session.Targets.Visible(origin,enemy)) continue;
                enemy.Slow(Def.slow,Mathf.Max(.6f,tick*1.5f)); session.DamageEnemy(enemy,damage);
            }
        }
        private void TickDrone(float dt)
        {
            if (age < .45f)
            {
                float a = ordinal*2.39996f+age*4;
                MoveFlight(session.Player.transform.position+new Vector3(Mathf.Cos(a)*1.8f,2.5f,Mathf.Sin(a)*1.8f),dt*10);
                return;
            }
            float range = session.Stats.WeaponRange(Id);
            if (!TargetValid || !session.Targets.Visible(transform.position,target) || (target.AimPoint-transform.position).sqrMagnitude > range*range)
            {
                int found = session.Targets.Select(transform.position,session.Stats.WeaponRange(Id),candidates,candidates.Length);
                target = found > 0 ? candidates[ordinal%found] : null; version = target != null ? target.Version : 0;
            }
            Vector3 wanted = session.Player.transform.position+new Vector3(Mathf.Cos(age+ordinal)*2,2.5f,Mathf.Sin(age+ordinal)*2);
            if (TargetValid)
            {
                Vector3 offset = transform.position-target.AimPoint;
                wanted = target.AimPoint+offset.normalized*3.5f+Vector3.up*.8f;
                Vector3 aim = target.AimPoint-transform.position;
                if (aim.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(aim);
                if (tick <= 0 && session.Targets.Visible(transform.position,target))
                {
                    session.FireWeapon(Id,transform.position,aim.normalized,damage,target,ProjectileKind.DroneBolt);
                    burst++; tick = burst < 3 ? .09f/session.Stats.AttackRate : Def.tickInterval/session.Stats.AttackRate;
                    if (burst >= 3) burst = 0;
                }
            }
            MoveFlight(wanted,dt*8);
        }
        private void MoveFlight(Vector3 wanted, float distance)
        {
            Vector3 path = Vector3.ClampMagnitude(wanted-transform.position,distance);
            if (Physics.SphereCast(transform.position,.25f,path.normalized,out var hit,path.magnitude,session.Settings.solidWorld,QueryTriggerInteraction.Ignore))
                path = path.normalized*Mathf.Max(0,hit.distance-.04f);
            transform.position += path;
        }
        private void TickMine(float dt)
        {
            if (state == 0)
            {
                float t = Mathf.Clamp01(age/travelTime);
                Vector3 next = Vector3.Lerp(start,destination,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*1.5f;
                Vector3 path = next-transform.position;
                if (Physics.SphereCast(transform.position,.15f,path.normalized,out var hit,path.magnitude,session.Settings.solidWorld,QueryTriggerInteraction.Ignore))
                { destination = hit.point+hit.normal*.2f; t = 1; }
                transform.position = t >= 1 ? destination : next;
                if (t >= 1) { state = 1; tick = 0; }
                return;
            }
            if (state == 1)
            {
                if (tick > 0) return; tick = .08f;
                int found = session.Targets.Select(transform.position+Vector3.up*.4f,Def.areaRadius,candidates,1);
                if (found == 0) return;
                target = candidates[0]; version = target.Version; state = 2; start = transform.position; visualTime = 0;
            }
            if (state == 2)
            {
                if (!TargetValid || !session.Targets.Visible(transform.position+Vector3.up*.1f,target))
                { state = 1; target = null; transform.position = session.World.Current.Terrain.Ground(transform.position.x,transform.position.z)+Vector3.up*.1f; return; }
                visualTime += dt;
                transform.position = Vector3.Lerp(start,target.AimPoint,Mathf.Clamp01(visualTime/.18f));
                if (visualTime >= .18f) { state = 3; tick = .4f; }
            }
            else if (state == 3)
            {
                if (TargetValid) transform.position = target.AimPoint+Vector3.up*.15f;
                if (tick <= 0 || !TargetValid)
                { session.ShowWeaponImpact(Id,transform.position); session.AreaDamage(transform.position,areaRadius,damage,ArsenalCatalog.Color(Id)); Return(); }
            }
        }
        private void MoveSpark(float dt)
        {
            Vector3 path = velocity*dt;
            if (Physics.SphereCast(transform.position,.06f,path.normalized,out _,path.magnitude,session.Settings.solidWorld,QueryTriggerInteraction.Ignore))
            { Return(); return; }
            transform.position += path; transform.Rotate(180*dt,260*dt,0);
        }
        private void Return()
        { if (!leased) return; leased = false; target = null; session.ReturnWeaponActor(this); }
        private void OnDisable() { leased = false; target = null; }
        private void OnDestroy() { if (puddleMesh != null) Destroy(puddleMesh); }
    }
}
