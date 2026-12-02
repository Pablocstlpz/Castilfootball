# API de CastilFootball (.NET 10). Imágenes multiarquitectura: funcionan en x64 y ARM64.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Backend-CSharp.csproj ./
RUN dotnet restore Backend-CSharp.csproj
COPY . .
RUN dotnet publish Backend-CSharp.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# las imágenes de .NET 10 escuchan en el 8080 y ejecutan como usuario sin privilegios
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "Backend-CSharp.dll"]
