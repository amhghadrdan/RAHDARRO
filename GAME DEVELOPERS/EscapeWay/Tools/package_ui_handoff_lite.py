#!/usr/bin/env python3
"""Make a strictly <10,000,000-byte design handoff; leave original assets intact."""
import hashlib
import io
import json
import subprocess
import zipfile
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / 'Documentation/GeminiUIHandoff'
OUT = ROOT / 'Builds/EscapeWay-Gemini-UI-Under10MB.zip'
PREFIX = 'EscapeWay_Gemini_Lite/'
LIMIT = 10_000_000

README = '''# بستهٔ سبک طراحی UI راه در رو

این فایل زیر ۱۰٬۰۰۰٬۰۰۰ بایت است. ابتدا PROMPT_FOR_GEMINI_FA.md را بخوان.
این بستهٔ مرجع طراحی است؛ UnityProject فقط گزیدهٔ کد و منابع پروژه است و به‌تنهایی پروژهٔ کامل قابل اجرا نیست.

داخل بسته: کد C# منطق، ربات، رابط و نمایش، مدل‌های اصلی چهار شخصیت، چهار دیوار، شش بمب و میدان، مدل بدنهٔ برج پیشنهادی، کاتالوگ‌ها و prefabهای مرجع، فونت و مجوزها، ۱۴ آیکون شفاف و تصاویر منتخب.

مدل‌های FBX بدون تغییر حفظ شده‌اند و کلیپ‌های شخصیت داخل FBX هستند. آیکون‌ها با WebP بدون افت کیفیت و با شفافیت کامل از PNG ساخته شده‌اند؛ برای ورود به Unity آن‌ها را دوباره به PNG تبدیل کن. تصاویر مرجع WebP با فشرده‌سازی تصویری و اندازهٔ کمترند؛ منابع اصلی پروژه دست‌نخورده‌اند.

حذف‌شده‌ها برای کاهش حجم: تکسچرهای اجرایی سنگین و Normal/Metallic، صداها، font atlas آمادهٔ TMP، مش‌های مشتق‌شدهٔ TowerTop، منابع legacy، PDF تاریخی، گزارش‌ها و تصاویر تکراری. متریال‌های داخل بسته صرفاً مرجع تنظیمات‌اند و برخی به تکسچرهای موجود در پروژهٔ کامل ارجاع می‌دهند. prefab برج هم بدون مش‌های TowerTop مستقل قابل بازسازی کامل نیست؛ از تصویر مرجع و مدل بدنه برای طراحی استفاده کن.

برای طراحی UI، Briefing و References و Icons کافی‌اند. برای کدنویسی، فایل‌های UnityProject را بررسی و فایل‌های تغییرکرده/جدید یا patch قابل اعمال به پروژهٔ کامل تولید کن. فقدان منابع سنگین را با مکعب یا متریال ساختگی به‌عنوان نتیجهٔ نهایی جبران نکن. APK، اجرای Unity و تست گوشی را با این بسته ادعا نکن؛ اجرای نهایی روی پروژهٔ کامل انجام می‌شود.

آخرین نمای برج و زاویهٔ ۲۵/۴۵ هنوز نامزد بصری و متصل‌نشده به Match هستند. ایراد جهت شخصیت در CURRENT_STATE_FA شرح داده شده است. اطلاعات تاریخی آزمون در آن سند، اجرای تازه در این تحویل محسوب نمی‌شود.

ASSET_MAP.json نگاشت آیکون‌ها، تصاویر و مسیر منابع را دارد؛ SHA256SUMS.txt برای بررسی سلامت تمام محتواست.
'''


