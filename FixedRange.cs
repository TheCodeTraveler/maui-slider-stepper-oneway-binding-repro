using System.Reflection;
using Microsoft.Maui.Controls;

// A copy of the Value and Maximum logic of Slider and Stepper at .NET MAUI 11.0.20, with the proposed fix.
// The fix is in RecoerceValue and SetValueFromHandler. Reflection reaches the internal priority of a bindable value.
sealed class FixedRange : View
{
	const BindingFlags anyMember = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	static readonly Type specificityType = typeof(BindableObject).Assembly.GetType("Microsoft.Maui.Controls.SetterSpecificity", throwOnError: true)!;
	static readonly object fromHandler = specificityType.GetField("FromHandler", anyMember)!.GetValue(null)!;
	static readonly object defaultValue = specificityType.GetField("DefaultValue", anyMember)!.GetValue(null)!;
	static readonly MethodInfo setValueWithSpecificity = typeof(BindableObject).GetMethod("SetValue", anyMember, [typeof(BindableProperty), typeof(object), specificityType])!;
	static readonly MethodInfo getContext = typeof(BindableObject).GetMethod("GetContext", anyMember, [typeof(BindableProperty)])!;

	// Slider and Stepper have different default maximums
	static readonly BindableProperty sliderMaximumProperty = CreateMaximumProperty(1);
	static readonly BindableProperty stepperMaximumProperty = CreateMaximumProperty(100);

	public static readonly BindableProperty ValueProperty = BindableProperty.Create("Value", typeof(double), typeof(FixedRange), 0d, BindingMode.TwoWay,
		coerceValue: (bindable, value) =>
		{
			var range = (FixedRange)bindable;
			var original = (double)value;
			if (!range.isRecoercing)
			{
				range.requestedValue = original;
				range.hasRequestedValue = true;
			}

			return Math.Clamp(original, 0, range.Maximum);
		});

	readonly BindableProperty maximumProperty;
	double requestedValue;
	bool hasRequestedValue, isRecoercing;

	public FixedRange(double defaultMaximum) => maximumProperty = defaultMaximum is 1 ? sliderMaximumProperty : stepperMaximumProperty;

	public BindableProperty MaximumProperty => maximumProperty;

	double Maximum => (double)GetValue(maximumProperty);
	double Value => (double)GetValue(ValueProperty);

	// The proposed IRange.Value setter
	public void SetValueFromHandler(double value) => SetValueWithSpecificity(value, fromHandler);

	static BindableProperty CreateMaximumProperty(double defaultMaximum) => BindableProperty.Create("Maximum", typeof(double), typeof(FixedRange), defaultMaximum,
		propertyChanged: (bindable, _, _) => ((FixedRange)bindable).RecoerceValue());

	void RecoerceValue()
	{
		// Keep the priority the current value has, so a range change never outranks a binding or a style
		var specificity = GetValueSpecificity();
		if (specificity.Equals(defaultValue))
			specificity = fromHandler;

		isRecoercing = true;
		try
		{
			SetValueWithSpecificity(hasRequestedValue ? requestedValue : Math.Clamp(Value, 0, Maximum), specificity);
		}
		finally
		{
			isRecoercing = false;
		}
	}

	object GetValueSpecificity()
	{
		if (getContext.Invoke(this, [ValueProperty]) is not object context)
			return defaultValue;

		var values = context.GetType().GetField("Values", anyMember)!.GetValue(context)!;
		return values.GetType().GetMethod("GetSpecificity", anyMember, [])!.Invoke(values, null)!;
	}

	void SetValueWithSpecificity(double value, object specificity) => setValueWithSpecificity.Invoke(this, [ValueProperty, value, specificity]);
}
