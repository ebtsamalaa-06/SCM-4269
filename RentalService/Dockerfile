FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY RentalService/RentalService.csproj RentalService/
COPY CreditsService/CreditsService.csproj CreditsService/
COPY CreditsService/Protos/ CreditsService/Protos/
RUN dotnet restore RentalService/RentalService.csproj
COPY RentalService/ RentalService/
RUN dotnet publish RentalService/RentalService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "RentalService.dll"]
