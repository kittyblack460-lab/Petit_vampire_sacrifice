#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Film de controle des loups (loups_demo) : vraie chasse, annonce, bond et retraite, en trois scenes.</summary>
    public partial class CrimsonCampusManager
    {
        internal const int WolfDemoScene = 150;
        private Vector2 _wolfDemoCenter;
        private string _wolfDemoSeen = "";

        public void SetupWolfDemo()
        {
            SetupBatDashDemo(); // meme preparation : partie propre, cour degagee, IA pilotee a la main
            _wolfDemoCenter = WorldConfig.AltarPos + new Vector2(0f, -8.5f);
        }

        public void AdvanceWolfDemo(float dt, int frameIdx)
        {
            int scene = frameIdx / WolfDemoScene, f = frameIdx % WolfDemoScene;
            EnemyKind kind = scene == 0 ? EnemyKind.Werewolf : (scene == 1 ? EnemyKind.WerewolfAlpha : EnemyKind.WerewolfBoss);
            bool left = scene == 1;
            if (f == 0)
            {
                ClearEnemies();
                ClearProjectiles();
                SpawnEnemyAt(kind, _wolfDemoCenter + new Vector2(left ? 6.5f : -6.5f, 0f), 60f, true, true);
                _enemies[0].LungeTimer = 0.9f;
                _wolfDemoSeen = "";
            }
            // Le vampire fuit devant le loup, puis s'arrete : la bete prend son elan et bondit
            float flee = Mathf.Min(f * dt * 4.2f, 5.6f);
            _playerPos = _wolfDemoCenter + new Vector2((left ? 1f : -1f) * (1.6f - flee), 0f);
            _playerGo.transform.position = _playerPos;
            _isDead = false;
            _dashInvulnTimer = 1f; // le contact ne doit pas arreter le film
            _altarTimer = 0f;

            UpdateActiveEnemies(dt, 8, 2);
            UpdateParticlesAndLabels(dt);
            _fx?.Tick(dt, _wolfDemoCenter, false);
            LateUpdateCharacterContour();
            if (_enemies.Count > 0)
            {
                EnemyEntity e = _enemies[0];
                string phase = e.LungeActive > 0f ? "bond" : (e.TelegraphTimer > 0f ? "annonce" : (e.WolfRunning ? "course" : (e.Walk.IsStill ? "attente" : "marche")));
                if (_wolfDemoSeen != phase) Debug.Log($"[LoupsDemo] {kind} image {frameIdx} : {phase}");
                _wolfDemoSeen = phase;
            }
            if (_cam == null) return;
            _cam.orthographicSize = 3.85f;
            _cam.transform.position = new Vector3(_wolfDemoCenter.x, _wolfDemoCenter.y + 0.8f, -10f);
        }
    }
}
#endif
