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

پیش از ثبت commit توسط همکار، مشخصات نویسنده را در همین مخزن با مشخصات خودش تنظیم کند:

```bash
git config user.name "Your Name"
git config user.email "your-github-email@example.com"
```

## باز کردن پروژه روی ویندوز یا لینوکس

1. Unity **2022.3.62f1** را از Unity Hub نصب کنید. برای توسعهٔ اندروید، Android Build Support و SDK، NDK و OpenJDK همراه آن را نیز نصب کنید.
2. پوشهٔ `GAME DEVELOPERS/EscapeWay` را در Unity Hub باز کنید و اجازه دهید وابستگی‌ها و کش `Library` ساخته شوند.
3. صحنهٔ `Assets/EscapeWay/Scenes/Bootstrap.unity` را اجرا کنید.

کد و assetهای بازی بین ویندوز و لینوکس قابل انتقال‌اند. ابزارهای `Tools/unity.sh` و `Tools/setup_toolchain.py` مخصوص لینوکس‌اند. ابزار فعلی ساخت APK نیز در `ProjectBuilder.ConfigurePlayer` مسیر ابزارهای لینوکسی را تنظیم می‌کند و برای ساخت خودکار روی ویندوز نیاز به اصلاح دارد. در ویندوز می‌توان ابزارهای Android نصب‌شده با Unity Hub را در External Tools انتخاب و از Build Settings خود Unity استفاده کرد؛ اجرای ابزار سفارشی ساخت دوباره مسیرهای مخصوص آن را تنظیم می‌کند. اجرای واقعی پروژه روی ویندوز هنوز آزمایش نشده است.

برای بررسی checksum بستهٔ assetهای اولیه در Linux یا Git Bash ویندوز، از ریشهٔ مخزن اجرا کنید:

```bash
sha256sum -c RAHDARRO_ASSETS_SHA256SUMS.txt
```

منابع خام Blender و رسانه‌های تاریخی گزارش‌ها در مخزن نیستند و برای اجرای بازی لازم نیستند. [فهرست و ساختار پروژه](PROJECT_STRUCTURE_AND_ASSETS_FA.md) جزئیات را دارد.
