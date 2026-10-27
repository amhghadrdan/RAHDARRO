# نقشهٔ اتصال و منابع

به‌روزرسانی: رابط اجرایی اکنون جمع‌وجور است؛ `ImmersiveBoardCamera` روی `SoloBoardView` نمای نزدیک، کشیدن، نمای کل میدان و تمرکز اکشن را کنترل می‌کند. `GameCatalog` به `VisualAssetsImmersive` و `BoardPresentationImmersive` وصل است؛ `VisualAssetsV04` مرجع قدیمی بازبینی باقی مانده است. `GameSession.SuspendForPresentation` زمان فعلی را محاسبه و تا آماده‌شدن قاب تازه، ساعت/ورودی را نگه می‌دارد. `BeginPresentedTurn` همان قرارداد قبلی را برای فعال‌سازی معتبر رعایت می‌کند.

مسیرهای زیر نسبت به پوشهٔ `UnityProject` هستند.

## ابزارها و زبان‌ها

Unity 2022.3.62f1، Built-in Render Pipeline، C#، uGUI، TextMeshPro 3.0.7، RTLTMPro و Vazirmatn. بخش Domain مستقل از Unity است. اسکریپت‌های Python و Bash برای آماده‌سازی/ساخت‌اند؛ Blender 5.1.2 برای پردازش منابع هنری استفاده شده است و برای بازکردن FBXهای آماده لازم نیست.

Android: Portrait، شناسهٔ `com.beyond.escapeway`، min API 26، target API 34، IL2CPP و ARM64. ابزار Android سازگار پروژه JDK 11 و NDK r23b است. تغییر Render Pipeline یا ارتقای Unity جزو بازطراحی UI نیست.

## مسیر داده

`MenuPresenter → MatchConfig → GameSession → MatchEngine → MatchState / MatchEvent → SoloMatchPresenter / SoloBoardView`

| بخش | فایل‌ها و وظیفه |
|---|---|
| Domain | `Assets/EscapeWay/Scripts/Domain/MatchModel.cs`, `MatchEngine.cs`, `BoardRules.cs`, `BoardGraph.cs`, `Equipment.cs`, `OfflineBot.cs`؛ قرارداد فرمان، قواعد و جست‌وجو |
| Application | `Assets/EscapeWay/Scripts/Application/GameSession.cs`؛ هویت، ساعت، انیمیشن/ورودی، ذخیره و لغو ربات |
| Infrastructure | `GameCatalog.cs`, `VisualAssetCatalog.cs`, `BoardPresentationSettings.cs`, `MatchSaveStore.cs`؛ کاتالوگ‌ها و تنظیمات/ذخیره |
| منو | `Assets/EscapeWay/Scripts/Presentation/MenuPresenter.cs`؛ چهار صفحهٔ منو، حالت، شخصیت، تنظیمات و ادامه |
| UI مسابقه | `SoloMatchPresenter.cs`؛ کارت‌ها، تجهیزات، پیش‌نمایش، تأیید/لغو، توقف و نتیجه |
| نمایش جهان | `SoloBoardView.cs`؛ دوربین ثابت، raycast، خانه/دیوار، حرکت و پرتاب |
| انیمیشن و افکت | `RiggedPawnPresentation.cs`, `WallPresentationV4.cs`, `ImpactPresentationV4.cs`, `GameAudio.cs` |
| زیرساخت رابط | `UiKit.cs`, `MetalFrameGraphic.cs`, `SafeAreaFitter.cs`, `ButtonVisualState.cs` |
| سازندهٔ Editor | `Assets/EscapeWay/Scripts/Editor/V04Builder.cs` و `ProjectBuilder.cs`؛ صحنه و prefab و ساخت Android |
| پیش‌نمایش برج | `TowerProposalAssets.cs`, `TowerViewProposal.cs`؛ صحنهٔ بازبینی جدا با هندسه و زاویهٔ جدید |

نام‌های بدون مسیر در جدول، در بخش Scripts متناظر قرار دارند. `MatchPresenter`, `BoardView`, `PawnView`, `WallView`, `PlayerPerspectiveController` میراث نسخهٔ قبلی‌اند؛ مسیر UI فعال v0.4 را با آن‌ها عوض نکن. `ArtReviewPresenter` نمایش نمونه و `DeviceDiagnostics` ابزار آزمون توسعه است؛ مسیر اصلی بازی نیستند.

