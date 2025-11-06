# استخدم صورة Python الرسمية
FROM python:3.10-slim

# تعيين مجلد العمل داخل الحاوية
WORKDIR /app

# نسخ الملفات إلى داخل الحاوية
COPY . /app

# تثبيت المتطلبات
RUN pip install --no-cache-dir -r requirements.txt

# تعيين متغير البيئة لتحديد ملف Google Credentials
ENV GOOGLE_APPLICATION_CREDENTIALS="/app/Keys/google-credentials.json"

# فتح المنفذ 8080 (يمكن تغييره حسب التطبيق)
EXPOSE 8080

# أمر التشغيل (غيره حسب نوع المشروع)
# مثلاً إذا كان Flask:
CMD ["python", "program.py"]
