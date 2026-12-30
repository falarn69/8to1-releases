namespace LauncherLab;

public sealed partial class FoxSave
{
    // The first 20 entries keep their old save format and gift identifiers.
    public const int TotalFinds = 56;
    internal static readonly int[] TripMinutes = [15, 30, 60, 120, 240, 480];
    static readonly int[] Keepsakes = [
        44, 50, 35, 41, 45, 51, 36, 46, 37, 52, 33, 47, 42,
        53, 38, 48, 39, 54, 49, 55, 43
    ];

    int[] bonusFinds = new int[TotalFinds - Count];
    public int[] BonusFinds
    {
        get => bonusFinds;
        set
        {
            bonusFinds = new int[TotalFinds - Count];
            if (value != null) Array.Copy(value, bonusFinds, Math.Min(value.Length, bonusFinds.Length));
        }
    }

    public int Trust { get; set; }
    public long PetTime { get; set; }
    public long BerryTime { get; set; }
    public long PlayTime { get; set; }
    public bool SawSleep { get; set; }
    public bool Decorated { get; set; }
    public long JourneyEnd { get; set; }
    public int JourneyRoute { get; set; }
    public string JourneyCompanion { get; set; } = "";
    public int TripsFinished { get; set; }
    public bool SharedJourney { get; set; }
    public int LastBonus { get; set; } = -1;

    public bool HasFind(int id) => id switch
    {
        32 or 34 or 40 => true,
        >= 0 and < Count => Finds[id] > 0,
        >= Count and < TotalFinds => BonusFinds[id - Count] > 0,
        _ => false
    };

    public int FoundTotal() => Enumerable.Range(0, TotalFinds).Count(HasFind);

    public void AddTrust(int value) => Trust = Math.Clamp(Trust + value, 0, 100);

    internal bool Discover(int id)
    {
        if (id < Count || id >= TotalFinds || HasFind(id)) return false;
        BonusFinds[id - Count] = 1;
        LastBonus = id;
        return true;
    }

    internal int NextKeepsake()
    {
        foreach (int id in Keepsakes)
            if (Discover(id)) return id;
        return -1;
    }

    public bool StartJourney(int routeIndex, long nowUnix, string companion = "")
    {
        if ((uint)routeIndex >= TripMinutes.Length) return false;
        return JoinJourney(routeIndex, nowUnix, nowUnix + TripMinutes[routeIndex] * 60L, companion);
    }

    public bool JoinJourney(int routeIndex, long nowUnix, long endUnix, string companion)
    {
        if (JourneyEnd > 0 || (uint)routeIndex >= TripMinutes.Length || endUnix <= nowUnix ||
            endUnix > nowUnix + TripMinutes[routeIndex] * 60L + 120) return false;
        JourneyRoute = routeIndex;
        JourneyCompanion = companion ?? "";
        JourneyEnd = endUnix;
        return true;
    }

    public int ClaimJourney(long nowUnix)
    {
        if (JourneyEnd <= 0 || JourneyEnd > nowUnix || (uint)JourneyRoute >= TripMinutes.Length)
            return -1;
        int reward = Count + JourneyRoute;
        BonusFinds[JourneyRoute]++;
        LastBonus = reward;
        SharedJourney |= !string.IsNullOrEmpty(JourneyCompanion);
        JourneyCompanion = "";
        JourneyEnd = 0;
        TripsFinished++;
        Learn(3);
        AddTrust(5);
        NextKeepsake();
        return reward;
    }
}

public partial class MainWindow
{
    internal static readonly string[] JourneyNames =
        ["Лес", "Пещера", "Снежные горы", "Старая деревня", "Незер", "Край"];
    static readonly string[] BonusNames =
    [
        "Шишка", "Жеода", "Ледяное перо", "Медный ключ", "Уголёк", "Око Края",
        "Венок весны", "Светлячки", "Кленовый лист", "Снежный шар", "Новогодний огонь", "Тыква",
        "Рюкзак", "Крылья", "Бант", "Колокольчик", "Плащ", "Лента", "Хвост кометы", "Пушистый хвост",
        "Песочная", "Серебристая", "Призрачная", "Звёздная",
        "Кресло", "Пюпитр", "Телескоп", "Граммофон", "Фонтан", "Глобус",
        "Мяч", "Волчок", "Кораблик", "Заяц", "Воздушный змей", "Звезда"
    ];

