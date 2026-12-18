<script setup lang="ts">
import { REPO_URL, PRIVACY_URL, ISSUES_URL, LICENSE_URL } from '@/data/links'

const year = new Date().getFullYear()
</script>

<template>
  <footer class="border-t border-line py-12">
    <div class="mx-auto flex max-w-6xl flex-col gap-6 px-5 sm:px-8 md:flex-row md:items-center md:justify-between">
      <p class="text-sm text-mute">&copy; {{ year }} Streak Saver · โอเพนซอร์ส ภายใต้สัญญาอนุญาต MIT</p>

      <nav aria-label="ลิงก์ท้ายเว็บ" class="flex flex-wrap gap-x-6 gap-y-2 text-sm text-mute">
        <a v-if="REPO_URL !== '#'" :href="REPO_URL" target="_blank" rel="noopener" class="transition hover:text-ink">ซอร์สโค้ด</a>
        <a :href="PRIVACY_URL" target="_blank" rel="noopener" class="transition hover:text-ink">ความเป็นส่วนตัว</a>
        <a :href="LICENSE_URL" target="_blank" rel="noopener" class="transition hover:text-ink">สัญญาอนุญาต</a>
        <a :href="ISSUES_URL" target="_blank" rel="noopener" class="transition hover:text-ink">แจ้งปัญหา</a>
      </nav>
    </div>

    <p class="mx-auto mt-8 max-w-3xl px-5 text-center text-xs text-mute sm:px-8">
      Streak Saver เป็นเครื่องมือโอเพนซอร์สที่ไม่ได้ผ่านการรับรอง ไม่เกี่ยวข้อง และไม่ได้รับการสนับสนุนจาก TikTok Inc.
      กรุณาใช้งานให้เป็นไปตามข้อกำหนดการให้บริการของ TikTok
    </p>
  </footer>
</template>
