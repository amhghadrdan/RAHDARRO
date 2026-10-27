#!/usr/bin/env python3
"""Generate v0.3 delivery evidence only from completed tests, installed APK and device runs."""
from pathlib import Path
import hashlib,json,xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]; OUT=ROOT/'Documentation/Presentation'; DEVICE=OUT/'Device'
results={}
for name,file in [('EditMode','TestResults.xml'),('PlayMode','PlayModeResults.xml')]:
    p=ROOT/'Builds'/file;r=ET.parse(p).getroot();results[name]={k:int(r.get(k,'0')) for k in ['total','passed','failed','skipped']}
    if results[name]['failed'] or not results[name]['total']:raise SystemExit(name+' not successful')
    (OUT/file).write_bytes(p.read_bytes())
checks=json.loads((DEVICE/'checks.json').read_text())
if len(checks)!=35 or any(not c['passed'] for c in checks):raise SystemExit('Device suite incomplete or failed')
blocking=['NullReferenceException','MissingReferenceException','IndexOutOfRangeException','FATAL EXCEPTION','Fatal signal','ArgumentException:','Shader is not supported',"Can't add component",'EscapeWay save:']
for log in DEVICE.glob('*logcat.txt'):
    if any(marker in log.read_text(errors='replace') for marker in blocking):
        raise SystemExit('Runtime blocker in '+str(log))
textures=json.loads((OUT/'SemanticTextureChecks.json').read_text())
if len(textures)!=4 or any(not t['basecolor_matches_authoritative_gltf_pixels'] or t['normal_mean_blue']<=200 for t in textures):
    raise SystemExit('Semantic texture checks incomplete or failed')
