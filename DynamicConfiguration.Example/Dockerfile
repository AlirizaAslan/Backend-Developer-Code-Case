# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj and restore as distinct layers
COPY *.sln ./
COPY "DynamicConfiguration.Core/DynamicConfiguration.Core.csproj" "DynamicConfiguration.Core/"
COPY "DynamicConfiguration.Example/DynamicConfiguration.Example.csproj" "DynamicConfiguration.Example/"
RUN dotnet restore "DynamicConfiguration.Example/DynamicConfiguration.Example.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/DynamicConfiguration.Example"
RUN dotnet build "DynamicConfiguration.Example.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "DynamicConfiguration.Example.csproj" -c Release -o /app/publish

# Final image
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DynamicConfiguration.Example.dll"]