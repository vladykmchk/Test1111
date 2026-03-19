using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.IO;

namespace Test1111.Tests;

/// <summary>
/// Integration tests that spawn the MCP server and verify tools work via the MCP protocol.
/// </summary>
public class McpIntegrationTests
{
    private static string GetMcpServerPath()
    {
        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "..", "UsDebtMcpServer", "UsDebtMcpServer.csproj"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "UsDebtMcpServer", "UsDebtMcpServer.csproj"),
        };

        foreach (var p in candidates)
        {
            var full = Path.GetFullPath(p);
            if (File.Exists(full)) return full;
        }
        throw new FileNotFoundException("UsDebtMcpServer.csproj not found");
    }

    [Fact]
    public async Task McpServer_ExposesExactlyTwoTools()
    {
        var serverPath = GetMcpServerPath();
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = "dotnet",
            Arguments = ["run", "--project", serverPath],
            Name = "US Debt MCP Server",
        });

        await using var client = await McpClient.CreateAsync(transport);
        var tools = await client.ListToolsAsync();

        Assert.Equal(2, tools.Count);
        var names = tools.Select(t => t.Name).OrderBy(n => n).ToList();
        Assert.Contains("get_current_date", names);
        Assert.Contains("get_us_debt", names);
    }

    [Fact]
    public async Task McpServer_GetCurrentDate_ReturnsToday()
    {
        var serverPath = GetMcpServerPath();
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = "dotnet",
            Arguments = ["run", "--project", serverPath],
            Name = "US Debt MCP Server",
        });

        await using var client = await McpClient.CreateAsync(transport);
        var result = await client.CallToolAsync("get_current_date", new Dictionary<string, object?>());

        Assert.True(result.IsError != true);
        var text = result.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
        Assert.NotNull(text);
        Assert.Equal(DateTime.Today.ToString("yyyy-MM-dd"), text);
    }

    [Fact]
    public async Task McpServer_GetUsDebt_With2008Filter_ReturnsData()
    {
        var serverPath = GetMcpServerPath();
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = "dotnet",
            Arguments = ["run", "--project", serverPath],
            Name = "US Debt MCP Server",
        });

        await using var client = await McpClient.CreateAsync(transport);
        var result = await client.CallToolAsync("get_us_debt", new Dictionary<string, object?>
        {
            ["filter"] = "record_date:gte:2008-01-01,record_date:lte:2008-12-31",
            ["pageSize"] = 5
        });

        Assert.True(result.IsError != true);
        var text = result.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
        Assert.NotNull(text);
        Assert.Contains("2008", text);
        Assert.Contains("tot_pub_debt_out_amt", text);
    }

    [Fact]
    public async Task McpServer_GetUsDebt_With1886Filter_ReturnsEmpty()
    {
        var serverPath = GetMcpServerPath();
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = "dotnet",
            Arguments = ["run", "--project", serverPath],
            Name = "US Debt MCP Server",
        });

        await using var client = await McpClient.CreateAsync(transport);
        var result = await client.CallToolAsync("get_us_debt", new Dictionary<string, object?>
        {
            ["filter"] = "record_date:gte:1886-01-01,record_date:lte:1886-12-31"
        });

        Assert.True(result.IsError != true);
        var text = result.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
        Assert.NotNull(text);
        Assert.Contains("\"data\": []", text);
    }
}
