using System.Collections.Concurrent;

namespace Stadtbau.Bausteine;

public enum DispatcherPriority
{
    Default,
    Normal,
    Background,
    Render,
    Loaded,
    Input,
    ApplicationIdle,
}

/// <summary>Auftraege an den Zeichen-Strang; das Programm ruft <see cref="Abarbeiten"/> je Bild einmal.</summary>
public sealed class Dispatcher
{
    public static Dispatcher UIThread { get; } = new();

    private readonly ConcurrentQueue<Action> _auftraege = new();
    private readonly List<DispatcherTimer> _uhren = [];
    private int _strang = Environment.CurrentManagedThreadId;

    /// <summary>Millisekunden seit dem Start; in Tests stellbar.</summary>
    public Func<double> Uhr { get; set; } = () => Environment.TickCount64;

    /// <summary>Bekommt jeden Fehler eines Auftrags (Fehlerdatei); ohne Empfaenger wird er geworfen.</summary>
    public Action<Exception>? Fehler { get; set; }

    /// <summary>Der laufende Strang zeichnet ab jetzt.</summary>
    public void HierLaeuftEr() => _strang = Environment.CurrentManagedThreadId;

    public bool CheckAccess() => Environment.CurrentManagedThreadId == _strang;

    public void Post(Action auftrag, DispatcherPriority vorrang = DispatcherPriority.Default) => _auftraege.Enqueue(auftrag);

    public Task InvokeAsync(Action auftrag, DispatcherPriority vorrang = DispatcherPriority.Default) => InvokeAsync(() =>
    {
        auftrag();
        return true;
    }, vorrang);

    public Task<T> InvokeAsync<T>(Func<T> auftrag, DispatcherPriority vorrang = DispatcherPriority.Default)
    {
        var fertig = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(() =>
        {
            try
            {
                fertig.SetResult(auftrag());
            }
            catch (Exception e)
            {
                fertig.SetException(e);
            }
        }, vorrang);
        return fertig.Task;
    }

    public Task InvokeAsync(Func<Task> auftrag, DispatcherPriority vorrang = DispatcherPriority.Default) => InvokeAsync<Task>(auftrag, vorrang).Unwrap();

    /// <summary>Alles, was bis jetzt ansteht; neue Auftraege kommen beim naechsten Mal dran. Danach faellige Uhren.</summary>
    public void Abarbeiten()
    {
        for (var n = _auftraege.Count; n > 0 && _auftraege.TryDequeue(out var a); n--)
        {
            Tun(a);
        }
        var jetzt = Uhr();
        foreach (var u in _uhren.ToArray())
        {
            if (u.Faellig <= jetzt && _uhren.Contains(u))
            {
                u.Faellig = jetzt + u.Interval.TotalMilliseconds;
                Tun(u.Schlagen);
            }
        }
    }

    private void Tun(Action a)
    {
        try
        {
            a();
        }
        catch (Exception e) when (Fehler is not null)
        {
            Fehler(e);
        }
    }

    internal void An(DispatcherTimer u)
    {
        u.Faellig = Uhr() + u.Interval.TotalMilliseconds;
        if (!_uhren.Contains(u))
        {
            _uhren.Add(u);
        }
    }

    internal void Aus(DispatcherTimer u) => _uhren.Remove(u);

    internal bool Laeuft(DispatcherTimer u) => _uhren.Contains(u);
}

/// <summary>Uhr, die im Zeichen-Strang schlaegt.</summary>
public sealed class DispatcherTimer
{
    public DispatcherTimer()
    {
    }

    public DispatcherTimer(TimeSpan abstand, DispatcherPriority vorrang, EventHandler schlag)
    {
        Interval = abstand;
        Tick += schlag;
    }

    public TimeSpan Interval { get; set; }
    public event EventHandler? Tick;

    internal double Faellig { get; set; }

    public bool IsEnabled
    {
        get => Dispatcher.UIThread.Laeuft(this);
        set
        {
            if (value)
            {
                Start();
            }
            else
            {
                Stop();
            }
        }
    }

    public void Start() => Dispatcher.UIThread.An(this);

    public void Stop() => Dispatcher.UIThread.Aus(this);

    internal void Schlagen() => Tick?.Invoke(this, EventArgs.Empty);

    /// <summary>Einmal nach dieser Zeit; das Ergebnis bricht ab.</summary>
    public static IDisposable RunOnce(Action was, TimeSpan nach)
    {
        var u = new DispatcherTimer { Interval = nach };
        u.Tick += (_, _) =>
        {
            u.Stop();
            was();
        };
        u.Start();
        return new Ende(u);
    }

    private sealed class Ende(DispatcherTimer u) : IDisposable
    {
        public void Dispose() => u.Stop();
    }
}
