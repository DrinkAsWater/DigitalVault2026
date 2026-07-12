# Railway build context root = backend/DigitalProject（見 Settings → Root Directory）
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY DigitalProject/DigitalProject.csproj DigitalProject/
RUN dotnet restore DigitalProject/DigitalProject.csproj

COPY DigitalProject/ DigitalProject/
RUN dotnet publish DigitalProject/DigitalProject.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "DigitalProject.dll"]
