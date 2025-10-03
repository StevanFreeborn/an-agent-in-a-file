#:package Microsoft.Extensions.Configuration@10.0.0-rc.1.25451.107
#:package Microsoft.Extensions.Configuration.FileExtensions@10.0.0-rc.1.25451.107
#:package Microsoft.Extensions.Configuration.Json@10.0.0-rc.1.25451.107

using Microsoft.Extensions.Configuration;

var apiKey = new ConfigurationBuilder()
  .SetBasePath(Directory.GetCurrentDirectory())
  .AddJsonFile("appsettings.json", optional: false)
  .Build()["Gemini:ApiKey"];

Console.WriteLine($"Agent: Hello there!");