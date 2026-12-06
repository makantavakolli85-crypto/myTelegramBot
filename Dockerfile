# مرحله اول: استفاده از SDK دات‌نت 11 برای بیلد کردن پروژه
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /app

# کپی کردن فایل پروژه و رستور کردن پکیج‌ها
COPY *.csproj ./
RUN dotnet restore

# کپی کردن بقیه فایل‌ها و پابلیش کردن برنامه
COPY . ./
RUN dotnet publish -c Release -o out

# مرحله دوم: ساخت ایمیج نهایی با ASP.NET 11
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/out ./

# اجرای برنامه (اسم dll دقیقاً Bot.dll تنظیم شده)
ENTRYPOINT ["dotnet", "Bot.dll"]