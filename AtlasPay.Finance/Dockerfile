FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY AtlasPay.Finance/*.csproj AtlasPay.Finance/
COPY AtlasPay.Finance.Application/*.csproj AtlasPay.Finance.Application/
COPY AtlasPay.Finance.Domain/*.csproj AtlasPay.Finance.Domain/
COPY AtlasPay.Finance.Infrastructure/*.csproj AtlasPay.Finance.Infrastructure/

RUN dotnet restore AtlasPay.Finance/AtlasPay.Finance.Api.csproj

COPY AtlasPay.Finance/ AtlasPay.Finance/
COPY AtlasPay.Finance.Application/ AtlasPay.Finance.Application/
COPY AtlasPay.Finance.Domain/ AtlasPay.Finance.Domain/
COPY AtlasPay.Finance.Infrastructure/ AtlasPay.Finance.Infrastructure/

RUN dotnet publish AtlasPay.Finance/AtlasPay.Finance.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "AtlasPay.Finance.Api.dll"]