using UnityEngine;

namespace RobotSurvivor.Prototype
{
    [CreateAssetMenu(menuName = "Robot Survivor/Ajustes del prototipo")]
    public sealed class PrototypeSettings : ScriptableObject
    {
        [Header("Movimiento")]
        [Min(1)] public float moveSpeed = 6;
        [Min(0.1f)] public float jumpHeight = 3.2f;
        public float gravity = -25;
        [Min(0.1f)] public float dodgeDuration = 0.18f;
        [Min(1)] public float dodgeSpeed = 18;
        [Min(0.2f)] public float dodgeCooldown = 2;
        [Header("Combate")]
        [Min(1)] public float playerHealth = 100;
        [Min(1)] public float damage = 14;
        [Min(1)] public float weaponRange = 22;
        [Min(0.1f)] public float shotInterval = 0.7f;
        [Min(1)] public float projectileSpeed = 25;
        [Min(0.1f)] public float projectileLifetime = 2;
        [Header("Enemigos y experiencia")]
        [Min(0.1f)] public float enemySpeed = 2.5f;
        [Min(1)] public float enemyDamage = 12;
        [Min(0.1f)] public float enemyAttackInterval = 1;
        [Tooltip("Segundos entre apariciones de refuerzos regulares.")]
        [Min(.1f)] public float spawnInterval = .45f;
        [Min(.001f)] public float enemyExperience = 1f;
        [Header("Rendimiento y presupuestos")]
        [Range(1, 32)] public int maxProjectilesPerAttack = 32;
        [Range(32, 512)] public int projectilePoolSize = 192;
        [Range(16, 128)] public int enemyProjectilePoolSize = 64;
        [Tooltip("Orbes preparadas al cargar. El juego crea más conforme se acumulan.")]
        [Range(32, 256)] public int experiencePoolSize = 96;
        [Range(8, 256)] public int beamPoolSize = 128;
        [Range(64, 512)] public int weaponActorPoolSize = 256;
        [Range(.01f,.25f)] public float lifestealHealthPerSecond = .1f;
        [Tooltip("Enemigos preparados al cargar. La reserva crece cuando hace falta.")]
        [Range(8, 256)] public int enemyPoolSize = 128;
        [Range(1, 32)] public int warmPerFrame = 12;
        [Range(.1f, .5f)] public float navigationInterval = .3f;
        [Header("Capas de la escena")]
        public LayerMask obstacles = 1 << 8;
        public LayerMask solidWorld = (1 << 8) | (1 << 9);
        public LayerMask projectileCollision = (1 << 8) | (1 << 9) | (1 << 10);
    }
}
