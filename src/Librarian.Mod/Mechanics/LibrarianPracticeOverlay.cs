using Godot;
using Librarian.Core;
using Librarian.LibrarianCode;
using Librarian.LibrarianCode.Powers.Implemented;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Localization;

namespace Librarian.Mechanics;

/// <summary>One non-modal FTUE cue over the live practice fight.</summary>
public partial class LibrarianPracticeOverlay : Control
{
    internal LibrarianPracticeSession Session { get; set; } = null!;
    internal NPopupYesNoButton ExitButton { get; private set; } = null!;
    internal MegaRichTextLabel Instruction { get; private set; } = null!;
    internal MegaRichTextLabel Result { get; private set; } = null!;
    internal TextureRect Pointer { get; private set; } = null!;
    private TextureRect _panel = null!;
    private int _step = -1;
    private string _language = "";
    private NCard? _guidedCard;
    private NCardHolder? _guidedHolder;
    private CardModel? _guidedModel;
    private NCardHighlight? _guidedHighlight;
    private Color _previousGlowColor;
    private ShaderMaterial? _glowMaterial;
    private float _previousGlowWidth;
    internal NCard? GuidedCardNode => _guidedCard;
    internal NCardHighlight? GuidedNativeHighlight => _guidedHighlight;
    internal bool NativeGoldGuidanceActive => _guidedHighlight is not null
        && GodotObject.IsInstanceValid(_guidedHighlight) && _guidedHighlight.Modulate == NCardHighlight.gold;
    internal float NativeGoldGuidanceWidth => _guidedHighlight is not null
        && GodotObject.IsInstanceValid(_guidedHighlight) && _guidedHighlight.Material is ShaderMaterial shader
        ? shader.GetShaderParameter("width").AsSingle() : 0;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        // Borrow only the visual controls from the game's card-play FTUE. Its
        // controller and modal input capture must never enter the scene tree.
        var template = GD.Load<PackedScene>("res://scenes/ftue/can_play_cards_ftue.tscn").Instantiate();
        _panel = template.GetNode<TextureRect>("FtuePopup");
        var original = _panel.GetNode<MegaRichTextLabel>("DescriptionContainer/Description");
        Instruction = (MegaRichTextLabel)original.Duplicate();
        Result = (MegaRichTextLabel)original.Duplicate();
        template.RemoveChild(_panel);
        foreach (var child in _panel.GetChildren()) child.Free();
        Pointer = template.GetNode<TextureRect>("Arrow");
        template.RemoveChild(Pointer);
        template.Free();
        AddChild(_panel);
        _panel.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        _panel.MouseFilter = MouseFilterEnum.Ignore;
        _panel.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        _panel.StretchMode = TextureRect.StretchModeEnum.Scale;
        _panel.Size = new(650, 262);
        SetupLabel(Instruction, new(85, 30), new(520, 62), 27);
        Instruction.AddThemeColorOverride("default_color", new Color("f2cc68"));
        SetupLabel(Result, new(50, 91), new(552, 101), 25);
        ExitButton = LeaveButton(_panel,
            () => TaskHelper.RunSafely(Session.ExitAsync(Session.CanFinish)));
        AddChild(Pointer);
        Pointer.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        Pointer.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        Pointer.MouseFilter = MouseFilterEnum.Ignore;
    }

    private void SetupLabel(MegaRichTextLabel label, Vector2 position, Vector2 size, int fontSize)
    {
        _panel.AddChild(label);
        label.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        label.Position = position;
        label.Size = size;
        label.MouseFilter = MouseFilterEnum.Ignore;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.IsHorizontallyBound = label.IsVerticallyBound = true;
        label.MaxFontSize = fontSize;
        label.MinFontSize = 20;
        label.VerticalAlignment = VerticalAlignment.Center;
    }

    public override void _Process(double delta)
    {
        Visible = Session.AwaitingAction && !Session.GuidanceActionPending && Session.GuidanceLayerVisible()
            && NModalContainer.Instance?.OpenModal is null && NCombatRoom.Instance?.IsVisibleInTree() == true
            && !MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsPaused;
        UpdateNativeCardGuidance();
        if (!Visible) return;
        float scale = Math.Min(Size.X / 1920, Size.Y / 1080);
        _panel.Scale = Vector2.One * scale;
        _panel.Position = new((Size.X - _panel.Size.X * scale) / 2, 86 * scale);
        if (_step != Session.Step || _language != LibrarianLanguage.Selected)
        {
            _step = Session.Step;
            _language = LibrarianLanguage.Selected;
            Instruction.SetTextAutoSize(LibrarianOnboarding.Text("practice_task" + _step));
            var orbs = LibrarianRuntime.Get(Session.Player).Orbs;
            var line = new LocString("main_menu_ui", "LIBRARIAN_TUTORIAL.coach" + _step);
            line.Add("FirstTide", Session.FirstTideValue);
            line.Add("Waves", LibrarianRuntime.Get(Session.Player).Waves.Amount);
            line.Add("PreviousWaves", Session.WavesBeforePass);
            line.Add("Gain", Session.CurrentCard is Librarian.LibrarianCode.Cards.Trickle trickle ? trickle.DynamicVars["Water"].BaseValue : 0);
            line.Add("Fire", orbs.Value(OrbKind.Fire));
            line.Add("FireHalf", orbs.Value(OrbKind.Fire) / 2);
            line.Add("Tide", orbs.Value(OrbKind.Tide));
            line.Add("TideHalf", orbs.Value(OrbKind.Tide) / 2);
            Result.SetTextAutoSize(line.GetFormattedText());
            ExitButton.SetText(LibrarianOnboarding.Text(Session.CanFinish ? "practice_finish" : "practice_exit"));
            if (_step == 12) ExitButton.GrabFocus();
        }
        TrackTarget(scale);
    }

    private NPower? _waveIcon;

    private void TrackTarget(float scale)
    {
        Control? target;
        if (_step is 3 or 4 or 12)
        {
            if (!GodotObject.IsInstanceValid(_waveIcon) || !_waveIcon!.IsInsideTree())
                _waveIcon = NCombatRoom.Instance?.GetCreatureNode(Session.Player.Creature)?.FindChildren("*", "", true, false)
                    .OfType<NPower>().FirstOrDefault(power => power.Model is TidalBlockStatusPower);
            target = _waveIcon?.GetNodeOrNull<Control>("Icon") ?? (Control?)_waveIcon;
        }
        else if (Session.AllowEndTurn)
            target = NCombatRoom.Instance?.Ui.GetNodeOrNull<NEndTurnButton>("EndTurnButton");
        else if (_step is 0 or 5 or 8)
            target = (_guidedHolder as NHandCardHolder)?.Hitbox;
        else
        {
            OrbKind focus = _step == 10 ? OrbKind.Growth : OrbKind.Tide;
            target = LibrarianOrbPanel.GetDisplay(LibrarianRuntime.Get(Session.Player))?.GetNodeOrNull<Control>(focus.ToString());
        }
        Pointer.Visible = target?.IsVisibleInTree() == true && NPlayerHand.Instance?.InCardPlay != true;
        if (!Pointer.Visible || target is null) return;
        var transform = GetGlobalTransformWithCanvas().AffineInverse() * target.GetGlobalTransformWithCanvas();
        Vector2 tip = _step is 3 or 4 or 12
            ? transform * new Vector2(target.Size.X, target.Size.Y / 2)
            : transform * new Vector2(target.Size.X / 2, 0);
        Pointer.Size = new Vector2(83, 69) * scale;
        Pointer.FlipH = tip.X + Pointer.Size.X > Size.X;
        Pointer.Position = tip - new Vector2(Pointer.FlipH ? Pointer.Size.X : 0, Pointer.Size.Y - 2 * scale);
    }

    private static NPopupYesNoButton LeaveButton(Node parent, Action action)
    {
        var button = GD.Load<PackedScene>("res://scenes/ui/abandon_run_no_button.tscn").Instantiate<NPopupYesNoButton>();
        button.Name = "LeavePractice";
        foreach (string path in new[] { "%Image", "%Outline" })
            if (button.GetNodeOrNull<CanvasItem>(path)?.Material is { } material)
                button.GetNode<CanvasItem>(path).Material = (Material)material.Duplicate();
        parent.AddChild(button);
        button.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        button.Position = new(365, 197);
        button.Size = new(230, 64);
        button.IsYes = false;
        button.Enable();
        Unbind(button);
        button.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => action()));
        return button;
    }

    private static void Unbind(NPopupYesNoButton button)
    {
        button.DisconnectHotkeys(); button.FocusMode = FocusModeEnum.All;
        foreach (string path in new[] { "%ControllerIcon", "%HotkeyIcon" })
            if (button.GetNodeOrNull<CanvasItem>(path) is { } icon) { icon.Modulate = new Color(1, 1, 1, 0); icon.Hide(); }
    }

    private void UpdateNativeCardGuidance()
    {
        // This control exists only under the isolated practice session. Never change
        // hand preferences, card rules, or highlights in an ordinary run.
        var model = Visible && !Session.GuidanceActionPending
            && ReferenceEquals(LibrarianPracticeSession.Instance, Session) ? Session.CurrentCard : null;
        var holder = model?.Pile?.Type == PileType.Hand ? NPlayerHand.Instance?.GetCardHolder(model) : null;
        var card = holder?.CardNode;
        if (card is not null && (!GodotObject.IsInstanceValid(card) || !card.IsNodeReady())) card = null;
        if (!ReferenceEquals(card, _guidedCard) || !ReferenceEquals(model, _guidedModel))
        {
            RestoreNativeCardGuidance();
            if (card?.CardHighlight is not { } highlight || !GodotObject.IsInstanceValid(highlight)) return;
            _guidedCard = card;
            _guidedHolder = holder;
            _guidedModel = model;
            _guidedHighlight = highlight;
            _previousGlowColor = highlight.Modulate;
            _glowMaterial = highlight.Material as ShaderMaterial;
            _previousGlowWidth = _glowMaterial?.GetShaderParameter("width").AsSingle() ?? 0;
            // The same control, shader animation, and gold color used by the game's
            // NHandCardHolder.UpdateCard; the border follows the card while dragging.
            highlight.Modulate = NCardHighlight.gold;
            highlight.AnimShow();
        }
        if (_guidedHighlight is not null && GodotObject.IsInstanceValid(_guidedHighlight))
            _guidedHighlight.Modulate = NCardHighlight.gold;
    }
    internal void RestoreNativeCardGuidance()
    {
        var card = _guidedCard;
        var holder = _guidedHolder;
        var model = _guidedModel;
        var highlight = _guidedHighlight;
        var material = _glowMaterial;
        _guidedCard = null;
        _guidedHolder = null;
        _guidedModel = null;
        _guidedHighlight = null;
        _glowMaterial = null;
        // NCard is pooled. A recycled node belongs to its new model and must not be
        // touched by a delayed release from this lesson.
        if (card is null || highlight is null || !GodotObject.IsInstanceValid(card)
            || !GodotObject.IsInstanceValid(highlight) || !ReferenceEquals(card.Model, model)) return;
        highlight.AnimHideInstantly();
        highlight.Modulate = _previousGlowColor;
        if (model?.Pile?.Type != PileType.Hand) return;
        if (material is not null && GodotObject.IsInstanceValid(material)
            && ReferenceEquals(highlight.Material, material))
            material.SetShaderParameter("width", _previousGlowWidth);
        if (holder is NHandCardHolder handHolder && GodotObject.IsInstanceValid(handHolder)
            && handHolder.IsInsideTree() && ReferenceEquals(handHolder.CardNode, card))
            handHolder.UpdateCard();
    }
    public override void _ExitTree() => RestoreNativeCardGuidance();
}
