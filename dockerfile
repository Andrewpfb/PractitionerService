FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src


COPY ["PractitionerService.Api/PractitionerService.Api.csproj", "PractitionerService.Api/"]
COPY ["PractitionerService.Application/PractitionerService.Application.csproj", "PractitionerService.Application/"]
COPY ["PractitionerService.Domain/PractitionerService.Domain.csproj", "PractitionerService.Domain/"]
COPY ["PractitionerService.Infrastructure/PractitionerService.Infrastructure.csproj", "PractitionerService.Infrastructure/"]
RUN dotnet restore "PractitionerService.Api/PractitionerService.Api.csproj"


COPY . .
WORKDIR "/src/PractitionerService.Api"
RUN dotnet publish "PractitionerService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PractitionerService.Api.dll"]
