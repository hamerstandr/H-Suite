# تصویرهای برنامهٔ اندروید

تصویرسازی اختصاصی پیش‌نمایش اذان و یادآوری اوقات شرعی؛ باغ ایرانی، کاشی فیروزه‌ای و منظرهٔ کوهستانی در دو حالت سپیده‌دم و شب. نسخهٔ روز برای صبح و روز، نسخهٔ شب برای مغرب، عشا و نیمه‌شب شرعی نمایش داده می‌شود. هر دو آفلاین هستند، نوشته، نشان تجاری و انسان ندارند و متن جایگزین فارسی در رابط برنامه دارند.

## منشأ نسخهٔ فعلی (۳۱ دسامبر ۲۰۲۶)

هر دو تصویر با ابزار ImageGen داخلی، به‌طور اختصاصی برای H Suite ساخته شدند. تصویر شب با حفظ ترکیب‌بندی و معماری تصویر اختصاصی روز ساخته شد. هیچ عکس یا تصویر منبع شخص ثالث بارگیری، کپی یا بازسازی نشده است. بنای مسجد، باغ و منظره تخیلی و الهام‌گرفته از معماری ایرانی‌اسلامی هستند.

Prompt (day): Original refined Islamic Iranian devotional illustration for prayer-times app wide header. Imagined Persian mosque with turquoise tiled dome, slender minarets, cream and turquoise geometric mosaic tilework, pointed iwan, cypresses, blossoms, reflective water channel, golden dawn light and distant mountains; peaceful, dignified, panoramic 2.3:1 framing, no letters, text, people, logos or watermark.

Prompt (night): Preserve the original day illustration’s architecture, garden, water pool, floral framing and mountains; deep indigo night sky, small crescent, stars, warm golden lamps and water reflections; matching wide banner framing, no text, letters, people, logos or watermark.

## زنجیرهٔ تبدیل PNG ← WebP

PNG اصلی: ۱۹۰۲×۸۲۷، RGB. ابتدا با Pillow و Lanczos به ۱۴۴۰×۶۲۴ (برش مرکزی حدود چند پیکسل، بدون کشیدگی) تبدیل شد، سپس با WebP quality=94, method=6 ذخیره و دوباره رمزگشایی شد. PNGهای اصلی خارج از APK در کتابخانهٔ مالک محفوظ هستند. تبدیل از همان PNGها قابل بازتولید است، اما تولید مجدد ImageGen قطعی و بایت‌به‌بایت نیست.

```python
from PIL import Image, ImageOps
for part in ("day", "night"):
    image = Image.open(part + "-master.png")
    assert image.format == "PNG" and image.size == (1902, 827)
    image = ImageOps.fit(image.convert("RGB"), (1440, 624), method=Image.Resampling.LANCZOS)
    image.save("android-companion/app/src/main/res/drawable-nodpi/prayer_landscape_" + part + ".webp",
               format="WEBP", quality=94, method=6, exact=True)
```

| نسخه | حجم PNG اصلی | حجم WebP | SHA-256 WebP |
|---|---:|---:|---|
| روز | 3,341,774 | 439,332 | a9eaa950e68e7633d7e4157db237ee9561806084f678b17878cc0c6c78877479 |
| شب | 3,199,275 | 411,598 | e01dfdbf84e6033b7671fddca7eada72e3dc02caedb3a1ad296a3986f473b9a1 |

SHA-256 فایل PNG روز: `a3c6a8f0301ac0b885bee4117cd6e29df7abbc9972ec4c79dbb73ab6a555a6f8` و شب: `8ddbe68b433a2669a2c4f7cbcc80bdc67e4804baade594903198d0c959af149a`.

تحویل با کاهش مجموع حجم حدود ۸۷٪ نسبت به PNGهای اصلی؛ بررسی دیداری هر دو تصویر در عرض تلفن، بارگشایی WebP واقعی و مقایسه با تصویر مرجع ۱۴۴۰×۶۲۴ انجام شد. میانگین اختلاف مطلق کانال‌های Y/Cb/Cr روز ۱٫۱۶/۳٫۲۵/۲٫۷۹ و شب ۱٫۱۲/۳٫۷۳/۳٫۰۲ از ۲۵۵ است. هر دو فایل به همان شناسهٔ منبع قبلی ارجاع می‌دهند.

اسکریپت [artwork/generate_prayer_landscapes.py](artwork/generate_prayer_landscapes.py) مربوط به تصویرسازی هندسی نسخهٔ پیشین است و برای بازسازی نسخهٔ فعلی استفاده نمی‌شود.

منابع XML برداری کنترل‌های بومی و لوگو/آیکن سیستم و صفحهٔ ساعت زنده (رسم پویا) عمداً برداری/پویا نگه داشته شده‌اند. فایل‌های شخصی کاربر و تصاویر وب‌سایت‌های مرورگر جزو منابع بستهٔ برنامه نیستند و تغییر فرمت داده نمی‌شوند.
