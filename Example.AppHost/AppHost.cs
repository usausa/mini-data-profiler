var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("api", "../Example.Api/Example.Api.csproj")
    .WithExternalHttpEndpoints();

builder.Build().Run();
