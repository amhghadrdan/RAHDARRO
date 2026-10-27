#!/usr/bin/env python3
"""Produce the rules-v2 handoff report from executed Unity/device/simulation evidence."""
from pathlib import Path
import hashlib
import json
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[1]
out = root / 'Documentation/Overhaul'
results = {}
for kind, filename in [('EditMode', 'TestResults.xml'), ('PlayMode', 'PlayModeResults.xml')]:
    data = ET.parse(root / 'Builds' / filename).getroot()
    results[kind] = {k: int(data.get(k, '0')) for k in ['total', 'passed', 'failed', 'skipped']}
    if results[kind]['failed'] or not results[kind]['total']:
        raise SystemExit(kind + ' has failures or no executed tests')
    (out / filename).write_bytes((root / 'Builds' / filename).read_bytes())
sim = json.loads((out / 'SimulationResults.json').read_text())
if sim['modes'][0]['matches'] < 10000 or any(m['invariantFailures'] for m in sim['modes']):
    raise SystemExit('Simulation evidence incomplete or invalid')
checks = json.loads((out / 'Device/checks.json').read_text())
if not checks or any(not c['passed'] for c in checks):
    raise SystemExit('Device smoke tests incomplete or failed')
apk = root / 'Builds/Android/EscapeWay-MVP.apk'
digest = hashlib.sha256(apk.read_bytes()).hexdigest()
install = json.loads((out / 'Device/Installation.json').read_text())
if install['installed_sha256'] != digest:
    raise SystemExit('Installed APK hash differs from final artifact')
summary = {'tests': results, 'device_checks_passed': len(checks), 'apk_bytes': apk.stat().st_size,
           'apk_sha256': digest, 'baseline_commit': 'c7dff85', 'simulation_matches': sum(m['matches'] for m in sim['modes'])}
