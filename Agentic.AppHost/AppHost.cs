var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.AgenticConsole>("agenticconsole");

builder.Build().Run();
