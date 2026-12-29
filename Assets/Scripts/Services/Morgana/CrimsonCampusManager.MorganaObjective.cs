using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // LE BUT DU MOMENT, un seul a la fois, toujours ecrit a l'ecran.
        // Cet etat unique pilote : bandeau, fleches de bord, balise de l'Autel,
        // cercle de charme et carte d'explication du debut.
        // =====================================================================
        private enum MorganaObjectiveKind
        {
            None = 0,
            Orbs = 1,          // briser les orbes d'or qui scellent l'Autel
            Charm = 2,         // reunir assez de fideles
            Strike = 3,        // monter sur l'Autel
            Ritual = 4,        // la frappe est partie
            Stunned = 5,       // fenetre sure apres la frappe
            Invulnerable = 6   // intro ou changement d'acte
        }

        private const float MorganaHowToSec = 7.5f;
        private const float MorganaHudTopPad = 122f; // bas du bandeau du but, en pixels d'interface

        private MorganaObjectiveKind _morganaObjective = MorganaObjectiveKind.None;
        private int _morganaObjectiveProgress = -1;
        private float _morganaObjectivePop;      // 1 -> 0 au changement de but
        private float _morganaObjectiveTick;     // 1 -> 0 quand la progression avance
        private float _morganaHowToLeft;
        private bool _morganaHowToShown;
        private Vector2 _morganaCamLean;

        private readonly MorganaGroundCanvas _morganaGuideCanvas = new MorganaGroundCanvas("MorganaGuide", -9934);
        private GameObject _morganaAltarBeaconGo;
        private SpriteRenderer _morganaAltarPillarSr;
        private SpriteRenderer _morganaAltarArrowSr;
        private SpriteRenderer _morganaAltarCrownSr;
        private GUIStyle _morganaObjectiveStyle;
        private GUIStyle _morganaPlaqueStyle;
        private GUIStyle _morganaHowToStyle;

        private MorganaObjectiveKind ComputeMorganaObjective()
        {
            if (_morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition) return MorganaObjectiveKind.Invulnerable;
            if (_morganaMode != MorganaMode.DuelActive) return MorganaObjectiveKind.None;
            if (IsMorganaHeldByRitual()) return MorganaObjectiveKind.Ritual;
            if (IsAltarSealedByMorganaAnchors()) return MorganaObjectiveKind.Orbs;
            if (GetMorganaEffectiveRitualFollowers() >= GetMorganaMinRitualFollowers()) return MorganaObjectiveKind.Strike;
            return _morganaStrikeStunLeft > 0f ? MorganaObjectiveKind.Stunned : MorganaObjectiveKind.Charm;
        }

        private void GetMorganaObjectiveProgress(out int have, out int need)
        {
            have = need = 0;
            if (_morganaObjective == MorganaObjectiveKind.Orbs)
            {
                need = GetMorganaAnchorCountForPhase(_morganaDuelPhase);
                have = Mathf.Clamp(need - CountActiveMorganaAnchors(), 0, need);
            }
            else if (_morganaObjective == MorganaObjectiveKind.Charm || _morganaObjective == MorganaObjectiveKind.Stunned)
            {
                need = GetMorganaMinRitualFollowers();
                have = Mathf.Clamp(GetMorganaEffectiveRitualFollowers(), 0, need);
            }
        }

        private string GetMorganaObjectiveText()
        {
            switch (_morganaObjective)
            {
                case MorganaObjectiveKind.Orbs:
                    return CrimsonLoc.Pick6("BRISE LES ORBES D'OR", "BREAK THE GOLD ORBS", "ROMPE LOS ORBES DE ORO", "ZERBRICH DIE GOLDENEN ORBS", "SPEZZA LE SFERE D'ORO", "QUEBRA OS ORBES DE OURO");
                case MorganaObjectiveKind.Charm:
                    return CrimsonLoc.Pick6("CHARME DES ETUDIANTES", "CHARM STUDENTS", "ENCANTA ESTUDIANTES", "BEZAUBERE STUDENTINNEN", "INCANTA LE STUDENTESSE", "ENCANTA ESTUDANTES");
                case MorganaObjectiveKind.Strike:
                    return GetMorganaEffectiveRitualFollowers() >= GetMorganaCritRitualFollowers() && GetMorganaCrystalsLeftInAct() >= 2
                        ? CrimsonLoc.Pick6("COUP DOUBLE ! VA SUR L'AUTEL", "DOUBLE STRIKE! STEP ON THE ALTAR", "GOLPE DOBLE! SUBE AL ALTAR", "DOPPELSCHLAG! AUF DEN ALTAR", "COLPO DOPPIO! SALI SULL'ALTARE", "GOLPE DUPLO! SOBE AO ALTAR")
                        : CrimsonLoc.Pick6("FRAPPE ! VA SUR L'AUTEL", "STRIKE! STEP ON THE ALTAR", "GOLPEA! SUBE AL ALTAR", "SCHLAG ZU! AUF DEN ALTAR", "COLPISCI! SALI SULL'ALTARE", "GOLPEIA! SOBE AO ALTAR");
                case MorganaObjectiveKind.Ritual:
                    return CrimsonLoc.Pick6("LE RITUEL FRAPPE MORGANA !", "THE RITUAL STRIKES MORGANA!", "EL RITUAL GOLPEA A MORGANA!", "DAS RITUAL TRIFFT MORGANA!", "IL RITUALE COLPISCE MORGANA!", "O RITUAL ATINGE MORGANA!");
                case MorganaObjectiveKind.Stunned:
                    return CrimsonLoc.Pick6("MORGANA ETOURDIE ! CHARME VITE", "MORGANA STUNNED! CHARM FAST", "MORGANA ATURDIDA! ENCANTA YA", "MORGANA BETAEUBT! SCHNELL BEZAUBERN", "MORGANA STORDITA! INCANTA SUBITO", "MORGANA ATORDOADA! ENCANTA JA");
                case MorganaObjectiveKind.Invulnerable:
                    return CrimsonLoc.Pick6("MORGANA SE TRANSFORME", "MORGANA IS TRANSFORMING", "MORGANA SE TRANSFORMA", "MORGANA VERWANDELT SICH", "MORGANA SI TRASFORMA", "MORGANA TRANSFORMA-SE");
                default:
                    return "";
            }
        }

        private int GetMorganaCrystalsLeftInAct()
        {
            return Mathf.Max(0, _morganaShieldSeals - GetMorganaActFloor(_morganaDuelPhase));
        }

        private Color GetMorganaObjectiveColor()
        {
            switch (_morganaObjective)
            {
                case MorganaObjectiveKind.Charm:
                case MorganaObjectiveKind.Stunned: return MorganaCharmPink;
                case MorganaObjectiveKind.Invulnerable: return MorganaSignatureViolet;
                default: return MorganaGoalGold;
            }
        }

        private void ResetMorganaObjective()
        {
            _morganaObjective = MorganaObjectiveKind.None;
            _morganaObjectiveProgress = -1;
            _morganaObjectivePop = 0f;
            _morganaObjectiveTick = 0f;
            _morganaHowToLeft = 0f;
            _morganaHowToShown = false;
            _morganaCamLean = Vector2.zero;
            _morganaGuideCanvas.Destroy();
            if (_morganaAltarBeaconGo != null) Destroy(_morganaAltarBeaconGo);
            _morganaAltarBeaconGo = null;
            _morganaAltarPillarSr = null;
            _morganaAltarArrowSr = null;
            _morganaAltarCrownSr = null;
        }

        private void UpdateMorganaObjective(float udt)
        {
            MorganaObjectiveKind next = ComputeMorganaObjective();
            if (next != _morganaObjective)
            {
                _morganaObjective = next;
                _morganaObjectiveProgress = -1;
                _morganaObjectivePop = 1f;
                if (next == MorganaObjectiveKind.Strike) _audio?.Play("altar_tier_up");
                else if (next == MorganaObjectiveKind.Charm || next == MorganaObjectiveKind.Orbs) _audio?.Play("mystery_chime");
            }
            GetMorganaObjectiveProgress(out int have, out _);
            if (have != _morganaObjectiveProgress)
            {
                if (_morganaObjectiveProgress >= 0 && have > _morganaObjectiveProgress) _morganaObjectiveTick = 1f;
                _morganaObjectiveProgress = have;
            }
            _morganaObjectivePop = Mathf.MoveTowards(_morganaObjectivePop, 0f, udt * 2.4f);
            _morganaObjectiveTick = Mathf.MoveTowards(_morganaObjectiveTick, 0f, udt * 4f);

            // Carte d'explication : fin d'intro, puis premieres secondes du combat
            if (!_morganaHowToShown && _morganaMode == MorganaMode.DuelIntro && _morganaModeElapsed >= 9.2f)
            {
                _morganaHowToShown = true;
                _morganaHowToLeft = MorganaHowToSec;
            }
            if (_morganaHowToLeft > 0f)
            {
                _morganaHowToLeft -= udt;
                bool learned = _morganaMode == MorganaMode.DuelActive && _morganaObjective != MorganaObjectiveKind.Orbs;
                if (learned) _morganaHowToLeft = Mathf.Min(_morganaHowToLeft, 0.4f);
            }

            UpdateMorganaGuideWorld();
        }

        // Reperes poses dans le monde : cercle de charme rose, Autel embrase d'or
        private void UpdateMorganaGuideWorld()
        {
            float t = _morganaAnimT;
            Vector2 altar = WorldConfig.AltarPos;
            _morganaGuideCanvas.Begin();
            bool charming = _morganaObjective == MorganaObjectiveKind.Charm || _morganaObjective == MorganaObjectiveKind.Stunned;
            if (charming)
            {
                float r = GetCharmAuraRadius();
                float glow = 0.5f + 0.5f * Mathf.Sin(t * 5f);
                _morganaGuideCanvas.Disc(_playerPos, r, WithAlpha(MorganaCharmPink, 0.05f), WithAlpha(MorganaCharmPink, 0.20f));
                _morganaGuideCanvas.Ring(_playerPos, r, 0.13f, WithAlpha(MorganaCharmPink, 0.75f + 0.25f * glow));
            }

            if (_altarChargeSr != null) _altarChargeSr.enabled = false; // anneau habituel : jamais pendant le duel
            bool strike = _morganaObjective == MorganaObjectiveKind.Strike;
            if (strike)
            {
                float r = WorldConfig.AltarRadius;
                float glow = 0.5f + 0.5f * Mathf.Sin(t * 7f);
                _morganaGuideCanvas.Disc(altar, r, WithAlpha(MorganaGoalGold, 0.22f + 0.10f * glow), WithAlpha(MorganaGoalGold, 0.10f));
                // Charge du rituel : l'or fait le tour de l'Autel (remplace l'anneau habituel)
                float charge = Mathf.Clamp01(_altarTimer / AltarVisualService.ChargeTime);
                if (charge > 0.02f)
                    _morganaGuideCanvas.Arc(altar, r - 0.34f, r, Mathf.PI * (0.5f - 2f * charge), Mathf.PI * 0.5f, MorganaMoonWhite, MorganaGoalGold);
                // Anneaux qui se referment sur l'Autel : le regard suit
                for (int i = 0; i < 2; i++)
                {
                    float q = Mathf.Repeat(t * 0.75f + i * 0.5f, 1f);
                    _morganaGuideCanvas.Ring(altar, Mathf.Lerp(r + 4.5f, r, q), 0.12f, WithAlpha(MorganaGoalGold, 0.75f * q));
                }
            }
            _morganaGuideCanvas.End(_morganaAntagSr != null ? _morganaAntagSr.sharedMaterial : null);

            if (strike && _morganaAltarBeaconGo == null)
            {
                _morganaAltarBeaconGo = new GameObject("MorganaAltarBeacon");
                _morganaAltarBeaconGo.transform.position = new Vector3(altar.x, altar.y, 0f);
                GameObject pillar = new GameObject("Pillar");
                pillar.transform.SetParent(_morganaAltarBeaconGo.transform, false);
                _morganaAltarPillarSr = pillar.AddComponent<SpriteRenderer>();
                _morganaAltarPillarSr.sortingOrder = Mathf.RoundToInt(-altar.y * 100f) - 40;
                GameObject arrow = new GameObject("Arrow");
                arrow.transform.SetParent(_morganaAltarBeaconGo.transform, false);
                _morganaAltarArrowSr = arrow.AddComponent<SpriteRenderer>();
                _morganaAltarArrowSr.sortingOrder = 5466;
                GameObject crown = new GameObject("Crown");
                crown.transform.SetParent(_morganaAltarBeaconGo.transform, false);
                crown.transform.localScale = Vector3.one * (WorldConfig.AltarRadius / 4f); // couronne de 300 px = 8 unites
                _morganaAltarCrownSr = crown.AddComponent<SpriteRenderer>();
                _morganaAltarCrownSr.sortingOrder = -9937;
            }
            if (_morganaAltarBeaconGo != null)
            {
                _morganaAltarBeaconGo.SetActive(strike);
                float wave = 0.5f + 0.5f * Mathf.Sin(t * 6f);
                _morganaAltarCrownSr.sprite = MorganaFxArt.Loop("autel_ouvert", t, 9f);
                _morganaAltarPillarSr.sprite = MorganaFxArt.Loop("balise", t, 9f);
                _morganaAltarPillarSr.transform.localScale = new Vector3(1.9f, 1.8f, 1f);
                _morganaAltarPillarSr.color = WithAlpha(MorganaGoalGold, 0.60f + 0.25f * wave);
                _morganaAltarArrowSr.sprite = MorganaFxArt.Loop("fleche_or", t, 9f);
                _morganaAltarArrowSr.transform.localPosition = new Vector3(0f, 2.6f + 0.4f * wave, 0f);
                _morganaAltarArrowSr.transform.localScale = Vector3.one * 1.6f;
            }
        }

        private Vector2 GetMorganaCameraLean(Vector2 defaultPos)
        {
            // La vue penche d'un quart vers Morgana, sans jamais pousser le joueur vers le bord
            float halfH = _cam != null ? _cam.orthographicSize : 11f;
            float halfW = halfH * (_cam != null ? _cam.aspect : 1.77f);
            Vector2 want = (_morganaPos - defaultPos) * 0.28f;
            want.x = Mathf.Clamp(want.x, -halfW * 0.22f, halfW * 0.22f);
            want.y = Mathf.Clamp(want.y, -halfH * 0.26f, halfH * 0.26f);
            // Quand elle est au-dessus, monter assez pour que sa tete depasse sous la barre et le bandeau
            float clearTop = defaultPos.y + halfH * (1f - 2f * MorganaHudTopPad / Mathf.Max(1f, UiH));
            float need = _morganaPos.y + GetMorganaHeadHeight() + 0.5f - clearTop;
            if (need > want.y) want.y = Mathf.Min(need, halfH * 0.50f);
            _morganaCamLean = Vector2.Lerp(_morganaCamLean, want, Mathf.Min(1f, Mathf.Min(0.06f, Time.unscaledDeltaTime) * 2.6f));
            return defaultPos + _morganaCamLean;
        }

        // ------------------------------------------------------------------ HUD

        private void EnsureMorganaObjectiveStyles()
        {
            if (_morganaObjectiveStyle != null || _boldStyle == null) return;
            _morganaObjectiveStyle = new GUIStyle(_boldStyle) { fontSize = 18, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };
            _morganaObjectiveStyle.normal.textColor = Color.white;
            Texture2D metal = PixelSpriteFactory.GetUiTexture("hud_btn_dark");
            if (metal != null)
            {
                _morganaPlaqueStyle = new GUIStyle(GUI.skin.box) { border = new RectOffset(8, 8, 8, 8) };
                _morganaPlaqueStyle.normal.background = metal;
            }
            _morganaHowToStyle = new GUIStyle(_boldStyle) { fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _morganaHowToStyle.normal.textColor = Color.white;
        }

        // Visage du moment : vaincue, blessee, en train d'attaquer, eveillee ou calme
        private Texture2D GetMorganaFaceIcon()
        {
            Texture2D face = null;
            if (MorganaUsesBossArt)
            {
                int row = _morganaMode == MorganaMode.DuelDefeat ? 4
                    : _morganaStunTimer > 0f || _morganaSealDamageGhostTimer > 0f ? 2
                    : _morganaDuelPhase >= 3 ? 3
                    : IsMorganaPreShooting() ? 1 : 0;
                face = MorganaDuelSpriteAtlas.GetBossFace(row);
            }
            return face != null ? face : MorganaDuelSpriteAtlas.GetPortraitTexture(MorganaAnimPose.IdleHover, 0);
        }

        private Texture2D GetMorganaObjectiveIcon(MorganaObjectiveKind kind)
        {
            switch (kind)
            {
                case MorganaObjectiveKind.Orbs: return MorganaGothicBarPainter.GetEclipseAnchorIcon();
                case MorganaObjectiveKind.Charm:
                case MorganaObjectiveKind.Stunned: return PixelSpriteFactory.GetUiIcon("heart");
                case MorganaObjectiveKind.Strike:
                case MorganaObjectiveKind.Ritual: return PixelSpriteFactory.GetUiIcon("altar");
                default: return GetMorganaFaceIcon();
            }
        }

        private void DrawMorganaObjectiveBanner(float cx, float y, float maxW)
        {
            if (_morganaObjective == MorganaObjectiveKind.None || IsMorganaIntroLocked()) return;
            EnsureMorganaObjectiveStyles();
            if (_morganaObjectiveStyle == null) return;

            string text = GetMorganaObjectiveText();
            GetMorganaObjectiveProgress(out int have, out int need);
            if (need > 0 && _morganaObjective != MorganaObjectiveKind.Orbs) text += $"  {have} / {need}";
            Color col = GetMorganaObjectiveColor();

            const float h = 40f, pip = 11f, pipGap = 4f;
            _morganaObjectiveStyle.fontSize = 18;
            float textW = MeasureMorganaCardText(text, _morganaObjectiveStyle);
            float pipsW = need > 0 ? need * (pip + pipGap) + 8f : 0f;
            float w = 44f + textW + 14f + pipsW + 6f;
            if (w > maxW)
            {
                _morganaObjectiveStyle.fontSize = Mathf.Max(13, Mathf.FloorToInt(18f * (maxW - 64f - pipsW) / Mathf.Max(1f, textW)));
                textW = MeasureMorganaCardText(text, _morganaObjectiveStyle);
                w = 44f + textW + 14f + pipsW + 6f;
            }

            float pop = _morganaObjectivePop * _morganaObjectivePop;
            float grow = pop * 9f;
            Rect r = new Rect(Mathf.Round(cx - w * 0.5f), Mathf.Round(y), w, h);
            Rect o = new Rect(r.x - grow, r.y - grow * 0.4f, r.width + grow * 2f, r.height + grow * 0.8f);
            Color prev = GUI.color;
            float a = prev.a;
            float beat = _morganaObjective == MorganaObjectiveKind.Strike ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;

            GUI.color = new Color(col.r, col.g, col.b, (0.18f + 0.22f * beat + 0.55f * pop) * a);
            GUI.DrawTexture(new Rect(o.x - 4f, o.y - 4f, o.width + 8f, o.height + 8f), _whiteTex);
            GUI.color = new Color(0.045f, 0.015f, 0.080f, 0.94f * a);
            GUI.DrawTexture(o, _whiteTex);
            if (_morganaPlaqueStyle != null)
            {
                // Plaque de metal du HUD, teintee a la couleur du but
                Color metalTint = Color.Lerp(col, Color.white, 0.30f);
                GUI.color = new Color(metalTint.r, metalTint.g, metalTint.b, a);
                GUI.Box(o, GUIContent.none, _morganaPlaqueStyle);
            }
            GUI.color = new Color(col.r, col.g, col.b, (0.85f + 0.15f * beat) * a);
            DrawMorganaFrame(new Rect(o.x + 1f, o.y + 1f, o.width - 2f, o.height - 2f), 2f);

            Texture2D icon = GetMorganaObjectiveIcon(_morganaObjective);
            GUI.color = new Color(0.045f, 0.015f, 0.080f, a);
            Rect socket = new Rect(o.x + 7f, o.y + 6f, 28f, o.height - 12f);
            GUI.DrawTexture(socket, _whiteTex);
            GUI.color = new Color(col.r, col.g, col.b, 0.75f * a);
            DrawMorganaFrame(socket, 1f);
            if (icon != null)
            {
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(o.x + 9f, o.center.y - 12f, 24f, 24f), icon);
            }

            GUI.color = new Color(0f, 0f, 0f, 0.9f * a);
            Rect tr = new Rect(r.x + 44f, r.y, textW + 4f, h);
            GUI.Label(new Rect(tr.x + 1.5f, tr.y + 1.5f, tr.width, tr.height), text, _morganaObjectiveStyle);
            GUI.color = Color.Lerp(new Color(1f, 1f, 1f, a), new Color(col.r, col.g, col.b, a), 0.25f);
            GUI.Label(tr, text, _morganaObjectiveStyle);

            float px = tr.xMax + 10f;
            for (int i = 0; i < need; i++)
            {
                bool on = i < have;
                float s = pip + (on && i == have - 1 ? _morganaObjectiveTick * 6f : 0f);
                Rect pr = new Rect(px + pip * 0.5f - s * 0.5f, r.center.y - s * 0.5f, s, s);
                GUI.color = new Color(0f, 0f, 0f, 0.85f * a);
                GUI.DrawTexture(new Rect(pr.x - 1f, pr.y - 1f, pr.width + 2f, pr.height + 2f), _whiteTex);
                GUI.color = new Color(col.r, col.g, col.b, (on ? 1f : 0.55f) * a);
                GUI.DrawTexture(pr, _whiteTex);
                if (!on)
                {
                    GUI.color = new Color(0.07f, 0.02f, 0.12f, a);
                    GUI.DrawTexture(new Rect(pr.x + 1.5f, pr.y + 1.5f, pr.width - 3f, pr.height - 3f), _whiteTex);
                }
                px += pip + pipGap;
            }
            GUI.color = prev;
        }

        private void DrawMorganaFrame(Rect r, float t)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), _whiteTex);
        }

        // Trois images, trois gestes : orbes, etudiantes, Autel
        private void DrawMorganaHowToCard()
        {
            if (_morganaHowToLeft <= 0f || _morganaMode == MorganaMode.DuelDefeat) return;
            EnsureMorganaObjectiveStyles();
            if (_morganaHowToStyle == null) return;
            float a = Mathf.Clamp01((MorganaHowToSec - _morganaHowToLeft) / 0.35f) * Mathf.Clamp01(_morganaHowToLeft / 0.4f);
            if (a <= 0.01f) return;

            const float cell = 156f, arrow = 34f, h = 126f;
            float w = cell * 3f + arrow * 2f + 36f;
            Rect r = new Rect(Mathf.Round((UiW - w) * 0.5f), UiH - h - 92f + (1f - EaseOutCubic(a)) * 14f, w, h);
            Color prev = GUI.color;
            MorganaDuelBarPainter.DrawFrame(r, _whiteTex, _panelStyle, a);

            string[] labels =
            {
                CrimsonLoc.Pick6("1. BRISE LES ORBES", "1. BREAK THE ORBS", "1. ROMPE LOS ORBES", "1. ORBS ZERBRECHEN", "1. SPEZZA LE SFERE", "1. QUEBRA OS ORBES"),
                CrimsonLoc.Pick6("2. CHARME DES ETUDIANTES", "2. CHARM STUDENTS", "2. ENCANTA ESTUDIANTES", "2. STUDENTINNEN BEZAUBERN", "2. INCANTA STUDENTESSE", "2. ENCANTA ESTUDANTES"),
                CrimsonLoc.Pick6("3. FRAPPE A L'AUTEL", "3. STRIKE AT THE ALTAR", "3. GOLPEA EN EL ALTAR", "3. AM ALTAR ZUSCHLAGEN", "3. COLPISCI ALL'ALTARE", "3. GOLPEIA NO ALTAR")
            };
            for (int i = 0; i < 3; i++)
            {
                Rect c = new Rect(r.x + 18f + i * (cell + arrow), r.y + 13f, cell, h - 26f);
                Rect pic = new Rect(c.center.x - 31f, c.y + 2f, 62f, 62f);
                GUI.color = new Color(1f, 1f, 1f, a);
                if (i == 0)
                {
                    MorganaFxArt.DrawGui(pic, MorganaFxArt.Loop("orbe_or", Time.unscaledTime, 9f));
                }
                else if (i == 1)
                {
                    for (int g = 0; g < 3; g++)
                    {
                        Sprite girl = PixelSpriteFactory.GetGirlSprite(GameCatalog.GirlTypes[(g * 3) % GameCatalog.GirlTypes.Length], true, 1, Mathf.FloorToInt(Time.unscaledTime * 5f + g) & 3);
                        if (girl != null) GUI.DrawTexture(new Rect(pic.x - 32f + g * 32f, pic.y + (g == 1 ? 4f : -2f), 62f, 60f), girl.texture, ScaleMode.ScaleToFit);
                    }
                }
                else
                {
                    Sprite sigil = EnvironmentSpriteAtlas.GetAltarSigilSprite(true);
                    if (sigil != null) GUI.DrawTexture(new Rect(pic.x - 4f, pic.y - 2f, 70f, 66f), sigil.texture, ScaleMode.ScaleToFit);
                }
                GUI.color = new Color(1f, 0.97f, 0.90f, a);
                GUI.Label(new Rect(c.x, c.y + 64f, c.width, 36f), labels[i], _morganaHowToStyle);

                if (i < 2)
                {
                    GUI.color = WithAlpha(MorganaGoalGold, a);
                    for (int k = 0; k < 8; k++)
                        GUI.DrawTexture(new Rect(c.xMax + 10f + k * 1.8f, c.y + 26f + k, 2f, 16f - k * 2f), _whiteTex);
                }
            }
            GUI.color = prev;
        }

        // Fleches de bord : l'Autel quand c'est le but, Morgana toujours, une etudiante si aucune n'est visible
        private void DrawMorganaEdgeIndicators(Vector2 origin, Rect safeBounds)
        {
            if (_morganaObjective == MorganaObjectiveKind.Strike)
                DrawGoalEdgeIndicator(WorldConfig.AltarPos, origin, safeBounds, 0f, MorganaGoalGold, PixelSpriteFactory.GetUiIcon("altar"));
            if (_morganaMode != MorganaMode.DuelDefeat)
                DrawGoalEdgeIndicator(_morganaPos + Vector2.up * 2f, origin, safeBounds, 1.6f, IsMorganaPreShooting() ? MorganaDangerRed : MorganaSignatureViolet, GetMorganaFaceIcon()); // rouge : elle prepare une attaque hors de l'ecran

            if (_morganaObjective != MorganaObjectiveKind.Charm && _morganaObjective != MorganaObjectiveKind.Stunned) return;
            float best = float.MaxValue;
            Vector2 target = Vector2.zero;
            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                GirlEntity g = _roamingGirls[i];
                if (g == null) continue;
                if (safeBounds.Contains(WorldToUiPoint(g.Pos))) return;
                float d = (g.Pos - _playerPos).sqrMagnitude;
                if (d < best) { best = d; target = g.Pos; }
            }
            if (best < float.MaxValue)
                DrawGoalEdgeIndicator(target, origin, safeBounds, 0.8f, MorganaCharmPink, PixelSpriteFactory.GetUiIcon("heart"));
        }
    }
}
