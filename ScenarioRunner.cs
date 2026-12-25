using System.Reflection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;

// BugResult is the exact wrong result, so that another wrong result can't pass for the bug
record Case(string Name, string CorrectResult, Func<string> GetActualResult, string? BugResult = null);

record Scenario(string Name, bool ShowsBug, Case[] Cases);

static class ScenarioRunner
{
	public static Version MauiVersion { get; } = Version.Parse(InformationalVersion.Split('+', '-')[0]);

	static string InformationalVersion => typeof(BindableObject).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

	// Bindings need a dispatcher, and a console app has none
	public static void UseInlineDispatcher() => DispatcherProvider.SetCurrent(new InlineDispatcherProvider());

	public static int Run(string[] requestedNames, Scenario[] scenarios)
	{
		var unknownNames = requestedNames.Except(scenarios.Select(scenario => scenario.Name)).ToArray();
		if (unknownNames.Length > 0)
		{
			Console.WriteLine($"Unknown scenario: {string.Join(", ", unknownNames)}. Use {string.Join(", ", scenarios.Select(scenario => scenario.Name))}.");
			return 2;
		}

		Console.WriteLine($"Microsoft.Maui.Controls {InformationalVersion}");

		var isEveryResultAsExpected = true;
		foreach (var scenario in scenarios.Where(scenario => requestedNames.Length is 0 || requestedNames.Contains(scenario.Name)))
		{
			Console.WriteLine();
			Console.WriteLine($"{scenario.Name}: every actual result should be {(scenario.ShowsBug ? "WRONG" : "right")}");

			foreach (var (name, correctResult, getActualResult, bugResult) in scenario.Cases)
			{
				var actualResult = getActualResult();
				var isAsExpected = actualResult == (scenario.ShowsBug ? bugResult : correctResult);
				isEveryResultAsExpected &= isAsExpected;
				Console.WriteLine($"  {(isAsExpected ? "ok  " : "FAIL")} {name}");
				Console.WriteLine($"         expected: {correctResult}");
				Console.WriteLine($"         actual:   {actualResult}");
			}
		}

		Console.WriteLine();
		Console.WriteLine(isEveryResultAsExpected ? "PASS" : "FAIL");
		return isEveryResultAsExpected ? 0 : 1;
	}
}

sealed class InlineDispatcherProvider : IDispatcherProvider
{
	readonly InlineDispatcher dispatcher = new();

	public IDispatcher GetForCurrentThread() => dispatcher;
}

sealed class InlineDispatcher : IDispatcher
{
	public bool IsDispatchRequired => false;

	public IDispatcherTimer CreateTimer() => throw new NotSupportedException();

	public bool Dispatch(Action action)
	{
		action();
		return true;
	}

	public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();
}
