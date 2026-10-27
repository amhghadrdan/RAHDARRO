# ساختار پروژه و assetها — RAHDARRO

این مخزن تصویری از فایل‌های فعلی پروژه، شامل تغییرات ذخیره‌شده و commit‌نشده است. تاریخچهٔ سنگین مخزن محلی منتقل نشده است. پروژهٔ اصلی در دستگاه صاحب پروژه بدون جابه‌جایی یا حذف باقی مانده است.

```text
RAHDARRO/
├── README.md
├── PROJECT_STRUCTURE_AND_ASSETS_FA.md
├── COPY_AND_PULL_FA.md
├── ASSET_MANIFEST.json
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
        │   │   ├── Art/              ارسال جداگانه
        │   │   ├── Audio/            ارسال جداگانه
        │   │   └── Resources/        تصاویر رابط؛ ارسال جداگانه
        │   ├── ThirdParty/RTLTMPro/  کد و مجوز
        │   └── TextMesh Pro/         shaderها در گیت؛ منابع نمایشی جداگانه
        ├── Packages/                 وابستگی‌های Unity
        ├── ProjectSettings/          تنظیمات Unity
        ├── Tools/                    ابزارهای Python، Bash و C#
        ├── Documentation/            گزارش‌های متنی؛ رسانه‌ها جداگانه
        └── README.md
```

## فایل آمادهٔ ارسال دستی

بستهٔ **`RAHDARRO-Assets-Offline.zip`** در دستگاه صاحب پروژه در مسیر زیر قرار دارد؛ این فایل وارد گیت نمی‌شود:

```text
/home/amirhossein/Desktop/rahdarro/Builds/RAHDARRO-Assets-Offline.zip
```

این بسته 384 فایل به حجم بازشدهٔ 118.41 MiB دارد و شامل همهٔ منابع اجرایی حذف‌شده از گیت و فایل‌های `.meta` مربوط به آن‌هاست. حجم ZIP برابر 100.30 MiB است.

SHA-256 بسته:

```text
1cfe2f09012732f22b0f13b24d742229fd67e5df45dd6bf0924c0890760f8da8
```

## کپی مستقیم پوشهٔ آماده

assetهای اجرایی در نسخهٔ محلی `/home/amirhossein/Desktop/RAHDARRO-github` قرار گرفته‌اند. می‌توانید همین پوشه را کامل همراه `.git` کپی کنید تا همکار هم منابع بازی را داشته باشد و هم بتواند کدها را `pull` کند. مراحل دقیق در [راهنمای کپی و pull](COPY_AND_PULL_FA.md) آمده است.

## راه‌اندازی برای همکار پس از clone تازه

1. مخزن را clone کنید.
2. ZIP بالا را جداگانه از صاحب پروژه دریافت کنید.
3. ZIP را **در ریشهٔ مخزن** استخراج کنید؛ مسیر `GAME DEVELOPERS/EscapeWay/Assets/...` داخل بسته از قبل وجود دارد. پوشهٔ تودرتوی اضافی نسازید.
4. برای کنترل فایل‌ها در Linux، در ریشهٔ مخزن دستور `sha256sum -c RAHDARRO_ASSETS_SHA256SUMS.txt` را اجرا کنید.
5. پوشهٔ `GAME DEVELOPERS/EscapeWay` را با Unity **2022.3.62f1** باز کنید و اجازه دهید وابستگی‌ها و Library ساخته شوند.
6. صحنهٔ `Assets/EscapeWay/Scenes/Bootstrap.unity` را باز و اجرا کنید.

پروژه تا پیش از بازگرداندن assetها کامل نیست. فایل‌های `.meta` را همراه منابع منتقل کنید و اجازه ندهید Unity پیش از استخراج بسته برای آن‌ها GUID تازه بسازد. افزودن، تغییر یا حذف asset بعد از این تحویل به بسته و manifest تازه نیاز دارد.

## منابع اصلی و شواهد اختیاری

این پوشه‌ها در گیت و ZIP اجرایی نیستند؛ برای اجرا لازم نیستند و در صورت نیاز می‌توانید جداگانه ارسال کنید:

| مسیر محلی | محتوا |
| --- | --- |
| `/home/amirhossein/Desktop/rahdarro/SourceAssets` | منابع خام، مدل‌های اصلی، آرشیوها و خروجی Blender |
| `/home/amirhossein/Desktop/rahdarro/help-asswt` | منابع اولیهٔ دریافتی |
| `/home/amirhossein/Desktop/rahdarro/Documentation` | تصاویر، ویدئوها و PDFهای گزارش‌ها؛ متن گزارش‌ها در گیت است |

در `ASSET_MANIFEST.json`، بخش `requiredOfflineFiles` همهٔ منابع لازم ZIP و checksum آن‌ها را دارد. `optionalFilesNotInArchive` مسیر دقیق منابع اصلی و رسانه‌های اختیاری را فهرست می‌کند. لینک تصویرهای گزارش‌ها پس از ارسال اختیاری رسانه‌ها قابل مشاهده می‌شود.

## سیاست حجم مخزن

کدهای C# و shader و فایل‌های تنظیمات متنی، صحنه و prefab در گیت می‌مانند. منابع هنری حتی اگر مانند font atlas پسوند `.asset` داشته باشند جداگانه ارسال می‌شوند. کش Unity، خروجی build، SDK و فایل‌های خصوصی در گیت نیستند. `.gitignore` مانع اضافه‌شدن اتفاقی منابع سنگین می‌شود.

فقط بسته‌بندی، تطابق فایل‌های سورس و سلامت ZIP در این تحویل بررسی شده‌اند؛ بازی و آزمون‌های Unity دوباره اجرا نشده‌اند.
