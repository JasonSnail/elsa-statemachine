FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ElsaStateMachine.Host/ElsaStateMachine.Host.vbproj", "ElsaStateMachine.Host/"]
COPY ["ElsaStateMachine.Core/ElsaStateMachine.Core.csproj", "ElsaStateMachine.Core/"]
COPY ["ElsaStateMachine.Workflows/ElsaStateMachine.Workflows.csproj", "ElsaStateMachine.Workflows/"]
RUN dotnet restore "ElsaStateMachine.Host/ElsaStateMachine.Host.vbproj"
COPY . .
WORKDIR "/src/ElsaStateMachine.Host"
RUN dotnet build "ElsaStateMachine.Host.vbproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ElsaStateMachine.Host.vbproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ElsaStateMachine.Host.dll"]
