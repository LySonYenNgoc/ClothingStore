# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ClothingStore.csproj", "./"]
RUN dotnet restore "ClothingStore.csproj"
COPY . .
WORKDIR "/src/"
RUN dotnet build "ClothingStore.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ClothingStore.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Expose ports for web traffic
EXPOSE 80
EXPOSE 443

# Health Check
HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
  CMD curl -f http://localhost:80/health/live || exit 1

ENTRYPOINT ["dotnet", "ClothingStore.dll"]
