FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/SponsorshipApp.Api/SponsorshipApp.Api.csproj", "src/SponsorshipApp.Api/"]
COPY ["src/SponsorshipApp.Application/SponsorshipApp.Application.csproj", "src/SponsorshipApp.Application/"]
COPY ["src/SponsorshipApp.Domain/SponsorshipApp.Domain.csproj", "src/SponsorshipApp.Domain/"]
COPY ["src/SponsorshipApp.Infrastructure/SponsorshipApp.Infrastructure.csproj", "src/SponsorshipApp.Infrastructure/"]
RUN dotnet restore "src/SponsorshipApp.Api/SponsorshipApp.Api.csproj"

COPY . .
WORKDIR /src/src/SponsorshipApp.Api
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "SponsorshipApp.Api.dll"]
