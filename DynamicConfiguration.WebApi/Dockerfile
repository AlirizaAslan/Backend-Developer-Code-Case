# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj and restore as distinct layers
COPY *.sln ./
COPY "DynamicConfiguration.Core/DynamicConfiguration.Core.csproj" "DynamicConfiguration.Core/"
COPY "DynamicConfiguration.WebApi/DynamicConfiguration.WebApi.csproj" "DynamicConfiguration.WebApi/"
RUN dotnet restore "DynamicConfiguration.WebApi/DynamicConfiguration.WebApi.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/DynamicConfiguration.WebApi"
RUN dotnet build "DynamicConfiguration.WebApi.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "DynamicConfiguration.WebApi.csproj" -c Release -o /app/publish

# Final image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Set environment variables
ENV ASPNETCORE_URLS=http://+:80

# Expose port
EXPOSE 80

# Start the application
ENTRYPOINT ["dotnet", "DynamicConfiguration.WebApi.dll"]