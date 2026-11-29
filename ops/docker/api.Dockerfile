# syntax=docker/dockerfile:1.7

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]
COPY ["global.json", "."]
COPY ["nuget.config", "."]
COPY ["src/Shared/LP.SharedKernel/LP.SharedKernel.csproj", "src/Shared/LP.SharedKernel/"]
COPY ["src/Shared/LP.SharedKernel.Validation/LP.SharedKernel.Validation.csproj", "src/Shared/LP.SharedKernel.Validation/"]
COPY ["src/Backend/Domain/LP.Domain/LP.Domain.csproj", "src/Backend/Domain/LP.Domain/"]
COPY ["src/Backend/Application/LP.Application/LP.Application.csproj", "src/Backend/Application/LP.Application/"]
COPY ["src/Backend/Infrastructure/LP.Infrastructure/LP.Infrastructure.csproj", "src/Backend/Infrastructure/LP.Infrastructure/"]
COPY ["src/Backend/Persistence/LP.Persistence/LP.Persistence.csproj", "src/Backend/Persistence/LP.Persistence/"]
COPY ["src/Backend/Api/LP.Api/LP.Api.csproj", "src/Backend/Api/LP.Api/"]

RUN dotnet restore "src/Backend/Api/LP.Api/LP.Api.csproj"

COPY ["src/Shared/", "src/Shared/"]
COPY ["src/Backend/", "src/Backend/"]

RUN dotnet publish "src/Backend/Api/LP.Api/LP.Api.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    -p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "LP.Api.dll"]
