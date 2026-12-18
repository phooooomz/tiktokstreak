<script setup lang="ts">
import { PRIVACY_URL } from '@/data/links'

const promises = [
  'ไม่มีระบบวิเคราะห์หรือ SDK ติดตามผู้ใช้',
  'ไม่มีโฆษณา',
  'ไม่มีเซิร์ฟเวอร์ของผู้พัฒนา',
  'คุกกี้ TikTok อยู่บนเครื่องของคุณเท่านั้น'
]
</script>

<template>
  <section id="privacy" class="px-5 py-24 sm:px-8 md:py-32">
    <div class="mx-auto max-w-6xl rounded-3xl bg-ink p-8 text-paper sm:p-14">
      <div class="grid gap-12 lg:grid-cols-[1.3fr_1fr] lg:items-center">
        <div>
          <h2 class="text-3xl font-semibold leading-snug sm:text-4xl">
            สตรีคของคุณ ข้อมูลของคุณ อยู่ในโทรศัพท์ของคุณ
          </h2>
          <p class="mt-5 text-lg opacity-75">
            Streak Saver ทำงานในเครื่องเป็นหลัก แอปจะติดต่อเฉพาะ TikTok ผ่านเซสชันของคุณเอง
            และ GitHub สำหรับตรวจสอบอัปเดต ไม่มีเซิร์ฟเวอร์กลางคั่นอยู่ระหว่างกลาง
          </p>
          <a
            :href="PRIVACY_URL"
            target="_blank"
            rel="noopener"
            class="mt-8 inline-block border-b border-paper/40 pb-0.5 text-[15px] transition hover:border-paper"
          >
            อ่านนโยบายความเป็นส่วนตัวฉบับเต็ม
          </a>
        </div>

        <ul class="space-y-4">
          <li v-for="p in promises" :key="p" class="flex items-start gap-3 text-[15px]">
            <span class="mt-2.5 h-1.5 w-1.5 shrink-0 rounded-full bg-action" aria-hidden="true" />
            <span>{{ p }}</span>
          </li>
        </ul>
      </div>
    </div>
  </section>
</template>
