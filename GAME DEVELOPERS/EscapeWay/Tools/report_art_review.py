#!/usr/bin/env python3
"""Validate and document only phase 1 of the v0.4 approval-gated work."""
import hashlib,json,shutil,xml.etree.ElementTree as ET
from pathlib import Path
from PIL import Image
ROOT=Path(__file__).resolve().parents[1];OUT=ROOT/'Documentation/V04Review'
tests={}
for name,file,minimum in [('EditMode','TestResults.xml',117),('PlayMode','PlayModeResults.xml',9)]:
    source=ROOT/'Builds'/file;r=ET.parse(source).getroot()
    row={k:int(r.get(k,'0')) for k in ['total','passed','failed','skipped']}
    assert row['total']>=minimum and row['failed']==0 and row['skipped']==0,(name,row)
    tests[name]=row;shutil.copy2(source,OUT/(name+'.xml'))
log=(ROOT/'Builds/Logs/art-review.log').read_text(errors='replace')
assert 'ESCAPE_V04_CAPTURE_COMPLETE' in log
assert not any(s in log for s in ['error CS','NullReferenceException:','ArgumentNullException:','MissingReferenceException:'])
images=[]
for path in sorted((OUT/'Images').glob('*.png')):
    with Image.open(path) as im:width,height=im.size;im.verify()
    images.append({'file':path.name,'width':width,'height':height,'sha256':hashlib.sha256(path.read_bytes()).hexdigest()})
assert len(images)==13,len(images)
assert any(p['width']==1080 and p['height']==2400 for p in images)
assert any(p['width']==1080 and p['height']==1920 for p in images)
inventory=json.loads((OUT/'SourceInventory.json').read_text())
for item in inventory:
    original=ROOT/'help-asswt'/item['path'];copy=ROOT/'SourceAssets/HelpAssets'/item['path']
    assert hashlib.sha256(original.read_bytes()).hexdigest()==item['sha256']==hashlib.sha256(copy.read_bytes()).hexdigest()
assets=json.loads((OUT/'PreparedAssets.json').read_text());materials=json.loads((OUT/'RecoveredMaterials.json').read_text())
assert len(assets)==15 and len(materials)==20
assert all(p['triangles']<=40000 for p in assets)
report={'phase':'v0.4 phase 1 - awaiting visual approval','renderer':'Unity 2022.3.62f1, Built-in, OpenGL Core, real runtime prefabs','camera_elevation':40,'MSAA':2,
    'models':len(assets),'characters_with_skeleton':4,'animation_clips':24,'recovered_material_maps':len(materials),'original_audio_clips':7,
    'original_files_verified':len(inventory),'tests':tests,'images':images,
    'pending':['User approval of actual Unity images','Solo bot and v3 rules integration','400 mirrored bot benchmark matches','Android v0.4 build and real-device validation']}
