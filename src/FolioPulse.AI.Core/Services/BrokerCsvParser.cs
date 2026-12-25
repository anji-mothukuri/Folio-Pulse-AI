using System.Globalization;
using FolioPulse.AI.Core.Models;

namespace FolioPulse.AI.Core.Services;

public static class BrokerCsvParser
{
    public static bool TryParse(string text, out IReadOnlyList<PortfolioHolding> holdings, out string error)
    {
        holdings = [];
        error = "";

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "The CSV does not contain any holdings.";
            return false;
        }

        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var parsed = new List<PortfolioHolding>();

        foreach (var line in lines.Skip(1))
        {
            var cells = SplitCsvLine(line);
            if (!TryParseRow(cells, out var holding))
            {
                error = "The CSV contains a malformed row. Expected ticker, sector, quantity, avgPrice, currentPrice, buyDate (yyyy-MM-dd).";
                return false;
            }

            parsed.Add(holding);
        }

        if (parsed.Count == 0)
        {
            error = "The CSV does not contain any holdings.";
            return false;
        }

        holdings = parsed;
        return true;
    }

    private static IReadOnlyList<string> SplitCsvLine(string line) =>
        line.Split(',', StringSplitOptions.TrimEntries);

    private static bool TryParseRow(IReadOnlyList<string> cells, out PortfolioHolding holding)
    {
        holding = null!;
        if (cells.Count < 6 ||
            !int.TryParse(cells[2], out var quantity) ||
            quantity <= 0 ||
            !decimal.TryParse(cells[3], NumberStyles.Number, CultureInfo.InvariantCulture, out var avgPrice) ||
            avgPrice < 0m ||
            !decimal.TryParse(cells[4], NumberStyles.Number, CultureInfo.InvariantCulture, out var currentPrice) ||
            currentPrice < 0m)
            return false;

        var buyDateIndex = -1;
        for (var index = 5; index < cells.Count; index++)
        {
            if (DateOnly.TryParseExact(cells[index], "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var candidate))
            {
                buyDateIndex = index;
                break;
            }
        }

        if (buyDateIndex < 5 ||
            !DateOnly.TryParseExact(cells[buyDateIndex], "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var buyDate))
            return false;

        if (string.IsNullOrWhiteSpace(cells[0]) || string.IsNullOrWhiteSpace(cells[1]))
            return false;

        holding = new PortfolioHolding(
            cells[0],
            cells[1],
            quantity,
            avgPrice,
            currentPrice,
            buyDate);
        return true;
    }
}
