<script setup lang="ts">
import { APK_URL, REPO_URL } from '@/data/links'
</script>

<template>
  <section class="border-t border-line py-24 md:py-28">
    <div class="mx-auto flex max-w-6xl flex-col items-start gap-8 px-5 sm:px-8 md:flex-row md:items-center md:justify-between">
      <div>
        <h2 class="text-3xl font-semibold leading-snug sm:text-4xl">พร้อมแล้วที่จะไม่ให้สตรีคหาย</h2>
        <p class="mt-3 text-lg text-mute">ดาวน์โหลด APK เวอร์ชันล่าสุด ไม่ต้องสร้างบัญชี ไม่ต้องจ่ายเงิน</p>
      </div>
      <div class="flex flex-wrap gap-3">
        <a :href="APK_URL" class="rounded-xl bg-action px-6 py-3 text-base font-medium text-action-ink transition hover:opacity-90">
          ดาวน์โหลด APK
        </a>
        <a
          v-if="REPO_URL !== '#'"
          :href="REPO_URL"
          target="_blank"
          rel="noopener"
          class="rounded-xl border border-line px-6 py-3 text-base font-medium transition hover:border-ink"
        >
          ดูซอร์สโค้ด
        </a>
      </div>
    </div>
  </section>
</template>
