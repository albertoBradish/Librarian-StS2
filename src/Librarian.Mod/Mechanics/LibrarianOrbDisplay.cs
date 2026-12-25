using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using Godot;
using Librarian.Core;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Context;
using System.Globalization;


namespace Librarian.Mechanics;

public partial class LibrarianOrbDisplay : Control
{
    internal const float OrbSize = 72;
    internal const float ForegroundScale = 1.05f;
    internal const float BackgroundScale = 0.88f;
    internal const float RowSeparation = 104;
    internal static readonly Color NegativeLockColor = new("ff6565");
    private static ShaderMaterial? _lockMaterial;
    // Align the dark core, not the outer flame/wave/leaf bounding rectangle.
    internal static Vector2 ArtworkOffset(OrbKind kind) => kind switch
    {
        OrbKind.Fire => new(0, -2),
        OrbKind.Tide => new(0, -1),
        OrbKind.Growth => new(2, -1),
        _ => Vector2.Zero
    };
    private sealed record OrbVisual(Control Root, TextureRect Sprite, Label Caption, TextureRect LockIcon, Label LockCaption, LibrarianOrbIdleAura Aura, LibrarianOrbIdleAura FrontAura, Label Change, LibrarianOrbLockAura060 LockAura)
    {
        public Tween? LayoutTween;
        public bool? Active;
        public bool? Foreground;
        public Vector2 Destination;
        public long? PreviousValue;
        public int? PreviousLockTurns;
        public float FeedbackAge = 1;
        public float ValueAge = 1, LockAge = 1;
        public Color ValueColor = Colors.White, LockColor = Colors.White;
    }
    private readonly Dictionary<OrbKind, OrbVisual> _visuals = new();
    private LibrarianSession? _session;
    private IReadOnlyList<OrbKind> _positions = [];
    private (bool Reduced, LibrarianLockedOrbDisplayMode LockMode, OrbKind? Hovered, string Language)? _presentation;
    private OrbKind? _hovered;
    private string? _lastHoverText;
    private Label? _feedback;
    private double _feedbackRemaining;
    private double _idleTime;
    private LibrarianOrbMagicCircle? _circle;
    private LibrarianOrbMagicCircle? _needle;
    private bool _remote;
    private LibrarianWaterShield? _waterShield;

    internal float FormationRadius { get; private set; } = 138f;
    private float _backgroundRise;
    private float _backgroundSpread;
    private float _foregroundRise;
    internal LibrarianOrbMagicCircle MagicCircle => _circle!;
    internal LibrarianOrbMagicCircle ForegroundNeedle => _needle!;


