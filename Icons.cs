using Triforge.Api;

namespace ItemMapChecklist;

/// <summary>The marks, drawn here pixel by pixel (9 x 9): nothing of the game's graphics.</summary>
internal static class Icons
{
    public const int Size = 9;

    // k outline, w shine, others the mark's own colors
    // a quarter of a heart: the heart's outline, one quarter of it filled
    private static readonly string[] kPiece =
    {
        ".www.www.",
        "wrrrwdddw",
        "wrrrddddw",
        "wrrrddddw",
        "wdddddddw",
        ".wdddddw.",
        "..wdddw..",
        "...wdw...",
        "....w....",
    };
    private static readonly string[] kContainer =
    {
        ".kkk.kkk.",
        "krrrkrrrk",
        "krwwrrrrk",
        "krwrrrrrk",
        "krrrrrrrk",
        ".krrrrrk.",
        "..krrrk..",
        "...krk...",
        "....k....",
    };
    private static readonly string[] kItem =
    {
        ".kkkkkkk.",
        "kyyyyyyyk",
        "kywwyyyyk",
        "kkkkkkkkk",
        "koookoook",
        "koookoook",
        "koooooook",
        "kkkkkkkkk",
        ".........",
    };
    private static readonly string[] kUpgrade =
    {
        "....k....",
        "...kbk...",
        "..kbwbk..",
        ".kbwbbbk.",
        "kbbbbbbbk",
        "kkkbbbkkk",
        "..kbbbk..",
        "..kbbbk..",
        "..kkkkk..",
    };

    private static uint Rgb(int r, int g, int b) => 0xff000000u | (uint)b << 16 | (uint)g << 8 | (uint)r;

    private static uint Color(char c, bool locked)
    {
        if (c == '.') return 0;
        if (locked) return c switch { 'k' or 'd' => Rgb(24, 24, 32), 'w' => Rgb(176, 176, 184), 'o' => Rgb(96, 96, 104), _ => Rgb(136, 136, 144) };
        return c switch
        {
            'k' => Rgb(24, 16, 24), 'w' => Rgb(255, 255, 255), 'r' => Rgb(232, 32, 56), 'd' => Rgb(48, 24, 40),
            'y' => Rgb(255, 216, 64), 'o' => Rgb(208, 128, 32), _ => Rgb(56, 136, 248),
        };
    }

    private static uint[] Paint(string[] rows, bool locked)
    {
        var px = new uint[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                px[y * Size + x] = Color(rows[y][x], locked);
        return px;
    }

    private static readonly string[][] kRows = { kPiece, kContainer, kItem, kUpgrade };   // by Kind
    private static readonly uint[][] s_bright = kRows.Select(r => Paint(r, false)).ToArray(), s_grey = kRows.Select(r => Paint(r, true)).ToArray();
    private static readonly ModImage[] s_images = new ModImage[8];

    public static uint[] Pixels(Kind kind, bool locked = false) => (locked ? s_grey : s_bright)[(int)kind];
    public static ModImage Image(Kind kind, bool locked = false) => s_images[(int)kind + (locked ? 4 : 0)] ??= new ModImage(Size, Size, Pixels(kind, locked));
}
