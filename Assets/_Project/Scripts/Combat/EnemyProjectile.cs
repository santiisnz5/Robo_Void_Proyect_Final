using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class EnemyProjectile : MonoBehaviour
    {
        internal const float SniperRadius = .085f;
        private const float SniperTravelLimit = 144f;
        private GameSession session;
        private Vector3 direction;
        private float life, damage, speed, radius;
        private MeshFilter mesh;
        public float Speed => speed;

        private void Awake() => mesh = GetComponent<MeshFilter>();

        public void Launch(GameSession owner, Vector3 at, Vector3 aim, float amount, bool sniper = false)
        {
            session = owner;
            direction = aim.normalized;
            transform.SetPositionAndRotation(at, sniper ? Quaternion.LookRotation(direction) : Quaternion.identity);
            transform.localScale = Vector3.one * (sniper ? 1f : .68f);
            mesh.sharedMesh = sniper ? owner.SniperArt.Shot : owner.Art.enemyShot;
            speed = sniper ? 60f : 9f;
            life = sniper ? SniperTravelLimit / speed : 5f;
            radius = sniper ? SniperRadius : .18f;
            damage = amount;
        }
        private void Update()
        {
            if (session == null || !session.IsPlaying) return;
            float travel = speed * Mathf.Min(life, Time.deltaTime);
            if (Physics.SphereCast(transform.position, radius, direction, out var hit, travel, session.Settings.solidWorld | (1 << 11), QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<ThirdPersonMotor>() != null) session.ReceiveProjectileDamage(damage);
                session.ReturnEnemyShot(this); return;
            }
            transform.position += direction * travel; life -= Time.deltaTime;
            if (life <= 0) session.ReturnEnemyShot(this);
        }
    }
}
