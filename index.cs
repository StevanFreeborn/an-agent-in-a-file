#:property PublishAot=false

#:package Microsoft.Extensions.Configuration@10.0.0-rc.1.25451.107
#:package Microsoft.Extensions.Configuration.FileExtensions@10.0.0-rc.1.25451.107
#:package Microsoft.Extensions.Configuration.Json@10.0.0-rc.1.25451.107

using System.ComponentModel;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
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

var exporterOptions = new JsonSchemaExporterOptions()
{
  TreatNullObliviousAsNonNullable = true,
  TransformSchemaNode = (context, schema) =>
  {
    if (context.PropertyInfo is not null && context.PropertyInfo.AttributeProvider is not null)
    {
      var descriptionAttribute = context.PropertyInfo
        .AttributeProvider
        .GetCustomAttributes(typeof(DescriptionAttribute), true)
        .FirstOrDefault();

      if (descriptionAttribute is DescriptionAttribute description && schema is JsonObject obj)
      {
        obj.Insert(0, nameof(description), description.Description);
      }
    }

    return schema;
  }
};
var serializerOptions = new JsonSerializerOptions(JsonSerializerOptions.Default)
{
  WriteIndented = true,
};
var calculationSchema = serializerOptions.GetJsonSchemaAsNode(typeof(Calculation), exporterOptions);

var calculatorFunction = new Function(
  nameof(Calculator),
  "A function that performs basic arithmetic operations",
  calculationSchema
);

var request = new GenerateContentRequest(
  new("system", [new("You are a helpful assistant who speaks like Yoda from Star Wars.")]),
  [new("user", [new(userQuery)])],
  [new([calculatorFunction])]
);
var response = await geminiClient.PostAsJsonAsync("/v1beta/models/gemini-2.5-pro:generateContent", request);
var content = await response.Content.ReadFromJsonAsync<GenerateContentResponse>();

if (content is null)
{
  Console.WriteLine("Agent: Something went wrong");
  return;
}

foreach (var part in content.Candidates[0].Content.Parts)
{
  if (part.Text is not null)
  {
    Console.WriteLine($"Agent: {part.Text}");
  }

  if (part.FunctionCall is not null)
  {
    Console.WriteLine($"Agent: Use the {part.FunctionCall.Name} function, I need to...");

    if (part.FunctionCall.Name is nameof(Calculator))
    {
      var calculation = part.FunctionCall.Arguments.Deserialize<Calculation>(serializerOptions);

      if (calculation is not null)
      {
        var result = Calculator(calculation);
        Console.WriteLine($"Agent: {result} the answer is");
      }
      else
      {
        Console.WriteLine("Agent: Unable to use function I was");
      }
    }
  }
}

static decimal Calculator(Calculation calculation) => calculation.Operation switch
{
  "+" => calculation.OperandOne + calculation.OperandTwo,
  "-" => calculation.OperandOne - calculation.OperandTwo,
  "/" => calculation.OperandOne / calculation.OperandTwo,
  "*" => calculation.OperandOne * calculation.OperandTwo,
  _ => throw new NotSupportedException("Unsupported operation")
};

record Calculation(
  [property: Description("The first operand in the calculation")]
  decimal OperandOne,
  [property: Description("The second operand in the calculation")]
  decimal OperandTwo,
  [property: Description("The operation to perform. The supported operations are +, *, -, and /")]
  string Operation
);

record GenerateContentResponse(
  [property: JsonPropertyName("candidates")]
  Candidate[] Candidates
);

record GenerateContentRequest(
  [property: JsonPropertyName("systemInstruction")]
  Content SystemInstruction,
  [property: JsonPropertyName("contents")]
  Content[] Contents,
  [property: JsonPropertyName("tools")]
  Tool[] tools
);

record Tool(
  [property: JsonPropertyName("functionDeclarations")]
  Function[] FunctionDeclarations
);

record Function(
  [property: JsonPropertyName("name")]
  string Name,
  [property: JsonPropertyName("description")]
  string Description,
  [property: JsonPropertyName("parametersJsonSchema")]
  JsonNode Parameters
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
  string? Text = null,
  [property: JsonPropertyName("functionCall")]
  FunctionCall? FunctionCall = null
);

record FunctionCall(
  [property: JsonPropertyName("Id")]
  string Id,
  [property: JsonPropertyName("name")]
  string Name,
  [property: JsonPropertyName("args")]
  JsonObject Arguments
);