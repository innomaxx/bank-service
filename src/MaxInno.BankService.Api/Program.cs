
using FluentValidation;
using Microsoft.EntityFrameworkCore;

using MaxInno.BankService.Api.Web.Middlewares;
using MaxInno.BankService.Application.Infrastructure;
using MaxInno.BankService.Application.Interfaces;
using MaxInno.BankService.Application.Mapping;
using MaxInno.BankService.Application.Services;
using MaxInno.BankService.Application.Validators;
using MaxInno.BankService.Infrastructure;
using MaxInno.BankService.Infrastructure.Persistence;

WebApplicationBuilder appBuilder = WebApplication.CreateBuilder(args);

appBuilder.Services.AddControllers();
appBuilder.Services.AddOpenApi();

appBuilder.Services.AddScoped<ITransactionService, TransactionService>();
appBuilder.Services.AddScoped<IBatchIngestionService, BatchIngestionService>();
appBuilder.Services.AddScoped<IStatsService, StatsService>();
appBuilder.Services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
appBuilder.Services.AddSingleton<ITransactionMapper, TransactionMapper>();
appBuilder.Services.AddValidatorsFromAssemblyContaining<CreateTransactionCommandValidator>();

appBuilder.Services.AddInfrastructure(appBuilder.Configuration);

WebApplication app = appBuilder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwaggerUI(swaggerOptions => swaggerOptions.SwaggerEndpoint("/openapi/v1.json", "BankService API v1"));
app.MapOpenApi();

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