apk=ROOT/'Builds/Android/EscapeWay-MVP.apk'; digest=hashlib.sha256(apk.read_bytes()).hexdigest()
installed=json.loads((DEVICE/'Installation.json').read_text())
if digest!=installed['installed_sha256']:raise SystemExit('Installed APK does not match artifact')
perfs={k:json.loads((DEVICE/(k+'-performance.json')).read_text()) for k in ['competitive','arcade']}
if any(p['meanFps']<30 or p['p95FrameMs']>1000/30 for p in perfs.values()):raise SystemExit('Device frame target not met')
report={'version':'0.3.0','baseline_commit':'d467e3b','tests':results,'device_checks':len(checks),'semantic_texture_checks':len(textures),'apk_bytes':apk.stat().st_size,'apk_sha256':digest,'performance':perfs}
(OUT/'BuildAndTests.json').write_text(json.dumps(report,indent=2))
rows='\n'.join(f"| {name} | {p['frames']:,} | {p['seconds']:.1f} | {p['meanFps']:.2f} | {p['p95FrameMs']:.2f} | {p['p99FrameMs']:.2f} |" for name,p in perfs.items())
(OUT/'Validation_FA.md').write_text(f'''# گزارش واقعی نسخهٔ ۰٫۳ راه در رو

نسخهٔ پایه با commit `d467e3b` محفوظ است. این گزارش به رابط و دوربین نسخهٔ ۰٫۳ مربوط است؛ قواعد رقابتی و آرکید نسخهٔ ۲ حفظ شده‌اند.

## پیاده‌سازی

- PlayerPerspectiveController و BoardPresentationSettings: نمای مایل ۵۰ درجه، دو دید مقابل و انتقال ۰٫۸ ثانیه‌ای با قاب‌بندی تمام میدان.
- GameSession.BeginPresentedTurn: شروع خودکار نوبت پس از انتقال معتبر؛ حفاظت با matchId، نوبت و بازیکن و رد فراخوانی تکراری.
- MatchPresenter: کارت پایینِ صاحب دید، کارت بالای حریف، نمایش شما/حریف و حذف تحویل فیزیکی گوشی؛ کنترل‌ها و شارژ وابسته به حالت.
- BoardView و WallView: نمای دیوار با ارتفاع ثابت، حجم انتخاب منطبق با نما، سلامت مستقل از ارتفاع و پرتاب مدل بمب.
- UiKit، MetalFrameGraphic و آیکون‌های رندرشده: رابط مستقل با متن فارسی واقعی، قاب فلزی و منابع واقعی در منو، مسابقه، توقف و نتیجه.
- استخراج مستقیم زیپ، نگاشت چهار شخصیت، متریال‌های ۲۰۴۸، bake دیوارهای ۱۰۲۴ و بمب سبک ۱۲۶۸ مثلثی.
- نام فایل‌های رنگ و Normal در زیپ جابه‌جا بود؛ نگاشت با نقش متریال glTF و تطبیق پیکسل‌ها اصلاح شد. بررسی مستقل هر چهار شخصیت در [گزارش محتوایی تکسچر](SemanticTextureChecks.json) ثبت شده است.
- دیوار دو نمای مقابل دارد تا جزئیات نئونی از هر دو دید خوانا بماند؛ سلامت مثبت ارتفاع یا حجم انتخاب را تغییر نمی‌دهد.

## آزمون‌های اجراشده

| مجموعه | موفق | ناموفق | اجرا نشده |
| --- | ---: | ---: | ---: |
| EditMode | {results['EditMode']['passed']} | 0 | {results['EditMode']['skipped']} |
| PlayMode | {results['PlayMode']['passed']} | 0 | {results['PlayMode']['skipped']} |
| لمس واقعی گوشی | {len(checks)} | 0 | 0 |

آزمون‌های PlayMode شامل مسیر کامل منو، برد و بازی مجدد، نگاشت ۸۱ خانه و ۶۴ محل دیوار از دو دید در سه نسبت تصویر، قاب کامل گوشه‌ها، قفل اقدام تکراری، ثابت‌بودن ساعت حین چرخش، توقف وسط انتقال، ادامهٔ ذخیره و انتخاب دیوار از دو طرف بودند.

روی گوشی، مسابقهٔ کامل رقابتی و آرکید با لمس واقعی اجرا شد. شروع خودکار، چرخش مخالف، پیش‌نمایش و لغو، دیوار نامعتبر، بازی مجدد، توقف و پس‌زمینه، بستن فرایند و ادامه، بمب برابر از دو جهت و پایان زمان بررسی شدند. چهار شخصیت در fixtureهای هنری از دو دید ثبت شدند. fixtureها فقط وضعیت آغازین را می‌سازند؛ فرمان‌ها همچنان از رابط و لمس ADB وارد می‌شوند. در نسبت واقعی ۱۰۸۰×۱۹۲۰ نیز لمس خانهٔ مقصد بررسی و اندازهٔ دستگاه سپس بازیابی شد.

[آزمون‌های EditMode](TestResults.xml)، [آزمون‌های PlayMode](PlayModeResults.xml)، [نتایج خام گوشی](Device/checks.json)، [دستگاه](Device/device.json).

پس از آزمون، فایل ذخیرهٔ پیش از آزمون بدون تغییر بایتی بازیابی شد؛ [ثبت بازیابی](Device/Restoration.json). گوشی به منوی عادی بازی برگشت و ابزار تشخیص در اجرای عادی غیرفعال است.

## عملکرد روی همین گوشی

| حالت | فریم ثبت‌شده | مدت نمونهٔ صحنهٔ مسابقه (ثانیه) | میانگین FPS | صدک ۹۵ فریم ms | صدک ۹۹ ms |
| --- | ---: | ---: | ---: | ---: | ---: |
{rows}

زمان فریم شامل نمایش میدان، انیمیشن‌ها و چرخش‌های پیوسته است. هدف میانگین حداقل ۳۰ FPS و صدک ۹۵ حداکثر ۳۳٫۳۳ ms در این نمونه‌ها پاس شد. این smoke test محدود به همین گوشی است؛ آزمون پایداری ده‌دقیقه‌ای یا گوشی‌های دیگر برای نسخهٔ ۰٫۳ انجام نشده است. لاگ‌های ثبت‌شدهٔ این بررسی‌ها خطای مسدودکنندهٔ Unity/Android نداشتند.

## مقایسهٔ تصویری

- [کانسپت تأییدشده](References/Approved_Concept.png)
- [نمای واقعی بازیکن اول](Device/04-competitive-view0.png) و [نمای واقعی بازیکن دوم](Device/06-competitive-view1.png)
- [پیش‌نمایش و کنترل دقیق دیوار](Device/05-wall-precision.png)
- [جادوگر و پادشاه با دیوارها؛ دید اول](Device/14-character-2-view0.png) و [دید مقابل](Device/14-character-2-view1.png)
- [پرتاب بمب از دید اول](Device/12a-bomb-flight-view0.png) و [دید مقابل](Device/13a-bomb-flight-view1.png)
- [نتیجهٔ رقابتی](Device/09-competitive-result.png) و [نتیجهٔ آرکید](Device/11-arcade-result.png)
- [میدان کامل در نسبت واقعی ۱۶:۹](Device/15a-ratio-16x9-board.png)

کانسپت مرجع هنری است؛ رابط اجرایی تصویر ثابت یا رندر جایگزین بازی نیست. در اجرای واقعی، تعداد خانه‌ها و جای دیوارها از وضعیت Domain می‌آیند. برای قاب کامل و خوانایی، اندازه و جای عناصر با نسبت تصویر تطبیق داده می‌شوند؛ با کانسپت تطابق پیکسلی ادعا نمی‌شود.

## خروجی و محدودیت‌ها

- APK توسعهٔ ARM64 / IL2CPP با Unity 2022.3.62f1: `Builds/Android/EscapeWay-MVP.apk`، حجم {apk.stat().st_size/1048576:.2f} MiB.
- SHA-256: `{digest}`؛ [هش فایل نصب‌شده](Device/Installation.json) با خروجی تطبیق داده شده است.
- ارتباط دو گوشی واقعی در این مرحله پیاده نشده است؛ این نسخه دو دید را روی دستگاه فعلی برای آزمایش شبیه‌سازی می‌کند.
- آرکید همچنان از نظر تعادل آزمایشی است؛ شبیه‌سازی تاریخی قواعد در Documentation/Overhaul محفوظ است و جای آزمون انسانی را نمی‌گیرد.
- ذخیرهٔ v2 و قوانین بدون تغییر باقی مانده‌اند. محدودیت ثبت‌شدهٔ انسداد موقت مهره بدون پرش نیز مربوط به همان قواعد است.
- watermark کوچک Development Build مربوط به خروجی توسعه است. تشخیص و fixtureها فقط با intent صریح فعال می‌شوند.

[شرح طراحی و بازتولید](Design_FA.md)، [checksum و منشأ تکسچرها](TextureSources.json)، [راهنمای اجرا](../../README.md).
''')
print(json.dumps(report,indent=2))
