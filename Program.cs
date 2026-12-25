using Microsoft.Maui.Controls;

ScenarioRunner.UseInlineDispatcher();

return ScenarioRunner.Run(args,
[
	new("bug", ShowsBug: true,
	[
		new("Slider, bound Maximum, one-way Value", "value 40, then 60", () => FollowBoundMaximum(RangeControl.Slider(), BindingMode.OneWay, duration: 100, position: 40, nextPosition: 60)),
		new("Stepper, bound Maximum, one-way Value", "value 200, then 300", () => FollowBoundMaximum(RangeControl.Stepper(), BindingMode.OneWay, duration: 500, position: 200, nextPosition: 300)),
		new("Slider, fixed range, one-way Value, the user drags to 55", "value 80", () => FollowAfterUserInput(RangeControl.Slider(), BindingMode.OneWay, userValue: 55, isUserInput: true)),
		new("Stepper, fixed range, one-way Value, the user taps +", "value 80", () => FollowAfterUserInput(RangeControl.Stepper(), BindingMode.OneWay, userValue: 21, isUserInput: true)),
	]),
	new("control", ShowsBug: false,
	[
		new("Slider, Maximum set before the one-way Value", "value 40, then 60", () => FollowFixedMaximum(RangeControl.Slider(), maximum: 100, position: 40, nextPosition: 60)),
		new("Stepper, Maximum set before the one-way Value", "value 200, then 300", () => FollowFixedMaximum(RangeControl.Stepper(), maximum: 500, position: 200, nextPosition: 300)),
		new("Slider, fixed range, one-way Value, no drag", "value 80", () => FollowAfterUserInput(RangeControl.Slider(), BindingMode.OneWay, userValue: 55, isUserInput: false)),
		new("Stepper, fixed range, one-way Value, no tap", "value 80", () => FollowAfterUserInput(RangeControl.Stepper(), BindingMode.OneWay, userValue: 21, isUserInput: false)),
	]),
	new("workaround", ShowsBug: false,
	[
		new("Slider, bound Maximum first, two-way Value", "value 40, then 60", () => FollowBoundMaximum(RangeControl.Slider(), BindingMode.TwoWay, duration: 100, position: 40, nextPosition: 60)),
		new("Stepper, bound Maximum first, two-way Value", "value 200, then 300", () => FollowBoundMaximum(RangeControl.Stepper(), BindingMode.TwoWay, duration: 500, position: 200, nextPosition: 300)),
		new("Slider, two-way Value, the user drags to 55", "value 80", () => FollowAfterUserInput(RangeControl.Slider(), BindingMode.TwoWay, userValue: 55, isUserInput: true)),
		new("Stepper, two-way Value, the user taps +", "value 80", () => FollowAfterUserInput(RangeControl.Stepper(), BindingMode.TwoWay, userValue: 21, isUserInput: true)),
	]),
	new("fix", ShowsBug: false,
	[
		new("Fixed copy of Slider, bound Maximum, one-way Value", "value 40, then 60", () => FollowBoundMaximum(RangeControl.FixedSlider(), BindingMode.OneWay, duration: 100, position: 40, nextPosition: 60)),
		new("Fixed copy of Stepper, bound Maximum, one-way Value", "value 200, then 300", () => FollowBoundMaximum(RangeControl.FixedStepper(), BindingMode.OneWay, duration: 500, position: 200, nextPosition: 300)),
		new("Fixed copy of Slider, the user drags to 55", "value 80", () => FollowAfterUserInput(RangeControl.FixedSlider(), BindingMode.OneWay, userValue: 55, isUserInput: true)),
		new("Fixed copy of Stepper, the user taps +", "value 80", () => FollowAfterUserInput(RangeControl.FixedStepper(), BindingMode.OneWay, userValue: 21, isUserInput: true)),
		new("Fixed copy of Slider, the range still limits Value and gives it back", "value 50, then 70", () => ShrinkAndGrowRange(RangeControl.FixedSlider())),
		new("Fixed copy of Stepper, the range still limits Value and gives it back", "value 50, then 70", () => ShrinkAndGrowRange(RangeControl.FixedStepper())),
	]),
]);

// Maximum="{Binding Duration}" Value="{Binding Position}", a media player's progress bar
static string FollowBoundMaximum(RangeControl range, BindingMode mode, double duration, double position, double nextPosition)
{
	var player = new Player { Duration = duration, Position = position };
	range.Control.SetBinding(range.MaximumProperty, new Binding(nameof(Player.Duration)));
	range.Control.SetBinding(range.ValueProperty, new Binding(nameof(Player.Position), mode));
	range.Control.BindingContext = player;
	var firstValue = range.GetValue();
	player.Position = nextPosition;
	return FormattableString.Invariant($"value {firstValue}, then {range.GetValue()}");
}

static string FollowFixedMaximum(RangeControl range, double maximum, double position, double nextPosition)
{
	var player = new Player { Position = position };
	range.Control.SetValue(range.MaximumProperty, maximum);
	range.Control.SetBinding(range.ValueProperty, new Binding(nameof(Player.Position), BindingMode.OneWay));
	range.Control.BindingContext = player;
	var firstValue = range.GetValue();
	player.Position = nextPosition;
	return FormattableString.Invariant($"value {firstValue}, then {range.GetValue()}");
}

static string FollowAfterUserInput(RangeControl range, BindingMode mode, double userValue, bool isUserInput)
{
	var player = new Player { Position = 20 };
	range.Control.SetValue(range.MaximumProperty, 100d);
	range.Control.SetBinding(range.ValueProperty, new Binding(nameof(Player.Position), mode));
	range.Control.BindingContext = player;
	if (isUserInput)
		range.SetValueAsHandler(userValue);

	player.Position = 80;
	return FormattableString.Invariant($"value {range.GetValue()}");
}

static string ShrinkAndGrowRange(RangeControl range)
{
	var player = new Player { Duration = 100, Position = 70 };
	range.Control.SetBinding(range.MaximumProperty, new Binding(nameof(Player.Duration)));
	range.Control.SetBinding(range.ValueProperty, new Binding(nameof(Player.Position), BindingMode.OneWay));
	range.Control.BindingContext = player;
	player.Duration = 50;
	var limitedValue = range.GetValue();
	player.Duration = 200;
	return FormattableString.Invariant($"value {limitedValue}, then {range.GetValue()}");
}

sealed class Player : ViewModel
{
	double duration = 1, position;

	public double Duration { get => duration; set => Set(ref duration, value); }
	public double Position { get => position; set => Set(ref position, value); }
}
