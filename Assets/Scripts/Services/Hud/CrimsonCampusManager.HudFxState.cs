using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private struct HudBloodDrop
        {
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Size;
            public float Life;
            public float MaxLife;
            public bool IsDrip;
        }

        // Etats d'animation du HUD
        private float _hudIntroT;
        private float _drawerAnimT;
        private float _threatAnimT;
        private float _deathAnimT;
        private float _displayedMoonFill;
        private double _displayedBlood;
        private bool _hudCountersInit;

        // Rebonds reactifs sur changement de stats
        private double _lastObservedBlood;
        private int _lastObservedGirls;
        private int _lastObservedAllure;
        private int _lastObservedRoses;
        private float _bloodPopT;
        private float _girlsPopT;
        private float _allurePopT;
        private float _rosesPopT;

        // Recul et flash pret des slots d'action
        private float _slotDashRecoil;
        private float _slotPulseRecoil;
        private float _slotSacRecoil;
        private float _slotDashReadyFlash;
        private float _slotPulseReadyFlash;
        private bool _wasDashCooling;
        private bool _wasPulseCooling;

        // Systeme de hoover sanglant (suivi fluide par ID d'element)
        private readonly Dictionary<string, float> _hudHoverT = new Dictionary<string, float>();
        private readonly Dictionary<string, Rect> _hudHoverRects = new Dictionary<string, Rect>();
        private readonly HashSet<string> _hudHoveredNow = new HashSet<string>();
        private readonly HashSet<string> _hudHoveredPrev = new HashSet<string>();
        private readonly HashSet<string> _hudBloodyHoverNow = new HashSet<string>();
        private readonly List<string> _hudHoverKeyBuf = new List<string>();
        private readonly List<HudBloodDrop> _hudBloodDrops = new List<HudBloodDrop>();
        private float _hoverDripAccum;

        private Texture2D _hudHoverBloodTex;
        private GUIStyle _hoverBloodStyle;
        private bool _modalClosedThisFrame;
    }
}
