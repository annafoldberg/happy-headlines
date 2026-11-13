# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:478b9038d187e5b5c29bfa8173ded5d29e864b5ad06102a12106380ee01e2e49 AS build
WORKDIR /src

# Copy and restore project file for caching
COPY ./CommentService/CommentService.csproj ./CommentService/
COPY ./Monitoring/Monitoring.csproj ./Monitoring/
RUN dotnet restore ./CommentService/CommentService.csproj

# Copy remaining relevant source
COPY ./CommentService/ ./CommentService/
COPY ./Monitoring/ ./Monitoring/

# Build and publish release
WORKDIR /src/CommentService
RUN dotnet publish -c Release -o /out

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "CommentService.dll"]