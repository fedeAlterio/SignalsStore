using SignalStore.Engine.Scripting.Values;

namespace SignalStore.Engine.Scripting.Functions;

public static class SeriesFunctions
{
    public static double At(object? events, int timeColumn, int valueColumn, int rateColumn, double time)
    {
        var rows = Rows(events);
        var row = LastRow(rows, r => r[timeColumn] <= time) ?? rows.FirstOrDefault();
        return row is null ? double.NaN : row[valueColumn] + row[rateColumn] * (time - row[timeColumn]);
    }

    public static double TimeOf(object? events, int timeColumn, int valueColumn, int rateColumn, double value)
    {
        var rows = Rows(events);
        for (var i = rows.Count - 1; i >= 0; i--)
        {
            var row = rows[i];
            if (row[valueColumn] >= value)
            {
                continue;
            }

            var rate = row[rateColumn];
            if (rate <= 0)
            {
                return i == rows.Count - 1 ? double.PositiveInfinity : rows[i + 1][timeColumn];
            }

            var time = row[timeColumn] + (value - row[valueColumn]) / rate;
            return i + 1 < rows.Count && time > rows[i + 1][timeColumn] ? rows[i + 1][timeColumn] : time;
        }

        if (rows.Count == 0)
        {
            return double.NaN;
        }

        var first = rows[0];
        return first[rateColumn] > 0 ? first[timeColumn] - (first[valueColumn] - value) / first[rateColumn] : first[timeColumn];
    }

    public static int IndexAt(object? events, int column, double value)
    {
        var rows = Rows(events);
        var index = -1;
        for (var i = 0; i < rows.Count && rows[i][column] <= value; i++)
        {
            index = i;
        }

        return index;
    }

    public static double Cell(object? events, int index, int column)
    {
        var rows = Rows(events);
        return index >= 0 && index < rows.Count && column >= 0 && column < rows[index].Length ? rows[index][column] : double.NaN;
    }

    static double[]? LastRow(List<double[]> rows, Func<double[], bool> predicate)
    {
        double[]? last = null;
        foreach (var row in rows)
        {
            if (!predicate(row))
            {
                break;
            }

            last = row;
        }

        return last;
    }

    static List<double[]> Rows(object? events) =>
        events is JsonScriptValue json
            ? json.Select(row => row.Select(cell => cell.ToDouble()).ToArray()).ToList()
            : [];
}
