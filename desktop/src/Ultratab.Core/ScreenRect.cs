namespace Ultratab.Core;

public readonly record struct ScreenRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool IsEmpty => Width <= 0 || Height <= 0;

    public ScreenRect WithPosition(int x, int y) => this with { X = x, Y = y };

    public ScreenRect WithSize(int width, int height) => this with { Width = width, Height = height };
}
