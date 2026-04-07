FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Shipping/Shipping.Service/Shipping.Service.csproj", "src/Shipping/Shipping.Service/"]
COPY ["src/OrderManagement/OrderManagement.Contracts/OrderManagement.Contracts.csproj", "src/OrderManagement/OrderManagement.Contracts/"]

RUN dotnet restore "src/Shipping/Shipping.Service/Shipping.Service.csproj"

COPY . .
RUN dotnet publish "src/Shipping/Shipping.Service/Shipping.Service.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Shipping.Service.dll"]
