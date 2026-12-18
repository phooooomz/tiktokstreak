# Streak Saver — เว็บแนะนำแอป

เว็บหน้าเดียวสำหรับแนะนำแอป Streak Saver สร้างด้วย Vue 3 + TypeScript + Tailwind CSS v4 และใช้ฟอนต์ Kanit

## ตั้งค่าลิงก์ของโปรเจกต์

ลิงก์ทั้งหมด (ดาวน์โหลด APK, ซอร์สโค้ด, นโยบายความเป็นส่วนตัว) มาจากไฟล์ `src/data/links.ts`
ตั้งค่า URL ของ repository ของคุณผ่านตัวแปรสภาพแวดล้อม:

```bash
# src/Web/.env.local
VITE_REPO_URL=https://github.com/ชื่อผู้ใช้ของคุณ/ชื่อ-repo
```

ถ้าไม่ได้ตั้งค่า ลิงก์จะชี้ไปที่ `#` และปุ่มซอร์สโค้ดจะถูกซ่อนไว้

## รันในเครื่อง

ต้องใช้ Node.js 20 ขึ้นไป

```bash
cd src/Web
npm install
npm run dev
```

## Build

```bash
npm run build     # ตรวจชนิดข้อมูลและสร้างไฟล์ไว้ที่ dist/
npm run preview   # ดูผลลัพธ์ในเครื่อง
```

ค่า `base` ใน `vite.config.ts` เป็นแบบสัมพัทธ์ (`./`) จึงใช้ได้กับ GitHub Pages ทุกเส้นทาง และโดเมนของคุณเอง

## โครงสร้าง

```
src/Web/
├── public/              # ไฟล์รูปและ favicon
└── src/
    ├── App.vue
    ├── main.ts
    ├── styles.css       # สีและฟอนต์ทั้งหมดอยู่ที่นี่
    ├── data/            # ลิงก์ ข้อความฟีเจอร์ รูปหน้าจอ
    └── components/      # ส่วนต่าง ๆ ของหน้าเว็บ
```

แก้ข้อความหรือเปลี่ยนรูปได้จากไฟล์ใน `src/data/` โดยไม่ต้องแก้ component