    public void Initialize(LibrarianSession session)
    {
        _session = session;
        _positions = session.Orbs.Positions;
        _remote = !LocalContext.IsMe(session.Player);
        if (!_remote) LibrarianOrbVfx.Safely(() => LibrarianThermalField.Prime(this));
        _waterShield = new LibrarianWaterShield { Name = "LibrarianWaterShield", Session = session };
        AddChild(_waterShield);
        // The circle is a sibling before native Visuals, while this display remains after it.
        // Both stay on the combat canvas plane; negative Z would fall behind the room.
        bool sand = session.Player.Creature.CombatState?.Enemies.Any(e =>
            e.Monster is MegaCrit.Sts2.Core.Models.Monsters.TheInsatiable) == true;
        _circle = new LibrarianOrbMagicCircle { Name = "LibrarianRearMagicCircle", ZIndex = 0, SandContrast = sand };
        GetParent().AddChild(_circle);
        GetParent().MoveChild(_circle, 0);
        _needle = new LibrarianOrbMagicCircle { Name = "ForegroundNeedle", IndicatorOnly = true, ZIndex = 0, SandContrast = sand };
        AddChild(_needle);
        foreach (var kind in Enum.GetValues<OrbKind>())
        {
            var slot = new Control { Name = kind.ToString(), Size = new(OrbSize, OrbSize), PivotOffset = new(OrbSize / 2, OrbSize / 2), MouseFilter = MouseFilterEnum.Pass, FocusMode = FocusModeEnum.All };
            AddChild(slot);
            var aura = new LibrarianOrbIdleAura { Position = new(36, 36), Kind = kind };
            slot.AddChild(aura);
            // Ignore the source texture's minimum size BEFORE assigning its 1280px image.
            // Otherwise Godot expands the control before the later IgnoreSize assignment.
            var sprite = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Texture = GD.Load<Texture2D>(LibrarianOrbVfx.TexturePath(kind)), Position = ArtworkOffset(kind), Size = new(OrbSize, OrbSize),
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore, PivotOffset = new(36, 36) };
            slot.AddChild(sprite);
            var frontAura = new LibrarianOrbIdleAura { Position = new(36, 36), Kind = kind, Front = true };
            slot.AddChild(frontAura);
            var caption = NewLabel(Vector2.Zero, new(OrbSize, OrbSize), 24);
            caption.Name = "OrbValue";
            caption.PivotOffset = new(36, 36);
            slot.AddChild(caption);
            var lockAura = new LibrarianOrbLockAura060 { Name = "LockGlow", Position = new(36,36), Visible = false };
            slot.AddChild(lockAura);
            var lockIcon = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Texture = GD.Load<Texture2D>(LibrarianOrbLockAura060.TexturePath),
                Position = Vector2.Zero, Size = new(OrbSize, OrbSize),
                // Keep the selected thorn arms on the orb rim and soften only the crossing under the numeral.
                Material = _lockMaterial ??= new ShaderMaterial { Shader = new Shader { Code = """
                    shader_type canvas_item;
                    void fragment() {
                        vec4 art = texture(TEXTURE, UV) * COLOR;
                        art.a *= mix(0.16, 0.88, smoothstep(0.10, 0.27, length(UV - vec2(0.5))));
                        COLOR = art;
                    }
                    """ } },
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
            slot.AddChild(lockIcon);
            // Both display modes keep the central numeral above the thorn crossing.
            slot.MoveChild(caption, lockIcon.GetIndex());
            var lockCaption = NewLabel(Vector2.Zero, new(OrbSize, OrbSize), 24);
            lockCaption.Name = "LockTurns";
            lockCaption.PivotOffset = new(36, 36);
            slot.AddChild(lockCaption);
            var change = NewLabel(new(-28, 68), new(128, 28), 18);
            change.Visible = false;
            slot.AddChild(change);
            slot.MouseEntered += () => { _hovered = kind; ShowHover(kind); };
            slot.MouseExited += () => { _hovered = null; _lastHoverText = null; NHoverTipSet.Remove(slot); };
            slot.FocusEntered += () => { _hovered = kind; ShowHover(kind); };
            slot.FocusExited += () => { _hovered = null; _lastHoverText = null; NHoverTipSet.Remove(slot); };
            _visuals.Add(kind, new(slot, sprite, caption, lockIcon, lockCaption, aura, frontAura, change, lockAura));
        }
        _feedback = NewLabel(new(-155, 100), new(310, 36), 22);
        _feedback.Name = "TideBlockFeedback";
        _feedback.Visible = false;
        AddChild(_feedback);
        RefreshState();
    }

    public override void _Process(double delta)
    {
        var room = NCombatRoom.Instance;
        Visible = _session is not null && room is not null && room.IsVisibleInTree()
            && !_session.Player.Creature.IsDead && GetParent() is MegaCrit.Sts2.Core.Nodes.Combat.NCreature host
            && host.Visuals.Visible;
        bool interactive = room is not null && ActiveScreenContext.Instance.IsCurrent(room);
        foreach (var v in _visuals.Values)
        {
            var filter = interactive ? MouseFilterEnum.Pass : MouseFilterEnum.Ignore;
            if (v.Root.MouseFilter != filter) v.Root.MouseFilter = filter;
        }
        if (!interactive && _hovered is { } previousHover)
        {
            NHoverTipSet.Remove(_visuals[previousHover].Root);
            _hovered = null; _lastHoverText = null;
        }
        if (_circle is not null) _circle.Visible = Visible && LibrarianPreferences050.Current.MagicCircle;
        if (_needle is not null) _needle.Visible = LibrarianPreferences050.Current.MagicCircle;
        if (_circle is not null)
            _circle.OverlimitActive = Visible && _session is not null
                && _session.Player.Creature.GetPower<Librarian.LibrarianCode.Powers.Implemented.OverlimitFormPower>() is not null
                && (LibrarianPreferences050.Current.TeammateEffects || LocalContext.IsMe(_session.Player));

        if (!Visible || _session is null)
        {
            if (_hovered is { } hovered) NHoverTipSet.Remove(_visuals[hovered].Root);
            _hovered = null; _lastHoverText = null;
            return;
        }
        var creature = room?.GetCreatureNode(_session.Player.Creature);
        if (creature?.Hitbox is not { } hitbox) { Visible = false; if (_circle is not null) _circle.Visible = false; return; }
        bool refined = LibrarianSpineRuntime.Find(_session.Player.Creature) is not null;
        GlobalPosition = hitbox.GetGlobalTransform() * new Vector2(hitbox.Size.X / 2, hitbox.Size.Y * (refined ? .46f : .30f));
        if (_waterShield is not null)
        {
            _waterShield.Position = new Vector2(0, hitbox.Size.Y * 0.20f);
            _waterShield.Radius = hitbox.Size.Y * 0.56f;
        }
        FormationRadius = Math.Max(hitbox.Size.X / 2 + 28, hitbox.Size.Y * (refined ? .575f : .30f) + 48);
        if (_remote) FormationRadius *= 0.75f;
        // Three vertices of one equilateral triangle on the SAME circle, shared center.
        _backgroundRise = refined ? -FormationRadius * .5f : 0;
        _backgroundSpread = refined ? FormationRadius * (MathF.Sqrt(3) * .5f - 1) : 0;
        _foregroundRise = 0;
        if (_circle is not null) { _circle.GlobalPosition = GlobalPosition; _circle.Configure(FormationRadius); }
        _circle?.Advance(delta);
        if (_remote && _circle is not null) _circle.Modulate = new Color(1, 1, 1, _hovered is null ? 0.28f : 0.65f);
        _needle?.Configure(FormationRadius);
        if (_needle is not null) _needle.Position = new Vector2(0, -_foregroundRise);
        RefreshState();
        bool idle = LibrarianPreferences050.Current.OrbIdle && !LibrarianPreferences050.Current.ReducedMotion;
        _idleTime += idle ? delta : 0;
        foreach (var (kind, v) in _visuals)
        {
            float phase = (float)_idleTime * (1.25f + (int)kind * 0.13f) + (int)kind * 2.1f;
            bool animate = idle && (!_remote || _hovered == kind);
            v.Aura.Visible = v.FrontAura.Visible = animate;
            if (animate)
            {
                v.Aura.SetAppearance(phase, v.Active == true, sessionLocked: v.LockIcon.Visible, delta);
                v.FrontAura.SetAppearance(phase, v.Active == true, sessionLocked: v.LockIcon.Visible, delta);
            }
            AdvanceFeedback(v, (float)delta);
            if (v.LockAura.Visible)
                v.LockAura.Advance(phase, animate, Math.Max(0, 1 - v.LockAge / .65f), delta);
        }
        _feedbackRemaining = Math.Max(0, _feedbackRemaining - delta);
        if (!LibrarianPreferences050.Current.TideBlockFeedback) _feedbackRemaining = 0;
        if (_feedback is not null) _feedback.Visible = _feedbackRemaining > 0;
    }

    public void RefreshState()
    {
        if (_session is null) return;
        var state = _session.Orbs;
        var prefs = LibrarianPreferences050.Current;
        var presentation = (prefs.ReducedMotion, prefs.LockedOrbDisplay, _hovered, LibrarianLanguage.Selected);
        bool presentationChanged = _presentation != presentation;
        _presentation = presentation;
        int background = 0;
        for (int i = 0; i < _positions.Count; i++)
        {
            var kind = _positions[i];
            var v = _visuals[kind];
            bool foreground = i == 0;
            var destination = foreground ? new Vector2(-36, -FormationRadius - _foregroundRise - 36)
                : new Vector2((background++ == 0 ? -1 : 1) * (FormationRadius + _backgroundSpread) - 36, -_backgroundRise - 36);
            float size = foreground ? ForegroundScale : BackgroundScale;
            if (_remote) size *= 0.75f;
            bool moved = v.Destination != destination || v.Foreground != foreground;
            if (v.Foreground is null || prefs.ReducedMotion && (moved || presentationChanged))
            {
                v.LayoutTween?.Kill(); v.Root.Position = destination; v.Root.Scale = Vector2.One * size;
            }
            else if (moved)
            {
                v.LayoutTween?.Kill();
                v.LayoutTween = CreateTween().SetParallel();
                Vector2 start = v.Root.Position;
                // Refined side-to-side travel passes above the head/hand envelope.
                // Keep the legacy curve for non-Spine recipients of the orb display.
                bool raised = _backgroundRise != 0;
                bool around = raised ? (start.X + 36) * (destination.X + 36) < 0 : start.X < -100 && destination.X > 0;
                v.LayoutTween.TweenMethod(Callable.From<float>(t =>
                    v.Root.Position = start.Lerp(destination, t) + new Vector2(0, around ? (raised ? -1 : 1) * FormationRadius * Mathf.Sin(Mathf.Pi * t) : 0)),
                    0f, 1f, 0.35).SetTrans(Tween.TransitionType.Sine);
                v.LayoutTween.TweenProperty(v.Root, "scale", Vector2.One * size, 0.25);
            }
            v.Destination = destination; v.Foreground = foreground;
            int value = state.Value(kind);
            bool active = state.IsActivated(kind);
            int locked = state.LockedTurns(kind);
            if (!moved && !presentationChanged && v.PreviousValue == value && v.Active == active && v.PreviousLockTurns == locked)
                continue;

            var orb = new OrbView(kind, value, active, foreground, locked);
            // Native SceneContainer is -10 and relic VFX are -9. Raising an orb
            // locally to +2 incorrectly paints it over relic activation ghosts.
            v.Root.ZIndex = 0;
            if (v.Active != orb.IsActivated)
            {
                v.Sprite.Modulate = orb.IsActivated ? Colors.White : new Color(0.48f, 0.51f, 0.55f, 0.9f);
                v.Active = orb.IsActivated;
            }
            var lockMode = prefs.LockedOrbDisplay;
            bool showLockedValues = lockMode == LibrarianLockedOrbDisplayMode.ValueAndTurns;
            string lockText = OrbPresentation.CenterText(orb);
            if (orb.IsLocked && lockMode == LibrarianLockedOrbDisplayMode.NegativeTurns) lockText = "−" + lockText;
            string centerText = showLockedValues ? orb.Value.ToString(CultureInfo.InvariantCulture) : lockText;
            if (v.Caption.Text != centerText)
            {
                v.Caption.Text = centerText;
                // Fit the actual native glyph widths, including large retained values.
                int fontSize = 24;
                var font = v.Caption.GetThemeFont("font");
                while (fontSize > 8 && font.GetStringSize(centerText, fontSize: fontSize).X > 64) fontSize--;
                v.Caption.AddThemeFontSizeOverride("font_size", fontSize);
                v.Caption.Size = new(OrbSize, OrbSize);
            }
            bool showValues = !_remote || _hovered == orb.Kind;
            v.Root.Modulate = new Color(1, 1, 1, showValues ? 1 : 0.55f);
            v.Caption.Visible = (!orb.IsLocked || showLockedValues) && showValues;
            v.LockIcon.Visible = orb.IsLocked;
            v.LockAura.Visible = orb.IsLocked;
            v.LockCaption.Visible = orb.IsLocked && showValues;
            v.LockCaption.Text = lockText;
            v.LockCaption.Position = showLockedValues ? new(0, OrbSize) : Vector2.Zero;
            v.LockCaption.Size = showLockedValues ? new(OrbSize, 24) : new(OrbSize, OrbSize);
            v.LockCaption.PivotOffset = v.LockCaption.Size / 2;
            v.LockCaption.AddThemeFontSizeOverride("font_size", showLockedValues ? 16 : v.Caption.GetThemeFontSize("font_size"));
            if (orb.IsLocked && v.LockAge >= .65f)
                v.LockCaption.AddThemeColorOverride("font_color",
                    lockMode == LibrarianLockedOrbDisplayMode.NegativeTurns ? NegativeLockColor : RestingNumberColor);
            if (v.PreviousValue is { } before && before != orb.Value)
            {
                long difference = (long)orb.Value - before;
                string deltaText = difference > 0 ? "+" + difference : "−" + -difference;
                StartFeedback(v, deltaText,
                    new Color(difference > 0 ? "bcefa0" : "ffad91"));
            }
            if (v.PreviousLockTurns is { } priorLock && priorLock != orb.LockedTurns)
            {
                string change = !orb.IsLocked || orb.IsPermanentlyLocked || priorLock == 0 ? ""
                    : (orb.LockedTurns > priorLock ? "+" : "−") + Math.Abs((long)orb.LockedTurns - priorLock);
                StartFeedback(v, change, new Color(orb.IsLocked ? "d9b1ff" : "bcefa0"), lockNumber: orb.IsLocked);
            }
            v.PreviousValue = orb.Value;
            v.PreviousLockTurns = orb.LockedTurns;
            if (_hovered == kind) ShowHover(kind, orb);
        }
    }

    private void ShowHover(OrbKind kind, OrbView? orb = null)
    {
        if (_session is null || !Visible) return;
        orb ??= _session.Orbs.Snapshot()[kind];
        var tip = BuildHoverTip(orb);
        string text = tip.Title + "\n" + tip.Description;
        if (_lastHoverText == text) return;
        _lastHoverText = text;
        var root = _visuals[kind].Root;
        NHoverTipSet.Remove(root);
        var roots = new List<IHoverTip> { tip };
        if (orb.IsLocked) roots.Add(LibrarianHoverTips.Tip("LOCK"));
        NHoverTipSet.CreateAndShow(root, LibrarianHoverTips.Expand(roots), HoverTip.GetHoverTipAlignment(root))?.SetFollowOwner();
    }

    // A read-only view of this orb; position explains the displayed value even
    // while inactive or locked. Activation and settlement remain in the core.
    internal static HoverTip BuildHoverTip(OrbView orb)
    {
        var description = new LocString("static_hover_tips", $"LIBRARIAN_{LibrarianHoverTips.OrbKey(orb.Kind)}.description");
        description.Add("Value", orb.Value);
        string text = description.GetFormattedText() + "\n"
            + LibrarianLanguage.Format(orb.IsForeground ? "ORB_FRONT" : "ORB_BACK");
        if (orb.IsLocked)
            text += LibrarianLanguage.Format("LOCK_VALUE", ("Value", orb.Value))
                + (orb.IsPermanentlyLocked ? LibrarianLanguage.Format("LOCK_PERMANENT") : LibrarianLanguage.Format("LOCK_TURNS", ("Turns", orb.LockedTurns)));
        return LibrarianHoverTips.OrbTip(orb.Kind, text);
    }

    public void Pulse(OrbKind kind)
    {
        if (!_visuals.TryGetValue(kind, out var v)) return;
        _circle?.PulseGold();
        StartFeedback(v, "", new Color("f5d897"));
    }

    internal Vector2? GetOrbAnchor(OrbKind kind)
        => IsVisibleInTree() && _visuals.TryGetValue(kind, out var visual)
            ? visual.Root.GetGlobalTransform() * (visual.Root.Size / 2)
            : null;

    private static void StartFeedback(OrbVisual v, string text, Color color, bool lockNumber = false)
    {
        v.FeedbackAge = 0;
        if (lockNumber) { v.LockAge = 0; v.LockColor = color; }
        else { v.ValueAge = 0; v.ValueColor = color; }
        v.Change.Text = text;
        int size = 18;
        var font = v.Change.GetThemeFont("font");
        while (size > 8 && font.GetStringSize(text, fontSize: size).X > 124) size--;
        v.Change.AddThemeFontSizeOverride("font_size", size);
        v.Change.AddThemeColorOverride("font_color", color);
    }

    private void AdvanceFeedback(OrbVisual v, float delta)
    {
        const float duration = .65f;
        bool reduced = LibrarianPreferences050.Current.ReducedMotion;
        if (v.ValueAge < duration)
        {
            v.ValueAge = Math.Min(duration, v.ValueAge + delta);
            AnimateNumber(v.Caption, v.ValueAge / duration, v.ValueColor, reduced);
        }
        if (v.LockAge < duration)
        {
            v.LockAge = Math.Min(duration, v.LockAge + delta);
            bool negativeLock = v.LockIcon.Visible && LibrarianPreferences050.Current.LockedOrbDisplay == LibrarianLockedOrbDisplayMode.NegativeTurns;
            AnimateNumber(v.LockCaption, v.LockAge / duration, negativeLock ? NegativeLockColor : v.LockColor,
                reduced, negativeLock ? NegativeLockColor : null);
        }
        if (v.FeedbackAge >= duration) return;
        v.FeedbackAge = Math.Min(duration, v.FeedbackAge + delta);
        float t = v.FeedbackAge / duration;
        float feedbackY = v.LockIcon.Visible && LibrarianPreferences050.Current.LockedOrbDisplay == LibrarianLockedOrbDisplayMode.ValueAndTurns ? 96 : 68;
        v.Change.Position = new(-28, feedbackY - (reduced ? 0 : t * 9));
        v.Change.Modulate = new Color(1, 1, 1, 1 - t * t);
        v.Change.Visible = v.Change.Text.Length > 0 && t < 1 && (!_remote || _hovered is { } hovered && _visuals[hovered] == v);
    }

    // Orb values and lock countdowns share exactly the same curve and restoration.
    private static readonly Color RestingNumberColor = new("eedfc5");
    private static void AnimateNumber(Label label, float t, Color color, bool reduced, Color? restingColor = null)
    {
        float pulse = reduced || t >= .5f ? 0 : Mathf.Sin(t * 2 * Mathf.Pi) * .2f;
        label.Scale = Vector2.One * (1 + pulse);
        label.AddThemeColorOverride("font_color", color.Lerp(restingColor ?? RestingNumberColor, t));
    }

    public void ShowTideChange(long amount, bool expired)
    {
        if (_feedback is null || amount <= 0 || !LibrarianPreferences050.Current.TideBlockFeedback) return;
        _feedback.Text = LibrarianLanguage.Format(expired ? "TIDE_EXPIRED" : "TIDE_GAIN", ("Amount", amount));
        _feedback.AddThemeColorOverride("font_color", new Color(expired ? "e4b187" : "82e6f5"));
        _feedbackRemaining = 1.8;
        _feedback.Visible = true;
    }

    public override void _ExitTree()
    {
        foreach (var v in _visuals.Values) { NHoverTipSet.Remove(v.Root); v.LayoutTween?.Kill(); }
        if (GodotObject.IsInstanceValid(_circle)) _circle!.QueueFree();

        _session = null;
    }

    private static Label NewLabel(Vector2 position, Vector2 size, int fontSize)
    {
        var label = new Label { Position = position, Size = size, ClipText = true, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", new Color("eedfc5"));
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 2);
        return label;
    }
    public bool TryGetOrbCenter(OrbKind kind, out Vector2 center)
    {
        center = default;
        if (!IsInsideTree() || !IsVisibleInTree() || !_visuals.TryGetValue(kind, out var visual)) return false;
        center = visual.Root.GetGlobalTransform() * new Vector2(OrbSize / 2, OrbSize / 2);
        return true;
    }
}
