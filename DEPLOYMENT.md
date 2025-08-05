# 🚀 Deployment Guide

## Local Development

```bash
# Prerequisites: .NET 6.0+ SDK
dotnet run
# Access: http://localhost:5000
```

## Production Deployment Options

### 1. **Azure App Service**
```bash
dotnet publish -c Release -o ./publish
# Deploy ./publish folder to Azure App Service
```

### 2. **Docker Container**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:6.0
WORKDIR /app
COPY ./publish .
EXPOSE 80
ENTRYPOINT ["dotnet", "SnackVotingApp.dll"]
```

### 3. **IIS Server**
```bash
dotnet publish -c Release
# Deploy to IIS with ASP.NET Core Module
```

## Environment Configuration

**Required:**
- .NET 6.0+ Runtime
- SQLite support (included)

**Optional:**
- Custom domain configuration
- SSL certificate setup
- Load balancer configuration

## Database

- **Type**: SQLite (file-based)
- **Location**: `snacks.db` (auto-created)
- **Migration**: Automatic on startup
- **Backup**: Copy `snacks.db` file

## Static Files

- **Images**: 5 Nova Canvas generated JPEGs (~2.2MB total)
- **Assets**: CSS, JS, HTML served from `wwwroot/`
- **CDN**: Font Awesome icons from CDN

## Performance Considerations

- **Concurrent Users**: 100+ (SQLite limitation)
- **Memory**: ~50MB baseline
- **Storage**: ~10MB including database
- **Bandwidth**: ~2.5MB initial load

---

**Ready for deployment!** 🎯
