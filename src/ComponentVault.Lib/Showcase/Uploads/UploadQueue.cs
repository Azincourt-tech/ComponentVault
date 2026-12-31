using System.Globalization;
using ComponentVault.Lib.Showcase.Progress;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Uploads;

/// <summary>Tamanho legível e ícone pelo tipo do arquivo, compartilhados pelos previews de envio.</summary>
public static class FileBits
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static string Size(double bytes) => bytes switch
    {
        < 1024 => $"{bytes:0} B",
        < 1024 * 1024 => (bytes / 1024).ToString("0", PtBr) + " KB",
        _ => (bytes / 1024 / 1024).ToString("0.0", PtBr) + " MB",
    };

    public static FluentIcons Icon(string name) => System.IO.Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".pdf" => FluentIcons.DocumentPdf24,
        ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" => FluentIcons.Image24,
        ".mp4" or ".mov" => FluentIcons.Video24,
        _ => FluentIcons.Document24,
    };
}

// snippet:control.uploadqueue
/// <summary>
/// Fila de envio: cada arquivo com um anel de progresso, quanto já foi e o tempo que
/// falta. Dá para pausar e retomar; se o envio cair, a linha diz o que houve e oferece tentar de
/// novo, sem perder os outros. O envio aqui é simulado (uns 900 KB/s, dois por vez); num app, o
/// progresso viria do upload de verdade.
/// </summary>
public class UploadQueue : VerticalStackLayout
{
    private const double BytesPerSecond = 900 * 1024;
    private const int Parallel = 2;

    private readonly List<Job> _jobs = [];
    private IDispatcherTimer? _timer;

    public UploadQueue()
    {
        Spacing = 10;
        Loaded += (_, _) =>
        {
            _timer ??= Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(100);
            _timer.Tick -= OnTick;
            _timer.Tick += OnTick;
            _timer.Start();
        };
        Unloaded += (_, _) => _timer?.Stop();
    }

    /// <summary>Algo mudou na fila: o resumo em texto, para mostrar fora dela.</summary>
    public event EventHandler<string>? SummaryChanged;

