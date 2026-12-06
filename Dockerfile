FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /app

# کپی کردن فایل پروژه و رستور کردن پکیج‌ها
COPY *.csproj ./
RUN dotnet restore

# کپی کردن بقیه فایل‌ها و پابلیش کردن
COPY . ./
RUN dotnet publish -c Release -o out

# ساخت ایمیج نهایی
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/out ./

# اجرای برنامه (اسم فایل dll باید دقیقاً با اسم پروژه‌ت یکی باشه)
ENTRYPOINT ["dotnet", "myTelegramBot.dll"]