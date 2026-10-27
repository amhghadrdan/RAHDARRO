# دریافت، کپی و pull پروژه

تمام assetهای اجرایی و فایل‌های `.meta` همراه کد در گیت هستند. دریافت ZIP جداگانه لازم نیست و تغییرات بعدی assetها هم با `pull` دریافت می‌شوند.

## دریافت از گیت‌هاب

مخزن خصوصی است؛ حساب گیت‌هاب همکار باید به `amhghadrdan/RAHDARRO` دسترسی داشته باشد. با Git و GitHub CLI (`gh`) نصب‌شده، همکار روی دستگاه خودش وارد حساب خودش شود و پروژه را دریافت کند:

```bash
gh auth login --hostname github.com --git-protocol https --web
gh auth setup-git
gh repo clone amhghadrdan/RAHDARRO
cd RAHDARRO
```

برای به‌روز کردن نسخهٔ موجود، ترمینال را در ریشهٔ مخزن باز کنید و اجرا کنید:

```bash
git pull --ff-only
```

این فرمان هم کدها و هم assetهای ثبت‌شده را به‌روز می‌کند.

## کپی مستقیم پوشه

نسخهٔ آماده روی لپ‌تاپ صاحب پروژه اینجاست:

```text
/home/amirhossein/Desktop/RAHDARRO-github
```

**خود پوشه را کامل همراه پوشهٔ مخفی `.git` کپی کنید.** در Linux برای دیدن فایل‌های مخفی می‌توانید `Ctrl+H` بزنید. روی دستگاه همکار، در ریشهٔ پوشهٔ کپی‌شده وارد حساب خودش شود و سپس `git pull --ff-only` اجرا کند.

پوشه‌های تولیدشدهٔ `Library`، `Temp`، `Logs`، `UserSettings` و `Builds` داخل پروژه برای انتقال سورس لازم نیستند؛ هنگام کپی از Linux به Windows آن‌ها را کنار بگذارید تا کش مخصوص دستگاه جدید ساخته شود. اگر فقط خروجی اجرایی ویندوز را می‌خواهید، کل پوشهٔ `Builds/Windows` را جداگانه منتقل کنید.

پیش از ثبت commit توسط همکار، مشخصات نویسنده را در همین مخزن با مشخصات خودش تنظیم کند:

```bash
git config user.name "Your Name"
git config user.email "your-github-email@example.com"
```

## باز کردن پروژه روی ویندوز یا لینوکس

1. Unity **2022.3.62f1** را از Unity Hub نصب کنید. برای توسعهٔ اندروید، Android Build Support و SDK، NDK و OpenJDK همراه آن را نیز نصب کنید.
2. پوشهٔ `GAME DEVELOPERS/EscapeWay` را در Unity Hub باز کنید و اجازه دهید وابستگی‌ها و کش `Library` ساخته شوند.
3. صحنهٔ `Assets/EscapeWay/Scenes/Bootstrap.unity` را اجرا کنید.

برای اجرای مستقیم روی ویندوز، Python 3.11 یا جدیدتر را نصب و `Run-Windows.cmd` را در ریشهٔ مخزن اجرا کنید؛ بدون Python هم می‌توانید پروژه را در Unity Hub باز و از منوی **Escape Way → Play game** استفاده کنید. فرمان‌های آزمون و ساخت Windows و Android در [راهنمای ویندوز](WINDOWS_SETUP_FA.md) آمده‌اند. ابزار Android متناسب با نصب هر دستگاه انتخاب می‌شود.

روی Linux، فرمان `./run.sh` در ریشهٔ مخزن بازی را در Editor اجرا می‌کند؛ `./run.sh test`، `./run.sh playtest`، `./run.sh build-linux` و `./run.sh build` به‌ترتیب آزمون‌ها، خروجی Linux و خروجی Android را آماده می‌کنند. فرمان‌های قدیمی `Tools/unity.sh` نیز کار می‌کنند. [گزارش سازگاری](GAME%20DEVELOPERS/EscapeWay/Documentation/CrossPlatformSetup20261027/Validation_FA.md) آزمون‌های واقعی انجام‌شده را مشخص می‌کند.

برای بررسی checksum بستهٔ assetهای اولیه در Linux یا Git Bash ویندوز، از ریشهٔ مخزن اجرا کنید:

```bash
sha256sum -c RAHDARRO_ASSETS_SHA256SUMS.txt
```

منابع خام Blender و رسانه‌های تاریخی گزارش‌ها در مخزن نیستند و برای اجرای بازی لازم نیستند. [فهرست و ساختار پروژه](PROJECT_STRUCTURE_AND_ASSETS_FA.md) جزئیات را دارد.