def main():
    entries = {}
    source_map = []

    def add(path, name=None):
        if not path.is_file() or '__pycache__' in path.parts or path.suffix == '.pyc':
            return
        target = name or 'UnityProject/' + path.relative_to(ROOT).as_posix()
        entries[target] = path.read_bytes()

    for folder in ['Assets/EscapeWay/Scripts', 'Assets/EscapeWay/Tests',
                   'Assets/EscapeWay/Settings', 'Assets/EscapeWay/Prefabs/V04',
                   'Assets/EscapeWay/Art/V04/Models', 'Assets/EscapeWay/Art/V04/Materials',
                   'Assets/ThirdParty/RTLTMPro', 'Packages', 'ProjectSettings']:
        for path in sorted((ROOT / folder).rglob('*')):
            add(path)
    for scene in ['Bootstrap', 'MainMenu', 'Match']:
        for suffix in ['.unity', '.unity.meta']:
            add(ROOT / ('Assets/EscapeWay/Scenes/' + scene + suffix))
    for path in (ROOT / 'Assets/EscapeWay/Art/V04/TowerProposal').iterdir():
        if path.suffix == '.mat' or path.name == 'TowerFoundation.fbx' or path.name.endswith(('.mat.meta', '.fbx.meta')):
            add(path)
    for name in ['Vazirmatn-Bold.ttf', 'Vazirmatn-Bold.ttf.meta', 'LICENSE.txt', 'LICENSE.txt.meta']:
        add(ROOT / 'Assets/EscapeWay/Art/Fonts' / name)
    for name in ['CURRENT_STATE_FA.md', 'GAME_RULES_FA.md', 'INTEGRATION_MAP_FA.md']:
        note = ('> یادداشت بستهٔ سبک: این سند وضعیت و مسیرهای پروژهٔ کامل را توضیح می‌دهد. '
                'منابع سنگین، فایل‌های XML آزمون و سایر گزارش‌های تاریخی در ZIP سبک ضمیمه نیستند. '
                'موجودی واقعی بسته را در ASSET_MAP.json ببین.\n\n')
        entries['Briefing/' + name] = (note + (DOCS / name).read_text()).encode('utf-8')
    for name in ['Tools/unity.sh', 'Tools/prepare_tower_proposal.py']:
        add(ROOT / name)

    icons = []
    for path in sorted((ROOT / 'Assets/EscapeWay/Art/V04/UI').glob('*.png')):
        target = 'Icons/' + path.stem + '.webp'
        image = Image.open(path).convert('RGBA')
        buffer = io.BytesIO()
        image.save(buffer, 'WEBP', lossless=True, method=6)
        data = buffer.getvalue()
        restored = Image.open(io.BytesIO(data)).convert('RGBA')
        # Invisible RGB may change in WebP; visible colors and all alpha must be exact.
        assert restored.getchannel('A').tobytes() == image.getchannel('A').tobytes()
        assert image.convert('RGB').tobytes() == restored.convert('RGB').tobytes() or all(
            a == 0 or before == after for before, after, a in zip(image.getdata(), restored.getdata(), image.getchannel('A').getdata()))
        entries[target] = data
        icons.append({'file': target, 'source': path.relative_to(ROOT).as_posix(), 'lossless': True, 'alphaPreserved': True})

    refs = [
        ('tower-match', 'Documentation/TowerAlignedProposal25x45/01-tower-match.png', 'Latest unintegrated Unity tower candidate, 25/45 camera'),
        ('tower-detail', 'Documentation/TowerAlignedProposal25x45/02-tower-detail.png', 'Latest tower/roof alignment candidate'),
        ('walls', 'Documentation/V04Review/Images/03-walls.png', 'Four actual wall models, Unity art review'),
        ('bombs', 'Documentation/V04Review/Images/04-bombs.png', 'Six actual bomb models, Unity art review'),
        ('characters', 'Documentation/V04Review/Images/05-characters-walk.png', 'Four skeletal characters, Unity art review'),
        ('menu', 'Documentation/V04Implementation/Device/01-menu.png', 'Existing runtime UI, redesign allowed'),
        ('selection', 'Documentation/V04Implementation/Device/02-characters.png', 'Existing runtime character selection'),
        ('settings', 'Documentation/V04Implementation/Device/03-settings.png', 'Existing runtime match setup'),
        ('wall-preview', 'Documentation/V04Implementation/Device/05-wall-preview.png', 'Existing runtime placement preview'),
        ('bomb-panel', 'Documentation/V04Implementation/Device/11-bomb-selection-0.png', 'Existing runtime bomb chooser'),
        ('pause', 'Documentation/V04Implementation/Device/06-pause.png', 'Existing pause UI'),
        ('result', 'Documentation/V04Implementation/Device/09-arcade-result.png', 'Existing runtime arcade result'),
        ('match-16x9', 'Documentation/V04Implementation/Device/15-match-16x9.png', 'Existing 16:9 runtime layout'),
    ]
    for name, source, role in refs:
        source_map.append({'file': 'References/' + name + '.webp', 'source': source, 'role': role})
    entries['START_HERE_FA.md'] = README.encode('utf-8')
    entries['UnityProject/README.md'] = ('این پوشه گزیدهٔ کد و منابع است؛ پروژهٔ کامل قابل اجرای Unity نیست. راهنمای ریشهٔ ZIP را بخوان.\n').encode('utf-8')
    prompt = (DOCS / 'PROMPT_FOR_GEMINI_FA.md').read_text()
    prompt = prompt.replace('فایل پیوست، پروژهٔ واقعی بازی من است.', 'فایل پیوست، بستهٔ سبک منابع و کد مرجع از پروژهٔ واقعی بازی من است.')
    prompt = prompt.replace('ZIP را استخراج کن. `UnityProject` ریشهٔ Unity است. ابتدا `START_HERE_FA.md` و اسناد `UnityProject/Documentation/GeminiUIHandoff`، به‌خصوص CURRENT_STATE_FA، GAME_RULES_FA، INTEGRATION_MAP_FA و REFERENCES_FA را بخوان.',
        'ZIP را استخراج کن. ابتدا `START_HERE_FA.md` و اسناد `Briefing` را بخوان. `UnityProject` فقط گزیدهٔ کد و منابع با مسیرهای اصلی است؛ به‌تنهایی قابل اجرا نیست. تصاویر منتخب در `References` و آیکون‌ها در `Icons` هستند؛ نگاشت دقیق در `ASSET_MAP.json` آمده است.')
    prompt = prompt.replace('PNGهای شفاف خود مدل‌ها، متریال و صدا موجودند.', 'آیکون‌های شفاف خود مدل‌ها به شکل WebP بدون افت کیفیت و متریال‌های مرجع موجودند. تکسچرهای اجرایی سنگین و صداها در پروژهٔ کامل هستند و در این بستهٔ سبک حذف شده‌اند.')
    notice = '''
## محدودهٔ بستهٔ زیر ۱۰ مگابایت

این بسته برای طراحی و تولید تغییرات UI است. مسیرهای منابع در متن بعد، معماری پروژهٔ کامل را توضیح می‌دهند؛ همهٔ فایل‌های هنری یا تصاویر تاریخی در این ZIP نیستند. ASSET_MAP.json و فایل‌های واقعاً موجود مرجع موجودی‌اند. ۱۵ مدل اصلی FBX و مدل بدنهٔ برج بدون کاهش هندسه موجودند. کلیپ‌های شخصیت در FBX هستند. منابع اجرایی تکسچر، صدا، atlas فونت و مش‌های مشتق‌شدهٔ سطح برج حذف شده‌اند.

در این محیط ابتدا خودت UI را طراحی کن و طرح‌ها، design system، اجزای UI و فایل‌های C# یا patch قابل اعمال به پروژهٔ اصلی را تحویل بده. هدف نهایی همان اجرای Unity است، اما بدون پروژهٔ کامل ادعای ساخت APK، اجرای مسابقه یا تصویر واقعی UI جدید از Unity نکن. نمونهٔ خارج Unity صرفاً پیش‌نمایش طراحی نام بگیرد. برای پرکردن کمبود تکسچر، منابع اصلی بازی را با مدل‌های ساده جایگزین نکن. کدها را طوری بنویس که به GameSession و منابع موجود در پروژهٔ کامل وصل شوند. اگر امکان اجرای پروژهٔ کامل فراهم شد، آزمون و تحویل اجرایی بخش‌های بعد را انجام بده؛ در غیر این صورت آن‌ها را صریحاً معوق بنویس.

آیکون WebP برای بررسی و طراحی است؛ پیش از ورود به Unity به PNG با حفظ آلفا تبدیل شود. منابع اصلی روی دستگاه صاحب پروژه دست‌نخورده‌اند. طراحی UI آزادی دارد؛ قواعد بازی ثابت می‌مانند.
'''
    prompt = prompt.replace('## ۱. قبل از طراحی، پروژه را بشناس', notice + '\n## ۱. قبل از طراحی، پروژه را بشناس')
    entries['PROMPT_FOR_GEMINI_FA.md'] = prompt.encode('utf-8')
    model_names = sorted(n for n in entries if n.endswith('.fbx'))
    assert len(model_names) == 16
    mapping = {
        'purpose': 'UI design and source-reference handoff, not a standalone runnable Unity project',
        'headCommit': subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip(),
        'includesUncommittedSnapshot': True,
        'modelsUnmodified': model_names,
        'characterIndex': ['Engineer', 'Warrior', 'Wizard', 'King'],
        'wallIndex': ['Standard', 'Iron', 'Magic', 'Diamond'],
        'bombIndex': ['Standard', 'Brick', 'Plant', 'Magic', 'Golden', 'Piercing'],
        'icons': icons, 'references': source_map,
        'omitted': ['large runtime textures', 'audio', 'TMP font atlas', 'TowerTop derived meshes', 'legacy art', 'PDF', 'builds and caches'],
        'fullProjectIntegrationGuide': 'Briefing/INTEGRATION_MAP_FA.md describes full-project paths, including some intentionally omitted resources',
    }
    entries['ASSET_MAP.json'] = json.dumps(mapping, ensure_ascii=False, indent=2).encode('utf-8')
    OUT.parent.mkdir(exist_ok=True, parents=True)
    temporary = OUT.with_suffix('.zip.tmp')
    try:
        for max_edge, quality in [(1100, 80), (960, 75), (800, 70), (640, 65)]:
            for name, source, _ in refs:
                im = Image.open(ROOT / source).convert('RGB')
                im.thumbnail((max_edge, max_edge), Image.Resampling.LANCZOS)
                buffer = io.BytesIO()
                im.save(buffer, 'WEBP', quality=quality, method=6)
                entries['References/' + name + '.webp'] = buffer.getvalue()
            sums = ''.join(hashlib.sha256(data).hexdigest() + '  ' + name + '\n' for name, data in sorted(entries.items()))
            with zipfile.ZipFile(temporary, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
                for name, data in sorted(entries.items()):
                    archive.writestr(PREFIX + name, data)
                archive.writestr(PREFIX + 'SHA256SUMS.txt', sums)
            if temporary.stat().st_size < LIMIT:
                break
        else:
            raise RuntimeError('Cannot meet strict 10,000,000-byte limit without further source selection')
        with zipfile.ZipFile(temporary) as archive:
            assert len(archive.namelist()) == len(set(archive.namelist()))
            for name, data in entries.items():
                assert archive.read(PREFIX + name) == data, name
            assert archive.read(PREFIX + 'SHA256SUMS.txt').decode() == sums
        temporary.replace(OUT)
    finally:
        temporary.unlink(missing_ok=True)
    prompt_path = OUT.parent / 'Gemini-UI-Lite-Prompt_FA.md'
    prompt_path.write_text(prompt, encoding='utf-8')
    result = {'file': str(OUT), 'bytes': OUT.stat().st_size, 'strictlyUnder10000000Bytes': OUT.stat().st_size < LIMIT,
              'sha256': hashlib.sha256(OUT.read_bytes()).hexdigest(), 'members': len(entries) + 1,
              'originalFbxModels': len(model_names), 'transparentLosslessIcons': len(icons),
              'referenceImages': len(refs), 'referenceMaxEdge': max_edge, 'referenceQuality': quality,
              'allEntriesVerified': True, 'standaloneUnityProject': False}
    OUT.with_suffix('.verification.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n')
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    main()
