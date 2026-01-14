FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src/WorkerService
COPY WorkerService/WorkerService.csproj .
RUN dotnet restore
COPY WorkerService/ .
RUN dotnet publish -c Release -o /app

FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "WorkerService.dll"]
