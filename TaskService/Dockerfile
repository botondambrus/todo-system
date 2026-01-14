FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src/TaskService
COPY TaskService/TaskService.csproj .
RUN dotnet restore
COPY TaskService/ .
RUN dotnet publish -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 5001
ENTRYPOINT ["dotnet", "TaskService.dll"]
