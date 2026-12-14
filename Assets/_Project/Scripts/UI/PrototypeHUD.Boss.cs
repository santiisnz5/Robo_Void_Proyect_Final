using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed partial class PrototypeHUD
    {
        private int displayedBossHealth = -1, displayedBossMaximum = -1, displayedBossPercent = -1;
        private string bossHealthText = "";
        private string bossShieldStatus;
        private readonly string[] pillarLabels = new string[4];

        public bool BossHealthVisible => session != null && session.Ready && session.Boss != null &&
            session.Boss.gameObject.activeInHierarchy && !session.Boss.Health.IsDead &&
            session.State != RunState.MainMenu && session.State != RunState.Transitioning &&
            session.State != RunState.Dead && session.State != RunState.Victory;

        public float BossHealthFraction => BossHealthVisible ? Mathf.Clamp01(session.Boss.Health.Current / session.Boss.Health.Maximum) : 0;

        public string BossHealthText
        {
            get
            {
                if (!BossHealthVisible) return "";
                int current = Mathf.CeilToInt(session.Boss.Health.Current);
                int maximum = Mathf.CeilToInt(session.Boss.Health.Maximum);
                int percent = Mathf.RoundToInt(BossHealthFraction * 100);
                if (current != displayedBossHealth || maximum != displayedBossMaximum || percent != displayedBossPercent)
                {
                    displayedBossHealth = current; displayedBossMaximum = maximum; displayedBossPercent = percent;
                    bossHealthText = $"VIDA {current:N0} / {maximum:N0} · {percent}%";
                }
                return bossHealthText;
            }
        }

        private void DrawBossHealth()
        {
            if (!BossHealthVisible) return;
            bool final = session.Campaign.IsFinalStage;
            bool shielded = session.BossShielded;
            Color accent = shielded ? VoxelPalette.PortalVortex :
                final ? VoxelPalette.EnemyCore : GuardianPortal.StageAccent(session.Campaign.StageIndex);
            var plate = new Rect(451, 132, 464, 36);
            CutCorners(plate, 4, new Color(HudInk.r, HudInk.g, HudInk.b, .80f));
            DrawPixelTextShadow(new Rect(460, 135, 104, 16), final ? "JEFE FINAL" : "GUARDIÁN",
                1.5f, HudText, TextAnchor.MiddleLeft);

            string status = shielded ? bossShieldStatus : session.Boss.AttackLabel;
            var statusRect = new Rect(563, 135, 167, 16);
            DrawPixelTextShadow(statusRect, status, FitPixel(status, statusRect.width - 2, 1.4f, .9f),
                shielded ? (Color)MenuText : (Color)MenuGold, TextAnchor.MiddleCenter);

            string health = BossHealthText;
            var healthRect = new Rect(735, 135, 171, 16);
            DrawPixelTextShadow(healthRect, health, FitPixel(health, healthRect.width - 2, 1.35f, .85f),
                HudText, TextAnchor.MiddleRight);
            PixelMeter(new Rect(460, 155, 446, 7), BossHealthFraction, accent);
        }

        private void DrawMinibossHealth()
        {
            if (hudCamera == null) return;
            Matrix4x4 toHud = GUI.matrix.inverse;
            foreach (var enemy in session.Enemies)
            {
                if (!TryGetMinibossHealthBar(hudCamera, enemy, out Vector3 screen, out float fraction)) continue;
                Vector3 anchor = toHud.MultiplyPoint3x4(new Vector3(screen.x, Screen.height - screen.y));
                float x = Mathf.Clamp(anchor.x - 55, 6, 1250);
                float y = Mathf.Max(48, anchor.y - 16);
                Color red = VoxelPalette.EnemyCore;
                PixelFrame(new Rect(x, y, 110, 14), red, HudInk);
                PixelMeter(new Rect(x + 3, y + 3, 104, 8), fraction, red);
            }
        }

        private bool TryGetMinibossHealthBar(Camera camera, EnemyController enemy, out Vector3 screen, out float fraction)
        {
            screen = default;
            fraction = 0;
            if (enemy == null || enemy.Kind != EnemyKind.Miniboss || !enemy.gameObject.activeInHierarchy ||
                enemy.Health.IsDead || enemy.IsEmerging || enemy.MinibossHealthAnchor is not Vector3 anchor) return false;

            screen = camera.WorldToScreenPoint(anchor);
            Rect bounds = camera.pixelRect;
            if (!ContainsProjection(screen) && !ContainsProjection(camera.WorldToScreenPoint(enemy.AimPoint))) return false;
            if (Physics.Linecast(camera.transform.position, enemy.AimPoint, session.Settings.solidWorld, QueryTriggerInteraction.Ignore))
                return false;
            screen.x = Mathf.Clamp(screen.x, bounds.xMin, bounds.xMax);
            screen.y = Mathf.Clamp(screen.y, bounds.yMin, bounds.yMax);
            fraction = Mathf.Clamp01(enemy.Health.Current / enemy.Health.Maximum);
            return true;

            bool ContainsProjection(Vector3 point) =>
                point.z > camera.nearClipPlane && point.z <= camera.farClipPlane &&
                bounds.Contains(new Vector2(point.x, point.y));
        }

        private void RefreshPillarLabels()
        {
            var final = session.World?.Current?.Final;
            if (final == null) return;
            Vector3 player = session.Player.transform.position;
            int activePillar = -1;
            for (int i = 0; i < final.Pillars.Length; i++)
            {
                var pillar = final.Pillars[i];
                pillarLabels[i] = "Pilar " + (i + 1) + " · " + (pillar.Reward.Ready ? "RECOMPENSA PENDIENTE" :
                    pillar.Disabled ? "DESACTIVADO" : Bearing(pillar.transform.position));
                if (!pillar.Disabled && pillar.Contains(player)) activePillar = i;
            }
            bossShieldStatus = activePillar < 0
                ? $"ESCUDO · PILARES {final.DisabledCount}/{final.Pillars.Length}"
                : $"PILAR {activePillar + 1} · {Mathf.FloorToInt(final.Pillars[activePillar].Progress)}/{ShieldPillar.ChannelSeconds:0} S";
        }
    }
}
