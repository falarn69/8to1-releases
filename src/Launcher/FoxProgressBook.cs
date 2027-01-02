using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace LauncherLab;

public partial class MainWindow
{
    static int FoxRarity(int id) => id switch
    {
        25 or 38 or 43 or 55 => 5,
        6 or 24 or 30 or 31 or 33 or 42 or 49 => 4,
        3 or 9 or 18 or 19 or 22 or 23 or 39 or 46 or 48 or 54 => 3,
        1 or 5 or 8 or 14 or 17 or 21 or 27 or 29 or 36 or 41 or 47 or 53 => 2,
        2 or 4 or 10 or 11 or 13 or 16 or 20 or 26 or 28 or 35 or 37 or 45 or 52 => 1,
        _ => 0
    };

    static string FoxClue(int id) => id switch
    {
        < 20 => "Открывай подарки за каждые 30 минут в игре.",
        < 26 => "Отправь лису в экспедицию. Маршрут — " + JourneyNames[id - 20] + ".",
        < 30 => "Поймай светлячка в «Заботе». Время года — " + new[]{"весна", "лето", "осень", "зима"}[id-26] + ".",
        30 => "Поймай светлячка с 20 декабря по 10 января.",
        31 => "Поймай светлячка с 24 по 31 октября.",
        _ => "Открывай подарки или возвращайся из экспедиций."
    };

    void FoxBook()
    {
        var fox = cfg.Fox;
        var body = Dialog($"Книга находок   /   {fox.FoundTotal()} из {FoxSave.TotalFinds}", 986);
        var tabs = Line();
        body.Children.Add(tabs);
        var grid = new UniformGrid { Columns = 7, Rows = 2 };
        body.Children.Add(Gap(grid, -4, 10, -4, 10));
        var details = new StackPanel { Height = 84 };
        body.Children.Add(Box(details, 14));
        body.Children.Add(Gap(Line(ActionButton("В домик", FoxHouse), Gap(ActionButton("Экспедиции", FoxJourneys), 10),
            Gap(ActionButton("Гардероб", FoxWardrobe), 10), Gap(ActionButton("Комната", RoomEditor), 10)), 0, 14));
        string[] rarities = ["Обычная", "Необычная", "Редкая", "Эпическая", "Легендарная", "Мифическая"];
        string[] colors = Light ? ["364750","19704B","12579A","783197","904411","A32F35"] :
            ["E9E6DE","8AE7A3","82CDFF","DFADFF","FFC485","FF9494"];
        string[] sections = ["Домик", "Вещи и походы", "Сезоны и облик", "Интерьер и игры"];
        int selected = Math.Clamp(fox.LastBonus, 0, FoxSave.TotalFinds - 1);
        void Draw(int page)
        {
            tabs.Children.Clear();
            grid.Children.Clear();
            details.Children.Clear();
            for (int j = 0; j < sections.Length; j++)
            {
                int index = j;
                var button = ActionButton(sections[j], () => { selected = index * 14; Draw(index); }, page == j);
                button.Padding = new Thickness(12, 8, 12, 8);
                tabs.Children.Add(Gap(button, 0, 0, 8));
            }
            for (int j = 0; j < 14; j++)
            {
                int id = page * 14 + j;
                bool known = fox.HasFind(id);
                var item = new StackPanel();
                item.Children.Add(FoxFindArt(id, 64, !known));
                var label = Text(known ? FoxFindName(id) : "?", 16, known ? ink : muted);
                item.Children.Add(Gap(new Viewbox { Child = label, MaxWidth = 110, Height = 23,
                    StretchDirection = StretchDirection.DownOnly }, 0, 4));
                var tile = ButtonFor(item, () => { selected = id; Draw(page); }, FoxFindName(id), surface);
                tile.Height = 110;
                tile.ToolTip = known ? FoxFindName(id) : FoxClue(id);
                if (selected == id)
                {
                    tile.BorderThickness = new Thickness(2);
                    tile.BorderBrush = accent;
                }
                grid.Children.Add(Gap(tile, 4, 4, 4, 4));
            }
            int tier = FoxRarity(selected);
            var name = Type(FoxFindName(selected), 24);
            var rarity = Text(rarities[tier], 16, C(colors[tier]));
            details.Children.Add(Line(name, Gap(rarity, 18)));
            string hint = !fox.HasFind(selected) ? FoxClue(selected) : selected switch
            {
                < 20 when FoxSave.HatId(selected) > 0 => "Открыто. Надень вещь в домике во вкладке «Облик».",
                < 20 => "Открыто. Выбери этот предмет во вкладке «Интерьер».",
                < 26 => "Трофей экспедиции. Привезено из походов — " + fox.BonusFinds[selected - 20] + ".",
                < 32 => "Сувенир сезона. Сохраняется в коллекции круглый год.",
                < 44 => "Открыто. Примерь в гардеробе.",
                _ => "Открыто. Загляни в редактор комнаты."
            };
            details.Children.Add(Gap(Explain(hint, muted), 0, 10));
        }
        Draw(selected / 14);
    }

