namespace LauncherLab;

internal static class VanillaIcons
{
    internal const uint Ink = 0x231A32;
    const int DecorStart = FoxSave.TotalFinds;
    static readonly Pixels[] sprites = Enumerable.Range(0, DecorStart + 5).Select(Create).ToArray();

    public static Pixels Find(int id) => sprites[id];

    // Slots after the first twenty have different meanings in the room and the book.
    public static Pixels Item(int slot) => Find(slot < FoxSave.Count ? slot : DecorStart + slot - FoxSave.Count);

    // The shelves have eight usable pixels between the trim and the next object.
    static readonly Dictionary<int, Pixels> shelf = new()
    {
        [0] = Outline(["  prp", "  ryr", "l  a  l", " alaal", "   a", " ggggg", "  ood", "  ddd"], 10),
        [7] = Outline(["   p", "  lla", "l laa l", "lalalaa", "  laa", " ggggg", "  ood", "  ddd"], 10),
        [2] = Outline(["   gg", "cc go", "ts go pp", "ys yo rr", "ts go rr", "ts go yr", "ys yo rr", "as od hh"], 10),
        [3] = Outline(["   w", "  wcC", "  wcC  c", "c wcC cC", "cCccCcCs", " CsCCss", "  ssms", " mvvmvm"], 10),
        [9] = Outline(["  ggg", "   c", "  ccc", " cwwus", " wuuuv", " cuvvm", "  vvm"], 10),
        [10] = Outline(["   g", "   y", "g  o  g", "y wy  y", "o wy  o", "w wy  w", "y wy  y", "y yg  y"], 10),
        [13] = Outline(["  rrr", " rwrrr", "wrrrwwr", "rrrrrrh", "  wyy", "  wyy", "  yyg"], 10),
        [26] = Outline(["  plp", " la al", "p     p", "l     l", "p     p", " al la", "  plp"], 10),
        [27] = Outline([" ooooo", " ttttt", " caaat", " cayat", " caaat", " tagat", " ttttt"], 10),
        [28] = Outline(["   g", "  rgr", "r rgr r", "orgggro", " rogor", "   o", "   o"], 10),
        [29] = Outline(["  ccc", " cwwcc", "cwCaCCc", "cCallCc", "cCaaaCc", " wwwww", "  ooo", " ggggg"], 10),
        [31] = Outline(["   a", "  gog", " ggggg", "goigiog", "ggggggg", " goiog", "  ooo"], 10)
    };

    public static Pixels Shelf(int id) => shelf[id];

    static readonly Pixels[] floorToys =
    [
        Outline(["  wwcc", " wwwccc", "wwpctttt", "ypppttta", "prrrryya", "prrrrggg", " rrrhgo", "  hhgo"], 10),
        Outline(["   g", "   g", " uuuuu", "ccccccc", " svvvs", "  mmm", "   o"], 10),
        Outline(["  rr", "  o", "  ow", " woww", "yyoyyy", "gggggggg", " oooooo"], 10),
        Outline([" w   w", " wp pw", " wwwww", "wwwwwyy", "wiwwiwy", " wwpyy", "  rrr"], 10),
        Outline(["   y", "  gyw", " ggyww", "cccyccc", " ttyCC", "  tyC", "   o", "  prp"], 10),
        Outline(["   y", "  wyy", "wwyyygg", " yyygg", "  yyg", " yg gg", " g   g"], 10)
    ];

    public static Pixels Toy(int number) => floorToys[number-1];

    public static Pixels SmallChest() => Outline([
        " yyyyyyyyy", "goooooooood", "dddddwddddd", "goooocooood",
        "goooooooood", "ggggggggggo"], 13);

