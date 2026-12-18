export interface Screenshot {
  /** ไฟล์ใน public/imgs/ */
  src: string
  alt: string
  caption: string
}

const base = `${import.meta.env.BASE_URL}imgs/`

export const screenshots: Screenshot[] = [
  { src: base + 'Welcome.jpeg', alt: 'หน้าต่อยินดีต้อนรับและปุ่มเข้าสู่ระบบ', caption: 'เข้าสู่ระบบ TikTok ด้วยการแตะครั้งเดียว' },
  { src: base + 'Main_Secondary.jpeg', alt: 'หน้าแดชบอร์ด', caption: 'ดูความคืบหน้าทั้งหมดในหน้าเดียว' },
  { src: base + 'Burst_Main.jpeg', alt: 'หน้าขณะกำลังส่งสตรีค', caption: 'ส่งสตรีคเสร็จในไม่กี่วินาที' },
  { src: base + 'Burst_Secondary.jpeg', alt: 'สถานะของแต่ละเพื่อน', caption: 'ดูสถานะของเพื่อนแต่ละคนแบบสด' },
  { src: base + 'Settings.jpeg', alt: 'หน้าการตั้งค่า', caption: 'ตั้งเวลา การลองใหม่ และกฎแบตเตอรี่' },
  { src: base + 'Update_Screen.jpeg', alt: 'หน้าตรวจสอบอัปเดต', caption: 'ตรวจสอบอัปเดตจากในแอป' }
]

export interface HowStep {
  number: number
  title: string
  description: string
  image: string
  alt: string
}

export const howItWorks: HowStep[] = [
  {
    number: 1,
    title: 'เข้าสู่ระบบ TikTok',
    description: 'ล็อกอินครั้งเดียวในหน้าต่างของแอป คุกกี้จะเก็บไว้ในเครื่องของคุณเท่านั้น',
    image: base + 'Welcome.jpeg',
    alt: 'หน้าต่อยินดีต้อนรับพร้อมปุ่มเข้าสู่ระบบ'
  },
  {
    number: 2,
    title: 'เพิ่มเพื่อน',
    description: 'ใส่ชื่อผู้ใช้หรือชื่อกลุ่ม แล้วเปิดหรือปิดแต่ละคนได้ทุกเมื่อ',
    image: base + 'Main_Secondary.jpeg',
    alt: 'หน้าจัดการรายชื่อเพื่อน'
  },
  {
    number: 3,
    title: 'เลือกเวลา',
    description: 'ตั้งรอบทุก N ชั่วโมง หรือเวลาคงที่ทุกวัน พร้อมตั้งค่าการลองใหม่และกฎแบตเตอรี่',
    image: base + 'Settings.jpeg',
    alt: 'หน้าการตั้งค่า'
  },
  {
    number: 4,
    title: 'สตรีคส่งให้เอง',
    description: 'แอปจะเปิด TikTok และส่งข้อความให้ทุกคนตามเวลา คุณแค่ดูการแจ้งเตือน',
    image: base + 'Burst_Main.jpeg',
    alt: 'การแจ้งเตือนและความคืบหน้าขณะส่งสตรีค'
  }
]
