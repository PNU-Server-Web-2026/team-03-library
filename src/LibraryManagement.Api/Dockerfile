# Build context should be the repository root:
#   docker build -f src/LibraryManagement.Api/Dockerfile -t library-api .
# Run:
#   docker run --rm -p 8080:8080 -e ConnectionStrings__Default="Host=host.docker.internal;Port=5432;Database=library;Username=postgres;Password=postgres" library-api

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore in a separate layer (csproj + props files only).
COPY Directory.Build.props Directory.Packages.props LibraryManagement.sln ./
COPY src/LibraryManagement.Api/LibraryManagement.Api.csproj src/LibraryManagement.Api/
RUN dotnet restore src/LibraryManagement.Api/LibraryManagement.Api.csproj

COPY src/ src/
COPY .config/ .config/

FROM build AS publish
RUN dotnet publish src/LibraryManagement.Api/LibraryManagement.Api.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=publish /app .
USER app
ENTRYPOINT ["dotnet", "LibraryManagement.Api.dll"]