UI باید با `GameSession.Send(CommandKind, Cell, wallId, WallOrientation, WallKind, BombKind)` فرمان بدهد و وضعیت معتبر/رویدادهای `Changed` را نمایش دهد. از `SetPaused` و چرخهٔ موجود `BeginPresentedTurn(matchId, turn, player)` استفاده کن. حالت Busy، ClockArmed، Paused، phase و HumanTurn را هماهنگ نگه دار؛ انیمیشن نباید فرمان دوم یا نوبت اضافه تولید کند. subscriptionها، coroutineها و listenerهای UI هنگام نابودی پاک شوند. state مشترک را برای پیش‌نمایش دستکاری نکن.

## منابع قابل استفاده

- `Assets/EscapeWay/Art/V04/Models`: چهار `Character_*_Rigged.fbx`، `Arena_V04.fbx`، چهار `Wall_*.fbx` و شش `Bomb_*.fbx`.
- `Assets/EscapeWay/Prefabs/V04`: نسخه‌های آمادهٔ همان مدل‌ها، `SoloMatch.prefab` و نامزد `Arena_TowerProposal.prefab`.
- `Assets/EscapeWay/Art/V04/UI`: ۱۴ PNG شفاف ۵۱۲ پیکسل از خود مدل‌ها. `Character_0..3` به ترتیب Engineer/Warrior/Wizard/King، `Wall_0..3` به ترتیب Standard/Iron/Magic/Diamond، `Bomb_0..5` به ترتیب Standard/Brick/Plant/Magic/Golden/Piercing.
- `Assets/EscapeWay/Art/V04/Materials` و `Textures`: مواد و تکسچرهای آمادهٔ موبایل؛ شخصیت و میدان تا ۲۰۴۸، تجهیزات تا ۱۰۲۴، importهای ASTC. Normal و داده‌های متریال خطی‌اند؛ metallic/smoothness آماده است. کانال‌های اصلی بسته‌بندی‌شده AO=R، Roughness=G، Metallic=B بوده و Smoothness=1−Roughness است؛ آن‌ها را کورکورانه دوباره تبدیل نکن.
- کلیپ‌ها از FBX شخصیت‌ها import می‌شوند، فایل `.anim` مستقل ندارند. `VisualAssetCatalog.Clip(character, action)` شش نام Idle/Walk/Interact/Throw/Win/Lose را می‌یابد؛ اسکلت و تجهیزات صلب را حفظ کن.
- `Assets/EscapeWay/Art/V04/Audio`: منابع قدم، انفجار، نصب، شروع، برد و باخت؛ `GameAudio` مسئول پخش و تنظیم ذخیره‌شده است.
- `Assets/EscapeWay/Art/V04/TowerProposal`: FBX بدنهٔ برج، مش‌های مشتق‌شدهٔ سطح و متریال‌های برج؛ از prefab نامزد و نور یکسان استفاده کن.
- `Assets/EscapeWay/Settings/GameCatalog.asset`, `VisualAssetsV04.asset`, `BoardPresentationV04.asset`, `MatchBalance.asset`: اتصال منابع و تنظیمات. ترتیب آرایه‌ها قرارداد نوع تجهیزات است.
- `Assets/EscapeWay/Art/Fonts` و `Assets/ThirdParty/RTLTMPro`: فونت و ابزار فارسی با فایل‌های LICENSE. همهٔ منابع legacy هم در بسته حفظ شده‌اند چون برخی ارجاعات کاتالوگ هنوز به آن‌ها متصل‌اند.

## صحنه و تولید مجدد

Bootstrap → MainMenu → Match مسیر اجرای اصلی است. نام صحنه‌ها، GUIDهای `.meta` و ترتیب Build Settings را حفظ کن. منو در صحنه/prefab ذخیره می‌شود؛ بخش زیادی از UI مسابقه در `SoloMatchPresenter.BuildLayout` زمان اجرا ساخته می‌شود. تغییر صرف RectTransform یک صحنه ممکن است در اجرا جایگزین شود. UI تازه را در مسیر فعال پیاده کن و اگر ساخت را به prefab منتقل می‌کنی، سازندهٔ `V04Builder` را نیز هماهنگ کن.

بستهٔ کامل منابع خام در این تحویل نیست. `Tools/prepare_*` و ابزار Blender برای بازتولید منابع از اصل فایل‌ها هستند؛ برای UI از خروجی‌های آماده استفاده کن. تنظیمات محلی Editor/SDK را با مسیرهای دستگاه خودت تطبیق بده؛ مسیر شخصی توسعه‌دهنده را مبنای معماری نگذار.
