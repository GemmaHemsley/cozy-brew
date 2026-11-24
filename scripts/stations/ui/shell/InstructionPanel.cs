using System.Collections.Generic;
using Godot;

/// <summary>
/// Bottom instruction strip of the station shell: the step name (Cherry), one sentence of how to play it,
/// and key chips on the right showing the controls (for example "Space", "Arrows").
/// </summary>
public partial class InstructionPanel : PanelContainer
{
	private readonly Label _name = new() { ThemeTypeVariation = CafeTheme.HeadingLabel, ClipText = true, MouseFilter = MouseFilterEnum.Ignore };
	private readonly Label _sentence = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
	private readonly HBoxContainer _chips = new() { SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

	public string StepName => _name.Text;
	public string Sentence => _sentence.Text;
	public int ChipCount => _chips.GetChildCount();
	/// <summary>True while in the one-row layout (name, one-line sentence, chips). Used on the Mix tab so the stir meter stays visible.</summary>
	public bool Compact { get; private set; }

	private readonly VBoxContainer _stack = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly HBoxContainer _header = new() { MouseFilter = MouseFilterEnum.Ignore };

	public InstructionPanel()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = true; // a long sentence is cut off rather than growing the panel
		// Header row: step name on the left, key chips on the right; the sentence gets the full width below.
		_stack.AddThemeConstantOverride("separation", -3);
		AddChild(_stack);
		_name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_header.AddChild(_name);
		_chips.AddThemeConstantOverride("separation", 2);
		_header.AddChild(_chips);
		_stack.AddChild(_header);
		_sentence.AddThemeConstantOverride("line_spacing", -3); // 12 px Pixelify has tall lines; two fit in the strip
		_stack.AddChild(_sentence);
	}

	/// <summary>
	/// Compact = one row: step name, then the sentence on one line (about 40 characters fit, longer is clipped), chips on the right.
	/// Normal = name and chips on the first row, a two-line sentence below.
	/// </summary>
	public void SetCompact(bool compact)
	{
		if (compact == Compact) return;
		Compact = compact;
		_sentence.GetParent()?.RemoveChild(_sentence);
		if (compact)
		{
			_sentence.AutowrapMode = TextServer.AutowrapMode.Off;
			_sentence.ClipText = true;
			_name.ClipText = false; // a clipping label has no minimum width and would collapse next to the expanding sentence
			_name.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
			_sentence.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			_header.AddChild(_sentence);
			_header.MoveChild(_sentence, 1);
			_header.AddThemeConstantOverride("separation", 6);
		}
		else
		{
			_sentence.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			_sentence.ClipText = false;
			_name.ClipText = true;
			_name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			_sentence.SizeFlagsHorizontal = SizeFlags.Fill;
			_stack.AddChild(_sentence);
			_header.RemoveThemeConstantOverride("separation");
		}
	}

	public override void _Ready() => ScreenKit.TightenPanel(this, 5, 1);

	public void Set(string stepName, string sentence, IReadOnlyList<string> keyChips)
	{
		_name.Text = stepName ?? "";
		_sentence.Text = sentence ?? "";
		foreach (var child in _chips.GetChildren())
		{
			_chips.RemoveChild(child);
			child.Free(); // immediate: our own just-removed children
		}
		if (keyChips == null) return;
		foreach (var text in keyChips)
			_chips.AddChild(new KeyChip { Text = text });
	}
}
