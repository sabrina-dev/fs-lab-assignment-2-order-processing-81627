FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/OrderManagement/OrderManagement.Api/OrderManagement.Api.csproj", "src/OrderManagement/OrderManagement.Api/"]
COPY ["src/OrderManagement/OrderManagement.Application/OrderManagement.Application.csproj", "src/OrderManagement/OrderManagement.Application/"]
COPY ["src/OrderManagement/OrderManagement.Domain/OrderManagement.Domain.csproj", "src/OrderManagement/OrderManagement.Domain/"]
COPY ["src/OrderManagement/OrderManagement.Infrastructure/OrderManagement.Infrastructure.csproj", "src/OrderManagement/OrderManagement.Infrastructure/"]
COPY ["src/OrderManagement/OrderManagement.Contracts/OrderManagement.Contracts.csproj", "src/OrderManagement/OrderManagement.Contracts/"]

RUN dotnet restore "src/OrderManagement/OrderManagement.Api/OrderManagement.Api.csproj"

COPY . .
RUN dotnet publish "src/OrderManagement/OrderManagement.Api/OrderManagement.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "OrderManagement.Api.dll"]
