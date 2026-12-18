// ลิงก์ทั้งหมดของเว็บมาจากจุดเดียวนี้
// ตั้งค่า VITE_REPO_URL ในไฟล์ .env เช่น
//   VITE_REPO_URL=https://github.com/your-name/your-repo
// ถ้ายังไม่ตั้งค่า ลิงก์จะชี้ไปที่ '#' เพื่อไม่ให้ลิงก์เสีย
const repo = ((import.meta.env.VITE_REPO_URL as string | undefined) ?? '').replace(/\/+$/, '')
const hasRepo = repo !== ''

const repoLink = (path: string) => (hasRepo ? `${repo}${path}` : '#')

export const REPO_URL = hasRepo ? repo : '#'
export const APK_URL = repoLink('/releases/latest/download/StreakSaver.apk')
export const RELEASES_URL = repoLink('/releases/latest')
export const PRIVACY_URL = repoLink('/blob/main/PRIVACY.md')
export const ISSUES_URL = repoLink('/issues')
export const LICENSE_URL = repoLink('/blob/main/LICENSE')
