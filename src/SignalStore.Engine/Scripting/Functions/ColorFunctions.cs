namespace SignalStore.Engine.Scripting.Functions;

public static class ColorFunctions
{
    public static string Rgb(int r, int g, int b) => $"#{Clamp(r):X2}{Clamp(g):X2}{Clamp(b):X2}";

    public static string Rgba(int r, int g, int b, int a) => $"#{Clamp(r):X2}{Clamp(g):X2}{Clamp(b):X2}{Clamp(a):X2}";

    static int Clamp(int value) => Math.Clamp(value, 0, 255);
}
