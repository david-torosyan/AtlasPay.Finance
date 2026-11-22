
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY AtlasPay.Finance.Worker/*.csproj AtlasPay.Finance.Worker/
COPY AtlasPay.Finance.Application/*.csproj AtlasPay.Finance.Application/
COPY AtlasPay.Finance.Infrastructure/*.csproj AtlasPay.Finance.Infrastructure/
COPY AtlasPay.Finance.Domain/*.csproj AtlasPay.Finance.Domain/

RUN dotnet restore AtlasPay.Finance.Worker/AtlasPay.Finance.Worker.csproj

COPY AtlasPay.Finance.Worker/ AtlasPay.Finance.Worker/
COPY AtlasPay.Finance.Application/ AtlasPay.Finance.Application/
COPY AtlasPay.Finance.Infrastructure/ AtlasPay.Finance.Infrastructure/
COPY AtlasPay.Finance.Domain/ AtlasPay.Finance.Domain/

RUN dotnet publish AtlasPay.Finance.Worker/AtlasPay.Finance.Worker.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "AtlasPay.Finance.Worker.dll"]
