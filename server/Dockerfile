FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY server server
COPY unity/Assets/Scripts/Sim unity/Assets/Scripts/Sim
COPY unity/Assets/Resources/Maps unity/Assets/Resources/Maps
COPY unity/Assets/StreamingAssets/Maps unity/Assets/StreamingAssets/Maps
RUN dotnet publish server/server.csproj -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_URLS=http://+:8080 DATA_DIR=/data WEB_DIR=/web TRUST_PROXY=1
EXPOSE 8080
ENTRYPOINT ["dotnet", "darace.dll"]
