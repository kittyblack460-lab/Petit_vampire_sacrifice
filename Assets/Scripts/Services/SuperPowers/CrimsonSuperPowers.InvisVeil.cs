using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // INVISIBILITE, IMAGE : corps de verre, metamorphose en liquide, brume, air qui ondule, "?" des ennemis.
        // Uniquement visuel : la duree du pouvoir reste geree par CrimsonSuperPowers.Invis.cs.
        // =====================================================================
        private const float InvisMorphTime = 0.50f;
        private const float InvisGlassLead = 0.42f;  // part de la metamorphose entre le verre teinte et le verre vide
        private const float InvisGlintPeriod = 2.6f;
        private const float InvisGlintSweep = 0.85f;
        private const float InvisShroudTime = 0.68f;
        private const float InvisCondenseTime = 0.62f;
        private const int InvisPuffMax = 28;
        private const int InvisRippleMax = 12;
        private const int InvisMarkMax = 6;
        private const float InvisMarkLife = 0.95f;

        private static readonly int PropPxMap = Shader.PropertyToID("_PxMap");
        private static readonly int PropInvisFill = Shader.PropertyToID("_Fill");
        private static readonly int PropInvisGlass = Shader.PropertyToID("_Glass");
        private static readonly int PropInvisTurn = Shader.PropertyToID("_Turn");
        private static readonly int PropInvisSrcTex = Shader.PropertyToID("_SrcTex");
        private static readonly int PropInvisSrcMap = Shader.PropertyToID("_SrcMap");
        private static readonly int PropInvisGlint = Shader.PropertyToID("_Glint");
        private static readonly int PropInvisPlain = Shader.PropertyToID("_Plain");

        private sealed class InvisPuff
        {
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Delay;
            public float Age;
            public float Life;  // 0 = libre
            public int Kind;    // -1 = eclat d'un a trois pixels
            public bool Reverse; // la brume revient : position relative au vampire, images a l'envers
            public float Alpha;
        }

        private sealed class InvisMark
        {
            public SpriteRenderer Sr;
            public EnemyEntity Enemy;
            public Vector2 Offset;
            public float Age;
        }

        // Ondulation de l'air : l'age et la force passent dans la couleur du sprite, lus par le shader
        private sealed class InvisRipple
        {
            public SpriteRenderer Sr;
            public float Age;
            public float Life; // 0 = libre
            public float Force;
            public float Seed;
        }

        private SpriteRenderer _invisGlassSr;
        private SpriteRenderer _invisShroudBack;
        private SpriteRenderer _invisShroudFront;
        private float _invisShroudAge = -1f; // -1 = pas de brume autour du corps
        private bool _invisShroudReturn;
        private Vector2 _invisShroudPos;
        private readonly InvisRipple[] _invisRipples = new InvisRipple[InvisRippleMax];
        private readonly InvisPuff[] _invisPuffs = new InvisPuff[InvisPuffMax];
        private readonly InvisMark[] _invisMarks = new InvisMark[InvisMarkMax];
        private float _invisElapsed;
        private bool _invisReformStarted;
        private bool _invisFxAlive;

        /// <summary>0 = visible, 1 = voile complet.</summary>
        private float GetInvisVeil01()
        {
            if (!IsPlayerInvisible()) return 0f;
            float t = Mathf.Clamp01(Mathf.Min(_invisElapsed, _invisTimeLeft) / InvisMorphTime);
            return t * t * (3f - 2f * t);
        }

        // Leger flottement, amene et repris en douceur pendant la dissolution
        private float GetInvisFloatY()
        {
            return GetInvisVeil01() * (0.14f + Mathf.Sin(Time.time * 3.8f) * 0.09f);
        }

        // Invisible, le dash ne laisse pas de silhouettes : c'est l'air qui ondule (SpawnInvisRipple)
        private Color InvisGhostTint(Color normal)
        {
            return IsPlayerInvisible() ? Color.clear : normal;
        }

        private bool TryApplyInvisBodyMaterial()
        {
            Material m = InvisVeilArt.BodyMaterial;
            if (m == null || _playerSr == null) return false;
            if (_playerSr.sharedMaterial != m) _playerSr.sharedMaterial = m;
            return true;
        }

        private static bool HasInvisVeilShader()
        {
            return InvisVeilArt.BodyMaterial != null;
        }

        private void BeginInvisVeil()
        {
            _invisElapsed = 0f;
            _invisReformStarted = false;
            _invisFxAlive = true;
            SpawnInvisDissolveMist();
            SpawnInvisRipple(GetInvisFeet() + Vector2.up * 0.7f, 1f, 0.55f);
        }

        private void HideInvisVeil()
        {
            _invisElapsed = 0f;
            _invisReformStarted = false;
            _invisFxAlive = false;
            if (_invisGlassSr != null) _invisGlassSr.enabled = false;
            HideInvisShroud();
            for (int i = 0; i < InvisRippleMax; i++) ReleaseInvisRipple(_invisRipples[i]);
            for (int i = 0; i < InvisPuffMax; i++) ReleaseInvisPuff(_invisPuffs[i]);
            for (int i = 0; i < InvisMarkMax; i++) ReleaseInvisMark(_invisMarks[i]);
        }

        // Pendant le pouvoir : la brume du retour part un peu avant la fin, la duree ne change pas
        private void StepInvisVeil(float dt)
        {
            _invisElapsed += dt;
            if (_invisReformStarted || _invisTimeLeft > InvisMorphTime + 0.16f) return;
            _invisReformStarted = true;
            SpawnInvisReturnMist();
        }

        // Apres CharacterContour : l'image du vampire est alors celle qui sera vraiment affichee
        private void LateUpdateInvisVeil()
        {
            if (!_invisFxAlive) return;
            float dt = Time.deltaTime;
            bool veil = UpdateInvisGlass();
            bool puffs = UpdateInvisPuffs(dt);
            puffs |= UpdateInvisShroud(dt);
            puffs |= UpdateInvisRipples(dt);
            bool marks = UpdateInvisMarks(dt);
            _invisFxAlive = veil || puffs || marks || IsPlayerInvisible();
        }

        private bool UpdateInvisGlass()
        {
            bool show = IsPlayerInvisible()
                && _playerSr != null && _playerSr.enabled && _playerSr.sprite != null
                && !IsAscensionAnimActive() && !IsVictorySequenceActive();
            Material glass = show ? InvisVeilArt.GlassMaterial : null;
            Sprite shown = show ? _playerSr.sprite : null;
            Sprite src = show ? CharacterContour.GetSource(shown) : null;
            InvisGlassMap map = glass != null ? InvisGlassMap.Get(src) : null;

            // Niveaux du liquide, en pixels du dessin au-dessus des pieds. Au depart le vide suit la couleur vers le haut ;
            // au retour la couleur suit le verre teinte, elle aussi de bas en haut.
            float bottom = map != null ? map.Bottom : 0f;
            float height = map != null ? map.Top - map.Bottom + 1f : (src != null ? src.rect.height : 1f);
            float colour = 1e5f, empty = 1e5f - 1f;
            bool reform = _invisTimeLeft < InvisMorphTime;
            float t = reform ? 1f - _invisTimeLeft / InvisMorphTime : Mathf.Clamp01(_invisElapsed / InvisMorphTime);
            if (reform || t < 1f)
            {
                float lead = Mathf.Clamp01(t / (1f - InvisGlassLead));
                float follow = Mathf.Clamp01((t - InvisGlassLead) / (1f - InvisGlassLead));
                float margin = height * 0.10f;
                float ahead = Mathf.Lerp(-margin, height + margin, lead);
                float behind = Mathf.Lerp(-margin - 2f, height + margin - 2f, follow);
                colour = reform ? behind : ahead;
                empty = reform ? ahead : behind;
            }

            // Avertissement : deux battements doux pendant la derniere seconde
            float warn = 0f;
            if (IsInvisWarningPhase())
                warn = 0.5f - 0.5f * Mathf.Cos((1f - _invisTimeLeft) / (1f - InvisMorphTime) * Mathf.PI * 4f);
            if (reform) warn *= 1f - t;
            Vector4 fill = new Vector4(colour, empty, bottom, warn);
            float clock = Mathf.Repeat(Time.time, 600f);

            if (show) SetInvisBodyMaterial(shown, src, fill, clock, map == null);
            if (map == null)
            {
                if (_invisGlassSr != null) _invisGlassSr.enabled = false;
                return show;
            }

            if (_invisGlassSr == null)
            {
                GameObject go = new GameObject("InvisGlass");
                go.transform.SetParent(_playerGo.transform, false);
                _invisGlassSr = go.AddComponent<SpriteRenderer>();
            }
            if (_invisGlassSr.sharedMaterial != glass) _invisGlassSr.sharedMaterial = glass;
            _invisGlassSr.enabled = true;
            _invisGlassSr.sprite = map.Map;
            _invisGlassSr.flipX = _playerSr.flipX;
            _invisGlassSr.sortingLayerID = _playerSr.sortingLayerID;
            _invisGlassSr.sortingOrder = _playerSr.sortingOrder + 1;

            Texture2D sheet = src.texture;
            float angle = _playerGo.transform.eulerAngles.z * Mathf.Deg2Rad;
            glass.SetTexture(PropInvisSrcTex, sheet);
            glass.SetVector(PropInvisSrcMap, new Vector4(src.rect.x, src.rect.y, 1f / sheet.width, 1f / sheet.height));
            glass.SetVector(PropInvisGlass, new Vector4(InvisGlassMap.Pad, src.pixelsPerUnit, _playerSr.flipX ? -1f : 1f, clock));
            glass.SetVector(PropInvisTurn, new Vector4(Mathf.Cos(angle), Mathf.Sin(angle), 0f, 0f));
            glass.SetVector(PropInvisFill, fill);

            // Une lame de lumiere traverse le verre de temps en temps
            float sweep = Mathf.Repeat(_invisElapsed - 0.75f, InvisGlintPeriod) / InvisGlintSweep;
            float span = src.rect.width + height * 0.62f;
            glass.SetFloat(PropInvisGlint, sweep <= 1f && _invisElapsed > 0.75f ? Mathf.Lerp(-10f, span + 10f, sweep) + bottom * 0.62f : -1000f);
            return true;
        }

        // Tout est exprime en pixels du dessin d'origine : corps agrandi par le contour et verre restent alignes
        private static void SetInvisBodyMaterial(Sprite shown, Sprite src, Vector4 fill, float clock, bool plain)
        {
            Material m = InvisVeilArt.BodyMaterial;
            if (m == null || shown == null || src == null || shown.texture == null) return;
            float scale = Mathf.Max(0.01f, shown.pixelsPerUnit / src.pixelsPerUnit);
            Vector2 origin = src.pivot - (shown.rect.min + shown.pivot) / scale;
            m.SetVector(PropPxMap, new Vector4(shown.texture.width / scale, shown.texture.height / scale, origin.x, origin.y));
            m.SetVector(PropInvisFill, fill);
            m.SetVector(PropInvisGlass, new Vector4(0f, src.pixelsPerUnit, 1f, clock));
            m.SetFloat(PropInvisPlain, plain ? 1f : 0f);
        }

        // ---------------------------------------------------------------------
        // Air qui ondule derriere le vampire
        // ---------------------------------------------------------------------
        private void SpawnInvisRipple(Vector2 pos, float force, float life)
        {
            Material air = InvisVeilArt.AirMaterial;
            if (air == null) return;
            InvisRipple r = null;
            for (int i = 0; i < InvisRippleMax && r == null; i++)
            {
                if (_invisRipples[i] == null)
                {
                    _invisRipples[i] = new InvisRipple { Sr = CreateInvisRenderer("InvisAir") };
                    _invisRipples[i].Sr.sprite = InvisVeilArt.GetAirCell();
                    _invisRipples[i].Sr.sharedMaterial = air;
                    _invisRipples[i].Sr.sortingOrder = 5598; // devant la brume du fond, derriere le vampire
                }
                if (_invisRipples[i].Life <= 0f) r = _invisRipples[i];
            }
            if (r == null || r.Sr == null) return;
            r.Age = 0f;
            r.Life = life;
            r.Force = force;
            r.Seed = Random.value;
            // Cale sur la grille du dessin
            r.Sr.transform.position = new Vector3(Mathf.Round(pos.x * InvisVeilArt.Ppu) / InvisVeilArt.Ppu, Mathf.Round(pos.y * InvisVeilArt.Ppu) / InvisVeilArt.Ppu, 0f);
            _invisFxAlive = true;
        }

        private static void ReleaseInvisRipple(InvisRipple r)
        {
            if (r == null) return;
            r.Life = 0f;
            if (r.Sr != null) r.Sr.enabled = false;
        }

        private bool UpdateInvisRipples(float dt)
        {
            bool any = false;
            for (int i = 0; i < InvisRippleMax; i++)
            {
                InvisRipple r = _invisRipples[i];
                if (r == null || r.Life <= 0f || r.Sr == null) continue;
                r.Age += dt;
                float t = r.Age / r.Life;
                if (t >= 1f) { ReleaseInvisRipple(r); continue; }
                any = true;
                r.Sr.color = new Color(t, r.Force, r.Seed, 1f);
                r.Sr.enabled = true;
            }
            return any;
        }

        // ---------------------------------------------------------------------
        // Brume qui enveloppe le corps : elle monte avec le vide, et se condense autour de lui a la fin
        // ---------------------------------------------------------------------
        private void BeginInvisShroud(bool returning)
        {
            if (_invisShroudBack == null)
            {
                _invisShroudBack = CreateInvisRenderer("InvisShroudBack");
                _invisShroudBack.sortingOrder = 5596;
                _invisShroudFront = CreateInvisRenderer("InvisShroudFront");
                _invisShroudFront.sortingOrder = 5604;
            }
            _invisShroudAge = 0f;
            _invisShroudReturn = returning;
            _invisShroudPos = GetInvisFeet();
            _invisFxAlive = true;
        }

        private void HideInvisShroud()
        {
            _invisShroudAge = -1f;
            if (_invisShroudBack != null) _invisShroudBack.enabled = false;
            if (_invisShroudFront != null) _invisShroudFront.enabled = false;
        }

        private bool UpdateInvisShroud(float dt)
        {
            if (_invisShroudAge < 0f || _invisShroudBack == null) return false;
            _invisShroudAge += dt;
            float t = _invisShroudAge / (_invisShroudReturn ? InvisCondenseTime : InvisShroudTime);
            if (t >= 1f || _isDead) { HideInvisShroud(); return false; }

            Vector2 feet = GetInvisFeet();
            float alpha = _invisShroudReturn ? 0.75f : 0.9f;
            int frame;
            if (_invisShroudReturn)
            {
                // Images a l'envers : le nuage se resserre en rubans, bus par le corps
                frame = Mathf.RoundToInt(Mathf.Lerp(8f, 2.6f, t));
                alpha *= Mathf.Clamp01((1f - t) / 0.30f);
                _invisShroudPos = feet;
            }
            else
            {
                frame = (int)(t * InvisVeilArt.ShroudFrames);
                // Elle s'enroule sur lui, puis reste sur place quand il s'eloigne
                float hold = Mathf.Clamp01((0.75f - t) / 0.35f);
                _invisShroudPos = Vector2.Lerp(_invisShroudPos, feet, 1f - Mathf.Exp(-30f * hold * dt));
            }
            PlaceInvisShroud(_invisShroudBack, false, frame, alpha);
            PlaceInvisShroud(_invisShroudFront, true, frame, alpha * 0.72f); // le visage reste lisible
            return true;
        }

        private void PlaceInvisShroud(SpriteRenderer sr, bool front, int frame, float alpha)
        {
            sr.sprite = InvisVeilArt.GetShroud(front, frame);
            sr.flipX = _invisShroudReturn;
            sr.color = new Color(1f, 1f, 1f, alpha);
            sr.transform.position = new Vector3(_invisShroudPos.x, _invisShroudPos.y, 0f);
            sr.enabled = true;
        }

        // ---------------------------------------------------------------------
        // Brume
        // ---------------------------------------------------------------------
        private void SpawnInvisDissolveMist()
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            BeginInvisShroud(false);
            SpawnInvisMotes(GetInvisFeet(), CrimsonVfxSettings.ScaleCount(9, 4), false);
        }

        // Derniere seconde : quelques eclats s'echappent, le lisere bat deux fois vers le blanc
        private void WarnInvisVeil()
        {
            if (CrimsonVfxSettings.DecorativeFxEnabled)
                SpawnInvisMotes(GetInvisFeet(), CrimsonVfxSettings.ScaleCount(6, 3), false);
        }

        private void SpawnInvisReturnMist()
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            BeginInvisShroud(true);
            SpawnInvisMotes(Vector2.zero, CrimsonVfxSettings.ScaleCount(9, 4), true);
        }

        // Eclats detaches de la silhouette ; au retour ils la rejoignent
        private void SpawnInvisMotes(Vector2 feet, int count, bool reverse)
        {
            for (int i = 0; i < count; i++)
            {
                float h = (i + Random.value) / count;
                float x = Random.Range(-0.36f, 0.36f);
                Vector2 near = new Vector2(x, h * 1.3f);
                Vector2 drift = new Vector2(x * 1.6f + Random.Range(-0.25f, 0.25f), Random.Range(0.7f, 1.3f));
                float life = reverse ? 0.34f : Random.Range(0.34f, 0.52f);
                if (reverse) SpawnInvisPuff(near + drift * life, -drift, h * 0.26f, life, -1, false, true, 1f, h < 0.6f);
                else SpawnInvisPuff(feet + near, drift, h * InvisMorphTime, life, -1, false, false, 1f, true);
            }
        }

        // Un peu de brume derriere les pas ; a l'arret, une volute qui monte de temps en temps
        private void SpawnInvisTrailPuff(bool moving)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled || _invisReformStarted || _invisElapsed < InvisMorphTime) return;
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow && Random.value < 0.45f) return;
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector2 feet = GetInvisFeet();
            if (moving)
            {
                SpawnInvisPuff(feet + new Vector2(side * 0.10f, Random.Range(-0.10f, 0.02f)), new Vector2(side * 0.06f, 0.10f), 0f, 0.60f, 2, Mathf.Cos(_facingAngle) < 0f, false, 0.48f, false);
                SpawnInvisPuff(feet + new Vector2(side * Random.Range(0.05f, 0.3f), Random.Range(0.2f, 0.9f)), new Vector2(0f, 0.30f), 0.05f, 0.42f, -1, false, false, 0.9f, false);
            }
            else
            {
                SpawnInvisPuff(feet + new Vector2(side * Random.Range(0.22f, 0.34f), -0.05f), new Vector2(side * 0.08f, 0.20f), 0f, 0.80f, side < 0f ? 0 : 1, side < 0f, false, 0.50f, false);
            }
        }

        private Vector2 GetInvisFeet()
        {
            if (_playerGo == null) return _playerPos;
            Vector3 p = _playerGo.transform.position;
            return new Vector2(p.x, p.y);
        }

        private void SpawnInvisPuff(Vector2 pos, Vector2 vel, float delay, float life, int kind, bool flip, bool reverse, float alpha, bool front)
        {
            InvisPuff p = null;
            for (int i = 0; i < InvisPuffMax && p == null; i++)
            {
                if (_invisPuffs[i] == null) _invisPuffs[i] = new InvisPuff { Sr = CreateInvisRenderer("InvisMist") };
                if (_invisPuffs[i].Life <= 0f) p = _invisPuffs[i];
            }
            if (p == null || p.Sr == null) return;
            p.Pos = pos;
            p.Vel = vel;
            p.Delay = delay;
            p.Age = 0f;
            p.Life = life;
            p.Kind = kind;
            p.Reverse = reverse;
            p.Alpha = alpha;
            p.Sr.flipX = flip;
            p.Sr.sortingOrder = front ? 5603 : 5597; // derriere le vampire (5600) : le visage reste degage
            _invisFxAlive = true;
        }

        private SpriteRenderer CreateInvisRenderer(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.enabled = false;
            return sr;
        }

        private static void ReleaseInvisPuff(InvisPuff p)
        {
            if (p == null) return;
            p.Life = 0f;
            if (p.Sr != null) p.Sr.enabled = false;
        }

        private bool UpdateInvisPuffs(float dt)
        {
            bool any = false;
            Vector2 feet = GetInvisFeet();
            for (int i = 0; i < InvisPuffMax; i++)
            {
                InvisPuff p = _invisPuffs[i];
                if (p == null || p.Life <= 0f || p.Sr == null) continue;
                any = true;
                if (p.Delay > 0f) { p.Delay -= dt; continue; }
                p.Age += dt;
                float t = p.Age / p.Life;
                if (t >= 1f) { ReleaseInvisPuff(p); continue; }

                if (!p.Reverse) p.Vel *= Mathf.Max(0f, 1f - 1.6f * dt);
                p.Pos += p.Vel * dt;
                Vector2 pos = p.Reverse ? feet + p.Pos : p.Pos;
                p.Sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                float shown = p.Reverse ? 1f - t : (p.Kind >= 0 ? 0.26f + 0.74f * t : t); // les volutes naissent deja legeres
                p.Sr.sprite = p.Kind < 0
                    ? InvisVeilArt.GetMote((int)(shown * 3f))
                    : InvisVeilArt.GetVolute(p.Kind, (int)(shown * InvisVeilArt.VoluteFrames));
                p.Sr.color = new Color(1f, 1f, 1f, p.Alpha);
                p.Sr.enabled = true;
            }
            return any;
        }

        // ---------------------------------------------------------------------
        // "?" des ennemis qui ont perdu la trace
        // ---------------------------------------------------------------------
        private void SpawnInvisMark(EnemyEntity e, int index)
        {
            if (e == null || e.Sr == null || e.Sr.sprite == null || index < 0 || index >= InvisMarkMax) return;
            InvisMark m = _invisMarks[index];
            if (m == null)
            {
                m = new InvisMark { Sr = CreateInvisRenderer("InvisQuestion") };
                m.Sr.sprite = InvisVeilArt.GetQuestion();
                _invisMarks[index] = m;
            }
            Sprite src = CharacterContour.GetSource(e.Sr.sprite);
            float side = e.Pos.x < _playerPos.x ? -1f : 1f; // du cote oppose au vampire
            if (e.Sr.flipX) side = -side;
            Vector2 head = InvisVeilArt.GetHeadSide(src, ref side);
            if (e.Sr.flipX) { head.x = -head.x; side = -side; }
            m.Enemy = e;
            m.Offset = head + new Vector2(side * 0.19f, -0.06f);
            m.Age = -0.05f * index; // apparition l'un apres l'autre
            _invisFxAlive = true;
        }

        private static void ReleaseInvisMark(InvisMark m)
        {
            if (m == null) return;
            m.Enemy = null;
            if (m.Sr != null) m.Sr.enabled = false;
        }

        private bool UpdateInvisMarks(float dt)
        {
            bool any = false;
            for (int i = 0; i < InvisMarkMax; i++)
            {
                InvisMark m = _invisMarks[i];
                if (m == null || m.Enemy == null) continue;
                m.Age += dt;
                EnemyEntity e = m.Enemy;
                if (m.Age >= InvisMarkLife || e.Go == null || e.Sr == null || !e.Sr.enabled) { ReleaseInvisMark(m); continue; }
                any = true;
                if (m.Age < 0f) continue;

                float pop = m.Age < 0.09f ? Mathf.Lerp(0.4f, 1.3f, m.Age / 0.09f) : Mathf.Lerp(1.3f, 1f, (m.Age - 0.09f) / 0.10f);
                float hop = m.Age < 0.30f ? Mathf.Sin(m.Age / 0.30f * Mathf.PI) * 0.10f : 0f;
                float fade = Mathf.Clamp01((InvisMarkLife - m.Age) / 0.22f);
                Vector3 s = e.Sr.transform.lossyScale;
                Vector3 p = e.Sr.transform.position;
                m.Sr.transform.position = new Vector3(p.x + m.Offset.x * s.x, p.y + m.Offset.y * s.y + hop, 0f);
                m.Sr.transform.localScale = new Vector3(pop, pop, 1f);
                m.Sr.sortingOrder = 5720;
                m.Sr.color = new Color(1f, 1f, 1f, fade);
                m.Sr.enabled = true;
            }
            return any;
        }
    }
}
