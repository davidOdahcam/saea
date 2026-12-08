FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaura só com os arquivos de projeto, para reaproveitar a camada em cache
# enquanto as dependências não mudam.
COPY Directory.Build.props Directory.Packages.props ./
COPY src/Saea.Api/Saea.Api.csproj src/Saea.Api/
COPY src/Saea.Application/Saea.Application.csproj src/Saea.Application/
COPY src/Saea.CrossCutting/Saea.CrossCutting.csproj src/Saea.CrossCutting/
COPY src/Saea.Domain/Saea.Domain.csproj src/Saea.Domain/
COPY src/Saea.Infra/Saea.Infra.csproj src/Saea.Infra/
COPY src/Saea.IoC/Saea.IoC.csproj src/Saea.IoC/
RUN dotnet restore src/Saea.Api/Saea.Api.csproj

COPY src/ src/
RUN dotnet publish src/Saea.Api/Saea.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

# curl serve apenas à verificação de saúde do contêiner.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app .

# Usuário sem privilégios criado pela imagem base.
USER $APP_UID
EXPOSE 8080

# Saudável quando a API responde e alcança o banco (/health). As migrations são
# aplicadas antes de a API começar a atender.
HEALTHCHECK --interval=10s --timeout=3s --start-period=30s --retries=5 \
    CMD curl -fsS http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "Saea.Api.dll"]
