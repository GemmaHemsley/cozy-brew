public static class StarRating
{
	public const double ThreeStarMin = 90, TwoStarMin = 70, OneStarMin = 40;

	public static Stars FromScore(double score) =>
		score >= ThreeStarMin ? Stars.Three :
		score >= TwoStarMin ? Stars.Two :
		score >= OneStarMin ? Stars.One : Stars.None;
}
