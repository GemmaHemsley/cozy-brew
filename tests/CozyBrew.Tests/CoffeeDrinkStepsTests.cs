using System.Linq;
using Xunit;

public class CoffeeDrinkStepsTests
{
	[Fact] public void Espresso_and_iced_coffee_have_no_milk_steps()
	{
		foreach (var d in new[] { ItemId.Espresso, ItemId.IcedCoffee })
		{
			Assert.Equal(new[] { StepId.Grind, StepId.Tamp, StepId.Pull }, DrinkSteps.For(d));
			Assert.DoesNotContain(StepId.Steam, DrinkSteps.For(d));
			Assert.DoesNotContain(StepId.Pour, DrinkSteps.For(d));
		}
	}
	[Fact] public void Latte_matcha_cocoa_match_game_rules()
	{
		Assert.Equal(new[] { StepId.Grind, StepId.Tamp, StepId.Pull, StepId.Steam, StepId.Pour }, DrinkSteps.For(ItemId.Latte));
		Assert.Equal(new[] { StepId.Whisk, StepId.Steam, StepId.Pour }, DrinkSteps.For(ItemId.Matcha));
		Assert.Equal(new[] { StepId.Steam, StepId.Pour }, DrinkSteps.For(ItemId.Cocoa));
	}
	[Fact] public void Every_drink_uses_steps_and_pastries_do_not()
	{
		foreach (var m in Menu.All)
		{
			if (m.Kind == ItemKind.Drink) Assert.True(DrinkSteps.UsesSteps(m.Id), m.Id.ToString());
			else { Assert.False(DrinkSteps.UsesSteps(m.Id)); Assert.Empty(DrinkSteps.For(m.Id)); }
		}
	}
}