(OUT/'Validation.json').write_text(json.dumps(report,indent=2))
(OUT/'Review_FA.md').write_text(f'''# بازبینی واقعی منابع و ظاهر نسخهٔ ۰٫۴

این خروجی **مرحلهٔ اول برای تأیید ظاهر** است. تصاویر با Unity 2022.3.62f1 و رندر Built-in از خود صحنه، مدل‌های اجرایی، اسکلت‌ها، متریال‌ها و افکت‌های مشترک گرفته شده‌اند. تصویر مولد یا رندر Blender جای تصویر بازی استفاده نشده است. این‌ها رندر Unity Editor هستند؛ عکس APK نصب‌شدهٔ ۰٫۴ نیستند.

## تصاویر برای تأیید

- [میدان کامل ۱۰۸۰×۲۴۰۰](Images/01-match-20x9.png)
- [میدان کامل ۱۰۸۰×۱۹۲۰](Images/02-match-16x9.png)
- [چهار دیوار حجمی](Images/03-walls.png)
- [شش بمب](Images/04-bombs.png)
- [قدم‌زدن چهار شخصیت](Images/05-characters-walk.png)
- [حرکت در میدان](Images/06-walk.png) و [پرتاب بمب](Images/07-bomb-flight.png)
- [دیوار آسیب‌دیده](Images/08-wall-damage.png) و [تخریب و انفجار](Images/09-wall-destruction.png)
- نماهای نزدیک از همان صحنه برای بررسی جزئیات: [قدم‌زدن](Images/10-walk-detail.png)، [بمب](Images/11-bomb-detail.png)، [ترک دیوار](Images/12-damage-detail.png)، [تخریب](Images/13-destruction-detail.png).

نماهای نزدیک فقط قاب دوربین را برای بررسی مدل تغییر می‌دهند. دو تصویر اصلی، قاب واقعی کامل میدان و رابط عمودی را نشان می‌دهند. تمام تصاویر از همان prefabها و با MSAA دوبرابر و مواد یکسان گرفته شده‌اند.

## آماده‌شده

- میدان ۹×۹ با کاشی لبه‌دار، بدنهٔ ۱٫۲ خانه، کناره‌های بخش‌بندی‌شده، قاب فلزی و نور آبی و طلایی؛ دوربین ثابت ۴۰ درجه از دید انسان.
- چهار دیوار با ابعاد ۱٫۹×۰٫۸۵×۰٫۳۲ خانه و جزئیات متمایز؛ منبع کامل Blender مدل الماسی به‌جای FBX ناقص استفاده شد.
- شش بمب از مدل‌های ارسالی، با نرمال‌های سطح اصلاح‌شده و متریال مناسب هر مدل.
- چهار اسکلت ۱۴ استخوانی و ۲۴ کلیپ: Idle، Walk، Interact، Throw، Win و Lose. پاها و دست‌ها تغییر شکل اسکلتی دارند؛ کلاه به سر متصل و صلب می‌ماند.
- نمایش ترک و سلامت، تقسیم مش واقعی دیوار به قطعات و نمونهٔ جرقه، موج انفجار، شعله و دود.
- بازیابی ۲۰ نقشهٔ متریال از کتابخانه‌های Blender 5.1، تبدیل Metallic/Roughness به Metallic/Smoothness و تنظیم ASTC و فضای رنگ؛ منابع شخصیت‌ها از تکسچرهای تصحیح‌شدهٔ نسخهٔ قبل استفاده می‌کنند.
- آماده‌سازی هفت صدای اصلی بدون بازفشرده‌سازی فایل منبع. اتصال صدای رویدادها همراه ادغام مکانیک‌ها انجام می‌شود.
- حفظ و تطبیق SHA-256 هر {len(inventory)} فایل اصلی در help-asswt و SourceAssets/HelpAssets.

## بررسی اجراشده

| مجموعه | موفق | ناموفق |
| --- | ---: | ---: |
| EditMode، شامل منطق قبلی و منابع جدید | {tests['EditMode']['passed']} | 0 |
| PlayMode، شامل جریان قبلی و نمونهٔ بازبینی | {tests['PlayMode']['passed']} | 0 |

آزمون‌های جدید تغییر زاویهٔ مفصل پا، تغییر واقعی رأس‌های پوست، ثابت‌ماندن فاصلهٔ رأس‌های کلاه، حرکت بازو هنگام پرتاب، ابعاد حجمی دیوار و قرارگرفتن میدان و شخصیت‌ها بین کارت‌ها را در هر دو نسبت بررسی می‌کنند. آزمون PlayMode دکمه‌های نمونه و تولید بمب و قطعات تخریب را اجرا می‌کند؛ ربات یا مسابقهٔ جدید ایجاد نمی‌کند.

[EditMode](EditMode.xml)، [PlayMode](PlayMode.xml)، [مشخصات و هش تصاویر](Validation.json)، [فهرست اصل منابع](SourceInventory.json)، [مدل‌های آماده](PreparedAssets.json)، [متریال‌های بازیابی‌شده](RecoveredMaterials.json).

## اجرای نمونه و بازتولید

صحنهٔ `Assets/EscapeWay/Scenes/ArtReview.unity` را باز و Play کنید. سه دکمهٔ پایین، نمونهٔ قدم‌زدن، پرتاب و تخریب را اجرا می‌کنند. مدل‌ها و متریال‌ها در Art/V04 و Prefabs/V04 و تنظیمات مشترک در VisualAssetsV04 قرار دارند.

```bash
python3 Tools/setup_review_blender.py
$HOME/.cache/escapeway/tools/blender-5.1.2-linux-x64/blender -b --disable-autoexec --python-exit-code 1 --python Tools/prepare_review_assets.py
python3 Tools/finalize_review_assets.py
./Tools/unity.sh review
./Tools/unity.sh test
./Tools/unity.sh playtest
python3 Tools/report_art_review.py
```

Blender 5.1.2 مستقل از ابزار قبلی نصب شده است. checksum آرشیو رسمی بررسی شد: `aaccb355f50183979b698bcce7467103a76261b5fa59f4972295842662a285fb`.

## مرحلهٔ بعد، پس از تأیید شما

ربات آفلاین قوی، قواعد انواع تجهیزات، ذخیرهٔ v3، اتصال نمایش به فرمان‌های معتبر، آزمون ۲۰۰ مسابقهٔ قرینه در هر حالت و APK ۰٫۴ هنوز در این مرحله پیاده نشده‌اند. نوشتهٔ «ربات آفلاین» در تصویر، پیش‌نمایش کارت حریف نسخهٔ هدف است. شمارنده‌های این صحنه دادهٔ نمایشی‌اند و مسابقهٔ فعال نیست.

کد و ذخیرهٔ نسخهٔ ۰٫۳ حفظ شده‌اند. APK موجود نسخهٔ قبلی است؛ برای ۰٫۴ هنوز ادعای عملکرد گوشی یا FPS نداریم. مرحلهٔ دوم طبق درخواست شما به تأیید همین تصاویر وابسته است.
''')
print(json.dumps({'phase':report['phase'],'tests':tests,'images':len(images),'models':len(assets),'sources_verified':len(inventory)},indent=2))
