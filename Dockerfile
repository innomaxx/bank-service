FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/MaxInno.BankService.Api/MaxInno.BankService.Api.csproj", "src/MaxInno.BankService.Api/"]
COPY ["src/MaxInno.BankService.Application/MaxInno.BankService.Application.csproj", "src/MaxInno.BankService.Application/"]
COPY ["src/MaxInno.BankService.Infrastructure/MaxInno.BankService.Infrastructure.csproj", "src/MaxInno.BankService.Infrastructure/"]

RUN dotnet restore "src/MaxInno.BankService.Api/MaxInno.BankService.Api.csproj"

COPY . .

RUN dotnet publish "src/MaxInno.BankService.Api/MaxInno.BankService.Api.csproj" \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "MaxInno.BankService.Api.dll"]
