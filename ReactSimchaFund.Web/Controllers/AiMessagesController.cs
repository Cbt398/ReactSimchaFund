using Microsoft.AspNetCore.Mvc;
using ReactSimchaFund.Data;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ReactSimchaFund.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AiMessagesController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private static readonly HttpClient _httpClient = new HttpClient();

    private const string OllamaBaseUrl = "https://api.lit-ai-demo.com";
    private const string OllamaCourseKey = "2bcfc30984b7ca5391ee6fa8da398f19e54eaaed721870bb";
    private const string OllamaModel = "llama3.1:8b";

    public AiMessagesController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    // Phase 1: parse only - returns what the AI understood, does NOT write to DB
    [HttpPost("parse")]
    public IActionResult Parse(AiMessageRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.MessageText))
            return BadRequest("Message text is required.");

        var contributorsRepo = new ContributorsRepository(GetConnectionString());
        var simchasRepo = new SimchasRepository(GetConnectionString());

        var contributors = contributorsRepo.GetContributors();
        var simchas = simchasRepo.GetSimchas();

        var contributor = contributors.FirstOrDefault(c => c.Id == request.ContributorId);
        if (contributor == null)
            return BadRequest("Contributor not found.");

        // Build simcha list with IDs prominently so the AI matches by ID, not by fuzzy name
        var simchaLines = simchas.Any()
            ? string.Join("\n", simchas.Select(s =>
                $"  ID={s.Id} | \"{s.Name}\" | {s.SimchaDate:yyyy-MM-dd} | Gift: {s.GiftDescription ?? "none"}"))
            : "  (no simchas in system)";

        var systemPrompt = $@"You are a Simcha Fund assistant. A contributor sends you a WhatsApp text and you must parse what they want.

SIMCHAS IN THE SYSTEM (match by exact ID - do NOT guess by name similarity):
{simchaLines}

THE SENDER: ID={contributor.Id}, Name=""{contributor.Name}"", Balance=${contributor.Balance:F2}

