FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/GradingSystem.Shared/GradingSystem.Shared.csproj src/GradingSystem.Shared/
COPY src/GradingWorker/GradingWorker.csproj src/GradingWorker/
RUN dotnet restore src/GradingWorker/GradingWorker.csproj

COPY src/GradingSystem.Shared/ src/GradingSystem.Shared/
COPY src/GradingWorker/ src/GradingWorker/
RUN dotnet publish src/GradingWorker/GradingWorker.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "GradingWorker.dll"]
