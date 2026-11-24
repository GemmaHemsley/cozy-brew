using System.Collections.Generic;
using Godot;

/// <summary>A do-nothing station screen that records every call, so the smoke suite can check ordering.</summary>
public partial class DummyStationScreen : Control, IStationScreen
{
	public List<string> Log { get; }
	public string Id { get; }
	public int Ticks;
	public int BindCount;
	public bool Bound => BindCount > 0;

	public DummyStationScreen() { Log = new(); Id = "?"; }
	public DummyStationScreen(string id, List<string> sharedLog) { Id = id; Log = sharedLog; }

	public event System.Action<IReadOnlyList<StationStepScore>> Finished;
	public void Bind(StationShell shell) { BindCount++; Log.Add("Bind:" + Id); }
	public void Enter() => Log.Add("Enter:" + Id);
	public void Exit() => Log.Add("Exit:" + Id);
	public void Tick(double dt) => Ticks++;
	public void RaiseFinished() => Finished?.Invoke(new[] { new StationStepScore("Tamp", 80) });
}
