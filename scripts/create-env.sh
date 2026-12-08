#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

if [ -e .env ]; then
    echo "O arquivo .env já existe; nada foi alterado." >&2
    exit 1
fi

# A senha do SQL Server precisa de maiúsculas, minúsculas, números e símbolos:
# o sufixo garante as quatro categorias. O \r sai do openssl do Git Bash (Windows).
password="$(openssl rand -base64 24 | tr -d '/+=\r\n')Aa1!"
key="$(openssl rand -base64 48 | tr -d '\r\n')"

sed -e "s|^MSSQL_SA_PASSWORD=.*|MSSQL_SA_PASSWORD=${password}|" \
    -e "s|^JWT_SECRET_KEY=.*|JWT_SECRET_KEY=${key}|" \
    .env.example > .env

echo "Arquivo .env criado com segredos aleatórios."
