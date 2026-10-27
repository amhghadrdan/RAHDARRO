#!/usr/bin/env python3
"""Produce an evidence-based v0.4 delivery report; do not infer unexecuted checks."""
import hashlib,json,shutil,subprocess,xml.etree.ElementTree as ET
from pathlib import Path
root=Path(__file__).resolve().parents[1];out=root/'Documentation/V04Implementation';out.mkdir(parents=True,exist_ok=True)
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def tests(src,dst):
 p=root/src
 if not p.exists():return {'verified':False}
 x=ET.parse(p).getroot();shutil.copy2(p,out/dst)
 return {k:x.attrib.get(k) for k in ['total','passed','failed','skipped','duration','start-time','end-time']}
def main():
 data={'version':'0.4.0','editMode':tests('Builds/TestResults.xml','EditMode.xml'),'playMode':tests('Builds/PlayModeResults.xml','PlayMode.xml')}
 bench=out/'BotBaseline100.json'
 if bench.exists():
  b=json.loads(bench.read_text());data['bot']={'budgetMs':b['budgetMs'],'profile':b.get('baselineProfile'),'modes':{}}
  for mode in ['Competitive','Arcade']:
   games=[v for v in b['results'] if v['mode']==mode];wins=sum(v['winner']==v['botPlayer'] for v in games);draws=sum(v['winner']<0 for v in games)
   data['bot']['modes'][mode]={'games':len(games),'wins':wins,'draws':draws,'losses':len(games)-wins-draws,'winRate':wins/len(games) if games else 0,'targetPassed':len(games)==200 and wins>=160,'maxDecisionMs':max((v['maxDecisionMs'] for v in games),default=0)}
 checks=out/'Device/checks.json';data['deviceChecks']=json.loads(checks.read_text()) if checks.exists() else []
 data['performance']={p.stem:json.loads(p.read_text()) for p in (out/'Device').glob('*-performance.json')}
 apk=root/'Builds/Android/EscapeWay-MVP.apk';data['apk']={'path':str(apk.relative_to(root)),'bytes':apk.stat().st_size,'sha256':digest(apk)}
 data['sourceDigest']=hashlib.sha256(b''.join(p.read_bytes() for p in sorted((root/'Assets/EscapeWay/Scripts/Domain').glob('*.cs')))).hexdigest()
 data['images']=[{'path':str(p.relative_to(root)),'sha256':digest(p)} for p in sorted((out/'Device').glob('*.png')) if not p.name.startswith('debug-')]
 data['gitBase']=subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip()
 (out/'Validation.json').write_text(json.dumps(data,indent=2,ensure_ascii=False))
 lines=['# تحویل و آزمون نسخهٔ ۰٫۴','', 'ظاهر تأییدشده به مسابقهٔ واقعی تک‌نفره مقابل ربات آفلاین متصل شد. میدان، متریال، دیوار، بمب، نور و شخصیت‌های دارای اسکلت همان منابع مرحلهٔ تأیید هستند. دوربین ۴۰ درجه و ثابت از دید انسان است؛ صورت هر طرف در شروع به مقصد خودش و هنگام قدم‌زدن به جهت واقعی حرکت است.','', '## خروجی','',f"APK: `Builds/Android/EscapeWay-MVP.apk`، نسخهٔ 0.4.0، {data['apk']['bytes']:,} بایت؛ ARM64 / IL2CPP، API 26–34.",'',f"SHA256: `{data['apk']['sha256']}`",'', 'پروژهٔ آماده: `Builds/EscapeWay-UnityProject.zip`. اجرا از `Bootstrap.unity`؛ ساخت `Tools/unity.sh build`، نصب `Tools/unity.sh install`. ZIP منابع آمادهٔ اجرا را دارد؛ اصل منابع سنگین و SDK بیرون بسته و در workspace محفوظ‌اند.','', '## آزمون‌ها','']
 for label,key in [('EditMode','editMode'),('PlayMode','playMode')]:
  v=data[key];lines.append(f"- {label}: {v.get('passed','تأییدنشده')} از {v.get('total','نامشخص')}؛ شکست {v.get('failed','نامشخص')}.")
 lines+=['','آزمون‌های تجهیزات شامل هر ۲۴ ترکیب بمب/دیوار، سپر، مقاومت، نفوذ، دو تیک گیاهی و تازه‌شدن مدت، آسیب گروهی به دیوار خودی، مصرف موجودی، درخواست ردشده و حفظ v2 در ذخیرهٔ v3 هستند. آزمون جریان شامل منو تا نتیجه و بازی مجدد هر دو حالت، جهت شخصیت، همهٔ ۸۱ خانه و ۶۴ محل دیوار در دو نسبت، انتخاب حجم جلوی دیوار، توقف انیمیشن و ساعت، ادامه و رد نتیجهٔ قدیمی ربات است.','', '## سنجش ربات','', 'چهار راهبرد پایهٔ به‌روز‌شدهٔ Racer، Builder، Defender و Explorer از منابع برابر و تمام انواع تجهیزات استفاده می‌کنند. هر بذر با تعویض طرف ربات تکرار می‌شود. بودجهٔ این سنجش ۱۰۰ میلی‌ثانیه است؛ بودجهٔ بازی تا ۷۳۵ میلی‌ثانیه است. این اعداد نتیجهٔ سنجش با بودجهٔ کاهش‌یافته‌اند و ادعای اجرای ۴۰۰ مسابقه با بودجهٔ کامل نیستند. تساویِ سقف ۲۰۰ نوبت، برد حساب نمی‌شود.','', '| حالت | مسابقه | برد | باخت | تساوی | درصد برد | هدف ۸۰٪ |','|---|---:|---:|---:|---:|---:|---|']
 for mode,v in data.get('bot',{}).get('modes',{}).items():lines.append(f"| {mode} | {v['games']} | {v['wins']} | {v['losses']} | {v['draws']} | {v['winRate']*100:.1f}% | {'گذشت' if v['targetPassed'] else 'نرسید / ناکامل'} |")
 lines+=['','## گوشی واقعی','']
 checks=data['deviceChecks'];lines.append(f"{sum(c['passed'] for c in checks)} از {len(checks)} بررسی ثبت‌شده گذشت. جزئیات هر فرمان لمس و وضعیت در [checks.json](Device/checks.json) ثبت است.")
 for c in checks:
  if not c['passed']:lines.append('- شکست: '+c['name'])
 lines+=['','| سنجش | فریم | ثانیه | میانگین FPS | p95 میلی‌ثانیه | هدف |','|---|---:|---:|---:|---:|---|']
 for label,v in data['performance'].items():lines.append(f"| {label} | {v['frames']} | {v['seconds']:.1f} | {v['meanFps']:.2f} | {v['p95FrameMs']:.2f} | {'گذشت' if v['meanFps']>=30 and v['p95FrameMs']<=1000/30 else 'نرسید'} |")
 lines+=['', 'این کارایی مربوط به APK توسعه روی DM_B50104 با Android 14 است؛ تعمیم آن به تمام گوشی‌ها آزمایش نشده است. روی این درایور، درخواست MSAA دو نمونه‌ای به یک نمونه برمی‌گردد؛ هندسه، تکسچر و متریال همان منابع مرجع هستند.','', '## تطابق با پیش‌نمایش','', '- میدان ضخیم، کاشی‌ها، قاب، دیوارهای حجمی، تکسچرها و چهار شخصیت از همان prefabهای V04 هستند؛ رندر یا تصویر مولد جای تصویر بازی استفاده نشده است.','- موقعیت مهره‌ها، تعداد دیوارها و HUD در تصویر واقعی تابع وضعیت مسابقه‌اند؛ مرجع تأیید، چیدمان نمونه داشت.','- کنترل‌ها، انتخاب تجهیزات، موجودی، هزینه و نتیجه اکنون فرمان واقعی می‌فرستند. رنگ انفجار متناسب با بمب است؛ ترک و تخریب از مش واقعی دیوار استفاده می‌کنند.','- [تصویر گوشی ۲۰:۹](Device/08-arcade-start.png)، [تصویر گوشی ۱۶:۹](Device/15-match-16x9.png)، [منابع مرجع تأییدشده](../V04Review/Review_FA.md).','', 'سنجش‌های نیمه‌تمام پیش از راه‌اندازی مجدد سیستم و اولین APK دارای ایراد حذف shader، در پذیرش حساب نشده‌اند. ایراد shader با استفاده از متریال مرجع موجود اصلاح و APK دوباره نصب شد. اعداد گزارش تنها از خروجی‌های ضمیمه استخراج شده‌اند. شبکه، فروشگاه و ارتقای دائمی اضافه نشده‌اند.']
 (out/'Validation_FA.md').write_text('\n'.join(lines)+'\n')
 print(json.dumps({'edit':data['editMode'],'play':data['playMode'],'bot':data.get('bot'),'deviceChecks':len(checks)},ensure_ascii=False))
if __name__=='__main__':main()