IMPORTANT MATCHING RULES:
- If the message mentions a simcha name, find the ONE simcha whose name best matches. If multiple simchas have similar names (e.g. ""graduation"" and ""Chaya's graduation""), pick the most specific match. If you are not sure which simcha they mean, set simchaId to null and explain in the reply.
- Never guess or pick a similar-but-different simcha. Accuracy matters more than guessing.
- If a detail is missing (simcha unclear, amount not mentioned), set it to null and ask for it in the reply.

Respond with ONLY a valid JSON object. No markdown. No explanation. No backticks. Use this exact schema:
{{
  ""action"": ""contribute"" | ""deposit"" | ""unknown"",
  ""simchaId"": <integer id from the list above, or null>,
  ""simchaName"": ""<exact name from the list, or null>"",
  ""amount"": <number or null>,
  ""missingDetails"": [""simcha"" and/or ""amount"" if missing, else empty array],
  ""confidence"": ""high"" | ""medium"" | ""low"",
  ""reply"": ""<message to send back to the contributor - friendly, 1-2 sentences. If action is clear, confirm what you understood. If something is missing, ask for it warmly. If balance is too low, warn them.>""
}}";

        var userPrompt = $"Message: \"{request.MessageText}\"";

        OllamaParseResult parsed;
        try
        {
            parsed = CallOllama(systemPrompt, userPrompt);
        }
        catch (Exception ex)
        {
            return StatusCode(502, $"AI service error: {ex.Message}");
        }

        // Bug 3: check balance immediately - never proceed to confirmation if funds are insufficient
        if (parsed.Action == "contribute" && parsed.Amount.HasValue)
        {
            if (parsed.Amount.Value > contributor.Balance)
            {
                return Ok(new AiParseResponse
                {
                    Reply = $"Sorry, your current balance is ${contributor.Balance:F2} which isn't enough for a ${parsed.Amount:F2} contribution. You'd need to deposit at least ${(parsed.Amount.Value - contributor.Balance):F2} more first.",
                    Action = "insufficient",
                    SimchaId = parsed.SimchaId,
                    SimchaName = parsed.SimchaName,
                    Amount = parsed.Amount,
                    Confidence = parsed.Confidence,
                    MissingDetails = new List<string>(),
                    NeedsConfirmation = false,
                    HasSufficientBalance = false,
                    AlreadyContributed = false,
                    PriorAmount = null,
                    ContributorBalance = contributor.Balance
                });
            }
        }

        // Bug 4: check if contributor already contributed to this simcha
        bool alreadyContributed = false;
        decimal? priorAmount = null;
        if (parsed.Action == "contribute" && parsed.SimchaId.HasValue)
        {
            using var context = new ReactSimchaFund.Data.SimchaFundDataContext(GetConnectionString());
            var prior = context.SimchaContributions
                .FirstOrDefault(c => c.SimchaId == parsed.SimchaId.Value && c.ContributorId == contributor.Id);
            if (prior != null)
            {
                alreadyContributed = true;
                priorAmount = prior.Amount;
                parsed.Reply = $"I see you've already contributed ${prior.Amount:F2} to {parsed.SimchaName ?? "that simcha"}. Would you like to add ${parsed.Amount:F2} on top (total: ${prior.Amount + parsed.Amount:F2}), or replace your contribution with ${parsed.Amount:F2}?";
            }
        }

        // Bug 5: always require confirmation - never auto-apply even when confident
        bool needsConfirmation = true;

        return Ok(new AiParseResponse
        {
            Reply = parsed.Reply ?? "Got it!",
            Action = parsed.Action,
            SimchaId = parsed.SimchaId,
            SimchaName = parsed.SimchaName,
            Amount = parsed.Amount,
            Confidence = parsed.Confidence,
            MissingDetails = parsed.MissingDetails ?? new List<string>(),
            NeedsConfirmation = needsConfirmation,
            HasSufficientBalance = true,
            AlreadyContributed = alreadyContributed,
            PriorAmount = priorAmount,
            ContributorBalance = contributor.Balance
        });
    }

    // Phase 2: apply - writes to DB. Can be called after user confirms, or by manager override.
    [HttpPost("apply")]
    public IActionResult Apply(AiApplyRequest request)
    {
        if (request == null)
            return BadRequest("Request is required.");

        var contributorsRepo = new ContributorsRepository(GetConnectionString());
        var simchasRepo = new SimchasRepository(GetConnectionString());

        if (request.Action == "contribute")
        {
            if (!request.SimchaId.HasValue || request.SimchaId <= 0)
                return BadRequest("SimchaId is required for a contribution.");
            if (!request.Amount.HasValue || request.Amount <= 0)
                return BadRequest("Amount must be greater than zero.");

            decimal finalAmount = request.Amount.Value;

            // If addToPrior, fetch the existing contribution and add to it
            if (request.AddToPrior)
            {
                using var context = new ReactSimchaFund.Data.SimchaFundDataContext(GetConnectionString());
                var prior = context.SimchaContributions
                    .FirstOrDefault(c => c.SimchaId == request.SimchaId.Value && c.ContributorId == request.ContributorId);
                if (prior != null)
                    finalAmount = prior.Amount + request.Amount.Value;
            }

            // Use the new safe method that only touches this one contributor
            var error = simchasRepo.AddOrUpdateSingleContribution(
                request.SimchaId.Value,
                request.ContributorId,
                finalAmount);

            if (error != null)
                return BadRequest(error);

            return Ok(new AiActionResult
            {
                Success = true,
                Message = $"Contribution of ${finalAmount:F2} recorded for simcha ID {request.SimchaId}."
            });
        }
        else if (request.Action == "deposit")
        {
            if (!request.Amount.HasValue || request.Amount <= 0)
                return BadRequest("Amount must be greater than zero.");

            contributorsRepo.AddDeposit(request.ContributorId, request.Amount.Value, "WhatsApp deposit request");

            return Ok(new AiActionResult
            {
                Success = true,
                Message = $"Deposit of ${request.Amount:F2} added to account."
            });
        }

        return BadRequest("Unknown action.");
    }

    private OllamaParseResult CallOllama(string systemPrompt, string userPrompt)
    {
        var requestBody = new
        {
            model = OllamaModel,
            stream = false,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{OllamaBaseUrl}/api/chat")
        {
            Content = content
        };
        httpRequest.Headers.Add("x-course-key", OllamaCourseKey);

        var response = _httpClient.Send(httpRequest);
        var responseBody = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        if (!response.IsSuccessStatusCode)
            throw new Exception($"Ollama returned {(int)response.StatusCode}: {responseBody}");

        var ollamaResponse = JsonSerializer.Deserialize<OllamaChatResponse>(responseBody,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var messageContent = ollamaResponse?.Message?.Content
            ?? throw new Exception("Empty response from AI.");

        // Strip markdown code fences if model wrapped the JSON
        var stripped = messageContent.Trim();
        if (stripped.StartsWith("```"))
        {
            var lines = stripped.Split('\n').ToList();
            stripped = string.Join("\n", lines.Skip(1).TakeWhile(l => !l.TrimStart().StartsWith("```")));
        }

        return JsonSerializer.Deserialize<OllamaParseResult>(stripped,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new Exception("Could not parse AI response as JSON.");
    }

    private string GetConnectionString() => _configuration.GetConnectionString("ConStr");
}

// ---- Request / Response models ----

public class AiMessageRequest
{
    public int ContributorId { get; set; }
    public string PhoneNumber { get; set; }
    public string MessageText { get; set; }
}

public class AiApplyRequest
{
    public int ContributorId { get; set; }
    public string Action { get; set; }
    public int? SimchaId { get; set; }
    public decimal? Amount { get; set; }
    public bool AddToPrior { get; set; } // true = add on top of existing, false = replace
}

public class AiParseResponse
{
    public string Reply { get; set; }
    public string Action { get; set; }
    public int? SimchaId { get; set; }
    public string SimchaName { get; set; }
    public decimal? Amount { get; set; }
    public string Confidence { get; set; }
    public List<string> MissingDetails { get; set; }
    public bool NeedsConfirmation { get; set; }
    public bool HasSufficientBalance { get; set; }
    public bool AlreadyContributed { get; set; }
    public decimal? PriorAmount { get; set; }
    public decimal ContributorBalance { get; set; }
}

public class AiActionResult
{
    public bool Success { get; set; }
    public string Message { get; set; }
}

// ---- Ollama API models ----

public class OllamaChatResponse
{
    public OllamaChatMessage Message { get; set; }
}

public class OllamaChatMessage
{
    public string Role { get; set; }
    public string Content { get; set; }
}

public class OllamaParseResult
{
    [JsonPropertyName("action")]
    public string Action { get; set; }

    [JsonPropertyName("simchaId")]
    public int? SimchaId { get; set; }

    [JsonPropertyName("simchaName")]
    public string SimchaName { get; set; }

    [JsonPropertyName("amount")]
    [JsonConverter(typeof(LenientDecimalConverter))]
    public decimal? Amount { get; set; }

    [JsonPropertyName("missingDetails")]
    public List<string> MissingDetails { get; set; }

    [JsonPropertyName("confidence")]
    public string Confidence { get; set; }

    [JsonPropertyName("reply")]
    public string Reply { get; set; }
}

// Handles amount values the model may return as a string ("$10", "10.00") or number or null
public class LenientDecimalConverter : JsonConverter<decimal?>
{
    public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType == JsonTokenType.Number)
        {
            if (reader.TryGetDecimal(out var d)) return d;
            return null;
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var raw = reader.GetString() ?? "";
            var cleaned = raw.Replace("$", "").Replace(",", "").Trim();
            if (decimal.TryParse(cleaned, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                return parsed;
            return null;
        }

        reader.Skip();
        return null;
    }

    public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
    {
        if (value.HasValue) writer.WriteNumberValue(value.Value);
        else writer.WriteNullValue();
    }
}