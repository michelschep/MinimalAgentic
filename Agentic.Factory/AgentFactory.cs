using System.ClientModel;
using System.ClientModel.Primitives;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using A2A;
using Azure.AI.OpenAI;
using Azure.AI.Projects;
using Azure.AI.Projects.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using OpenAI.Responses;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
#pragma warning disable KMEXP00

namespace Agentic.Factory;
#pragma warning disable CA2252
#pragma warning disable CA2252

public static class AgentFactory
{
    private const string DefaultFoundry = "TODO name foundry";
    private const string DefaultDeployment = "TODO name default deployment";

    const string SourceName = "OpenTelemetryAspire.ConsoleApp";

    public static ILoggerFactory LoggerFactory { get; set; } 

    public static async Task<AIAgent> CreateNamedAgentAsync(string name)
    {
        switch (name)
        {
            case "football news agent":
                return CreateMafAgent("football news agent", "Agent is an football news expert", 
"""
Je bent een voetbal nieuws expert. Gebruik het internet om het laatste nieuws te zoeken
en de vragensteller een professioneel antwoord te geven!
""", [new HostedWebSearchTool()]);
        }

        throw new Exception("Unknown agent: " + name);
    }

    public static AIAgent CreateMafAgent(string name, string description, string instructions, List<AITool>? tools = null)
    {
#pragma warning disable OPENAI001
        //ChatClient chatClient = CreateChatClient(); // Bij deze client werkt web search niet
        ResponsesClient chatClient = CreateOpenAIResponseClient(); // Bij deze chatClient werkt web search
        
        IChatClient ichatClient = chatClient
            .AsIChatClient()
            .AsBuilder()
            .UseOpenTelemetry(sourceName: SourceName, configure: client =>
            {
                client.EnableSensitiveData = true;
            })
            .UseLogging(LoggerFactory)
            .Build();

        var aiAgentOptions = new ChatClientAgentOptions
        {
            Name = name,
            Description = description,

            ChatHistoryProviderFactory = (ctx, ct) => new ValueTask<ChatHistoryProvider>(new InMemoryChatHistoryProvider(ctx.SerializedState, ctx.JsonSerializerOptions)
                .WithAIContextProviderMessageRemoval()),
            
            ChatOptions = new()
            {
                Instructions = instructions,
                MaxOutputTokens = 8000,
                Temperature = 0.3f,
                Tools = tools,
                ToolMode = new AutoChatToolMode(), 
                ResponseFormat = new ChatResponseFormatText(), 

                AllowMultipleToolCalls = true,
                RawRepresentationFactory = _ => new CreateResponseOptions()
                {
                    StoredOutputEnabled = false,
                },
            }
        };

#pragma warning restore OPENAI001

        AIAgent agent = ichatClient
            .AsAIAgent(aiAgentOptions)
            .AsBuilder()
            .UseOpenTelemetry(sourceName: SourceName, configure: (cfg) => { cfg.EnableSensitiveData = true; })
            .UseLogging(LoggerFactory) 
            .Build();
        return agent;
    }

    public static AzureOpenAIClient CreateOpenAIClient(string foundry = DefaultFoundry)
    {
        AzureOpenAIClient azureOpenAiClient = new AzureOpenAIClient(
            new Uri($"https://{foundry}.openai.azure.com/"),
            new AzureCliCredential(), new AzureOpenAIClientOptions
            {
                MessageLoggingPolicy = new MessageLoggingPolicy(new ClientLoggingOptions
                {
                    EnableLogging = true,
                    EnableMessageContentLogging = true,
                    EnableMessageLogging = true,
                    LoggerFactory = LoggerFactory
                })
            });

        return azureOpenAiClient;
    }

    public static ChatClient CreateChatClient(string foundry = DefaultFoundry, string deployment = DefaultDeployment)
    {
        var azureOpenAiClient = CreateOpenAIClient(foundry);

        ChatClient chatClient = azureOpenAiClient
            .GetChatClient(deployment);

        return chatClient;
    }
    
    [Experimental("OPENAI001")]
    public static ResponsesClient CreateOpenAIResponseClient(string foundry = DefaultFoundry, string deployment = DefaultDeployment)
    {
        var azureOpenAiClient = CreateOpenAIClient(foundry);

        ResponsesClient chatClient = azureOpenAiClient
            .GetResponsesClient(deployment);

        return chatClient;
    }
}