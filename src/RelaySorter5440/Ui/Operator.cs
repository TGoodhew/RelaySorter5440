using System.Diagnostics;
using RelaySorter5440.Session;
using Spectre.Console;

namespace RelaySorter5440.Ui;

/// <summary>Thrown when the operator types [s]kip: the rest of this relay's test is abandoned.</summary>
public sealed class RelaySkippedException(string reason) : Exception(reason);

/// <summary>Thrown when the operator types q at a prompt: abandon the current step and go back to the menu.</summary>
public sealed class QuitRequestedException() : Exception("operator quit");

/// <summary>Every interaction with the operator. Prompts and answers go to the session log.</summary>
public sealed class Operator(SessionLog log)
{
    /// <summary>Waits and countdowns are divided by this (simulation shortens them).</summary>
    public double TimeScale { get; set; } = 1;

    /// <summary>Simulation test aid (--simulate --auto): every prompt takes its default. Never used with real instruments.</summary>
    public bool AutoAnswer { get; set; }

    public SessionLog Log => log;

    public static bool CanAnimate => !Console.IsOutputRedirected && AnsiConsole.Profile.Capabilities.Interactive;

    public void Heading(string text)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Rule($"[bold yellow]{Markup.Escape(text)}[/]").LeftJustified());
        log.Note($"=== {text}");
    }

    public void Info(string text) { AnsiConsole.MarkupLine(Markup.Escape(text)); log.Note(text); }
    public void Dim(string text) { AnsiConsole.MarkupLine($"[grey]{Markup.Escape(text)}[/]"); log.Note(text); }
    public void Good(string text) { AnsiConsole.MarkupLine($"[green]{Markup.Escape(text)}[/]"); log.Note(text); }
    public void Bad(string text) { AnsiConsole.MarkupLine($"[red]{Markup.Escape(text)}[/]"); log.Note(text); }
    public void Warn(string text) { AnsiConsole.MarkupLine($"[yellow]WARNING: {Markup.Escape(text)}[/]"); log.Warn(text); }
    public void Error(string text) { AnsiConsole.MarkupLine($"[red bold]ERROR: {Markup.Escape(text)}[/]"); log.Warn("ERROR " + text); }
    public void Show(Spectre.Console.Rendering.IRenderable r) => AnsiConsole.Write(r);

    /// <summary>
    /// A hookup instruction. Enter = done; s = skip the rest of this relay; q = quit to the menu.
    /// </summary>
    public void Hookup(string instruction)
    {
        var panel = new Panel(new Markup(instruction))
        {
            Header = new PanelHeader("[bold cyan] HOOKUP [/]"),
            Border = BoxBorder.Rounded,
            BorderStyle = new Style(Color.Cyan1),
        };
        AnsiConsole.Write(panel);
        var plain = Markup.Remove(instruction);
        if (AutoAnswer) { log.Prompt(plain, "(auto) done"); return; }
        var answer = AnsiConsole.Prompt(new TextPrompt<string>("[cyan]Enter[/] when done, [cyan]s[/] skip this relay, [cyan]q[/] back to menu:")
            .AllowEmpty()).Trim().ToLowerInvariant();
        log.Prompt(plain, answer.Length == 0 ? "done" : answer);
        if (answer == "s") throw new RelaySkippedException("skipped at hookup prompt");
        if (answer == "q") throw new QuitRequestedException();
    }

    public bool Confirm(string question, bool defaultValue = true)
    {
        if (AutoAnswer) { log.Prompt(question, $"(auto) {defaultValue}"); return defaultValue; }
        var a = AnsiConsole.Confirm(Markup.Escape(question), defaultValue);
        log.Prompt(question, a ? "yes" : "no");
        return a;
    }

    public T Choose<T>(string title, IEnumerable<T> options, Func<T, string> label) where T : notnull
    {
        var list = options.ToList();
        if (AutoAnswer) { log.Prompt(title, $"(auto) {label(list[0])}"); return list[0]; }
        var choice = AnsiConsole.Prompt(new SelectionPrompt<T>()
            .Title(Markup.Escape(title))
            .PageSize(Math.Min(20, Math.Max(3, list.Count)))
            .UseConverter(x => Markup.Escape(label(x)))
            .AddChoices(list));
        log.Prompt(title, label(choice));
        return choice;
    }

    public string Ask(string question, string defaultValue = "")
    {
        if (AutoAnswer) { log.Prompt(question, $"(auto) {defaultValue}"); return defaultValue; }
        var p = new TextPrompt<string>(Markup.Escape(question)).AllowEmpty();
        if (defaultValue.Length > 0) p.DefaultValue(defaultValue);
        var a = AnsiConsole.Prompt(p).Trim();
        log.Prompt(question, a);
        return a;
    }

    public T AskValue<T>(string question, T defaultValue)
    {
        if (AutoAnswer) return defaultValue;
        var a = AnsiConsole.Prompt(new TextPrompt<T>(Markup.Escape(question)).DefaultValue(defaultValue));
        log.Prompt(question, a?.ToString() ?? "");
        return a;
    }

    /// <summary>Sleeps, scaled by <see cref="TimeScale"/>.</summary>
    public void Wait(int ms)
    {
        var scaled = (int)(ms / TimeScale);
        if (scaled > 0) Thread.Sleep(scaled);
    }

    /// <summary>Countdown with a progress bar, scaled by <see cref="TimeScale"/>. Returns early on Enter.</summary>
    public void Countdown(string label, TimeSpan duration, Func<string>? status = null)
    {
        var total = duration.TotalSeconds / TimeScale;
        log.Note($"wait {duration.TotalSeconds:0} s: {label}");
        var sw = Stopwatch.StartNew();
        if (!CanAnimate || AutoAnswer)
        {
            while (sw.Elapsed.TotalSeconds < total) Thread.Sleep(50);
            return;
        }
        AnsiConsole.Progress()
            .Columns(new TaskDescriptionColumn(), new ProgressBarColumn(), new RemainingTimeColumn())
            .Start(ctx =>
            {
                var t = ctx.AddTask(Markup.Escape(label), maxValue: total);
                while (sw.Elapsed.TotalSeconds < total)
                {
                    t.Value = sw.Elapsed.TotalSeconds;
                    if (status is not null) t.Description = Markup.Escape($"{label}  {status()}");
                    if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.Enter)
                    {
                        log.Note("countdown cut short by operator");
                        break;
                    }
                    Thread.Sleep(250);
                }
                t.Value = total;
            });
    }
}
