using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;

ScenarioRunner.UseInlineDispatcher();

var mediaPlayer = new MediaPlayer(Duration: 100, Position: 40, NextPosition: 60);
var longMediaPlayer = new MediaPlayer(Duration: 500, Position: 200, NextPosition: 300);

return ScenarioRunner.Run(args,
[
	new("bug", ShowsBug: true,
	[
		new("Slider, Maximum is bound before the one-way Value", "value 40, then 60", () => Follow("""<Slider Maximum="{Binding Duration}" Value="{Binding Position, Mode=OneWay}" />""", mediaPlayer), "value 0, then 0"),
		new("Slider, Maximum is bound after the one-way Value", "value 40, then 60", () => Follow("""<Slider Value="{Binding Position, Mode=OneWay}" Maximum="{Binding Duration}" />""", mediaPlayer), "value 40, then 40"),
		new("Slider, Minimum is bound", "value 40, then 60", () => Follow("""<Slider Maximum="100" Minimum="{Binding Start}" Value="{Binding Position, Mode=OneWay}" />""", mediaPlayer), "value 40, then 40"),
		new("Stepper, Maximum is bound", "value 200, then 300", () => Follow("""<Stepper Maximum="{Binding Duration}" Value="{Binding Position, Mode=OneWay}" />""", longMediaPlayer), "value 0, then 0"),
		new("Slider, fixed range, the user drags to 55", "value 40, 55, then 60", () => FollowAfterUserInput("""<Slider Maximum="100" Value="{Binding Position, Mode=OneWay}" />""", mediaPlayer, userValue: 55), "value 40, 55, then 55"),
		new("Stepper, fixed range, the user taps +", "value 200, 201, then 300", () => FollowAfterUserInput("""<Stepper Maximum="500" Value="{Binding Position, Mode=OneWay}" />""", longMediaPlayer, userValue: 201), "value 200, 201, then 201"),
	]),
	new("control", ShowsBug: false,
	[
		new("Slider, fixed range, no user input", "value 40, then 60", () => Follow("""<Slider Maximum="100" Value="{Binding Position, Mode=OneWay}" />""", mediaPlayer)),
		new("Stepper, fixed range, no user input", "value 200, then 300", () => Follow("""<Stepper Maximum="500" Value="{Binding Position, Mode=OneWay}" />""", longMediaPlayer)),
		new("Switch, one-way IsToggled, the user turns it on", "off, on, then off", FollowAfterUserToggles),
	]),
	new("workaround", ShowsBug: false,
	[
		new("Slider, Maximum is bound before a two-way Value", "value 40, then 60", () => Follow("""<Slider Maximum="{Binding Duration}" Value="{Binding Position}" />""", mediaPlayer)),
		new("Stepper, Maximum is bound before a two-way Value", "value 200, then 300", () => Follow("""<Stepper Maximum="{Binding Duration}" Value="{Binding Position}" />""", longMediaPlayer)),
		new("Slider, two-way Value, the user drags to 55", "value 40, 55, then 60", () => FollowAfterUserInput("""<Slider Maximum="100" Value="{Binding Position}" />""", mediaPlayer, userValue: 55)),
		new("Stepper, two-way Value, the user taps +", "value 200, 201, then 300", () => FollowAfterUserInput("""<Stepper Maximum="500" Value="{Binding Position}" />""", longMediaPlayer, userValue: 201)),
	]),
]);

static string Follow(string markup, MediaPlayer player)
{
	var viewModel = new PlayerViewModel { Duration = player.Duration, Position = player.Position };
	var range = (IRange)LoadPage(markup, viewModel).Content;
	var firstValue = range.Value;
	viewModel.Position = player.NextPosition;
	return FormattableString.Invariant($"value {firstValue}, then {range.Value}");
}

static string FollowAfterUserInput(string markup, MediaPlayer player, double userValue)
{
	var viewModel = new PlayerViewModel { Position = player.Position };
	var range = (IRange)LoadPage(markup, viewModel).Content;
	var firstValue = range.Value;

	// What the platform handlers do when the user moves the thumb or taps a button
	range.Value = userValue;
	var valueAfterInput = range.Value;

	viewModel.Position = player.NextPosition;
	return FormattableString.Invariant($"value {firstValue}, {valueAfterInput}, then {range.Value}");
}

static string FollowAfterUserToggles()
{
	var viewModel = new PlayerViewModel();
	var toggle = (ISwitch)LoadPage("""<Switch IsToggled="{Binding IsPlaying, Mode=OneWay}" />""", viewModel).Content;
	var firstState = Describe(toggle.IsOn);

	// What the platform handlers do when the user turns the switch on
	toggle.IsOn = true;
	var stateAfterInput = Describe(toggle.IsOn);

	viewModel.IsPlaying = true;
	viewModel.IsPlaying = false;
	return $"{firstState}, {stateAfterInput}, then {Describe(toggle.IsOn)}";

	static string Describe(bool isOn) => isOn ? "on" : "off";
}

// As in a page's constructor: InitializeComponent(), then BindingContext
static ContentPage LoadPage(string markup, PlayerViewModel viewModel)
{
	var page = new ContentPage().LoadFromXaml($"""
		<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
			{markup}
		</ContentPage>
		""");
	page.BindingContext = viewModel;
	return page;
}

sealed record MediaPlayer(double Duration, double Position, double NextPosition);

sealed class PlayerViewModel : ViewModel
{
	double duration = 1, position;
	bool isPlaying;

	public double Start => 10;
	public double Duration { get => duration; set => Set(ref duration, value); }
	public double Position { get => position; set => Set(ref position, value); }
	public bool IsPlaying { get => isPlaying; set => Set(ref isPlaying, value); }
}
