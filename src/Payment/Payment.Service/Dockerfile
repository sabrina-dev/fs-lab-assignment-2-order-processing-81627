FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Payment/Payment.Service/Payment.Service.csproj", "src/Payment/Payment.Service/"]
COPY ["src/OrderManagement/OrderManagement.Contracts/OrderManagement.Contracts.csproj", "src/OrderManagement/OrderManagement.Contracts/"]

RUN dotnet restore "src/Payment/Payment.Service/Payment.Service.csproj"

COPY . .
RUN dotnet publish "src/Payment/Payment.Service/Payment.Service.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Payment.Service.dll"]
