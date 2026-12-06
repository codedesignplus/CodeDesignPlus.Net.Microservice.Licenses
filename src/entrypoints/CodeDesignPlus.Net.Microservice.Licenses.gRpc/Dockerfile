#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS base
USER app
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
# Install clang/zlib1g-dev dependencies for publishing to native
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
    clang zlib1g-dev \
    && apt-get clean

ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["nuget.config", "nuget.config"]
COPY ["src/domain/CodeDesignPlus.Net.Microservice.Licenses.Application/CodeDesignPlus.Net.Microservice.Licenses.Application.csproj", "domain/CodeDesignPlus.Net.Microservice.Licenses.Application/"]
COPY ["src/domain/CodeDesignPlus.Net.Microservice.Licenses.Domain/CodeDesignPlus.Net.Microservice.Licenses.Domain.csproj", "domain/CodeDesignPlus.Net.Microservice.Licenses.Domain/"]
COPY ["src/domain/CodeDesignPlus.Net.Microservice.Licenses.Infrastructure/CodeDesignPlus.Net.Microservice.Licenses.Infrastructure.csproj", "domain/CodeDesignPlus.Net.Microservice.Licenses.Infrastructure/"]
COPY ["src/entrypoints/CodeDesignPlus.Net.Microservice.Licenses.gRpc/CodeDesignPlus.Net.Microservice.Licenses.gRpc.csproj", "entrypoints/CodeDesignPlus.Net.Microservice.Licenses.gRpc/"]
RUN dotnet restore "./entrypoints/CodeDesignPlus.Net.Microservice.Licenses.gRpc/CodeDesignPlus.Net.Microservice.Licenses.gRpc.csproj"
COPY ["src/domain/", "domain/"]
COPY ["src/entrypoints/CodeDesignPlus.Net.Microservice.Licenses.gRpc/", "entrypoints/CodeDesignPlus.Net.Microservice.Licenses.gRpc/"]

WORKDIR "/src/entrypoints/CodeDesignPlus.Net.Microservice.Licenses.gRpc"
RUN dotnet build "./CodeDesignPlus.Net.Microservice.Licenses.gRpc.csproj" -c "$BUILD_CONFIGURATION" -o /app/build

FROM build AS publish
WORKDIR /src
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./entrypoints/CodeDesignPlus.Net.Microservice.Licenses.gRpc/CodeDesignPlus.Net.Microservice.Licenses.gRpc.csproj" \
    -c "$BUILD_CONFIGURATION" \
    -o /app/publish /p:UseAppHost=true

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
USER app
WORKDIR /app
EXPOSE 8080
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CodeDesignPlus.Net.Microservice.Licenses.gRpc.dll"]