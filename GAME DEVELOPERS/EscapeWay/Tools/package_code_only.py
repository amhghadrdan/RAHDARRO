#!/usr/bin/env python3
"""Export all project source and the requested Gemini brief, strictly below 1 MB."""
import hashlib
import json
import subprocess
import zipfile
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PREVIOUS = ROOT / 'Builds/EscapeWay-Gemini-UI-Under10MB.zip'
OUTPUT = ROOT / 'Builds/EscapeWay_CodeOnly.zip'
PREFIX = 'EscapeWay_CodeOnly/'
SOURCE_EXTENSIONS = {'.cs', '.shader', '.uxml', '.uss', '.hlsl', '.cginc', '.compute',
                     '.py', '.sh', '.ps1', '.asmdef', '.asmref'}


def main():
    entries = {}
    sources = []

    def add(path):
        name = 'UnityProject/' + path.relative_to(ROOT).as_posix()
        data = path.read_bytes()
        data.decode('utf-8-sig')  # Reject accidental binary inputs.
        entries[name] = data

    for folder in ('Assets', 'Tools'):
        for path in sorted((ROOT / folder).rglob('*')):
            if path.is_file() and path.suffix in SOURCE_EXTENSIONS and '__pycache__' not in path.parts:
                add(path)
                sources.append(path)
                meta = Path(str(path) + '.meta')
                if meta.is_file():
                    add(meta)
    for path in sorted((ROOT / 'Assets/EscapeWay/Settings').glob('*')):
        if path.is_file() and path.suffix in {'.asset', '.meta'}:
            add(path)
    for relative in ('Packages/manifest.json', 'Packages/packages-lock.json',
                     'ProjectSettings/ProjectVersion.txt', 'ProjectSettings/EditorBuildSettings.asset',
                     'Assets/ThirdParty/RTLTMPro/LICENSE.txt'):
        add(ROOT / relative)

    with zipfile.ZipFile(PREVIOUS) as previous:
        prior_prefix = 'EscapeWay_Gemini_Lite/'
        for name in ('Briefing/CURRENT_STATE_FA.md', 'Briefing/GAME_RULES_FA.md',
                     'Briefing/INTEGRATION_MAP_FA.md', 'ASSET_MAP.json'):
            entries[name] = previous.read(prior_prefix + name)
        prompt = previous.read(prior_prefix + 'PROMPT_FOR_GEMINI_FA.md').decode('utf-8')
    start = prompt.index('## محدودهٔ بستهٔ زیر ۱۰ مگابایت')
    end = prompt.index('## ۱. قبل از طراحی، پروژه را بشناس', start)
    scope = '''## محدودهٔ تحویل جدید: فقط کد و متن، زیر یک مگابایت

این فایل ادامهٔ بررسی بستهٔ قبلی است؛ آیکون، تصاویر مرجع، فونت و ساختار متریال قبلاً در اختیارت بوده‌اند. اکنون همهٔ کدهای منطق و نمایش و ابزارها را می‌فرستم تا کامل بررسی کنی. هیچ مدل، تصویر، فونت یا فایل باینری داخل این ZIP نیست. ASSET_MAP.json عمداً همان نگاشت بستهٔ تصویری قبلی است و فهرست فایل‌های این تحویل محسوب نمی‌شود؛ CODE_ONLY_INDEX.json موجودی این تحویل است.

ابتدا Briefing و کدها را بخوان؛ برای تحلیل کامل منطق و طراحی UI نیازی به ارسال دوبارهٔ باینری‌ها نیست. مسیرهای کد زیر UnityProject حفظ شده‌اند، اما این گزیده به‌تنهایی پروژهٔ کامل قابل اجرا نیست. خروجی باید طراحی UI و فایل‌های C# یا patch قابل اتصال به پروژهٔ اصلی Unity باشد. منابع هنری و صحنه‌های پروژهٔ کامل را حذف یا با نمونهٔ ساده جایگزین نکن. تست، تصویر اجرای Unity و APK را فقط در صورت اجرای واقعی پروژهٔ کامل تأیید کن؛ در غیر این صورت موارد معوق را مشخص کن.

'''
    prompt = prompt[:start] + scope + prompt[end:]
    prompt = prompt.replace('بستهٔ سبک منابع و کد مرجع از پروژهٔ واقعی بازی من', 'بستهٔ فقط کد و متن از پروژهٔ واقعی بازی من')
    prompt = prompt.replace('تصاویر منتخب در `References` و آیکون‌ها در `Icons` هستند؛ نگاشت دقیق در `ASSET_MAP.json` آمده است.',
                            'تصاویر `References` و آیکون‌های `Icons` در بستهٔ قبلی بوده‌اند و اینجا دوباره ارسال نشده‌اند؛ نگاشت آن‌ها در `ASSET_MAP.json` حفظ شده است.')
    prompt = prompt.replace('آیکون‌های شفاف خود مدل‌ها به شکل WebP بدون افت کیفیت و متریال‌های مرجع موجودند. تکسچرهای اجرایی سنگین و صداها در پروژهٔ کامل هستند و در این بستهٔ سبک حذف شده‌اند.',
                            'آیکون‌ها، فونت و متریال‌های مرجع در بستهٔ قبلی بوده‌اند. هیچ فایل هنری باینری در این تحویل فقط کد نیست؛ برای طراحی از بررسی بصری قبلی استفاده کن.')
    entries['PROMPT_FOR_GEMINI_FA.md'] = prompt.encode('utf-8')
    readme = '''# تحویل فقط کد به Gemini — راه در رو

این بسته طبق درخواست شما فقط متن دارد و زیر ۱٬۰۰۰٬۰۰۰ بایت است. آن را استخراج کن و ابتدا PROMPT_FOR_GEMINI_FA.md، سپس سه سند Briefing و کدهای UnityProject/Assets/EscapeWay را بخوان.

تمام کدهای پروژه و تست‌ها، کدهای RTLTMPro، shaderها و includeهای TextMeshPro، و ابزارهای Python/Bash موجودند. فایل‌های asmdef، تنظیمات کوچک ScriptableObject و manifest وابستگی‌ها برای درک اتصال‌ها نیز ضمیمه شده‌اند. UI Toolkit در سورس فعلی استفاده نشده و فایل uxml/uss ندارد؛ رابط با uGUI و TextMeshPro است.

ASSET_MAP.json همان نگاشت منابع بستهٔ قبلی است، نه فهرست منابع موجود در این ZIP. آیکون‌ها، تصاویر، فونت و متریال‌های بررسی‌شدهٔ قبلی دوباره ارسال نشده‌اند. این بسته هیچ FBX، تصویر، فونت، صوت، PDF، Library، Temp، Obj، Logs یا خروجی build ندارد.

مسیرهای اصلی زیر UnityProject حفظ شده‌اند؛ این گزیدهٔ متنی به‌تنهایی پروژهٔ کامل Unity نیست. طرح و patchها باید روی پروژهٔ اصلی صاحب بازی اعمال شوند. برای تحلیل و بازطراحی UI از کدهای این تحویل و شناخت تصویری قبلی استفاده کن، بدون نیاز به خواندن مجدد مدل‌های حجیم.

موجودی و checksum فایل‌ها در CODE_ONLY_INDEX.json و SHA256SUMS.txt است. در این مرحله صرفاً بسته‌بندی و سلامت فایل‌ها بررسی شده؛ بازی یا تست Unity دوباره اجرا نشده است.
'''
    entries['START_HERE_FA.md'] = readme.encode('utf-8')
    counts = dict(sorted(Counter(path.suffix for path in sources).items()))
    index = {
        'purpose': 'Complete project code and Gemini briefing; binary assets were provided separately',
        'headCommit': subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip(),
        'includesWorkingTreeChanges': True,
        'sourceFileCount': len(sources), 'sourceExtensionCounts': counts,
        'uiToolkitFilesPresent': any(path.suffix in {'.uxml', '.uss'} for path in sources),
        'assetMapDescribes': 'previous EscapeWay_Gemini_Lite archive, not this code-only export',
        'files': [{'path': name, 'bytes': len(data), 'sha256': hashlib.sha256(data).hexdigest()}
                  for name, data in sorted(entries.items())],
    }
    entries['CODE_ONLY_INDEX.json'] = (json.dumps(index, ensure_ascii=False, indent=2) + '\n').encode('utf-8')
    sums = ''.join(hashlib.sha256(data).hexdigest() + '  ' + name + '\n' for name, data in sorted(entries.items()))
    temporary = OUTPUT.with_suffix('.zip.tmp')
    try:
        with zipfile.ZipFile(temporary, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
            for name, data in sorted(entries.items()):
                archive.writestr(PREFIX + name, data)
            archive.writestr(PREFIX + 'SHA256SUMS.txt', sums)
        assert temporary.stat().st_size < 1_000_000, 'Code archive exceeds 1 MB'
        with zipfile.ZipFile(temporary) as archive:
            assert len(archive.namelist()) == len(set(archive.namelist()))
            for name, data in entries.items():
                assert archive.read(PREFIX + name) == data, name
            for path in sources:
                assert archive.read(PREFIX + 'UnityProject/' + path.relative_to(ROOT).as_posix()) == path.read_bytes()
            assert archive.read(PREFIX + 'SHA256SUMS.txt').decode() == sums
            assert not any(Path(name).suffix.lower() in {'.fbx', '.png', '.webp', '.ttf', '.otf', '.pdf', '.wav', '.mp3'}
                           for name in archive.namelist())
        temporary.replace(OUTPUT)
    finally:
        temporary.unlink(missing_ok=True)
    result = {'archive': str(OUTPUT), 'bytes': OUTPUT.stat().st_size, 'strictlyBelowOneMegabyte': True,
              'allEntriesTextAndVerified': True, 'sourceFileCount': len(sources), 'sourceExtensionCounts': counts,
              'members': len(entries) + 1, 'sha256': hashlib.sha256(OUTPUT.read_bytes()).hexdigest()}
    OUTPUT.with_suffix('.verification.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n')
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    main()
