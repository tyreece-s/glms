FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY GLMS.Web/GLMS.Web.csproj GLMS.Web/
RUN dotnet restore GLMS.Web/GLMS.Web.csproj
COPY GLMS.Web/ GLMS.Web/
RUN dotnet publish GLMS.Web/GLMS.Web.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8081
ENTRYPOINT ["dotnet", "GLMS.Web.dll"]
