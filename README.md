# maui-slider-stepper-oneway-binding-repro

In .NET MAUI, a `Slider` or `Stepper` stops following a `OneWay` binding of `Value` for good once `Minimum` or `Maximum` changes, also through their own binding, or once the user moves the control.

Issue: https://github.com/dotnet/maui/issues/42442

## Run it

```shell
dotnet run -c Release
```

It is a console app. It needs the .NET SDK 11.0.100 or a later 11.0 SDK (`global.json`), but no workload, device or emulator.

Run one scenario with `dotnet run -c Release -- bug`. The scenarios are `bug`, `control` and `workaround`. `bug` exits with 0 only when every result is exactly the wrong one in the table. The other scenarios exit with 0 only when every result is right. With no argument, all of them run.

## Expected and actual

| Scenario | Case | Expected | Actual on 10.0.130 and 11.0.20 |
|---|---|---|---|
| `bug` | Slider, Maximum is bound before the one-way Value | value 40, then 60 | **value 0, then 0** |
| `bug` | Slider, Maximum is bound after the one-way Value | value 40, then 60 | **value 40, then 40** |
| `bug` | Slider, Minimum is bound | value 40, then 60 | **value 40, then 40** |
| `bug` | Stepper, Maximum is bound | value 200, then 300 | **value 0, then 0** |
| `bug` | Slider, fixed range, the user drags to 55 | value 40, 55, then 60 | **value 40, 55, then 55** |
| `bug` | Stepper, fixed range, the user taps + | value 200, 201, then 300 | **value 200, 201, then 201** |
| `control` | Slider, fixed range, no user input | value 40, then 60 | value 40, then 60 |
| `control` | Stepper, fixed range, no user input | value 200, then 300 | value 200, then 300 |
| `control` | Switch, one-way IsToggled, the user turns it on | off, on, then off | off, on, then off |
| `workaround` | Slider, Maximum is bound before a two-way Value | value 40, then 60 | value 40, then 60 |
| `workaround` | Stepper, Maximum is bound before a two-way Value | value 200, then 300 | value 200, then 300 |
| `workaround` | Slider, two-way Value, the user drags to 55 | value 40, 55, then 60 | value 40, 55, then 60 |
| `workaround` | Stepper, two-way Value, the user taps + | value 200, 201, then 300 | value 200, 201, then 300 |

