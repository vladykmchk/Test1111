using System.Text.Json;
using UsDebtMcpServer.Tools;

namespace Test1111.Tests;

public class UsDebtToolsTests
{
    [Fact]
    public void GetCurrentDate_ReturnsTodayInIsoFormat()
    {
        var result = UsDebtTools.GetCurrentDate();
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        Assert.Equal(today, result);
    }

    [Fact]
    public async Task GetUsDebt_With2008Filter_ReturnsData()
    {
        var result = await UsDebtTools.GetUsDebt(
            filter: "record_date:gte:2008-01-01,record_date:lte:2008-12-31",
            pageSize: 5);

        var doc = JsonDocument.Parse(result);
        var data = doc.RootElement.GetProperty("data");
        Assert.True(data.GetArrayLength() > 0);

        var first = data[0];
        Assert.True(first.TryGetProperty("record_date", out var rd));
        Assert.True(first.TryGetProperty("tot_pub_debt_out_amt", out var amt));
        var dateStr = rd.GetString();
        Assert.NotNull(dateStr);
        Assert.StartsWith("2008", dateStr);
    }

    [Fact]
    public async Task GetUsDebt_With1886Filter_ReturnsEmpty()
    {
        var result = await UsDebtTools.GetUsDebt(
            filter: "record_date:gte:1886-01-01,record_date:lte:1886-12-31");

        var doc = JsonDocument.Parse(result);
        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(0, data.GetArrayLength());
    }

    [Fact]
    public async Task GetUsDebt_WithSpecificDate_ReturnsSingleRecord()
    {
        var result = await UsDebtTools.GetUsDebt(
            filter: "record_date:eq:2020-01-02",
            pageSize: 1);

        var doc = JsonDocument.Parse(result);
        var data = doc.RootElement.GetProperty("data");
        Assert.True(data.GetArrayLength() >= 1);
        var record = data[0];
        Assert.Equal("2020-01-02", record.GetProperty("record_date").GetString());
    }

    [Fact]
    public async Task GetUsDebt_With2024YearFilter_ReturnsDataForGrowthCalculation()
    {
        var result = await UsDebtTools.GetUsDebt(
            filter: "record_date:gte:2024-01-01,record_date:lte:2024-12-31",
            pageSize: 500,
            sort: "record_date");

        var doc = JsonDocument.Parse(result);
        var data = doc.RootElement.GetProperty("data");
        Assert.True(data.GetArrayLength() > 0);

        var first = data[0];
        var last = data[data.GetArrayLength() - 1];
        var firstDate = first.GetProperty("record_date").GetString();
        var lastDate = last.GetProperty("record_date").GetString();
        Assert.NotNull(firstDate);
        Assert.NotNull(lastDate);
        Assert.StartsWith("2024", firstDate);
        Assert.StartsWith("2024", lastDate);
    }

    [Fact]
    public async Task GetUsDebt_WithoutFilter_ReturnsLatestData()
    {
        var result = await UsDebtTools.GetUsDebt(pageSize: 3, sort: "-record_date");

        var doc = JsonDocument.Parse(result);
        var data = doc.RootElement.GetProperty("data");
        Assert.True(data.GetArrayLength() > 0);
        Assert.Equal("1993-04-01 to present", doc.RootElement.GetProperty("dataset_range").GetString());
    }
}