    static Pixels FinishFind(Pixels pixels)
    {
        var source = new uint[256];
        pixels.Image().CopyPixels(source, 64, 0);
        uint At(int x, int y) => x is >= 0 and < 16 && y is >= 0 and < 16 ? source[y * 16 + x] : 0;
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
        {
            uint color = At(x, y);
            if (color == 0)
            {
                if (At(x, y - 1) != 0 || At(x - 1, y) != 0)
                    pixels.Rect(x, y, 1, 1, 0x251A32);
                continue;
            }
            if ((color & 0xFFFFFF) < 0x322640) continue;
            bool lit = At(x, y - 1) != color && At(x - 1, y) != color;
            bool shaded = At(x, y + 1) != color || At(x + 1, y) != color;
            if (!lit && !shaded) continue;
            uint Channel(int shift)
            {
                uint value = (color >> shift) & 255;
                return lit ? value + (255 - value) / 4 : value * 4 / 5;
            }
            pixels.Rect(x, y, 1, 1, (Channel(16) << 16) | (Channel(8) << 8) | Channel(0));
        }
        return pixels;
    }

    Image FoxFindArt(int id, int size = 48, bool silhouette = false)
    {
        if (!VanillaArt && FoxAccessories.Contains(id)) return Sharp(FoxAccessories.Icon(id,cfg.Fox.TextureSize,silhouette),size);
        if (!VanillaArt && !silhouette && size==64)
        {
            if (id<20 && LargeDecor(id)) return ItemArt(id,64);
            if (id is >=20 and <=25 or 27) return DigFind(id,64);
        }
        var pixels = new Pixels(16, 16);
        if (VanillaArt || id is >=32 and <=43 or >=50 and <=55)
        {
            VanillaIcons.Find(id).Stamp(pixels, 0, 0, 1);
        }
        else
        {
            if (id < FoxSave.Count) PaintItem(pixels, id, 0, 0);
            else PaintFoxBonus(pixels, id, 0, 0);
            pixels = FinishFind(pixels);
        }
        if (silhouette)
        {
            var colors = new uint[256];
            pixels.Image().CopyPixels(colors, 64, 0);
            for (int i = 0; i < colors.Length; i++)
                if (colors[i] != 0) pixels.Rect(i % 16, i / 16, 1, 1, 0x67768A);
        }
        return Sharp(pixels.Image(), size);
    }

