using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Responsive OnGUI cinema overlay for the in-game victory climax ("La lune s'est revelee"):
    /// draws animated black-velvet letterbox bars with crimson-gold hairlines, houses the calligraphic
    /// title/subtitle inside the top bar (leaving 100% of the center frame unobstructed), displays the
    /// Act indicator and adaptive skip prompt in the bottom bar, and drives the smooth curtain fade.
    /// Zero emoji, 6 languages via CrimsonLoc.Pick6, strictly in UiW x UiH space.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private static readonly Color VictoryCurtainLeather = CatalogColors.Hex("#120b09");
        private static readonly Color VictoryLetterboxVelvet = CatalogColors.Hex("#09050a");
        private static readonly Color VictoryBannerCrimson = CatalogColors.Hex("#d91e3a");
        private static readonly Color VictoryBannerGold = CatalogColors.Hex("#f2cc72");
        private static readonly Color VictoryBannerCream = CatalogColors.Hex("#fff3e2");

        private bool _victoryIsReplay;
        private bool _victoryBannerStylesInit;
        private GUIStyle _victoryBannerTitleStyle;
        private GUIStyle _victoryBannerSubStyle;
        private GUIStyle _victoryActStyle;
        private GUIStyle _victorySkipStyle;

        private bool CanSkipActiveVictorySequence()
        {
            return IsVictorySequenceActive()
                && _victorySeqPhase == VictorySequencePhase.MoonAwakening
                && _victorySeqElapsed >= (_victoryIsReplay ? 0.35f : 1.80f);
        }

        private void EnsureVictoryBannerStyles()
        {
            if (_victoryBannerStylesInit
                && _victoryBannerTitleStyle != null
                && _victoryBannerSubStyle != null
                && _victoryActStyle != null
                && _victorySkipStyle != null)
                return;

            GUIStyle baseLbl = GUI.skin != null ? GUI.skin.label : GUIStyle.none;
            Font display = _gothicDisplayFont ?? _gothicBodyBoldFont ?? (baseLbl != null ? baseLbl.font : null);
            Font body = _gothicBodyBoldFont ?? _gothicBodyFont ?? display;

            _victoryBannerTitleStyle = new GUIStyle(baseLbl)
            {
                font = display,
                fontStyle = display != null ? FontStyle.Normal : FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            _victoryBannerTitleStyle.normal.textColor = Color.white;

            _victoryBannerSubStyle = new GUIStyle(baseLbl)
            {
                font = body,
                fontStyle = body != null ? FontStyle.Normal : FontStyle.Italic,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            _victoryBannerSubStyle.normal.textColor = Color.white;

            _victoryActStyle = new GUIStyle(baseLbl)
            {
                font = body,
                fontStyle = body != null ? FontStyle.Normal : FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            _victoryActStyle.normal.textColor = Color.white;

            _victorySkipStyle = new GUIStyle(baseLbl)
            {
                font = body,
                fontStyle = body != null ? FontStyle.Normal : FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            _victorySkipStyle.normal.textColor = Color.white;

            _victoryBannerStylesInit = true;
        }

        private void DrawVictorySequenceHud()
        {
            if (!IsVictorySequenceActive() || _whiteTex == null) return;
            EnsureVictoryBannerStyles();

            Color prevColor = GUI.color;
            float t = _victorySeqElapsed;
            float scale = Mathf.Clamp(UiH / 720f, 0.72f, 1.35f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.2f);

            // 1. Animated Cinema Letterbox Bars (top & bottom, sliding in over 0.45s)
            float barH = Mathf.Clamp(UiH * 0.12f, 60f, 94f);
            float barIn = Mathf.Clamp01(t / 0.45f);
            float barEase = 1f - Mathf.Pow(1f - barIn, 3f);
            float topBarY = Mathf.Lerp(-barH, 0f, barEase);
            float botBarY = UiH - barH * barEase;

            float textFadeOut = t > _victoryAwakeningDuration - 0.25f
                ? Mathf.Clamp01(1f - (t - (_victoryAwakeningDuration - 0.25f)) / 0.50f)
                : 1f;

            bool isSolarDaylight = _activeVictoryEnding == VictoryEndingKind.BallroomSolarAscension && t >= 4.10f;
            Color accent = isSolarDaylight ? VictoryBannerGold : VictoryBannerCrimson;
            Color hairlineCol = Color.Lerp(accent, VictoryBannerGold, (isSolarDaylight ? 0.80f : 0.46f) + 0.18f * pulse);
            float hairlineH = 1.5f;

            // Top & bottom black-velvet bars
            GUI.color = new Color(VictoryLetterboxVelvet.r, VictoryLetterboxVelvet.g, VictoryLetterboxVelvet.b, 0.96f);
            GUI.DrawTexture(new Rect(0f, topBarY, UiW, barH), _whiteTex);
            GUI.DrawTexture(new Rect(0f, botBarY, UiW, barH), _whiteTex);

            // 1.5px crimson-gold hairline borders along inner edges
            GUI.color = new Color(hairlineCol.r, hairlineCol.g, hairlineCol.b, 0.86f * barEase);
            GUI.DrawTexture(new Rect(0f, topBarY + barH - hairlineH, UiW, hairlineH), _whiteTex);
            GUI.DrawTexture(new Rect(0f, botBarY, UiW, hairlineH), _whiteTex);

            // Subtle central golden diamond resting on the top hairline
            DrawVictoryDiamond(UiW * 0.5f, topBarY + barH - hairlineH * 0.5f, 5.5f * scale, barEase * textFadeOut, pulse);

            // 2. Calligraphic title & subtitle cleanly inside the top letterbox bar
            if (t >= 0.20f)
            {
                float appear = Mathf.Clamp01((t - 0.20f) / 0.48f);
                float appearEase = 1f - Mathf.Pow(1f - appear, 3f);
                float alpha = appearEase * textFadeOut;

                if (alpha > 0.005f)
                {
                    float sidePad = 24f * scale;
                    float textW = Mathf.Max(200f, UiW - sidePad * 2f);
                    _victoryBannerTitleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(barH * 0.37f), 19, 34);
                    _victoryBannerSubStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(barH * 0.195f), 11, 18);

                    GetVictoryBannerCopy(t, out string title, out string subtitle);

                    Rect titleRect = new Rect(sidePad, topBarY + barH * 0.06f, textW, barH * 0.52f);

                    // Soft crimson-gold glow + dark ink shadow + luminous cream-gold calligraphy
                    GUI.color = new Color(accent.r, accent.g, accent.b, (0.55f + 0.18f * pulse) * alpha);
                    GUI.Label(new Rect(titleRect.x, titleRect.y + 1.8f * scale, titleRect.width, titleRect.height), title, _victoryBannerTitleStyle);
                    GUI.color = new Color(0.03f, 0.01f, 0.02f, 0.90f * alpha);
                    GUI.Label(new Rect(titleRect.x + 1.4f * scale, titleRect.y + 1.4f * scale, titleRect.width, titleRect.height), title, _victoryBannerTitleStyle);
                    Color titleTint = Color.Lerp(VictoryBannerCream, VictoryBannerGold, (isSolarDaylight ? 0.65f : 0.38f) + 0.20f * pulse);
                    GUI.color = new Color(titleTint.r, titleTint.g, titleTint.b, alpha);
                    GUI.Label(titleRect, title, _victoryBannerTitleStyle);

                    float subAppear = Mathf.Clamp01((t - 0.42f) / 0.42f);
                    float subAlpha = subAppear * alpha;
                    if (subAlpha > 0.01f)
                    {
                        Rect subRect = new Rect(sidePad + 12f * scale, topBarY + barH * 0.55f, textW - 24f * scale, barH * 0.36f);
                        GUI.color = new Color(0.03f, 0.01f, 0.02f, 0.85f * subAlpha);
                        GUI.Label(new Rect(subRect.x + 1.0f * scale, subRect.y + 1.0f * scale, subRect.width, subRect.height), subtitle, _victoryBannerSubStyle);
                        GUI.color = new Color(0.96f, 0.88f, 0.84f, 0.92f * subAlpha);
                        GUI.Label(subRect, subtitle, _victoryBannerSubStyle);
                    }
                }
            }

            // 3. Bottom letterbox bar: Act indicator (left) + subtle Skip prompt (bottom-right)
            float botAlpha = Mathf.Clamp01((t - 0.25f) / 0.40f) * textFadeOut;
            if (botAlpha > 0.005f)
            {
                float sidePad = Mathf.Clamp(UiW * 0.032f, 18f, 44f);
                float rowY = botBarY + hairlineH;
                float rowH = Mathf.Max(20f, barH - hairlineH);

                _victoryActStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(barH * 0.205f), 11, 17);
                _victorySkipStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(barH * 0.195f), 11, 16);

                string actLabel = GetVictoryActIndicator(t);
                float pipX = sidePad + 5f * scale;
                float pipY = rowY + rowH * 0.5f;
                DrawVictoryDiamond(pipX, pipY, 4.8f * scale, botAlpha * 0.92f, pulse);

                Rect actRect = new Rect(sidePad + 18f * scale, rowY, UiW * 0.60f, rowH);
                Color actTint = Color.Lerp(VictoryBannerGold, VictoryBannerCream, 0.35f + 0.15f * pulse);
                GUI.color = new Color(actTint.r, actTint.g, actTint.b, 0.86f * botAlpha);
                GUI.Label(actRect, actLabel, _victoryActStyle);

                if (CanSkipActiveVictorySequence())
                {
                    float minSkipTime = _victoryIsReplay ? 0.35f : 1.80f;
                    float skipIn = Mathf.Clamp01((t - minSkipTime) / 0.35f);
                    float skipAlpha = skipIn * textFadeOut * (0.64f + 0.24f * pulse);
                    string skipPrompt = GetVictorySkipPrompt();
                    float skipW = Mathf.Clamp(UiW * 0.34f, 160f, 360f);
                    Rect skipRect = new Rect(UiW - sidePad - skipW, rowY, skipW, rowH);
                    GUI.color = new Color(VictoryBannerCream.r, VictoryBannerCream.g, VictoryBannerCream.b, skipAlpha);
                    GUI.Label(skipRect, skipPrompt, _victorySkipStyle);
                }
            }

            // 4. Smooth curtain transition into storybook (main) or Victory overlay (extra maps)
            if (t >= _victoryAwakeningDuration)
            {
                float u = Mathf.Clamp01((t - _victoryAwakeningDuration) / VictoryTransitionFadeDuration);
                float smoothU = u * u * (3f - 2f * u);
                Color startCol = _activeVictoryEnding == VictoryEndingKind.BallroomSolarAscension
                    ? new Color(0.95f, 0.78f, 0.36f, 1f)
                    : new Color(0.32f, 0.02f, 0.07f, 1f);
                Color curtain = Color.Lerp(startCol, VictoryCurtainLeather, Mathf.Clamp01((u - 0.22f) / 0.78f));
                GUI.color = new Color(curtain.r, curtain.g, curtain.b, smoothU);
                GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            }

            GUI.color = prevColor;
        }

        private string GetVictoryActIndicator(float t)
        {
            switch (_activeVictoryEnding)
            {
                case VictoryEndingKind.MorganaKingCoronation:
                    if (t >= 4.95f)
                    {
                        return CrimsonLoc.Pick6(
                            "ACTE II — COURONNEMENT",
                            "ACT II — CORONATION",
                            "ACTO II — CORONACIÓN",
                            "AKT II — KRÖNUNG",
                            "ATTO II — INCORONAZIONE",
                            "ATO II — COROAÇÃO");
                    }
                    return CrimsonLoc.Pick6(
                        "ACTE I — ÉVEIL DU CHÂTEAU",
                        "ACT I — CASTLE AWAKENING",
                        "ACTO I — DESPERTAR DEL CASTILLO",
                        "AKT I — ERWACHEN DES SCHLOSSES",
                        "ATTO I — RISVEGLIO DEL CASTELLO",
                        "ATO I — DESPERTAR DO CASTELO");

                case VictoryEndingKind.CloisterBloodFountains:
                    if (t >= 2.25f)
                    {
                        return CrimsonLoc.Pick6(
                            "ACTE II — COMPAGNON NIGHTMARE",
                            "ACT II — NIGHTMARE COMPANION",
                            "ACTO II — COMPAÑERO NIGHTMARE",
                            "AKT II — GEFÄHRTE NIGHTMARE",
                            "ATTO II — COMPAGNO NIGHTMARE",
                            "ATO II — COMPANHEIRO NIGHTMARE");
                    }
                    return CrimsonLoc.Pick6(
                        "ACTE I — FONTAINES POURPRES",
                        "ACT I — CRIMSON FOUNTAINS",
                        "ACTO I — FUENTES CARMESÍ",
                        "AKT I — PURPURBRUNNEN",
                        "ATTO I — FONTANE CREMISI",
                        "ATO I — FONTES CARMESIM");

                case VictoryEndingKind.AlleysBlackRoses:
                    if (t >= 2.45f)
                    {
                        return CrimsonLoc.Pick6(
                            "ACTE II — ESCORTE ROYALE",
                            "ACT II — ROYAL ENTOURAGE",
                            "ACTO II — SÉQUITO REAL",
                            "AKT II — KÖNIGLICHES GEFOLGE",
                            "ATTO II — SCORTA REALE",
                            "ATO II — ESCOLTA REAL");
                    }
                    return CrimsonLoc.Pick6(
                        "ACTE I — ROSES NOIRES",
                        "ACT I — BLACK ROSES",
                        "ACTO I — ROSAS NEGRAS",
                        "AKT I — SCHWARZE ROSEN",
                        "ATTO I — ROSE NERE",
                        "ATO I — ROSAS NEGRAS");

                default: // BallroomSolarAscension
                    if (t >= 4.15f)
                    {
                        return CrimsonLoc.Pick6(
                            "ACTE II — MAÎTRISE DU JOUR",
                            "ACT II — DAYLIGHT MASTERY",
                            "ACTO II — DOMINIO DEL DÍA",
                            "AKT II — MEISTER DES TAGES",
                            "ATTO II — DOMINIO DEL GIORNO",
                            "ATO II — DOMÍNIO DO DIA");
                    }
                    return CrimsonLoc.Pick6(
                        "ACTE I — ABSORPTION SOLAIRE",
                        "ACT I — SOLAR ABSORPTION",
                        "ACTO I — ABSORCIÓN SOLAR",
                        "AKT I — SONNENABSORPTION",
                        "ATTO I — ASSORBIMENTO SOLARE",
                        "ATO I — ABSORÇÃO SOLAR");
            }
        }

        private string GetVictorySkipPrompt()
        {
            string skipWord = CrimsonLoc.Pick6("Passer", "Skip", "Omitir", "Überspringen", "Salta", "Pular");
            if (_usingGamepad)
            {
                return $"[{CrimsonGamepadLabels.Confirm()}] {skipWord}";
            }
            string spaceKey = CrimsonLoc.Pick6("ESPACE", "SPACE", "ESPACIO", "LEERTASTE", "SPAZIO", "ESPAÇO");
            return $"[{spaceKey}] {skipWord}";
        }

        private void GetVictoryBannerCopy(float t, out string title, out string subtitle)
        {
            switch (_activeVictoryEnding)
            {
                case VictoryEndingKind.MorganaKingCoronation:
                    if (t >= 4.95f)
                    {
                        title = CrimsonLoc.Pick6(
                            "Le Roi des Vampires",
                            "The Vampire King",
                            "El Rey de los Vampiros",
                            "Der König der Vampire",
                            "Il Re dei Vampiri",
                            "O Rei dos Vampiros");
                        subtitle = CrimsonLoc.Pick6(
                            "Couronne et Cape Royale débloquées — votre peuple célèbre son souverain",
                            "Royal Crown & Cape unlocked — your kin celebrate their sovereign",
                            "Corona y Capa Real desbloqueadas — tu pueblo celebra a su soberano",
                            "Krone & Königsumhang freigeschaltet — dein Volk feiert seinen Herrscher",
                            "Corona e Mantello Reale sbloccati — il tuo popolo celebra il suo sovrano",
                            "Coroa e Capa Real desbloqueadas — seu povo celebra o soberano");
                    }
                    else
                    {
                        title = CrimsonLoc.Pick6(
                            "La Lune s'est Révélée",
                            "The Moon Has Revealed Itself",
                            "La Luna se ha Revelado",
                            "Der Mond hat sich Offenbart",
                            "La Luna si è Rivelata",
                            "A Lua se Revelou");
                        subtitle = CrimsonLoc.Pick6(
                            "Morgana est vaincue — votre château surgit des profondeurs",
                            "Morgana is vanquished — your vampire castle rises from the earth",
                            "Morgana ha caído — tu castillo de vampiros emerge de la tierra",
                            "Morgana ist besiegt — dein Vampirschloss erhebt sich aus der Tiefe",
                            "Morgana è sconfitta — il tuo castello sorge dalle profondità",
                            "Morgana foi vencida — seu castelo vampiro emerge das profundezas");
                    }
                    break;

                case VictoryEndingKind.CloisterBloodFountains:
                    title = CrimsonLoc.Pick6(
                        "Sortilège des Fontaines Brisé",
                        "Fountain Curse Shattered",
                        "Hechizo de las Fuentes Roto",
                        "Brunnenfluch Gebrochen",
                        "Incantesimo delle Fontane Spezzato",
                        "Feitiço das Fontes Quebrado");
                    subtitle = t >= 2.25f
                        ? CrimsonLoc.Pick6(
                            "Nightmare rejoint votre quête ! (+5% de Sang sur toutes les cartes)",
                            "Nightmare joins your side! (+5% Blood across all maps)",
                            "Nightmare se une a ti! (+5% de Sangre en todos los mapas)",
                            "Nightmare schließt sich dir an! (+5% Blut auf allen Karten)",
                            "Nightmare si unisce a te! (+5% Sangue su tutte le mappe)",
                            "Nightmare se junta a você! (+5% de Sangue em todos os mapas)")
                        : CrimsonLoc.Pick6(
                            "L'eau bénite se change en sang pourpre — les vampires célèbrent !",
                            "Holy water turns crimson red — the vampires rejoice!",
                            "El agua bendita se vuelve sangre carmesí — los vampiros celebran!",
                            "Weihwasser wird zu Purpurblut — die Vampire jubeln!",
                            "L'acqua santa diventa sangue cremisi — i vampiri esultano!",
                            "A água benta vira sangue carmesim — os vampiros celebram!");
                    break;

                case VictoryEndingKind.AlleysBlackRoses:
                    title = CrimsonLoc.Pick6(
                        "Sortilège des Piques Brisé",
                        "Spike Curse Shattered",
                        "Hechizo de los Picos Roto",
                        "Stachelfluch Gebrochen",
                        "Incantesimo delle Spine Spezzato",
                        "Feitiço dos Espinhos Quebrado");
                    subtitle = t >= 2.45f
                        ? CrimsonLoc.Pick6(
                            "Escorte de Chauves-Souris débloquée ! (+3% Vitesse sur toutes les cartes)",
                            "Bat Entourage unlocked! (+3% Speed across all maps)",
                            "Séquito de Murciélagos desbloqueado! (+3% Velocidad en todos los mapas)",
                            "Fledermaus-Gefolge freigeschaltet! (+3% Tempo auf allen Karten)",
                            "Scorta di Pipistrelli sbloccata! (+3% Velocità su tutte le mappe)",
                            "Escolta de Morcegos desbloqueada! (+3% Velocidade em todos os mapas)")
                        : CrimsonLoc.Pick6(
                            "Le bois vole en éclats — des roses noires fleurissent sur les ruelles !",
                            "The wood shatters — black roses bloom across the floor!",
                            "La madera estalla en astillas — brotan rosas negras por las callejuelas!",
                            "Das Holz zersplittert — schwarze Rosen erblühen in den Gassen!",
                            "Il legno va in frantumi — rose nere sbocciano nei vicoli!",
                            "A madeira se estilhaça — rosas negras florescem pelas vielas!");
                    break;

                default: // BallroomSolarAscension
                    if (t >= 4.15f)
                    {
                        title = CrimsonLoc.Pick6(
                            "Souverain du Jour et de la Nuit",
                            "Lord of Day and Night",
                            "Soberano del Día y la Noche",
                            "Herrscher über Tag und Nacht",
                            "Sovrano del Giorno e della Notte",
                            "Soberano do Dia e da Noite");
                        subtitle = CrimsonLoc.Pick6(
                            "Costume Doré Gothique débloqué — même le soleil ne peut plus vous brûler !",
                            "Golden Gothic Suit unlocked — now you can walk even in broad daylight!",
                            "Traje Dorado Gótico desbloqueado — ahora puedes caminar incluso de día!",
                            "Goldenes Gotik-Gewand freigeschaltet — selbst die Sonne kann dir nichts anhaben!",
                            "Abito Dorato Gotico sbloccato — ora puoi camminare anche in pieno giorno!",
                            "Traje Dourado Gótico desbloqueado — agora você pode caminhar até sob o sol!");
                    }
                    else
                    {
                        title = CrimsonLoc.Pick6(
                            "Dernier Sortilège : Le Soleil",
                            "Final Curse: The Sun",
                            "Último Hechizo: El Sol",
                            "Letzter Fluch: Die Sonne",
                            "Ultimo Incantesimo: Il Sole",
                            "Último Feitiço: O Sol");
                        subtitle = CrimsonLoc.Pick6(
                            "Vous absorbez les rayons solaires dans les airs...",
                            "You absorb the lethal solar rays in mid-air...",
                            "Absorbes los rayos solares en el aire...",
                            "Du absorbierst die Sonnenstrahlen in der Luft...",
                            "Assorbi i raggi solari sospeso in aria...",
                            "Você absorve os raios solares em pleno ar...");
                    }
                    break;
            }
        }

        private void DrawVictoryDiamond(float cx, float cy, float size, float alpha, float pulse)
        {
            if (alpha <= 0.005f) return;
            Matrix4x4 prevMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(cx, cy));
            try
            {
                GUI.color = new Color(VictoryBannerGold.r, VictoryBannerGold.g, VictoryBannerGold.b, (0.88f + 0.12f * pulse) * alpha);
                GUI.DrawTexture(new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), _whiteTex);
            }
            finally
            {
                GUI.matrix = prevMat;
            }
        }
    }
}
