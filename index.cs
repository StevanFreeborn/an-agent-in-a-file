#:property PublishAot=false

#:package Microsoft.Extensions.Configuration@10.0.0-rc.1.25451.107
#:package Microsoft.Extensions.Configuration.FileExtensions@10.0.0-rc.1.25451.107
#:package Microsoft.Extensions.Configuration.Json@10.0.0-rc.1.25451.107

using System.Net.Http.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.Configuration;

var apiKey = new ConfigurationBuilder()
  .SetBasePath(Directory.GetCurrentDirectory())
  .AddJsonFile("appsettings.json", optional: false)
  .Build()["Gemini:ApiKey"];

var geminiClient = new HttpClient()
{
  BaseAddress = new Uri("https://generativelanguage.googleapis.com"),
};

geminiClient.DefaultRequestHeaders.Add("x-goog-api-key", apiKey);

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Agent: How can I help you?");

Console.ResetColor();
Console.Write(" User: ");
var userQuery = Console.ReadLine() ?? "";

var request = new GenerateContentRequest(
  new("system", [new("You are a helpful assistant who speaks like Yoda from Star Wars.")]),
  [new("user", [new(userQuery)])]
);
var response = await geminiClient.PostAsJsonAsync("/v1beta/models/gemini-2.5-pro:generateContent", request);
var content = await response.Content.ReadFromJsonAsync<GenerateContentResponse>();

Console.WriteLine($"Agent: {content?.Candidates[0].Content.Parts[0].Text}");

record GenerateContentResponse(
  [property: JsonPropertyName("candidates")]
  Candidate[] Candidates
);

record GenerateContentRequest(
  [property: JsonPropertyName("systemInstruction")]
  Content SystemInstruction,
  [property: JsonPropertyName("contents")]
  Content[] Contents
);


record Candidate(
  [property: JsonPropertyName("content")]
  Content Content
);

record Content(
  [property: JsonPropertyName("role")]
  string Role,
  [property: JsonPropertyName("parts")]
  Part[] Parts
);

record Part(
  [property: JsonPropertyName("text")]
  string Text
);