- `Slider`: `Maximum` is 100, and the view model's position goes from 40 to 60. `Stepper`: `Maximum` is 500, and the position goes from 200 to 300.
- `control`: the same controls follow the view model when the range is fixed and the user doesn't touch them. A `Switch` keeps following its `OneWay` binding after the user turned it on.
- `workaround`: a two-way binding (the default mode) with `Maximum` before `Value`. The view model then needs a setter, and the control writes into it. With `Value` before `Maximum`, a two-way binding can lose the value ([dotnet/maui#42334](https://github.com/dotnet/maui/issues/42334)).
- [dotnet/maui#42363](https://github.com/dotnet/maui/pull/42363) fixes that two-way case on `net11`, but not this bug. We built `net11` at that merge (fbfacc1): `bug` gives the same wrong results, and the right ones with the suggested fix.
- User input: the app sets `ISlider.Value`, `IStepper.Value` and `ISwitch.IsOn`, as the platform handlers do.
- The pages are loaded with `LoadFromXaml`, which stands in for `InitializeComponent()`. The `BindingContext` is set after it. We also ran the `Slider` pages with a bound range as compiled XAML (`XamlC` and `SourceGen`) on 11.0.20, with the same results.

## Versions

- `Microsoft.Maui.Controls` 11.0.20 (the default) on `net11.0`
- [CI](.github/workflows/repro.yml) runs each scenario on 10.0.130 and 11.0.20
- .NET SDK 11.0.100
- Another version: `dotnet run -c Release -p:MauiVersion=10.0.130`

## Why it happens

At tag 11.0.20:

1. A range change writes `Value` through its public setter, so the write counts as a value that the app set by hand ([`Slider.cs` L63-L78](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Slider/Slider.cs#L63-L78), [`Stepper.cs` L64-L79](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Stepper/Stepper.cs#L64-L79)).
2. User input goes through the same setter ([`Slider.cs` L228-L232](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Slider/Slider.cs#L228-L232), [`Stepper.cs` L162-L166](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Stepper/Stepper.cs#L162-L166)). `Switch` and other controls use `SetterSpecificity.FromHandler` there, which a binding may replace ([`Switch.cs` L160](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Switch/Switch.cs#L160)).
3. `BindableObject` then stores every later `OneWay` value below the one set by hand, and never shows it ([`BindableObject.cs` L745-L750](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/BindableObject.cs#L745-L750)).

## Suggested fix

A range change keeps the priority that the current value has, and user input is written as `FromHandler`, as in `Switch`:

```diff
+++ b/src/Controls/src/Core/Slider/Slider.cs
@@ -62,14 +62,19 @@
 
 		void RecoerceValue()
 		{
+			// Keep the priority of the current value, so that a range change never outranks a binding or a style
+			var specificity = GetContext(ValueProperty)?.Values.GetSpecificity() ?? SetterSpecificity.DefaultValue;
+			if (specificity == SetterSpecificity.DefaultValue)
+				specificity = SetterSpecificity.FromHandler;
+
 			_isRecoercing = true;
 			try
 			{
 				// If the user explicitly set Value, try to restore the requested value within the new range
 				if (_userSetValue)
-					Value = _requestedValue;
+					SetValue(ValueProperty, _requestedValue, specificity);
 				else
-					Value = Value.Clamp(Minimum, Maximum);
+					SetValue(ValueProperty, Value.Clamp(Minimum, Maximum), specificity);
 			}
 			finally
 			{
@@ -231,6 +236,12 @@
 			set { SetValue(ValueProperty, value); }
 		}
 
+		double IRange.Value
+		{
+			get => Value;
+			set => SetValue(ValueProperty, value, SetterSpecificity.FromHandler);
+		}
+
 		/// <summary>
 		/// Occurs when the <see cref="Value"/> property changes.
 		/// </summary>
+++ b/src/Controls/src/Core/Stepper/Stepper.cs
@@ -63,14 +63,19 @@
 
 		void RecoerceValue()
 		{
+			// Keep the priority of the current value, so that a range change never outranks a binding or a style
+			var specificity = GetContext(ValueProperty)?.Values.GetSpecificity() ?? SetterSpecificity.DefaultValue;
+			if (specificity == SetterSpecificity.DefaultValue)
+				specificity = SetterSpecificity.FromHandler;
+
 			_isRecoercing = true;
 			try
 			{
 				// If the user explicitly set Value, try to restore the requested value within the new range
 				if (_userSetValue)
-					Value = _requestedValue;
+					SetValue(ValueProperty, _requestedValue, specificity);
 				else
-					Value = Value.Clamp(Minimum, Maximum);
+					SetValue(ValueProperty, Value.Clamp(Minimum, Maximum), specificity);
 			}
 			finally
 			{
@@ -165,6 +170,12 @@
 			set => SetValue(ValueProperty, value);
 		}
 
+		double IRange.Value
+		{
+			get => Value;
+			set => SetValue(ValueProperty, value, SetterSpecificity.FromHandler);
+		}
+
 		/// <summary>
 		/// Occurs when the <see cref="Value"/> property changes.
 		/// </summary>
```

Tested by building .NET MAUI with [`proposed-fix.patch`](proposed-fix.patch) (for 11.0.20) and [`proposed-fix-main.patch`](proposed-fix-main.patch), which also add unit tests:

- With the change, every wrong result above becomes the expected one.
- The new unit tests fail without the change. With it, all of `Controls.Core.UnitTests` passes: 6,844 tests on 11.0.20 and 10,012 on `main` (c508a27).
- It was not run on a device.
