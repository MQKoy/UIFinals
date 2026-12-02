using UnityEngine;


public static class UIPalette
{
    public static readonly Color Ink          = Hex("17110B");
    public static readonly Color InkSoft      = Hex("261C12");
    public static readonly Color InkLight     = Hex("3A2A1A");
    public static readonly Color Parchment    = Hex("D9C79F");
    public static readonly Color ParchmentDim = Hex("B79F72");
    public static readonly Color Cream        = Hex("EFE3C2");
    public static readonly Color Muted        = Hex("A89A78");
    public static readonly Color Gold         = Hex("C9A24B");
    public static readonly Color GoldBright   = Hex("EBCB78");
    public static readonly Color Oxblood      = Hex("8E2A24");
    public static readonly Color OxbloodDark  = Hex("5A1713");
    public static readonly Color Moss         = Hex("6E8B4A");
    public static readonly Color Shadow       = new Color(0f, 0f, 0f, 0.72f);

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }
}