    static Pixels Create(int id)
    {
        string[] rows = id switch
        {
            0 => [ // Flower
                "     pp", "    pwpr", "    rprr", "     rr",
                " ll  a    ll", " ala a  lla", "   aaa aa", "     aat",
                " gggggggggg", " dooooooood", "  ogoooodd", "  dooooodd",
                "   dddddd"],
            1 => [ // Lights
                "d            d", "od          do", "ygdd      ddgp", "wgooddddddoowp",
                "gg ctoooo rpr", "   wc gg  pr", "   ct wy  rh", "      gg"],
            2 => [ // Books
                "         uu", "     cc  uvv", " rr  tsa uwv", " pr  tca uwv",
                " yr  tsa uvv", " rr  tsa ugv", " rr  tsa uvv", " rr  tsa uvv",
                " yr  tca uwv", " rh  tsa uvv", " rh  tsa uvv", " hh  aaa vmm"],
            3 => [ // Crystal
                "      w", "     wcC", "    wccCs   w", " w  wccCs  cc",
                " wc wccCs ccs", " wcCwcCCs cCs", " ccCwcCCscCss", " cCsccCssCsm",
                "  CssCCsssm", "   smCssmm", "  uuvssvvu", " mvvmvvmmvm"],
            4 => [ // Beanie
                "      ww", "     wyyw", "      yy", "    pprrr",
                "   pprrrrh", "  pprhrrrhh", "  prhrrhrhh", " rrhrrhrrhhh",
                " wwywwywwyww", " yygyygyygyy", " ggggggggggg"],
            5 => [ // Scarf
                "  ccccttcttt", " ccctttcttta", " cctttctttaa", " ttttctttaaa",
                " aaataaaattt", "    ttt actc", "   tctt actc", "   cyyc atta",
                "   taaa acca", "   a a  ayya", "        atta", "        a a"],
            6 => [ // Crown
                "      y", "y    wyg    y", "yg   ygg   yg", "ygg ygggo ygg",
                "yggygggggyggo", "ygggggcgggggo", "yggggcwcggggo", "ygggggCgggggo",
                "ooooooooooooo", "wyyyyyyyyyyyg", "ggggggggggggo"],
            7 => [ // Cactus
                "     pp", "    lllaa", "    lylaa  l", " l  lalaa la",
                " la lalaa la", " la lalaaala", " laalylatta", "  ttlalaa",
                "    aalaa", " gggggggggg", " dooooooood", "  ogoooodd",
                "  dooooodd", "   dddddd"],
            8 => [ // Clock
                "    ggggg", "  goyyyyyod", " goywwiwwyod", " gywwwiwwwyd",
                "gywwwwiwwwwyd", "gywwwwiiiiwyd", "gywwwwwwwwwyd", " oywwwwwwwyd",
                " doyyyyyyyod", "  doooooood", "     odo", "     gyg",
                "     ogo"],
            9 => [ // Potion
                "    gggg", "    oddd", "    cwws", "    wcca",
                "   wcccsu", "  wccuuvvs", " wcwuuvvvvs", " cwuuvvvmms",
                " cuuvvvmmms", " suvvvmmmmm", "  svvmmmms", "   ssssss"],
            10 => [ // Candles
                "      g", "     oyo", "     oyg", "  g   o   g",
                " oy  www  yg", " oy  wyy  yo", "  o  wyy  o", " www wyy www",
                " wyy wyg wyy", " wyy wyg wyy", " wyg wyg wyg", " wyg wyg wyg",
                " ygg ygg ygg"],
            11 => [ // Map
                "          yyg", "   ww   wwwwg", " wwyywywwalyy", " wlllyyalalyy",
                " wlaayyllyyoo", " wyylyyyyyoyy", " wyyyooyooyry", " wyoyyygyyrrr",
                " woyyyygwyyry", " wyyywygywggg", " wyy  ygyw", " w     gy"],
            12 => [ // Chest
                " yyyyyyyyyyyy", "ggoggggggggogg", "goooooooooooog", "goddddddddddog",
                "ddddddwwdddddd", "gooooecceoooog", "gooooeiieoooog", "goooooooooooog",
                "gddddddddddddg", "gggggggggggggg"],
            13 => [ // Mushroom
                "     pppr", "   ppwyyrrr", "  prrwwyrrrh", "  prrrrrrwwh",
                " prrwwrrrwwrh", " prwwyrrrrrrh", " rrwwrrrrrhhh", "  hhhddddhhh",
                "    wwwwyg", "    wywyyg", "    wywyyg", "   wyyyygg",
                "   ggggggg"],
            14 => [ // Radio
                "            cw", "    ggggg  cc", "   o     occ", "   o     oc",
                "gyyyyyyyyyyyyg", "oooooooooooood", "odyyyyyddccccd", "oddddddddCtCsd",
                "odyyyyyddddddd", "odddddddwydwyd", "odyyyyydgodgod", "dooooooooooood",
                " ddd      ddd"],
            15 => [ // Moon
                "     yw", "   yww", "  yww", " ywwg",
                " yyyg", "wyyyg", "wyyyg      w", "gyyygg    wy",
                " gyyyggggyyg", "  gyyyyyyyg", "   ogggggo", "     ooo"],
            16 => [ // Wreath
                "      p", " p   pyp   p", "pyp alpal pyp", " pallaaallap",
                "lalpaaaapalal", " ayypaalapyya", "  paltttlap", "  ta     at"],
            17 => [ // Glasses
                "gyyyyyyyyyyyyg", "occcctggccccto", " ccCst  ccCst", " cCCst  cCCst",
                " CCsst  CCsst", "  sss    sss"],
            18 => [ // Wizard hat
                "        uu", "      uuvv", "     uvvvm", "     uvvm",
                "    uvvvm", "    uvvyvm", "   uvvyyyv", "   vvvyvvm",
                "  uvvvvvvvm", "  yyygooggg", "  ggggoggoo", "uvvvvvvvvvvvm",
                " mmmmmmmmmmm"],
            19 => [ // Headphones
                "    cccccc", "  ccsssssscc", " css      ssc", " cs        sc",
                " cs        sc", " cs        sc", "tccs      scct", "cctsa    astcc",
                "cctsa    astcc", "cttsa    asttc", "cttsa    asttc", "tttsa    asttt",
                " ass      ssa"],
            20 => [ // Pine cone
                "       aa", "      atl", "    goot", "   yogogo",
                "  gogogodd", " yogogodod", " ogogododd", " gogododdd",
                " ogododdd", "  dododd", "   dodd", "    dd"],
            21 => [ // Geode
                "     uuuu", "   uuvvsvvs", "  uuwsvvvmms", " uvwwsmmvvms",
                " uwcssmmmuvs", " vcssiiimuuvm", " vsmiieemuvvm", " vmmieesuvvmm",
                " vmmesuvvvmms", "  mmuvvvvmms", "   vvvvmmms", "     mmmm"],
            22 => [ // Ice feather
                "         ccww", "       ccwwwc", "      cwyyycc", "     cwwwccs",
                "    cwwccss", "   cwwcss  s", "   wwcccccs", "  cwcCssss",
                "  wwcss", " oyg", "yg", "o"],
            23 => [ // Copper key
                "  gggg", "gyoooog", "go   od", "go   od",
                " gooodog", "  ddddogg", "      dogg", "       dogg g",
                "        doggo", "         dog", "          dgg", "           do"],
            24 => [ // Ember
                "      oooo", "    oodddod", "   ooddodddd", "  oodddrdddd",
                " oddddrrrdddd", " ddddrgygrddd", "dooodgyyyyrdd", "doddrgyggrrdd",
                "dddrrgggrrddd", " dddrrgrdddd", "  dodddddod", "    ddddd"],
            25 => [ // Eye
                "    tttt", "  ttallatt", " taallllaat", " talliillaa",
                "tallwiilllaa", "talwwiilllaa", "talliiiillaa", "aallliilllaa",
                " alliilllaa", " aalllllaaa", "  aaaaaaaa", "    aaaa"],
            26 => [ // Spring wreath
                "    llall", "  alapppala", " lapapypaall", " laalapaalll",
                "lpya     aypl", "alpa     apaa", "lla       ala", "laa       all",
                "apla     apla", "pypa     aaya", " lallaaallap", "  lappppala",
                "    apypa", "      p"],
            27 => [ // Firefly jar
                "  gggggggg", "  oooooooo", "  aaaaaaaa", " cccccccctt",
                "ctaaaaaaaaat", "cwaaaayaaaat", "cwaaayyyaaat", "ctaaaayaaaat",
                "ctaaaaaagaat", "ctaaaaagggat", "ctayaaaagaat", "ctaaaaaaaaat",
                " tttttttttt"],
            28 => [ // Maple leaf
                "      g", "     ogo", "   r ogo r", "   rrogorr",
                "r  rrgggrr  r", "orrrrogorrrro", " oggrrgrrggo", " rrogggggorr",
                "  rrrogorrr", "   ooooooo", "  rr  g  rr", "      o",
                "      d"],
            29 => [ // Snow globe
                "    cccc", "  cccwwccc", " cwcCCCCCcs", " cwCCaCCCCs",
                "cwCCalaCwCCs", "ccCCalaCCCCs", "cCCaallaCCCs", "cCaaallaaCcs",
                " cwwwaawwwc", "  cwwwwwwc", "  dddddddd", " oggggggggo",
                " dddddddddd"],
            30 => [ // Lantern
                "     gg", "    o  o", " pp aaaa pp", " rrallllarr",
                "  rrgaagrr", "  oooooooo", "  gygggggo", "  gyywwygo",
                "  gywwwwgo", "  gyywwygo", "  gyyyyygo", "  oooooooo",
                " dddddddddd"],
            31 => [ // Pumpkin
                "      aa", "     la", "  ggglogggg", " ggogggggogg",
                "ggoggggggoggo", "goiigggggiigo", "goiioggggiiog", "gooooggggoooo",
                "goiooggggooio", "goiiigigiiigo", " oooiiiiiooo", "  odooooooo"],
            32 => [ // Backpack
                "    oooo", "   o    d", "  gggggggg", " gooooooood",
                " oooooooood", " ooooyyoood", " doooyyoodd", "oddodggdoddo",
                "odooggggoodo", "odogoooooodo", "ddogoooooodd", " dodddddddd",
                "  dddddddd"],
            33 => [ // Wings
                "w            w", "ww          ww", "cww        wwc", "cwww      wwwc",
                "ccwwc    cwwcc", " wcwwc  cwwcw", " ccwccggccwcc", "  cccgyygccc",
                "   ctgyygtc", "    ttggtt"],
            34 => [ // Bow
                " pp        pp", "prrp      prrp", "prrrr pp rrrrp", "prhhrpwwprhhrp",
                "prrrrpppprrrrp", "rrrpprrrrpprrr", " hh rrrrrr hh", "   prr  rrp",
                "  prrh  hrrp", "  rhh    hhr"],
            35 => [ // Bell
                "     gg", "    g  o", "    oooo", "   gyyyyg",
                "  gyyggggo", "  gyyggggo", "  gyyggggo", "  gygggggo",
                " gggggggggo", " oooooooooo", "yyyyyyyyyyyg", "gggggggggggo",
                "    gooo", "     oo"],
            36 => [ // Cape
                "    yyyy", "   ggwwgg", "  rrrggrrr", "  prrhhrrh",
                "  prrhhrrh", " prrrhhrrrh", " prrrhhrrrh", " prrrhhrrrh",
                "prrrrhhrrrrh", "prrrrhhrrrrh", "rrrrrhhrrrrh", "gggggggggggg",
                "ooooo  ooooo"],
            37 => [ // Ribbon
                "  uuuuuuuu", " uvvvvvvvvm", " vvmmmmmmvm", "  gggggggg",
                "   yyyyyy", "   ppr prr", "   ppr prr", "   ppr prr",
                "   ppr prr", "   ppr prh", "   ppr  h", "   pp",
                "   p"],
            38 => [ // Comet tail
                "          w", "        wwww", "       cwyyw", "      cccyww",
                "     tccwwwc", "   ctcccuucc", " cctuuuuuvv", " ccuuvvvvv",
                " uvvvvmmm", " vmmmm"],
            39 => [ // Fluffy tail
                "          w", "        wwww", "       wwyyw", "      goyyww",
                "     gggwwyw", "   gggggwwgg", " ggggoogggo", " gooogoogo",
                " oooooddd", " ddddd"],
            40 or 41 or 42 or 43 => [ // Coats
                "f          f", "ff        ff", "fwf      fwf", "fwwffffffwwf",
                "fwwffffffwwf", "sffffffffffs", "fffiffffifff", "wffiffffiffw",
                "wwffffffffww", " wwwfwwfwww", "  wwwiiwww", "    wwww"],
            44 => [ // Armchair
                "  pppppppppp", " prrrrrrrrrrh", " prrhrrrrhrrh", " prrrrrrrrrrh",
                " prrrrrrrrrrh", "ppyhhhhhhhhypp", "prrpppppppprrh", "rrhrrrrrrrrhrh",
                "rrhhhhhhhhhhhr", " hrrrrrrrrrrh", " hhhhhhhhhhhh", "  od      od"],
            45 => [ // Music stand
                " wwwww  wwwww", " wyyyywwyyyyy", " wydddygydddy", " wyyyyygyyyyy",
                " wyddyygyddyy", " wyyyyygyyyyy", " gggggggggggg", "oooooooooorooo",
                "      od  r", "      od", "      od", "    oggggo",
                "   dddddddd"],
            46 => [ // Telescope
                "          yc", "         ogc", "       ogogc", "     ogooggs",
                "   oogooddgs", "  gooood   s", " ygoddod", " ddd oggo",
                "    go od", "    od do", "   od   od", "   od   od",
                "  od     od"],
            47 => [ // Gramophone
                "  yg", " ygggo", " googggo", "goddogggg",
                "goddogggggo", "goddogggggo", " googggoo o", " ygggo    o",
                "  yg   iiiog", " ooooooooooo", " doogggggood", " doodddddood",
                " ddddddddddd"],
            48 => [ // Fountain
                "     cwc", "  c   w   c", " c c  w  c c", " c  c w c  c",
                " c   cwc   c", " c   cwc   c", "    ctwtc", "ccccccccccccc",
                " ttttttttttt", "  CCCCCCCCC", "    sssss", "     ogo",
                "   ogggggo", "  ddddddddd"],
            49 => [ // Globe
                "    gggg", "  ggccccgg", " gclllCCCcg", " gcaaallCCg",
                "gCCaallCCClg", "gCCCalCCCCag", "gCCCClaCCaag", "gCCCCaaCCCag",
                " gsCCaCCssg", "  ggssssgg", "    gggg", "     od",
                "   gggggg", "  dddddddd"],
            50 => [ // Stitched beach ball, with a curved cream stripe
                "    wccc", "  wwwccccc", " wwwwccccct", " wwppwccctt",
                "wwppppwctttt", "yppprrpwttta", "yprrrrrpyyaa", "prrrrrrrgyyg",
                " prrrrrrggg", " rrrrrrhggg", "  rrhhhgoo", "    hhoo"],
            51 => [ // Top
                "     yg", "     yg", "     go", "  uuuuuuuu",
                " uvvvvvvvvm", "ccccccccccct", " svvvvvvvvs", "  mmmmmmmm",
                "   vvvvvv", "    mmmm", "     go", "     go",
                "     oo"],
            52 => [ // Boat
                "     rrrr", "     rhh", "     o", "    wo w",
                "   wwo ww", "  wwyo www", " wwyyo wyyy", "yyyyyo yyyyy",
                "     o", "gggggggggggggg", " oooooooooooo", "  dddddddddd"],
            53 => [ // Bunny
                "  ww    ww", " wpw    wpw", " wpw    wpw", " wpw    wpw",
                " wyy    wyy", " wwwwwwwwww", "wwwwwwwwwwwy", "wwwiwwwwiwwy",
                "wwwiwwwwiwwy", "wppwwrrwwppy", " ywwwwwwwwy", "  yyyyyyyy",
                "    rrrr"],
            54 => [ // Kite
                "      y", "     yyw", "    ggyww", "   gggywyy",
                "  ggggyyyyy", " cccccyccccc", "  ttttyCCCC", "   tttyCCC",
                "    ttyCC", "     tyC", "      o", "    pprpp",
                "      r", "       p"],
            55 => [ // Star
                "      w", "     wyw", "     wyy", "    wyyyg",
                "wwwwyyyyygggg", " wyyyyyyyygg", "  wyyyyyygg", "   yyyyygg",
                "   yyyyygg", "  yyygggggo", "  yygg ggoo", "  yg     go"],
            56 => [ // Rug
                "y y y y  y y y", "rrrrrrrrrrrrrr", "ryyyyyyyyyyyyr", "ryrrrgyygrrryr",
                "ryrrgywwygrryr", "ryrrrgyygrrryr", "ryyyyyyyyyyyyr", "hhhhhhhhhhhhhh",
                "y y y y  y y y"],
            57 => [ // Lamp
                "    gg", "   o  o", "   gggg", "  oooooo",
                " gggggggg", "oooooooooo", " gygggggo", " gygyyygo",
                " gygwwygo", " gygyyygo", " gygggggo", " oooooooo",
                "  dddddd"],
            58 => [ // Parcel
                "  yyg    gyy", "  g og  go g", "  ggggyygggg", "ppppppyypppppp",
                "rrrrrrygrrrrrr", "hhhhhhyghhhhhh", " rrrrrygrrrrh", " rrrrrygrrrrh",
                " rrrrrygrrrrh", " rrrrrygrrrrh", " hhhhhgohhhhh"],
            59 => [ // House
                "      r", "     rpr", "    rpprr  d", "   rprrrhr d",
                "  rprrrrhhrd", " rprrrrrhhhr", "rprrrrrhhhhhr", "  ggggggggg",
                "  ooooyoooo", "  ooccdoddo", "  ooccdodgo", "  ooooooddo",
                "  ddddddddd"],
            60 => [ // Album
                "   yyyyyyyyyy", "   ywwwwwwwwy", " ooywcccccCwy", " doywcCCCyCwy",
                " ogywCCCyyCwy", " doywllCCCCwy", " doywalalllwy", " ogywaaaaaawy",
                " doywwwwwwwwy", " doyyyyyyyyyy", " dddddddddddd"],
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        return Outline(rows, 16, id);
    }

    // The maps contain only the fill. Adjacent cells share a single border pixel.
    static Pixels Outline(string[] rows, int size, int id = -1)
    {
        uint coat = id switch
        {
            40 => 0xF5BD68, 41 => 0xB6CEDE, 42 => 0x82E2CA, 43 => 0x8964D3, _ => 0
        };
        const string keys = "wygodephrlatcCsuvmif";
        ReadOnlySpan<uint> colors = [
            0xFFF9E2, 0xFFE88E, 0xFFB343, 0xD36B35, 0x884331, 0x563049,
            0xFF97A2, 0xAD304B, 0xEF4D5C, 0xA7DD65, 0x46935A,
            0x32B7AE, 0x96F6F5, 0x489FE1, 0x3D558B, 0xD9B6FF,
            0x9463D7, 0x5D3F96, 0x352640, coat
        ];
        int left = rows.Min(row => row.Length - row.TrimStart().Length);
        int width = rows.Max(row => row.Length) - left;
        if (width > size - 2 || rows.Length > size - 2)
            throw new InvalidOperationException($"Icon {id} needs room for its border.");
        int x = (size - width) / 2 - left;
        int y = (size - rows.Length) / 2;
        var pixels = new Pixels(size, size);
        for (int j = 0; j < rows.Length; j++)
        for (int i = 0; i < rows[j].Length; i++)
        {
            char cell = rows[j][i];
            if (cell == ' ') continue;
            if (!keys.Contains(cell)) throw new InvalidOperationException($"Unknown color {cell} in icon {id}");
            pixels.Rect(x+i-1, y+j, 3, 1, Ink);
            pixels.Rect(x+i, y+j-1, 1, 3, Ink);
        }
        pixels.Sprite(x, y, keys, colors, rows);
        return pixels;
    }
}