    static string FoxFindName(int id) => id switch
    {
        >= 0 and < FoxSave.Count => things[id],
        >= FoxSave.Count and < FoxSave.TotalFinds => BonusNames[id - FoxSave.Count],
        _ => "Неизвестная находка"
    };

    static long FoxNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    void FoxPet()
    {
        var fox = cfg.Fox;
        var now = FoxNow;
        if (fox.JourneyEnd > now) return;
        FoxSound("pet");
        if (fox.PetTime > 0 && now - fox.PetTime is >= 0 and < 30) return;
        fox.PetTime = now;
        fox.Learn(1);
        fox.AddTrust(2);
        Save();
    }

    void FoxSlept()
    {
        if (cfg.Fox.SawSleep || cfg.Fox.JourneyEnd > FoxNow) return;
        cfg.Fox.SawSleep = true;
        Save();
    }

    bool FoxSeasonGift()
    {
        var fox = cfg.Fox;
        if (fox.JourneyEnd > FoxNow) return false;
        var today = DateTime.Today;
        int id = Season switch { "Весна" => 26, "Лето" => 27, "Осень" => 28, _ => 29 };
        if (today is { Month: 12, Day: >= 20 } or { Month: 1, Day: <= 10 } && !fox.HasFind(30)) id = 30;
        if (today is { Month: 10, Day: >= 24 } && !fox.HasFind(31)) id = 31;
        if (!fox.Discover(id)) return false;
        Save();
        Notify("Находка сезона", FoxFindName(id) + " теперь в книге находок.");
        return true;
    }

    void FoxClaimed(int id)
    {
        if (id < 0 || id >= FoxSave.Count) return;
        var fox = cfg.Fox;
        fox.AddTrust(3);
        int bonus = fox.NextKeepsake();
        Save();
        if (bonus >= 0) Notify("Вторая находка", FoxFindName(bonus) + " теперь в книге находок.");
    }

    static void CheckFoxProgress()
    {
        const long start = 1_800_000_000;
        var test = new FoxSave { Finds = [2, 1], Time = 1799 };
        if (!test.HasFind(0) || test.HasFind(2) || !test.HasFind(32) || !test.Earn(1) || test.Gifts != 1)
            throw new InvalidOperationException("Сохранение лисы");
        if (test.StartJourney(-1, start) || test.StartJourney(6, start) ||
            !test.StartJourney(0, start) || test.StartJourney(2, start) ||
            test.ClaimJourney(start + 899) != -1) throw new InvalidOperationException("Старт экспедиции");
        string json = System.Text.Json.JsonSerializer.Serialize(test);
        test = System.Text.Json.JsonSerializer.Deserialize<FoxSave>(json)!;
        if (test.ClaimJourney(start + 900) != 20 || test.ClaimJourney(start + 900) != -1 ||
            !test.HasFind(44) || test.TripsFinished != 1) throw new InvalidOperationException("Возврат лисы");
        if (test.JoinJourney(0, start, start, "Друг") || test.JoinJourney(0, start, start + 9000, "Друг") ||
            !test.JoinJourney(1, start, start + 20, "Друг") || test.ClaimJourney(start + 21) != 21 ||
            !test.SharedJourney) throw new InvalidOperationException("Совместная экспедиция");
        for (int j = 0; j < FoxSave.TotalFinds; j++) test.NextKeepsake();
        if (!Enumerable.Range(32, 24).All(test.HasFind) || test.NextKeepsake() != -1 ||
            BonusNames.Length != FoxSave.TotalFinds - FoxSave.Count) throw new InvalidOperationException("Книга находок");
    }
}
