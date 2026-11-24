using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

public static class OrderScore
{
	public static readonly IReadOnlyDictionary<StepId, double> Weights = new ReadOnlyDictionary<StepId, double>(new Dictionary<StepId, double>
	{
		[StepId.Grind] = 15, [StepId.Tamp] = 20, [StepId.Pull] = 25, [StepId.Whisk] = 20, [StepId.Steam] = 20,
		[StepId.Pour] = 20, [StepId.Mix] = 30, [StepId.Bake] = 40, [StepId.Top] = 30,
	});

	/// <summary>0..100, sum(w x score) / sum(w) over the required steps. Throws ArgumentException on an empty
	/// requirement, a missing result, a result for a non-required step, or a duplicate step.</summary>
	public static double Compute(IReadOnlyCollection<StepId> required, IReadOnlyCollection<StepResult> results)
	{
		if (required.Count == 0) throw new ArgumentException("No required steps.", nameof(required));
		var req = new HashSet<StepId>(required);
		var byStep = new Dictionary<StepId, double>();
		foreach (var r in results)
		{
			if (!req.Contains(r.Step)) throw new ArgumentException($"Result for step {r.Step} which is not required.", nameof(results));
			if (!byStep.TryAdd(r.Step, r.Score)) throw new ArgumentException($"Step {r.Step} appears twice.", nameof(results));
		}
		double num = 0, den = 0;
		foreach (var s in req)
		{
			if (!byStep.TryGetValue(s, out var score)) throw new ArgumentException($"Missing result for step {s}.", nameof(results));
			num += Weights[s] * Math.Clamp(score, 0, 100);
			den += Weights[s];
		}
		return num / den;
	}
}
