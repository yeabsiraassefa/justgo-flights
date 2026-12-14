FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src
COPY . .

ARG PROJECT

RUN dotnet publish "$PROJECT" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app
COPY --from=build /app/publish .

ARG DLL
ENV APP_DLL=$DLL

ENTRYPOINT ["sh", "-c", "exec dotnet \"$APP_DLL\""]
