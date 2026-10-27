# تحویل «راه در رو» به Gemini برای بازطراحی UI/UX

این بسته، snapshot پروژهٔ واقعی Unity است: منابع آمادهٔ اجرا، منطق بازی، نمایش سه‌بعدی، رابط فعلی، صحنه‌ها، تست‌ها و تصاویر واقعی. هدف، طراحی و پیاده‌سازی رابط تازه روی همین بازی است.

## روش استفاده

۱. فایل ZIP را کامل استخراج کن. پوشهٔ `UnityProject` ریشهٔ پروژهٔ Unity است؛ آن را با Unity **2022.3.62f1** باز کن.

۲. متن کامل `PROMPT_FOR_GEMINI_FA.md` در ریشهٔ ZIP را همراه بسته به Gemini بده. اگر محیط مقصد ZIP را باز نمی‌کند، ابتدا استخراج کن و همان پوشهٔ `UnityProject` و اسناد را در اختیار محیط توسعهٔ آن بگذار. بررسی صرف چند تصویر، دسترسی به کل پروژه محسوب نمی‌شود.

۳. قبل از طراحی، این چهار فایل را بخوان؛ مسیرها از ریشهٔ ZIP هستند:

- `UnityProject/Documentation/GeminiUIHandoff/CURRENT_STATE_FA.md`: تفاوت نسخهٔ اجرایی با پیشنهاد برج، ایراد جهت شخصیت‌ها و حدود اعتبار آزمون‌ها.
- `UnityProject/Documentation/GeminiUIHandoff/GAME_RULES_FA.md`: قواعد فعلی و قطعی نسخهٔ ۰٫۴.
- `UnityProject/Documentation/GeminiUIHandoff/INTEGRATION_MAP_FA.md`: نقطه‌های اتصال UI به کد، کاتالوگ‌ها و منابع.
- `UnityProject/Documentation/GeminiUIHandoff/REFERENCES_FA.md`: ترتیب اهمیت تصاویر و وضعیت تأیید آن‌ها.

## داخل بسته

`UnityProject/Assets` تمام منابع آمادهٔ اجرا و فایل‌های `.meta` را دارد، شامل مدل، متریال، تکسچر، صدا، فونت و مجوز فونت و RTLTMPro. `Packages` و `ProjectSettings` نیز کامل هستند. کدهای آماده‌سازی و ساخت در `Tools` قرار دارند. `ASSET_INDEX.json` فهرست ماشینی منابع و `SHA256SUMS.txt` checksum محتویات بسته است. `SOURCE_STATE.json` نسخهٔ Git و تغییرات ثبت‌نشدهٔ زمان بسته‌بندی را نشان می‌دهد؛ بسته دقیقاً معادل HEAD نیست.

منابع خام حجیم `SourceAssets` و `help-asswt`، کش Unity، SDK، ابزار نصب‌شده، APK، ذخیرهٔ شخصی مسابقه، لاگ دستگاه و `.git` داخل بسته نیستند. مدل‌های FBX و تکسچرهای آماده برای بازطراحی و اجرای بازی موجودند؛ اجرای دوبارهٔ تبدیل منابع خام به اصل فایل‌های بیرون بسته نیاز دارد. PDF اولیه برای سابقه ضمیمه شده و در تعارض با قواعد فعلی مرجع اجرا نیست.

## اجرای پروژه

صحنهٔ `Assets/EscapeWay/Scenes/Bootstrap.unity` را باز کن و Play بزن. `AndroidProbe` فقط بررسی ابزار Android و `ArtReview` فقط بازبینی ظاهر است؛ هیچ‌کدام مسیر اصلی بازی نیستند.

در Linux از ریشهٔ `UnityProject` می‌توان اجرا کرد:

```bash
bash Tools/unity.sh open
bash Tools/unity.sh test
bash Tools/unity.sh playtest
bash Tools/unity.sh build
```

اگر مسیر Editor متفاوت است، متغیر `UNITY_EDITOR` را به فایل اجرایی نصب خودت بده. بسته شامل خود Unity و وابستگی‌های Android نیست. بازیابی Package Manager در اولین بازکردن ممکن است اینترنت لازم داشته باشد. در سیستم‌های دیگر پروژه را با Unity Hub باز کن.

فرمان‌های `prepare` و `v04` و `review` صحنه/منابع را بازتولید می‌کنند؛ پیش از هماهنگ‌کردن سازنده‌ها با UI جدید آن‌ها را اجرا نکن. بسته‌بندی این تحویل، بازی یا APK جدید تولید نکرده است.
