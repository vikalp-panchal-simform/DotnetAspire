var builder = DistributedApplication.CreateBuilder(args);

var ordersDb = builder.AddPostgres("postgres")
    .WithDataVolume("orders-data")
    .AddDatabase("ordersdb");

var orderService = builder.AddDotnetProject("orderservice", "../OrderDemo.OrderService/OrderDemo.OrderService.csproj")
    .WithReference(ordersDb)
    .WaitFor(ordersDb)
    .WithHttpHealthCheck("/health");

builder.AddDotnetProject("web", "../OrderDemo.Web/OrderDemo.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(orderService)
    .WaitFor(orderService)
    .WithHttpHealthCheck("/health");

builder.Build().Run();
