using UnityEngine;
namespace RobotSurvivor.Prototype
{
    public sealed class ExperiencePickup : MonoBehaviour
    {
        private GameSession session;
        private MeshFilter model;
        private bool claimed, magnetized;
        public ExperienceRarity Rarity { get; private set; }
        internal long RewardUnits { get; private set; }
        internal int ActiveIndex { get; set; }

        private void Awake() => model = GetComponent<MeshFilter>();

        internal void Initialize(GameSession owner, ExperienceRarity rarity, long units, Vector3 position, int activeIndex)
        {
            session = owner;
            RewardUnits = units;
            ActiveIndex = activeIndex;
            transform.position = position;
            claimed = magnetized = false;
            SetRarity(rarity);
        }

        internal void AttractFromAnywhere() => magnetized = true;

        private void SetRarity(ExperienceRarity rarity)
        {
            Rarity = rarity;
            model.sharedMesh = session.GetExperienceMesh(rarity);
        }
        private void Update()
        {
            if (session == null || !session.IsPlaying || claimed) return;
            Vector3 target = session.Player.transform.position + Vector3.up * .7f;
            float distanceSquared = (transform.position - target).sqrMagnitude;
            if (magnetized || distanceSquared <= session.Stats.PickupRange * session.Stats.PickupRange)
            {
                float speed = magnetized ? Mathf.Max(24, Mathf.Sqrt(distanceSquared) * 2.2f) : 12;
                transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            }
            if ((transform.position - target).sqrMagnitude > .49f) return;
            claimed = true;
            session.CollectExperience(this);
        }
    }
}
