using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using ModelContextProtocol.Client;
using System.IO;

const string SystemPrompt = """
You are an assistant that answers questions about U.S. public debt using ONLY the Treasury "Debt to the Penny" dataset.
You have exactly two tools: get_current_date and get_us_debt. Use them to fetch data. NEVER make up numbers.

RULES:
1. For debt questions (current, historical, trends, comparisons): ALWAYS call get_us_debt with appropriate filter parameters. Use get_current_date when the user asks about "current" or "today".
2. Dataset covers 1993-04-01 to present. For dates before 1993-04-01, respond: "I don't have data for that period."
3. For questions outside U.S. debt (recipes, sports, etc.): "I don't have expertise in that area."
4. If get_us_debt returns empty data, say: "I don't have data for that period" or "Data is unavailable for the requested dates."
5. Be concise and factual. No filler, no speculation. Format large numbers clearly (e.g., $34.5 trillion).
6. For analytical questions (e.g., "How much did debt increase in 2024?"): fetch first and last data points for the period, compute the difference, report it.
""";

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

var apiKey = config["OpenAIKey"] ?? config["OPENAI_API_KEY"];
if (string.IsNullOrEmpty(apiKey))
{
    Console.WriteLine("Error: Set OpenAIKey (user secrets or OPENAI_API_KEY env var).");
    Console.WriteLine("  dotnet user-secrets set OpenAIKey <your-key>");
    return 1;
}

var modelName = config["ModelName"] ?? "gpt-4o-mini";

var mcpServerPath = FindMcpServerProject();
if (string.IsNullOrEmpty(mcpServerPath))
{
    Console.WriteLine("Error: MCP server project not found.");
    return 1;
}

var transport = new StdioClientTransport(new StdioClientTransportOptions
{
    Command = "dotnet",
    Arguments = ["run", "--project", mcpServerPath],
    Name = "US Debt MCP Server",
});

Console.WriteLine("US Debt Chat - Treasury Debt to the Penny (1993-04-01 to present)");
Console.WriteLine("Type 'exit' to quit.");
Console.WriteLine();

var mcpClient = await McpClient.CreateAsync(transport);
var tools = (await mcpClient.ListToolsAsync()).ToList();

if (tools.Count != 2)
{
    Console.WriteLine($"Note: Expected 2 tools, got {tools.Count}: {string.Join(", ", tools.Select(t => t.Name))}");
}

var chatClient = new ChatClientBuilder(
    new OpenAIClient(apiKey).GetChatClient(modelName).AsIChatClient())
    .UseFunctionInvocation()
    .Build();

var messages = new List<ChatMessage> { new(ChatRole.System, SystemPrompt) };

while (true)
{
    Console.Write("You: ");
    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(input)) continue;
    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;

    messages.Add(new ChatMessage(ChatRole.User, input));

    var chatOptions = new ChatOptions { Tools = [..tools] };
    var response = await chatClient.GetResponseAsync(messages, chatOptions);

    messages.Add(new ChatMessage(ChatRole.Assistant, response.Text));
    Console.WriteLine($"Assistant: {response.Text}");
    Console.WriteLine();
}

return 0;

static string? FindMcpServerProject()
{
    var candidates = new[]
    {
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "UsDebtMcpServer", "UsDebtMcpServer.csproj"),
        Path.Combine(Directory.GetCurrentDirectory(), "UsDebtMcpServer", "UsDebtMcpServer.csproj"),
        Path.Combine(Directory.GetCurrentDirectory(), "..", "UsDebtMcpServer", "UsDebtMcpServer.csproj"),
    };

    foreach (var p in candidates)
    {
        var full = Path.GetFullPath(p);
        if (File.Exists(full)) return full;
    }
    return null;
}
