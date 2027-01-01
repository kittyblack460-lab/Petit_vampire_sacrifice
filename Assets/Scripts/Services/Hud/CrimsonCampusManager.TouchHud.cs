using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private static readonly Color TouchGold = new Color(1f, 0.79f, 0.45f);
        private static readonly Color TouchRose = new Color(1f, 0.39f, 0.52f);
        private static readonly Color TouchLilac = new Color(0.78f, 0.64f, 1f);
        private static readonly Color TouchInk = new Color(0.075f, 0.02f, 0.10f, 0.76f);

        private GUIStyle _touchButtonLabel, _touchCounter;
        private GUIStyle TouchLabel => _touchButtonLabel ??= new GUIStyle(_centerBoldStyle)
            { fontSize = 20, padding = new RectOffset(), wordWrap = false, alignment = TextAnchor.MiddleCenter };
        private GUIStyle TouchCounter => _touchCounter ??= new GUIStyle(TouchLabel) { fontSize = 24 };

        private GUIStyle _touchMessage;
        private GUIStyle TouchMessage => _touchMessage ??= new GUIStyle(TouchLabel)
            { wordWrap = true, clipping = TextClipping.Clip, padding = new RectOffset(12, 12, 4, 4) };

        private void DrawTouchStats()
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect r = GetTopLeftHudRect();
            GUI.Box(r, GUIContent.none, _panelStyle);
            int girls = GetTotalGirls();
            bool risk = !_state.eternalNightAchieved && _state.blood >= CrimsonBalance.CalcWerewolfBloodThreshold(_state);
            bool hunted = !_state.eternalNightAchieved && girls >= CrimsonBalance.CalcHunterThreshold(_state);
            DrawTutorialSpriteIcon("blood_anim", new Rect(r.x + 10f, r.y + 10f, 34f, 34f), 1f);
            DrawShadowedLabel(new Rect(r.x + 44f, r.y, 100f, r.height),
                GameCatalog.FormatNumber(_displayedBlood), TouchCounter, risk ? TouchRose : Color.white);
            DrawTutorialSpriteIcon("girl", new Rect(r.x + 148f, r.y + 9f, 36f, 36f), 1f);
            DrawShadowedLabel(new Rect(r.x + 183f, r.y, 60f, r.height),
                girls.ToString(), TouchCounter, hunted ? TouchRose : Color.white);
        }

        private void DrawTouchGoal(Rect r, float fraction, bool won)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = Color.white;
            Rect moon = new Rect(r.xMax - 52f, r.y + 8f, 44f, 44f);
            DrawTutorialSpriteIcon("blood_anim", new Rect(r.x + 10f, r.y + 12f, 36f, 36f), 1f);
            DrawShadowedLabel(new Rect(r.x + 48f, r.y + 4f, r.width - 100f, 30f),
                GameCatalog.FormatNumber(_state.runBlood) + " / 10T", TouchCounter, won ? TouchGold : Color.white);
            Rect tube = new Rect(r.x + 48f, r.y + 36f, r.width - 98f, 14f);
            HudBloodLiquidGaugePainter.DrawLiquidBloodToMoon(tube, moon, _whiteTex,
                fraction, _bloodGoalPulseT, won, BloodGoalMilestoneLabels.Length - 1);
            GUI.color = old;
        }

        private string TouchHint(string action)
        {
            switch (action)
            {
                case "dash": return "Dash";
                case "grimoire": return CrimsonLoc.Pick6("Livre", "Book", "Libro", "Buch", "Libro", "Livro");
                case "super": return "Super";
                case "sacrifice": return "Auto";
                case "interact": return CrimsonLoc.Pick6("Arbre", "Tree", "Arbol", "Baum", "Albero", "Arvore");
                default: return CrimsonLoc.Pick6("Toucher", "Tap", "Toca", "Tippen", "Tocca", "Toque");
            }
        }

        private void TouchDisc(Vector2 center, float radius, Color fill, float border = 0f)
        {
            Rect r = new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);
            GUI.DrawTexture(r, _whiteTex, ScaleMode.StretchToFill, true, 0f, fill, border, radius);
        }

        private void DrawTouchStick(Vector2 c, float scale, Vector2 move)
        {
            TouchDisc(c, 102f * scale, new Color(0.07f, 0.02f, 0.09f, 0.53f));
            TouchDisc(c, 102f * scale, new Color(1f, 0.79f, 0.45f, 0.65f), 3f * scale);
            TouchDisc(c, 88f * scale, new Color(1f, 0.72f, 0.62f, 0.24f), 2f * scale);
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = i % 2 == 0 ? Vector2.up : Vector2.right;
                TouchDisc(c + dir * ((i < 2 ? 87f : -87f) * scale), 4f * scale, TouchGold);
            }
            // Le pouce garde sa course logique de 70. Le disque reste dans le bord doré.
            const float visualTravel = 102f - 39f - 3f;
            Vector2 knob = c + new Vector2(move.x, -move.y) * (visualTravel * scale);
            TouchDisc(knob, 39f * scale, new Color(0.52f, 0.045f, 0.15f, 0.94f));
            TouchDisc(knob, 39f * scale, TouchGold, 3f * scale);
            TouchDisc(knob, 29f * scale, new Color(1f, 0.53f, 0.62f, 0.6f), 2f * scale);
            TouchDisc(knob, 9f * scale, TouchGold);
        }

        private void DrawTouchButton(TouchAction action, string icon, Color accent, string caption = null,
            bool locked = false, float cooldown = 0f)
        {
            Rect r = TouchButton(action);
            if (r.width < 1f) return;
            Vector2 c = r.center;
            float radius = r.width * 0.5f;
            bool pressed = _touchFlash[(int)action] > Time.unscaledTime;
            bool dim = locked || cooldown > 0f;
            Color edge = dim ? new Color(0.69f, 0.62f, 0.66f, 0.69f) : accent;
            TouchDisc(c, radius, TouchInk);
            if (pressed) TouchDisc(c, radius - 4f, new Color(accent.r, accent.g, accent.b, 0.45f));
            TouchDisc(c, radius, pressed ? Color.white : edge, pressed ? 5f : 3f);
            TouchDisc(c, radius - 6f, new Color(edge.r, edge.g, edge.b, 0.35f), 1.5f);

            if (action == TouchAction.Pause)
            {
                GUI.color = TouchGold;
                GUI.DrawTexture(new Rect(c.x - 11f, c.y - 13f, 7f, 26f), _whiteTex);
                GUI.DrawTexture(new Rect(c.x + 4f, c.y - 13f, 7f, 26f), _whiteTex);
                GUI.color = Color.white;
                return;
            }
            if (action == TouchAction.Cycle)
            {
                DrawShadowedLabel(r, ">>", TouchCounter, accent);
                return;
            }

            float size = radius * (action == TouchAction.Tree ? 0.92f : action == TouchAction.Book ? 1.10f : 1.20f);
            if (pressed) size *= 0.86f;
            Rect symbol = new Rect(c.x - size / 2f, c.y - size / 2f - (caption == null ? 0f : radius * 0.20f), size, size);
            DrawTutorialSpriteIcon(icon, symbol, locked ? 0.82f : dim ? 0.49f : 1f);
            if (caption != null)
            {
                Rect label = new Rect(r.x, c.y + radius * 0.28f, r.width, 26f);
                DrawShadowedLabel(label, caption, TouchLabel, locked ? Color.white : accent, 0.95f);
            }
            if (locked)
            {
                Vector2 pin = c + new Vector2(0.63f, -0.65f) * radius;
                TouchDisc(pin, 21f, TouchInk);
                TouchDisc(pin + Vector2.down * 5f, 8f, TouchGold, 3f);
                GUI.color = TouchGold;
                GUI.DrawTexture(new Rect(pin.x - 11f, pin.y - 1f, 22f, 14f), _whiteTex);
                GUI.color = Color.white;
            }
            else if (cooldown > 0f)
            {
                TouchDisc(symbol.center, 24f, TouchInk);
                DrawShadowedLabel(symbol, Mathf.CeilToInt(cooldown).ToString(), TouchCounter, Color.white);
            }
        }

        private void DrawTouchControls()
        {
            if (Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = Color.white;
            DrawTouchStick(StickCenter, 1f, _touchMove);
            DrawTouchButton(TouchAction.Book, "book", TouchGold, TouchHint("grimoire"));
            DrawTouchButton(TouchAction.Pause, null, TouchGold);
            DrawTouchButton(TouchAction.Dash, "dash", TouchLilac, TouchHint("dash"),
                !IsDashUnlocked(), _dashCharges > 0 ? 0f : _dashCooldown);
            DrawTouchButton(TouchAction.Tree, "tree_sprite", TouchRose, TouchHint("interact"));
            var power = ResolveEquippedSuperPower();
            if (power == null)
                DrawTouchButton(TouchAction.Super, "super", TouchGold, TouchHint("super"), true);
            else
            {
                float remaining = GetSuperPowerTimeLeft(power.Id);
                DrawTouchButton(TouchAction.Super, power.IconKey, GameCatalog.Hex(power.AccentHex),
                    TouchHint("super"), false, remaining > 0f ? remaining : _superPowerCooldownLeft);
                DrawTouchButton(TouchAction.Cycle, null, TouchLilac);
            }
            GUI.color = old;
        }

        private float DrawTouchPrompt(Rect area, TutorialPromptAction action, float alpha)
        {
            float size = Mathf.Min(area.height, 54f);
            Rect icon = new Rect(area.x, area.center.y - size / 2f, size, size);
            string key;
            switch (action)
            {
                case TutorialPromptAction.Move:
                    // Le mini-stick a sa propre course. Le bouton reste dans la couronne,
                    // même en butée, sans modifier la sensibilité de la commande de jeu.
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(icon, TutorialInputPromptTextures.GetStickWellTex());
                    Vector2 move = Vector2.ClampMagnitude(new Vector2(_touchMove.x, -_touchMove.y), 1f);
                    Vector2 center = icon.center + move * (icon.width * 0.19f);
                    float radius = icon.width * 0.26f;
                    GUI.color = new Color(1f, 0.43f, 0.52f, alpha);
                    GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f),
                        TutorialInputPromptTextures.GetStickCapTex());
                    return size;
                case TutorialPromptAction.OpenGrimoire: key = "book"; break;
                case TutorialPromptAction.CharmKiss: key = "heart"; break;
                case TutorialPromptAction.Sacrifice: key = "altar"; break;
                case TutorialPromptAction.Dash: key = "dash"; break;
                case TutorialPromptAction.ClimbTree: key = "tree_sprite"; break;
                case TutorialPromptAction.SuperPower: key = ResolveEquippedSuperPower()?.IconKey ?? "super"; break;
                case TutorialPromptAction.CycleSuperPower: GUI.Label(icon, ">>", TouchCounter); return size;
                default: return 0f;
            }
            DrawTutorialSpriteIcon(key, icon, alpha);
            return size;
        }
    }
}
