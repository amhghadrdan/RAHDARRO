# سازگاری ویندوز و اجرای نسخهٔ مخزن روی لینوکس — ۲۰۲۶/۱۰/۲۷

پروژه مستقیماً از `RAHDARRO-github/GAME DEVELOPERS/EscapeWay` با Unity **2022.3.62f1** import، کامپایل و اجرا شد؛ پوشهٔ پروژهٔ اولیه برای این اجرا استفاده نشد. مسیر پروژه دارای فاصله است و فرمان‌های جدید این مسیر را درست منتقل می‌کنند.

## تغییرات

- فرمان‌های مشترک در `Tools/unity.py` و ورودی‌های `Run-Windows.cmd` و `run.sh` در ریشهٔ مخزن اضافه شدند. روش قبلی Bash همچنان به همان ابزار مشترک وصل است.
- مسیر Unity از نسخهٔ پروژه و محل نصب Hub در هر سیستم پیدا می‌شود؛ `UNITY_EDITOR` نصب سفارشی را مشخص می‌کند.
- ابزارهای Android با متغیرهای `ESCAPEWAY_ANDROID_SDK/NDK/JDK`، تنظیم معتبر دستگاه یا نصب Hub انتخاب می‌شوند. مسیر کش Linux فقط روی Linux استفاده می‌شود. ساخت دسکتاپ و آماده‌سازی صحنه‌ها مسیر ابزار Android را تغییر نمی‌دهد.
- کامپایل دسکتاپ به وجود ماژول اختیاری Android وابسته نیست. callback مربوط به Gradle فقط برای هدف Android کامپایل می‌شود.
- مسیرهای خروجی `Directory.GetFiles` پیش از ارسال به AssetDatabase به جداکنندهٔ Unity تبدیل می‌شوند.
- ساخت Windows 64-bit و Linux 64-bit با Mono، پنجرهٔ عمودی و ورودی موس اضافه شد. ساخت Android همان IL2CPP/ARM64 قبلی را نگه می‌دارد.
- آزمون‌های خودکار ذخیرهٔ مسابقه را در `Builds/TestUserData` می‌نویسند. ابزار اجرا نتیجهٔ قدیمی آزمون را پاک می‌کند و موفقیت بدون نتیجهٔ تازه را نمی‌پذیرد.

## نتیجهٔ بررسی‌ها

| بررسی | نتیجه | مدرک |
| --- | --- | --- |
| آزمون ابزار اجرا و مسیرهای Windows/Linux | 10 موفق | `Tools/tests/test_unity_launcher.py` |
| Unity EditMode | 245 موفق، صفر ناموفق | [EditMode.xml](EditMode.xml) |
| Unity PlayMode با رندر OpenGL واقعی | 31 موفق، صفر ناموفق | [PlayMode.xml](PlayMode.xml) |
| اجرای Bootstrap، منو و شروع مسابقه و ثبت تصویر | موفق | [Smoke.xml](Smoke.xml) |
| کامپایل هدف Android و تشخیص SDK/NDK/JDK دستگاه | موفق | `Builds/Logs/check-android.log` و [رسید](Validation.json) |
| خروجی Windows 64-bit با Mono | ساخته شد؛ فایل PE32+ AMD64 تأیید شد | [WindowsBuild.txt](WindowsBuild.txt) |
| خروجی Linux 64-bit با Mono | ساخته و در پنجرهٔ واقعی اجرا شد | [LinuxBuild.txt](LinuxBuild.txt)، [تصویر اجرا](linux-player-menu.png) |
| اجرای کوتاه ابزار benchmark | دو مسابقهٔ رقابتی کامل شد | `Builds/Tools/portability-benchmark.json` |

در اجرای مستقل Linux، منو با رندر AMD Radeon 660M بالا آمد، نشانگر `ESCAPE_MENU_READY` ثبت شد و پنجره با پیام عادی بستن بسته شد. پنجرهٔ درخواستی 540×960 توسط مدیر پنجره به 540×922 محدود شد. تصویر منو از خود پنجرهٔ برنامه گرفته شده است. تصاویر آزمون PlayMode با رندر مستقیم دوربین و رابط ثبت شده‌اند.

| نمونه | تصویر |
| --- | --- |
| منوی واقعی برنامهٔ مستقل Linux | [linux-player-menu.png](linux-player-menu.png) |
| منو و شخصیت در PlayMode | [menu.png](menu.png) |
| مسابقهٔ اجراشده در PlayMode | [match.png](match.png) |

**Windows در این محیط در دسترس نبود؛ اجرای بومی روی Windows تأیید نشده است.** ساخت واقعی خروجی Windows و آزمون حالت‌های مسیر و فرمان Windows روی Linux انجام شده‌اند. فایل APK در این بررسی دوباره ساخته نشده؛ هدف Android کامپایل و مسیر ابزارهایش بررسی شده است. گزارش‌های تاریخی آزمون گوشی مربوط به نسخه‌های قبلی خودشان‌اند.

خروجی‌های اجرایی، لاگ‌های کامل و کش‌ها در `Builds` و `Library` محلی هستند و به گیت ارسال نمی‌شوند. برای توزیع خروجی Windows، تمام پوشهٔ `Builds/Windows` را منتقل کنید. checksum فایل‌های اجرایی و خلاصهٔ بررسی‌ها در [Validation.json](Validation.json) موجود است. [راهنمای Windows](../../../../WINDOWS_SETUP_FA.md) فرمان‌های نصب و اجرا را دارد.
