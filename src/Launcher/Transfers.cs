using System.Windows;
using System.Windows.Controls;
using System.ComponentModel;

namespace LauncherLab;

public record DownloadRecord(string PackId, string Type, string Title, string Project = "", string? Version = null);
public partial class MainWindow
{
    sealed class ModQueueError(string details,int count):Exception(details)
    {
        public int Installed=>count;
    }
    delegate Task<string> JobAction(IProgress<(string Text, double Percent)> progress, CancellationToken cancel);
    sealed class Job(string name, JobAction action, bool launch)
    {
        public readonly string Name = name;
        public readonly JobAction Run = action;
        public readonly bool Launch = launch;
        public string State = "В очереди", Detail = "";
        public TransferMeter Meter=new();
        public double Percent = -1;
        public bool Failed;
        public DownloadRecord? Ticket;
    }
    readonly List<Job> pending = new(), finished = new();
    Job? activeJob;
    bool Busy => activeJob != null || pending.Count > 0;
    CancellationTokenSource? activeCancel;
    Action? refreshJobs;
    bool waitingClose;
    void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!Busy) return;
        e.Cancel = true;
        waitingClose = true;
        pending.Clear();
        activeCancel?.Cancel();
        refreshJobs?.Invoke();
    }
    void Work(string title, JobAction action, bool launch = false, DownloadRecord? ticket = null)
    {
        if (operation != null || waitingClose) return;
        if (running || activeJob?.Launch == true)
        {
            Notice("Игра запущена", "Закрой игру перед изменением файлов.");
            return;
        }
        if (ticket != null)
        {
            if (activeJob?.Ticket == ticket || pending.Any(j => j.Ticket == ticket)) { Dismiss();Chrome();return; }
            if (!cfg.Resume.Contains(ticket)) { cfg.Resume.Add(ticket); Save(); }
        }
        if(!Busy){latestNotice=null;noticeTimer?.Stop();}
        pending.Add(new Job(title, action, launch) { Ticket = ticket });
        Dismiss();
        if (activeJob == null) Pump();
        else if(current==5)Go(5);else refreshIndicator?.Invoke();
    }
    async void Pump()
    {
        while (pending.Count > 0 && !waitingClose)
        {
            var job = pending[0];
            pending.RemoveAt(0);
            activeJob = job;
            using var cancel = new CancellationTokenSource();
            activeCancel = cancel;
            job.State = "В работе";
            job.Detail = "Подготовка…";
            if (current == 5 && popup == null) Go(5);
            else if(route.PageId==9 && popup==null && cfg.Packs.FirstOrDefault(x=>x.Id==route.Id) is {} openPack)Manage(openPack);
            else Chrome();
            var progress = new Progress<(string Text, double Percent)>(p =>
            {
                if (activeJob != job || cancel.IsCancellationRequested) return;
                job.Detail = p.Text;
                job.Percent = double.IsFinite(p.Percent) ? Math.Min(100, p.Percent) : -1;
                refreshIndicator?.Invoke();
                refreshJobs?.Invoke();
            });
            try
            {
                job.Meter=new();
                TransferMeter.Current.Value=job.Meter;
                try { job.Detail = await job.Run(progress, cancel.Token); }
                finally { TransferMeter.Current.Value=null; }
                job.State = job.Launch ? "Игра запущена" : "Готово";
                job.Percent = 100;
                if (!waitingClose) Sound(true);
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested)
            {
                job.State = "Отменено"; job.Failed = true; job.Detail = "Операцию можно повторить.";
            }
            catch(ModQueueError ex)
            {
                job.State=ex.Installed>0?"Установлено частично":"Ошибка";
                job.Failed=true;job.Detail=ex.Message;
            }
            catch (Exception ex) { job.State = "Ошибка"; job.Failed = true; job.Detail = SafeMessage(ex); }
            if (!waitingClose && job.Ticket != null) { cfg.Resume.Remove(job.Ticket); Save(); }
            finished.Insert(0, job);
            if (finished.Count > 40) finished.RemoveAt(40);
            activeJob = null;
            activeCancel = null;
            if (waitingClose) break;
            if(current!=5 && (job.Failed || latestNotice?.Error!=true))
                Notify(job.State+"  ·  "+job.Name,job.Detail,job.Failed,job);
            if(pending.Count==0 || current==5)UpdateAfterWork();
        }
        if (waitingClose) Close();
    }
    void Downloads()
    {
        var s = Screen("Загрузки", Line(ActionButton("Каталог", () => Go(2)), Gap(ActionButton("Очистить историю", () => { finished.Clear(); Go(5); }), 10)));
        var list = List(s, 466);
        foreach (var r in cfg.Resume.Where(r => r != activeJob?.Ticket && !pending.Any(j => j.Ticket == r)).ToArray())
        {
            var pack = cfg.Packs.FirstOrDefault(x => x.Id == r.PackId);
            list.Children.Add(Item("chest", r.Type == "pack" ? System.IO.Path.GetFileName(r.Title) : r.Title, "Прервано  /  " + pack?.Name, "Продолжить", () =>
            {
                var box = Dialog("Продолжить загрузку?");
                box.Children.Add(Explain(r.Title + "\nГотовые файлы будут проверены. Если сервер Modrinth поддерживает докачку, продолжим с сохранённой части."));
                var buttons = Line();
                if (r.Type == "pack") buttons.Children.Add(Gap(ActionButton("Продолжить", () =>
                {
                    try { ConfirmImport(r.Title, r.Project.Length == 0 ? null : System.Text.Json.JsonSerializer.Deserialize<ContentFile>(r.Project)); }
                    catch (Exception ex) { Notice("Ошибка архива", SafeMessage(ex)); }
                }, true), 0, 0, 10));
                else if (pack != null) buttons.Children.Add(Gap(ActionButton("Продолжить", () =>
                {
                    if (r.Type == "game") RunGame(pack, false);
                    else if (r.Type is "mod" or "shader" or "resourcepack")
                        InstallAddon(pack, r.Project, r.Title, r.Type, pack.Folder, r.Version);
                }, true), 0, 0, 10));
                buttons.Children.Add(ActionButton("Забыть", () => { cfg.Resume.Remove(r); Save(); Go(5); }));
                buttons.Children.Add(Gap(ActionButton("Закрыть", Dismiss), 10));
                box.Children.Add(Gap(buttons, 0, 16));
            }));
        }
        if (!Busy && finished.Count == 0 && list.Children.Count == 0)
        {
            var empty = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 54, 0, 54) };
            empty.Children.Add(Mark("get", brandColor, 4));
            empty.Children.Add(Gap(Type("Очередь пуста", 24), 0, 18, 0, 8));
            empty.Children.Add(Text("Здесь видны установки и резервные копии за этот сеанс.", 16, muted));
            empty.Children.Add(Gap(ActionButton("Выбрать версию игры", () => Go(1), true), 0, 24));
            list.Children.Add(Box(empty)); return;
        }
        if (activeJob is { } task)
        {
            var group = new StackPanel();
            var header = new DockPanel();
            var stop = ActionButton("Отменить", () => { activeCancel?.Cancel(); refreshJobs?.Invoke(); });
            DockPanel.SetDock(stop, Dock.Right);
            header.Children.Add(stop);
            var pause=ActionButton("Пауза",()=>{task.Meter.Toggle();refreshJobs?.Invoke();});
            if(task.Ticket!=null&&!task.Launch)
            {
                DockPanel.SetDock(pause,Dock.Right);
                header.Children.Add(Gap(pause,0,0,8));
            }
            header.Children.Add(Type(task.Name, 24));
            group.Children.Add(header);
            var speed=Text("",15,Good);
            group.Children.Add(Gap(speed,0,6));
            var note = Text("", 16, muted);
            group.Children.Add(Gap(note, 0, 9, 0, 13));
            var meter = new Border { Height = 10, Background = accent, HorizontalAlignment = HorizontalAlignment.Left };
            var track = new Border { Background = surface, Child = meter };
            group.Children.Add(track);
            void UpdateMeter() => meter.Width = track.ActualWidth * Math.Clamp(task.Percent, 0, 100) / 100;
            track.SizeChanged += (_, _) => UpdateMeter();
            refreshJobs = () =>
            {
                if (task != activeJob) return;
                bool stopping = activeCancel?.IsCancellationRequested == true;
                stop.IsEnabled = pause.IsEnabled = !stopping;
                ((TextBlock)pause.Content).Text=task.Meter.Paused?"Продолжить":"Пауза";
                System.Windows.Automation.AutomationProperties.SetName(pause,((TextBlock)pause.Content).Text);
                speed.Text=task.Meter.Summary(task.Percent);
                speed.Visibility=speed.Text.Length>0?Visibility.Visible:Visibility.Collapsed;
                note.Text = stopping ? "Отмена…" : (task.Percent < 0 ? "" : $"{task.Percent:0}%   /   ") + task.Detail;
                note.ToolTip = task.Detail;
                UpdateMeter();
            };
            refreshJobs();
            list.Children.Add(Gap(Box(group), 0, 0, 0, 14));
        }
        foreach (var job in pending)
            list.Children.Add(Item("chest", job.Name, job.State, "Убрать", () => { pending.Remove(job); if (job.Ticket != null) { cfg.Resume.Remove(job.Ticket); Save(); } Go(5); }));
        if (finished.Count > 0) list.Children.Add(Gap(Text("За этот сеанс", 16, muted), 0, 8, 0, 12));
        foreach (var job in finished)
            list.Children.Add(Item(job.Failed ? "chest" : "grass", job.Name, job.State + "  /  " + job.Detail.Replace('\n', ' '), "Подробнее", () =>JobDetail(job)));
    }
    void JobDetail(Job job)
    {
                var d = Dialog(job.Name);
                d.Children.Add(new ScrollViewer { Content = Explain(job.State + "\n\n" + job.Detail), MaxHeight = 276, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
                var actions = Line(ActionButton("Закрыть", Dismiss));
                if (job.Failed && !job.Launch) actions.Children.Add(Gap(ActionButton("Повторить", () => Work(job.Name, job.Run, ticket: job.Ticket), true), 10));
                else actions.Children.Add(Gap(ActionButton("К сборкам", () => Go(3), true), 10));
                d.Children.Add(Gap(actions, 0, 20));
    }
}
