FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/GradingSystem.Shared/GradingSystem.Shared.csproj src/GradingSystem.Shared/
COPY src/SubmissionApi/SubmissionApi.csproj src/SubmissionApi/
RUN dotnet restore src/SubmissionApi/SubmissionApi.csproj

COPY src/GradingSystem.Shared/ src/GradingSystem.Shared/
COPY src/SubmissionApi/ src/SubmissionApi/
RUN dotnet publish src/SubmissionApi/SubmissionApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "SubmissionApi.dll"]