    static void PaintFoxBonus(Pixels p, int id, int x, int y)
    {
        const uint ink = 0x302336, gold = 0xFFBB54, sun = 0xFFF19B, ivory = 0xFFF1D8,
            cherry = 0xD63659, rose = 0xFF8699, leaf = 0x6BBD6A, pine = 0x216963,
            ocean = 0x3874A7, aqua = 0x70E6E0, violet = 0x8562CF, lilac = 0xCDBAFF,
            clay = 0xAC5340, tan = 0xE08E5D;
        void R(int a, int b, int w, int h, uint color) => p.Rect(x + a, y + b, w, h, color);
        void Boxed(int a, int b, int w, int h, uint color)
        {
            R(a, b, w, h, ink);
            R(a + 1, b + 1, w - 2, h - 2, color);
        }
        void Spark(int a, int b, uint tint)
        {
            R(a - 1, b, 3, 1, tint);
            R(a, b - 1, 1, 3, tint);
        }
        switch (id)
        {
            case 20: DrawFind(p, id, x, y); break;
            case 21: DrawFind(p, id, x, y); break;
            case 22: DrawFind(p, id, x, y); break;
            case 23: DrawFind(p, id, x, y); break;
            case 24:
                R(2, 9, 12, 5, ink); R(4, 7, 8, 6, cherry); R(6, 2, 3, 8, tan);
                R(9, 5, 2, 6, gold); R(6, 8, 4, 5, sun); Spark(3, 4, gold); break;
            case 25:
                Boxed(2, 4, 12, 8, violet); R(1, 6, 14, 4, violet); R(5, 3, 6, 10, lilac);
                R(6, 5, 4, 6, ink); R(6, 5, 2, 2, aqua); Spark(12, 3, ivory); break;
            case 26:
                Boxed(3, 3, 10, 10, pine); R(5, 5, 6, 6, ink);
                foreach (var (a,b) in new[]{(3,6),(7,3),(12,6),(6,12),(11,11)})
                { Spark(a, b, rose); R(a, b, 1, 1, sun); }
                break;
            case 27:
                Boxed(3, 3, 10, 12, pine); R(4, 1, 8, 3, tan); R(4, 5, 1, 7, aqua);
                Spark(8, 7, sun); Spark(10, 11, gold); R(6, 12, 1, 1, sun); break;
            case 28:
                R(7, 2, 2, 13, clay); R(5, 4, 6, 7, cherry); R(3, 7, 10, 4, tan);
                R(1, 5, 3, 4, cherry); R(12, 5, 3, 4, cherry); R(7, 5, 2, 7, gold); break;
            case 29:
                R(3, 2, 10, 10, ocean); R(2, 4, 12, 6, aqua); R(4, 10, 8, 2, ivory);
                Boxed(3, 12, 10, 4, tan); R(7, 4, 2, 5, pine); R(5, 8, 6, 2, pine); Spark(4, 4, ivory); break;
            case 30:
                PaintItem(p, 21, x, y); R(1, 3, 6, 3, cherry); R(9, 3, 6, 3, cherry);
                R(6, 2, 4, 4, leaf); Spark(7, 9, ivory); break;
            case 31:
                R(7, 1, 3, 4, pine); R(4, 3, 9, 11, clay); R(1, 5, 14, 7, tan);
                R(4, 6, 2, 2, ink); R(10, 6, 2, 2, ink); R(5, 10, 6, 1, ink); R(6, 10, 1, 1, sun); break;
            case 32:
                Boxed(5, 1, 6, 4, tan); Boxed(2, 3, 12, 12, clay); R(3, 4, 10, 4, tan);
                R(4, 10, 8, 3, tan); R(7, 7, 2, 3, sun); break;
            case 33:
                for (int i=0; i<6; i++)
                {
                    R(1+i, 3+i, 2, 5, i % 2 == 0 ? aqua : ivory);
                    R(13-i, 3+i, 2, 5, i % 2 == 0 ? aqua : ivory);
                }
                R(6, 9, 4, 3, gold); break;
            case 34:
                Boxed(1, 4, 6, 8, cherry); Boxed(9, 4, 6, 8, cherry); R(2, 5, 3, 2, rose);
                R(11, 5, 3, 2, rose); Boxed(5, 5, 6, 6, rose); break;
            case 35:
                R(7, 1, 2, 14, tan); Boxed(4, 3, 8, 10, gold); R(3, 9, 10, 3, gold);
                R(2, 11, 12, 2, tan); R(6, 5, 2, 4, sun); break;
            case 36:
                for (int i=0; i<3; i++) R(5-i, 2+i*4, 6+i*2, 4, i==2 ? cherry : clay);
                R(3, 12, 10, 2, gold); R(6, 2, 4, 2, sun); R(6, 6, 1, 6, rose); break;
            case 37:
                R(3, 2, 9, 4, violet); R(4, 3, 6, 2, lilac); R(5, 5, 3, 9, rose);
                R(9, 5, 3, 7, cherry); R(5, 5, 7, 2, gold); break;
            case 38: case 39:
                for (int i=0; i<9; i++)
                {
                    R(2+i, 9-i/2, 4, 5, i>=7 ? ivory : id==38 ? violet : tan);
                    R(2+i, 9-i/2, 3, 2, id==38 ? aqua : gold);
                }
                Spark(11, 3, sun); break;
            case >= 40 and <= 43:
                uint fur = id switch {40 => 0xF5C475, 41 => 0xA8BFCE, 42 => 0x90E7D7, _ => 0x8069CA};
                R(2, 1, 3, 6, fur); R(11, 1, 3, 6, fur); R(2, 5, 12, 7, fur);
                R(4, 7, 2, 2, ink); R(10, 7, 2, 2, ink); R(5, 10, 6, 3, ivory); R(7, 10, 2, 2, ink);
                if (id==43) Spark(8, 5, sun);
                break;
            case >= 44 and <= 49: RoomMini(p, id, x, y); break;
            case 50:
                R(4, 2, 8, 12, cherry); R(2, 4, 12, 8, cherry); R(2, 7, 12, 3, ivory); R(5, 4, 3, 2, rose); break;
            case 51:
                R(7, 1, 2, 14, gold); R(5, 4, 6, 8, violet); R(3, 5, 10, 5, lilac);
                R(1, 6, 14, 2, ocean); break;
            case 52:
                R(7, 1, 1, 11, clay); R(2, 10, 12, 2, tan); R(4, 12, 8, 2, clay);
                for (int i=0; i<5; i++) R(8, 3+i, i+1, 1, ivory);
                R(5, 2, 3, 2, cherry); break;
            case 53:
                R(4, 1, 2, 7, ivory); R(10, 1, 2, 7, ivory); Boxed(3, 5, 10, 8, ivory);
                R(5, 8, 1, 2, ink); R(10, 8, 1, 2, ink); R(7, 10, 2, 1, rose); R(5, 12, 6, 2, cherry); break;
            case 54:
                for(int i=0;i<5;i++)
                {
                    R(7-i, 1+i, i*2+2, 1, gold); R(7-i, 10-i, i*2+2, 1, aqua);
                }
                R(7, 6, 1, 8, ivory); R(6, 12, 4, 2, cherry); break;
            case 55: DrawFind(p, id, x, y); break;
        }
    }
}
