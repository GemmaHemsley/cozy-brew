/// <summary>The result of a finished station order: score 0..100, stars, and the 0..1 accuracy for the tip formula.</summary>
public readonly record struct OrderOutcome(double Score, Stars Stars, double Accuracy);
