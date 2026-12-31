using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace LauncherLab;

public partial class MainWindow
{
    static string FoxDuration(long seconds)
    {
        var t = TimeSpan.FromSeconds(Math.Clamp(seconds, 0, 86400));
        return $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
    }

    static void FoxClock(FrameworkElement owner, Action tick)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => tick();
        owner.Loaded += (_, _) => timer.Start();
        owner.Unloaded += (_, _) => timer.Stop();
        tick();
    }

    void FoxJourneys()
    {
        var f = cfg.Fox;
        var body = Dialog("Экспедиции", 924);
        if (f.JourneyEnd > 0 && (uint)f.JourneyRoute < JourneyNames.Length)
        {
            int route = f.JourneyRoute;
            var name = Type(JourneyNames[route], 24, accent);
            var trail = new StackPanel { Width = 600, VerticalAlignment = VerticalAlignment.Center };
            trail.Children.Add(name);
            if (!string.IsNullOrEmpty(f.JourneyCompanion))
                trail.Children.Add(Gap(Text("Вместе с " + f.JourneyCompanion), 0, 8));
            var status = Explain("", ink);
            trail.Children.Add(Gap(status, 0, 14));
            var fill = new Border { Background = accent, HorizontalAlignment = HorizontalAlignment.Left };
            trail.Children.Add(Gap(new Border { Background = surface, Child = fill, Height = 10 }, 0, 15));
            body.Children.Add(Box(Line(FoxFindArt(20 + route, 128), Gap(trail, 26)), 24));
            var claim = ActionButton("Забрать находки", () =>
            {
                int id = f.ClaimJourney(FoxNow);
                if (id < 0) return;
                f.Remember("Поход   /   "+JourneyNames[route]+"   /   "+FoxFindName(id),id);
                Save();
                FoxSound("gift");
                Go(0);
                var gift = Dialog("Лиса вернулась", 700);
                gift.Children.Add(Explain(JourneyNames[route] + "   /   +5 к доверию"));
                foreach (int result in new[] { id, f.LastBonus }.Distinct())
                    gift.Children.Add(Gap(Line(FoxFindArt(result, 64), Gap(Text(FoxFindName(result)), 18)), 0, 12));
                gift.Children.Add(Gap(Line(ActionButton("Книга находок", FoxBook, true),
                    Gap(ActionButton("В домик", FoxHouse), 10)), 0, 20));
            }, true);
            var invite = ActionButton("Пригласить друга", FoxFriends, true);
            body.Children.Add(Gap(Line(claim, invite, Gap(ActionButton("В домик", FoxHouse), 10)), 0, 20));
            FoxClock(body, () =>
            {
                var remaining = Math.Max(0, f.JourneyEnd - FoxNow);
                var time = FoxSave.TripMinutes[route] * 60;
                fill.Width = 600 * Math.Clamp(1 - (double)remaining / time, 0, 1);
                claim.Visibility = remaining == 0 ? Visibility.Visible : Visibility.Collapsed;
                invite.Visibility = remaining > 0 ? Visibility.Visible : Visibility.Collapsed;
                status.Text = remaining == 0 ? "Лиса дома! Можно забрать находки." :
                    "До возвращения   " + FoxDuration(remaining) + "\nМожно закрыть лаунчер. Время продолжит идти.";
            });
            return;
        }
        body.Children.Add(Explain("Выбери маршрут. Лиса уйдёт с главной и вернётся с находкой. Можно пригласить друга, пока она в пути.", ink));
        var routes = new UniformGrid { Columns = 3 };
        for (int i = 0; i < JourneyNames.Length; i++)
        {
            int route = i;
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            var title = Text(JourneyNames[i]);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(title);
            stack.Children.Add(Gap(FoxFindArt(20 + i, 64), 0, 7, 0, 7));
            int mins = FoxSave.TripMinutes[i];
            string duration = mins < 60 ? mins + " мин" : mins / 60 + " ч";
            var detail = Text(duration + (f.HasFind(20 + i) ? "   /   пройдено" : "   /   новое"), 16, muted);
            detail.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(detail);
            var button = ButtonFor(stack, () =>
            {
                if (!f.StartJourney(route, FoxNow)) return;
                Save();
                Go(0);
                FoxJourneys();
            }, JourneyNames[i], surface);
            button.Height = 154;
            button.ToolTip = FoxFindName(20 + i) + "   /   Отправить лису на " + duration;
            routes.Children.Add(Gap(button, 4, 4, 4, 4));
        }
        body.Children.Add(Gap(routes, -4, 14, -4, 14));
        body.Children.Add(Line(ActionButton("В домик", FoxHouse), Gap(Text("Завершено   " + f.TripsFinished, 16, muted), 22)));
    }

    void FoxCare()
    {
        var f = cfg.Fox;
        if (f.JourneyEnd > 0) { FoxJourneys(); return; }
        var body = Dialog("Забота   /   " + f.Name, 810);
        var drawing = FoxScene(FoxPose(f));
        var info = new StackPanel { Width = 468, VerticalAlignment = VerticalAlignment.Center };
        var trust = Type("", 24, accent);
        var fill = new Border { HorizontalAlignment = HorizontalAlignment.Left, Background = accent };
        var mood = Explain("", ink);
        info.Children.Add(trust);
        info.Children.Add(Gap(new Border { Background = surface, Height = 10, Child = fill }, 0, 14, 0, 14));
        info.Children.Add(mood);
        body.Children.Add(Box(Line(drawing, Gap(info, 28)), 20));
        var message = Explain(NatureNames[f.Nature]+"   /   "+NatureHints[f.Nature], muted);
        message.MinHeight = 48;
        body.Children.Add(Gap(message, 0, 14, 0, 14));
        void PaintMood(string? update = null)
        {
            fill.Width = 468 * Math.Clamp(f.Trust, 0, 100) / 100d;
            trust.Text = "Доверие   " + f.Trust + " / 100";
            mood.Text = f.Trust switch
            {
                >= 100 => "Лучшие друзья! Лиса знает тебя по шагам.",
                >= 60 => "Радуется встрече и зовёт играть.",
                >= 20 => "Освоилась и ловит светлячков.",
                _ => "Присматривается к тебе."
            };
            if (update != null) message.Text = update;
            if (!cfg.Lite && !f.ReducedMotion && update != null)
                drawing.Source = FoxTexture(FoxPose(f,true,1,2,true));
        }
        PaintMood();
        var pet = ActionButton("Погладить", () =>
        {
            int previous = f.Trust;
            FoxPet();
            PaintMood(f.Trust > previous ? "Лиса ласково прижалась к руке.   +2 к доверию" : "Лиса прикрыла глаза от удовольствия.");
        });
        var feed = ActionButton("Дать ягоды", () =>
        {
            if (f.BerryTime > 0 && FoxNow - f.BerryTime is >= 0 and < 300)
            {
                PaintMood("Лиса сыта. Следующее угощение через " + FoxDuration(f.BerryTime + 300 - FoxNow));
                return;
            }
            f.BerryTime = FoxNow;
            f.Learn(1);
            f.AddTrust(5);
            Save();
            FoxSound("pet");
            PaintMood("Лиса съела ягоды и облизнулась.");
        }, true);
        var play = ActionButton("Светлячки", () => FoxPlay());
        body.Children.Add(Line(pet, Gap(feed, 10), Gap(play, 10), Gap(ActionButton("Мини-игры",FoxGames),10)));
        body.Children.Add(Gap(Line(ActionButton("В домик", FoxHouse), Gap(ActionButton("Достижения", FoxAchievements), 10)), 0, 20));
        FoxClock(body, () =>
        {
            if (f.ReducedMotion || cfg.Lite || drawing.Source == null) return;
            drawing.Source = FoxTexture(FoxPose(f, wag:FoxNow % 2 == 0 ? 1 : -1));
        });
    }

    void FoxPlay()
    {
        var f = cfg.Fox;
        var body = Dialog("Поймай светлячка", 638);
        body.Children.Add(Explain("Нажми на огонёк три раза. Он каждый раз меняет место.", ink));
        var field = new Canvas { Height = 208, ClipToBounds = true };
        field.Children.Add(FireflyMeadow());
        body.Children.Add(Gap(field, 0, 16, 0, 16));
        var fox = FoxScene(FoxPose(f));
        Canvas.SetTop(fox, 48);
        Canvas.SetLeft(fox, 8);
        field.Children.Add(fox);
        int hits = 0;
        var count = Text("0 / 3", 16, brandColor);
        var again = ActionButton("Ещё раз", FoxPlay);
        again.Visibility = Visibility.Collapsed;
        static Pixels FireflyArt()
        {
            var flyArt = new Pixels(36,36);
            flyArt.Glow(18,20,17,0xFFDC48,.72);
            for(int wing=0;wing<2;wing++)
            {
                int x=wing==0?11:25;
                flyArt.Oval(x,14,5,3,0x294663);
                flyArt.Oval(x,14,4,2,0x6ECBD0);
                flyArt.Rect(x-2,12,4,1,0xDEFFFF);
                flyArt.Rect(x-2,13,2,1,0xFFFFFF);
                flyArt.Stroke(18,14,x,9,0x302039);
            }
            flyArt.Oval(18,17,4,6,0x39263B);
            flyArt.Rect(16,13,1,2,0xFFFFFF);
            flyArt.Rect(20,13,1,2,0xFFFFFF);
            flyArt.Oval(18,20,4,4,0xFFB63F);
            flyArt.Oval(18,20,3,3,0xFFEB66);
            flyArt.Rect(17,18,3,3,0xFFFFED);
            return flyArt;
        }
        var art=VanillaArt?VanillaFirefly():FireflyArt();
        var fly = ButtonFor(FoxScene(art.Image()), () => { }, "Светлячок");
        fly.Style = (Style)FindResource("Pet");
        field.Children.Add(fly);
        int last = -1;
        void Move()
        {
            int next = last < 0 ? Random.Shared.Next(5) : (last + Random.Shared.Next(1, 5)) % 5;
            Canvas.SetLeft(fly, next==3 ? 332 : 24 + next * 116);
            Canvas.SetTop(fly, ScenePosition(4 + Random.Shared.Next(16) * 2));
            last = next;
        }
        fly.Click += (_, _) =>
        {
            if (hits >= 3) return;
            hits++;
            Canvas.SetLeft(fox, Math.Clamp(Canvas.GetLeft(fly) - 44, 8, 416));
            count.Text = hits + " / 3";
            if (hits < 3) { Move(); return; }
            fly.Visibility = Visibility.Collapsed;
            again.Visibility = Visibility.Visible;
            FinishFoxGame("Светлячки",27);
            FoxSeasonGift();
            count.Text = "Поймали!   Доверие " + f.Trust + " / 100";
        };
        Move();
        body.Children.Add(Line(ActionButton("К лисе", FoxCare), Gap(count, 16), Gap(again, 16)));
    }

    void FoxAchievements()
    {
        var f = cfg.Fox;
        int decorations = System.Numerics.BitOperations.PopCount((uint)f.Room) +
            f.FurnitureCount + (f.HasBed ? 1 : 0) + (f.RoomToy > 0 ? 1 : 0);
        if (!f.Decorated && decorations >= 8)
        {
            f.Decorated = true;
            Save();
        }
        (string title, string description, bool done)[] goals =
        [
            ("Первое знакомство", "Погладить лису", f.PetTime > 0),
            ("Лучшие друзья", "Набрать 100 доверия", f.Trust >= 100),
            ("Дом мечты", "Поставить 8 украшений", f.Decorated),
            ("Путешественник", "Обойти все 6 маршрутов", Enumerable.Range(20, 6).All(f.HasFind)),
            ("Коллекционер", "Собрать 50 находок", f.FoundTotal() >= 50),
            ("Сладкий сон", "Увидеть, как спит лиса", f.SawSleep),
            ("Одна команда", "Вернуться из общего похода", f.SharedJourney),
            ("Огоньки", "Поймать светлячка", f.CaughtFirefly ?? f.PlayTime > 0)
        ];
        var body = Dialog($"Достижения   /   {goals.Count(g => g.done)} из {goals.Length}", 950);
        var grid = new UniformGrid { Columns = 2 };
        foreach (var goal in goals)
        {
            var labels = new StackPanel();
            labels.Children.Add(Text(goal.title, 16, goal.done ? Good : ink));
            labels.Children.Add(Gap(Text(goal.description, 16, muted), 0, 6));
            var badge = Mark(goal.done ? "star" : "clock", goal.done ? brandColor : muted);
            var card = Box(Line(badge, Gap(labels, 14)), 16);
            card.Background = surface;
            grid.Children.Add(Gap(card, 4, 4, 4, 4));
        }
        body.Children.Add(grid);
        body.Children.Add(Gap(Line(ActionButton("В домик", FoxHouse), Gap(ActionButton("Книга находок", FoxBook), 12)), 0, 16));
    }
}
