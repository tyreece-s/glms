FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY GLMS.API/GLMS.API.csproj GLMS.API/
RUN dotnet restore GLMS.API/GLMS.API.csproj
COPY GLMS.API/ GLMS.API/
RUN dotnet publish GLMS.API/GLMS.API.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
COPY GLMS.API/uploads/seed/ uploads/seed/
RUN mkdir -p uploads/contracts
EXPOSE 8080
ENTRYPOINT ["dotnet", "GLMS.API.dll"]