(out / 'BuildAndTests.json').write_text(json.dumps(summary, indent=2))
rows = '\n'.join(f"| {m['mode']} | {m['matches']:,} | {m['firstWinPercent']:.2f}% | {m['secondWinPercent']:.2f}% | {m['medianTurns']:g} | {m['meanWalls']:.2f} | {m['goals']} | {m['timeouts']} |" for m in sim['modes'])
matchups = '\n'.join(f"| {m['mode'].replace('Competitive ', '')} | {m['matches']} | {m['firstWinPercent']:.2f}% | {m['medianTurns']:g} |" for m in sim['matchups'] if m['mode'].startswith('Competitive'))
text = f'''# گزارش اجرای بازطراحی راه در رو ۰٫۲

نسخهٔ قبلی پیش از تغییر در Git با commit `c7dff85` ثبت شد. این گزارش فقط به قواعد نسخهٔ ۲ مربوط است؛ شواهد Documentation/Validation تاریخی‌اند.

## تغییرهای اصلی

- MatchEngine / MatchModel: دو حالت مستقل، حرکت تک‌خانه‌ای، برابری شخصیت‌ها، شارژ آرکید، تحویل نوبت ذخیره‌شده و ترتیب قطعی ساعت/برد.
- BoardGraph / BoardRules: گراف اتصال دوطرفه، BFS و جداسازی اشغال مهره از مسیر دائمی.
- GameSession / MatchSaveStore / MatchHistoryStore: ساعت یکنواخت، ذخیرهٔ v2، جلوگیری از بازگشت زمان در قطع ناگهانی و ثبت محلی آمار با تفکیک نشست تشخیصی.
- MenuPresenter / MatchPresenter: مراحل ورود جدا، کنترل‌های وابسته به حالت، آماده‌ام، پیش‌نمایش و کنترل دقیق دیوار، بازی مجدد با شروع‌کنندهٔ معکوس.
- BoardView / PawnView / WallView: دوربین تقریباً از بالا، انتخاب روی صفحهٔ واقعی، علامت حرکت قانونی و نشان دایره/مربع.
- MatchSimulation / BalanceSimulation: اجرای همان Domain با بذر ثابت، چهار راهبرد و جابه‌جایی طرف‌ها.

## آزمون‌های اجراشده

| مجموعه | موفق | ناموفق | ردشده/اجرانشده |
| --- | ---: | ---: | ---: |
| پایهٔ قبل از تغییر | 71 | 0 | 0 |
| EditMode نهایی | {results['EditMode']['passed']} | {results['EditMode']['failed']} | {results['EditMode']['skipped']} |
| PlayMode نهایی | {results['PlayMode']['passed']} | {results['PlayMode']['failed']} | {results['PlayMode']['skipped']} |
| بررسی گوشی با لمس واقعی ADB | {len(checks)} | 0 | 0 |

PlayMode منو تا مسابقه، برد، بازی مجدد، ساعت، آرکید و نگاشت تمام ۸۱ خانه و ۶۴ محل دیوار را در سه نسبت تصویر بررسی کرد. آزمون گوشی، حالت عمودی، حرکت غیرمجاز، نصب/لغو/چرخش/دقیق‌کردن دیوار، لمس تکراری، تحویل نوبت، توقف، پس‌زمینه، ادامه پس از بستن فرایند، مسابقهٔ کامل، بازی مجدد، بمب برابر، پایان زمان و لمس لبه در نسبت ۱۶:۹ را اجرا کرد. fixtureهای بمب، نزدیکی مقصد و پایان زمان فقط شرایط آغازین را قطعی کردند؛ فرمان‌ها از رابط واقعی ارسال شدند.

[نتایج EditMode](TestResults.xml)، [نتایج PlayMode](PlayModeResults.xml)، [بررسی‌های خام گوشی](Device/checks.json)، [تصاویر و لاگ‌ها](Device).

## شبیه‌سازی و تعادل

بذر پایه `{sim['baseSeed']}`؛ چهار راهبرد Racer، Builder، Defender و Explorer. برای هر بذر چهار ترکیب با تعویض عامل‌ها/طرف‌ها، شروع‌کننده و انعکاس افقی استفاده شد. صفحه در شروع خالی و متقارن بود. ساعت تصمیمِ شبیه‌سازی‌شده در هر اقدام ۰٫۵ تا ۱٫۵ ثانیه است؛ این اندازه‌گیری زمان فکرکردن انسان نیست. اگر بات هیچ اقدام قانونی نداشته باشد، زمان باقی‌مانده تا پایان پیش برده می‌شود؛ قانون گذراندن نوبت اضافه نشده است. سقف حفاظتی شبیه‌سازی ۶۰۰ اقدام است و در هیچ مسابقه فعال نشد.

| حالت | مسابقه | برد نفر آغازکننده | برد نفر دوم | میانهٔ اقدام‌ها | میانگین دیوار | برد با مقصد | پایان زمان |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
{rows}

شکست قاعدهٔ اتصال مسیر یا اشغال مشترک مهره: **صفر**. در رقابتی حداقل {sim['modes'][0]['minTurns']} و حداکثر {sim['modes'][0]['maxTurns']} اقدام ثبت شد؛ بنابراین برد نوبت اول از صفحهٔ استاندارد رخ نداد. {sim['modes'][0]['temporaryBlocks']} مسابقهٔ رقابتی و {sim['modes'][1]['temporaryBlocks']} مسابقهٔ آرکید دست‌کم یک انسداد موقتِ مسیر حرکت توسط مهره داشتند. این عدد با انسداد دائمی توپولوژی تفاوت دارد.

### تفکیک راهبردهای رقابتی

| راهبرد طرف ۱ / طرف ۲ | مسابقه | برد آغازکننده | میانهٔ اقدام‌ها |
| --- | ---: | ---: | ---: |
{matchups}

نتیجهٔ تجمیعی در محدودهٔ تحقیقاتی ۴۵–۵۵٪ است، اما بعضی جفت راهبردها بیرون آن‌اند. این داده‌ها اثبات تعادل کامل نیستند. بات‌ها ابتکاری‌اند، فقط بخشی از فضای تصمیم را جست‌وجو می‌کنند و زمان واکنش/خطای انسانی را مدل نمی‌کنند. آزمون انسانیِ کنترل‌شده در این جلسه انجام نشده است؛ برای تأیید تعادل، مسابقه‌های انسانی با تعویض شروع‌کننده و بررسی انسدادها و دفاع طولانی لازم‌اند. آرکید همچنان آزمایشی است.

[تمام مسابقه‌ها](SimulationMatches.csv) و [آمار خام و روش](SimulationResults.json).

## ساخت و گوشی

APK نسخهٔ توسعه با Unity 2022.3.62f1، IL2CPP، ARM64، min API 26 و target API 34 ساخته و روی گوشی متصل نصب شد. هش فایل نصب‌شده با خروجی محلی تطبیق داده شد. خطای مسدودکنندهٔ Unity/Android در لاگ‌های ثبت‌شدهٔ smoke test مشاهده نشد. آزمون پایداری ده‌دقیقه‌ای قدیمی به درخواست کاربر متوقف شده بود و برای این نسخه ادعای آزمون ده‌دقیقه‌ای یا نرخ فریم نداریم.

- خروجی: `Builds/Android/EscapeWay-MVP.apk`، حجم {apk.stat().st_size / 1048576:.2f} MiB
- SHA-256: `{digest}`
- [تطبیق نصب](Device/Installation.json)
- [نمای صفحه](Device/06-top-down-board.png)، [پیش‌نمایش دقیق دیوار](Device/07-precise-wall-preview.png)، [نتیجه](Device/11-result.png)، [بازی مجدد](Device/12-rematch.png)

## محدودیت‌ها و تصمیم‌های عمدی

- انسان‌سنجی تعادل، عملکرد طولانی‌مدت و گوشی‌های دیگر هنوز بررسی نشده‌اند.
- ممنوعیت پرش می‌تواند انسداد موقت ایجاد کند؛ در نبود هر اقدام قانونی ساعت ادامه می‌یابد و ممکن است باخت زمانی رخ دهد. این موضوع در آمار به‌صورت جدا مشخص است.
- توقف عادی زمان آفلاین را کسر نمی‌کند؛ پس از قطع ناگهانی در حال اجرای ساعت، فاصلهٔ واقعی تا ادامه از بانک زمان کم می‌شود. این سیاست محلی است و ضد دستکاری ساعت سیستم نیست.
- ذخیرهٔ v1 به قوانین جدید مهاجرت داده نشده و حذف هم نشده است؛ بازی جدید از match-v2 استفاده می‌کند.
- نقشهٔ رقابتی تنها صفحهٔ خالی متقارن است؛ مانع اولیه، نقشهٔ نامتقارن، مقصد مشترک مرکز، اقتصاد و تعمیر فعال نیستند.
- APK توسعه watermark کوچک Development Build دارد؛ fixtureها و telemetry فقط با intent صریح فعال می‌شوند.

[شرح همهٔ تغییرهای GDD](GameDesign_FA.md)، [نقشهٔ وابستگی و ممیزی](Audit.md)، [راهنمای اجرا](../../README.md).
'''
(out / 'Validation_FA.md').write_text(text)
print(json.dumps(summary, indent=2))
