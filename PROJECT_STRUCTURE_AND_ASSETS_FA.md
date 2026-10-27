# ساختار پروژه و assetها — RAHDARRO

همهٔ کدها و assetهای اجرایی پروژه در گیت هستند. پوشهٔ `Assets` شامل 799 فایل با حجم مجموع 127,547,455 بایت است؛ همهٔ منابع هنری پروژهٔ اولیه و کدهای به‌روز Windows/Linux را دارد. فایل‌های پروژه بدون کش Unity و خروجی‌های ساخت حدود 135 مگابایت‌اند؛ اندازهٔ پوشهٔ محلی با اطلاعات گیت بیشتر می‌شود و پس از import در Unity نیز افزایش پیدا می‌کند.

```text
RAHDARRO/
├── README.md
├── PROJECT_STRUCTURE_AND_ASSETS_FA.md
├── COPY_AND_PULL_FA.md
├── WINDOWS_SETUP_FA.md
├── Run-Windows.cmd
├── run.sh
├── ASSET_MANIFEST.json
├── RAHDARRO_ASSETS_SHA256SUMS.txt
└── GAME DEVELOPERS/
    ├── README.md
    └── EscapeWay/
        ├── Assets/
        │   ├── EscapeWay/
        │   │   ├── Scripts/          کد منطق، نمایش، ابزار و زیرساخت
        │   │   ├── Tests/            آزمون‌های Editor و PlayMode
        │   │   ├── Scenes/           صحنه‌ها
        │   │   ├── Prefabs/          اشیای آماده و اتصال‌ها
        │   │   ├── Settings/         تنظیمات و کاتالوگ‌های بازی
        │   │   ├── Art/              مدل‌ها، تصاویر، فونت‌ها و متریال‌ها؛ در گیت
        │   │   ├── Audio/            صداها؛ در گیت
        │   │   └── Resources/        منابع رابط؛ در گیت
        │   ├── ThirdParty/RTLTMPro/  کد و مجوز
        │   └── TextMesh Pro/         shaderها و تمام منابع نمایشی؛ در گیت
        ├── Packages/                 وابستگی‌های Unity
        ├── ProjectSettings/          تنظیمات Unity
        ├── Tools/                    ابزارهای Python، Bash و C#
        ├── Documentation/            گزارش‌های متنی؛ رسانه‌های تاریخی جداگانه
        └── README.md
```

## دریافت پروژهٔ کامل

مخزن خصوصی است و همکار باید با حساب خودش به آن دسترسی داشته باشد. با clone مخزن یا `git pull --ff-only` در نسخهٔ موجود، کد و تمام assetهای اجرایی دریافت می‌شوند. دیگر نیازی به ZIP جداگانه نیست. سپس پوشهٔ `GAME DEVELOPERS/EscapeWay` را با Unity **2022.3.62f1** باز کنید و صحنهٔ `Assets/EscapeWay/Scenes/Bootstrap.unity` را اجرا کنید.

می‌توانید پوشهٔ محلی `/home/amirhossein/Desktop/RAHDARRO-github` را هم کامل همراه پوشهٔ مخفی `.git` کپی کنید. [راهنمای دریافت، کپی و pull](COPY_AND_PULL_FA.md) مراحل ورود و نکات ویندوز را توضیح می‌دهد.

## موجودی و صحت فایل‌ها

بخش `publishedProjectFiles` در `ASSET_MANIFEST.json` مسیر، اندازه و SHA-256 فایل‌های پروژهٔ منتشرشده را دارد. فایل‌های `.meta` همراه منابعشان در گیت نگه داشته می‌شوند تا GUIDها و اتصال صحنه‌ها حفظ شوند.

برای بررسی همان 384 فایل asset و متادیتایی که قبلاً جداگانه تحویل داده می‌شدند، در Linux یا Git Bash ویندوز از ریشهٔ مخزن اجرا کنید:

```bash
sha256sum -c RAHDARRO_ASSETS_SHA256SUMS.txt
```

بستهٔ محلی قبلی `rahdarro/Builds/RAHDARRO-Assets-Offline.zip` صرفاً نسخهٔ جایگزین برای انتقال آفلاین است؛ برای clone و اجرای پروژه به آن نیازی نیست.

## فایل‌های خارج از مخزن

کش‌های `Library`، فایل‌های موقت، SDKها، خروجی‌های APK و فایل‌های خصوصی در گیت نیستند. Unity کش مورد نیازش را روی دستگاه هر توسعه‌دهنده می‌سازد و وابستگی‌های `Packages` را دریافت می‌کند.

منابع خام اولیه و رسانه‌های تاریخی گزارش‌ها برای اجرای بازی لازم نیستند و در `optionalLocalFilesNotInRepository` فهرست شده‌اند:

| مسیر در پروژهٔ اصلی | محتوا |
| --- | --- |
| `SourceAssets/` | مدل‌های خام، آرشیوها و فایل‌های اصلی Blender |
| `help-asswt/` | منابع اولیهٔ دریافتی |
| `Documentation/`، فایل‌های رسانه‌ای | تصاویر، ویدئوها و PDFهای گزارش‌ها؛ متن گزارش‌ها در گیت است |

این منابع خام و رسانه‌های اختیاری حدود 1.69 گیگابایت‌اند و داخل پوشهٔ آمادهٔ کپی نیستند. لینک رسانه‌های حذف‌شده در بعضی گزارش‌های تاریخی به فایل محلی اصلی نیاز دارد. منابع اجرایی تبدیل‌شدهٔ بازی به‌طور کامل در `Assets` موجودند.

ابزارهای اجرا و ساخت برای Windows و Linux آماده شده‌اند. پروژهٔ همین مخزن روی Linux اجرا و آزمایش شده و خروجی Windows 64-bit نیز ساخته شده است؛ اجرای بومی روی Windows هنوز انجام نشده است. [گزارش اجرای واقعی و آزمون‌ها](GAME%20DEVELOPERS/EscapeWay/Documentation/CrossPlatformSetup20261027/Validation_FA.md) نتیجه‌ها و تصاویر را دارد. [راهنمای ویندوز](WINDOWS_SETUP_FA.md) روش نصب و اجرا را توضیح می‌دهد.
