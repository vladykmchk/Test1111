using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace UsDebtMcpServer.Tools;

/// <summary>
/// MCP tools for U.S. public debt data from the Treasury "Debt to the Penny" dataset.
/// Dataset available from 1993-04-01. API: https://api.fiscaldata.treasury.gov/services/api/fiscal_service/v2/accounting/od/debt_to_penny
/// </summary>
[McpServerToolType]
public static class UsDebtTools
{
    private const string ApiBase = "https://api.fiscaldata.treasury.gov/services/api/fiscal_service/v2/accounting/od/debt_to_penny";

    [McpServerTool(Name = "get_current_date")]
    [Description("Returns today's date in YYYY-MM-DD format. Use this to determine 'current' when the user asks about current/recent debt.")]
    public static string GetCurrentDate()
    {
        return DateTime.Today.ToString("yyyy-MM-dd");
    }

    [McpServerTool(Name = "get_us_debt")]
    [Description("""
        Fetches U.S. public debt data from the Treasury "Debt to the Penny" API. This is the ONLY allowed way to get debt data.
        Dataset covers 1993-04-01 to present. For dates before 1993-04-01, returns empty - respond "I don't have data for that period."
        Use filter parameters to narrow results. Returns JSON with record_date and tot_pub_debt_out_amt (Total Public Debt Outstanding in dollars).
        """)]
    public static async Task<string> GetUsDebt(
        [Description("Filter by record date. Use eq for exact date (YYYY-MM-DD), gte for >=, lte for <=. E.g. 'record_date:eq:2024-01-01' or 'record_date:gte:2024-01-01,record_date:lte:2024-12-31' for a year.")]
        string? filter = null,
        [Description("Page number for pagination. Default 1.")]
        int pageNumber = 1,
        [Description("Page size (records per page). Default 100. Use higher values (e.g. 1000) for yearly data.")]
        int pageSize = 100,
        [Description("Sort field and direction. Default '-record_date' (most recent first). Use 'record_date' for ascending.")]
        string sort = "-record_date")
    {
        var queryParams = new List<string>
        {
            $"fields=record_date,tot_pub_debt_out_amt",
            $"page[number]={Math.Max(1, pageNumber)}",
            $"page[size]={Math.Clamp(pageSize, 1, 10000)}",
            $"sort={Uri.EscapeDataString(sort)}"
        };

        if (!string.IsNullOrWhiteSpace(filter))
        {
            queryParams.Add($"filter={Uri.EscapeDataString(filter)}");
        }

        var url = $"{ApiBase}?{string.Join("&", queryParams)}";

        using var client = new HttpClient();
        client.Timeout = TimeSpan.FromSeconds(30);

        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty("data", out var dataArray))
        {
            return json;
        }

        var records = new List<object>();
        foreach (var item in dataArray.EnumerateArray())
        {
            var recordDate = item.TryGetProperty("record_date", out var rd) ? rd.GetString() : null;
            var debt = item.TryGetProperty("tot_pub_debt_out_amt", out var ta)
                ? (ta.ValueKind == JsonValueKind.String && ta.GetString() == "null" ? null : ta.GetRawText())
                : null;

            records.Add(new
            {
                record_date = recordDate,
                tot_pub_debt_out_amt = debt
            });
        }

        var meta = root.TryGetProperty("meta", out var m) ? m : (JsonElement?)null;
        var totalCount = meta.HasValue && meta.Value.TryGetProperty("total-count", out var tc)
            ? tc.GetInt32()
            : (int?)null;

        var result = new
        {
            data = records,
            total_count = totalCount,
            dataset_range = "1993-04-01 to present"
        };

        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }
}
