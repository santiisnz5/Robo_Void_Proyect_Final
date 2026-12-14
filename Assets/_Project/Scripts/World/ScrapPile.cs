using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public enum ScrapReward { Experience, Attributes, Magnet, DoubleExperience }

    public sealed class ScrapPile : MonoBehaviour
    {
        private GameObject locator, pickup;
        private MeshFilter pickupMesh;
        private float pickupTime;
        public ScrapReward Reward { get; private set; }
        public bool Searched { get; private set; }
        public bool HasPickup => pickup != null && pickup.activeInHierarchy;
        public static readonly Color32 MarkerColor = new Color32(207, 239, 98, 255);

        internal static ScrapPile Create(VoxelArtSet art, ScrapVoxelModels models, Transform parent, Material steel)
        {
            var root = new GameObject("Montón de chatarra") { layer = 14 };
            root.transform.SetParent(parent, false);
            var pile = root.AddComponent<ScrapPile>();
            var body = art.Place("Escombros voxel", models.Pile, root.transform, Vector3.zero, 14);
            body.GetComponent<Renderer>().sharedMaterial = steel;
            pile.locator = art.Place("Señal de botín", models.Locator, root.transform, Vector3.up * .92f, 14);
            pile.locator.transform.localScale = Vector3.one * .43f;
            pile.pickup = art.Place("Recompensa de chatarra", models.Attributes, root.transform, Vector3.zero, 14);
            pile.pickupMesh = pile.pickup.GetComponent<MeshFilter>();
            pile.pickup.SetActive(false);
            return pile;
        }

        internal void Prepare(Vector3 position, float yaw, ScrapReward reward, ScrapVoxelModels models)
        {
            transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            Reward = reward;
            Searched = false;
            pickupTime = 0;
            pickupMesh.sharedMesh = models.Pickup(reward);
            pickup.SetActive(false);
            locator.SetActive(true);
            gameObject.SetActive(true);
        }

        internal void Open()
        {
            Searched = true;
            locator.SetActive(false);
            if (Reward == ScrapReward.Experience) return;
            pickupTime = 0;
            pickup.transform.SetLocalPositionAndRotation(Vector3.up * .8f, Quaternion.identity);
            pickup.SetActive(true);
        }

        internal void Tick(GameSession session, float dt)
        {
            if (!HasPickup) return;
            pickupTime += dt;
            Transform model = pickup.transform;
            float rise = Mathf.SmoothStep(.8f, 1.24f, pickupTime / .22f);
            model.localPosition = Vector3.up * (rise + Mathf.Sin(pickupTime * 5) * .07f);
            model.localRotation = Quaternion.Euler(0, pickupTime * 145, 0);
            Vector3 center = session.Player.transform.position + Vector3.up;
            if (pickupTime < .22f || (center - model.position).sqrMagnitude > 2.25f ||
                Physics.Linecast(model.position, center, session.Settings.solidWorld, QueryTriggerInteraction.Ignore)) return;
            pickup.SetActive(false);
            session.CollectScrapPower(Reward);
        }
    }
}
