using Microsoft.Maui;
using Microsoft.Maui.Controls;

// SetValueAsHandler writes Value the way a platform handler does when the user drags the thumb or taps + or -
record RangeControl(BindableObject Control, BindableProperty MaximumProperty, BindableProperty ValueProperty, Action<double> SetValueAsHandler)
{
	public double GetValue() => (double)Control.GetValue(ValueProperty);

	public static RangeControl Slider()
	{
		var slider = new Slider();
		return new(slider, Microsoft.Maui.Controls.Slider.MaximumProperty, Microsoft.Maui.Controls.Slider.ValueProperty, value => ((ISlider)slider).Value = value);
	}

	public static RangeControl Stepper()
	{
		var stepper = new Stepper();
		return new(stepper, Microsoft.Maui.Controls.Stepper.MaximumProperty, Microsoft.Maui.Controls.Stepper.ValueProperty, value => ((IStepper)stepper).Value = value);
	}

	public static RangeControl FixedSlider() => Create(new FixedRange(defaultMaximum: 1));

	public static RangeControl FixedStepper() => Create(new FixedRange(defaultMaximum: 100));

	static RangeControl Create(FixedRange range) => new(range, range.MaximumProperty, FixedRange.ValueProperty, range.SetValueFromHandler);
}
