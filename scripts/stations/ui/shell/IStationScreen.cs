using System.Collections.Generic;

/// <summary>A station's score for one step (Step = the StepId name). WP-M/N convert StepResult to this; WP-O converts back.</summary>
public readonly record struct StationStepScore(string Step, double Score);

/// <summary>
/// What a station screen (Espresso, Milk, Mix, Oven, Top) implements so the <see cref="StationShell"/> can host it.
/// A screen is a Control added to the shell's screen slot; it stays alive while another tab is active.
/// </summary>
public interface IStationScreen
{
	/// <summary>Once, after the screen is a child of the shell's screen slot.</summary>
	void Bind(StationShell shell);
	/// <summary>This tab became active.</summary>
	void Enter();
	/// <summary>This tab was left; the screen stays alive and Tick keeps being called.</summary>
	void Exit();
	/// <summary>Called for every screen every frame, active or not (the shell forwards _Process).</summary>
	void Tick(double dt);
	/// <summary>This screen's steps for the current order are done.</summary>
	event System.Action<IReadOnlyList<StationStepScore>> Finished;
}
