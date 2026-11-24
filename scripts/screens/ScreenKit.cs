using System;
using Godot;

/// <summary>Small helpers shared by the stub screens (they build their UI in code on top of a bare scene root).</summary>
public static class ScreenKit
{
	/// <summary>A full-screen Control with a flat background colour; children added to it are laid out by anchors.</summary>
	public static void InitRoot(Control root, Color background)
	{
		// Anchors pin a Control's edges to fractions of its parent; FullRect = stretch to fill it.
		root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		var bg = new ColorRect { Name = "Background", Color = background, MouseFilter = Control.MouseFilterEnum.Ignore };
		bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		root.AddChild(bg);
	}

	/// <summary>Centred Cream panel containing a vertical stack; returns the stack to add children to.</summary>
	public static VBoxContainer CenteredPanel(Control root, int separation = 6)
	{
		var center = new CenterContainer { Name = "Center" };
		center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		root.AddChild(center);

		var panel = new PanelContainer { Name = "Panel" };
		center.AddChild(panel);

		var stack = new VBoxContainer { Name = "Stack" };
		stack.AddThemeConstantOverride("separation", separation);
		panel.AddChild(stack);
		return stack;
	}

	public static Label AddLabel(Control parent, string text, string variation = null, string name = null)
	{
		var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
		if (name != null) label.Name = name;
		if (variation != null) label.ThemeTypeVariation = variation;
		parent.AddChild(label);
		return label;
	}

	public static Button AddButton(Control parent, string text, Action onPressed, int width = 88)
	{
		var button = new Button { Text = text, CustomMinimumSize = new Vector2(width, 14), Name = text.Replace(" ", "") + "Button" };
		button.Pressed += () =>
		{
			// The fade only blocks the mouse; keyboard presses must be rejected here (no sound, no action).
			if (SceneRouter.Instance?.IsTransitioning == true)
				return;
			AudioHooks.Instance?.PlaySfx(SfxId.Confirm);
			onPressed();
		};
		button.MouseEntered += () => AudioHooks.Instance?.PlaySfx(SfxId.Click);
		parent.AddChild(button);
		return button;
	}

	/// <summary>
	/// Handles the project's 'confirm' action (Z) for the focused button. Enter already works through Godot's built-in
	/// ui_accept; Z is only mapped to 'confirm', so screens forward it from _UnhandledInput.
	/// </summary>
	public static void HandleConfirm(Control screen, InputEvent @event)
	{
		if (!@event.IsActionPressed("confirm") || @event.IsEcho() || SceneRouter.Instance?.IsTransitioning == true)
			return;
		if (screen.GetViewport().GuiGetFocusOwner() is BaseButton { Disabled: false } button)
		{
			button.EmitSignal(BaseButton.SignalName.Pressed);
			screen.GetViewport().SetInputAsHandled();
		}
	}

	/// <summary>
	/// Gives one PanelContainer smaller inner margins than the theme default (6/5) so compact strips fit at 12 px text.
	/// Godot: GetThemeStylebox looks the style up through the theme; a StyleBox is a shared Resource, so Duplicate it
	/// before changing it, then attach it with AddThemeStyleboxOverride (affects only this node). Call once the node is in the tree.
	/// </summary>
	public static void TightenPanel(PanelContainer panel, int horizontal, int vertical)
	{
		if (panel.GetThemeStylebox("panel").Duplicate() is not StyleBox box) return;
		box.SetContentMargin(Side.Left, horizontal);
		box.SetContentMargin(Side.Right, horizontal);
		box.SetContentMargin(Side.Top, vertical);
		box.SetContentMargin(Side.Bottom, vertical);
		panel.AddThemeStyleboxOverride("panel", box);
	}

	public static void GoTo(Screen screen) => SceneRouter.Instance?.GoTo(screen);
}
