# US Debt Chat - Console Application

A chat-based console application that answers questions about U.S. public debt using the Treasury "Debt to the Penny" dataset. Uses an LLM with two MCP tools: `get_current_date` and `get_us_debt`.

## Dataset

- **Source**: [Treasury Debt to the Penny](https://fiscaldata.treasury.gov/datasets/debt-to-the-penny/debt-to-the-penny)
- **API**: `https://api.fiscaldata.treasury.gov/services/api/fiscal_service/v2/accounting/od/debt_to_penny`
- **Date range**: 1993-04-01 to present

## Architecture

- **Test1111**: Main console app – chat loop with LLM (OpenAI), connects to MCP server
- **UsDebtMcpServer**: MCP server exposing two tools:
  - `get_current_date` – returns today's date (YYYY-MM-DD)
  - `get_us_debt` – fetches debt data from Treasury API (filter, page, sort params)

## Setup

1. **OpenAI API key** – Required for the LLM:

   ```bash
   dotnet user-secrets set OpenAIKey <your-openai-api-key>
   ```

   Or set environment variable: `OPENAI_API_KEY`

2. **Optional**: Model name (default: gpt-4o-mini)

   ```bash
   dotnet user-secrets set ModelName gpt-4o
   ```

## Run

```bash
cd Test1111
dotnet run
```

Or from solution root:

```bash
dotnet run --project Test1111
```

## Test

```bash
dotnet test
```

## Example Questions

- "What was the U.S. debt in 2008?"
- "How much did the debt increase in 2024?"
- "What is the current U.S. debt?"
- "What was the debt in 1886?" → "I don't have data for that period."

## Out-of-Scope

For non-debt questions (e.g., recipes, sports), the assistant replies: "I don't have expertise in that area."
