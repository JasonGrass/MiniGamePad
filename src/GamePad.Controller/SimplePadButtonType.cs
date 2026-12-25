namespace GamePad.Controller;

public enum SimplePadButtonType { None, Up, Down, Left, Right, A, B, Start, Home, Y, X, RB, RT }

public static class LibraryNavigation
{
    public static int Move(int index, int count, int columns, SimplePadButtonType button)
    {
        if (count <= 0) return -1;
        if (index < 0 || index >= count) return 0;
        columns = Math.Max(1, columns);
        return button switch
        {
            SimplePadButtonType.Left => Math.Max(0, index - 1),
            SimplePadButtonType.Right => Math.Min(count - 1, index + 1),
            SimplePadButtonType.Up when index >= columns => index - columns,
            SimplePadButtonType.Down when (index / columns + 1) * columns < count =>
                Math.Min(index + columns, count - 1),
            _ => index
        };
    }
}
