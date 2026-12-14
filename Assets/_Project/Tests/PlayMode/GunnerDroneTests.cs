using System.Collections;
using NUnit.Framework;
using RobotSurvivor.Prototype;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RobotSurvivor.Tests
{
    public sealed class GunnerDroneTests
    {
        private GameSession session;

        [UnityTest] public IEnumerator HoveringGunnerShootsFromItsEyeRespectsCoverAndResetsWhenPooled()
        {
            yield return SceneManager.LoadSceneAsync("02_VoxelRoguelike");
            session = Object.FindAnyObjectByType<GameSession>();
            float deadline = Time.realtimeSinceStartup + 60;
            while (!session.Ready && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.True(session.Ready, session.LoadingError);
            session.BeginRun(true); session.Weapon.enabled = false; session.DebugInvulnerability();
            for (int i = session.Enemies.Count - 1; i >= 0; i--) session.RemoveLostEnemy(session.Enemies[i]);
            var gunner = session.RentEnemy();
            gunner.Initialize(session, new Vector3(0, .05f, -7), false, 100, EnemyKind.Gunner);
            var visual = gunner.GetComponent<EnemyVisual>();
            Assert.True(visual.IsDrone); Assert.False(visual.IsTank);
            Assert.False(gunner.transform.Find("Robot enemigo").gameObject.activeSelf);
            var drone = gunner.GetComponentInChildren<GunnerDroneVisual>();
            var rotor = drone.transform.Find("Hélice izquierdo");
            Assert.NotNull(rotor);
            Quaternion rest = rotor.localRotation; Vector3 start = gunner.transform.position;
            yield return new WaitForSeconds(.25f);
            Assert.Greater(gunner.transform.position.z, start.z);
            Assert.Greater(Quaternion.Angle(rest, rotor.localRotation), 1);
            Assert.That(gunner.AimPoint.y - gunner.transform.position.y, Is.InRange(1.05f, 1.2f));
            Assert.Greater(Vector3.Distance(gunner.FirePoint, gunner.AimPoint), .5f);
            Assert.Less(Vector3.Distance(gunner.FirePoint, drone.FirePoint), .0001f);
            session.OpenInventory(); rest = rotor.localRotation; Vector3 hover = drone.transform.localPosition;
            yield return null; yield return null; yield return null;
            Assert.AreEqual(rest, rotor.localRotation); Assert.AreEqual(hover, drone.transform.localPosition);
            session.CloseInventory();
            bool fired = false; deadline = Time.realtimeSinceStartup + 5;
            while (!fired && Time.realtimeSinceStartup < deadline)
            {
                foreach (var shot in Object.FindObjectsByType<EnemyProjectile>())
                    if (shot.gameObject.activeSelf && Vector3.Distance(shot.transform.position, gunner.FirePoint) < 1.5f) fired = true;
                yield return null;
            }
            Assert.True(fired, "El dron debe emitir un proyectil desde su ojo.");
            foreach (var shot in Object.FindObjectsByType<EnemyProjectile>())
                if (shot.gameObject.activeSelf) session.ReturnEnemyShot(shot);
            session.RemoveLostEnemy(gunner);
            var next = session.RentEnemy(); Assert.AreSame(gunner, next); gunner = next;
            gunner.Initialize(session, new Vector3(0, .05f, 13), false, 100, EnemyKind.Gunner);
            // The diagnostic arena has a solid wall between z=13 and the player at z=0.
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(0, session.ActiveEnemyShots, "Una pared debe impedir el disparo incluso con el emisor junto a ella.");
            Assert.Greater(gunner.transform.position.z, 9);
            session.RemoveLostEnemy(gunner);
            var recycled = session.RentEnemy(); Assert.AreSame(gunner, recycled);
            recycled.Initialize(session, new Vector3(4, .05f, -4), true, 1, EnemyKind.Basic);
            Assert.False(visual.IsDrone); Assert.True(recycled.transform.Find("Robot enemigo").gameObject.activeSelf);
            Assert.AreEqual(9, recycled.GetComponentsInChildren<MeshRenderer>().Length);
            Assert.That(recycled.GetComponent<CharacterController>().radius, Is.EqualTo(.45f).Within(.001f));
            Assert.That(recycled.GetComponent<CharacterController>().height, Is.EqualTo(2).Within(.001f));
            session.RemoveLostEnemy(recycled);
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (session != null && session.Ready) session.ReturnToMenu();
            Time.timeScale = 1; yield return null;
        }
    }
}
