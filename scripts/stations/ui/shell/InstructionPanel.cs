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

	public InstructionPanel()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = true; // a long sentence is cut off rather than growing the panel
		// Header row: step name on the left, key chips on the right; the sentence gets the full width below.
		var text = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		text.AddThemeConstantOverride("separation", -3);
		AddChild(text);
		var header = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		_name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		header.AddChild(_name);
		_chips.AddThemeConstantOverride("separation", 2);
		header.AddChild(_chips);
		text.AddChild(header);
		_sentence.AddThemeConstantOverride("line_spacing", -3); // 12 px Pixelify has tall lines; two fit in the strip
		text.AddChild(_sentence);
	}

	public override void _Ready() => ScreenKit.TightenPanel(this, 5, 1);

	public void Set(string stepName, string sentence, IReadOnlyList<string> keyChips)
	{
		_name.Text = stepName ?? "";
		_sentence.Text = sentence ?? "";
		foreach (var child in _chips.GetChildren())
		{
			_chips.RemoveChild(child);
			child.QueueFree();
		}
		if (keyChips == null) return;
		foreach (var text in keyChips)
			_chips.AddChild(new KeyChip { Text = text });
	}
}
