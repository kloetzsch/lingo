FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Lingo.Api.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app
COPY --from=build /app ./
# Daraus baut das Frontend seinen API-Client.
COPY --from=build /src/obj/openapi/openapi.json ./
# Alpine bringt weder ICU (Unicode, Akzente) noch Zeitzonendaten mit.
RUN apk add --no-cache icu-libs icu-data-full tzdata
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Lingo.Api.dll"]
