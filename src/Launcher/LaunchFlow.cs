using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;
using System.IO;
using System.Net.Http;

namespace LauncherLab;

public partial class MainWindow
{
    AccountService auth = null!;
    Grid? popup;
    CancellationTokenSource? operation;
    bool OfficialMode => cfg.Mode == "official";
    bool running => game is { HasExited: false };
    Process? game;
    bool firstMode;
    TextBlock Explain(string text, Brush? color = null)
    {
        var t = Text(text, 16, color ?? muted);
        t.TextWrapping = TextWrapping.Wrap;
        t.TextTrimming = TextTrimming.None;
        return t;
    }

    void Dismiss()
    {
        if (popup == null || operation != null)
            return;
        Root.Children.Remove(popup);
        popup = null;
        Bar.IsEnabled = Page.IsEnabled = true;
        firstMode = false;
    }

    StackPanel Dialog(string title, int width = 676)
    {
        Dismiss();
        var body = new StackPanel();
        var window = Box(body, 26);
        window.Width = width;
        window.VerticalAlignment = VerticalAlignment.Center;
        window.HorizontalAlignment = HorizontalAlignment.Center;
        window.BorderBrush = surface;
        window.BorderThickness = new Thickness(3);
        popup = new Grid { Background = C("BD060B17") };
        Page.IsEnabled = Bar.IsEnabled = false;
        popup.Children.Add(window);
        var top = Line();
        top.HorizontalAlignment = HorizontalAlignment.Right;
        top.VerticalAlignment = VerticalAlignment.Top;
        top.Children.Add(ControlKey("min", "Свернуть", () => WindowState = WindowState.Minimized, false));
        top.Children.Add(Gap(ControlKey("exit", "Закрыть", () =>
        {
            if (operation != null)
                operation.Cancel();
            else if (firstMode)
                Close();
            else
                Dismiss();
        }, false), 8));
        popup.Children.Add(Gap(top, 0, 20, 30));
        Root.Children.Add(popup);
        Transition(window,9);
        var t = Type(title, 24);
        t.ToolTip = title;
        body.Children.Add(Gap(t, 0, 0, 0, 18));
        return body;
    }
    void Notice(string title, string message, Action? next = null)
    {
        if(next==null && !firstMode && operation==null){Dismiss();Notify(title,message,true);return;}
        var d = Dialog(title);
        var sc = new ScrollViewer { Content = Explain(message), MaxHeight = 280, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        d.Children.Add(sc);
        d.Children.Add(Gap(ActionButton("Понятно", () => { Dismiss(); next?.Invoke(); }, true), 0, 22));
    }

    void ChooseMode(bool startup)
    {
        bool remember = cfg.Remember;
        var d = Dialog("Как запускать Minecraft?", 760);
        firstMode = startup;
        void Select(string mode)
        {
            if (mode != "independent") return;
            cfg.Mode = mode;
            cfg.Remember = remember;
            Save();
            Go(0);
        }
        void Choice(string key, string title, string hint, Image image)
        {
            var row = new DockPanel { Margin = new Thickness(15, 13, 16, 15) };
            row.Children.Add(Gap(image, 0, 0, 17));
            bool available = key == "independent";
            FrameworkElement arrow = available ? Mark("right", ink) : Gap(Type("Скоро", 16, muted), 8);
            DockPanel.SetDock(arrow, Dock.Right);
            row.Children.Add(arrow);
            var col = new StackPanel();
            col.Children.Add(Type(title, 24, available ? ink : muted));
            col.Children.Add(Gap(Explain(hint), 0, 6, 12));
            row.Children.Add(col);
            var b = ButtonFor(row, () => Select(key), title, surface);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.IsEnabled = available;
            if (available)
            {
                b.BorderBrush = accent;
                b.BorderThickness = new Thickness(3, 0, 0, 0);
            }
            d.Children.Add(Gap(b, 0, 0, 0, 12));
        }
        Choice("independent", "Через 8to1", "Выбери версию игры и создай сборку. Для классических альфа- и бета-версий доступна только Vanilla.", Logo(72));
        Choice("official", "Официальный лаунчер", "Запуск через Minecraft Launcher появится в одном из следующих обновлений.", Mark("clock", muted, 5));
        var box = new Border { BorderBrush = muted, BorderThickness = new Thickness(2), Height = 24, Width = 24 };
        void Paint()
        {
            box.Child = remember ? Mark("check", ink, 1) : null;
        }
        Paint();
        var keep = ButtonFor(Line(box, Gap(Text("Запомнить выбор"), 12)), () => { remember = !remember; Paint(); }, "Запомнить выбор", panel);
        keep.HorizontalAlignment = HorizontalAlignment.Left;
        keep.Padding = new Thickness(9, 8, 12, 10);
        d.Children.Add(keep);
        d.Children.Add(Gap(Text("Выбор можно изменить в настройках.", 16, muted), 0, 12));
    }
    void OpenOfficial()=>BeforePlay(StartOfficial);
    void StartOfficial()
    {
        try
        {
            Process.Start("explorer.exe", @"shell:AppsFolder\Microsoft.4297127D64EC6_8wekyb3d8bbwe!Minecraft");
        }
        catch { Notice("Не удалось открыть приложение", "Проверь, установлен ли Minecraft Launcher."); }
    }

    void Account(Action? then)
    {
        if (!auth.IsConfigured) return;
        if (auth.Current is { IsValid: true } acc)
        {
            var page = Dialog("Аккаунт Microsoft");
            page.Children.Add(Text("Minecraft: " + acc.Username));
            page.Children.Add(Gap(Explain("Вход сохранён до конца сеанса. Пароли и токены не записываются в папку сборки."), 0, 12));
            page.Children.Add(Gap(Line(ActionButton("Выйти", () => { auth.SignOut(); Dismiss(); Chrome(); }), Gap(ActionButton("Готово", Dismiss, true), 10)), 0, 20));
            return;
        }
        var d = Dialog("Вход Microsoft", 752);
        d.Children.Add(Explain("Войди на странице Microsoft с аккаунтом, которому доступна Java Edition. Вводи код только на странице Microsoft и проверь название приложения."));
        d.Children.Add(Gap(Line(ActionButton("Получить код", () => SignIn(then), true), Gap(ActionButton("Назад", Dismiss), 12)), 0, 20));
    }
    async void SignIn(Action? then)
    {
        if (operation != null)
            return;
        var d = Dialog("Вход Microsoft");
        var message = Explain("Получаем код…");
        d.Children.Add(message);
        using var source = new CancellationTokenSource();
        operation = source;
        var cancel = ActionButton("Отмена", source.Cancel);
        var actions = Line();
        d.Children.Add(Gap(actions, 0, 18));
        d.Children.Add(Gap(cancel, 0, 12));
        try
        {
            await auth.SignInAsync(device => Dispatcher.Invoke(() =>
            {
                if (source.IsCancellationRequested)
                    return;
                message.Text = "Код: " + device.UserCode + "\n\n" + device.VerificationUri + "\nКод действует до " + device.ExpiresAt.ToLocalTime().ToString("HH:mm") + ".";
                actions.Children.Add(ActionButton("Открыть Microsoft", () => Open(device.VerificationUri.AbsoluteUri), true));
            }), source.Token);
            operation = null;
            Dismiss();
            Chrome();
            then?.Invoke();
        }
        catch (OperationCanceledException) { operation = null; Dismiss(); }
        catch (Exception ex) { operation = null; Notice("Не удалось войти", SafeMessage(ex)); }
        finally { if (operation == source) operation = null; }
    }
    static string SafeMessage(Exception ex)
    {
        if (ex is HttpRequestException && (ex.Message.Contains("Modrinth") || ex.Message.StartsWith("Такой файл")))
            return ex.Message;
        if (ex is HttpRequestException h)
            return h.StatusCode == null ? "Сеть недоступна. Проверь подключение и повтори загрузку." : "Сервис вернул HTTP " + (int)h.StatusCode + ". Повтори попытку позже.";
        var msg = ex.Message;
        if (msg.Contains("access_token", StringComparison.OrdinalIgnoreCase) || msg.Contains("bearer ", StringComparison.OrdinalIgnoreCase) || msg.Contains("eyJ") || msg.Length > 700)
            return "Операция не завершена. Проверь подключение, доступ и свободное место.";
        return msg;
    }

    void RunGame(Pack p, bool play, bool? applySkin = null, Invite? invite=null,bool checkedUpdates=false,HostPlan? host=null,bool steamHost=false,bool lanHost=false)
    {
        if (play && Busy) { Notice("Идёт загрузка","Дождись завершения загрузок перед запуском."); return; }
        if(invite?.DirectSecret is {} key){
            if(social is {} api)DirectConnect(p,api,invite.DirectBond,key);
            return;
        }
        if(play&&!checkedUpdates&&applySkin==null){BeforePlay(()=>RunGame(p,true,null,invite,true,host,steamHost,lanHost));return;}
        if (OfficialMode && play)
        {
            ChooseMode(false);
            return;
        }
        if (play && auth.Current is not { IsValid: true } && !GameEngine.IsValidNickname(cfg.Nickname))
        {
            Notice("Нужен ник для игры", "Ник должен быть от 3 до 16 символов: латинские буквы, цифры и «_». Сейчас он другой, поэтому игра не запустится. Измени ник кнопкой на главной.", () => LocalProfile(quick: true));
            return;
        }
        var player=auth.Current is {IsValid:true} activeAccount ? activeAccount.Username : cfg.Nickname.Trim();
        if(play && applySkin==null && p.Kind!="vanilla" && previewPixels is {} selectedSkin &&
           !SkinMatches(p,player,selectedSkin,thinArms))
        {
            var prompt=Dialog("Применить скин перед запуском?",720);
            prompt.Children.Add(Explain($"В сборке «{p.Name}» выбранный скин для {player} ещё не настроен. Установим CustomSkinLoader с Modrinth и сохраним скин на этом ПК. При несовместимости можно запустить игру без изменений."));
            prompt.Children.Add(Gap(Line(ActionButton("Применить и играть",()=>{Dismiss();RunGame(p,true,true,invite,true,host,steamHost,lanHost);},true),
                Gap(ActionButton("Играть как есть",()=>{Dismiss();RunGame(p,true,false,invite,true,host,steamHost,lanHost);}),10)),0,20));
            return;
        }
        SelectPack(p);
        Work((play ? "Запуск " : "Установка ") + p.Version + " / " + Loader(p), async (progress, ct) =>
        {
            ValidateFolder(p);
            if (!play)
            {
                await GameEngine.InstallAsync(Library(p), p, progress, ct);
                var details = GameEngine.IsHistorical(p.Version) ? " Установлена Vanilla без модов." : " Дополнения доступны в каталоге Modrinth.";
                return "Сборка «" + p.Name + "» готова." + details + (OfficialMode ? " Для запуска этой сборки выбери режим «Через 8to1»." : "");
            }
            if(lanHost){
                progress.Report(("Проверяем LAN Server Properties",12));
                await LanSupport.Install(p.Folder,ct);
            }
            if(steamHost||invite?.Steam==true)await EnsureSteam(p,progress,ct);
            if(host?.Release is {} release)await InstallTunnel(p,release,progress,ct);
            if(applySkin==true && previewPixels is {} skin)
                await ApplySkin(p,player,skin,thinArms,progress,ct);
            gameStartedUtc=DateTime.UtcNow;
            game = auth.Current is { IsValid: true } account
                ? await GameEngine.LaunchAsync(Library(p), p, account, progress, ct,invite)
                : await GameEngine.LaunchOfflineAsync(Library(p), p, cfg.Nickname, progress, ct,invite);
            Observe(game, p);
            if(host!=null&&popup==null)WorldAddress(host);
            return "";
        }, play, play ? null : new DownloadRecord(p.Id,"game",p.Name));
    }
    static string ExitHint(Pack p, DateTime since)
    {
        string path = Path.Combine(p.Folder, "logs", "latest.log");
        string fallback = "Проверь файлы сборки и последние установленные моды.";
        string hint = fallback;
        try
        {
            if (File.GetLastWriteTimeUtc(path) < since) return fallback + "\nСвежего журнала игры нет.";
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            input.Position = Math.Max(0, input.Length - 131072);
            using var reader = new StreamReader(input);
            var tail = reader.ReadToEnd();
            bool Has(string term) => tail.Contains(term, StringComparison.OrdinalIgnoreCase);
            if (Has("OutOfMemoryError") || Has("Java heap space"))
                hint = "Java не хватило памяти. Проверь лимит ОЗУ в разделе «Оптимизация» и попробуй уменьшить дальность.";
            else if (Has("UnsupportedClassVersionError"))
                hint = "Версия Java не подходит. Проверь версию игры и требования последних модов.";
            else if (Has("Incompatible mods found") || Has("ModResolutionException") || Has("Missing mandatory dependencies"))
                hint = "Загрузчик сообщил о конфликте модов или недостающей зависимости. Проверь версии модов и загрузчика.";
            else if (Has("GLFW error 65542") || Has("Failed to create window"))
                hint = "Не удалось создать окно игры. Проверь драйвер видеокарты и поддержку OpenGL.";
            else if (Has("ModLoadingException") || Has("MixinApplyError"))
                hint = "Ошибка при загрузке мода. Попробуй отключить последние моды в редакторе сборки.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return hint + "\n\nЖурнал игры: " + path;
    }
    async void Observe(Process child, Pack p)
    {
        try
        {
            var started = DateTime.UtcNow.AddSeconds(-3);
            playingPack=p.Id;playingVersion=p.Version;SignalPresence();
            StartTracking(p);
            BeginGameChat();
            lastGameExit=-1;
            await child.WaitForExitAsync();
            lastGameExit=child.ExitCode;
            TrackTime(true, child.ExitCode);
            if (child.ExitCode != 0 && IsLoaded && popup == null)
                Notice("Игра закрылась с кодом " + child.ExitCode, ExitHint(p, started));
        }
        catch (InvalidOperationException) { }
        finally { if (game == child){ directLife?.Cancel();StopGameChat();game = null;playingPack=playingVersion=null;SignalPresence();} child.Dispose(); }
    }
}


