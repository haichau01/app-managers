# syntax=docker/dockerfile:1
# Một image cho cả máy ở tiệm và VPS (mục 16.4). Build ở thư mục gốc repo:
#   docker build -t app-managers .
# Thẻ image chỉ ghim bản chính (10.0, 22) để build lại là nhận bản vá bảo mật.

# Hai bước build chạy bằng CPU của máy build: kết quả dùng chung cho x86-64 và ARM,
# còn SDK .NET không chạy ổn định khi giả lập CPU khác.

# 1. Build React
FROM --platform=$BUILDPLATFORM node:22-alpine AS frontend
WORKDIR /src/frontend
COPY frontend/package.json frontend/package-lock.json ./
# Không chạy script cài đặt của gói: gói bị chèn mã độc không chạy được lúc build
RUN npm ci --ignore-scripts
COPY frontend/ ./
RUN npm run build

# 2. Build backend
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
# .editorconfig chứa cấu hình analyzer (mức lỗi, code sinh của migration): thiếu thì build trong image khác build trên máy
COPY global.json nuget.config .editorconfig ./
COPY backend/Directory.Build.props backend/Directory.Packages.props backend/BannedSymbols.txt backend/
COPY backend/src/ backend/src/
# Chế độ khoá: gói khác packages.lock.json thì dừng, không lặng lẽ lấy bản khác
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet restore backend/src/AppManagers.Host/AppManagers.Host.csproj --locked-mode
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet publish backend/src/AppManagers.Host/AppManagers.Host.csproj \
      --configuration Release --no-restore --output /app

# 3. Chạy
# Image ASP.NET (Ubuntu) có sẵn ICU và tzdata: cần cho bỏ dấu tiếng Việt và múi giờ
# Asia/Ho_Chi_Minh. Không đổi múi giờ của container:
# app lưu giờ UTC và tự chia ngày theo Asia/Ho_Chi_Minh.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
# gpg mã hoá bản sao lưu cấp cao nhất tải về (mục 16.5)
RUN apt-get update \
    && apt-get install -y --no-install-recommends gpg \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/frontend/dist ./wwwroot
# Người dùng không phải root, có sẵn trong image
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "AppManagers.Host.dll"]
