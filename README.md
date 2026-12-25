# maui-slider-stepper-oneway-binding-repro

In .NET MAUI, a `Slider` or `Stepper` stops following a `OneWay` binding of `Value` for good after `Maximum` is applied (`Minimum` runs the same code), or after the user drags the thumb or taps + or -.

Issue: not filed yet

## Run it

```shell
dotnet run -c Release
```

It needs the .NET SDK 11.0.100 or a later 11.0 SDK (`global.json`), but no workload, device or emulator. It is a console app.

Run one scenario with `dotnet run -c Release -- bug`. The scenarios are `bug`, `control`, `workaround` and `fix`. `bug` exits with 0 only when every result is wrong. The other scenarios exit with 0 only when every result is right. With no argument, all of them run.

## Expected and actual

| Scenario | Case | Expected | Actual on 10.0.130 and 11.0.20 |
|---|---|---|---|
| `bug` | Slider, bound Maximum, one-way Value | value 40, then 60 | **value 0, then 0** |
| `bug` | Stepper, bound Maximum, one-way Value | value 200, then 300 | **value 0, then 0** |
| `bug` | Slider, fixed range, one-way Value, the user drags to 55 | value 80 | **value 55** |
| `bug` | Stepper, fixed range, one-way Value, the user taps + | value 80 | **value 21** |
| `control` | Slider, Maximum set before the one-way Value | value 40, then 60 | value 40, then 60 |
| `control` | Stepper, Maximum set before the one-way Value | value 200, then 300 | value 200, then 300 |
| `control` | Slider, fixed range, one-way Value, no drag | value 80 | value 80 |
| `control` | Stepper, fixed range, one-way Value, no tap | value 80 | value 80 |
| `workaround` | Slider, bound Maximum first, two-way Value | value 40, then 60 | value 40, then 60 |
| `workaround` | Stepper, bound Maximum first, two-way Value | value 200, then 300 | value 200, then 300 |
| `workaround` | Slider, two-way Value, the user drags to 55 | value 80 | value 80 |
| `workaround` | Stepper, two-way Value, the user taps + | value 80 | value 80 |
| `fix` | Fixed copy of Slider, bound Maximum, one-way Value | value 40, then 60 | value 40, then 60 |
| `fix` | Fixed copy of Stepper, bound Maximum, one-way Value | value 200, then 300 | value 200, then 300 |
| `fix` | Fixed copy of Slider, the user drags to 55 | value 80 | value 80 |
| `fix` | Fixed copy of Stepper, the user taps + | value 80 | value 80 |
| `fix` | Fixed copy of Slider, the range still limits Value and gives it back | value 50, then 70 | value 50, then 70 |
| `fix` | Fixed copy of Stepper, the range still limits Value and gives it back | value 50, then 70 | value 50, then 70 |

- `control` is the same code without the trigger: a range that is set before the binding, and no user input.
- `workaround`: a two-way binding (the default mode) with `Maximum` bound before `Value`. It needs a view model property with a setter, and the control writes into it. With `Value` bound before `Maximum`, a two-way binding loses the value ([dotnet/maui#42334](https://github.com/dotnet/maui/issues/42334)).
- The console app writes `ISlider.Value` and `IStepper.Value`, as the platform handlers do on user input.

### What the `fix` scenario proves

It runs a copy of the `Value` and `Maximum` logic of the two controls with the fix below ([`FixedRange.cs`](FixedRange.cs)). It uses reflection to reach the internal priority of a bindable value.

- It shows that the changed logic follows the binding after a range change and after user input, and still limits `Value` to the range.
- It is not a build of .NET MAUI, and .NET MAUI's own tests were not run. The copy has no `Minimum`, no `Increment` rounding and no platform handler.

## Versions

- `Microsoft.Maui.Controls` 11.0.20 (the default) on `net11.0`
- [CI](.github/workflows/repro.yml) runs each scenario on 10.0.130 and 11.0.20
- .NET SDK 11.0.100
- Another version: `dotnet run -c Release -p:MauiVersion=10.0.130`

## Why it happens

At tag 11.0.20:

1. A range change writes `Value` through its public setter, so the write counts as the app's own value ([`Slider.cs` L63-L78](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Slider/Slider.cs#L63-L78), [`Stepper.cs` L64-L79](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Stepper/Stepper.cs#L64-L79)).
2. User input goes through the same setter ([`Slider.cs` L228-L232](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Slider/Slider.cs#L228-L232), [`Stepper.cs` L162-L166](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Stepper/Stepper.cs#L162-L166)).
3. `BindableObject` then keeps every later `OneWay` binding value below that value and never shows it ([`BindableObject.cs` L745-L750](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/BindableObject.cs#L745-L750)).

## Suggested fix

In `Slider.cs`, and the same in `Stepper.cs`:

```diff
 // RecoerceValue
+// Keep the priority the current value has, so a range change never outranks a binding or a style
+var specificity = GetContext(ValueProperty)?.Values.GetSpecificity() ?? SetterSpecificity.DefaultValue;
+if (specificity == SetterSpecificity.DefaultValue)
+	specificity = SetterSpecificity.FromHandler;
+
 if (_userSetValue)
-	Value = _requestedValue;
+	SetValue(ValueProperty, _requestedValue, specificity);
 else
-	Value = Value.Clamp(Minimum, Maximum);
+	SetValue(ValueProperty, Value.Clamp(Minimum, Maximum), specificity);

 // the class
+double IRange.Value
+{
+	get => Value;
+	set => SetValue(ValueProperty, value, SetterSpecificity.FromHandler);
+}
```
