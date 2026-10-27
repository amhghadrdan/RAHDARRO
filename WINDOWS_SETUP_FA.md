# راه‌اندازی RAHDARRO روی ویندوز

تمام assetهای اجرایی همراه کد در مخزن هستند. پروژه با Unity **2022.3.62f1** باز می‌شود؛ نصب نسخهٔ دیگر می‌تواند assetها و تنظیمات را بازنویسی کند.

## نصب و اجرای بازی در Editor

1. Git و Unity Hub را نصب کنید. برای مخزن خصوصی، حساب گیت‌هاب شما باید دسترسی داشته باشد.
2. از Unity Hub، نسخهٔ **2022.3.62f1** را نصب و یک مجوز معتبر Unity فعال کنید.
3. برای خروجی Android، ماژول **Android Build Support** و زیرمجموعه‌های **Android SDK & NDK Tools** و **OpenJDK** را نیز نصب کنید. برای خروجی دسکتاپ، پشتیبانی ساخت **Windows (Mono)** لازم است.
4. مخزن را clone یا پوشهٔ کامل آماده را همراه `.git` کپی کنید.
5. در Unity Hub گزینهٔ Add project را بزنید و پوشهٔ **`GAME DEVELOPERS/EscapeWay`** را انتخاب کنید؛ ریشهٔ مخزن پوشهٔ پروژهٔ Unity نیست.
6. پس از پایان import و کامپایل، در Unity از منوی **Escape Way → Play game** اجرا کنید. این فرمان صحنهٔ Bootstrap را باز می‌کند و وارد Play Mode می‌شود. می‌توانید خودتان صحنهٔ `Assets/EscapeWay/Scenes/Bootstrap.unity` را باز و Play را بزنید.

موس برای کلیک رابط و انتخاب خانه‌ها، اسکرول و دکمه‌های + و − برای زوم و Escape برای توقف بازی در دسترس‌اند. کش `Library` روی همین دستگاه ساخته می‌شود و از لینوکس منتقل نمی‌شود.

## فرمان‌های ویندوز

برای استفاده از فرمان‌ها، **Python 3.11 یا جدیدتر** را نصب و گزینهٔ Add Python to PATH را فعال کنید. برای بازکردن مستقیم پروژه در Unity Hub، Python لازم نیست.

فایل **`Run-Windows.cmd`** در ریشهٔ مخزن را دوبار کلیک کنید؛ پروژه با Unity باز و بازی اجرا می‌شود. از PowerShell در ریشهٔ مخزن نیز می‌توانید فرمان‌های زیر را اجرا کنید:

```powershell
.\Run-Windows.cmd doctor
.\Run-Windows.cmd open
.\Run-Windows.cmd play
.\Run-Windows.cmd check
.\Run-Windows.cmd check-android
.\Run-Windows.cmd test
.\Run-Windows.cmd playtest
.\Run-Windows.cmd smoke
.\Run-Windows.cmd build-windows
.\Run-Windows.cmd build
```

`doctor` محل Unity و ماژول‌ها را نشان می‌دهد. `test` آزمون‌های EditMode و `playtest` آزمون‌های PlayMode با رندر واقعی را اجرا می‌کند. `smoke` منو و شروع مسابقه را اجرا و در `GAME DEVELOPERS/EscapeWay/Builds/Smoke` تصویر ثبت می‌کند. آزمون‌های خودکار فایل ذخیرهٔ مسابقه را در مسیر جداگانهٔ `Builds/TestUserData` نگه می‌دارند.

برای آزمون و ساخت، پروژه را در Editor دیگری باز نگه ندارید؛ فقط یک Unity می‌تواند هم‌زمان روی یک پوشه کار کند. فایل‌های نتیجه و لاگ در پوشهٔ `Builds` خود پروژه‌اند. مسیرهایی که فاصله دارند، مانند `GAME DEVELOPERS`، پشتیبانی می‌شوند.

اگر Unity در مسیر دیگری نصب است، پیش از فرمان اجرا کنید:

```powershell
$env:UNITY_EDITOR = 'D:\Unity\Hub\Editor\2022.3.62f1\Editor\Unity.exe'
.\Run-Windows.cmd doctor
```

## خروجی مستقل ویندوز

از منوی Unity گزینهٔ **Escape Way → Desktop → Build Windows 64-bit** یا فرمان `build-windows` استفاده کنید. خروجی Mono و 64 بیتی است و در این مسیر قرار می‌گیرد:

```text
GAME DEVELOPERS/EscapeWay/Builds/Windows/EscapeWay.exe
```

**تمام پوشهٔ `Builds/Windows` را منتقل کنید، نه فقط فایل exe**؛ پوشهٔ `EscapeWay_Data` و DLLهای همراه برای اجرا لازم‌اند. بازی در یک پنجرهٔ عمودی 540×960 باز می‌شود و می‌توانید اندازهٔ پنجره را تغییر دهید. ساخت این خروجی به Android SDK نیاز ندارد.

## خروجی Android روی ویندوز

ابتدا با `check-android` کامپایل مخصوص Android و مسیر ابزارها را بررسی کنید. سپس از منوی **Escape Way → 2. Build Android APK** یا فرمان `build` استفاده کنید. ابزار ساخت، ابتدا مقدار صریح متغیر محیطی، سپس تنظیم معتبر همین دستگاه، سپس ابزارهای همراه همین Editor را بررسی می‌کند. مسیرهای لینوکسی به ویندوز تحمیل نمی‌شوند. در Linux، نصب قبلی ابزارهای پروژه همچنان قابل استفاده است.

اگر ابزار سفارشی دارید، مسیرها را پیش از ساخت تعیین کنید:

```powershell
$env:ESCAPEWAY_ANDROID_SDK = 'D:\Android\SDK'
$env:ESCAPEWAY_ANDROID_NDK = 'D:\Android\NDK'
$env:ESCAPEWAY_ANDROID_JDK = 'D:\Android\OpenJDK'
.\Run-Windows.cmd build
```

مسیرها باید ابزار سازگار با Unity 2022.3 باشند؛ در حالت معمول از نصب Unity Hub استفاده کنید. پروژه target API 34 دارد؛ platform مربوط به API 34 باید در SDK موجود باشد یا توسط Unity با دسترسی اینترنت نصب شود. خروجی در `GAME DEVELOPERS/EscapeWay/Builds/Android/EscapeWay-MVP.apk` قرار می‌گیرد. اجرای `Tools/setup_toolchain.py` روی ویندوز فقط نصب همراه Hub را بررسی می‌کند و ابزارهای لینوکسی دانلود نمی‌کند.

## دریافت تغییرات

در ریشهٔ مخزن اجرا کنید:

```powershell
git pull --ff-only
```

کدها و assetها هر دو به‌روز می‌شوند. روش ورود به مخزن خصوصی و تنظیم نام نویسنده در [راهنمای دریافت](COPY_AND_PULL_FA.md) آمده است. وضعیت آزمون‌های انجام‌شده در [گزارش سازگاری](GAME%20DEVELOPERS/EscapeWay/Documentation/CrossPlatformSetup20261027/Validation_FA.md) ثبت می‌شود؛ ساخت خروجی ویندوز روی Linux با اجرای واقعی روی Windows تفاوت دارد و در گزارش جداگانه مشخص شده است.