    /// <summary>Põe um arquivo na fila. <paramref name="failAt"/> (0 a 1) simula uma queda naquele ponto.</summary>
    public void Add(string name, double bytes, double? failAt = null)
    {
        var job = new Job(name, bytes, failAt);
        job.Action.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Toggle(job)) });
        _jobs.Add(job);
        Add(job.Row);
        Refresh(job);
        Summarize();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        // Os primeiros da fila que não estão pausados nem com erro enviam, dois por vez.
        var sending = _jobs.Where(j => j.State == JobState.Sending).Take(Parallel).ToList();
        foreach (var job in _jobs.Where(j => j.State == JobState.Waiting))
        {
            if (sending.Count >= Parallel) break;
            job.State = JobState.Sending;
            sending.Add(job);
        }

        foreach (var job in sending)
        {
            job.Progress = Math.Min(1, job.Progress + BytesPerSecond * 0.1 / job.Bytes);
            if (job.FailAt is { } fail && job.Progress >= fail)
            {
                job.FailAt = null; // a próxima tentativa passa
                job.State = JobState.Failed;
            }
            else if (job.Progress >= 1)
            {
                job.State = JobState.Done;
            }
            Refresh(job);
        }

        if (sending.Count > 0) Summarize();
    }

    private void Toggle(Job job)
    {
        switch (job.State)
        {
            case JobState.Sending or JobState.Waiting:
                job.State = JobState.Paused;
                break;
            case JobState.Paused:
                job.State = JobState.Waiting;
                break;
            case JobState.Failed:
                job.State = JobState.Waiting;
                break;
            case JobState.Done:
                _jobs.Remove(job);
                Remove(job.Row);
                Summarize();
                return;
        }
        Refresh(job);
        Summarize();
    }

    private void Refresh(Job job)
    {
        job.Ring.Progress = job.Progress;
        job.Ring.ProgressColor = ThemeColors.Resolve(job.State == JobState.Failed ? "Danger" : job.State == JobState.Done ? "Success" : "Accent", Colors.OrangeRed);
        job.Mark.Text = job.State switch { JobState.Done => "✓", JobState.Failed => "!", _ => "" };
        job.Mark.SetThemeColor(Label.TextColorProperty, job.State == JobState.Failed ? "DangerText" : "Ink");

        var sent = job.Progress * job.Bytes;
        var seconds = Math.Ceiling((job.Bytes - sent) / BytesPerSecond);
        job.Status.Text = job.State switch
        {
            JobState.Done => $"Enviado · {FileBits.Size(job.Bytes)}",
            JobState.Failed => $"A conexão caiu em {job.Progress:P0}. Tente de novo.",
            JobState.Paused => $"Pausado em {job.Progress:P0}",
            JobState.Waiting => $"Na fila · {FileBits.Size(job.Bytes)}",
            // Curto para caber em uma linha no celular: quebrando, a altura da linha mudaria a cada segundo.
            _ => $"{job.Progress:P0} · {(seconds > 1 ? "faltam" : "falta")} {seconds:0}\u00A0s",
        };
        job.Status.SetThemeColor(Label.TextColorProperty, job.State == JobState.Failed ? "DangerText" : "InkSecondary");

        (job.ActionIcon.Icon, var description) = job.State switch
        {
            JobState.Sending or JobState.Waiting => (FluentIcons.Pause24, "Pausar"),
            JobState.Paused => (FluentIcons.Play24, "Retomar"),
            JobState.Failed => (FluentIcons.ArrowClockwise24, "Tentar de novo"),
            _ => (FluentIcons.Dismiss24, "Tirar da lista"),
        };
        SemanticProperties.SetDescription(job.Action, $"{description} {job.Name}");
    }

    private void Summarize()
    {
        var done = _jobs.Count(j => j.State == JobState.Done);
        var failed = _jobs.Count(j => j.State == JobState.Failed);
        var text = $"{done} de {_jobs.Count} enviados";
        if (failed > 0) text += $" · {failed} {(failed == 1 ? "falhou" : "falharam")}";
        SummaryChanged?.Invoke(this, text);
    }

    private enum JobState { Waiting, Sending, Paused, Failed, Done }

    private sealed class Job
    {
        public Job(string name, double bytes, double? failAt)
        {
            Name = name;
            Bytes = bytes;
            FailAt = failAt;
            Ring = new ProgressRing { WidthRequest = 40, HeightRequest = 40, Thickness = 4 };
            Mark = new Label { FontSize = 15, FontFamily = "JakartaSemiBold", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            var title = new Label { Text = name, FontFamily = "JakartaMedium", FontSize = 15, LineBreakMode = LineBreakMode.MiddleTruncation };
            title.SetThemeColor(Label.TextColorProperty, "Ink");
            Status = new Label { FontFamily = "JakartaRegular", FontSize = 13 };
            ActionIcon = new MauiIcon { IconSize = 18, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            ActionIcon.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
            Action = new Border
            {
                WidthRequest = 40,
                HeightRequest = 40,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 20 },
                BackgroundColor = Colors.Transparent,
                Content = ActionIcon,
                VerticalOptions = LayoutOptions.Center,
            };
            Motion.SetPress(Action, true);

            var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 12, Padding = new Thickness(14, 10) };
            grid.Add(new Grid { Children = { Ring, Mark } });
            grid.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { title, Status } }, 1);
            grid.Add(Action, 2);
            Row = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Padding = 0, Content = grid };
            Row.SetThemeColor(VisualElement.BackgroundColorProperty, "SurfaceAlt");
        }

        public string Name { get; }
        public double Bytes { get; }
        public double? FailAt { get; set; }
        public double Progress { get; set; }
        public JobState State { get; set; }
        public Border Row { get; }
        public ProgressRing Ring { get; }
        public Label Mark { get; }
        public Label Status { get; }
        public Border Action { get; }
        public MauiIcon ActionIcon { get; }
    }
}
// /snippet:control.uploadqueue
