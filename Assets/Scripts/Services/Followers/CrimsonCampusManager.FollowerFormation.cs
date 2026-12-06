using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void CollectGirl(GirlEntity g, int roamingIndex)
        {
            _roamingGirls.RemoveAt(roamingIndex);
            _state.girlCounts[g.Type.Index]++;
            _state.lifetimeGirls++;
            _audio.Play("woo");
            TriggerHapticGirlObtained();
            NotifyTutorialCharmed();
            NotifyMissionEvent(MissionEventType.GirlCharmed, 1.0);
            NotifyGirlCharmedForTreeWeakness(g);

            SpawnBurst(g.Pos + Vector2.up * 0.7f, 6, GameCatalog.Hex("#fb7185"));
            _fx?.SpawnCharmBurst(g.Pos + Vector2.up * 0.6f, g.Type.AccentColor);
            SpawnFloatLabel(g.Pos + Vector2.up * 1.3f, GirlDiversity.GetCharmLabel(g.Type, g.Variant), GameCatalog.Hex("#fda4af"));

            if (_followers.Count < 65)
            {
                g.Following = true;
                g.CharmProgress = 0f;
                g.LockedFeedbackCooldown = 0f;
                g.BarBgSr.enabled = false;
                g.BarFillSr.enabled = false;
                g.HeartIndicatorSr.enabled = !g.IsTeddyBearGirl;
                if (g.Sr != null) g.Sr.color = Color.white;
                g.Sr.sprite = PixelSpriteFactory.GetGirlSprite(g.Type, true, g.Dir, 0, g.Variant);
                _followers.Add(g);
                if (g.IsTeddyBearGirl)
                    OnTeddyFollowerCollected(g);
            }
            else
            {
                if (g.IsTeddyBearGirl)
                    OnTeddyFollowerCollected(g);
                Destroy(g.Go);
            }
        }

        private Vector2 GetBlockSlotTarget(int index, int totalCount)
        {
            int remaining = index;
            int row = 0;
            int rowCap = 5;
            while (remaining >= rowCap)
            {
                remaining -= rowCap;
                row++;
                rowCap = 5 + row * 2;
            }

            int girlsBeforeRow = index - remaining;
            int countInRow = Mathf.Min(rowCap, Mathf.Max(1, totalCount - girlsBeforeRow));

            float backAngle = _facingAngle + Mathf.PI;
            float arcSpan = Mathf.PI * 0.96f;
            float frac = countInRow == 1 ? 0f : (remaining / (float)(countInRow - 1)) - 0.5f;
            float angle = backAngle + frac * arcSpan;
            float radius = 1.65f + row * 1.0f;

            return _playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        private void UpdateFollowersFormation(float dt)
        {
            float followSpeed = GetPlayerSpeed() * 1.25f;
            int count = _followers.Count;
            bool playerInTree = IsPlayerInTree();
            Vector2 treeCenter = playerInTree ? GetActiveClimbTreePos() : _playerPos;

            for (int i = 0; i < count; i++)
            {
                GirlEntity f = _followers[i];
                Vector2 slot;
                if (playerInTree)
                {
                    // Courent dans tous les sens, desesperees autour de l'arbre en cherchant le vampire
                    float baseAng = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f;
                    float franticSwing = Mathf.Sin(Time.time * (3.8f + (i % 3) * 0.7f) + f.Seed) * 1.45f;
                    float orbitAng = baseAng + franticSwing + Time.time * ((i % 2 == 0) ? 1.55f : -1.55f);
                    float rad = 1.65f + Mathf.Abs(Mathf.Sin(Time.time * 4.2f + f.Seed)) * 1.25f;
                    slot = treeCenter + new Vector2(Mathf.Cos(orbitAng), Mathf.Sin(orbitAng)) * rad;
                }
                else
                {
                    slot = GetBlockSlotTarget(i, count);
                }

                Vector2 sep = Vector2.zero;
                for (int j = 0; j < count; j++)
                {
                    if (i == j) continue;
                    Vector2 diff = f.Pos - _followers[j].Pos;
                    float d = diff.magnitude;
                    if (d > 0.01f && d < 0.85f)
                        sep += (diff / d) * (0.85f - d) * 0.7f;
                }

                Vector2 target = slot + sep;
                Vector2 delta = target - f.Pos;
                float dist = delta.magnitude;

                if (dist > 0.16f)
                {
                    float boost = playerInTree ? 1.42f : (dist > 3.5f ? 1.6f : 1.05f);
                    float step = Mathf.Min(dist, followSpeed * dt * boost);
                    Vector2 next = f.Pos + (delta / dist) * step;

                    if (!IsPointBlocked(next.x, f.Pos.y, 0.45f)) f.Pos.x = next.x;
                    if (!IsPointBlocked(f.Pos.x, next.y, 0.45f)) f.Pos.y = next.y;

                    if (!playerInTree && Vector2.Distance(f.Pos, _playerPos) > 14f)
                        f.Pos = _playerPos + UnityEngine.Random.insideUnitCircle * 1.2f;

                    f.Moving = true;
                    f.WalkTimer += dt * (playerInTree ? 15.5f : 9.5f);
                    f.Frame = Mathf.FloorToInt(f.WalkTimer) % 4;
                    f.Dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x > 0 ? 3 : 2) : (delta.y > 0 ? 1 : 0);
                }
                else
                {
                    f.Moving = false;
                    f.Dir = _playerDir;
                }

                f.Go.transform.position = new Vector3(f.Pos.x, f.Pos.y, 0f);
                float bob = playerInTree
                    ? Mathf.Abs(Mathf.Sin(Time.time * 14f + f.Seed)) * 0.11f
                    : (f.Moving
                        ? Mathf.Abs(Mathf.Sin(f.WalkTimer * Mathf.PI * 0.5f)) * 0.055f
                        : Mathf.Sin(Time.time * 3.5f + f.Seed) * 0.025f);
                f.Go.transform.localScale = new Vector3(1f - bob * 0.45f, 1f + bob, 1f);
                int order = Mathf.RoundToInt(-f.Pos.y * 100f);
                f.Sr.sortingOrder = order;
                f.Sr.sprite = PixelSpriteFactory.GetGirlSprite(f.Type, true, f.Dir, f.Moving ? f.Frame : 0, f.Variant);

                f.HeartIndicatorSr.sortingOrder = order + 40;
                float heartJitterX = playerInTree ? Mathf.Sin(Time.time * 24f + f.Seed) * 0.10f : 0f;
                f.HeartIndicatorSr.transform.localPosition = new Vector3(heartJitterX, 1.82f + Mathf.Sin(Time.time * (playerInTree ? 12f : 5f) + f.Seed) * 0.12f, 0f);
                if (f.IsTeddyBearGirl)
                    UpdateTeddyBearIndicatorVisual(f, order, dt);
            }
        }

        private void RebuildFollowersFromSave()
        {
            ClearList(_followers);
            int maxVis = 65;
            int total = Mathf.Min(maxVis, GetTotalGirls());
            int added = 0;

            List<GirlArchetype> ordered = new List<GirlArchetype>(GameCatalog.GirlTypes);
            ordered.Sort((a, b) => b.ReqAllure != a.ReqAllure ? b.ReqAllure.CompareTo(a.ReqAllure) : b.Index.CompareTo(a.Index));

            for (int t = 0; t < ordered.Count; t++)
            {
                GirlArchetype type = ordered[t];
                int c = type.Index < _state.girlCounts.Length ? _state.girlCounts[type.Index] : 0;
                for (int i = 0; i < c && added < maxVis; i++)
                {
                    Vector2 slot = FindSafeWalkablePos(GetBlockSlotTarget(added, total), 0.45f);
                    int diverseVar = GirlDiversity.PickDiverseVariant(added + type.Index * 3);
                    _followers.Add(CreateGirlEntity(type, slot, true, diverseVar));
                    added++;
                }
            }
        }
    }
}
