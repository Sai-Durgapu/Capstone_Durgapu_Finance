FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY FinanceBillingAnalytics.sln ./
COPY src/FinanceBilling.Domain/FinanceBilling.Domain.csproj src/FinanceBilling.Domain/
COPY src/FinanceBilling.Application/FinanceBilling.Application.csproj src/FinanceBilling.Application/
COPY src/FinanceBilling.Infrastructure/FinanceBilling.Infrastructure.csproj src/FinanceBilling.Infrastructure/
COPY src/FinanceBilling.API/FinanceBilling.API.csproj src/FinanceBilling.API/
RUN dotnet restore src/FinanceBilling.API/FinanceBilling.API.csproj
COPY . .
RUN dotnet publish src/FinanceBilling.API/FinanceBilling.API.csproj -c Release -o /app/publish --no-restore

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "FinanceBilling.API.dll"]
